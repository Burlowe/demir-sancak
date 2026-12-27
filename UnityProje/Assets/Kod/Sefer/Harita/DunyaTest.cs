using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Harita gorsel testi. DemirSancak.exe -dunyatest [gercek] [-kare klasor] [-cekim ad,ad] [-olc saniye] [-secim] [-grup N] [-gun N] [-yilbasi 1] [-grafik 0-3]
/// "gercek": SeferMotoru.YeniSefer; yoksa kucuk sahte durum (25 yuruyen grup, bir kusatma, bir savas). Goruntuleri alir ve cikar.
/// </summary>
public sealed class DunyaTest : MonoBehaviour
{
    static readonly Dictionary<string, string> p = new Dictionary<string, string>();
    static bool gercek;
    static int hata;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Basla()
    {
        var a = Environment.GetCommandLineArgs();
        bool var_ = false;
        for (int i = 0; i < a.Length; i++)
        {
            if (!a[i].StartsWith("-")) continue;
            string d = i + 1 < a.Length && !a[i + 1].StartsWith("-") ? a[i + 1] : "";
            p[a[i].Substring(1)] = d;
            if (a[i] == "-dunyatest") { var_ = true; gercek = d == "gercek"; }
        }
        if (!var_) return;
        Ayarlar.testte = true;
        Ayarlar.grafik = Al("grafik", 2);
        Ayarlar.vsync = false;
        Application.logMessageReceived += (m, s, t) =>
        {
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            if (++hata < 12) Debug.Log("TEST HATA " + m + " @ " + s.Split('\n')[0]);
        };
        var g = new GameObject("DunyaTest");
        DontDestroyOnLoad(g);
        g.AddComponent<DunyaTest>();
    }

    static int Al(string ad, int y) => p.TryGetValue(ad, out var s) && int.TryParse(s, out int v) ? v : y;
    static float AlF(string ad, float y) => p.TryGetValue(ad, out var s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : y;

    struct Cekim
    {
        public string ad;
        public float x, z, uzak, yon, saat;
        public int hava, yer;
        public Cekim(string a, float X, float Z, float u, float y, float s, int h = 0, int yr = -1) { ad = a; x = X; z = Z; uzak = u; yon = y; saat = s; hava = h; yer = yr; }
    }

    static readonly Cekim[] cekimler = {
        new Cekim("dunya", 500, 380, 820, 0, 14.5f), new Cekim("genel", 500, 372, 430, 0, 15.5f), new Cekim("bati", 262, 250, 175, -8, 9.2f), new Cekim("aldenhal", 205, 220, 62, 14, 16.2f), new Cekim("aldenhal_yakin", 206, 218, 26, 30, 10),
        new Cekim("boranbalik", 822, 260, 66, -20, 16.5f), new Cekim("skarnheim", 280, 664, 74, 12, 11), new Cekim("demirkapi", 404, 436, 58, -24, 15.8f), new Cekim("dag", 545, 470, 170, 10, 9),
        new Cekim("kusatma", 645, 223, 60, 24, 17), new Cekim("savas", 263, 216, 27, -20, 15), new Cekim("oyuncu", 246, 252, 19, 28, 9.5f), new Cekim("gece", 214, 236, 105, 6, 23),
        new Cekim("yagmur", 300, 250, 85, 0, 13, 2), new Cekim("sis", 404, 420, 95, 12, 8, 3), new Cekim("kar", 452, 590, 80, -14, 13, 4), new Cekim("gunbatimi", 780, 300, 190, -36, 19),
        new Cekim("koy", 316, 236, 40, -30, 10.5f), new Cekim("kiyi", 432, 78, 95, 10, 11.5f), new Cekim("kargayuva", 458, 322, 44, 34, 17.6f), new Cekim("orta", 420, 340, 280, 0, 14),
        new Cekim("kenar_kd", 930, 690, 330, 30, 10), new Cekim("kenar_bati", 60, 300, 300, -40, 14), new Cekim("tepeden", 560, 420, 560, 0, 10), new Cekim("ekran_aldenhal", 205, 220, 90, 0, 10, 0, 0), new Cekim("ekran_kimizli", 716, 330, 90, 0, 18.4f, 0, 17) };

    IEnumerator Start()
    {
        yield return null;
        string dil = p.TryGetValue("kare", out var kl) && kl != "" ? kl : null;
        if (gercek)
        {
            var d = SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "Alp", tohum = 7 });
            if (SeferMotoru.I == null || SeferMotoru.I.d != d) new SeferMotoru(d);
            Kayit.Klasor = Path.Combine(Application.temporaryCachePath, "dunyatest");
            // istenen gun kadar ileri sar: ordular yola ciksin, savaslar baslasin
            for (float t = 0; t < Al("gun", 0) * 24; t += .2f) { SeferMotoru.I.karsilasma = null; SeferMotoru.I.Adim(.2f); }
            SeferMotoru.I.karsilasma = null;
            Debug.Log($"TEST gercek motor: {d.gruplar.Count} grup, {d.savaslar.Count} savas, gun {d.Gun}, kusatma {d.yerlesimler.FindAll(y => y.kusatan >= 0).Count}");
        }
        else
        {
            new SeferMotoru(SahteDurum());
            DunyaGorunum.adim = SahteAdim;
        }
        DunyaGorunum.Arayuzsuz = !p.ContainsKey("arayuzlu");
        DunyaGorunum.Faresiz = !p.ContainsKey("fareli");
        yield return SceneManager.LoadSceneAsync("Dunya");
        yield return null;
        yield return null;
        DunyaGorunum.dur = false;
        for (int i = 0; i < 40; i++) yield return null;
        Debug.Log($"TEST dunya kuruldu {Time.realtimeSinceStartup:F1} s, {Screen.width}x{Screen.height}, kart {SystemInfo.graphicsDeviceName}, api {SystemInfo.graphicsDeviceType}");
        YukDenetle();
        if (p.ContainsKey("secim")) yield return SecimDenetle();
        if (dil != null) yield return Cek(dil);
        if (p.ContainsKey("olc")) yield return Olc(AlF("olc", 12));
        Debug.Log("TEST SONUC " + (hata == 0 ? "tamam" : hata + " hata"));
        Application.Quit(hata == 0 ? 0 : 3);
    }

    /// <summary>Pismis arazi simulasyonla uyusuyor mu: yerlesimler karada, nehirler suda, yollar gecilir.</summary>
    static void YukDenetle()
    {
        var g = DunyaGorunum.I;
        int kotu = 0;
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            float y = g.arazi.Yuk(DunyaUret.Yerler[i].p.x, DunyaUret.Yerler[i].p.y);
            if (y < 1 || y > 14) { kotu++; Debug.Log($"TEST HATA yukseklik {DunyaUret.Yerler[i].ad} {y:F1}"); }
        }
        int su = 0, kara = 0;
        for (int z = 0; z < DunyaUret.GY; z++)
            for (int x = 0; x < DunyaUret.GX; x++)
            {
                var q = DunyaUret.Merkez(x, z);
                int k = DunyaUret.Hucre(q);
                var t = (Arazi)DunyaUret.I.tur[k];
                float y = g.arazi.Yuk(q.x, q.y);
                if (t == Arazi.Deniz && y > .9f) su++;
                if (DunyaUret.I.HizK(k) > 0 && !DunyaUret.I.kopru[k] && y < -.05f) kara++;
            }
        Debug.Log($"TEST arazi: {kotu} kotu yerlesim, deniz hucresi ama yuksek {su}, gecilir ama su altinda {kara}");
    }

    /// <summary>Tiklama, kamera ve sozlesme denetimi: yerlesim/birlik/kamp secimi, emirler, kamera arazi ustunde mi, yakin sahne acilip kapaniyor mu.</summary>
    IEnumerator SecimDenetle()
    {
        var g = DunyaGorunum.I;
        var m = SeferMotoru.I;
        DunyaGorunum.dur = true;
        g.takip = false;
        int dogru = 0, birlik = 0, birlikTop = 0, kamp = 0;
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            g.kamera.Git(DunyaUret.Yerler[i].p + new Vector2(6, -4), i % 2 == 0 ? 70 : 220, true);
            yield return null;
            g.Isaretle(g.kam.ScreenPointToRay(g.kam.WorldToScreenPoint(g.YerlesimKok(i).position + new Vector3(3, 1, -2))));
            if (g.ustYerlesim == i || g.ustGrup >= 0) dogru++;
            else Debug.Log($"TEST HATA secim {DunyaUret.Yerler[i].ad}: yer {g.ustYerlesim} grup {g.ustGrup} kamp {g.ustKamp}");
            g.ustYerlesim = g.ustGrup = g.ustKamp = -1;
        }
        foreach (var v in g.gruplar.liste)
        {
            if (v.gorun < .5f || v.g.id == 0) continue;
            birlikTop++;
            g.kamera.Git(v.p, 60, true);
            yield return null;
            g.Isaretle(g.kam.ScreenPointToRay(g.kam.WorldToScreenPoint(v.yer + Vector3.up)));
            if (g.ustGrup >= 0) birlik++;
            g.ustYerlesim = g.ustGrup = g.ustKamp = -1;
        }
        for (int i = 0; i < DunyaUret.Kamplar.Length; i++)
        {
            g.kamera.Git(DunyaUret.Kamplar[i].p, 80, true);
            yield return null;
            g.Isaretle(g.kam.ScreenPointToRay(g.kam.WorldToScreenPoint(g.Konum3(DunyaUret.Kamplar[i].p))));
            if (g.ustKamp == i || g.ustGrup >= 0) kamp++;
            g.ustYerlesim = g.ustGrup = g.ustKamp = -1;
        }
        // yer tiklamasi -> emir
        var h = DunyaUret.I.YakinGecilir(m.OyuncuGrup.konum + new Vector2(24, 9));
        g.kamera.Git(h, 60, true);
        yield return null;
        g.Isaretle(g.kam.ScreenPointToRay(g.kam.WorldToScreenPoint(g.Konum3(h))));
        float sapma = (g.ustNokta - h).magnitude;
        g.ustYerlesim = g.ustGrup = g.ustKamp = -1;
        g.Tikla();
        Debug.Log($"TEST secim: yerlesim {dogru}/{DunyaUret.Yerler.Length}, birlik {birlik}/{birlikTop}, kamp {kamp}/{DunyaUret.Kamplar.Length}, yer sapmasi {sapma:F2}, emir {m.OyuncuGrup.hedefTur} {(m.OyuncuGrup.hedef - h).magnitude:F2}");
        // kamera hicbir zaman arazinin altinda olmasin
        float enAz = 99;
        var z = new System.Random(3);
        for (int i = 0; i < 400; i++)
        {
            g.kamera.yonH = (float)z.NextDouble() * 360;
            g.kamera.Git(new Vector2((float)z.NextDouble() * 1000, (float)z.NextDouble() * 760), 17 + (float)(z.NextDouble() * z.NextDouble()) * 400, true);
            g.kamera.Yerles();
            var q = g.kam.transform.position;
            enAz = Mathf.Min(enAz, q.y - g.arazi.Yuk(q.x, q.z));
        }
        g.kamera.yonH = 0;
        bool ac = g.YerlesimSahnesi(3) != null && g.kam.cullingMask == 0;
        yield return null;
        bool kap = g.YerlesimSahnesi(-1) == null && g.kam.cullingMask != 0;
        g.Tazele();
        Debug.Log($"TEST kamera arazi ustu en az {enAz:F1}, yakin sahne ac/kapat {ac}/{kap}");
        DunyaGorunum.dur = false;
    }

    IEnumerator Cek(string klasor)
    {
        Directory.CreateDirectory(klasor);
        var g = DunyaGorunum.I;
        string sec = p.TryGetValue("cekim", out var s) ? "," + s + "," : "";
        RawImage ekran = null;
        foreach (var c in cekimler)
        {
            if (sec != "" && !sec.Contains("," + c.ad + ",")) continue;
            DunyaGorunum.zorlaSaat = c.saat;
            DunyaGorunum.zorlaHava = c.hava;
            g.takip = c.ad.StartsWith("oyuncu");
            g.kamera.yonH = c.yon;
            g.kamera.Git(new Vector2(c.x, c.z), c.uzak, true);
            if (c.yer >= 0)
            {
                var rt = g.YerlesimSahnesi(c.yer);
                if (!ekran)
                {
                    var tv = UI.Tuval("test", 50);
                    ekran = UI.Dolu(tv.transform, "g").gameObject.AddComponent<RawImage>();
                }
                ekran.texture = rt;
                ekran.enabled = true;
            }
            else if (ekran) { ekran.enabled = false; g.YerlesimSahnesi(-1); }
            // hava gecisi ve dumanlar otursun
            for (float t = 0; t < (c.hava != 0 ? 6.5f : 4.2f); t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForEndOfFrame();
            var d = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(klasor, c.ad + ".png"), d.EncodeToPNG());
            Destroy(d);
            Debug.Log($"TEST kare {c.ad}");
        }
        if (ekran) { ekran.enabled = false; g.YerlesimSahnesi(-1); }
        DunyaGorunum.zorlaSaat = DunyaGorunum.zorlaHava = -1;
    }

    IEnumerator Olc(float sure)
    {
        var g = DunyaGorunum.I;
        g.takip = false;
        foreach (var (ad, x, z, u, hz) in new[] { ("genel", 500f, 372f, 430f, 0), ("orta", 420f, 340f, 200f, 0), ("orman", 420f, 372f, 90f, 0), ("sehir", 205f, 222f, 60f, 2), ("gezi", 300f, 260f, 110f, 2), ("yerlesim_ekrani", 205f, 222f, 60f, 0) })
        {
            DunyaGorunum.hiz = hz;
            g.kamera.yonH = 0;
            g.kamera.Git(new Vector2(x, z), u, true);
            g.YerlesimSahnesi(ad == "yerlesim_ekrani" ? 0 : -1);
            for (int i = 0; i < 60; i++) yield return null;
            var o = Olcer.Baslat();
            int gc = GC.CollectionCount(0);
            for (float t = 0; t < sure; t += Time.unscaledDeltaTime)
            {
                if (ad == "gezi") { g.kamera.odakH = new Vector2(300 + 400 * Mathf.Sin(t * .35f), 300 + 200 * Mathf.Sin(t * .22f)); g.kamera.yonH = t * 9; }
                yield return null;
            }
            Debug.Log($"TEST perf === {ad} (uzaklik {u}, figur {g.figurler.sonSayi}, gc {GC.CollectionCount(0) - gc})");
            o.Yaz();
            Destroy(o.gameObject);
            yield return null;
        }
    }

    // ------------------------------------------------------------------ sahte durum
    static SeferDurum SahteDurum()
    {
        var d = new SeferDurum { saat = 9 };
        d.oyuncu.ad = "Alp";
        d.oyuncu.sancak = new Sancak(1, 0, "7A1F2B", "E3C071");
        void D(int id, string ad, int kr, Sancak s, bool k) => d.devletler.Add(new Devlet { id = id, ad = ad, kisa = ad, kultur = kr, sancak = s, kurulu = k });
        D(0, "Aldermark", 0, new Sancak(0, 0, "2B4580", "D6D8DC"), true);
        D(1, "Boran", 1, new Sancak(0, 1, "8C241F", "DEA645"), true);
        D(2, "Skarnvik", 2, new Sancak(0, 2, "21543D", "DBDED1"), true);
        D(3, "Oyuncu", 0, d.oyuncu.sancak, false);
        D(4, "Haydut", 3, new Sancak(0, 3, "2A2522", "85382A"), true);
        var z = new System.Random(4);
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            var y = DunyaUret.Yerler[i];
            d.yerlesimler.Add(new Yerlesim { id = i, tur = y.tur, ad = y.ad, devlet = y.devlet, kultur = y.kultur, ilkDevlet = y.devlet, konum = y.p, garnizon = Asker(y.tur == YerTur.Sehir ? 180 + z.Next(60) : y.tur == YerTur.Kale ? 80 + z.Next(50) : 12 + z.Next(14)) });
        }
        for (int i = 0; i < DunyaUret.Kamplar.Length; i++) d.kamplar.Add(new HaydutKampi { id = i, ad = DunyaUret.Kamplar[i].ad, konum = DunyaUret.Kamplar[i].p });
        d.gruplar.Add(new Grup { id = 0, tur = GrupTur.Oyuncu, devlet = 3, ad = "Alp", konum = DunyaUret.Baslangic, yon = 60, askerler = Asker(34) });
        int no = 1;
        Grup G(GrupTur t, int dv, string ad, Vector2 k, int n)
        {
            var g = new Grup { id = no++, tur = t, devlet = dv, ad = ad, konum = DunyaUret.I.YakinGecilir(k), askerler = Asker(n) };
            d.gruplar.Add(g);
            return g;
        }
        string[] lord = { "Lord Eckhart", "Leydi Isolde", "Lord Reinmar", "Toluy Bey", "Sevinç Hatun", "Kutlu Bey", "Jarl Eirik", "Jarl Sigrun", "Jarl Hakon" };
        for (int i = 0; i < 9; i++) G(GrupTur.Lord, i / 3, lord[i], DunyaUret.Yerler[(i / 3) + (i % 3) * 3 + (i % 3 > 0 ? 1 : 0)].p + new Vector2(22, 16), 40 + z.Next(120));
        G(GrupTur.Kervan, 0, "Aldenhal Kervanı", new Vector2(236, 262), 14);
        G(GrupTur.Kervan, 1, "Boranbalık Kervanı", new Vector2(800, 240), 28);
        G(GrupTur.Kervan, 2, "Skarnheim Kervanı", new Vector2(330, 668), 10);
        G(GrupTur.Koylu, 0, "Köylüler", new Vector2(258, 262), 9);
        G(GrupTur.Koylu, 0, "Köylüler", new Vector2(300, 246), 5);
        G(GrupTur.Haydut, 4, "Haydutlar", new Vector2(276, 240), 18);
        G(GrupTur.Haydut, 4, "Haydutlar", new Vector2(540, 250), 44);
        G(GrupTur.Haydut, 4, "Çapulcular", new Vector2(130, 410), 11);
        G(GrupTur.Haydut, 4, "Haydutlar", new Vector2(600, 550), 27);
        G(GrupTur.Lord, 0, "Lord Konrad", new Vector2(262, 246), 96);
        // savas
        var a = G(GrupTur.Lord, 1, "Börü Bey", new Vector2(260.8f, 216), 88);
        var b = G(GrupTur.Lord, 0, "Lord Falk", new Vector2(265.2f, 217), 72);
        a.durum = b.durum = GrupDurum.Savasta;
        d.savaslar.Add(new HaritaSavasi { id = 1, konum = new Vector2(263, 216.5f), saldiran = new List<int> { a.id }, savunan = new List<int> { b.id }, biter = 1e9 });
        // kusatma: Kurtkaya
        var k_ = G(GrupTur.Lord, 0, "Kral Aldric", new Vector2(640, 216), 190);
        k_.durum = GrupDurum.Kusat;
        d.yerlesimler[5].kusatan = k_.id;
        d.yerlesimler[5].kusatmaAsama = 2;
        d.yerlesimler[15].yagmaT = 5;                                    // Tugtepe yagmalanmis
        // yuk testi: -grup 62 -> haritaya dagilmis ek birlikler
        for (int i = d.gruplar.Count; i < Al("grup", 0); i++)
            G((GrupTur)(1 + i % 4), i % 4 == 1 ? 4 : i % 3, "Birlik " + i, DunyaUret.Yerler[i % DunyaUret.Yerler.Length].p + new Vector2(z.Next(-40, 40), z.Next(-40, 40)), 10 + z.Next(140));
        d.gorevler.Add(new GorevT { id = 5, baslik = "Haydut Avı", durum = GorevDurum.Aktif, hedefKamp = 0 });
        return d;
    }

    static List<AskerYigin> Asker(int n) => new List<AskerYigin> { new AskerYigin(Askerler.Hepsi.Count > 0 ? Askerler.Hepsi[0].id : "", n) };

    static readonly System.Random zar = new System.Random(9);
    static void SahteAdim(float saat)
    {
        var d = SeferMotoru.I.d;
        d.saat += saat;
        float menzil = SeferMotoru.I.GorusMenzili();
        foreach (var g in d.gruplar)
        {
            g.gorunur = (g.konum - d.gruplar[0].konum).magnitude < menzil;
            if (g.durum == GrupDurum.Savasta || g.durum == GrupDurum.Kusat) continue;
            if (g.yol == null || g.yolI >= g.yol.Count)
            {
                var h = g.id == 0 ? DunyaUret.Yerler[12].p : DunyaUret.Yerler[zar.Next(DunyaUret.Yerler.Length)].p;
                g.hedef = h;
                g.hedefTur = HedefTur.Nokta;
                g.yol = DunyaUret.I.YolBul(g.konum, h);
                g.yolI = 0;
                g.durum = GrupDurum.Git;
            }
            float r = saat * 6 * Mathf.Max(.45f, DunyaUret.I.HizK(g.konum));
            while (r > 0 && g.yolI < g.yol.Count)
            {
                var u = g.yol[g.yolI] - g.konum;
                float m = u.magnitude;
                if (m <= r) { g.konum = g.yol[g.yolI++]; r -= m; }
                else { g.konum += u / m * r; r = 0; }
            }
        }
    }
}
