using System.Collections.Generic;
using UnityEngine;

/// <summary>Seferden gelen savas: yiginlardan asker secimi, yedek, lord komutan, turnuva rakibi, takviye.</summary>
public partial class Savas
{
    /// <summary>Asker turlerine gore kayip kaydi; yalniz seferde tutulur.</summary>
    [System.NonSerialized] public SavasKayit kayit;
    /// <summary>Seferdeki savasin turu; hizli savasta null.</summary>
    public SavasTur? ozetTur => ayar != null && ayar.sefer != null ? ayar.sefer.tur : (SavasTur?)null;

    void SeferHazirla(SavasGirdi g)
    {
        kayit = new SavasKayit();
        for (int t = 0; t < 2; t++)
        {
            var o = ordular[t];
            var s = g.taraf[t];
            if (s.sancak != null) o.sancak = s.sancak;
            if (!string.IsNullOrEmpty(s.ad)) o.ad = s.ad;
            o.kr = s.kultur;
            o.moralTemel = s.moral;
            o.azami = Mathf.Max(10, g.azami);
        }
        if (g.oyuncu != null) ordular[0].moralEk = YetenekEtki.Kur(g.oyuncu.yetenek).moralEk;
        Ortam.Uygula(g.hava, g.gunSaati, g.taraf[1].kultur);
    }

    /// <summary>
    /// Yiginlari sinif sinif ayirir. Sahaya sigmayanlar yedege gider; sahadaki ilk karisim ordunun karisimiyla ayni orandadir.
    /// </summary>
    List<AskerKaydi>[] SeferAskerleri(int t)
    {
        var r = BosSiniflar();
        var o = ordular[t];
        var l = ayar.sefer.taraf[t].askerler;
        int toplam = 0;
        foreach (var y in l) toplam += Askerler.Bul(y.tip) != null ? Mathf.Max(0, y.saglam) : 0;
        float oran = toplam <= o.azami ? 1 : o.azami / (float)toplam;
        float artik = 0;
        var bekleyen = new List<string>();
        foreach (var y in l)
        {
            var at = Askerler.Bul(y.tip);
            if (at == null || y.saglam <= 0) continue;
            float pay = y.saglam * oran + artik;
            int n = Mathf.Min(y.saglam, Mathf.FloorToInt(pay + 1e-3f));
            artik = pay - n;
            for (int i = 0; i < n; i++) r[(int)at.sinif].Add(new AskerKaydi { b = at.b, tip = y.tip });
            for (int i = n; i < y.saglam; i++) bekleyen.Add(y.tip);
        }
        // yedek karisik gelsin: her grupta ordunun her turunden olsun
        int adim = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(bekleyen.Count)));
        for (int k = 0; k < adim; k++)
        {
            for (int i = k; i < bekleyen.Count; i += adim) o.YedekEkle(bekleyen[i]);
        }
        return r;
    }

    // ---------------------------------------------------------------- lord
    void LordKur(Ordu o, Lord l, float yon, Vector3 ile, bool ata)
    {
        if (l == null) return;
        var bl = KomutanBirligi(o, ata);
        if (bl == null) return;
        var d = LordDonanimi(l);
        if (!ata || !bl.atliBirlik) d.binek = "yok";
        var b = LordBirimi(l);
        var s = Ekle(b, o.takim, o.us - ile * 2, yon, bl, d);
        if (o.takim == 1) o.komutan = s;
    }

    static BirimT LordBirimi(Lord l)
    {
        var b = Kopya(Tanimlar.Birim(Mathf.Clamp(l.kultur, 0, 3), Sinif.Komutan));
        b.ad = l.ad;
        b.beceri = Mathf.Clamp(.58f + l.seviye * .03f, .6f, .95f);
        b.can = 145 + Mathf.Min(20, l.seviye) * 4;
        return b;
    }

    static DonanimSecimi LordDonanimi(Lord l)
    {
        var v = DonanimSecimi.Varsayilan(Mathf.Clamp(l.kultur, 0, 2));
        string S(string a, string y) => string.IsNullOrEmpty(a) ? y : a;
        return new DonanimSecimi
        {
            kafa = S(l.kafa, v.kafa), sac = S(l.sac, v.sac), sakal = S(l.sakal, v.sakal),
            migfer = S(l.migfer, v.migfer), govde = S(l.govde, v.govde), bacak = S(l.bacak, v.bacak), eldiven = S(l.eldiven, v.eldiven),
            pelerin = "ek_pelerin", binek = S(l.binek, v.binek),
            silahlar = l.silah != null && l.silah.Length > 0 ? l.silah : v.silahlar
        };
    }

    // ---------------------------------------------------------------- turnuva
    static readonly string[] TurAd = { "Birinci tur", "İkinci tur", "Final" };
    static readonly string[] RakipAd = { "Kuru Halim", "Tek Göz Borin", "Kızıl Edda", "Demirci Orrin", "Sessiz Kaya", "Uzun Torgil", "Gümüş Alric", "Yaman Bekir", "Taşkıran Ulf" };

    string TurnuvaSozu()
    {
        var g = ayar.sefer;
        return $"{TurAd[TurNo(g)]}: rakibin {ordular[1].komutan.ad}!";
    }

    /// <summary>SavasGirdi.turnuvaTur 1'den baslar; dizi sirasi 0-2.</summary>
    static int TurNo(SavasGirdi g) => Mathf.Clamp(g.turnuvaTur - 1, 0, 2);

    /// <summary>Her turda daha usta, daha zirhli ve daha canli bir rakip. Haritadan komutan geldiyse o cikar.</summary>
    void TurnuvaKur(SavasGirdi g, Ordu o, Ordu r, Birlik bl)
    {
        OyuncuKur(o, o.us, Birlik.Aci(-o.usYon), false);
        int tur = TurNo(g);
        float zor = (Zorluk - 1) * .06f;
        var l = g.taraf[1].komutan;
        BirimT b;
        DonanimSecimi d;
        if (l != null)
        {
            b = LordBirimi(l);
            d = LordDonanimi(l);
        }
        else
        {
            int no = Mathf.Abs(g.turnuvaRakip);
            int kr = no % 3;
            b = Kopya(Tanimlar.Birim(kr, Sinif.Komutan));
            b.ad = RakipAd[no % RakipAd.Length];
            d = TurnuvaDonanimi(kr, tur, no);
        }
        b.beceri = Mathf.Clamp(.42f + tur * .17f + zor, .3f, .95f);
        b.can = 120 + tur * 20;
        d.binek = "yok";
        r.komutan = Ekle(b, 1, r.us, Birlik.Aci(-r.usYon), bl, d);
    }

    static readonly string[][] TurSilah = {
        new[] { "kilic_a,kalkan_a", "balta_a,kalkan_a", "mizrak_a,kilic_a" },
        new[] { "kilic_b,kalkan_b", "topuz_b,kalkan_b", "mizrak_b,kilic_b" },
        new[] { "balta_c,kalkan_c", "kilic_c,kalkan_c", "uzun_balta_c,kilic_c" } };
    static readonly string[][] TurGovde = { new[] { "gambeson", "zincir", "levha" }, new[] { "deri", "lamel", "pul" }, new[] { "c_yun", "c_halka", "c_ayi" } };
    static readonly string[][] TurMigfer = { new[] { "ketil", "burunluk", "bascinet" }, new[] { "kurk", "sivri", "maske" }, new[] { "c_kurt", "c_konik", "c_gozluk" } };
    static readonly string[][] TurBacak = { new[] { "cizme", "zincir", "levha" }, new[] { "salvar", "pul", "pul" }, new[] { "c_kurk", "c_demir", "c_demir" } };

    static DonanimSecimi TurnuvaDonanimi(int kr, int tur, int no)
    {
        var d = DonanimSecimi.Varsayilan(kr);
        d.migfer = TurMigfer[kr][tur];
        d.govde = TurGovde[kr][tur];
        d.bacak = TurBacak[kr][tur];
        d.pelerin = tur == 2 ? "ek_pelerin" : "";
        d.silahlar = TurSilah[kr][no / 3 % 3].Split(',');
        return d;
    }

    // ---------------------------------------------------------------- takviye
    /// <summary>Yedekten bir asker sahaya girer ve sinifinin birligine katilir (birlik yoksa ya da dagildiysa yenisi kurulur).</summary>
    public void TakviyeEkle(Ordu o, string tip, int i, int n)
    {
        var at = Askerler.Bul(tip);
        bool ata = !KusatmaMi;
        var b = !ata && at.b.binek != null ? Yayala(at.b) : at.b;
        Vector3 ile = -o.usYon;
        Vector3 sag = Vector3.Cross(Vector3.up, ile);
        float ara = b.binek != null ? 2.4f : 1.3f;
        Vector3 p = TakviyeYeri(o) + sag * ((i % 9 - 4) * ara) - ile * (i / 9 * ara * 1.4f);
        p = SinirIci(p, 4);
        var bl = TakviyeBirligi(o, at.sinif, ata);
        Ekle(b, o.takim, p, Birlik.Aci(ile), bl, null, tip);
        bl.bas++;
    }

    /// <summary>Us dusman altindaysa takviye harita kenarindan gelir.</summary>
    Vector3 TakviyeYeri(Ordu o)
    {
        if (KusatmaMi && o.takim == kusatma.savunan) return kusatma.TakviyeNokta;
        return izgara.EnYakin(o.us, 24, o.takim) ? SinirIci(o.us + o.usYon * 60, 6) : o.us;
    }

    /// <summary>Kart siniri doluyken takviye, ayakta duran en benzer birlige katilir.</summary>
    static Birlik EnYakinTur(Ordu o, Sinif s)
    {
        Birlik e = null;
        int en = 99;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.bozgun) continue;
            bool atli = s == Sinif.Suvari || s == Sinif.AtliOkcu;
            bool okcu = s == Sinif.Okcu || s == Sinif.AtliOkcu;
            int fark = (b.atliBirlik != atli ? 2 : 0) + (b.OkcuMu != okcu ? 1 : 0);
            if (fark >= en) continue;
            en = fark;
            e = b;
        }
        return e;
    }

    static Birlik TakviyeBirligi(Ordu o, Sinif s, bool ata)
    {
        Birlik bos = null;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.sinif != s) continue;
            if (b.Sayi > 0 && !b.bozgun) return b;
            if (b.Sayi == 0) bos = b;
        }
        if (bos != null)
        {
            bos.Yenile();
            bos.capa = bos.hedef = o.us;
            bos.yon = bos.hedefYon = Birlik.Aci(-o.usYon);
            return bos;
        }
        if (o.birlikler.Count >= AzamiKart && EnYakinTur(o, s) is Birlik uygun) return uygun;
        var y = YeniBirlik(o, s, ata && (s == Sinif.Suvari || s == Sinif.AtliOkcu), o.birlikler.Exists(b => b.sinif == s) ? 1 : 0);
        y.capa = y.hedef = o.us;
        y.yon = y.hedefYon = Birlik.Aci(-o.usYon);
        return y;
    }
}
