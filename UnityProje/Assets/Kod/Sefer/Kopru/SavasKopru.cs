using UnityEngine;

/// <summary>Savas sahnesi ile sefer haritasi arasindaki kopru: girdiyi savas ayarina cevirir, biten savastan kesin sonucu cikarir.</summary>
public static class SavasKopru
{
    // ---------------------------------------------------------------- harita -> savas
    /// <summary>Sahne derlemede yoksa ona en cok benzeyen hazir sahne.</summary>
    public static string Sahne(string ad)
    {
        if (Application.CanStreamedLevelBeLoaded(ad)) return ad;
        switch (ad)
        {
            case "KaleBozkir":
            case "KaleKuzey": return "Kale";
            case "Orman":
            case "Dag": return "Gecit";
            case "Talim":
            case "Kale":
            case "Gecit": return ad;
            default: return "Ova";
        }
    }

    /// <summary>MacAyar.sefer atandiginda cagrilir: mod, taraflar ve donanim seferden gelir.</summary>
    public static void AyariDoldur(MacAyar a, SavasGirdi g)
    {
        g.sahne = Sahne(g.sahne);
        a.oyuncuSaldiran = true;
        switch (g.tur)
        {
            case SavasTur.KaleSaldiri:
                a.mod = Mod.Kusatma;
                break;
            case SavasTur.KaleSavunma:
                a.mod = Mod.Kusatma;
                a.oyuncuSaldiran = false;
                break;
            case SavasTur.Turnuva:
                a.mod = Mod.Duello;
                g.sahne = Sahne("Talim");
                break;
            default:
                a.mod = Mod.Meydan;
                break;
        }
        a.kr[0] = Mathf.Clamp(g.taraf[0].kultur, 0, 3);
        a.kr[1] = Mathf.Clamp(g.taraf[1].kultur, 0, 3);
        if (SeferMotoru.I != null) a.zorluk = Mathf.Clamp(SeferMotoru.I.d.zorluk, 0, 2);
        if (g.oyuncu != null) a.donanim = Esyalar.Donanim(g.oyuncu);
    }

    // ---------------------------------------------------------------- savas -> harita
    /// <summary>Biten savastan sonuc cikarir: tur tur giren, olen, yarali, kacan, deviren; oyuncunun cani; komutan; kapi.</summary>
    public static SavasSonuc Topla(Savas s)
    {
        var ilk = s.ilkOyuncu;
        bool dustu = !ilk || !ilk.Canli;
        var r = new SavasSonuc
        {
            kazandi = s.kazandi,
            cekildi = s.cekildi,
            sure = s.sure,
            oyuncuDustu = dustu,
            oyuncuCan = dustu ? .1f : Mathf.Clamp01(ilk.can / ilk.canMax),
            oyuncuHasar = s.oyuncu ? s.oyuncu.verilenHasar : 0,
            dusmanKomutanDustu = s.ordular[1].komutanIlk && (!s.ordular[1].komutan || !s.ordular[1].komutan.Canli),
            kapiKirildi = s.kusatma && s.harita.kapi && s.harita.kapi.Kirik ? 1 : 0
        };
        if (s.kayit == null)
        {
            r.oyuncuDevirdigi = s.oyuncu ? s.oyuncu.oldurme : 0;
            return r;
        }
        r.oyuncuDevirdigi = s.kayit.oyuncuDevirdigi;
        for (int t = 0; t < 2; t++)
        {
            foreach (var k in s.kayit.tip[t]) r.kayip[t][k.Key] = k.Value;
        }
        return r;
    }

    /// <summary>
    /// Sonuc ekranindaki "Haritaya dön" dugmesi: sonucu motora isler. Turnuvada siradaki tur hazirsa dogrudan ona, yoksa haritaya gecer.
    /// </summary>
    public static void HaritayaDon()
    {
        var m = SeferMotoru.I;
        if (m == null)
        {
            Oyun.Menu();
            return;
        }
        if (Savas.I) m.SavasBitti(Topla(Savas.I));
        if (!SiradakiSavas()) Oyun.Dunya();
    }

    /// <summary>Motorda bekleyen savas varsa (yeni baslayan ya da turnuvanin sonraki turu) sahnesini acar.</summary>
    public static bool SiradakiSavas()
    {
        var g = SeferMotoru.I?.bekleyenSavas;
        if (g == null) return false;
        MacAyar.I.sefer = g;
        Oyun.SavasAc();
        return true;
    }
}
