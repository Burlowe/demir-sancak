using UnityEngine;

/// <summary>Savas arayuzunun okudugu ek savas alanlari icin ince uyarlayici: taraf adi, sancagi, morali, yedegi, durus ve kar topu.</summary>
public static class SavasVeri
{
    static TarafGirdi Taraf(Savas s, int t) => s.ayar.sefer != null && s.ayar.sefer.taraf != null && t < s.ayar.sefer.taraf.Length ? s.ayar.sefer.taraf[t] : null;

    public static Sancak Sancak(Savas s, int t)
    {
        var g = Taraf(s, t);
        if (g != null && g.sancak != null) return g.sancak;
        return s.ordular[t].sancak ?? SancakTasarim.Kultur(s.ayar.kr[t]);
    }

    public static string Ad(Savas s, int t)
    {
        var g = Taraf(s, t);
        if (g != null && !string.IsNullOrEmpty(g.ad)) return g.ad;
        return Tanimlar.KrallikAd[Mathf.Clamp(s.ayar.kr[t], 0, 3)];
    }

    /// <summary>Taraf rengi; iki taraf ayni renkteyse dusman kizila calar.</summary>
    public static Color Renk(Savas s, int t)
    {
        var c = Parca.Parlak(Sancak(s, t).renkA);
        if (t == 0) return c;
        var b = Parca.Parlak(Sancak(s, 0).renkA);
        return Mathf.Abs(c.r - b.r) + Mathf.Abs(c.g - b.g) + Mathf.Abs(c.b - b.b) < .3f ? UI.Kirmizi : c;
    }

    public static float Moral(Birlik b) => Mathf.Clamp01(b.moralOrt / 100);
    public static float Moral(Ordu o) => Mathf.Clamp01(o.moralOrt / 100);
    public static int Yedek(Ordu o) => o.yedek;
    public static float Denge(Savasci p) => Mathf.Clamp01(p.denge / 100);
    public static bool KarTopuMod(Savas s) => s.KarTopuMu;
    public static bool KarTopuVar(Savas s) => Yilbasi.Acik || s.KarTopuMu;
    /// <summary>Kamp baskini, koy savunmasi gibi savaslarda ilerleme hedefi (yoksa false).</summary>
    public static bool Hedef(Savas s, out string ad, out float oran, out bool iyi)
    {
        var h = s.hedef;
        ad = h?.Ad;
        oran = h != null ? h.Oran : 0;
        iyi = h == null || h.Iyi;
        return !string.IsNullOrEmpty(ad);
    }

    /// <summary>0: hazir, 1: yeni atildi.</summary>
    public static float KarTopuBekle(OyuncuKontrol k) => Mathf.Clamp01(k.karTopuBekle / 1.2f);
}
