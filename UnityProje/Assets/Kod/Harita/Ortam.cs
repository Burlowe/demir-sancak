using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Hava ve gun saati: gunes/ay isigi, gok, bulut, sis, islaklik, kar, yagis, ruzgar ve renk duzeltme.
/// hava: 0 acik, 1 bulutlu, 2 yagmur, 3 sis, 4 kar.
/// </summary>
public static class Ortam
{
    public static int hava;
    public static float saat = -1;
    public static readonly string[] HavaAd = { "Açık", "Bulutlu", "Yağmurlu", "Sisli", "Karlı" };

    /// <summary>0 gunduz, 1 zifiri: mesaleler ve atesler buna gore parlar.</summary>
    public static float karanlik;
    /// <summary>Su anki yagis (0-1). kar: tanecik kar mi yagmur mu.</summary>
    public static float yagis;
    public static bool yagisKar;
    /// <summary>Soguk hava: nefes bugusu gorunur.</summary>
    public static bool soguk;
    /// <summary>Son kurulan durum (OrtamSurucu gecisleri icin).</summary>
    public static OrtamDurum durum;

    static OrtamSurucu surucu;

    /// <summary>Sahne acildiktan sonra isik, gok, sis, yagis ve islakligi kurar. gunSaati &lt; 0: sahnenin kendi saati; hava_ &lt; 0: sahnenin kendi havasi.</summary>
    public static void Uygula(int hava_, float gunSaati, int kultur) => Kur(hava_, gunSaati, 0);

    /// <summary>Verilen surede (sn) yeni havaya/saate yumusakca gecer.</summary>
    public static void Gecis(int hava_, float gunSaati, float sure) => Kur(hava_, gunSaati, Mathf.Max(.1f, sure));

    static void Kur(int hava_, float gunSaati, float sure)
    {
        var h = Object.FindAnyObjectByType<HaritaBilgi>();
        if (!h || !h.set)
        {
            hava = hava_;
            saat = gunSaati;
            return;
        }
        hava = hava_ < 0 ? h.ortam.hava : hava_;
        saat = gunSaati < 0 ? h.ortam.saat : gunSaati % 24;
        var yeni = OrtamDurum.Hesapla(h.ortam, hava, saat, Yilbasi.Acik);
        if (!surucu || surucu.harita != h) surucu = OrtamSurucu.Yarat(h);
        surucu.Gec(yeni, sure);
        h.ortamSes = SesAnahtari(h.ortam, h.ortamSes, yeni);
        Ses.Ortam(h.ortamSes, yeni.yagmur > .2f ? .6f : .5f);
    }

    static string SesAnahtari(OrtamAyar a, string sahne, OrtamDurum d)
    {
        if (d.yagmur > .2f) return "ortam_yagmur";
        if (sahne == "ortam_kale" && d.gece < .5f) return sahne;
        if (d.gece > .5f) return "ortam_gece";
        switch (a.iklim)
        {
            case OrtamAyar.Iklim.Kar: return "ortam_kar";
            case OrtamAyar.Iklim.Bozkir: return "ortam_bozkir";
            case OrtamAyar.Iklim.Orman: return "ortam_orman";
            default: return d.kar > .5f ? "ortam_kar" : "ortam_ova";
        }
    }
}
