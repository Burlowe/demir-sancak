using System.Collections.Generic;
using UnityEngine;

/// <summary>Seferdeki esya tanimi. savasId: Tanimlar'daki silah/zirh/binek kimligi.</summary>
public class EsyaT { public string id, ad, aciklama, savasId, ikon; public EsyaTur tur; public int fiyat; public float agirlik; public int kultur = -1; public int kademe; }

/// <summary>Butun esyalar tek listede. Kimlikler: s:kilic_a (silah/kalkan), m: migfer, g: govde, b: bacak, e: eldiven, p: pelerin, a: at; mal:demir, erzak.</summary>
public static class Esyalar
{
    public static readonly List<EsyaT> Hepsi = new List<EsyaT>(); static readonly Dictionary<string, EsyaT> h = new Dictionary<string, EsyaT>();
    public static EsyaT Bul(string id) => h.TryGetValue(id ?? "", out var r) ? r : null;
    /// <summary>Ticaret mallari: kimlik, ad, taban fiyat, aciklama</summary>
    public static readonly (string id, string ad, int fiyat, string ac)[] Mallar = { ("bugday", "Buğday", 18, "Her ordu ekmek yer. Aldermark ovasında ucuzdur."), ("tuz", "Tuz", 34, "Eti ve balığı saklar; dağlarda pahalıdır."), ("balik", "Kurutulmuş Balık", 24, "Kuzey kıyısının ekmeği."), ("odun", "Kereste", 20, "Surların ve gemilerin kemiği."), ("demir", "Demir Külçe", 52, "Silah ustaları kapışır."), ("kurk", "Kürk", 74, "Soğukta altın, sıcakta gösteriş."), ("deri", "İşlenmiş Deri", 40, "Bozkırdan çıkar, her yerde aranır."), ("yun", "Yün", 28, "Dokuma tezgâhlarını döndürür."), ("kumas", "İpekli Kumaş", 96, "Aldenhal dokuması. Uzakta iki katına gider."), ("at", "Yük Atı", 150, "Orduyu hızlandırır; pazarı bozkırdadır.") };
    static void Ek(EsyaT e) { Hepsi.Add(e); h[e.id] = e; }
    static int Yuv(float f) => Mathf.Max(5, Mathf.RoundToInt(f / 5) * 5);
    static Esyalar()
    {
        foreach (var t in Tanimlar.Silahlar)
        {
            if (t.id == "yumruk" || t.id == "sancak" || t.id == "kar_topu") continue; float f; if (t.tip == SilahTip.Kalkan) f = t.kalkanCan * .55f; else if (t.Menzilli) f = t.tip == SilahTip.Firlat ? 60 : 60 + (t.saplama - 28) * 9 + (1.2f - t.gerSure) * 60; else f = 20 + Mathf.Pow(Mathf.Max(t.savurma, t.saplama) * t.hiz, 1.35f) * 1.15f * (t.tip == SilahTip.CiftEl ? .75f : 1) + (t.uzun - .5f) * 60; if (t.id == "kilic_sancak") f = 1600; if (t.kr == 3) f *= .5f;
            Ek(new EsyaT { id = "s:" + t.id, ad = t.ad, aciklama = t.aciklama, savasId = t.id, ikon = "i_" + t.mesh, tur = t.tip == SilahTip.Kalkan ? EsyaTur.Kalkan : EsyaTur.Silah, fiyat = Yuv(f), agirlik = t.agirlik, kultur = t.kr, kademe = f < 90 ? 1 : f < 170 ? 2 : f < 300 ? 3 : 4 });
        }
        void Z(List<ZirhT> l, string on, EsyaTur tur, float k) { foreach (var z in l) { if (z.parca == null || z.parca.Length == 0) continue; if (z.id == "ciplak") continue; float p = z.kafa * 1.0f + z.govde * 1.15f + z.kol * .8f + z.bacak * .9f, f = 8 + Mathf.Pow(p, 1.45f) * k; if (z.id == "tac") f = 2500; Ek(new EsyaT { id = on + z.id, ad = z.ad, savasId = z.id, ikon = "z_" + z.parca[0], tur = tur, fiyat = Yuv(f), agirlik = z.agirlik, kultur = z.kr, kademe = f < 70 ? 1 : f < 220 ? 2 : f < 480 ? 3 : 4, aciklama = z.agirlik > 12 ? "Ağır, ama hayat kurtarır." : z.agirlik > 4 ? "Dengeli koruma." : "Hafif; hareketi kısıtlamaz." }); } }
        Z(Tanimlar.Migferler, "m:", EsyaTur.Migfer, 1.15f); Z(Tanimlar.Govdeler, "g:", EsyaTur.Govde, 1.25f); Z(Tanimlar.Bacaklar, "b:", EsyaTur.Bacak, 1.1f); Z(Tanimlar.Eldivenler, "e:", EsyaTur.Eldiven, 1.6f); Ek(new EsyaT { id = "p:pelerin", ad = "Komutan Pelerini", savasId = "ek_pelerin", ikon = "z_ek_pelerin", tur = EsyaTur.Pelerin, fiyat = 120, agirlik = 1.2f, kademe = 2, aciklama = "Kürk yakalı, sancağının renginde. Askerlerin seni uzaktan tanır." });
        foreach (var b in Tanimlar.Binekler) if (b.id != "yok") Ek(new EsyaT { id = "a:" + b.id, ad = b.ad, savasId = b.id, ikon = "z_at_" + b.id, tur = EsyaTur.Binek, fiyat = Yuv(b.can * 1.1f + (b.hiz - 10) * 60 + b.zirh * 14), agirlik = 0, kultur = b.kr, kademe = b.zirh > 10 ? 4 : 2, aciklama = $"Can {b.can:0} · Hız {b.hiz * 3.6f:0} km/s · Çeviklik %{b.manevra * 100:0} · Zırh {b.zirh:0}" });
        foreach (var (id, ad, f, ac) in Mallar) Ek(new EsyaT { id = "mal:" + id, ad = ad, tur = EsyaTur.Mal, fiyat = f, agirlik = 10, ikon = "mal_" + id, aciklama = ac }); Ek(new EsyaT { id = "erzak", ad = "Erzak", tur = EsyaTur.Erzak, fiyat = 9, agirlik = 5, ikon = "mal_erzak", aciklama = "On askeri bir gün doyurur." });
    }
    public static int Fiyat(Esya e) { var t = Bul(e.id); return t == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(t.fiyat * (t.tur == EsyaTur.Mal || t.tur == EsyaTur.Erzak ? 1 : Tanimlar.KaliteFiyat[Mathf.Clamp(e.kalite, 0, 4)]))); }
    public static string Ad(Esya e) { var t = Bul(e.id); if (t == null) return "?"; return t.tur == EsyaTur.Mal || t.tur == EsyaTur.Erzak || e.kalite == 1 ? t.ad : (Tanimlar.KaliteAd[Mathf.Clamp(e.kalite, 0, 4)] + " " + t.ad).Trim(); }
    /// <summary>Kusanilan esyalardan savas donanimi uretir.</summary>
    public static DonanimSecimi Donanim(Karakter k)
    {
        var d = new DonanimSecimi { kafa = k.kafa, sac = k.sac, sakal = k.sakal, sacRenk = k.sacRenk, tenRenk = k.tenRenk, migfer = "yok", govde = "tunik", bacak = "kumas", eldiven = "ciplak", pelerin = "", binek = "yok", silahlar = new[] { "", "", "", "" } }; string S(int y) { var e = k.kusanilan[y]; if (e == null) return null; d.kalite[y] = e.kalite; return Bul(e.id)?.savasId; }
        for (int i = 0; i < 4; i++) d.silahlar[i] = S(i) ?? ""; d.migfer = S(Karakter.MIGFER) ?? "yok"; d.govde = S(Karakter.GOVDE) ?? "tunik"; d.bacak = S(Karakter.BACAK) ?? "kumas"; d.eldiven = S(Karakter.ELDIVEN) ?? "ciplak"; d.pelerin = S(Karakter.PELERIN) ?? ""; d.binek = S(Karakter.BINEK) ?? "yok"; bool var_ = false; for (int i = 0; i < 4; i++) { var t = Tanimlar.Silah(d.silahlar[i]); if (t != null && t.tip != SilahTip.Kalkan) var_ = true; } if (!var_) { for (int i = 0; i < 4; i++) if (d.silahlar[i] == "") { d.silahlar[i] = "yumruk"; break; } } return d;
    }
}
