using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Yalniz cevreyi olcen ve goruntuleyen test: askerler gizlenir, sabit kameralardan ekran karti suresi, ucgen sayisi ve kare alinir.
/// Kullanim: -cevretest Ova,Kale:hava=2:saat=14:ek=yagmur [-kare klasor] [-grafik 0-3] [-kam x,y,z,hx,hy,hz,...] [-olc 1] [-hava 0-4] [-saat 0-24] [-kultur 0-2] [-asker 1]
/// </summary>
public class CevreTest : MonoBehaviour
{
    static readonly Dictionary<string, string> bayrak = new Dictionary<string, string>();

    /// <summary>Sahne basina varsayilan kameralar: konum + bakis noktasi.</summary>
    static readonly Dictionary<string, float[]> kameralar = new Dictionary<string, float[]>
    {
        { "Ova", new[] { 3f, 4.6f, -72, 0, 3, -84, 45, 16, -60, 0, 4, 0, 0, 3.2f, -20, 0, 2.2f, 40 } },
        { "Gecit", new[] { 2f, 14, -26, 10, 4, 34, 8, 9, -74, 0, 3, -100, 4, 4, 14, -4, 3, 60 } },
        { "Kale", new[] { 40f, 14, -70, 0, 5, 10, 2, 22, -10, 4, 2, 24, 30, 8, -24, 10, 6, 0 } },
        { "Talim", new[] { -14f, 5, -16, 0, 1, 0, 0, 2.2f, -12, 0, 1.4f, 10 } },
    };

    int hata;
    string klasor = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Ilk()
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length; i++)
        {
            if (!a[i].StartsWith("-")) continue;
            bool deger = i + 1 < a.Length && (!a[i + 1].StartsWith("-") || char.IsDigit(a[i + 1].Length > 1 ? a[i + 1][1] : 'x'));
            bayrak[a[i].Substring(1)] = deger ? a[i + 1] : "1";
        }
        if (!bayrak.ContainsKey("cevretest")) return;
        Ayarlar.testte = true;
        if (bayrak.TryGetValue("grafik", out var g)) Ayarlar.grafik = int.Parse(g);
        var o = new GameObject("CevreTest");
        DontDestroyOnLoad(o);
        o.AddComponent<CevreTest>();
    }

    static float Say(string k, float yoksa) => bayrak.TryGetValue(k, out var s) ? float.Parse(s, CultureInfo.InvariantCulture) : yoksa;

    IEnumerator Start()
    {
        Application.logMessageReceived += HataSay;
        bayrak.TryGetValue("kare", out klasor);
        klasor ??= "";
        yield return new WaitForSecondsRealtime(1.5f);
        if (bayrak.ContainsKey("kayittest")) KayitSina();
        foreach (var s in bayrak["cevretest"].Split(',')) yield return Sahne(Secenek(s));
        Debug.Log($"TEST cevre bitti, hata {hata}");
        Application.Quit(hata > 0 ? 3 : 0);
    }

    /// <summary>Ilk acilis (OtoSec), kaydet ve geri oku. Bilgisayardaki gercek kayit sonunda eski haline getirilir.</summary>
    void KayitSina()
    {
        const System.Reflection.BindingFlags G = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        string[] tam = { "g2_duzey", "g2_golge", "g2_cim", "g2_efekt", "g2_ao", "g2_kenar", "g2_model", "g2_yukseltici", "tersY", "vsync", "tam", "yardim", "sars" }, kesir = { "sg", "sm", "se", "fare", "olcek" };
        var eskiTam = tam.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : (int?)null).ToArray();
        var eskiKesir = kesir.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetFloat(k) : (float?)null).ToArray();
        var okundu = typeof(Ayarlar).GetField("okundu", G);
        int grafik = Ayarlar.grafik;
        string Ozet() => $"{Ayarlar.DuzeyAdi} golge {Ayarlar.golge} cim {Ayarlar.cim} efekt {Ayarlar.efekt} ao {Ayarlar.ao} kenar {Ayarlar.kenar} model {Ayarlar.model} olcek {Ayarlar.goruntuOlcek:F2} yukseltici {Ayarlar.yukseltici}";
        foreach (var k in tam.Take(8)) PlayerPrefs.DeleteKey(k);
        Ayarlar.testte = false;
        okundu.SetValue(null, false);
        Ayarlar.Oku();
        Debug.Log("TEST kayit ilk acilis: " + Ozet());
        Ayarlar.cim = 1;
        Ayarlar.goruntuOlcek = .77f;
        Ayarlar.OzelYap();
        Ayarlar.Yaz();
        string yazilan = Ozet();
        Ayarlar.grafik = 0;
        Ayarlar.Hazir(0);
        okundu.SetValue(null, false);
        Ayarlar.Oku();
        Debug.Log($"TEST kayit geri okuma {(Ozet() == yazilan ? "GECTI" : "KALDI")}: {Ozet()}");
        for (int i = 0; i < tam.Length; i++) if (eskiTam[i] is int t) PlayerPrefs.SetInt(tam[i], t); else PlayerPrefs.DeleteKey(tam[i]);
        for (int i = 0; i < kesir.Length; i++) if (eskiKesir[i] is float f) PlayerPrefs.SetFloat(kesir[i], f); else PlayerPrefs.DeleteKey(kesir[i]);
        PlayerPrefs.Save();
        Ayarlar.testte = true;
        Ayarlar.goruntuOlcek = 1;
        Ayarlar.Hazir(grafik);
    }

    readonly List<string> gecici = new List<string>();

    /// <summary>"Ova:hava=2:saat=14:ek=yagmur:yilbasi=1" -> sahne adi; secenekler yalniz o sahne icin gecerlidir.</summary>
    string Secenek(string s)
    {
        foreach (var g in gecici) bayrak.Remove(g);
        gecici.Clear();
        var p = s.Split(':');
        for (int i = 1; i < p.Length; i++)
        {
            int e = p[i].IndexOf('=');
            string k = p[i].Substring(0, e);
            bayrak[k] = p[i].Substring(e + 1);
            gecici.Add(k);
        }
        if (bayrak.TryGetValue("yilbasi", out var y)) Yilbasi.Acik = y == "1";
        else Yilbasi.Acik = false;
        return p[0];
    }

    void HataSay(string m, string iz, LogType t)
    {
        if (t == LogType.Log || t == LogType.Warning) return;
        if (hata++ < 10) Debug.Log("TEST HATA " + m + " @ " + iz.Split('\n').FirstOrDefault());
    }

    IEnumerator Sahne(string ad)
    {
        var m = MacAyar.I;
        m.mod = ad.StartsWith("Kale") ? Mod.Kusatma : ad == "Talim" ? Mod.Duello : Mod.Meydan;
        for (int t = 0; t < 2; t++) m.ordu[t] = MacAyar.Doldur(m.kr[t], (int)Say("butce", 700), 0);
        KarakterKur.Bosalt();
        SceneManager.LoadScene(ad);
        yield return null;
        yield return null;
        if (bayrak.ContainsKey("hava") || bayrak.ContainsKey("saat"))
            Ortam.Uygula((int)Say("hava", 0), Say("saat", -1), (int)Say("kultur", 0));
        if (Savas.I)
        {
            if (Say("asker", 0) < 1) AskerGizle();
            Savas.I.enabled = false;
        }
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false;
        yield return new WaitForSecondsRealtime(1.2f);
        if (bayrak.TryGetValue("deger", out var dg)) foreach (var a in dg.Split(';')) DegerYaz(a);
        var h = FindAnyObjectByType<HaritaBilgi>();
        float[] k = kameralar.TryGetValue(ad, out var v) ? v : null;
        if (bayrak.TryGetValue("kam", out var ks)) k = ks.Split(',', '|').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        k ??= Varsayilan(h);
        if (bayrak.TryGetValue("gecis", out var gc))
        {
            // hava ve saat gecisi: ortasinda ve sonunda kare
            var g = gc.Split('|').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            Ortam.Gecis((int)g[0], g[1], g[2]);
            Vector3 q = new Vector3(k[0], k[1], k[2]), r = new Vector3(k[3], k[4], k[5]);
            yield return new WaitForSecondsRealtime(g[2] * .5f);
            yield return Kare(ad, 0, q, r);
            yield return new WaitForSecondsRealtime(g[2] * .7f);
            yield return Kare(ad, 1, q, r);
            yield break;
        }
        for (int i = 0; i + 5 < k.Length; i += 6)
        {
            var p = new Vector3(k[i], k[i + 1], k[i + 2]);
            var b = new Vector3(k[i + 3], k[i + 4], k[i + 5]);
            yield return Kare(ad, i / 6, p, b);
        }
    }

    /// <summary>
    /// Derlemeden ince ayar: "CimCizici.mat._Boy=.3", "genel._DS_Kar=.5", "durum.sis=.002", "arazi._CimUzak=60".
    /// Vektorler dik cizgiyle: "durum.ufuk=.4|.5|.6|1".
    /// </summary>
    static void DegerYaz(string a)
    {
        const System.Reflection.BindingFlags G = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        int e = a.IndexOf('=');
        if (e < 0) return;
        var y = a.Substring(0, e).Trim().Split('.');
        var d = a.Substring(e + 1).Split('|').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        var v = new Vector4(d[0], d.Length > 1 ? d[1] : 0, d.Length > 2 ? d[2] : 0, d.Length > 3 ? d[3] : 1);
        if (y[0] == "genel")
        {
            if (d.Length > 1) Shader.SetGlobalVector(y[1], v);
            else Shader.SetGlobalFloat(y[1], d[0]);
            return;
        }
        if (y[0] == "ayar")
        {
            var f = typeof(Ayarlar).GetField(y[1]);
            f.SetValue(null, f.FieldType == typeof(int) ? (int)d[0] : (object)d[0]);
            Ayarlar.Uygula();
            return;
        }
        if (y[0] == "durum")
        {
            var s = FindAnyObjectByType<OrtamSurucu>();
            var f = typeof(OrtamSurucu).GetField("su", G);
            object su = f.GetValue(s);
            var alan = typeof(OrtamDurum).GetField(y[1], G);
            alan.SetValue(su, alan.FieldType == typeof(Color) ? new Color(v.x, v.y, v.z, 1) : alan.FieldType == typeof(Vector3) ? (Vector3)v : (object)d[0]);
            f.SetValue(s, su);
            typeof(OrtamSurucu).GetMethod("Isle", G).Invoke(s, null);
            return;
        }
        Material m = null;
        if (y[0] == "arazi") m = FindAnyObjectByType<Terrain>().materialTemplate;
        else if (y[0] == "cevre") m = Varliklar.I.cevreMat;
        else
        {
            var t = typeof(CevreTest).Assembly.GetType(y[0]);
            var o = FindAnyObjectByType(t);
            m = t.GetField(y[1], G).GetValue(o) as Material;
            y[1] = y[2];
        }
        if (d.Length > 1) m.SetVector(y[1], v);
        else m.SetFloat(y[1], d[0]);
    }

    static float[] Varsayilan(HaritaBilgi h)
    {
        var t = h.tanitimKamera;
        Vector3 a = h.us0.position, b = h.us1.position, y = (b - a).normalized;
        Vector3 p1 = a + y * 6 + Vector3.up * 2.4f, p2 = b - y * 6 + Vector3.up * 2.4f, f = t.position + t.forward * 30;
        return new[] { t.position.x, t.position.y, t.position.z, f.x, f.y, f.z, p1.x, p1.y, p1.z, b.x, b.y + 2, b.z, p2.x, p2.y, p2.z, a.x, a.y + 2, a.z };
    }

    static void AskerGizle()
    {
        foreach (var s in Savas.I.hepsi) if (s) s.gameObject.SetActive(false);
        foreach (var b in Savas.I.atlar) if (b) b.gameObject.SetActive(false);
    }

    IEnumerator Kare(string sahne, int no, Vector3 p, Vector3 b)
    {
        var kt = KameraTakip.I.transform;
        kt.SetPositionAndRotation(p, Quaternion.LookRotation(b - p));
        KameraTakip.I.enabled = false;
        for (int i = 0; i < 40; i++) yield return null;
        if (Say("olc", 0) > 0) yield return Olc(sahne, no);
        if (klasor == "") yield break;
        Directory.CreateDirectory(klasor);
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(klasor, $"{sahne}{(bayrak.TryGetValue("ek", out var ek) ? "_" + ek : "")}_{no}.png"), t.EncodeToPNG());
        Destroy(t);
    }

    IEnumerator Olc(string sahne, int no)
    {
        var sayac = new[] { "Triangles Count", "Vertices Count", "Draw Calls Count", "SetPass Calls Count", "Shadow Casters Count" };
        var r = sayac.Select(a => ProfilerRecorder.StartNew(ProfilerCategory.Render, a, 1)).ToArray();
        var ft = new FrameTiming[1];
        var gpu = new List<double>();
        var ana = new List<double>();
        var cizim = new List<double>();
        for (int i = 0; i < 260; i++)
        {
            FrameTimingManager.CaptureFrameTimings();
            yield return null;
            if (i < 40 || FrameTimingManager.GetLatestTimings(1, ft) == 0) continue;
            gpu.Add(ft[0].gpuFrameTime);
            ana.Add(ft[0].cpuMainThreadFrameTime);
            cizim.Add(ft[0].cpuRenderThreadFrameTime);
        }
        string Orta(List<double> l) => l.Count == 0 ? "-" : l.OrderBy(x => x).ElementAt(l.Count / 2).ToString("F2", CultureInfo.InvariantCulture);
        string sy = string.Join(" ", r.Select((q, i) => sayac[i].Replace(" Count", "") + "=" + q.LastValue));
        Debug.Log($"TEST cevre {sahne}_{no} grafik {Ayarlar.grafik}: gpu {Orta(gpu)} ana {Orta(ana)} cizim {Orta(cizim)} ms, bitki {BitkiCizici.sure:F2} cim {CimCizici.sure:F2} | {sy}");
        foreach (var q in r) q.Dispose();
    }
}
