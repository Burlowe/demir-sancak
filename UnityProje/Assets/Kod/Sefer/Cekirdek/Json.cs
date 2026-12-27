using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

/// <summary>
/// Kucuk, yansimali JSON: genel alanlar, List, dizi, Dictionary (metin/int anahtar), enum, yapi ve null destekler.
/// Bilinmeyen alan atlanir, eksik alan siniftaki ilk degerinde kalir. Kayan sayilar kayipsiz yazilir (kayittan sonra simulasyon aynen surer).
/// Okuma iki adimdir: metin -> agac (Dictionary/List/Sayi/string/bool/null) -> nesne; surum gocleri agac uzerinde yapilir.
/// </summary>
public static class Json
{
    /// <summary>Ayristirilmis sayi: hedef tur belli olana kadar metin olarak durur.</summary>
    public sealed class Sayi
    {
        public readonly string m;
        public Sayi(string s) { m = s; }
        public Sayi(double v) { m = v.ToString("R", K); }
        public double D => double.TryParse(m, NumberStyles.Float, K, out var v) ? v : 0;
        public override string ToString() => m;
    }

    public class Hata : Exception { public Hata(string m) : base(m) { } }

    static readonly CultureInfo K = CultureInfo.InvariantCulture;
    static readonly Dictionary<Type, FieldInfo[]> alanlar = new Dictionary<Type, FieldInfo[]>();

    static FieldInfo[] Alanlar(Type t)
    {
        if (alanlar.TryGetValue(t, out var r)) return r;
        var l = new List<FieldInfo>();
        foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (f.IsNotSerialized || f.IsInitOnly) continue;
            l.Add(f);
        }
        return alanlar[t] = l.ToArray();
    }

    // ------------------------------------------------------------------------------------------ yazma
    public static string Yaz(object o)
    {
        var b = new StringBuilder(1 << 16);
        Yaz(b, o, 0);
        return b.ToString();
    }

    static void Yaz(StringBuilder b, object o, int derinlik)
    {
        if (derinlik > 40) throw new Hata("cok derin nesne (dongu?)");
        switch (o)
        {
            case null: b.Append("null"); return;
            case string s: Metin(b, s); return;
            case bool v: b.Append(v ? "true" : "false"); return;
            case float f: b.Append(F(f)); return;
            case double v: b.Append(Dbl(v)); return;
            case int v: b.Append(v.ToString(K)); return;
            case Sayi v: b.Append(v.m); return;
        }
        var t = o.GetType();
        if (t.IsEnum) { b.Append(Convert.ToInt64(o).ToString(K)); return; }
        if (t.IsPrimitive) { b.Append(((IFormattable)o).ToString(null, K)); return; }
        if (o is IDictionary sz)
        {
            b.Append('{');
            bool ilk = true;
            foreach (DictionaryEntry e in sz)
            {
                if (!ilk) b.Append(',');
                ilk = false;
                Metin(b, Convert.ToString(e.Key, K));
                b.Append(':');
                Yaz(b, e.Value, derinlik + 1);
            }
            b.Append('}');
            return;
        }
        if (o is IList l)
        {
            b.Append('[');
            for (int i = 0; i < l.Count; i++)
            {
                if (i > 0) b.Append(',');
                Yaz(b, l[i], derinlik + 1);
            }
            b.Append(']');
            return;
        }
        b.Append('{');
        var fs = Alanlar(t);
        for (int i = 0; i < fs.Length; i++)
        {
            if (i > 0) b.Append(',');
            b.Append('"').Append(fs[i].Name).Append("\":");
            Yaz(b, fs[i].GetValue(o), derinlik + 1);
        }
        b.Append('}');
    }

    static string F(float f)
    {
        if (float.IsNaN(f) || float.IsInfinity(f)) return "0";
        string s = f.ToString("G7", K);
        return float.TryParse(s, NumberStyles.Float, K, out var g) && g == f ? s : f.ToString("G9", K);
    }

    static string Dbl(double v)
    {
        if (double.IsNaN(v) || double.IsInfinity(v)) return "0";
        string s = v.ToString("G15", K);
        return double.TryParse(s, NumberStyles.Float, K, out var g) && g == v ? s : v.ToString("G17", K);
    }

    static void Metin(StringBuilder b, string s)
    {
        b.Append('"');
        foreach (char c in s)
        {
            switch (c)
            {
                case '"': b.Append("\\\""); break;
                case '\\': b.Append("\\\\"); break;
                case '\n': b.Append("\\n"); break;
                case '\r': b.Append("\\r"); break;
                case '\t': b.Append("\\t"); break;
                default:
                    if (c < 32 || c == '\u2028' || c == '\u2029') b.Append("\\u").Append(((int)c).ToString("x4"));
                    else b.Append(c);
                    break;
            }
        }
        b.Append('"');
    }

    // ------------------------------------------------------------------------------------------ ayristirma
    class Okur
    {
        readonly string s;
        int i;
        public Okur(string m) { s = m; }

        public object Tum()
        {
            var o = Deger(0);
            Bosluk();
            if (i != s.Length) throw new Hata("sonda fazlalik, konum " + i);
            return o;
        }

        void Bosluk() { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
        char Bak() { Bosluk(); if (i >= s.Length) throw new Hata("beklenmeyen son"); return s[i]; }
        void Bekle(char c) { if (Bak() != c) throw new Hata($"'{c}' beklendi, konum {i}"); i++; }

        object Deger(int derinlik)
        {
            if (derinlik > 60) throw new Hata("cok derin");
            char c = Bak();
            if (c == '{') return Nesne(derinlik);
            if (c == '[') return Dizi(derinlik);
            if (c == '"') return Metin();
            if (Sozcuk("true")) return true;
            if (Sozcuk("false")) return false;
            if (Sozcuk("null")) return null;
            int b = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (b == i) throw new Hata("taninmayan karakter, konum " + i);
            var m = s.Substring(b, i - b);
            if (!double.TryParse(m, NumberStyles.Float, K, out _)) throw new Hata("bozuk sayi " + m);
            return new Sayi(m);
        }

        bool Sozcuk(string w)
        {
            if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) return false;
            i += w.Length;
            return true;
        }

        object Nesne(int derinlik)
        {
            var r = new Dictionary<string, object>();
            Bekle('{');
            if (Bak() == '}') { i++; return r; }
            while (true)
            {
                if (Bak() != '"') throw new Hata("alan adi beklendi, konum " + i);
                string ad = Metin();
                Bekle(':');
                r[ad] = Deger(derinlik + 1);
                char c = Bak();
                i++;
                if (c == '}') return r;
                if (c != ',') throw new Hata("virgul beklendi, konum " + i);
            }
        }

        object Dizi(int derinlik)
        {
            var r = new List<object>();
            Bekle('[');
            if (Bak() == ']') { i++; return r; }
            while (true)
            {
                r.Add(Deger(derinlik + 1));
                char c = Bak();
                i++;
                if (c == ']') return r;
                if (c != ',') throw new Hata("virgul beklendi, konum " + i);
            }
        }

        string Metin()
        {
            i++;
            int b = i;
            while (i < s.Length && s[i] != '"' && s[i] != '\\') i++;
            if (i < s.Length && s[i] == '"') return s.Substring(b, i++ - b);
            var y = new StringBuilder(s, b, i - b, Math.Max(16, (i - b) * 2));
            while (true)
            {
                if (i >= s.Length) throw new Hata("kapanmamis metin");
                char c = s[i++];
                if (c == '"') return y.ToString();
                if (c != '\\') { y.Append(c); continue; }
                if (i >= s.Length) throw new Hata("kapanmamis metin");
                c = s[i++];
                switch (c)
                {
                    case 'n': y.Append('\n'); break;
                    case 'r': y.Append('\r'); break;
                    case 't': y.Append('\t'); break;
                    case 'b': y.Append('\b'); break;
                    case 'f': y.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, K, out int kod)) throw new Hata("bozuk \\u");
                        y.Append((char)kod);
                        i += 4;
                        break;
                    default: y.Append(c); break;
                }
            }
        }
    }

    /// <summary>Metni agaca cevirir. Bozuksa Json.Hata firlatir.</summary>
    public static object Ayristir(string s) => new Okur(s).Tum();

    // ------------------------------------------------------------------------------------------ baglama
    public static T Oku<T>(string s) => (T)Bagla(typeof(T), Ayristir(s), null);
    public static T Bagla<T>(object agac) => (T)Bagla(typeof(T), agac, null);

    static object Varsayilan(Type t) => t.IsValueType ? Activator.CreateInstance(t) : null;

    static object Bagla(Type t, object a, object var_)
    {
        var ic = Nullable.GetUnderlyingType(t);
        if (ic != null) return a == null ? null : Bagla(ic, a, null);
        if (a == null) return Varsayilan(t);
        if (t == typeof(string)) return a as string ?? a.ToString();
        if (t == typeof(bool)) return a is bool b ? b : a is Sayi q && q.D != 0;
        if (t.IsEnum)
        {
            if (a is Sayi en) return Enum.ToObject(t, (long)en.D);
            try { return Enum.Parse(t, a.ToString(), true); } catch { return Varsayilan(t); }
        }
        if (t.IsPrimitive) return SayiYap(t, a);
        if (t.IsArray)
        {
            var et = t.GetElementType();
            var l = a as List<object>;
            if (l == null) return var_;
            var r = Array.CreateInstance(et, l.Count);
            for (int i = 0; i < l.Count; i++) r.SetValue(Bagla(et, l[i], null), i);
            return r;
        }
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
        {
            var et = t.GetGenericArguments()[0];
            var r = (IList)Activator.CreateInstance(t);
            if (a is List<object> l) foreach (var e in l) r.Add(Bagla(et, e, null));
            return r;
        }
        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            var g = t.GetGenericArguments();
            var r = (IDictionary)Activator.CreateInstance(t);
            if (a is Dictionary<string, object> sz)
                foreach (var e in sz)
                {
                    object an = g[0] == typeof(string) ? e.Key : g[0] == typeof(int) && int.TryParse(e.Key, NumberStyles.Integer, K, out int ai) ? (object)ai : null;
                    if (an != null) r[an] = Bagla(g[1], e.Value, null);
                }
            return r;
        }
        if (!(a is Dictionary<string, object> n)) return var_ ?? Varsayilan(t);
        object o = var_ ?? Activator.CreateInstance(t);
        foreach (var f in Alanlar(t))
        {
            if (!n.TryGetValue(f.Name, out var d)) continue;
            try
            {
                object yeni = Bagla(f.FieldType, d, f.FieldType.IsArray ? f.GetValue(o) : null);
                if (yeni is Array dz && f.GetValue(o) is Array eski && dz.Length < eski.Length) yeni = Uzat(dz, eski);   // sabit boylu diziler (yapi, yetenek) buyuduyse
                f.SetValue(o, yeni);
            }
            catch (Exception e) when (!(e is Hata)) { /* uyumsuz alan: ilk degerinde kalir */ }
        }
        return o;
    }

    static Array Uzat(Array kisa, Array uzun)
    {
        var r = Array.CreateInstance(uzun.GetType().GetElementType(), uzun.Length);
        Array.Copy(uzun, r, uzun.Length);
        Array.Copy(kisa, r, kisa.Length);
        return r;
    }

    static object SayiYap(Type t, object a)
    {
        string m = a is Sayi s ? s.m : a is bool b ? (b ? "1" : "0") : a.ToString();
        try
        {
            if (t == typeof(float)) return float.Parse(m, NumberStyles.Float, K);
            if (t == typeof(double)) return double.Parse(m, NumberStyles.Float, K);
            if (t == typeof(ulong)) return ulong.Parse(m, NumberStyles.Integer, K);
            if (t == typeof(int)) return int.TryParse(m, NumberStyles.Integer, K, out int i) ? i : (int)double.Parse(m, NumberStyles.Float, K);
            return Convert.ChangeType(double.Parse(m, NumberStyles.Float, K), t, K);
        }
        catch { return Varsayilan(t); }
    }
}
