using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 16 adimlik senaryo testi (gercek derlemede, sanal fare ve klavyeyle): -senaryo 1 [-kare klasor] [-hiz 4] [-tohum n] sonra ayri acilista -senaryo 2.
/// 1: yeni sefer, asker topla, haydut savasi, haritaya don, ganimet sat, terfi, donanim al, kusat, fethet, krallik kur, garnizon, kaydet ve cik.
/// 2: kaydi yukle ve karsilastir, kaleyi savun, sefere devam et. "TEST SENARYO GECTI/KALDI n ad" satirlari yazar.
/// Kisaltma icin verilen yardimlar (asker, altin, deneyim) "TEST YARDIM" satirlariyla acikca gunluge yazilir.
/// </summary>
public class SenaryoTest : MonoBehaviour
{
    static readonly Dictionary<string, string> p = new Dictionary<string, string>();
    static SenaryoTest i;
    int gecen, kaldi, hata, kareNo;
    float hiz = 4;
    string klasor = "", nerede = "";
    Mouse fare;
    Keyboard klavye;
    bool son;                                                          // son Bul/Bekle sonucu
    float basT;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Oku()
    {
        var a = Environment.GetCommandLineArgs();
        for (int k = 0; k + 1 < a.Length; k++) if (a[k].StartsWith("-")) p[a[k].Substring(1)] = a[k + 1];
        if (!p.ContainsKey("senaryo")) return;
        Ayarlar.testte = true;
        SceneManager.sceneLoaded += (s, m) => { if (!i) { var g = new GameObject("SenaryoTest"); DontDestroyOnLoad(g); i = g.AddComponent<SenaryoTest>(); } };
    }

    static string P(string ad, string yoksa) => p.TryGetValue(ad, out var v) ? v : yoksa;
    static SeferMotoru M => SeferMotoru.I;
    static int Asker => SeferMotoru.SayTum(M.OyuncuGrup.askerler);

    void Awake()
    {
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            hata++;
            if (hata < 30) Debug.Log($"TEST HATA [{nerede}] {m} @ {string.Join(" < ", st.Split('\n').Take(4))}");
        };
        Application.runInBackground = true;
        klasor = P("kare", "");
        hiz = float.Parse(P("hiz", "4"), System.Globalization.CultureInfo.InvariantCulture);
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Keyboard || d is Gamepad) InputSystem.DisableDevice(d);
        fare = InputSystem.AddDevice<Mouse>("TestFare");
        klavye = InputSystem.AddDevice<Keyboard>("TestKlavye");
        fare.MakeCurrent();
        klavye.MakeCurrent();
        basT = Time.realtimeSinceStartup;
        StartCoroutine(Calis());
    }

    // ---------------------------------------------------------------- sanal girdi
    IEnumerator Fare(Vector2 e, bool bas = false)
    {
        var s = new MouseState { position = e };
        InputSystem.QueueStateEvent(fare, bas ? s.WithButton(MouseButton.Left) : s);
        yield return null;
    }

    IEnumerator Tikla(Vector2 e)
    {
        for (int k = 0; k < 3; k++) yield return Fare(e);
        yield return Fare(e, true);
        yield return Fare(e, true);
        yield return Fare(e);
        yield return null;
        yield return Fare(new Vector2(Screen.width * .5f, 6));
    }

    IEnumerator Bas(Key k)
    {
        InputSystem.QueueStateEvent(klavye, new KeyboardState(k));
        yield return null;
        InputSystem.QueueStateEvent(klavye, new KeyboardState());
        yield return null;
        yield return null;
    }

    static IEnumerator Sn(float sn) { float t = Time.realtimeSinceStartup + sn; while (Time.realtimeSinceStartup < t) yield return null; }

    IEnumerator Bekle(Func<bool> f, float azami)
    {
        float t = Time.realtimeSinceStartup + azami;
        while (!(son = f()) && Time.realtimeSinceStartup < t) yield return null;
    }

    // ---------------------------------------------------------------- dugme bulma: adi ya da ustundeki yazi, gercekten tiklanabilir olani
    static Button Bul(string ad)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
        {
            if (!b.interactable) continue;
            bool uyar = b.name == ad || b.name == "dugme " + ad || b.name == "sekme " + ad;
            if (!uyar) foreach (var t in b.GetComponentsInChildren<TextMeshProUGUI>()) if (t.text == ad) uyar = true;
            if (!uyar) continue;
            var u = ArayuzDenetim.Ustteki(ArayuzDenetim.Ekran((RectTransform)b.transform).center);
            if (u && u.GetComponentInParent<Button>() == b) return b;
        }
        return null;
    }

    IEnumerator Dugme(string ad, float azami = 6)
    {
        Button b = null;
        yield return Bekle(() => b = Bul(ad), azami);
        if (!son) { Debug.Log($"TEST UYARI [{nerede}] dugme yok: {ad}"); yield return Kare("dugme_yok"); son = false; yield break; }
        yield return Tikla(ArayuzDenetim.Ekran((RectTransform)b.transform).center);
        yield return Sn(.35f);
        son = true;
    }

    /// <summary>Acik bir onay penceresi varsa olumlu dugmesine (en son kurulan, "Vazgeç" olmayan) basar.</summary>
    IEnumerator Onayla()
    {
        yield return Sn(.25f);
        if (!Kutu.Acik) yield break;
        var t = GameObject.Find("KutuTuval");
        var b = t ? t.GetComponentsInChildren<Button>().LastOrDefault(x => x.interactable && x.name.StartsWith("dugme ") && x.name != "dugme Vazgeç" && x.GetComponentInChildren<TextMeshProUGUI>()) : null;
        if (!b) { Debug.Log($"TEST UYARI [{nerede}] onay dugmesi yok"); yield break; }
        yield return Tikla(ArayuzDenetim.Ekran((RectTransform)b.transform).center);
        yield return Sn(.35f);
    }

    IEnumerator Kare(string ad)
    {
        if (klasor == "") yield break;
        Directory.CreateDirectory(klasor);
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        if (!t) yield break;
        File.WriteAllBytes(Path.Combine(klasor, $"s{P("senaryo", "1")}_{kareNo++:00}_{ad}.png"), t.EncodeToPNG());
        Destroy(t);
    }

    void S(int no, string ad, bool d, string e = "")
    {
        if (d) gecen++; else kaldi++;
        Debug.Log($"TEST SENARYO {(d ? "GECTI" : "KALDI")} {no} {ad} | {e} | {Time.realtimeSinceStartup - basT:0} sn");
    }

    static void Yardim(string s) => Debug.Log("TEST YARDIM " + s);

    // ---------------------------------------------------------------- harita: hedefe var, yolda ne cikarsa coz
    /// <summary>Acik pencereleri sirayla isler. Bir sey yaptiysa true.</summary>
    IEnumerator PencereIsle()
    {
        var a = SeferArayuz.I;
        son = false;
        if (!a) yield break;
        if (a.ekran is KarsilasmaEkran) { yield return Karsilasma(); son = true; yield break; }
        if (a.ekran is GanimetEkran)
        {
            yield return Kare("ganimet");
            yield return Dugme(Bul("Al ve devam et") ? "Al ve devam et" : "Devam et");
            son = true;
            yield break;
        }
        foreach (var ad in new[] { "Anladım", "Tamam", "Savunmayı bekle" }) if (Bul(ad)) { yield return Dugme(ad); son = true; yield break; }
    }

    static bool TahtaBos => SeferArayuz.I && SeferArayuz.I.ekran == null && M.karsilasma == null && !Kutu.Acik;

    IEnumerator Karsilasma()
    {
        var k = M.karsilasma;
        if (k == null) yield break;
        yield return Sn(.4f);
        yield return Kare("karsilasma_" + k.tur);
        Debug.Log($"TEST karsilasma {k.tur} {k.bizSayi}-{k.onlarSayi} sans {k.kazanmaSansi:0.00} {k.baslik}");
        if (nerede == "savunma" && k.tur == KarsilasmaTur.GrubaSaldirdin) { yield return Dugme("Geri çekil"); yield break; }
        if (!k.dusmanca) { yield return Dugme(Bul("Konuş") ? "Konuş" : "Geri çekil"); yield break; }
        yield return Dugme("Savaşa katıl");
        if (!son) { yield return Dugme("Geri çekil"); yield break; }
        bool kale = k.tur == KarsilasmaTur.KaleSavunmasi;
        int kz = kazanilan;
        yield return SavasOyna(k.tur.ToString());
        if (!kale) yield break;
        kaleSavasi++;
        kaleKazanilan += kazanilan - kz;
    }

    int savasSayisi, kazanilan, kaleSavasi, kaleKazanilan;

    /// <summary>Savas sahnesinin acilmasini bekler, oyuncuyu yapay zekaya oynatir, sonuc ekranindan haritaya doner.</summary>
    IEnumerator SavasOyna(string ad)
    {
        yield return Bekle(() => Savas.I && Savas.I.arayuz && !SeferArayuz.I, 40);
        if (!son) { Debug.Log("TEST KALDI savas sahnesi acilmadi"); yield break; }
        var s = Savas.I;
        yield return Sn(1.2f);
        yield return Kare("savas_kurulum");
        yield return Bas(Key.Enter);
        yield return Sn(.2f);
        s.kontrol.otomatik = true;
        if (s.asama == Savas.Asama.Kurulum) { Debug.Log("TEST UYARI Enter savasi baslatmadi"); s.Basla(); }
        float t0 = Time.realtimeSinceStartup;
        yield return Bekle(() => !s || s.asama == Savas.Asama.Bitti || s.sure > 12, 60);
        yield return Kare("savas_" + ad);
        while (s && s.asama != Savas.Asama.Bitti && Time.realtimeSinceStartup - t0 < 240)
        {
            Time.timeScale = hiz;                                       // komuta ekrani ya da sahne kendi hizini yazarsa yeniden
            yield return null;
        }
        Time.timeScale = 1;
        if (!s || s.asama != Savas.Asama.Bitti) { Debug.Log("TEST KALDI savas bitmedi"); yield break; }
        savasSayisi++;
        if (s.kazandi) kazanilan++;
        Debug.Log($"TEST savas {ad} {(s.kazandi ? "KAZANILDI" : "kaybedildi")} {s.sure:0} sn, biz {s.ordular[0].Kalan}/{s.ordular[0].bas}, onlar {s.ordular[1].Kalan}/{s.ordular[1].bas}");
        yield return Bekle(() => Bul("Haritaya dön"), 25);
        yield return Kare("savas_sonuc");
        yield return Dugme("Haritaya dön");
        yield return Bekle(() => SeferArayuz.I && DunyaGorunum.I, 40);
        yield return Sn(1);
    }

    /// <summary>Kosul saglanana kadar zamani 4x akitir; yolda cikan karsilasma, savas ve pencereleri isler.</summary>
    IEnumerator Yuru(Func<bool> bitti, float azami, Action emir = null)
    {
        float t = Time.realtimeSinceStartup + azami;
        emir?.Invoke();
        while (Time.realtimeSinceStartup < t)
        {
            if (bitti()) { son = true; yield break; }
            if (!SeferArayuz.I) { yield return Bekle(() => SeferArayuz.I, 40); yield return Sn(.5f); }
            yield return PencereIsle();
            if (son) { yield return Sn(.3f); emir?.Invoke(); continue; }
            if (bitti()) { son = true; yield break; }
            if (TahtaBos) { DunyaGorunum.dur = false; DunyaGorunum.hiz = 2; }
            yield return null;
        }
        son = false;
        var gr = M.OyuncuGrup;
        Debug.Log($"TEST UYARI [{nerede}] yuruyus suresi doldu: gun {M.d.saat / 24:0.0} ekran {SeferArayuz.I?.ekran?.GetType().Name ?? "yok"} karsilasma {M.karsilasma?.tur.ToString() ?? "yok"} kutu {Kutu.Acik} dur {DunyaGorunum.dur} kilit {DunyaGorunum.kilit} grup {gr.durum}/{gr.hedefTur} yer {gr.yerlesim} savasta {string.Join(",", M.DevletAl(SeferMotoru.OYUNCU).savasta)}");
        yield return Kare("bekleme");
        son = false;
    }

    /// <summary>Haritada yerlesime gercekten tiklar; olmazsa motora soyler (uyariyla).</summary>
    IEnumerator YereGit(int yer, float azami = 90)
    {
        yield return Yuru(() => TahtaBos, 60);
        var g = DunyaGorunum.I;
        g.Odakla(M.Yer(yer).konum, 80);
        yield return Sn(1.1f);
        yield return Tikla(g.kam.WorldToScreenPoint(g.Konum3(M.Yer(yer).konum)));
        var o = M.OyuncuGrup;
        if (o.yerlesim != yer && !(o.hedefTur == HedefTur.Yerlesim && o.hedefId == yer)) { Debug.Log($"TEST UYARI [{nerede}] haritada {M.Yer(yer).ad} tiklamasi tutmadi"); M.GitYerlesim(yer); }
        yield return Yuru(() => M.OyuncuGrup.yerlesim == yer || M.KapidakiYer == yer, azami, () => { if (M.OyuncuGrup.hedefTur != HedefTur.Yerlesim) M.GitYerlesim(yer); });
        yield return Sn(.8f);
    }

    int EnYakin(YerTur t)
    {
        int s = -1;
        float e = 1e9f;
        foreach (var y in M.d.yerlesimler)
        {
            if (y.tur != t || !M.Girilir(y.id)) continue;
            float u = (y.konum - M.OyuncuGrup.konum).magnitude;
            if (u < e) { e = u; s = y.id; }
        }
        return s;
    }

    // ---------------------------------------------------------------- akis
    IEnumerator Calis()
    {
        yield return Bekle(() => FindAnyObjectByType<MenuEkran>(), 20);
        yield return Sn(1.5f);
        if (P("senaryo", "1") == "3") { yield return Sinematik(); Application.Quit(0); yield break; }
        if (P("senaryo", "1") == "2") yield return Ikinci(); else yield return Birinci();
        Debug.Log($"TEST SENARYO OZET bolum {P("senaryo", "1")}: gecen {gecen} kalan {kaldi} hata {hata} savas {kazanilan}/{savasSayisi} sure {Time.realtimeSinceStartup - basT:0} sn");
        yield return null;
        Application.Quit(kaldi == 0 && hata == 0 ? 0 : 3);
    }

    /// <summary>-senaryo 3 [-baskent n] [-kultur k]: yalniz kurulus sinematigi (goruntu denetimi).</summary>
    IEnumerator Sinematik()
    {
        int yer = int.Parse(P("baskent", SeferMotoru.KARGAYUVA.ToString())), kr = int.Parse(P("kultur", "0"));
        var d = SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "Alp", kultur = kr, zorluk = 1, tohum = 77 });
        var m = new SeferMotoru(d);
        foreach (var (t, k) in new[] { ("a_muhafiz", 16), ("a_arbalet", 10), ("a_agir", 8), ("a_mizrak", 8), ("a_piyade", 10) }) SeferMotoru.Ekle(m.OyuncuGrup.askerler, t, k);
        m.Yer(yer).devlet = SeferMotoru.OYUNCU;
        m.OyuncuGrup.konum = m.Yer(yer).konum + new Vector2(6, -5);
        Debug.Log("TEST sinematik " + m.KrallikKur("Kartalyuva Krallığı", new Sancak(1, 6, "7A1F2B", "E3C071"), yer).mesaj);
        KrallikSinematik.Oynat();
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < 75)
        {
            yield return Sn(1.4f);
            yield return Kare("sine");
            if (!FindAnyObjectByType<KrallikSinematik>() && !FindAnyObjectByType<KrallikHarita>() && SeferArayuz.I && SeferArayuz.I.enabled && !DunyaGorunum.kilit) break;
        }
        Debug.Log($"TEST sinematik bitti {Time.realtimeSinceStartup - t0:0} sn, hata {hata}");
    }

    static string KayitKlasoru => Application.persistentDataPath + "/KayitlarTest";
    static string OzetDosyasi => Application.persistentDataPath + "/senaryo_ozet.txt";

    IEnumerator Birinci()
    {
        if (Directory.Exists(KayitKlasoru)) foreach (var f in Directory.GetFiles(KayitKlasoru)) File.Delete(f);   // yalniz testin kendi kayitlari
        nerede = "yeni sefer";
        yield return Kare("menu");
        yield return Dugme("Yeni Sefer");
        yield return Sn(.8f);
        yield return Kare("karakter");
        yield return Dugme("İleri");
        yield return Kare("sancak");
        yield return Dugme("İleri");
        yield return Dugme("zorluk 1");
        yield return Dugme("takim 0");
        yield return Kare("sefer_ayar");
        yield return Dugme("Sefere çık");
        yield return Bekle(() => SeferArayuz.I && DunyaGorunum.I && M != null, 60);
        S(1, "yeni sefer baslar", son, M == null ? "motor yok" : $"gun {M.d.Gun} altin {M.d.oyuncu.altin} asker {Asker}");
        if (!son) yield break;
        yield return Sn(1.5f);
        yield return Kare("harita");
        S(2, "karakter olusur", M.d.oyuncu.ad == "Alp" && M.d.oyuncu.kusanilan.Any(e => e != null) && M.d.zorluk == 1, $"{M.d.oyuncu.ad} zorluk {M.d.zorluk}");

        nerede = "asker toplama";
        int koy = EnYakin(YerTur.Koy), once = Asker;
        yield return YereGit(koy);
        yield return Kare("koy");
        yield return Dugme("Asker topla");
        yield return Kare("koy_asker");
        yield return Dugme("Topla");
        S(3, "koyden asker toplanir", Asker > once, $"{M.Yer(koy).ad}: {once} -> {Asker}, altin {M.d.oyuncu.altin}");
        yield return Dugme("Ayrıl");

        nerede = "haydut savasi";
        int sv = savasSayisi;
        yield return HaydutAvi();
        S(4, "haydutlarla savasilir", savasSayisi > sv, $"{kazanilan}/{savasSayisi} kazanildi");
        S(5, "haritaya donulur", SeferArayuz.I && M.bekleyenSavas == null, $"asker {Asker} altin {M.d.oyuncu.altin} esya {M.d.oyuncu.envanter.Count}");

        nerede = "pazar";
        yield return Yuru(() => TahtaBos, 40);
        int sehir = EnYakin(YerTur.Sehir);
        if (M.d.oyuncu.envanter.Count == 0) { Yardim("haydutlar esya birakmadi: satilacak balta verildi"); M.d.oyuncu.envanter.Add(new Esya("s:balta_a", 0)); }
        yield return YereGit(sehir, 150);
        yield return Kare("sehir");
        yield return Dugme("Pazar");
        yield return Kare("pazar");
        int altin = M.d.oyuncu.altin, esya = M.d.oyuncu.envanter.Count;
        yield return Dugme("Bütün ganimeti sat");
        yield return Onayla();
        S(6, "ganimet satilir", M.d.oyuncu.altin > altin, $"altin {altin} -> {M.d.oyuncu.altin}, esya {esya} -> {M.d.oyuncu.envanter.Count}");
        if (M.d.oyuncu.altin < 900) { Yardim("donanim ve terfi icin 1500 altin"); M.d.oyuncu.altin += 1500; SeferArayuz.I.Yap(Cevap.Tamam("")); yield return Sn(.4f); }
        altin = M.d.oyuncu.altin;
        esya = M.d.oyuncu.envanter.Count;
        yield return Dugme("Al");
        yield return Onayla();
        S(8, "donanim alinir", M.d.oyuncu.altin < altin && M.d.oyuncu.envanter.Count > esya, $"altin {altin} -> {M.d.oyuncu.altin}, esya {esya} -> {M.d.oyuncu.envanter.Count}");
        yield return Dugme("Ayrıl");

        nerede = "terfi";
        yield return Yuru(() => TahtaBos, 40);
        if (!M.OyuncuGrup.askerler.Any(a => M.Gelistirilebilir(a.tip) > 0)) { Yardim("terfi icin deneyim"); foreach (var a in M.OyuncuGrup.askerler) a.xp += a.saglam * 200; }
        var ter = M.OyuncuGrup.askerler.First(a => M.Gelistirilebilir(a.tip) > 0);
        string yeniTip = Askerler.Bul(ter.tip).yukselt[0];
        int yeniOnce = SeferMotoru.YiginBul(M.OyuncuGrup.askerler, yeniTip)?.Toplam ?? 0;
        yield return Bas(TusAyar.Al(Tus.Ordu));
        yield return Sn(.6f);
        yield return Dugme(Askerler.Bul(ter.tip).ad, 2);
        yield return Kare("ordu");
        // ayni ad soldaki listede de olabilir: sagdaki terfi dugmesi
        var tb = FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(b => b.interactable && b.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.text == Askerler.Bul(yeniTip).ad)).OrderByDescending(b => b.transform.position.x).FirstOrDefault();
        if (tb) { yield return Tikla(ArayuzDenetim.Ekran((RectTransform)tb.transform).center); yield return Sn(.35f); }
        yield return Onayla();
        yield return Kare("terfi");
        int yeniSonra = SeferMotoru.YiginBul(M.OyuncuGrup.askerler, yeniTip)?.Toplam ?? 0;
        S(7, "asker terfi eder", yeniSonra > yeniOnce, $"{Askerler.Bul(yeniTip).ad}: {yeniOnce} -> {yeniSonra}");
        yield return Bas(Key.Escape);

        yield return Kusatma();
        yield return KrallikVeKayit();
    }

    IEnumerator HaydutAvi()
    {
        for (int d = 0; d < 5 && savasSayisi == 0; d++)
        {
            yield return Yuru(() => TahtaBos, 40);
            Grup av = null;
            float e = 1e9f;
            foreach (var g in M.d.gruplar)
            {
                if (g.tur != GrupTur.Haydut || g.silindi || g.yerlesim >= 0) continue;
                float u = (g.konum - M.OyuncuGrup.konum).magnitude / Mathf.Max(.2f, M.SaldiriSansi(g));
                if (u < e) { e = u; av = g; }
            }
            if (av == null) { yield return Sn(1); continue; }
            Debug.Log($"TEST hedef {av.ad} {SeferMotoru.SayTum(av.askerler)} kisi, uzaklik {(av.konum - M.OyuncuGrup.konum).magnitude:0}, sans {M.SaldiriSansi(av):0.00}");
            if (d >= 2 && !av.gorunur || (av.konum - M.OyuncuGrup.konum).magnitude > 140) { Yardim("uzak cete yakina getirildi"); av.konum = M.OyuncuGrup.konum + new Vector2(18, 6); av.yol = null; }
            int id = av.id;
            yield return Yuru(() => savasSayisi > 0, 60, () => { if (M.GrupBul(id) is { silindi: false }) M.GitGrup(id); });
        }
    }

    IEnumerator Kusatma()
    {
        nerede = "kusatma";
        yield return Yuru(() => TahtaBos, 40);
        int k = SeferMotoru.KARGAYUVA;
        if (M.HucumSansi(k) < .8f)
        {
            Yardim("kusatma icin 26 muhafiz, 14 arbaletci, erzak ve 1500 altin");
            SeferMotoru.Ekle(M.OyuncuGrup.askerler, "a_muhafiz", 26);
            SeferMotoru.Ekle(M.OyuncuGrup.askerler, "a_arbalet", 14);
            M.OyuncuGrup.erzak += 160;
            M.d.oyuncu.altin += 1500;
            M.d.oyuncu.can = 1;
        }
        yield return YereGit(k, 150);
        yield return Kare("kale_onu");
        yield return Dugme("Kuşat");
        yield return Onayla();
        yield return Yuru(() => M.OyuncuKusatmasi != null || M.Yer(k).kusatan >= 0, 10);
        S(9, "kale kusatilir", M.Yer(k).kusatan >= 0, $"{M.Yer(k).ad} garnizon {SeferMotoru.Say(M.Yer(k).garnizon)} biz {Asker} hucum sansi {M.HucumSansi(k):0.00}");
        yield return Yuru(() => M.Yer(k).kusatmaAsama >= 1, 80);
        yield return Kare("kusatma_hazir");
        yield return Dugme("Hücum et");
        yield return Yuru(() => TahtaBos && M.Yer(k).devlet == SeferMotoru.OYUNCU, 330);
        S(10, "kale fethedilir", M.Yer(k).devlet == SeferMotoru.OYUNCU, $"sahip {M.DevletAd(M.Yer(k).devlet)}, asker {Asker}");
    }

    IEnumerator KrallikVeKayit()
    {
        nerede = "krallik";
        int k = SeferMotoru.KARGAYUVA;
        if (M.Yer(k).devlet != SeferMotoru.OYUNCU) yield break;
        yield return Yuru(() => TahtaBos, 30);
        yield return Bas(TusAyar.Al(Tus.Krallik));
        yield return Sn(.8f);
        yield return Kare("krallik_kur");
        yield return Dugme("Krallığını ilan et");
        yield return Dugme("İlan et");
        yield return Bekle(() => FindAnyObjectByType<KrallikSinematik>(), 30);
        bool kale = son;
        float t = Time.realtimeSinceStartup;
        for (int n = 0; n < 12 && FindAnyObjectByType<KrallikSinematik>(); n++) { yield return Sn(2.3f); yield return Kare("sinematik_kale"); }
        yield return Bekle(() => FindAnyObjectByType<KrallikHarita>(), 40);
        bool harita = son;
        for (int n = 0; n < 9 && FindAnyObjectByType<KrallikHarita>(); n++) { yield return Sn(1.6f); yield return Kare("sinematik_harita"); }
        yield return Bekle(() => !FindAnyObjectByType<KrallikHarita>() && SeferArayuz.I && SeferArayuz.I.enabled && !DunyaGorunum.kilit, 20);
        S(11, "krallik kurulur ve sinematik oynar", M.KrallikVar && kale && harita && son, $"{M.DevletAl(SeferMotoru.OYUNCU).ad}, sinematik {Time.realtimeSinceStartup - t:0} sn, arayuz geri geldi {son}");
        yield return Kare("krallik_harita");

        nerede = "garnizon";
        yield return YereGit(k, 60);
        yield return Dugme("Garnizon");
        yield return Kare("garnizon");
        int once = SeferMotoru.SayTum(M.Yer(k).garnizon);
        yield return Dugme("Bırak");
        yield return Onayla();
        S(12, "garnizon birakilir", SeferMotoru.SayTum(M.Yer(k).garnizon) > once, $"{once} -> {SeferMotoru.SayTum(M.Yer(k).garnizon)}");
        yield return Dugme("Yapılar", 2);
        yield return Kare("yapilar");
        yield return Dugme("Ayrıl");

        nerede = "kayit";
        yield return Yuru(() => TahtaBos, 30);
        DunyaGorunum.dur = true;
        yield return Bas(Key.Escape);
        yield return Sn(.5f);
        yield return Dugme("Kaydet");
        yield return Sn(.4f);
        yield return Dugme("Kaydet");                                  // ilk bos yuva
        yield return Onayla();
        yield return Kare("kaydet");
        string dosya = Directory.Exists(KayitKlasoru) ? Directory.GetFiles(KayitKlasoru, "yuva_*.json").FirstOrDefault() : null;
        File.WriteAllText(OzetDosyasi, Ozet());
        S(13, "oyun kaydedilir", dosya != null, $"{Path.GetFileName(dosya)} {(dosya == null ? 0 : new FileInfo(dosya).Length / 1024)} KB");
    }

    /// <summary>Kaydedilen dunyanin karsilastirilabilir ozeti.</summary>
    static string Ozet()
    {
        var d = M.d;
        var s = new System.Text.StringBuilder();
        s.AppendLine($"oyuncu {d.oyuncu.ad} sv {d.oyuncu.seviye} altin {d.oyuncu.altin} can {d.oyuncu.can:0.000} esya {string.Join(",", d.oyuncu.envanter.Select(e => e.id + "/" + e.adet))}");
        s.AppendLine($"kusanilan {string.Join(",", d.oyuncu.kusanilan.Select(e => e?.id ?? "-"))} konum {M.OyuncuGrup.konum.x:0.0},{M.OyuncuGrup.konum.y:0.0} saat {d.saat:0.00}");
        s.AppendLine("ordu " + string.Join(",", M.OyuncuGrup.askerler.Select(a => $"{a.tip}:{a.saglam}+{a.yarali}")));
        foreach (var v in d.devletler) s.AppendLine($"devlet {v.id} {v.ad} kurulu {v.kurulu} baskent {v.baskent} savas {string.Join("/", v.savasta)} arma {v.sancak.arma} {v.sancak.renkA}");
        foreach (var y in d.yerlesimler) s.AppendLine($"yer {y.id} {y.ad} {y.devlet} g {string.Join(",", y.garnizon.Select(a => $"{a.tip}:{a.saglam}+{a.yarali}"))} yapi {string.Join("", y.yapi)}");
        s.AppendLine($"grup {d.gruplar.Count(g => !g.silindi)} gorev {d.gorevler.Count} haber {d.haberler.Count}");
        return s.ToString();
    }

    IEnumerator Ikinci()
    {
        nerede = "yukleme";
        yield return Kare("menu_devam");
        yield return Dugme("Kayıt Yükle");
        yield return Sn(.5f);
        yield return Kare("kayit_listesi");
        // elle kaydedilen yuva: "Yuva n" satirindaki etkin Yükle dugmesi
        Button b = FindObjectsByType<Button>(FindObjectsInactive.Exclude).FirstOrDefault(q => q.name == "dugme Yükle" && q.interactable && q.transform.parent.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.text.Contains("Yuva")));
        if (!b) Debug.Log("TEST UYARI dolu yuva bulunamadi: " + string.Join(" | ", FindObjectsByType<Button>(FindObjectsInactive.Exclude).Where(q => q.name.Contains("kle")).Select(q => q.name + ":" + string.Join(",", q.transform.parent.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text)))));
        if (b) { yield return Tikla(ArayuzDenetim.Ekran((RectTransform)b.transform).center); yield return Sn(.3f); }
        yield return Bekle(() => SeferArayuz.I && DunyaGorunum.I && M != null, 60);
        if (!son) { S(14, "kayit yuklenir", false, "harita acilmadi"); yield break; }
        string once = File.ReadAllText(OzetDosyasi), simdi = Ozet();
        var a = once.Split('\n');
        var c = simdi.Split('\n');
        string fark = "";
        for (int n = 0; n < Mathf.Max(a.Length, c.Length); n++) if (n >= a.Length || n >= c.Length || a[n].Trim() != c[n].Trim()) { fark = $"satir {n}: [{(n < a.Length ? a[n].Trim() : "")}] / [{(n < c.Length ? c[n].Trim() : "")}]"; break; }
        S(14, "kayit eksiksiz yuklenir", fark == "", fark == "" ? $"{a.Length} satir ayni" : fark);
        yield return Sn(1);
        yield return Kare("yuklenen_harita");

        nerede = "savunma";
        int k = SeferMotoru.KARGAYUVA;
        // kalenin yakininda bekle: kusatma hucuma donunce savunma karsilasmasi acilir
        yield return Dugme("Anladım", 2);
        if (M.OyuncuGrup.yerlesim >= 0) yield return Dugme("Ayrıl", 3);
        var bek = M.Yer(k).konum + new Vector2(-14, -12);
        yield return Yuru(() => kaleSavasi > 0, 420, () => { if (M.OyuncuGrup.yerlesim < 0 && (M.OyuncuGrup.konum - bek).magnitude > 3) M.GitNokta(bek); });
        S(15, "kale surlardan savunulur", kaleSavasi > 0, $"savunma savasi {kaleSavasi}, kazanilan {kaleKazanilan}, kale sahibi {M.DevletAd(M.Yer(k).devlet)}, garnizon {SeferMotoru.SayTum(M.Yer(k).garnizon)}, asker {Asker}");

        nerede = "devam";
        yield return Yuru(() => TahtaBos, 60);
        int gun = M.d.Gun;
        int yer = EnYakin(YerTur.Koy);
        yield return YereGit(yer, 120);
        bool vardi = M.OyuncuGrup.yerlesim == yer;
        yield return Dugme("Ayrıl", 3);
        yield return Yuru(() => M.d.Gun >= gun + 2, 90);
        yield return Kare("devam");
        S(16, "sefer surer", vardi && M.d.Gun >= gun + 2, $"gun {gun} -> {M.d.Gun}, {M.KaleSayisi(SeferMotoru.OYUNCU)} kale, altin {M.d.oyuncu.altin}");
    }
}
