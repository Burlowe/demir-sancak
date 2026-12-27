using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sefer ekranlarinin ortak kucuk parcalari: asker simgesi, arma, deger satiri, sure ve saat yazilari.</summary>
public static class Parca
{
    static readonly string[] sinif = { "s_hafif", "s_agir", "s_mizrak", "s_okcu", "s_suvari", "s_atliokcu", "s_sancak", "s_komutan" };
    public static string SinifSimge(Sinif s) => sinif[(int)s];
    public static readonly string[] YerTurAd = { "Şehir", "Kale", "Köy" };
    public static readonly string[] YetenekAd = { "Yakın dövüş", "Okçuluk", "Binicilik", "Liderlik", "Ticaret", "Dayanıklılık" };
    public static readonly string[] YapiAd = { "Surlar", "Kapı", "Okçu kulesi", "Kışla", "Ambar" };
    public static readonly string[] HavaAd = { "Açık", "Bulutlu", "Yağmurlu", "Sisli", "Karlı" };
    public static readonly string[] GorevAd = { "Haydut avı", "Köy koruma", "Kervan eskortu", "Kamp temizleme", "Komutan yenme", "Erzak ulaştırma", "Kale savunması" };
    static readonly string[] Mevsim = { "İlkbahar", "Yaz", "Sonbahar", "Kış" };
    public static readonly Color[] OlayRenk = { UI.Krem, UI.Yesil, UI.Kirmizi, new Color(.95f, .62f, .40f), UI.Altin, UI.Mavi, UI.Altin, UI.Altin };

    public static string Sure(double saat)
    {
        if (saat < 1) return "1 saatten az";
        int g = (int)(saat / 24), s = (int)(saat % 24);
        return g == 0 ? $"{s} saat" : s == 0 || g > 4 ? $"{g} gün" : $"{g} gün {s} saat";
    }

    public static string Saat(float s) => $"{(int)s:00}:{(int)(s % 1 * 60) / 10 * 10:00}";
    /// <summary>90 gunluk mevsimler; sefer ilkbaharda baslar.</summary>
    public static string MevsimAd(int gun) => Mevsim[(gun - 1) / 90 % 4];
    public static string GunSimge(float s) => s < 5 || s >= 21 ? "ik_gece" : s < 7.5f || s >= 18.5f ? "ik_safak" : "ik_gun";
    public static string OynananSure(double sn) => sn < 3600 ? $"{(int)(sn / 60)} dk" : $"{(int)(sn / 3600)} sa {(int)(sn % 3600 / 60)} dk";

    public static Image Arma(Transform e, Sancak s, float x, float y, float boy)
    {
        var i = UI.Resim(UI.K(e, "arma", x, y, boy, boy), null);
        i.sprite = SancakUret.Arma(s);
        i.preserveAspect = true;
        return i;
    }

    /// <summary>Asker turunun simgesi: koyu yuva, sinif isareti ve kademe yildizlari.</summary>
    public static RectTransform Asker(Transform e, string tip, float x, float y, float boy)
    {
        var r = UI.K(e, "asker", x, y, boy, boy);
        var z = UI.Resim(r, "yuva", null, true, true);
        var im = UI.Resim(UI.Dolu(r, "simge", boy * .17f, boy * .24f, boy * .17f, boy * .12f), null);
        im.preserveAspect = true;
        AskerKoy(r, tip);
        return r;
    }

    static readonly Color[] kulturRenk = { new Color(.66f, .78f, .98f), new Color(.98f, .66f, .52f), new Color(.66f, .90f, .72f), new Color(.80f, .74f, .66f) };

    public static void AskerKoy(RectTransform r, string tip)
    {
        var t = Askerler.Bul(tip);
        var im = r.GetChild(0).GetComponent<Image>();
        im.sprite = t != null ? UI.S(SinifSimge(t.sinif)) : null;
        im.color = t != null ? kulturRenk[Mathf.Clamp(t.kultur, 0, 3)] : Color.clear;
        for (int i = r.childCount - 1; i >= 1; i--) { var c = r.GetChild(i).gameObject; c.transform.SetParent(null); UnityEngine.Object.Destroy(c); }
        if (t == null) return;
        float boy = r.sizeDelta.x, yb = boy * .17f, w = t.kademe * yb;
        for (int i = 0; i < t.kademe; i++) UI.Simge(r, "ik_yildiz", (boy - w) / 2 + i * yb, boy * .755f, yb, UI.Altin);
        IpucuBag.Bagla(r.gameObject, () => AskerIpucu(tip));
    }

    public static IpucuVeri AskerIpucu(string tip)
    {
        var t = Askerler.Bul(tip);
        if (t == null) return null;
        var b = t.b;
        string silah = "";
        foreach (var s in b.silah[0]) { var q = Tanimlar.Silah(s); if (q != null) silah += (silah == "" ? "" : ", ") + q.ad; }
        string m = $"{UI.B("Can", UI.Soluk)}  {b.can:0}    {UI.B("Beceri", UI.Soluk)}  {b.beceri * 100:0}    {UI.B("Cesaret", UI.Soluk)}  {b.cesaret:0}\n"
            + $"{UI.B("Zırh", UI.Soluk)}  kafa {b.zirh[0]:0}, gövde {b.zirh[1]:0}, kol {b.zirh[2]:0}, bacak {b.zirh[3]:0}\n"
            + $"{UI.B("Silah", UI.Soluk)}  {silah}\n{UI.B("Maaş", UI.Soluk)}  günde {t.maas:0.#} altın\n{UI.B(b.aciklama, UI.Soluk)}";
        return new IpucuVeri { baslik = t.ad, alt = $"{Tanimlar.SinifAd[(int)t.sinif]} · {Tanimlar.KrallikKisa[Mathf.Clamp(t.kultur, 0, 3)]} · {t.kademe}. kademe", metin = m };
    }

    /// <summary>Solda soluk ad, sagda deger.</summary>
    public static TextMeshProUGUI Satir(Transform e, string ad, string deger, float x, float y, float w, Color? c = null, float yb = 20, bool parsomen = false)
    {
        UI.Y(e, ad, yb, x, y, w * .58f, yb * 1.45f, TextAlignmentOptions.Left, parsomen ? UI.MurekkepSoluk : UI.Soluk);
        return UI.Y(e, deger, yb + 1, x + w * .42f, y, w * .58f, yb * 1.45f, TextAlignmentOptions.Right, c ?? (parsomen ? UI.Murekkep : UI.Krem), true);
    }

    /// <summary>Simge + yazi.</summary>
    public static TextMeshProUGUI Simgeli(Transform e, string simge, string m, float x, float y, float w, float yb = 20, Color? sc = null, Color? c = null)
    {
        UI.Simge(e, simge, x, y + yb * .12f, yb * 1.25f, sc ?? UI.Altin);
        return UI.Y(e, m, yb, x + yb * 1.6f, y, w - yb * 1.6f, yb * 1.5f, TextAlignmentOptions.Left, c ?? UI.Krem);
    }

    /// <summary>Iki tarafin gucunu tek cubukta karsilastirir.</summary>
    public static void GucCubugu(Transform e, float x, float y, float w, float h, float biz, float onlar, Color a, Color b)
    {
        var r = UI.K(e, "guc", x, y, w, h);
        UI.Resim(r, "cubuk_zemin", null, true);
        float o = biz / Mathf.Max(.01f, biz + onlar);
        var sol = UI.Dolu(r, "biz", 3, 3, 3, 3);
        sol.anchorMax = new Vector2(o, 1);
        sol.offsetMax = new Vector2(0, -3);
        UI.Resim(sol, "cubuk_dolu", a);
        var sag = UI.Dolu(r, "onlar", 3, 3, 3, 3);
        sag.anchorMin = new Vector2(o, 0);
        sag.offsetMin = new Vector2(0, 3);
        UI.Resim(sag, "cubuk_dolu", b);
        var c = UI.R(r, "cizgi", new Vector2(o, .5f), Vector2.zero, new Vector2(3, h + 6), new Vector2(.5f, .5f));
        UI.Resim(c, null, UI.Altin);
    }

    /// <summary>Koyu renkli sancaklar da koyu zeminde secilsin diye aydinlatir.</summary>
    public static Color Parlak(string hex)
    {
        var c = SancakUret.Renk(hex);
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(h, Mathf.Min(s, .78f), Mathf.Max(v, .68f));
    }

    /// <summary>Kayit ozeti; gun baska yerde yazildigi icin metinden cikarilir.</summary>
    public static string KayitOzeti(KayitBilgi b) => (b.ozet ?? "").Replace($"Gün {b.gun} · ", "");

    /// <summary>Dar sutunlar icin devlet adi: "Kartalyuva Krallığı" -> "Kartalyuva".</summary>
    public static string DevletKisa(Devlet d)
    {
        string s = d.kisa ?? d.ad ?? "";
        foreach (var e in new[] { " Krallığı", " Hanlığı", " Beyliği" }) if (s.Length > e.Length && s.EndsWith(e)) return s.Substring(0, s.Length - e.Length);
        return s;
    }

    /// <summary>Koyu zeminde okunacak yazi rengi: sancak renginin acik tonu.</summary>
    public static Color DevletYazi(int id) => Color.Lerp(DevletRenk(id), Color.white, .42f);

    public static Color DevletRenk(int id)
    {
        var d = MotorKapi.M.D.devletler[id];
        return Parlak(d.sancak.renkA);
    }

    public static List<AskerYigin> Birlestir(IEnumerable<List<AskerYigin>> l)
    {
        var r = new List<AskerYigin>();
        foreach (var k in l)
            foreach (var a in k)
            {
                var q = r.Find(z => z.tip == a.tip);
                if (q == null) r.Add(new AskerYigin(a.tip, a.saglam, a.yarali));
                else { q.saglam += a.saglam; q.yarali += a.yarali; }
            }
        r.Sort((a, b) => (Askerler.Bul(b.tip)?.guc ?? 0).CompareTo(Askerler.Bul(a.tip)?.guc ?? 0));
        return r;
    }

    /// <summary>"12 ağır, 8 okçu" gibi sinif ozeti.</summary>
    public static string SinifOzet(List<AskerYigin> l)
    {
        var n = new int[8];
        foreach (var a in l) { var t = Askerler.Bul(a.tip); if (t != null) n[(int)t.sinif] += a.Toplam; }
        string s = "";
        for (int i = 0; i < 6; i++) if (n[i] > 0) s += (s == "" ? "" : ", ") + n[i] + " " + Tanimlar.SinifAd[i].ToLower(UI.Tr);
        return s == "" ? "Asker yok" : s;
    }

    /// <summary>Ince liste satiri arka plani; tiklaninca secilir.</summary>
    public static Image Kart(Transform e, float w, float h) => UI.Resim(UI.K(e, "satir", 0, 0, w, h), "kart", null, true, true);
    public static void Sec(Image k, bool s) { var y = UI.S(s ? "kart_secili" : "kart"); if (k.sprite != y) k.sprite = y; }
}
