using System.Collections.Generic;

/// <summary>
/// Silahin dovus karakteri. Tanimlar'daki sayilar (hasar, hiz, uzunluk) silahin gucunu, buradakiler nasil kullanilmasi gerektigini anlatir:
/// kilic akar ve karsilar, balta kalkan boler, topuz durusu yikar, mizrak uzakta tutar, bicak arkadan bitirir.
/// </summary>
public class SilahKimlik
{
    /// <summary>Kalkana verilen hasar carpani.</summary>
    public float kalkanK = 1;
    /// <summary>Durus (denge) hasari carpani; SilahT.denge ile carpilir.</summary>
    public float durusK = 1;
    /// <summary>Bu uzakliktan (govdeden govdeye, metre) yakinda vurus zayiflar.</summary>
    public float yakinSinir;
    public float yakinK = 1;
    /// <summary>Namlunun en etkili bolumu: dipten uca oran.</summary>
    public float tatliA = .30f, tatliB = 1;
    /// <summary>Ata ve atliya hasar carpani.</summary>
    public float atliK = 1;
    /// <summary>Zincirleme vurusta hazirlik suresi carpani.</summary>
    public float zincirK = .74f;
    /// <summary>Kusursuz savunma sonrasi karsi vurus carpani.</summary>
    public float karsiK = 1.15f;
    /// <summary>Arkadan vurus carpani.</summary>
    public float arkaK = 1.2f;
    /// <summary>Sendeleyen ya da yerdeki hedefe vurus carpani.</summary>
    public float acikK = 1.2f;
    /// <summary>Tek savurusta degebilecegi kisi sayisi.</summary>
    public int yarma = 1;

    static readonly SilahKimlik Kilic = new SilahKimlik { zincirK = .68f, karsiK = 1.28f };
    static readonly SilahKimlik Balta = new SilahKimlik { kalkanK = 1.9f, durusK = 1.1f, tatliA = .55f, zincirK = .80f };
    static readonly SilahKimlik Topuz = new SilahKimlik { kalkanK = 1.15f, durusK = 1.35f, tatliA = .55f, zincirK = .82f, acikK = 1.3f };
    static readonly SilahKimlik Kama = new SilahKimlik { kalkanK = .55f, durusK = .7f, zincirK = .60f, karsiK = 1.4f, arkaK = 1.9f, acikK = 1.7f };
    static readonly SilahKimlik BuyukKilic = new SilahKimlik { kalkanK = 1.1f, durusK = 1.0f, yakinSinir = .75f, yakinK = .72f, zincirK = .80f, yarma = 3 };
    static readonly SilahKimlik DevBalta = new SilahKimlik { kalkanK = 1.9f, durusK = 1.0f, yakinSinir = .85f, yakinK = .62f, tatliA = .55f, zincirK = .88f, atliK = 1.3f, yarma = 3 };
    static readonly SilahKimlik Mizrak = new SilahKimlik { kalkanK = .75f, durusK = .9f, yakinSinir = 1.15f, yakinK = .50f, tatliA = .15f, atliK = 1.6f, zincirK = .84f };
    static readonly SilahKimlik Kargi = new SilahKimlik { kalkanK = 1.3f, durusK = 1.5f, yakinSinir = 1.5f, yakinK = .35f, tatliA = .1f, zincirK = .95f, yarma = 3 };
    static readonly SilahKimlik Diger = new SilahKimlik();

    static readonly Dictionary<string, SilahKimlik> onbellek = new Dictionary<string, SilahKimlik>();

    public static SilahKimlik Al(SilahT t)
    {
        if (onbellek.TryGetValue(t.id, out var k)) return k;
        k = Bul(t);
        onbellek[t.id] = k;
        return k;
    }

    static SilahKimlik Bul(SilahT t)
    {
        switch (t.tip)
        {
            case SilahTip.Mizrak: return Mizrak;
            case SilahTip.Kargi: return Kargi;
            case SilahTip.CiftEl: return t.id.Contains("balta") ? DevBalta : BuyukKilic;
            case SilahTip.TekEl:
                if (t.id == "yumruk") return Diger;
                if (t.id.Contains("balta")) return Balta;
                if (t.tur == HasarTur.Ezici) return Topuz;
                return t.uzun < .6f ? Kama : Kilic;
            default: return Diger;
        }
    }
}
