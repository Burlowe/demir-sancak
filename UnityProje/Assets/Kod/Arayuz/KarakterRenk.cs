using System.Reflection;
using UnityEngine;

/// <summary>Oyuncu karakterinin gorunum secenekleri: yuz, sac, sakal, sac ve ten renkleri. Secim sirasi kayda yazilir (Karakter.sacRenk, tenRenk).
/// Renk tablolari KarakterKur'daki tablolardir; o surum birlesmediyse ayni degerlerle yedek kullanilir.</summary>
public static class KarakterRenk
{
    static Color[] Tablo(string ad, Color[] yedek) => typeof(KarakterKur).GetField(ad, BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as Color[] ?? yedek;

    public static readonly Color[] Sac = Tablo("SacRenkleri", new[] { new Color(.34f, .23f, .15f), new Color(.20f, .14f, .10f), new Color(.52f, .36f, .20f), new Color(.45f, .22f, .12f), new Color(.55f, .53f, .50f), new Color(.68f, .52f, .30f), new Color(.10f, .085f, .08f), new Color(.78f, .76f, .73f) });
    public static readonly Color[] Ten = Tablo("TenRenkleri", new[] { new Color(.95f, .77f, .66f), new Color(.90f, .71f, .58f), new Color(.83f, .63f, .47f), new Color(.74f, .53f, .38f), new Color(.58f, .40f, .28f), new Color(.42f, .28f, .20f) });

    public static readonly string[] YuzId = { "kafa_a", "kafa_b", "kafa_c", "kafa_d", "kafa_e", "kafa_f" };
    public static readonly string[] YuzAd = { "Genç", "Sert çeneli", "Bozkırlı", "İnce yüzlü", "Kadın savaşçı", "Yara izli" };
    public static readonly string[] SacId = { "", "sac_kisa", "sac_uzun", "sac_topuz", "sac_orgu" };
    public static readonly string[] SacAd = { "Saçsız", "Kısa", "Uzun", "Topuz", "Örgülü" };
    public static readonly string[] SakalId = { "", "sakal_biyik", "sakal_pala", "sakal_kisa", "sakal_gur", "sakal_uzun", "sakal_orgu" };
    public static readonly string[] SakalAd = { "Sakalsız", "Bıyık", "Pala bıyık", "Kısa sakal", "Gür sakal", "Uzun sakal", "Örgülü sakal" };

    /// <summary>Kultur paletine sac/ten secimini ve sancak renklerini uygular (-1: kulturun kendi rengi).</summary>
    public static Palet Uygula(Palet p, DonanimSecimi d, Sancak s = null)
    {
        if (d.sacRenk >= 0) p.h = Sac[d.sacRenk % Sac.Length];
        if (d.tenRenk >= 0) p.s = Ten[d.tenRenk % Ten.Length];
        if (s != null) { p.a = SancakUret.Renk(s.renkA); p.b = SancakUret.Renk(s.renkB); }
        return p;
    }
}
