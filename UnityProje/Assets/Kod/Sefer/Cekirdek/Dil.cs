using System.Collections.Generic;
using System.Text;

/// <summary>
/// Turkce ek yardimcisi: ozel adlara okunusa gore hal eki takar. Ornek: Dil.De("Aldenhal") = "Aldenhal'de", Dil.E("Skarnheim") = "Skarnheim'a".
/// </summary>
public static class Dil
{
    /// <summary>Yazilisi okunusundan ayrilan adlarin son hecesi.</summary>
    static readonly Dictionary<string, string> Okunus = new Dictionary<string, string>
    {
        ["Aldenhal"] = "hel", ["Skarnheim"] = "haym", ["Rosenbach"] = "bah", ["Grauwacht"] = "vaht", ["Tindby"] = "bi", ["Weizenfeld"] = "feld",
        ["Gerwin"] = "vin", ["Ruprecht"] = "reht", ["Eberhart"] = "hart"
    };
    /// <summary>Sonu iyelik ekiyle biten tamlamalar ("Aldermark Krallığı"): araya "n" girer.</summary>
    static readonly string[] Tamlama = { "lığı", "liği", "luğu", "lüğü", "cağı", "ceği", "Kampı", "Devleti", "Yurdu", "Ordusu", "Birliği", "Obası", "Kalesi",
        "Ocağı", "Diyarı", "Eli", "Çetesi", "Takımı", "Kervanı", "çetesi", "takımı", "kervanı", "köylüleri", "adamları" };
    /// <summary>Buyuk harfle baslasa da ozel ad olmayanlar: kesme isareti almaz.</summary>
    static readonly string[] CinsAd = { "Pusucular", "Haydutlar" };
    const string Unluler = "aıoueiöüâîû";

    static char Kucuk(char c) => c == 'I' ? 'ı' : c == 'İ' ? 'i' : char.ToLowerInvariant(c);

    static void Coz(string ad, out char unlu, out bool unluBiter, out bool sert, out bool tamlama)
    {
        unlu = 'e'; unluBiter = false; sert = false; tamlama = false;
        if (string.IsNullOrEmpty(ad)) return;
        foreach (var t in Tamlama) if (ad.EndsWith(t, System.StringComparison.Ordinal)) { tamlama = true; break; }
        int bosluk = ad.LastIndexOf(' ');
        string son = bosluk >= 0 ? ad.Substring(bosluk + 1) : ad;
        if (Okunus.TryGetValue(son, out var o)) son = o;
        for (int i = son.Length - 1; i >= 0; i--)
        {
            char c = Kucuk(son[i]);
            if (Unluler.IndexOf(c) < 0) continue;
            unlu = c == 'â' ? 'a' : c == 'î' ? 'i' : c == 'û' ? 'u' : c;
            break;
        }
        char k = Kucuk(son[son.Length - 1]);
        unluBiter = Unluler.IndexOf(k) >= 0;
        sert = "fstkçşhp".IndexOf(k) >= 0;
    }

    /// <summary>Son sozcuk kucuk harfle basliyorsa ("Haydut çetesi", "Tindby köylüleri") ek kesmesiz yazilir.</summary>
    static string Kesme(string ad)
    {
        if (string.IsNullOrEmpty(ad) || System.Array.IndexOf(CinsAd, ad) >= 0) return "";
        return char.IsLower(ad[ad.LastIndexOf(' ') + 1]) ? "" : "'";
    }

    static char Iki(char u) => u == 'a' || u == 'ı' || u == 'o' || u == 'u' ? 'a' : 'e';
    static char Dort(char u)
    {
        switch (u)
        {
            case 'a': case 'ı': return 'ı';
            case 'o': case 'u': return 'u';
            case 'ö': case 'ü': return 'ü';
            default: return 'i';
        }
    }

    /// <summary>Yonelme: Aldenhal'e, Kargayuva'ya, Boran Hanlığı'na</summary>
    public static string E(string ad)
    {
        Coz(ad, out var u, out var ub, out _, out var t);
        return ad + Kesme(ad) + (t ? "n" : ub ? "y" : "") + Iki(u);
    }

    /// <summary>Bulunma: Aldenhal'de, Rosenbach'ta, Boran Hanlığı'nda</summary>
    public static string De(string ad)
    {
        Coz(ad, out var u, out _, out var sert, out var t);
        return ad + Kesme(ad) + (t ? "nd" : sert ? "t" : "d") + Iki(u);
    }

    /// <summary>Ayrilma: Aldenhal'den, Fiskvik'ten</summary>
    public static string Den(string ad) => De(ad) + "n";

    /// <summary>Belirtme: Kargayuva'yı, Fiskvik'i</summary>
    public static string I(string ad)
    {
        Coz(ad, out var u, out var ub, out _, out var t);
        return ad + Kesme(ad) + (t ? "n" : ub ? "y" : "") + Dort(u);
    }

    /// <summary>Tamlayan: Kargayuva'nın, Aldenhal'in</summary>
    public static string In(string ad)
    {
        Coz(ad, out var u, out var ub, out _, out _);
        return ad + Kesme(ad) + (ub ? "n" : "") + Dort(u) + "n";
    }

    /// <summary>Ilk harfi buyutur (i -> İ).</summary>
    public static string Bas(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        char c = s[0];
        return (c == 'i' ? 'İ' : c == 'ı' ? 'I' : char.ToUpperInvariant(c)) + s.Substring(1);
    }

    /// <summary>Oyun suresi: "2 gün 5 saat", "3 saat 20 dk", "15 dk"</summary>
    public static string Sure(double saat)
    {
        if (saat < 0) saat = 0;
        int dk = (int)(saat * 60 + .5), g = dk / 1440, s = dk % 1440 / 60;
        dk %= 60;
        if (g > 0) return s > 0 ? $"{g} gün {s} saat" : $"{g} gün";
        if (s > 0) return dk >= 5 ? $"{s} saat {dk} dk" : $"{s} saat";
        return dk + " dk";
    }

    /// <summary>"a, b ve c"</summary>
    public static string Ve(List<string> l)
    {
        if (l.Count == 0) return "";
        var b = new StringBuilder(l[0]);
        for (int i = 1; i < l.Count; i++) b.Append(i == l.Count - 1 ? " ve " : ", ").Append(l[i]);
        return b.ToString();
    }
}
