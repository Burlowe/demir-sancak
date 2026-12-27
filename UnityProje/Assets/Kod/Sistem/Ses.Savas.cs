using System.Collections.Generic;
using UnityEngine;

/// <summary>Dovus yardimcilari: silah kimligi ve zirh degerinden dogru carpma sesini secer (bellek ayirmaz).</summary>
public partial class Ses
{
    /// <summary>Vuran silahin sesi: 0 kilic, 1 balta, 2 topuz, 3 mizrak.</summary>
    static readonly Dictionary<string, int> silahTur = new Dictionary<string, int>(64);
    static readonly string[,] vurAd =
    {
        { "vur_kilic_kumas", "vur_kilic_deri", "vur_kilic_zincir", "vur_kilic_plaka" },
        { "vur_balta_kumas", "vur_balta_deri", "vur_balta_zincir", "vur_balta_plaka" },
        { "vur_topuz_kumas", "vur_topuz_deri", "vur_topuz_zincir", "vur_topuz_plaka" },
        { "vur_mizrak_kumas", "vur_mizrak_deri", "vur_mizrak_zincir", "vur_mizrak_plaka" },
    };
    static readonly string[] kalkanAd = { "kalkan_kilic", "kalkan_balta", "kalkan_topuz", "kalkan_mizrak" };
    static readonly string[] dususAd = { "dusus_kumas", "dusus_kumas", "dusus_zincir", "dusus_plaka" };

    static int SilahTuru(string id)
    {
        if (id == null) return 0;
        if (silahTur.TryGetValue(id, out int t)) return t;
        t = id.Contains("balta") ? 1 : id.Contains("topuz") || id.Contains("sopa") || id.Contains("gurz") ? 2 : id.Contains("mizrak") || id.Contains("kargi") || id.Contains("cirit") || id.Contains("sancak") && !id.Contains("kilic") ? 3 : 0;
        silahTur[id] = t;
        return t;
    }

    /// <summary>Zirh degeri -> 0 kumas, 1 deri, 2 orme, 3 levha.</summary>
    static int ZirhTuru(float zirh) => zirh > 36 ? 3 : zirh > 21 ? 2 : zirh > 11 ? 1 : 0;

    /// <summary>Bedene isabet. ezici: kabza / silah sapi gibi kor darbe.</summary>
    public static void Vurus(Vector3 p, string silahId, float zirh, float g = .85f, bool ezici = false)
        => Cal(vurAd[ezici ? 2 : SilahTuru(silahId), ZirhTuru(zirh)], p, g);

    /// <summary>Kalkana isabet; kenar: demir cembere denk geldi.</summary>
    public static void KalkanVurus(Vector3 p, string silahId, float g = .9f, bool kenar = false)
        => Cal(kenar ? "kalkan_kenar" : kalkanAd[SilahTuru(silahId)], p, g);

    /// <summary>Yere serilen beden.</summary>
    public static void Dusus(Vector3 p, float zirh, float g = .8f) => Cal(dususAd[ZirhTuru(zirh)], p, g);

    /// <summary>Ses dosyasinda okun kulagin yanindan gectigi an (sn).</summary>
    const float OkGecisAni = .19f;

    /// <summary>Ucan ok kulaga 3,5 m'den yakin gececekse vinlamayi tam zamaninda baslatir. Her karede, dinleyenin kendi oku haric cagrilir.</summary>
    public static void OkYolu(Vector3 p, Vector3 hiz, float dt)
    {
        if (!i || !KameraTakip.Dinleyici(out var k)) return;
        float t = Vector3.Dot(k - p, hiz) / Mathf.Max(1, hiz.sqrMagnitude);     // en yakin gecise kalan sure
        if (t >= OkGecisAni || t < OkGecisAni - dt) return;
        var yakin = p + hiz * t;
        if ((yakin - k).sqrMagnitude < 12) Cal("ok_gecis", yakin, .8f);
    }
}
