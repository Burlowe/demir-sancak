using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Kural birim testleri: SeferMotoru'nun her genel uyesi, gecersiz girdiler dahil.</summary>
public static class BirimTest
{
    static SeferMotoru M(int tohum = 11, int zorluk = 1, int kultur = 0) => DunyaTest.Kur(tohum, zorluk, kultur);
    static bool Yakin(float a, float b, float t = .01f) => Mathf.Abs(a - b) <= t;

    static void Isinla(SeferMotoru m, int yer)
    {
        var g = m.OyuncuGrup;
        if (g.yerlesim >= 0) m.YerlesimdenCik();
        g.durum = GrupDurum.Bekle;
        g.konum = m.Yer(yer).konum + new Vector2(1, 0);
        var c = m.YerlesimeGir(yer);
        T.Ok(c.ok, "isinla " + m.Yer(yer).ad, c.mesaj);
    }

    static void Ordu(SeferMotoru m, int n, string tip = "a_agir") { m.OyuncuGrup.askerler.Clear(); m.OyuncuGrup.askerler.Add(new AskerYigin(tip, n)); m.OyuncuGrup.erzak = 200;
        m.OyuncuGrup.moral = 75; m.d.oyuncu.can = 1; }

    static Grup Haydut(SeferMotoru m, int n, Vector2 kayma)
    {
        foreach (var g in m.d.gruplar)
            if (g.tur == GrupTur.Haydut && g.gorev < 0)
            {
                g.askerler.Clear();
                g.askerler.Add(new AskerYigin("h_serseri", n));
                g.konum = DunyaUret.I.YakinGecilir(m.OyuncuGrup.konum + kayma);
                g.durum = GrupDurum.Bekle;
                g.sonKarar = m.d.saat + 50;
                g.gunT = m.d.saat + 90;
                return g;
            }
        return null;
    }

    static void Bosalt(SeferMotoru m) { m.d.gruplar.RemoveRange(1, m.d.gruplar.Count - 1); foreach (var l in m.d.lordlar) { l.grup = -1; l.donus = 1e9; } m.d.nufusT = 1e9;
        foreach (var v in m.d.devletler) v.sonStrateji = 1e9; m.d.savaslar.Clear(); }

    static bool IlerleKadar(SeferMotoru m, Func<bool> k, float azami, float adim = .1f)
    {
        for (float t = 0; t < azami; t += adim) { if (k()) return true; m.Adim(adim); }
        return k();
    }

    public static int Calistir()
    {
        T.Sifirla();
        var testler = new (string ad, Action t)[]
        {
            ("dil", Dil_), ("kurulum", Kurulum), ("hareket", Hareket), ("ordu", OrduT), ("pazar", Pazar), ("yerlesim", YerlesimT), ("gorev", Gorev), ("karsilasma", Karsilasma_),
                ("yenilgi", Yenilgi),
            ("kusatma", Kusatma), ("savunma", Savunma), ("krallik", Krallik), ("diplomasi", Diplomasi), ("turnuva", Turnuva), ("sahne", Sahne), ("tamfetih", TamFetih),
                ("isyan", IsyanT), ("rastgele cagri", Rastgele)
        };
        foreach (var (ad, t) in testler)
        {
            int k = T.kalan, g = T.gecen;
            try { t(); } catch (Exception e) { T.Ok(false, ad + " istisna",
                e.GetType().Name + ": " + e.Message + " " + e.StackTrace?.Split('\n')[0].Trim() + (e.StackTrace?.Split('\n').Length > 1 ? e.StackTrace.Split('\n')[1].Trim() : "")); }
            Console.WriteLine($"{(T.kalan == k ? "PASS" : "FAIL")} {ad} ({T.gecen - g} denetim)");
        }
        return T.Bitir("birim");
    }

    static void Dil_()
    {
        void E(string bulunan, string beklenen) => T.Ok(bulunan == beklenen, "ek " + beklenen, bulunan);
        E(Dil.De("Aldenhal"), "Aldenhal'de"); E(Dil.E("Skarnheim"), "Skarnheim'a"); E(Dil.I("Kargayuva"), "Kargayuva'yı"); E(Dil.Den("Rosenbach"), "Rosenbach'tan");
            E(Dil.In("Kargayuva"), "Kargayuva'nın");
        E(Dil.E("Tindby"), "Tindby'ye"); E(Dil.I("Tindby"), "Tindby'yi"); E(Dil.De("Fiskvik"), "Fiskvik'te"); E(Dil.E("Demirkapı"), "Demirkapı'ya");
            E(Dil.E("Boran Hanlığı"), "Boran Hanlığı'na"); E(Dil.De("Aldermark Krallığı"), "Aldermark Krallığı'nda");
        E(Dil.In("Skarnvik Krallığı"), "Skarnvik Krallığı'nın"); E(Dil.I("Hrafnborg"), "Hrafnborg'u"); E(Dil.De("Ulmendorf"), "Ulmendorf'ta");
            E(Dil.E("Weizenfeld"), "Weizenfeld'e"); E(Dil.I("Kara Rüstem"), "Kara Rüstem'i"); E(Dil.De("Grauwacht"), "Grauwacht'ta");
        E(Dil.E("Tuğtepe"), "Tuğtepe'ye"); E(Dil.Den("Isvard"), "Isvard'dan"); E(Dil.I("Karaçalı Kampı"), "Karaçalı Kampı'nı"); E(Dil.In("Akkuyu"), "Akkuyu'nun");
            E(Dil.E("Alpagut Han"), "Alpagut Han'a"); E(Dil.I("Kontes Adelheid"), "Kontes Adelheid'i");
        E(Dil.I("Haydut çetesi"), "Haydut çetesini"); E(Dil.I("Tindby köylüleri"), "Tindby köylülerini"); E(Dil.E("Boran kervanı"), "Boran kervanına");
            E(Dil.I("Yol kesiciler"), "Yol kesicileri"); E(Dil.I("Kara çete"), "Kara çeteyi"); E(Dil.I("Rüstem'in adamları"), "Rüstem'in adamlarını");
            E(Dil.I("Pusucular"), "Pusucuları"); E(Dil.In("Kurt Dişi Orlo"), "Kurt Dişi Orlo'nun");
        E(Dil.Sure(6.5), "6 saat 30 dk"); E(Dil.Sure(53), "2 gün 5 saat"); E(Dil.Sure(.25), "15 dk"); E(Dil.Bas("iki"), "İki"); E(Dil.Ve(new List<string> { "a", "b", "c" }), "a, b ve c");
    }

    static void Kurulum()
    {
        for (int kr = 0; kr < 3; kr++)
            for (int set = 0; set < 4; set++)
            {
                var s = new YeniSeferSecim { kultur = kr, baslangicSeti = set, gecmis = set, zorluk = kr, tohum = 5 + set, ad = " Ayşe " };
                var d = SeferMotoru.YeniSefer(s);
                var m = new SeferMotoru(d);
                string a = $"kultur {kr} set {set}: ";
                T.Ok(SeferMotoru.SayTum(m.OyuncuGrup.askerler) == 12 && m.OyuncuGrup.askerler[0].saglam == 7, a + "12 asker");
                T.Ok(d.oyuncu.altin == new[] { 1500, 1000, 700 }[kr], a + "altin");
                T.Ok(m.ErzakGun(m.OyuncuGrup) >= 6, a + "6 gunluk erzak");
                T.Ok(d.oyuncu.ad == "Ayşe" && d.Gun == 1 && Yakin(d.GunSaati, 8), a + "ad ve saat");
                int yt = 0; foreach (int v in d.oyuncu.yetenek) yt += v;
                T.Ok(yt == 2, a + "gecmis +2");
                foreach (var e in d.oyuncu.kusanilan) if (e != null) T.Ok(Esyalar.Bul(e.id) != null, a + e.id);
                for (int y = 0; y < 10; y++) if (d.oyuncu.kusanilan[y] != null) T.Ok(m.YuvayaUyar(d.oyuncu.kusanilan[y], y), a + "yuva " + y);
                var dn = Esyalar.Donanim(d.oyuncu);
                T.Ok(dn.silahlar[0] != "" && dn.binek != "yok" && dn.govde != "tunik", a + "donanim");
            }
        var m1 = M();
        T.Ok(m1.d.yerlesimler.Count == 22 && m1.d.kamplar.Count == 5 && m1.d.devletler.Count == 5 && m1.d.lordlar.Count == 16, "dunya boyutlari");
        foreach (var l in m1.d.lordlar)
        {
            T.Ok(Tanimlar.Migferler.Exists(z => z.id == l.migfer) && Tanimlar.Govdeler.Exists(z => z.id == l.govde) && Tanimlar.Bacaklar.Exists(z => z.id == l.bacak)
                && Tanimlar.Eldivenler.Exists(z => z.id == l.eldiven) && Tanimlar.Binekler.Exists(z => z.id == l.binek), l.ad + " zirh kimlikleri");
            foreach (var s in l.silah) T.Ok(Tanimlar.Silah(s) != null, l.ad + " silah " + s);
        }
        int k = SeferMotoru.SayTum(m1.Yer(SeferMotoru.KARGAYUVA).garnizon);
        T.Ok(k >= 32 && k <= 38, "Kargayuva garnizonu 32-38", k.ToString());
        T.Ok(m1.Dusman(0, 1) && m1.Dusman(1, 0) && !m1.Dusman(0, 2) && m1.Dusman(3, 4) && m1.Dusman(0, 4) && !m1.Dusman(2, 2) && !m1.Dusman(-1, 3) && !m1.Dusman(0, 9), "dusmanlik tablosu");
        T.Ok(DunyaTest.Denetle(m1) == null, "tutarlilik", DunyaTest.Denetle(m1));
        T.Ok(Json.Yaz(SeferMotoru.YeniSefer(new YeniSeferSecim { tohum = 9 })) == Json.Yaz(SeferMotoru.YeniSefer(new YeniSeferSecim { tohum = 9 })), "ayni tohum ayni dunya");
        T.Ok(SeferMotoru.YeniSefer(null) != null && SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "", kultur = 99, zorluk = -4, gecmis = 77, baslangicSeti = -2,
            sancak = null }).oyuncu.ad == "Adsız", "gecersiz secimler tolere edilir");
        foreach (var g in m1.d.gruplar) if (g.tur == GrupTur.Haydut) T.Ok((g.konum - m1.OyuncuGrup.konum).magnitude > 20, "baslangicta burun buruna haydut yok");
    }

    static void Hareket()
    {
        var m = M();
        Bosalt(m);
        var g = m.OyuncuGrup;
        var hedef = new Vector2(300, 200);
        m.GitNokta(hedef);
        T.Ok(g.durum == GrupDurum.Git && g.yol != null && g.yol.Count >= 2, "GitNokta yol kurar");
        bool gecilir = true;
        T.Ok(IlerleKadar(m, () => { if (!m.dunya.Gecilir(g.konum)) gecilir = false; return g.durum == GrupDurum.Bekle; }, 60) && (g.konum - hedef).magnitude < 1, "noktaya varir");
        m.GitNokta(new Vector2(30, 260));
        T.Ok(IlerleKadar(m, () => { if (!m.dunya.Gecilir(g.konum)) gecilir = false; return g.durum == GrupDurum.Bekle; }, 200) && m.dunya.Gecilir(g.konum), "denize tiklayinca kiyiya gider");
        m.GitNokta(new Vector2(-500, 9999)); m.GitNokta(new Vector2(float.NaN, 1));
        m.Adim(1);
        m.Dur();
        T.Ok(g.durum == GrupDurum.Bekle && g.hedefTur == HedefTur.Yok, "Dur");
        m.GitYerlesim(1);
        T.Ok(IlerleKadar(m, () => { if (!m.dunya.Gecilir(g.konum)) gecilir = false; return g.yerlesim == 1; }, 400), "Boranbalik'a kadar yurur ve girer");
        T.Ok(gecilir, "hic gecilmez hucreye girmez");
        T.Ok(g.konum == m.Yer(1).konum && g.durum == GrupDurum.Yerlesimde, "icerde");
        bool olayVar = false; foreach (var o in m.olaylar) if (o.yerlesim == 1 && o.duraklat) olayVar = true;
        T.Ok(olayVar, "giris olayi (yerlesim, duraklat)");
        m.YerlesimdenCik();
        T.Ok(g.yerlesim == -1, "cikis");
        // hiz
        var p = new Vector2(262, 262);
        g.konum = p; m.d.saat = 12; m.d.hava = 0; m.d.havaBiter = 1e9;
        Ordu(m, 12); float h12 = m.Hiz(g);
        Ordu(m, 70); float h70 = m.Hiz(g);
        T.Ok(h12 > h70 * 1.15f, "kalabalik yavas", $"{h12} {h70}");
        Ordu(m, 12, "a_suvari"); T.Ok(m.Hiz(g) > h12 * 1.15f, "atlilar hizli");
        Ordu(m, 12); g.erzak = 0; T.Ok(m.Hiz(g) < h12 * .85f, "aclik yavaslatir"); g.erzak = 50;
        g.askerler[0].saglam = 4; g.askerler[0].yarali = 8; T.Ok(m.Hiz(g) < h12, "yarali yavaslatir");
        Ordu(m, 12); m.d.saat = 24; T.Ok(m.Hiz(g) < h12, "gece yavas"); m.d.saat = 12;
        for (int i = 0; i < 12; i++) m.EnvanterEkle(new Esya("mal:demir", 1, 10));
        T.Ok(m.Hiz(g) < h12 * .95f && m.YukAgirligi() > m.YukSiniri(), "asiri yuk yavaslatir");
        T.Ok(m.HizAciklama(g).Contains("Ağır yük") && m.HizAciklama(g).Contains("Toplam"), "hiz aciklamasi", m.HizAciklama(g));
        T.Ok(m.GorusMenzili() > 60 && m.GorusMenzili() < 140, "gorus");
        m.d.saat = 2; float gece = m.GorusMenzili(); m.d.saat = 12; T.Ok(gece < m.GorusMenzili(), "gece gorus kisalir");
        m.GitYerlesim(99); m.GitGrup(12345); m.GitGrup(0); m.GitKamp(-1); m.GitKamp(44);
        T.Ok(m.karsilasma == null, "gecersiz hedefler sessizce yok sayilir");
        m.Adim(0); m.Adim(-5); T.Ok(m.d.saat == 12, "sifir ve eksi adim");
        // terk edilmis kamp
        m.Kamp(0).aktif = false; g.konum = m.Kamp(0).konum + new Vector2(5, 0); m.GitKamp(0);
        T.Ok(IlerleKadar(m, () => g.durum == GrupDurum.Bekle, 10) && m.karsilasma == null, "bos kampta karsilasma acilmaz");
    }

    static void OrduT()
    {
        var m = M();
        var o = m.d.oyuncu;
        var g = m.OyuncuGrup;
        T.Ok(m.AzamiAsker() == 40 + 3 + 7, "asker siniri (asker cocugu: Liderlik 1)", m.AzamiAsker().ToString());
        T.Ok(m.AzamiAskerAciklama().Contains("Liderlik"), "sinir aciklamasi");
        T.Ok(!m.AskerTopla(10, "a_acemi", 1).ok, "disaridan asker toplanmaz");
        Isinla(m, 10);
        var y = m.Yer(10);
        y.havuz.Clear(); y.havuz.Add(new AskerYigin("a_acemi", 60));
        int once = o.altin, f = m.IseAlimFiyat(10, "a_acemi");
        T.Ok(m.AskerTopla(10, "a_acemi", 5).ok && o.altin == once - 5 * f && SeferMotoru.SayTum(g.askerler) == 17 && y.havuz[0].saglam == 55, "5 acemi");
        T.Ok(!m.AskerTopla(10, "a_sovalye", 1).ok && !m.AskerTopla(10, "yok", 1).ok && !m.AskerTopla(10, "a_acemi", 0).ok && !m.AskerTopla(-3, "a_acemi", 1).ok, "gecersiz toplama");
        o.altin = 100000;
        m.AskerTopla(10, "a_acemi", 999);
        T.Ok(SeferMotoru.SayTum(g.askerler) == m.AzamiAsker(), "sinirda durur");
        T.Ok(!m.AskerTopla(10, "a_acemi", 1).ok, "sinir dolu");
        o.altin = 3; T.Ok(!m.AskerTopla(10, "a_acemi", 1).ok, "para yok"); o.altin = 5000;
        // gelistirme
        Ordu(m, 10, "a_acemi");
        T.Ok(m.Gelistirilebilir("a_acemi") == 0 && !m.AskerGelistir("a_acemi", "a_piyade", 1).ok, "deneyimsiz gelismez");
        g.askerler[0].xp = 34 * 4 + 5;
        T.Ok(m.Gelistirilebilir("a_acemi") == 4, "4 gelistirilebilir");
        T.Ok(!m.AskerGelistir("a_acemi", "a_sovalye", 1).ok && !m.AskerGelistir("a_acemi", "yok", 1).ok && !m.AskerGelistir("yok", "a_piyade", 1).ok, "gecersiz gelistirme");
        once = o.altin;
        T.Ok(m.AskerGelistir("a_acemi", "a_mizrak", 9).ok && o.altin == once - 4 * 30 && SeferMotoru.YiginBul(g.askerler, "a_mizrak").saglam == 4
            && SeferMotoru.YiginBul(g.askerler, "a_acemi").saglam == 6, "4 mizrakli");
        T.Ok(Yakin(SeferMotoru.YiginBul(g.askerler, "a_acemi").xp, 5, .1f), "harcanan deneyim");
        o.altin = 0; g.askerler[0].xp = 500; T.Ok(m.Gelistirilebilir("a_acemi") == 0, "parasiz gelismez"); o.altin = 5000;
        T.Ok(m.Gelistirilebilir("a_sovalye") == 0 && m.Gelistirilebilir("yok") == 0, "ust kademe ve bilinmeyen 0");
        // sirala, birak
        m.AskerSirala(1, 0); T.Ok(g.askerler[0].tip == "a_mizrak", "siralama"); m.AskerSirala(-1, 4); m.AskerSirala(77, 0); m.AskerSirala(0, 99);
        T.Ok(g.askerler.Count == 2, "gecersiz siralama zararsiz");
        T.Ok(m.AskerBirak("a_mizrak", 99).ok && g.askerler.Count == 1 && !m.AskerBirak("a_mizrak", 1).ok && !m.AskerBirak("a_acemi", -1).ok, "birakma");
        // garnizon
        T.Ok(!m.GarnizonaVer(10, "a_acemi", 1).ok && !m.GarnizondanAl(0, "a_acemi", 1).ok, "baskasinin yerine garnizon olmaz");
        m.Yer(4).devlet = 3; m.Yer(12).devlet = 3; m.Yer(13).devlet = 3; m.Yer(4).garnizon.Clear();
        T.Ok(!m.GarnizonaVer(4, "a_acemi", 1).ok, "uzaktan garnizon olmaz");
        Isinla(m, 4);
        g.askerler[0].xp = 60;
        T.Ok(m.GarnizonaVer(4, "a_acemi", 4).ok && SeferMotoru.Say(m.Yer(4).garnizon) == 4 && Yakin(m.Yer(4).garnizon[0].xp, 40, .1f), "garnizona 4 asker, deneyimiyle");
        T.Ok(m.GarnizondanAl(4, "a_acemi", 1).ok && SeferMotoru.Say(m.Yer(4).garnizon) == 3 && !m.GarnizondanAl(4, "yok", 1).ok, "garnizondan al");
        T.Ok(m.GarnizonSiniri(4) == 50 + 20 * m.Yer(4).yapi[3], "garnizon siniri");
        m.Yer(4).garnizon[0].saglam = m.GarnizonSiniri(4); T.Ok(!m.GarnizonaVer(4, "a_acemi", 1).ok, "dolu garnizon");
        // maas, moral, firar
        Ordu(m, 40, "a_agir"); m.YerlesimdenCik(); Bosalt(m);
        T.Ok(Yakin(m.GunlukMaas(g), 40 * 4 * m.MaasK, .5f) && Yakin(m.GunlukErzak(g), 4.1f, .01f), "maas ve erzak");
        m.Yer(4).garnizon.Clear(); o.altin = 0; g.erzak = 500;
        m.Yer(4).devlet = 0; m.Yer(12).devlet = 0; m.Yer(13).devlet = 0;
        m.Adim(24);
        T.Ok(g.maasBorcu > 0, "borc birikir");
        for (int i = 0; i < 14; i++) { m.Adim(24); if (m.karsilasma != null) m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); }
        T.Ok(g.moral < 40 && SeferMotoru.SayTum(g.askerler) < 40, "odenmeyen ordu dagilir", $"moral {g.moral:0} asker {SeferMotoru.SayTum(g.askerler)}");
        T.Ok(m.MoralAciklama(g).Contains("maaş"), "moral aciklamasi", m.MoralAciklama(g));
        Ordu(m, 20); g.erzak = 0; g.maasBorcu = 0; o.altin = 1000; m.Adim(48); T.Ok(g.moral < 60, "aclik morali dusurur");
        // iyilesme
        Ordu(m, 20); g.askerler[0].saglam = 10; g.askerler[0].yarali = 10; m.Adim(48);
        T.Ok(g.askerler[0].yarali < 9, "yaralilar iyilesir", g.askerler[0].yarali.ToString());
        // yetenek
        o.puan = 2; int l = o.yetenek[3];
        T.Ok(m.YetenekArtir(Yetenek.Liderlik).ok && o.yetenek[3] == l + 1 && o.puan == 1, "yetenek artar");
        o.yetenek[0] = 10; T.Ok(!m.YetenekArtir(Yetenek.YakinDovus).ok && !m.YetenekArtir((Yetenek)9).ok, "ust sinir ve gecersiz yetenek");
        o.puan = 0; T.Ok(!m.YetenekArtir(Yetenek.Ticaret).ok, "puansiz artmaz");
        for (int i = 0; i < 6; i++) for (int v = 0; v <= 10; v += 5) T.Ok(m.YetenekAciklama((Yetenek)i, v).Length > 10, "yetenek aciklamasi");
        T.Ok(m.SeviyeXp(1) < m.SeviyeXp(2) && m.SeviyeXp(9) > 1000, "deneyim egrisi");
    }

    static void Pazar()
    {
        var m = M();
        var o = m.d.oyuncu;
        T.Ok(!m.SatinAl(0, 0, 1).ok && !m.MalAl(0, "demir", 1).ok && !m.ErzakAl(0, 1).ok, "disaridan alisveris olmaz");
        Isinla(m, 0);
        var y = m.Yer(0);
        T.Ok(y.dukkan.Count >= 10, "sehir dukkani dolu", y.dukkan.Count.ToString());
        o.altin = 100000;
        var e = y.dukkan[0];
        string id = e.id; int f = m.AlisFiyat(0, e), a0 = o.altin;
        T.Ok(m.SatinAl(0, 0, 1).ok && o.altin == a0 - f && o.envanter.Exists(q => q.id == id), "satin al");
        int sira = o.envanter.FindIndex(q => q.id == id), sf = m.SatisFiyat(0, o.envanter[sira]);
        T.Ok(sf < f, "satis alistan ucuz", sf + " " + f);
        a0 = o.altin; T.Ok(m.Sat(0, sira, 1).ok && o.altin == a0 + sf && !o.envanter.Exists(q => q.id == id), "sat");
        foreach (var t in Esyalar.Hepsi) for (int k = 0; k < 5; k++) { var q = new Esya(t.id, k); o.yetenek[4] = 10; bool iyi = m.SatisFiyat(0, q) < m.AlisFiyat(0, q);
            o.yetenek[4] = 0; if (!iyi || m.SatisFiyat(0, q) >= m.AlisFiyat(0, q)) T.Ok(false, "alsat makinesi " + t.id); }
        T.Ok(!m.SatinAl(0, 99, 1).ok && !m.SatinAl(0, -1, 1).ok && !m.SatinAl(0, 0, 0).ok && !m.Sat(0, 99, 1).ok && !m.Sat(-1, 0, 1).ok && m.AlisFiyat(0, null) == 0
            && m.SatisFiyat(0, new Esya("yok")) == 0, "gecersiz alisveris");
        o.altin = 1; T.Ok(!m.SatinAl(0, 0, 1).ok, "parasiz alis"); o.altin = 100000;
        // mallar
        int p1 = m.MalFiyat(0, "kumas", true);
        T.Ok(m.MalAl(0, "mal:kumas", 8).ok && m.MalFiyat(0, "kumas", true) > p1, "talep fiyati yukseltir", p1 + " " + m.MalFiyat(0, "kumas", true));
        T.Ok(m.MalFiyat(0, "kumas", false) < m.MalFiyat(0, "kumas", true), "mal satisi alistan ucuz");
        a0 = o.altin; int kumas = o.envanter.Find(q => q.id == "mal:kumas").adet;
        T.Ok(m.MalSat(0, "kumas", 3).ok && o.altin > a0 && o.envanter.Find(q => q.id == "mal:kumas").adet == kumas - 3, "mal sat");
        T.Ok(!m.MalSat(0, "tuz", 1).ok && !m.MalAl(0, "yok", 1).ok && !m.MalAl(0, "tuz", 0).ok && m.MalFiyat(0, "yok", true) == 0 && m.MalFiyat(99, "tuz", true) == 0, "gecersiz mal");
        int al = m.MalAl(0, "kumas", 999).ok ? o.envanter.Find(q => q.id == "mal:kumas").adet : 0;
        T.Ok(al < 100, "stok sinirli", al.ToString());
        // ticaret kari: en iyi tur makul
        o.envanter.Clear();
        float enIyi = 0; string rota = "";
        foreach (var x in m.d.yerlesimler) foreach (var z in m.d.yerlesimler)
            {
                if (x == z || x.id == 9 || z.id == 9) continue;
                float uz = (x.konum - z.konum).magnitude * 1.25f / 7.5f / 24;                 // gun
                foreach (var (mal, _, _, _) in Esyalar.Mallar)
                {
                    int n = 10; if (x.stok[mal] < n) continue;
                    float kar = (m.MalTutar(z.id, mal, n, false) - m.MalTutar(x.id, mal, n, true));
                    if (kar / (uz + .6f) > enIyi) { enIyi = kar / (uz + .6f); rota = $"{mal} {x.ad}->{z.ad} kar {kar:0} gun {uz:0.0}"; }
                }
            }
        Console.WriteLine($"  en karli ticaret (10 birim): gunde {enIyi:0} altin, {rota}");
        T.Ok(enIyi > 25 && enIyi < 330, "ticaret karli ama para makinesi degil", rota);
        // erzak
        a0 = o.altin; float er = m.OyuncuGrup.erzak;
        T.Ok(m.ErzakAl(0, 10).ok && Yakin(m.OyuncuGrup.erzak, er + 10) && o.altin == a0 - 10 * m.ErzakFiyat(0) && !m.ErzakAl(0, 0).ok, "erzak al");
        // kusanma
        o.envanter.Clear();
        m.EnvanterEkle(new Esya("s:cekic", 2)); m.EnvanterEkle(new Esya("m:ketil")); m.EnvanterEkle(new Esya("mal:tuz", 1, 4)); m.EnvanterEkle(new Esya("yok")); m.EnvanterEkle(null);
        T.Ok(o.envanter.Count == 3, "bilinmeyen esya eklenmez");
        T.Ok(m.YuvayaUyar(o.envanter[0], 0) && m.YuvayaUyar(o.envanter[0], 3) && !m.YuvayaUyar(o.envanter[0], 4) && !m.YuvayaUyar(o.envanter[2], 0) && !m.YuvayaUyar(null, 0)
            && !m.YuvayaUyar(o.envanter[1], -1), "yuva uyumu");
        var eskiK = o.kusanilan[0].id;
        T.Ok(m.Kusan(0, 0).ok && o.kusanilan[0].id == "s:cekic" && o.kusanilan[0].kalite == 2 && o.envanter.Exists(q => q.id == eskiK), "kusan, eskisi envantere");
        T.Ok(!m.Kusan(0, 0).ok, "yanlis yuva");
        int ket = o.envanter.FindIndex(q => q.id == "m:ketil");
        T.Ok(!m.Kusan(ket, 0).ok && m.Kusan(ket, 4).ok && !m.Kusan(99, 0).ok, "migfer yuvasi");
        T.Ok(m.Cikar(0).ok && o.kusanilan[0] == null && !m.Cikar(0).ok && !m.Cikar(-1).ok && !m.Cikar(50).ok, "cikar");
        T.Ok(m.EsyalariSat(0).ok && o.envanter.Exists(q => q.id == "mal:tuz") && !m.EsyalariSat(0).ok, "ganimeti sat: mallar kalir");
    }

    static void YerlesimT()
    {
        var m = M();
        var g = m.OyuncuGrup;
        var o = m.d.oyuncu;
        T.Ok(!m.YerlesimeGir(1).ok && !m.YerlesimeGir(-1).ok, "uzaktan ya da gecersiz giris olmaz");
        g.konum = m.Yer(9).konum + new Vector2(-20, 0);
        m.GitYerlesim(9);
        T.Ok(IlerleKadar(m, () => g.durum == GrupDurum.Bekle || m.karsilasma != null, 20) && (m.karsilasma != null || m.KapidakiYer == 9), "haydut kalesinin kapisinda durur");
        if (m.karsilasma != null) m.KarsilasmaSec(KarsilasmaSecim.GeriCekil);
        T.Ok(g.yerlesim < 0 && !m.Girilir(9), "Kargayuva'ya girilmez");
        Isinla(m, 10); m.d.dokunulmaz = 1e9;
        g.askerler[0].saglam = 3; g.askerler[0].yarali = 4; o.can = .3f; o.altin = 500;
        double s0 = m.d.saat;
        var c = m.Dinlen(10, 24);
        T.Ok(c.ok && Math.Abs(m.d.saat - s0 - 24) < .3 && o.can > .95f && g.askerler[0].yarali < 3, "dinlenme", c.mesaj + $" can {o.can} yarali {g.askerler[0].yarali}");
        T.Ok(o.altin < 500 && !m.Dinlen(0, 5).ok && !m.Dinlen(10, 0).ok && !m.Dinlen(10, float.NaN).ok, "han ucreti ve gecersiz dinlenme");
        T.Ok(!m.YapiKur(10, Yapi.Ambar).ok, "baskasinin koyune yapi olmaz");
        // yapilar
        foreach (int i in new[] { 4, 12, 13 }) m.Yer(i).devlet = 3;
        o.altin = 100000;
        for (int i = 0; i < 5; i++) m.Yer(4).yapi[i] = 0;
        int f = m.YapiFiyat(4, Yapi.Sur), a0 = o.altin; float sg = m.SavunmaGucu(4);
        T.Ok(f > 0 && m.YapiKur(4, Yapi.Sur).ok && o.altin == a0 - f && m.Yer(4).insaat == 0, "sur insaati");
        T.Ok(!m.YapiKur(4, Yapi.Kapi).ok, "ayni anda tek insaat");
        m.Dinlen(10, 40);
        T.Ok(m.Yer(4).yapi[0] == 1 && m.Yer(4).insaat == -1 && m.SavunmaGucu(4) > sg, "insaat biter, savunma artar");
        m.Yer(4).yapi[0] = 3; T.Ok(!m.YapiKur(4, Yapi.Sur).ok && m.YapiFiyat(4, Yapi.Sur) == 0 && m.YapiSure(4, Yapi.Sur) == 0, "ust seviye");
        T.Ok(!m.YapiKur(12, Yapi.Sur).ok && m.YapiKur(12, Yapi.Ambar).ok && !m.YapiKur(77, Yapi.Sur).ok && !m.YapiKur(4, (Yapi)9).ok, "koyde yalniz ambar ve kisla");
        for (int i = 0; i < 5; i++) for (int v = 1; v < 4; v++) T.Ok(m.YapiAciklama((Yapi)i, v).Length > 10, "yapi aciklamasi");
        T.Ok(m.VergiGeliri(4) > 0 && m.GunlukGelir(3) > m.VergiGeliri(4) && m.GunlukGider(3) > 0 && m.VergiGeliri(-1) == 0 && m.VergiGeliri(9) == 0, "gelir gider");
        // yagma
        m.YerlesimdenCik();
        T.Ok(!m.KoyYagmala(10).ok || true, "yagma cagrisi");
        m = M(12); g = m.OyuncuGrup; Bosalt(m); Ordu(m, 20);
        g.konum = m.Yer(11).konum + new Vector2(5, 0);
        T.Ok(!m.KoyYagmala(0).ok && !m.KoyYagmala(10).ok && !m.KoyYagmala(-1).ok, "gecersiz yagma");
        a0 = m.d.oyuncu.altin;
        c = m.KoyYagmala(11);
        T.Ok(c.ok && m.d.oyuncu.altin > a0 && m.Dusman(3, 0) && m.d.oyuncu.itibar < 0, "yagma: altin, savas, itibar", c.mesaj);
        T.Ok(!m.KoyYagmala(11).ok, "ust uste yagma olmaz");
        g.konum = m.Yer(10).konum + new Vector2(20, 5); m.GitYerlesim(10);
        IlerleKadar(m, () => g.durum == GrupDurum.Bekle, 20);
        T.Ok(m.KapidakiYer == 10 && g.yerlesim < 0, "dusman koyunun kapisinda durur");
    }

    static int Teklif(SeferMotoru m, int yer, GorevTur tur, Func<GorevT, bool> uygun = null)
    {
        for (int i = 0; i < 400; i++)
        {
            var y = m.Yer(yer);
            int s = y.teklifler.FindIndex(q => q.tur == tur && (uygun == null || uygun(q)));
            if (s >= 0) return s;
            y.teklifT = 0; y.gunT = 0;
            foreach (var h in m.d.gruplar) h.sonKarar = 1e9;
            m.Adim(.01f);
            if (m.karsilasma != null) m.KarsilasmaSec(KarsilasmaSecim.GeriCekil);
        }
        return -1;
    }

    static void Gorev()
    {
        // haydut avi
        var m = M(21); var g = m.OyuncuGrup; m.d.dokunulmaz = 1e9; Isinla(m, 10); Ordu(m, 45);
        int s = m.Yer(10).teklifler.FindIndex(q => q.tur == GorevTur.HaydutAvi);
        T.Ok(s >= 0, "ilk teklif haydut avi");
        T.Ok(!m.GorevAl(10, 99).ok && !m.GorevAl(0, 0).ok, "gecersiz gorev alma");
        T.Ok(m.GorevAl(10, s).ok && m.d.gorevler.Count == 1, "gorev alinir");
        var gv = m.d.gorevler[0]; var h = m.GrupBul(gv.hedefGrup);
        T.Ok(h != null && m.GorevHedefi(gv) == h.konum && m.dunya.YolBul(g.konum, h.konum).Count > 1, "hedef haritada ve ulasilir");
        int a0 = m.d.oyuncu.altin; float it = m.d.oyuncu.itibar;
        m.GitGrup(h.id);
        T.Ok(IlerleKadar(m, () => m.karsilasma != null, 60), "hedefe ulasilir");
        m.KarsilasmaSec(KarsilasmaSecim.Otomatik);
        T.Ok(gv.durum == GorevDurum.Tamam && m.d.oyuncu.altin >= a0 + gv.odulAltin && m.d.oyuncu.itibar > it, "odul", gv.durum.ToString());
        // erzak ulastir
        s = Teklif(m, 10, GorevTur.ErzakUlastir, q => q.mal == "erzak");
        if (g.yerlesim != 10) Isinla(m, 10);
        T.Ok(s >= 0 && m.GorevAl(10, s).ok, "erzak gorevi");
        gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); g.erzak = gv.adet - 1;
        Isinla(m, gv.hedefYer); T.Ok(gv.durum == GorevDurum.Aktif, "eksik erzakla bitmez");
        m.YerlesimdenCik(); g.erzak = gv.adet + 5; Isinla(m, gv.hedefYer);
        T.Ok(gv.durum == GorevDurum.Tamam && Yakin(g.erzak, 5, .5f), "teslim", g.erzak.ToString());
        s = Teklif(m, 0, GorevTur.ErzakUlastir, q => q.mal != "erzak"); Isinla(m, 0);
        T.Ok(m.GorevAl(0, s).ok, "mal gorevi"); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); m.EnvanterEkle(new Esya("mal:" + gv.mal, 1, gv.adet + 2)); Isinla(m, gv.hedefYer);
        T.Ok(gv.durum == GorevDurum.Tamam && m.d.oyuncu.envanter.Find(q => q.id == "mal:" + gv.mal).adet == 2, "mal teslimi");
        // sure dolumu ve birakma
        s = Teklif(m, 10, GorevTur.HaydutAvi); Isinla(m, 10); m.GorevAl(10, s); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); gv.biter = m.d.saat + .2; m.Adim(1);
        T.Ok(gv.durum == GorevDurum.Basarisiz && m.GrupBul(gv.hedefGrup)?.gorev < 0, "sure dolunca basarisiz");
        s = Teklif(m, 10, GorevTur.HaydutAvi); m.GorevAl(10, s); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif);
        T.Ok(m.GorevBirak(gv.id).ok && gv.durum == GorevDurum.Basarisiz && !m.GorevBirak(gv.id).ok && !m.GorevBirak(-5).ok && m.GorevHedefi(null) == null, "birakma");
        // koy koruma: iceride bekle
        m = M(22); g = m.OyuncuGrup; Ordu(m, 45); Isinla(m, 12); s = Teklif(m, 12, GorevTur.KoyKoruma); Isinla(m, 12);
        T.Ok(m.GorevAl(12, s).ok, "koy koruma"); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif);
        foreach (var q in m.d.gruplar) if (q.id != 0 && q.id != gv.hedefGrup) q.sonKarar = 1e9; m.d.dokunulmaz = 0;
        T.Ok(IlerleKadar(m, () => m.karsilasma != null, 60) && m.karsilasma.tur == KarsilasmaTur.KoySavunmasi, "akincilar koye gelir", m.karsilasma?.tur.ToString());
        var sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        T.Ok(sg != null && sg.tur == SavasTur.KoySavunma && sg.sahne == "Koy" && sg.taraf[0].Toplam > 45, "koy sahnesi, milis yanimizda", sg?.taraf[0].Toplam.ToString());
        m.SavasBitti(Sonuc(sg, true)); T.Ok(gv.durum == GorevDurum.Tamam, "koy kurtuldu");
        // koy koruma: gelmezse yagma
        m = M(23); g = m.OyuncuGrup; Isinla(m, 12); s = Teklif(m, 12, GorevTur.KoyKoruma); Isinla(m, 12); m.GorevAl(12, s); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif);
            m.d.dokunulmaz = 1e9; Isinla(m, 0); Bosalt2(m, m.GrupBul(gv.hedefGrup));
        T.Ok(IlerleKadar(m, () => gv.durum != GorevDurum.Aktif, 90) && gv.durum == GorevDurum.Basarisiz && m.d.saat - m.Yer(12).yagmaT < 5, "savunulmayan koy yagmalanir",
            gv.durum + " " + m.GrupBul(gv.hedefGrup)?.durum + " " + m.d.saat);
        // kamp
        m = M(24); g = m.OyuncuGrup; Ordu(m, 55); m.d.dokunulmaz = 1e9; Isinla(m, 4); s = Teklif(m, 4, GorevTur.KampTemizle); Isinla(m, 4);
        T.Ok(m.GorevAl(4, s).ok, "kamp gorevi"); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); m.YerlesimdenCik();
            g.konum = m.Kamp(gv.hedefKamp).konum + new Vector2(6, 0); m.GitKamp(gv.hedefKamp);
        T.Ok(IlerleKadar(m, () => m.karsilasma != null, 20) && m.karsilasma.tur == KarsilasmaTur.KampaSaldirdin, "kamp karsilasmasi");
        sg = m.KarsilasmaSec(KarsilasmaSecim.Savas); T.Ok(sg.sahne == "Kamp" && sg.tur == SavasTur.KampBaskini, "kamp sahnesi");
        m.SavasBitti(Sonuc(sg, true)); T.Ok(gv.durum == GorevDurum.Tamam && !m.Kamp(gv.hedefKamp).aktif, "kamp dagildi");
        Isinla(m, 0); m.d.oyuncu.altin = 1000000; g.erzak = 100000; for (int i = 0; i < 40 && !m.Kamp(gv.hedefKamp).aktif; i++) m.Adim(24);
        T.Ok(m.Kamp(gv.hedefKamp).aktif, "kamp sonra yeniden kurulur");
        // komutan
        m = M(25); g = m.OyuncuGrup; Ordu(m, 55); m.d.dokunulmaz = 1e9; Isinla(m, 4); s = Teklif(m, 4, GorevTur.KomutanYen, q => q.hedefGrup < 0); Isinla(m, 4);
        T.Ok(m.GorevAl(4, s).ok, "haydut beyi"); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); h = m.GrupBul(gv.hedefGrup);
            T.Ok(h != null && h.lord >= 0 && m.LordBul(h.lord) != null, "beyin lord kaydi");
        m.YerlesimdenCik(); g.konum = DunyaUret.I.YakinGecilir(h.konum + new Vector2(4, 0)); m.GitGrup(h.id); IlerleKadar(m, () => m.karsilasma != null, 20);
        sg = m.KarsilasmaSec(KarsilasmaSecim.Savas); T.Ok(sg?.taraf[1].komutan != null && sg.taraf[1].komutan.ad == h.ad, "komutan savasta");
        m.SavasBitti(Sonuc(sg, true)); T.Ok(gv.durum == GorevDurum.Tamam, "bey yenildi");
        // eskort: kervani izle, pusu
        m = M(26); g = m.OyuncuGrup; Ordu(m, 45); Isinla(m, 0); s = Teklif(m, 0, GorevTur.KervanEskort); Isinla(m, 0);
        T.Ok(s >= 0 && m.GorevAl(0, s).ok, "eskort"); gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif); h = m.GrupBul(gv.hedefGrup);
        m.d.dokunulmaz = 1e9; m.Adim(6); T.Ok((h.konum - m.Yer(0).konum).magnitude < 3, "oyuncu cikmadan kervan bekler");
        m.GitGrup(h.id); bool pusu = false;
        for (int i = 0; i < 4000 && gv.durum == GorevDurum.Aktif; i++)
        {
            m.Adim(.1f);
            if (m.karsilasma != null) { if (m.karsilasma.dostlar.Contains(h.id)) pusu = true; m.KarsilasmaSec(KarsilasmaSecim.Otomatik); Ordu(m, 45); }
            if (g.durum == GrupDurum.Bekle && m.GrupBul(h.id) != null) m.GitGrup(h.id);
        }
        T.Ok(gv.durum == GorevDurum.Tamam && pusu, "eskort tamamlandi, pusu yasandi", gv.durum + " pusu " + pusu);
        // kale savunma
        m = M(27); g = m.OyuncuGrup; Ordu(m, 60); m.d.oyuncu.seviye = 5; var bey = m.d.gruplar.Find(q => q.tur == GrupTur.Lord && q.devlet == 1); Bosalt2(m, bey);
        bey.yerlesim = -1; bey.konum = m.Yer(4).konum + new Vector2(7, 0); bey.durum = GrupDurum.Kusat; bey.hedefId = 4; m.Yer(4).kusatan = bey.id; m.Yer(4).kusatmaBas = m.d.saat;
            bey.askerler.Clear(); bey.askerler.Add(new AskerYigin("b_akinci", 30)); bey.sonKarar = 1e9;
        Isinla(m, 0); s = Teklif(m, 0, GorevTur.KaleSavunma); Isinla(m, 0); T.Ok(s >= 0 && m.GorevAl(0, s).ok, "kale savunma gorevi");
            gv = m.d.gorevler.Find(q => q.durum == GorevDurum.Aktif);
        m.YerlesimdenCik(); g.konum = bey.konum + new Vector2(6, 0); m.GitGrup(bey.id); IlerleKadar(m, () => m.karsilasma != null, 20);
        T.Ok(m.karsilasma != null && m.karsilasma.tur == KarsilasmaTur.GrubaSaldirdin, "kusatmaciya saldiri"); m.KarsilasmaSec(KarsilasmaSecim.Otomatik);
        m.Adim(1); T.Ok(gv.durum == GorevDurum.Tamam && m.Yer(4).kusatan < 0 && m.Dusman(3, 1), "kale kurtuldu, Boran dusman", gv.durum.ToString());
    }

    static void Bosalt2(SeferMotoru m, Grup kalan) { m.d.gruplar.RemoveAll(q => q.id != 0 && q != kalan); m.d.nufusT = 1e9; foreach (var v in m.d.devletler) v.sonStrateji = 1e9;
        foreach (var l in m.d.lordlar) if (l.id != kalan.lord) { l.grup = -1; l.donus = 1e9; } }

    /// <summary>Sahnenin dondurecegi sonuc: kazanan %15, kaybeden %70 kayip.</summary>
    static SavasSonuc Sonuc(SavasGirdi g, bool kazandi)
    {
        var s = new SavasSonuc { kazandi = kazandi, oyuncuCan = .6f, oyuncuDevirdigi = 5, sure = 180 };
        for (int t = 0; t < 2; t++)
            foreach (var a in g.taraf[t].askerler)
            {
                bool k = (t == 0) == kazandi;
                int n = Mathf.RoundToInt(a.saglam * (k ? .15f : .7f)), y = n * 2 / 5;
                s.kayip[t][a.tip] = new KayipT { giren = a.saglam, olen = n - y, yarali = y, kacan = k ? 0 : a.saglam - n };
            }
        return s;
    }

    static void Karsilasma_()
    {
        var m = M(31); var g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 30);
        var h = Haydut(m, 12, new Vector2(2, 0));
        m.GitGrup(h.id); IlerleKadar(m, () => m.karsilasma != null, 3);
        var k = m.karsilasma;
        T.Ok(k != null && k.tur == KarsilasmaTur.GrubaSaldirdin && k.dusmanca && k.onlarSayi == 12 && k.bizSayi == 31 && k.kazanmaSansi > .9f && !k.kacOlur, "gruba saldirdin",
            k == null ? "yok " + g.durum + " " + (h.konum - g.konum).magnitude : $"{k.tur} {k.onlarSayi} {k.bizSayi} {k.kazanmaSansi} {k.kacOlur}");
        double s0 = m.d.saat; m.Adim(5); T.Ok(m.d.saat == s0, "karsilasmada zaman durur");
        m.GitNokta(new Vector2(300, 200)); T.Ok(g.durum == GrupDurum.Bekle, "karsilasmada emir alinmaz");
        T.Ok(m.KarsilasmaSec(KarsilasmaSecim.Kac) == null && m.karsilasma != null, "kapali secenek yok sayilir");
        m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); T.Ok(m.karsilasma == null && SeferMotoru.Say(g.askerler) == 30, "kendi saldirimizdan kayipsiz vazgecme");
        // savas
        g.konum = h.konum + new Vector2(2, 0); m.GitGrup(h.id); m.Adim(.1f);
        var sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        T.Ok(sg != null && m.bekleyenSavas == sg && m.karsilasma == null && sg.taraf[0].Toplam == 30 && sg.taraf[1].Toplam == 12 && sg.taraf[0].devlet == 3
            && sg.taraf[1].devlet == 4 && sg.oyuncu == m.d.oyuncu && sg.tur == SavasTur.Meydan, "savas girdisi");
        T.Ok(sg.taraf[0].saldiran && !sg.taraf[1].saldiran && sg.taraf[0].sancak != null && sg.yerAd != "", "girdi ayrintilari");
        m.Adim(3); T.Ok(m.d.saat == s0 || m.d.saat - s0 < 1, "savasta zaman durur");
        int a0 = m.d.oyuncu.altin;
        var oz = m.SavasBitti(Sonuc(sg, true));
        T.Ok(oz != null && oz.kazandi && oz == m.sonOzet && oz.altin > 60 && m.d.oyuncu.altin == a0 + oz.altin && oz.xp > 20 && oz.ganimet.Count > 0 && oz.bizim.Count > 0
            && oz.onlarin.Count > 0, "zafer ozeti");
        T.Ok(SeferMotoru.SayTum(g.askerler) == 27 || SeferMotoru.SayTum(g.askerler) == 28, "olenler dustu, yaralilar kaldi", SeferMotoru.SayTum(g.askerler).ToString());
        T.Ok(SeferMotoru.SayYarali(g.askerler) == 1 && g.askerler[0].xp > 100, "yarali ve deneyim", SeferMotoru.SayYarali(g.askerler) + " xp " + g.askerler[0].xp);
        m.Adim(.1f); T.Ok(m.GrupBul(h.id) == null && m.bekleyenSavas == null, "yenilen cete silindi");
        int env = m.d.oyuncu.envanter.Count; var ilk = oz.ganimet[0]; m.GanimetAl(oz, new List<Esya> { ilk });
        T.Ok(m.d.oyuncu.envanter.Count == env + (ilk.id == "erzak" ? 0 : 1) && m.sonOzet == null, "secilen ganimet"); m.GanimetAl(null, null);
        T.Ok(m.SavasBitti(new SavasSonuc { kazandi = true }) == null, "savas yokken SavasBitti");
        // asiri ve bos sonuc
        h = Haydut2(m, 10); g.konum = h.konum + new Vector2(1, 0); m.GitGrup(h.id); m.Adim(.1f); sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        var bozuk = new SavasSonuc { kazandi = true, oyuncuCan = 5 }; bozuk.kayip[0]["a_agir"] = new KayipT { giren = 999, olen = 5000, yarali = 900 };
            bozuk.kayip[1]["yok"] = new KayipT { olen = 4 }; bozuk.kayip[0]["b_acemi"] = new KayipT { olen = 3 };
        m.SavasBitti(bozuk); T.Ok(SeferMotoru.SayTum(g.askerler) <= 2 && m.d.oyuncu.can <= 1, "asiri kayip sinirlanir (yalniz saglamlar olur)", SeferMotoru.SayTum(g.askerler).ToString());
        Ordu(m, 30); h = Haydut2(m, 10); g.konum = h.konum + new Vector2(1, 0); m.GitGrup(h.id); m.Adim(.1f); m.KarsilasmaSec(KarsilasmaSecim.Savas); oz = m.SavasBitti(null);
            T.Ok(oz != null && !oz.kazandi && SeferMotoru.SayTum(g.askerler) > 10, "null sonuc cekilme sayilir", (oz == null) + " " + SeferMotoru.SayTum(g.askerler));
        // haydut saldirisi, harac, kacis, artci
        for (int t = 0; t < 3; t++)
        {
            m = M(32 + t); g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 12, "a_acemi"); m.d.saat = 100; m.d.oyuncu.altin = 1000; h = Haydut2(m, 26);
                g.konum = DunyaUret.I.YakinGecilir(new Vector2(262, 262)); h.konum = g.konum + new Vector2(7, 0); h.sonKarar = 0; h.durum = GrupDurum.Devriye; h.yol = null;
                m.Kamp(0).konum = g.konum;
            T.Ok(IlerleKadar(m, () => m.karsilasma != null, 40) && m.karsilasma.tur == KarsilasmaTur.GrupSaldirdi, "guclu cete saldirir");
            k = m.karsilasma; T.Ok(k.kacOlur && k.kacmaSansi > 0 && k.kacmaSansi < 1 && k.konusOlur && k.harac > 0 && k.kazanmaSansi < .3f, "secenekler",
                $"kac {k.kacmaSansi} harac {k.harac} sans {k.kazanmaSansi}");
            int p0 = m.d.oyuncu.altin; if (t == 0) { m.KarsilasmaSec(KarsilasmaSecim.Konus);
                T.Ok(m.karsilasma == null && m.d.oyuncu.altin == p0 - k.harac && SeferMotoru.Say(g.askerler) == 12, "harac", m.d.oyuncu.altin + " " + p0 + " " + k.harac); m.Adim(6);
                T.Ok(m.karsilasma == null, "haractan sonra rahat birakirlar"); }
            if (t == 1) { m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); T.Ok(m.karsilasma == null && SeferMotoru.SayTum(g.askerler) <= 12 && SeferMotoru.SayTum(g.askerler) >= 8
                && (g.konum - h.konum).magnitude > 12, "artci kaybiyla cekilme"); }
            if (t == 2) { k.kacmaSansi = 0; m.KarsilasmaSec(KarsilasmaSecim.Kac);
                T.Ok(m.karsilasma != null && !m.karsilasma.kacOlur && !m.karsilasma.cekilOlur, "basarisiz kacis savasa zorlar"); m.KarsilasmaSec(KarsilasmaSecim.GeriCekil);
                T.Ok(m.karsilasma != null, "artik cekilinmez"); k.kacOlur = true; k.kacmaSansi = 1; m.KarsilasmaSec(KarsilasmaSecim.Kac); T.Ok(m.karsilasma == null, "basarili kacis"); }
        }
        // ilk iki gun ezici cete saldirmaz
        m = M(35); g = m.OyuncuGrup; Bosalt3(m); h = Haydut2(m, 30); h.konum = g.konum + new Vector2(8, 0); h.sonKarar = 0; h.durum = GrupDurum.Devriye; m.Kamp(0).konum = g.konum;
        for (int i = 0; i < 300 && m.karsilasma == null; i++) m.Adim(.1f); T.Ok(m.karsilasma == null, "ilk iki gun ezici cete saldirmaz");
        // tarafsiz lord ve kervan
        m = M(36); g = m.OyuncuGrup; Ordu(m, 60); var l = m.d.gruplar.Find(q => q.tur == GrupTur.Lord && q.devlet == 2); Bosalt2(m, l); l.yerlesim = -1; l.durum = GrupDurum.Bekle;
            l.sonKarar = 1e9; l.konum = g.konum + new Vector2(2, 0); m.GitGrup(l.id); m.Adim(.1f);
        T.Ok(m.karsilasma != null && !m.karsilasma.dusmanca && m.karsilasma.konusOlur, "tarafsiz lordla rastlasma"); m.KarsilasmaSec(KarsilasmaSecim.Konus);
            T.Ok(m.karsilasma == null && !m.Dusman(3, 2), "konusma savas acmaz");
        m.GitGrup(l.id); m.Adim(.1f); sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
            T.Ok(sg != null && m.Dusman(3, 2) && sg.taraf[1].komutan != null, "tarafsiza saldirmak savas acar"); m.SavasBitti(Sonuc(sg, true)); m.Adim(.1f);
        T.Ok(m.LordBul(l.lord).grup < 0 && m.LordBul(l.lord).donus > m.d.saat + 48, "yenilen lord bir sure sonra doner");
        // suren savasa katilma
        m = M(37); g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 40); h = Haydut2(m, 20); m.d.gruplar.RemoveAll(q => q.id != 0 && q != h);
            var kv = new Grup { id = 9001, tur = GrupTur.Kervan, devlet = 0, ad = "Kervan", konum = h.konum + new Vector2(1, 0), durum = GrupDurum.Bekle, sonKarar = 1e9,
            gunT = 1e9 }; kv.askerler.Add(new AskerYigin("a_piyade", 12)); m.d.gruplar.Add(kv); h.durum = GrupDurum.Kovala; h.hedefId = 9001; h.kovalaBas = m.d.saat;
        g.konum = DunyaUret.I.YakinGecilir(h.konum + new Vector2(5, 0)); m.Adim(.1f); T.Ok(m.d.savaslar.Count == 1 && h.durum == GrupDurum.Savasta && kv.durum == GrupDurum.Savasta,
            "harita savasi basladi");
        m.GitGrup(h.id); IlerleKadar(m, () => m.karsilasma != null, 1.2f); T.Ok(m.karsilasma != null && m.karsilasma.tur == KarsilasmaTur.SavasaKatil
            && m.karsilasma.dostlar.Contains(9001), "savasa katilma", m.karsilasma?.tur.ToString());
        sg = m.KarsilasmaSec(KarsilasmaSecim.Savas); T.Ok(sg.taraf[0].Toplam == 52, "kervan muhafizlari yanimizda"); float il = m.DevletAl(0).oyuncuIliski;
            m.SavasBitti(Sonuc(sg, true)); m.Adim(.1f);
        T.Ok(m.d.savaslar.Count == 0 && kv.durum != GrupDurum.Savasta && m.GrupBul(h.id) == null && m.DevletAl(0).oyuncuIliski > il && SeferMotoru.SayTum(kv.askerler) < 12,
            "kayip dostlara da dagitildi, iliski artti");
        // yapay zeka savasi kendi biter
        m = M(38); Bosalt3(m); h = Haydut2(m, 25); m.d.gruplar.RemoveAll(q => q.id != 0 && q != h);
            kv = new Grup { id = 9002, tur = GrupTur.Kervan, devlet = 0, ad = "Kervan", konum = h.konum + new Vector2(1, 0), durum = GrupDurum.Bekle, sonKarar = 1e9, gunT = 1e9 };
            kv.askerler.Add(new AskerYigin("a_acemi", 6)); m.d.gruplar.Add(kv); h.durum = GrupDurum.Kovala; h.hedefId = 9002; h.kovalaBas = m.d.saat; m.d.dokunulmaz = 1e9; m.Adim(6);
        T.Ok(m.d.savaslar.Count == 0 && m.GrupBul(9002) == null && m.GrupBul(h.id) != null, "haydutlar kervani dagitti");
        T.Ok(m.SaldiriSansi(null) == 0 && m.HucumSansi(-1) == 0 && m.KampSansi(77) == 0 && m.KampSansi(1) > 0, "sans sorgulari");
    }

    static void Bosalt3(SeferMotoru m) { m.d.nufusT = 1e9; foreach (var v in m.d.devletler) v.sonStrateji = 1e9; foreach (var q in m.d.gruplar) if (q.id != 0) { q.sonKarar = 1e9;
        q.gunT = 1e9; if (q.tur != GrupTur.Haydut) { q.durum = GrupDurum.Bekle; } else { q.durum = GrupDurum.Bekle; q.konum = DunyaUret.I.YakinGecilir(new Vector2(700, 300));
        } } foreach (var l in m.d.lordlar) if (l.grup < 0) l.donus = 1e9; }
    static Grup Haydut2(SeferMotoru m, int n) { foreach (var q in m.d.gruplar) if (q.tur == GrupTur.Haydut) { q.askerler.Clear(); q.askerler.Add(new AskerYigin("h_haydut", n));
        q.konum = DunyaUret.I.YakinGecilir(new Vector2(280, 262)); q.durum = GrupDurum.Bekle; q.sonKarar = 1e9; q.gunT = 1e9; q.gorev = -1; q.kaynakId = 0; q.altin = 0; return q;
        } return null; }

    static void Yenilgi()
    {
        var m = M(41); var g = m.OyuncuGrup; Ordu(m, 40); m.d.oyuncu.altin = 1000; m.d.saat = 200; Bosalt3(m);
        var h = Haydut2(m, 60); g.konum = h.konum + new Vector2(1, 0); m.GitGrup(h.id); m.Adim(.1f);
        var sg = m.KarsilasmaSec(KarsilasmaSecim.Savas); double s0 = m.d.saat;
        var oz = m.SavasBitti(Sonuc(sg, false));
        T.Ok(!oz.kazandi && oz.altin < 0 && m.d.oyuncu.altin <= 1000 + oz.altin && m.d.oyuncu.altin >= 400, "esaret: altinin bir kismi gider", m.d.oyuncu.altin.ToString());
        int n = SeferMotoru.SayTum(g.askerler); T.Ok(n >= 4 && n <= 16, "birkac sadik adam", n.ToString());
        T.Ok(m.d.saat - s0 >= 13 && m.d.saat - s0 <= 25 && g.durum == GrupDurum.Bekle && g.yerlesim < 0 && m.dunya.Gecilir(g.konum), "saatler gecti, haritada serbest");
        bool yakin = false; foreach (var y in m.d.yerlesimler) if (m.Girilir(y.id) && (y.konum - g.konum).magnitude < 18) yakin = true;
            T.Ok(yakin && m.d.dokunulmaz > m.d.saat + 10, "dost yerlesim yakininda ve korunakli");
        T.Ok(m.karsilasma == null && m.d.acikKarsilasma == null, "temiz durum"); m.GitYerlesim(10); T.Ok(g.durum == GrupDurum.Git, "yeniden yola cikar");
        // cekilme
        m = M(42); g = m.OyuncuGrup; Ordu(m, 40); m.d.saat = 200; Bosalt3(m); h = Haydut2(m, 60); g.konum = h.konum + new Vector2(1, 0); m.GitGrup(h.id); m.Adim(.1f);
            sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        var s = new SavasSonuc { cekildi = true, oyuncuCan = .7f }; s.kayip[0]["a_agir"] = new KayipT { giren = 40, olen = 5, yarali = 5 }; int a0 = m.d.oyuncu.altin; s0 = m.d.saat;
            m.SavasBitti(s);
        T.Ok(SeferMotoru.SayTum(g.askerler) >= 24 && m.d.oyuncu.altin == a0 && m.d.saat - s0 < 1, "cekilme esaretten hafif", SeferMotoru.SayTum(g.askerler).ToString());
    }

    static void Kusatma()
    {
        var m = M(51); var g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 60); m.d.dokunulmaz = 1e9;
        T.Ok(!m.KusatmaBaslat(9).ok && !m.KusatmaHucum().ok && m.KusatmaDurumu() == "" && !m.KusatmaBaslat(10).ok && !m.KusatmaBaslat(-1).ok, "uzaktan ya da koye kusatma olmaz");
        g.konum = m.Yer(9).konum + new Vector2(-9, 0);
        T.Ok(m.KapidakiYer == 9 && m.KusatmaBaslat(9).ok && g.durum == GrupDurum.Kusat && m.Yer(9).kusatan == 0 && !m.KusatmaBaslat(9).ok, "kusatma baslar");
        T.Ok(!m.KusatmaHucum().ok && m.KusatmaDurumu().Contains("Koçbaşı"), "hazirlik bitmeden hucum yok", m.KusatmaDurumu());
        float sure = m.KusatmaSuresi(9); T.Ok(sure >= 6 && sure <= 12, "hazirlik 6-10 saat", sure.ToString());
        m.Adim(sure + .3f); T.Ok(m.Yer(9).kusatmaAsama == 1 && m.KusatmaHazirlik() == 1, "kocbasi hazir");
        bool olay = false; foreach (var o in m.olaylar) if (o.metin.Contains("hazır. Hücum")) olay = true; T.Ok(olay, "hazir olayi");
        m.Adim(9.3f); T.Ok(m.Yer(9).kusatmaAsama == 2, "mancinik hazir");
        T.Ok(m.KusatmaHucum().ok && m.karsilasma.tur == KarsilasmaTur.KusatmaHucumu && m.karsilasma.onlarSayi >= 25, "hucum karsilasmasi");
        m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); T.Ok(g.durum == GrupDurum.Kusat && m.Yer(9).kusatan == 0, "vazgecince kusatma surer");
        m.KusatmaHucum(); var sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        T.Ok(sg.tur == SavasTur.KaleSaldiri && sg.sahne == "Kale" && sg.kusatmaHazirlik == 1 && sg.taraf[1].komutan?.ad == "Kara Rüstem"
            && sg.taraf[0].saldiran, "kale sahnesi, Kara Rustem");
        var oz = m.SavasBitti(Sonuc(sg, true));
        T.Ok(oz.fethedilen == 9 && m.Yer(9).devlet == 3 && m.Yer(9).kusatan < 0 && SeferMotoru.Say(m.Yer(9).garnizon) > 0 && g.durum == GrupDurum.Bekle && m.KrallikKurulabilir()
            && m.d.oyuncu.fethedilen == 1, "fetih");
        // aclik
        m = M(52); g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 60); m.d.dokunulmaz = 1e9; m.d.oyuncu.altin = 99999; g.konum = m.Yer(9).konum + new Vector2(-9, 0); m.KusatmaBaslat(9);
            int n0 = SeferMotoru.SayTum(m.Yer(9).garnizon); m.Adim(24 * 5);
        T.Ok(SeferMotoru.SayTum(m.Yer(9).garnizon) < n0 && m.KusatmaDurumu().Contains("açlık"), "aclik garnizonu eritir", n0 + " -> " + SeferMotoru.SayTum(m.Yer(9).garnizon));
        m.GitNokta(g.konum + new Vector2(-20, 0)); T.Ok(m.Yer(9).kusatan < 0 && g.durum == GrupDurum.Git, "yola cikinca kusatma kalkar");
        // tarafsiz devletin kalesi: savas sebebi; yardim ordusu gelir
        m = M(53); g = m.OyuncuGrup; Ordu(m, 45); m.d.oyuncu.altin = 99999; g.konum = m.Yer(4).konum + new Vector2(9, 0);
            T.Ok(m.KusatmaBaslat(4).ok && m.Dusman(3, 0), "tarafsiz kaleyi kusatmak savas acar");
        bool yardim = false; for (int i = 0; i < 24 * 40 && !yardim; i++) { m.Adim(.1f);
            if (i % 240 == 0 && Environment.GetEnvironmentVariable("AYRINTI") != null) { Console.WriteLine($"  gun {i / 240} durum {g.durum} garnizon {SeferMotoru.SayTum(m.Yer(4).garnizon)}"); foreach (var q in m.d.gruplar) if (q.devlet == 0 && q.tur == GrupTur.Lord) Console.WriteLine($"     {q.ad} {q.durum} emir {q.emir}/{q.emirYer} guc {m.GrupGuc(q):0} uz {(q.konum - g.konum).magnitude:0} biz {m.GrupGuc(g):0}"); } if (m.karsilasma != null) { yardim = m.karsilasma.tur == KarsilasmaTur.GrupSaldirdi && m.GrupBul(m.karsilasma.dusmanGrup).devlet == 0; m.KarsilasmaSec(KarsilasmaSecim.Otomatik); Ordu(m, 45); if (g.durum != GrupDurum.Kusat) break; } }
        T.Ok(yardim, "yardim ordusu kusatmaciya saldirir");
        // sehir sahneleri
        foreach (var (yer, sahne) in new[] { (0, "Kale"), (1, "KaleBozkir"), (2, "KaleKuzey"), (8, "KaleKuzey"), (6, "KaleBozkir") })
        {
            m = M(54); g = m.OyuncuGrup; Bosalt3(m); foreach (var q in m.d.gruplar) if (q.id != 0) q.yerlesim = -1; Ordu(m, 90); m.d.dokunulmaz = 1e9;
                g.konum = m.Yer(yer).konum + new Vector2(0, -9); if (!m.dunya.Gecilir(g.konum)) g.konum = m.dunya.YakinGecilir(g.konum);
            T.Ok(m.KusatmaBaslat(yer).ok, "kusat " + m.Yer(yer).ad); m.Adim(14.2f); if (!m.KusatmaHucum().ok) { T.Ok(false, "hucum " + m.Yer(yer).ad); continue; }
            sg = m.KarsilasmaSec(KarsilasmaSecim.Savas); T.Ok(sg.sahne == sahne && sg.yapi.Length == 5, "sahne " + sahne, sg.sahne); m.SavasBitti(Sonuc(sg, false));
                T.Ok(m.Yer(yer).devlet != 3 && m.Yer(yer).kusatan < 0, "basarisiz hucum");
        }
    }

    static void Savunma()
    {
        {                                                                                 // ucuncu tarafin kusatmacisini yenmek: kusatma aninda kalkar
            var m = M(62);
            var g = m.OyuncuGrup;
            var b = m.d.gruplar.Find(q => q.tur == GrupTur.Lord && q.devlet == 1);
            Bosalt2(m, b);
            Ordu(m, 70);
            m.SavasIlan(1);
            b.askerler.Clear();
            b.askerler.Add(new AskerYigin("b_akinci", 20));
            b.yerlesim = -1;
            b.konum = m.Yer(2).konum + new Vector2(0, -8);
            if (!m.dunya.Gecilir(b.konum)) b.konum = m.dunya.YakinGecilir(b.konum);
            b.durum = GrupDurum.Kusat;
            b.hedefId = 2;
            b.sonKarar = 1e9;
            m.Yer(2).kusatan = b.id;
            m.Yer(2).kusatmaBas = m.d.saat;
            g.konum = m.dunya.YakinGecilir(b.konum + new Vector2(1, 0));
            m.GitGrup(b.id);
            IlerleKadar(m, () => m.karsilasma != null, 5);
            m.KarsilasmaSec(KarsilasmaSecim.Otomatik);
            T.Ok(m.GrupBul(b.id) == null && m.Yer(2).kusatan < 0 && DunyaTest.Denetle(m) == null, "yenilen kusatmacinin kusatmasi ayni anda kalkar", DunyaTest.Denetle(m));
        }
        for (int kalan = 0; kalan < 2; kalan++)                                            // hucum surerken onder yok olursa
        {
            var m = M(63);
            m.d.dokunulmaz = 1e9;
            var l = m.d.gruplar.FindAll(q => q.tur == GrupTur.Lord && q.devlet == 1);
            Bosalt3(m);
            var y = m.Yer(0);
            for (int i = 0; i <= kalan; i++)
            {
                l[i].yerlesim = -1;
                l[i].konum = m.dunya.YakinGecilir(y.konum + new Vector2(0, -8));
                l[i].durum = GrupDurum.Kusat;
                l[i].hedefId = 0;
            }
            y.kusatan = l[0].id;
            y.kusatmaBas = m.d.saat - 40;
            y.kusatmaAsama = 1;
            l[0].askerler.Clear();
            l[0].askerler.Add(new AskerYigin("b_pullu", 400));
            l[0].sonKarar = 0;
            T.Ok(IlerleKadar(m, () => m.d.savaslar.Exists(q => q.yerlesim == 0), 6), "hucum haritada basladi");
            l[0].silindi = true;
            m.Adim(.05f);
            bool dogru = kalan == 0 ? y.kusatan < 0 && !m.d.savaslar.Exists(q => q.yerlesim == 0) : y.kusatan == l[1].id;
            T.Ok(dogru && DunyaTest.Denetle(m) == null, "onder yok olunca hucum " + (kalan == 0 ? "biter" : "devredilir"), y.kusatan + " " + DunyaTest.Denetle(m));
        }
        for (int t = 0; t < 4; t++)
        {
            var m = M(61); var g = m.OyuncuGrup; Bosalt3(m); Ordu(m, 45); m.d.oyuncu.altin = 99999;
            var y = m.Yer(9); y.devlet = 3; y.garnizon.Clear(); y.garnizon.Add(new AskerYigin("a_piyade", 15)); m.SavasIlan(1);
            var b = m.d.gruplar.Find(q => q.tur == GrupTur.Lord && q.devlet == 1); Bosalt2(m, b); b.yerlesim = -1; b.askerler.Clear();
                b.askerler.Add(new AskerYigin("b_lamel", 100)); b.moral = 80; b.konum = y.konum + new Vector2(-14, 0); b.emir = SeferMotoru.EMIR_KUSAT; b.emirYer = 9;
                b.emirBiter = 1e9; b.durum = GrupDurum.Devriye; b.sonKarar = 0; b.erzak = 90; b.gunT = 1e9; m.d.dokunulmaz = 0;
            if (t < 2) { g.konum = y.konum + new Vector2(1, 0); T.Ok(m.YerlesimeGir(9).ok, "kaleye gir"); } else if (t == 2) { g.konum = y.konum + new Vector2(0, -20);
                m.d.dokunulmaz = 1e9; } else { g.konum = m.Yer(10).konum + new Vector2(1, 0); m.YerlesimeGir(10); }
            T.Ok(IlerleKadar(m, () => y.kusatan == b.id, 20), "Boran kusatti");
            if (t == 1)                                                                 // huruc
            {
                m.GitNokta(y.konum + new Vector2(-30, 0)); T.Ok(m.karsilasma != null && m.karsilasma.tur == KarsilasmaTur.GrubaSaldirdin && m.karsilasma.yerlesim == 9
                    && m.karsilasma.bizSayi == 61, "huruc: garnizon da cikar", m.karsilasma?.bizSayi.ToString());
                T.Ok(m.karsilasma.kacOlur && m.karsilasma.cekilOlur && m.karsilasma.kacmaSansi > 0, "huructa sizma ve vazgecme secenekleri");
                m.KarsilasmaSec(KarsilasmaSecim.GeriCekil);
                T.Ok(m.karsilasma == null && g.yerlesim == 9, "vazgecince iceride kalir");
                m.GitNokta(y.konum + new Vector2(-30, 0));
                var hs = m.KarsilasmaSec(KarsilasmaSecim.Savas); m.SavasBitti(Sonuc(hs, true)); T.Ok(y.kusatan < 0 && y.devlet == 3, "huruc kusatmayi bozar"); continue;
            }
            if (t == 3) { T.Ok(IlerleKadar(m, () => y.devlet == 1 || y.kusatan < 0, 60) && m.karsilasma == null && y.devlet == 1, "uzaktayken otomatik cozulur ve duser",
                y.devlet.ToString()); T.Ok(SeferMotoru.Say(y.garnizon) > 0 && b.yerlesim == 9, "fatih garnizon birakir"); continue; }
            T.Ok(IlerleKadar(m, () => m.karsilasma != null, 40) && m.karsilasma.tur == KarsilasmaTur.KaleSavunmasi, "hucum aninda savunma karsilasmasi", m.karsilasma?.tur.ToString());
            T.Ok(m.karsilasma.cekilOlur == (t == 2), "icerideyken cekilme yok, disaridayken var");
            var sg = m.KarsilasmaSec(KarsilasmaSecim.Savas);
            T.Ok(sg.tur == SavasTur.KaleSavunma && !sg.taraf[0].saldiran && sg.taraf[0].Toplam == 60 && sg.taraf[1].komutan != null, "savunma girdisi", sg.taraf[0].Toplam.ToString());
            if (t == 0) { m.SavasBitti(Sonuc(sg, true)); T.Ok(y.devlet == 3 && y.kusatan < 0 && g.yerlesim == 9, "kale savunuldu"); }
            else { m.SavasBitti(Sonuc(sg, false)); T.Ok(y.devlet == 1 && g.yerlesim < 0, "savunma kaybedilirse kale duser"); }
        }
    }

    static void Krallik()
    {
        var m = M(71); var v = m.DevletAl(3);
        T.Ok(!m.KrallikVar && !m.KrallikKurulabilir() && !m.KrallikKur("Demir", new Sancak(), 9).ok, "kalesiz krallik olmaz");
        m.Yer(9).devlet = 3; m.Yer(9).garnizon.Clear();
        T.Ok(m.KrallikKurulabilir() && !m.KrallikKur("", new Sancak(), 9).ok && !m.KrallikKur(new string('a', 40), null, 9).ok && !m.KrallikKur("Demir", null, 0).ok
            && !m.KrallikKur("Boran Hanlığı", null, 9).ok && !m.BaskentYap(9).ok, "gecersiz krallik");
        int az = m.AzamiAsker();
        T.Ok(m.KrallikKur(" Demir Krallığı ", new Sancak(2, 3, "112233", "445566"), 9).ok && m.KrallikVar && v.ad == "Demir Krallığı" && v.baskent == 9 && v.sancak.arma == 3
            && m.d.oyuncu.sancak.renkA == "112233", "krallik kuruldu");
        T.Ok(!m.KrallikKurulabilir() && !m.KrallikKur("Yine", null, 9).ok && m.AzamiAsker() > az, "ikinci kez kurulmaz, sinir artar");
        T.Ok(m.d.oyuncu.envanter.Exists(e => e.id == "m:tac") && m.d.oyuncu.envanter.Exists(e => e.id == "s:kilic_sancak"), "kurucu taci ve kilici");
        m.Yer(4).devlet = 3; T.Ok(m.BaskentYap(4).ok && v.baskent == 4 && !m.BaskentYap(4).ok && !m.BaskentYap(12).ok, "baskent tasima"); m.Yer(4).devlet = 0; v.baskent = 9;
        // ilk buyuk saldiri
        int gelen = 0; float ort = 0;
        for (int t = 0; t < 10; t++)
        {
            m = M(80 + t, 1, t % 3); var g = m.OyuncuGrup; Ordu(m, 50, "a_piyade"); m.d.oyuncu.altin = 99999; m.d.saat = 24 * 12; m.Yer(9).devlet = 3; m.Yer(9).garnizon.Clear();
                m.Yer(9).garnizon.Add(new AskerYigin("a_piyade", 15)); m.d.dokunulmaz = 1e9; foreach (var q in m.d.gruplar) { q.gunT = m.d.saat + 5;
                } foreach (var q in m.d.yerlesimler) q.gunT = m.d.saat + 3; m.d.oyuncuGunT = m.d.saat + 8; g.konum = m.Yer(9).konum; m.YerlesimeGir(9);
            m.KrallikKur("Demir", null, 9); double s0 = m.d.saat; bool haber = false; float bizim = m.GrupGuc(g) + SeferMotoru.Guc(m.Yer(9).garnizon);
            for (int i = 0; i < 24 * 60 && m.karsilasma == null; i++) { m.Adim(.1f);
                while (m.olaylar.Count > 0) if (m.olaylar.Dequeue().metin.Contains("kişilik bir orduyla")) haber = true; }
            double gun = (m.d.saat - s0) / 24; float oran = m.karsilasma == null ? 0 : m.GrupGuc(m.GrupBul(m.karsilasma.dusmanGrup)) / bizim;
            if (m.karsilasma != null && haber && gun >= 1 && gun <= 4 && oran > .75f && oran < 1.5f) gelen++; ort += (float)gun;
            if (t == 0) Console.WriteLine($"  ilk saldiri ornegi: {gun:0.0} gun sonra, guc orani {oran:0.00}");
        }
        T.Ok(gelen >= 8, "krallik sonrasi 1-4 gunde uyarili, denk bir ordu gelir", gelen + "/10, ort gun " + (ort / 10).ToString("0.0"));
    }

    static void Diplomasi()
    {
        var m = M(91); var o = m.d.oyuncu; o.altin = 5000;
        T.Ok(!m.BarisTeklif(0, 10).ok && m.BarisBedeli(0) == 0 && !m.SavasIlan(4).ok && !m.SavasIlan(3).ok && !m.SavasIlan(-1).ok, "gecersiz diplomasi");
        T.Ok(m.SavasIlan(0).ok && m.Dusman(3, 0) && m.Dusman(0, 3) && !m.SavasIlan(0).ok && m.DevletAl(0).oyuncuIliski < 0, "savas ilani");
        T.Ok(!m.Girilir(0), "dusman sehrine girilmez");
        int b = m.BarisBedeli(0); T.Ok(b > 100, "baris bedeli", b.ToString());
        T.Ok(!m.BarisTeklif(0, 999999).ok && !m.BarisTeklif(0, -5).ok && !m.BarisTeklif(0, 0).ok && m.Dusman(3, 0), "dusuk teklif reddedilir");
        T.Ok(!m.BarisTeklif(0, b).ok, "elci hemen geri yollanmaz"); m.d.dokunulmaz = 1e9; m.Adim(13);
        b = m.BarisBedeli(0); int a0 = o.altin; T.Ok(m.BarisTeklif(0, b).ok && !m.Dusman(3, 0) && o.altin == a0 - b && !m.SavasIlan(0).ok, "bedeliyle baris, ateskes");
        T.Ok(m.Girilir(0), "barista girilir");
        Isinla(m, 4); m.YerlesimdenCik(); Ordu(m, 40); T.Ok(!m.KusatmaBaslat(4).ok, "ateskeste kusatma olmaz");
    }

    static void Turnuva()
    {
        var m = M(95); var o = m.d.oyuncu; T.Ok(!m.TurnuvaVar(4) && !m.TurnuvaVar(-1) && !m.TurnuvaGir(0, 50).ok, "disaridan turnuva yok");
        m.d.dokunulmaz = 1e9; Isinla(m, 0); m.Yer(0).turnuvaT = m.d.saat - 1; T.Ok(m.TurnuvaVar(0), "turnuva var"); o.altin = 1000;
        T.Ok(!m.TurnuvaGir(0, -1).ok && !m.TurnuvaGir(0, 5000).ok && m.TurnuvaGir(0, 100).ok && o.altin == 900, "bahis"); int odul = m.TurnuvaOdulu(100);
        for (int t = 1; t <= 3; t++)
        {
            var g = m.bekleyenSavas; T.Ok(g != null && g.tur == SavasTur.Turnuva && g.turnuvaTur == t && g.sahne == "Talim" && g.taraf[1].komutan != null
                && g.taraf[1].Toplam == 0, "tur " + t); foreach (var s in g.taraf[1].komutan.silah) T.Ok(Tanimlar.Silah(s) != null, s);
            var oz = m.SavasBitti(new SavasSonuc { kazandi = true, oyuncuCan = .5f }); T.Ok(oz != null && oz.kazandi, "ozet"); if (t < 3) T.Ok(o.altin == 900, "odul sonda");
        }
        T.Ok(m.bekleyenSavas == null && o.altin == 900 + odul && o.turnuva == 1 && !m.TurnuvaVar(0), "sampiyon");
        m.Yer(0).turnuvaT = m.d.saat - 1; m.TurnuvaGir(0, 100); m.SavasBitti(new SavasSonuc { kazandi = false }); T.Ok(m.bekleyenSavas == null && m.d.turnuvaYer < 0, "elenme");
        m.Yer(0).turnuvaT = m.d.saat - 1; m.TurnuvaGir(0, 100); int a = o.altin; var m2 = new SeferMotoru(m.d);
            T.Ok(o.altin == a + 100 && m2.bekleyenSavas == null, "yarida yuklenen turnuva bahsi geri verir");
    }

    static void Sahne()
    {
        var m = M(); var izin = new HashSet<string> { "Ova", "Gecit", "Orman", "Bozkir", "Kar", "Dag" }; var say = new Dictionary<string, int>();
        for (int y = 0; y < DunyaUret.GY; y++) for (int x = 0; x < DunyaUret.GX; x++) { var p = DunyaUret.Merkez(x, y); if (!m.dunya.Gecilir(p)) continue; string s = m.SahneSec(p);
            if (!izin.Contains(s)) T.Ok(false, "bilinmeyen sahne " + s); say[s] = say.TryGetValue(s, out int n) ? n + 1 : 1; }
        T.Ok(say.Count == 6, "alti meydan sahnesi de kullaniliyor", string.Join(",", say)); Console.WriteLine("  sahne dagilimi: " + string.Join(" ", say));
        int cep = 0, tum = 0;                                                             // her gecilir hucre birbirine bagli
        for (int k = 0; k < DunyaUret.GX * DunyaUret.GY; k++) { var tr = (Arazi)m.dunya.tur[k]; if (tr == Arazi.Deniz || tr == Arazi.Nehir || tr == Arazi.Dag) continue; tum++;
            if (m.dunya.HizK(k) <= 0) cep++; }
        Console.WriteLine($"  ulasilmaz cep: {cep}/{tum} hucre");
        T.Ok(cep < tum * .05f, "cepler kucuk", cep.ToString());
        var zr = new Zar(3); int yok = 0;
        for (int i = 0; i < 300; i++) { var a = m.dunya.YakinGecilir(new Vector2(zr.A(0, 1000), zr.A(0, 760)));
            var b = m.dunya.YakinGecilir(new Vector2(zr.A(0, 1000), zr.A(0, 760))); var l = m.dunya.YolBul(a, b); if (l.Count < 2 || (l[l.Count - 1] - b).magnitude > .01f) yok++; }
        T.Ok(yok == 0, "rastgele iki nokta arasinda hep yol var", yok.ToString());
        foreach (var y in m.d.yerlesimler) T.Ok(m.dunya.Gecilir(y.konum), y.ad + " ulasilir");
        foreach (var k in m.d.kamplar) T.Ok(m.dunya.Gecilir(k.konum), k.ad + " ulasilir");
        T.Ok(m.ZeminAd(m.Yer(0).konum) != "" && m.ZeminAd(new Vector2(5, 300)) == "Deniz", "zemin adlari");
    }

    static void TamFetih()
    {
        var m = M(97); Ordu(m, 70); foreach (var y in m.d.yerlesimler) if (y.id != 9 && y.id != 0 && y.bagli != 0) y.devlet = 3; m.Yer(0).garnizon.Clear();
            m.Yer(0).garnizon.Add(new AskerYigin("a_acemi", 4)); m.Yer(9).garnizon.Clear(); m.Yer(9).garnizon.Add(new AskerYigin("h_serseri", 4)); Bosalt(m); m.d.dokunulmaz = 1e9;
            m.d.oyuncu.altin = 99999;
        foreach (int yer in new[] { 0, 9 }) { m.OyuncuGrup.konum = m.dunya.YakinGecilir(m.Yer(yer).konum + new Vector2(0, -9)); T.Ok(m.KusatmaBaslat(yer).ok, "son kaleler");
            m.Adim(14); m.KusatmaHucum(); m.KarsilasmaSec(KarsilasmaSecim.Otomatik); T.Ok(m.Yer(yer).devlet == 3, "alindi"); }
        bool var_ = false; foreach (var o in m.olaylar) if (o.metin == "Bütün diyar sancağının altında." && o.duraklat) var_ = true; T.Ok(var_, "tam fetih olayi");
            T.Ok(m.DevletAl(0).yikildi && !m.Dusman(3, 0), "yikilan devletle savas biter");
        m.Adim(24 * 10); T.Ok(DunyaTest.Denetle(m) == null, "sonrasi tutarli", DunyaTest.Denetle(m));
    }

    static void IsyanT()
    {
        int n = 0;
        for (int t = 0; t < 6; t++) { var m = M(200 + t); m.d.dokunulmaz = 1e9; Isinla(m, 10); m.d.oyuncu.altin = 9999999; m.OyuncuGrup.erzak = 99999;
            foreach (var y in m.d.yerlesimler) if (y.devlet == 2) { y.devlet = 1; y.sadakat = 10; y.garnizon.Clear(); y.sonFetih = -1000; } m.d.devletler[2].yikildi = true;
            foreach (var l in m.d.lordlar) if (l.devlet == 2) { var g = m.GrupBul(l.grup); if (g != null) m.d.gruplar.Remove(g); l.grup = -1; } m.d.devletler[1].hazine = -5000;
            for (int g = 0; g < 30 * 24; g++) { m.Adim(1); m.d.devletler[1].hazine = -300;
            foreach (var y in m.d.yerlesimler) if (y.ilkDevlet == 2 && y.devlet == 1) { y.sadakat = 10; y.garnizon.Clear(); } } if (!m.d.devletler[2].yikildi) n++;
            T.Ok(DunyaTest.Denetle(m) == null, "isyan tutarli", DunyaTest.Denetle(m)); }
        T.Ok(n >= 4, "bos ve huzursuz kaleler isyan eder, devlet dirilir", n + "/6");
    }

    /// <summary>Rastgele (cogu gecersiz) cagrilar: istisna yok, durum tutarli.</summary>
    static void Rastgele()
    {
        for (int t = 0; t < 8; t++)
        {
            var m = M(300 + t, t % 3, t % 3); var z = new Zar((ulong)(t + 1) * 131071); m.d.oyuncu.altin = 20000; m.OyuncuGrup.erzak = 300; string son = "";
            string[] tip = { "a_acemi", "a_piyade", "b_acemi", "c_acemi", "h_haydut", "yok", null };
            for (int i = 0; i < 6000; i++)
            {
                int y = z.O(.5f) && m.OyuncuGrup.yerlesim >= 0 ? m.OyuncuGrup.yerlesim : z.I(-1, 23), n = z.I(-1, 12), r = z.I(0, 50); son = r + " y" + y + " n" + n;
                try
                {
                    switch (r)
                    {
                        case 0: m.GitNokta(new Vector2(z.A(-50, 1050), z.A(-50, 800))); break; case 1: m.GitYerlesim(y); break;
                            case 2: m.GitGrup(z.O(.7f) ? z.Sec(m.d.gruplar).id : n); break; case 3: m.GitKamp(z.I(-1, 6)); break; case 4: m.Dur(); break;
                        case 5: m.AskerTopla(y, z.Sec(tip), n); break; case 6: m.AskerGelistir(z.Sec(tip), z.Sec(tip), n); break; case 7: m.AskerBirak(z.Sec(tip), 1); break;
                            case 8: m.GarnizonaVer(y, z.Sec(tip), n); break; case 9: m.GarnizondanAl(y, z.Sec(tip), n); break; case 10: m.AskerSirala(n, z.I(-1, 9)); break;
                        case 11: m.SatinAl(y, n, 1); break; case 12: m.Sat(y, n, 1); break; case 13: m.MalAl(y, z.Sec(Esyalar.Mallar).id, n); break;
                            case 14: m.MalSat(y, z.Sec(Esyalar.Mallar).id, n); break; case 15: m.ErzakAl(y, n); break; case 16: m.Kusan(n, z.I(-1, 11)); break;
                            case 17: m.Cikar(z.I(-1, 11)); break;
                        case 18: m.YerlesimeGir(y); break; case 19: m.YerlesimdenCik(); break; case 20: m.Dinlen(y, n); break; case 21: m.YapiKur(y, (Yapi)z.I(-1, 6)); break;
                            case 22: if (z.O(.2f)) m.KoyYagmala(y); break; case 23: m.GorevAl(y, z.I(-1, 3)); break;
                            case 24: if (m.d.gorevler.Count > 0) m.GorevBirak(z.Sec(m.d.gorevler).id); break;
                        case 25: m.TurnuvaGir(y, n * 5); break; case 26: if (z.O(.05f)) m.SavasIlan(z.I(-1, 5)); break; case 27: m.BarisTeklif(z.I(-1, 5), n * 100); break;
                            case 28: m.KusatmaBaslat(m.KapidakiYer >= 0 ? m.KapidakiYer : y); break; case 29: m.KusatmaHucum(); break; case 30: if (z.O(.1f)) m.KusatmaBirak();
                            break; case 31: m.KrallikKur("Demir " + n, null, y); break; case 32: m.BaskentYap(y); break; case 33: m.YetenekArtir((Yetenek)z.I(-1, 7)); break;
                        case 34: m.EsyalariSat(y); break; case 35: m.KarsilasmaSec((KarsilasmaSecim)z.I(0, 5)); break;
                            case 36: if (z.O(.3f)) m.SavasBitti(m.bekleyenSavas != null ? Sonuc(m.bekleyenSavas, z.O(.7f)) : new SavasSonuc()); break;
                            case 37: m.GanimetAl(m.sonOzet, null); break;
                        case 38: m.HizAciklama(m.OyuncuGrup); m.MoralAciklama(m.OyuncuGrup); m.KusatmaDurumu(); m.AzamiAskerAciklama(); m.GunlukGelir(3); m.GunlukGider(1);
                            m.SavunmaGucu(y); m.HucumSansi(y); m.BarisBedeli(n); foreach (var q in m.d.gorevler) m.GorevHedefi(q); break;
                        case 39: if (z.O(.1f)) { Ordu(m, z.I(5, 90), z.Sec(new[] { "a_agir", "b_kurt", "c_piyade" })); } break;
                        case 40: case 41:
                        {
                            var g = m.OyuncuGrup;
                            if (g.durum != GrupDurum.Bekle || m.karsilasma != null || m.bekleyenSavas != null) break;
                            var h = z.Sec(m.d.gruplar);
                            if (h.id != 0 && h.yerlesim < 0) { g.konum = m.dunya.YakinGecilir(h.konum + new Vector2(z.A(-6, 6), z.A(-6, 6))); m.GitGrup(h.id); }
                            break;
                        }
                        case 42: { var g = m.OyuncuGrup; if (g.durum == GrupDurum.Bekle && m.karsilasma == null && m.bekleyenSavas == null) { int k = z.I(0, 10);
                            g.konum = m.dunya.YakinGecilir(m.Yer(k).konum + new Vector2(0, -9)); Ordu(m, 80); m.KusatmaBaslat(k); } break; }
                        case 43: if (m.OyuncuKusatmasi != null) { m.Adim(12); m.KusatmaHucum(); } break;
                        default: m.Adim(z.A(0, 3)); break;
                    }
                }
                catch (Exception e) { T.Ok(false, $"rastgele {t}/{i} cagri {son}", e.GetType().Name + " " + e.Message + e.StackTrace.Split('\n')[0]); return; }
                if (i % 5 == 0) { var h = DunyaTest.Denetle(m); if (h != null) { T.Ok(false, $"rastgele {t}/{i} cagri {son}", h); return; } }
                while (m.olaylar.Count > 0) { var o = m.olaylar.Dequeue();
                    if (string.IsNullOrEmpty(o.metin) || o.metin.Contains("  ") || o.metin.Contains("null")) { T.Ok(false, "olay metni", o.metin); return; } }
            }
            T.Ok(true, "rastgele " + t); Console.WriteLine($"  rastgele oyun: gun {m.d.Gun}, savas {m.d.oyuncu.kazanilan}/{m.d.oyuncu.kaybedilen}, fetih {m.d.oyuncu.fethedilen}, krallik {m.KrallikVar}");
        }
    }
}
