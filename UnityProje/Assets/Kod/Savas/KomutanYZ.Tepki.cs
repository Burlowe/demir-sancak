using UnityEngine;

/// <summary>Rakibin hamlelerine anlik karsilik: suvariye mizrak, sikisan okcuya siginak, korumasiz okcuya baskin, kalkan duvarina kanat.</summary>
public partial class KomutanYZ
{
    void Tepki()
    {
        if (Savas.I.KusatmaMi || plan == Plan.SahteRicat) return;
        KomsuyaDestek();
        SuvariyeMizrak();
        OkcuyuKoru();
        KorumasizOkcuyaBaskin();
        DuvariSar();
    }

    /// <summary>
    /// Hat bir yerden temasa girdiyse bosta duran birlik seyretmez: komsusuna yuklenen dusmanin yanina girer.
    /// </summary>
    void KomsuyaDestek()
    {
        if (plan != Plan.Savunma && plan != Plan.OkDuellosu && plan != Plan.GeriCekilme) return;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi < 3 || b.OkcuMu || b.sinif == Sinif.AtliOkcu || b.temas || b.emir == Emir.Hucum || Kilitli(b)) continue;
            if (b.dusmanYakin < 15 && !b.atliBirlik) continue;      // sira ona geliyor: safini bozmaz
            var h = SikisanKomsu(b);
            if (h == null) continue;
            HucumVer(b, Duzen.Saf);
            Kilitle(b, 12);
            De("Düşmanın bir birliği yanımızdan yükleniyor!", 1);
        }
    }

    Birlik SikisanKomsu(Birlik b)
    {
        Birlik e = null;
        float en = 45;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var k = o.birlikler[i];
            if (k == b || k.Sayi == 0 || !k.temas || k.bozgun || k.karsi == null || !CiddiTemas(k)) continue;
            float d = Geo.DuzMesafe(k.merkez, b.merkez);
            if (d >= en) continue;
            en = d;
            e = k;
        }
        return e;
    }

    /// <summary>Bir iki akinci degil, gercek bir yuklenme mi?</summary>
    static bool CiddiTemas(Birlik k) => Savas.I.izgara.Say(k.merkez, 9, 1 - k.ordu.takim) >= Mathf.Max(4, k.Sayi / 2);

    /// <summary>Hizlanan dusman suvarisi, yoneldigi birlige yakinsa mizraklar araya girer.</summary>
    void SuvariyeMizrak()
    {
        var miz = o.Bul(Sinif.Mizrakli);
        if (miz == null || miz.temas || miz.bozgun || miz.dusmanYakin < 14) return;
        Birlik tehdit = null;
        float en = 95;
        for (int i = 0; i < D.birlikler.Count; i++)
        {
            var b = D.birlikler[i];
            if (b.sinif != Sinif.Suvari || b.Sayi < Mathf.Max(3, miz.Sayi / 3) || !Hizli(b)) continue;
            float d = Geo.DuzMesafe(b.merkez, biz);
            if (d >= en) continue;
            en = d;
            tehdit = b;
        }
        if (tehdit == null) return;
        Birlik hed = null;
        en = 62;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.atliBirlik) continue;
            float d = Geo.DuzMesafe(b.merkez, tehdit.merkez);
            if (d >= en) continue;
            en = d;
            hed = b;
        }
        if (hed == null) return;
        Vector3 yo = Geo.Duz(tehdit.merkez - hed.merkez).normalized;
        kilit.Remove(miz);
        miz.DuzenVer(Duzen.Saf);
        miz.EmirVer(Emir.Ilerle, Birlik.Sinirla(hed.merkez + yo * (hed == miz ? 0 : 5)), Birlik.Aci(yo));
        Kilitle(miz, 5);
        De("Mızraklıları süvarimize karşı saf tuttu!", 1);
    }

    static bool Hizli(Birlik b)
    {
        for (int i = 0; i < b.uye.Count; i++)
        {
            if (b.uye[i].Atli && b.uye[i].binek.hizi > 5) return true;
        }
        return false;
    }

    void OkcuyuKoru()
    {
        var ok = o.Bul(Sinif.Okcu);
        if (ok == null || Kilitli(ok) || ok.emir == Emir.Hucum || ok.dusmanYakin > 26) return;
        // hucum emrindeki okcu mesafesini kendi korur
        ok.EmirVer(Emir.Hucum);
        Kilitle(ok, 6);
        De("Okçuları geri çekiliyor.", 0);
    }

    void KorumasizOkcuyaBaskin()
    {
        if (plan != Plan.Ilerleme && plan != Plan.Hucum) return;     // savunmada saf bozulmaz
        var hp = D.Bul(Sinif.Okcu);
        var hf = o.Bul(Sinif.HafifPiyade);
        if (hp == null || hf == null || hf.Sayi < 4 || Kilitli(hf)) return;
        for (int i = 0; i < D.birlikler.Count; i++)
        {
            var b = D.birlikler[i];
            if (b != hp && b.Sayi > 0 && Geo.DuzKare(b.merkez, hp.merkez) < 256) return;
        }
        if (Geo.DuzKare(hp.merkez, hf.merkez) > 85 * 85) return;
        hf.EmirVer(Emir.Hucum);
        Kilitle(hf, 15);
        De("Hafif piyadeleri korumasız okçularımıza koşuyor!", 1);
    }

    void DuvariSar()
    {
        if (plan != Plan.Ilerleme || dendi.Contains("duvar")) return;
        var hf = o.Bul(Sinif.HafifPiyade);
        if (hf == null || Kilitli(hf)) return;
        bool duvar = false;
        for (int i = 0; i < D.birlikler.Count; i++)
        {
            var b = D.birlikler[i];
            duvar |= b.duzen == Duzen.Kalkan && b.Sayi > 5 && b.emir != Emir.Hucum;
        }
        if (!duvar) return;
        dendi.Add("duvar");
        Vector3 yan = sag * Kanat(hf);
        hf.EmirVer(Emir.Ilerle, Birlik.Sinirla(onlar + yan * 32), Birlik.Aci(-yan));
        Kilitle(hf, 14);
        De("Kalkan duvarımızı yandan sarmaya çalışıyorlar!", 1);
    }
}
