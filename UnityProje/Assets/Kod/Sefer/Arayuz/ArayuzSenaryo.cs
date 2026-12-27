using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Arayuz testinin ekran listesi: her senaryo temiz bir durumdan baslayip tek bir ekrani acar.</summary>
public static class ArayuzSenaryo
{
    public class S { public string ad; public Func<IEnumerator> ac; public float bekle = .45f; public bool tikla = true; }

    static ArayuzTest T;
    static GameObject haritaG, sahteHarita;
    static MotorKapi M => MotorKapi.M;

    /// <summary>Menu sahnesi yoksa (savastan donuste) once onu acar.</summary>
    static IEnumerator Is(Action f)
    {
        if (!T.menu)
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            Oyun.Menu();
            yield return null;
            while (!T.menu) { T.menu = UnityEngine.Object.FindAnyObjectByType<MenuEkran>(); yield return null; }
            yield return null;
        }
        f();
        yield return null;
    }

    public static List<S> Hepsi(ArayuzTest t)
    {
        T = t;
        var l = new List<S>();
        void E(string ad, Action f, float b = .45f, bool tik = true) => l.Add(new S { ad = ad, ac = () => Is(f), bekle = b, tikla = tik });
        void H(string ad, Func<SeferEkran> f, float b = .45f, bool tik = true) => E(ad, () => { HaritaKur(); SeferArayuz.I.Ac(f()); }, b, tik);

        // ---- menu
        E("menu_ana", () => { MenuKur(); T.menu.AnaKur(); }, 1.2f);
        E("menu_ana_kayitsiz", () => { MenuKur(); if (T.motor != null) T.motor.kayitlar.Clear(); T.menu.AnaKur(); }, .6f);
        E("menu_hizli", () => { MenuKur(); T.menu.TestAc("hizli"); }, .6f);
        foreach (var (ad, m, s) in new[] { ("savas", Mod.Meydan, "Savaş"), ("ordu", Mod.Meydan, "Ordum"), ("donanim", Mod.Meydan, "Donanım"), ("rakip", Mod.Meydan, "Rakip"), ("kusatma", Mod.Kusatma, "Savaş"), ("duello", Mod.Duello, "Düello"), ("duello_rakip", Mod.Duello, "Rakip"), ("kartopu", Mod.KarTopu, "Kar topu") })
            E("menu_" + ad, () => { MenuKur(); T.menu.HazirlikAc(m); T.menu.SekmeAc(s); }, 1.3f);
        for (int i = 0; i < 3; i++) { int q = i; E("yeni_" + (i + 1), () => { MenuKur(); T.menu.TestAc("yeni" + q); }, 1.4f); }
        for (int i = 0; i < 3; i++) { int q = i; E("ayar_" + (i + 1), () => { MenuKur(); T.menu.AnaKur(); T.menu.TestAc("ayar" + q); }, .5f); }
        for (int i = 0; i < 2; i++) { int q = i; E("kontrol_" + (i + 1), () => { MenuKur(); T.menu.AnaKur(); T.menu.TestAc("kontrol" + q); }, .5f); }
        E("menu_yukle", () => { MenuKur(); T.menu.AnaKur(); T.menu.TestAc("yukle"); });
        E("menu_emek", () => { MenuKur(); T.menu.AnaKur(); T.menu.TestAc("emek"); });
        foreach (var (ad, s, b) in new[] { ("dunya", "Dunya", "Sefer"), ("savas", "Ova", "Yelkıran Ovası"), ("kale", "Kale", "Demirkapı Kalesi"), ("orman", "Gecit", "Karaçam Geçidi") })
            E("yukleme_" + ad, () => { MenuKur(); var c = UI.Tuval("YuklemeOrnek", 300); UI.Doldur(YuklemeEkrani.Kur(c.transform, s, b), .62f); }, .3f, false);

        // ---- harita
        E("harita", () => { HaritaKur(); Olaylar(); }, 1.0f);
        E("harita_ogretici", () => { HaritaKur(); M.D.bayrak.Clear(); }, 2.6f);
        E("harita_kusatma", () => { HaritaKur(); if (T.Gercek) GercekDurum.Kusat(5, true); else { M.G.durum = GrupDurum.Kusat; M.G.hedefId = 5; M.D.yerlesimler[5].kusatmaAsama = 1; } SeferArayuz.I.Tazele(); });
        E("harita_kusatma_ilk", () => { HaritaKur(); if (T.Gercek) GercekDurum.Kusat(5, false); else { M.G.durum = GrupDurum.Kusat; M.G.hedefId = 5; } SeferArayuz.I.Tazele(); });
        E("harita_ipucu", () => { HaritaKur(); DunyaGorunum.I.ustGrup = T.Gercek ? M.D.gruplar.Find(GercekDurum.DusmanLord)?.id ?? -1 : 13; }, .9f, false);
        E("karsilasma", () => { HaritaKur(); if (T.Gercek) GercekDurum.Karsilas(GercekDurum.Haydut); else SeferMotoru.I.karsilasma = OrnekDurum.Karsilasma(M.D); });
        E("karsilasma_tarafsiz", () => { HaritaKur(); if (T.Gercek) GercekDurum.Karsilas(GercekDurum.Tarafsiz); else { var k = OrnekDurum.Karsilasma(M.D); k.tur = KarsilasmaTur.GrubaSaldirdin; k.dusmanGrup = 16; k.dusmanlar = new List<int> { 16 }; k.dusmanca = false; k.harac = 0; k.baslik = "Kral Sigvarn"; k.metin = "Kral Sigvarn'ın ordusuyla karşılaştın. Seninle bir alıp veremediği yok."; SeferMotoru.I.karsilasma = k; } });
        E("karsilasma_yakalandi", () => { HaritaKur(); var k = OrnekDurum.Karsilasma(M.D); if (T.Gercek) { GercekDurum.Karsilas(GercekDurum.DusmanLord); k = SeferMotoru.I.karsilasma; } k.kacOlur = k.cekilOlur = k.konusOlur = false; k.tur = KarsilasmaTur.GrupSaldirdi; k.metin = "Yetiştiler! Atları terli, kılıçları çekili. Artık savaşmaktan başka yol yok."; SeferMotoru.I.karsilasma = k; });
        E("karsilasma_hucum", () => { HaritaKur(); if (T.Gercek) { GercekDurum.Kusat(5, true); SeferMotoru.I.KusatmaHucum(); } else SeferMotoru.I.karsilasma = OrnekDurum.Karsilasma(M.D, KarsilasmaTur.KusatmaHucumu); });
        H("ganimet", () => new GanimetEkran(T.Gercek ? GercekDurum.Savas_(true) : OrnekDurum.Ozet(M.D)));
        H("ganimet_yenilgi", () => { if (T.Gercek) return new GanimetEkran(GercekDurum.Savas_(false)); var o = OrnekDurum.Ozet(M.D); o.kazandi = false; o.baslik = "Ordun bozguna uğradı"; o.metin = "Yaralılarını toplayıp gece karanlığında çekildin."; o.altin = -420; o.itibar = -3; o.seviyeAtladi = false; o.notlar.Clear(); o.ganimet.Clear(); return new GanimetEkran(o); });
        H("envanter", () => new EnvanterEkran(), 1.2f);
        l.Add(new S { ad = "envanter_kiyas", ac = Kiyas, bekle = .5f, tikla = false });
        H("ordu", () => new OrduEkran());
        H("ordu_terfi", () => new OrduEkran("a_piyade"));
        H("karakter", () => new KarakterEkran());
        H("gorevler", () => new GorevEkran());
        H("krallik_genel", () => new KrallikEkran());
        for (int i = 1; i < 4; i++) { int q = i; H("krallik_" + new[] { "", "diplomasi", "topraklar", "denge" }[i], () => new KrallikEkran(q)); }
        E("krallik_kurulus", () => { HaritaKur(false); SeferArayuz.I.Ac(new KrallikEkran()); }, 1.2f);
        E("krallik_yok", () => { HaritaKur(false); foreach (var y in M.D.yerlesimler) if (y.devlet == MotorKapi.OYUNCU) y.devlet = 0; SeferArayuz.I.Ac(new KrallikEkran()); });
        H("haberler", () => new HaberEkran());
        H("rehber", () => new RehberEkran());
        H("duraklat", () => new DuraklatEkran());
        E("kaydet", () => { HaritaKur(); var d = new DuraklatEkran(); SeferArayuz.I.Ac(d); d.TestKayit(true); });
        E("yukle", () => { HaritaKur(); var d = new DuraklatEkran(); SeferArayuz.I.Ac(d); d.TestKayit(false); });

        // ---- yerlesimler
        foreach (var s in new[] { "Genel", "Asker topla", "Pazar", "Ticaret", "Görevler" }) Yer(l, "sehir", 0, s);
        foreach (var s in new[] { "Genel", "Garnizon", "Yapılar" }) Yer(l, "kale", 3, s);
        foreach (var s in new[] { "Genel", "Yapılar" }) Yer(l, "kale2", 9, s);
        foreach (var s in new[] { "Genel", "Asker topla", "Ticaret" }) Yer(l, "koy", 11, s);
        E("yer_dusman", () => { HaritaKur(); if (T.Gercek) GercekDurum.Gir(5); SeferArayuz.I.Ac(new YerlesimEkran(5)); });
        E("kutu_sayi", () => { HaritaKur(); Kutu.SayiSor("Erzak al", "Ambarında 31 erzak var (4,2 gün).", 1, 200, 20, v => $"Tutar {v * 7} altın · {(31 + v) / 7.3f:0.#} gün yeter", "Satın al", v => { }); }, .4f, false);
        E("kutu_onay", () => { HaritaKur(); Kutu.Onay("Savaş ilanı", "Skarnvik Krallığı ile savaşa gireceksin. Lordları topraklarına yürüyecek, şehirleri sana kapanacak.", "Savaş ilan et", () => { }); }, .4f, false);

        // ---- savas
        foreach (var s in new[] { "hazirlik", "hud", "emir", "istatistik", "duraklat", "sonuc", "sonuc_sefer", "komut_tus", "komut_uzun", "komut_kapali" }) { string q = s; l.Add(new S { ad = "savas_" + s, ac = () => SavasAc(Mod.Meydan, q), bekle = .5f, tikla = q == "duraklat" || q == "sonuc" || q == "emir" }); }
        l.Add(new S { ad = "savas_duello", ac = () => SavasAc(Mod.Duello, "hud"), bekle = .5f, tikla = false });
        l.Add(new S { ad = "savas_kusatma", ac = () => SavasAc(Mod.Kusatma, "hud"), bekle = .5f, tikla = false });
        return l;
    }

    static void Yer(List<S> l, string on, int yer, string sek)
    {
        string ad = "yer_" + on + "_" + new Dictionary<string, string> { ["Genel"] = "genel", ["Asker topla"] = "asker", ["Pazar"] = "pazar", ["Ticaret"] = "ticaret", ["Görevler"] = "gorev", ["Garnizon"] = "garnizon", ["Yapılar"] = "yapi" }[sek];
        l.Add(new S { ad = ad, ac = () => Is(() => { HaritaKur(); if (T.Gercek) GercekDurum.Gir(yer); else M.G.yerlesim = yer; SeferArayuz.I.Ac(new YerlesimEkran(yer, sek)); }) });
    }

    // ---------------------------------------------------------------- sahne kurulumlari
    static void Temizle()
    {
        Kutu.HepsiniKapat();
        if (haritaG) UnityEngine.Object.DestroyImmediate(haritaG);
        if (sahteHarita) UnityEngine.Object.DestroyImmediate(sahteHarita);
        var y = GameObject.Find("YuklemeOrnek");
        if (y) UnityEngine.Object.DestroyImmediate(y);
        DunyaGorunum.kilit = false;
        DunyaGorunum.dur = true;
        DunyaGorunum.hiz = 0;
    }

    static void MenuKur()
    {
        Temizle();
        T.Defter.Clear();
        if (T.motor != null) T.motor.kayitlar = OrnekDurum.Kayitlar();
        else GercekDurum.Kur(true);
        T.menu.TestGoster(true);
    }

    static void HaritaKurV() => HaritaKur();

    static void HaritaKur(bool krallik = true)
    {
        Temizle();
        T.menu.TestGoster(false);
        T.Defter.Clear();
        if (T.motor != null) T.motor.kayitlar = OrnekDurum.Kayitlar();
        else GercekDurum.Kur(true);
        new SeferMotoru(T.Gercek ? GercekDurum.Kur(krallik) : OrnekDurum.Kur(krallik));
        foreach (var d in new[] { "hareket", "asker", "erzak", "puan", "yarali", "gelistir", "krallik" }) M.D.bayrak["ders_" + d] = 1;
        // gercek harita sahnesi yokken arkaya parsomen harita
        var c = UI.Tuval("SahteHarita", 1);
        sahteHarita = c.gameObject;
        var r = UI.Dolu(c.transform, "im");
        UI.Resim(r, "harita_parsomen", new Color(.80f, .84f, .74f));
        r.gameObject.AddComponent<Kapla>().oran = DunyaUret.En / DunyaUret.Boy;
        haritaG = new GameObject("Harita");
        DunyaGorunum.I = haritaG.AddComponent<OrnekGorunum>();
        haritaG.AddComponent<SeferArayuz>().Kur();
    }

    static void Olaylar()
    {
        var q = SeferMotoru.I.olaylar;
        q.Enqueue(new Olay { tur = OlayTur.Savas, metin = "Boran Hanlığı Demirkapı'yı kuşattı!", konum = M.D.yerlesimler[3].konum });
        q.Enqueue(new Olay { tur = OlayTur.Iyi, metin = "Rosenbach halkı sana minnettar: ilişki +8.", konum = M.D.yerlesimler[10].konum });
        q.Enqueue(new Olay { tur = OlayTur.Ekonomi, metin = "Vergiler toplandı: 214 altın." });
        q.Enqueue(new Olay { tur = OlayTur.Gorev, metin = "\"Kervanı Grauwacht'a ulaştır\" görevinin süresi yarın doluyor; kervan hâlâ yolda.", konum = M.D.yerlesimler[4].konum });
    }

    static IEnumerator Kiyas()
    {
        yield return Is(HaritaKurV);
        SeferArayuz.I.Ac(new EnvanterEkran());
        yield return null;
        yield return null;
        yield return null;
        var g = GameObject.Find("liste").GetComponentsInChildren<Tasi>().Skip(1).First();
        var e = ArayuzDenetim.Ekran((RectTransform)g.transform).center;
        for (int i = 0; i < 6; i++) yield return T.FareGit(e);
    }

    // ---------------------------------------------------------------- savas
    static string savasSahne;

    static IEnumerator SavasAc(Mod m, string ne)
    {
        var A = MacAyar.I;
        if (Savas.I == null || A.mod != m || Savas.I.asama == Savas.Asama.Bitti || ne == "hazirlik" && Savas.I.asama != Savas.Asama.Kurulum || SavasBozuk)
        {
            SavasBozuk = false;
            Temizle();
            if (T.menu) T.menu.TestGoster(false);
            Time.timeScale = 1;
            AudioListener.pause = false;
            if (Savas.I) { UnityEngine.Object.DestroyImmediate(Savas.I.arayuz.gameObject); UnityEngine.Object.DestroyImmediate(Savas.I.gameObject); yield return null; }
            A.mod = m;
            A.sefer = null;
            A.harita = "Ova";
            A.kr = new[] { 0, 1 };
            A.donanim = DonanimSecimi.Varsayilan(0);
            A.ordu = new[] { new[] { 12, 10, 8, 10, 5, 4 }, new[] { 14, 8, 8, 10, 4, 6 } };
            Oyun.SavasAc();
            while (Savas.I == null || Savas.I.arayuz == null) yield return null;
            while (GameObject.Find("Yukleme")) yield return null;
        }
        var s = Savas.I;
        var k = s.kontrol;
        k.otomatik = false;
        k.istatistik = false;
        k.komutaEkrani = false;
        s.arayuz.Duraklat(false);
        if (tusDegisti)
        {
            TusAyar.Sifirla();
            tusDegisti = false;
            yield return new WaitForSecondsRealtime(.4f);
        }
        KomutIpucu.Acik = true;
        if (birlikAd != null)
        {
            var bl = s.ordular[0].birlikler;
            if (bl.Count > birlikAd.Length) bl.RemoveRange(birlikAd.Length, bl.Count - birlikAd.Length);
            for (int i = 0; i < birlikAd.Length; i++) bl[i].ad = birlikAd[i];
        }
        birlikAd = null;
        if (ne == "hazirlik") yield break;
        if (s.asama == Savas.Asama.Kurulum)
        {
            s.Basla();
            foreach (var o in s.ordular) foreach (var b in o.birlikler) b.EmirVer(Emir.Hucum);
            k.otomatik = true;
            Time.timeScale = 5;
            float t = Time.realtimeSinceStartup + 40;
            while (Time.realtimeSinceStartup < t && s.asama == Savas.Asama.Savas && s.ordular[0].olen + s.ordular[1].olen < 34) yield return null;
            Time.timeScale = 1;
        }
        k.otomatik = true;
        s.oyuncu.can = Mathf.Max(s.oyuncu.can, s.oyuncu.canMax * .62f);
        foreach (var o in s.ordular) { o.moralOrt = o.takim == 0 ? 72 : 48; o.yedek = 24; int i = 0; foreach (var b in o.birlikler) b.moralOrt = 88 - i++ * 13; }
        s.oyuncu.denge = 55;
        k.naraBekle = 20;
        k.karTopuBekle = .5f;
        switch (ne)
        {
            case "hud":
                s.arayuz.VurusIsareti(46, true, 34);
                s.arayuz.Engelledi(true);
                s.arayuz.Bildir("Düşman askerleri kaçmaya başladı!", 0);
                k.etkilesim = s.oyuncu.binek ? "Attan in" : "Ata bin";
                break;
            case "emir": k.komutaEkrani = true; OyuncuKontrol.Kilit = false; break;
            case "komut_tus":
                tusDegisti = true;
                TusAyar.Koy(Tus.Takip, UnityEngine.InputSystem.Key.PageDown);
                TusAyar.Koy(Tus.Hucum, UnityEngine.InputSystem.Key.CapsLock);
                TusAyar.Koy(Tus.Birlik1, UnityEngine.InputSystem.Key.Numpad1);
                TusAyar.Koy(Tus.Ilerle, UnityEngine.InputSystem.Key.RightCtrl);
                TusAyar.Koy(Tus.DuzenSaf, UnityEngine.InputSystem.Key.UpArrow);
                break;
            case "komut_uzun":
            {
                // en kalabalik durum: sekiz kart, bolunmus siniflarin uzun adlari
                var bl = s.ordular[0].birlikler;
                birlikAd = bl.ConvertAll(b => b.ad).ToArray();
                for (int i = 0; i < bl.Count; i++) if (!bl[i].ad.EndsWith(" II")) bl[i].ad += " II";
                while (bl.Count < 8) bl.Add(bl[bl.Count - 6]);
                s.arayuz.BirlikYenile();
                break;
            }
            case "komut_kapali":
                KomutIpucu.Acik = false;
                foreach (var b in s.ordular[0].birlikler) b.secili = false;
                yield return null;
                s.arayuz.BirlikYenile();
                yield return new WaitForSecondsRealtime(.3f);
                k.SecBirlik(s.ordular[0].birlikler.First(b => b.Sayi > 0), false);
                break;
            case "istatistik": k.istatistik = true; break;
            case "duraklat": s.arayuz.Duraklat(true); break;
            case "sonuc": s.Bitir(true, "Düşman ordusu dağıldı."); s.arayuz.SonucGoster(); SavasBozuk = true; break;
            case "sonuc_sefer":
                A.sefer = new SavasGirdi { baslik = "Karaçalı Çetesi", tur = SavasTur.Meydan, taraf = new[] { new TarafGirdi { ad = "Kartalyuva Krallığı", sancak = new Sancak(3, 6, "7A1F2B", "E3C071") }, new TarafGirdi { ad = "Başıbozuklar", kultur = 3, sancak = SancakTasarim.Kultur(3), devlet = 4 } } };
                s.Bitir(true, "Haydutlar kaçtı, orman yolu açıldı.");
                s.arayuz.SonucGoster();
                SavasBozuk = true;
                break;
        }
        yield return null;
    }

    static bool SavasBozuk;
    static string[] birlikAd;
    static bool tusDegisti;
}
