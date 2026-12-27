using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Arayuz testi (gercek derlemede): -arayuztest &lt;hepsi | ad,ad...&gt; -kare &lt;klasor&gt; [-boy 1920x1080,3840x2160] [-tikla 1] [-gercek 1] [-yilbasi 0|1]
/// Her ekrani acar, goruntusunu alir, tasma/cakisma/ekran disi/eksik harf denetler; -tikla ile her dugmeye sanal fareyle basip tepkisiz dugme arar.
/// </summary>
public class ArayuzTest : MonoBehaviour
{
    public static bool Acik;
    static readonly Dictionary<string, string> p = new Dictionary<string, string>();
    public static ArayuzTest I;
    public OrnekMotor motor;
    public GercekMotor gercekMotor;
    /// <summary>Kullanilan motorun cagri defteri.</summary>
    public List<string> Defter => motor != null ? motor.defter : gercekMotor.defter;
    public bool Gercek => gercek;
    public MenuEkran menu;
    int hata, gecen, kaldi;
    bool gercek;
    string klasor = "";
    Mouse fare;
    Keyboard klavye;
    readonly List<string> sorun = new List<string>();
    readonly HashSet<string> cagrilan = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
    static void Oku()
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < a.Length; i++) if (a[i].StartsWith("-")) p[a[i].Substring(1)] = a[i + 1];
        if (!p.ContainsKey("arayuztest")) return;
        Acik = true;
        Ayarlar.testte = true;
        SceneManager.sceneLoaded += (s, m) => { if (!I) { var g = new GameObject("ArayuzTest"); DontDestroyOnLoad(g); I = g.AddComponent<ArayuzTest>(); } };
    }

    static string P(string ad, string yoksa) => p.TryGetValue(ad, out var v) ? v : yoksa;

    void Awake()
    {
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            hata++;
            if (hata < 25) Debug.Log("TEST HATA " + m + " @ " + string.Join(" < ", st.Split('\n').Take(4)));
        };
        Application.runInBackground = true;
        klasor = P("kare", "");
        gercek = P("gercek", "0") == "1";
        MotorKapi.M = gercek ? gercekMotor = new GercekMotor() : (MotorKapi)(motor = new OrnekMotor());
        UnityEngine.Random.InitState(7);
        GirdiKur();
        StartCoroutine(Calis());
    }

    // ---------------------------------------------------------------- sanal girdi
    void GirdiKur()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Keyboard || d is Gamepad) InputSystem.DisableDevice(d);
        fare = InputSystem.AddDevice<Mouse>("TestFare");
        klavye = InputSystem.AddDevice<Keyboard>("TestKlavye");
        fare.MakeCurrent();
        klavye.MakeCurrent();
    }

    public IEnumerator FareGit(Vector2 e, bool bas = false)
    {
        var s = new MouseState { position = e };
        InputSystem.QueueStateEvent(fare, bas ? s.WithButton(MouseButton.Left) : s);
        yield return null;
    }

    /// <summary>Verilen noktada tekerlegi bir tik cevirir (y: +1 ileri, -1 geri).</summary>
    public IEnumerator Tekerlek(Vector2 e, float y)
    {
        yield return FareGit(e);
        InputSystem.QueueStateEvent(fare, new MouseState { position = e, scroll = new Vector2(0, y) });
        yield return null;
        yield return FareGit(e);
    }

    public IEnumerator Tikla(Vector2 e)
    {
        yield return FareGit(e);
        yield return FareGit(e);
        yield return FareGit(e, true);
        yield return FareGit(e);
        yield return null;
    }

    public IEnumerator Bas(Key k)
    {
        InputSystem.QueueStateEvent(klavye, new KeyboardState(k));
        yield return null;
        InputSystem.QueueStateEvent(klavye, new KeyboardState());
        yield return null;
        yield return null;
    }

    static IEnumerator Bekle(float sn) { float t = Time.realtimeSinceStartup + sn; while (Time.realtimeSinceStartup < t) yield return null; }

    // ---------------------------------------------------------------- ana akis
    IEnumerator Calis()
    {
        yield return Bekle(1.2f);
        menu = FindAnyObjectByType<MenuEkran>();
        string ne = P("arayuztest", "hepsi");
        if (ne == "harita3b")
        {
            var bo = P("boy", "1920x1080").Split('x');
            yield return Boyut(int.Parse(bo[0]), int.Parse(bo[1]));
            Debug.Log($"TEST GERCEK boy {Screen.width}x{Screen.height}");
            yield return ArayuzHaritaTest.Calis(this, Kare);
            Debug.Log($"TEST harita3b hata {hata}");
            Application.Quit(ArayuzHaritaTest.Kalan == 0 && hata == 0 ? 0 : 3);
            yield break;
        }
        var l = ArayuzSenaryo.Hepsi(this).Where(s => ne == "hepsi" || ne.Split(',').Any(q => s.ad == q || q.EndsWith("*") && s.ad.StartsWith(q.TrimEnd('*')))).ToList();
        Debug.Log($"TEST arayuz basladi: {l.Count} ekran, yilbasi {(Yilbasi.Acik ? "acik" : "kapali")}, motor {(gercek ? "gercek" : "ornek")}");
        foreach (var b in P("boy", "1920x1080,2560x1440,3840x2160").Split(','))
        {
            var q = b.Split('x');
            int w = int.Parse(q[0]), h = int.Parse(q[1]);
            yield return Boyut(w, h);
            if (Screen.width != w || Screen.height != h)
            {
                // goruntusuz kosuda boy degismez: yalniz yerlesim ve dugmeler sinanir. Goruntulu kosuda yanlis boy basarisizliktir.
                if (Application.isBatchMode) Debug.Log($"TEST UYARI istenen {b}, olan {Screen.width}x{Screen.height}");
                else { Kal($"istenen boy {b} kurulamadi, olan {Screen.width}x{Screen.height}"); continue; }
            }
            foreach (var s in l)
            {
                yield return Ac(s);
                yield return Bekle(s.bekle);
                yield return Kare($"{b}/{s.ad}");
                Denetle($"{s.ad} [{b}]");
                if (s.ad == "savas_hud" && Savas.I) Olc("savas gostergeleri", Savas.I.arayuz);
                if (s.ad == "harita" && SeferArayuz.I) Olc("harita arayuzu", SeferArayuz.I);
            }
        }
        if (P("tikla", "0") == "1")
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return Bekle(.6f);
            foreach (var s in l) if (s.tikla) yield return DugmeTara(s);
            Kapsam(ne == "hepsi");
        }
        foreach (var s in sorun.Distinct()) Debug.Log("TEST SORUN " + s);
        Debug.Log($"TEST ARAYUZ gecen {gecen} kalan {kaldi} hata {hata}");
        yield return null;
        Application.Quit(kaldi == 0 && hata == 0 ? 0 : 3);
    }

    /// <summary>Pencere boyunu ister; sistem hemen uygulamazsa yineler.</summary>
    static IEnumerator Boyut(int w, int h)
    {
        for (int d = 0; d < 8 && (Screen.width != w || Screen.height != h); d++)
        {
            Screen.SetResolution(w, h, FullScreenMode.Windowed);
            yield return Bekle(.7f);
        }
        yield return Bekle(.3f);
    }

    IEnumerator Ac(ArayuzSenaryo.S s)
    {
        yield return FareGit(new Vector2(4, 4));
        var e = s.ac();
        while (true)
        {
            bool devam;
            try { devam = e.MoveNext(); }
            catch (Exception x) { Kal($"{s.ad}: acilirken hata {x.GetType().Name} {x.Message} @ {x.StackTrace?.Split('\n').FirstOrDefault()}"); yield break; }
            if (!devam) break;
            yield return e.Current;
        }
        yield return null;
        yield return null;
    }

    /// <summary>Arayuz dongusunu art arda cagirip kare basina suresini ve biraktigi copu olcer (cop toplayici kapaliyken).</summary>
    static void Olc(string ad, MonoBehaviour m)
    {
        const int N = 2000;
        for (int i = 0; i < 50; i++) m.SendMessage("Update");
        GC.Collect();
        var eski = UnityEngine.Scripting.GarbageCollector.GCMode;
        UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Disabled;
        long b0 = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < N; i++) m.SendMessage("Update");
        double ms = sw.Elapsed.TotalMilliseconds / N;
        long b1 = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        UnityEngine.Scripting.GarbageCollector.GCMode = eski;
        Debug.Log($"TEST OLCUM {ad}: kare basina {ms:0.0000} ms, {(b1 - b0) / (double)N:0.0} bayt cop ({N} cagri)");
    }

    void Kal(string m) { kaldi++; sorun.Add(m); Debug.Log("TEST KALDI " + m); }

    // ---------------------------------------------------------------- goruntu
    IEnumerator Kare(string ad)
    {
        if (klasor == "") yield break;
        string y = Path.Combine(klasor, ad + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(y));
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        if (!t) yield break;
        File.WriteAllBytes(y, t.EncodeToPNG());
        Destroy(t);
    }

    void Denetle(string ad)
    {
        var l = ArayuzDenetim.Bak();
        if (ad.StartsWith("savas_")) KomutDenetle(ad, l);
        if (l.Count == 0) { gecen++; Debug.Log("TEST GECTI " + ad); return; }
        kaldi++;
        foreach (var s in l.Take(14)) { Debug.Log($"TEST KALDI {ad}: {s}"); sorun.Add($"{ad}: {s}"); }
    }

    /// <summary>"Ordu komutları" hatirlatmasi: gorunmesi gereken yerde var mi, baska gostergeye degiyor mu, yazisi yeterince buyuk mu, tuslar guncel mi.</summary>
    static void KomutDenetle(string ad, List<string> l)
    {
        string s = ad.Split(' ')[0];
        var g = GameObject.Find("ordukomut");
        bool olmali = s == "savas_hud" || s == "savas_kusatma" || s == "savas_hazirlik" || s == "savas_komut_tus" || s == "savas_komut_uzun";
        bool olmamali = s == "savas_emir" || s == "savas_duello" || s == "savas_komut_kapali" || s.StartsWith("savas_sonuc");
        if (olmali && !g) l.Add("ordu komutlari paneli gorunmuyor");
        if (olmamali && g) l.Add("ordu komutlari paneli gizli olmaliydi");
        if (s == "savas_komut_kapali" && !GameObject.Find("emirkisa")) l.Add("panel kapaliyken kisa tus seridi cikmadi");
        if (s == "savas_hud" && GameObject.Find("emirkisa")) l.Add("panel acikken kisa tus seridi gereksiz");
        if (!g) return;
        var r = ArayuzDenetim.Ekran((RectTransform)g.transform);
        foreach (var b in new[] { "can", "nara", "dusenler", "guc", "silahlar", "etkilesim" })
        {
            var q = GameObject.Find(b);
            if (q && ArayuzDenetim.Ekran((RectTransform)q.transform).Overlaps(r)) l.Add($"ordu komutlari paneli '{b}' ile cakisiyor");
        }
        string hepsi = "";
        foreach (var t in g.GetComponentsInChildren<TMPro.TextMeshProUGUI>())
        {
            hepsi += t.GetParsedText() + "\n";
            if (t.fontSize < 15.4f) l.Add($"ordu komutlari yazisi kucuk ({t.fontSize:0.0}): {t.text}");
            if (t.raycastTarget) l.Add("ordu komutlari yazisi tiklamayi yakaliyor");
        }
        foreach (var t in new[] { Tus.Birlik1, Tus.Birlik5, Tus.BirlikHepsi, Tus.Yavas, Tus.Takip, Tus.Hucum, Tus.Koru, Tus.Cekil, Tus.Ilerle, Tus.DuzenSaf, Tus.DuzenKalkan, Tus.DuzenKama, Tus.DuzenGenis, Tus.Komuta })
            if (!hepsi.Contains(TusAyar.Yazi(t))) l.Add($"panelde {t} tusu eski ya da eksik ({TusAyar.Yazi(t)})");
        Debug.Log($"TEST KOMUT {ad}: {r.width / UI.Olcek:0}x{r.height / UI.Olcek:0} birim, ust {(Screen.height - r.yMax) / UI.Olcek:0}, alt {(Screen.height - r.yMin) / UI.Olcek:0}");
    }

    // ---------------------------------------------------------------- dugme taramasi
    static readonly string[] Atla = { "SAVAŞA GİR", "DÜELLOYA GİR", "KAR TOPU SAVAŞI", "Yeniden savaş", "Hazırlığa dön", "Haritaya dön" };
    static readonly string[] IkinciAtla = { "Ana menü", "Masaüstüne çık", "Çıkış", "Savaştan çekil", "Savaşı yeniden başlat" };

    static List<Button> Dugmeler() => FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(b => b.interactable && Gorunur(b) && !PencereArdinda(b)).OrderBy(b => Yol(b.transform), StringComparer.Ordinal).ToList();

    /// <summary>Acik bir pencerenin altinda kalan (bilerek tiklanamayan) dugme.</summary>
    static bool PencereArdinda(Button b)
    {
        var u = ArayuzDenetim.Ustteki(ArayuzDenetim.Ekran((RectTransform)b.transform).center);
        if (!u) return false;
        for (var t = u.transform; t; t = t.parent) if (t.name.StartsWith("pencere") || t.name == "karart") return !b.transform.IsChildOf(t);
        return false;
    }

    static bool Gorunur(Button b)
    {
        foreach (var g in b.GetComponentsInParent<CanvasGroup>()) if (g.alpha < .5f || !g.interactable) return false;
        var m = b.GetComponentInParent<RectMask2D>();
        if (!m) return true;
        var c = ArayuzDenetim.Ekran((RectTransform)b.transform).center;
        return ArayuzDenetim.Ekran((RectTransform)m.transform).Contains(c);
    }

    static string Yol(Transform t) { string s = ""; while (t) { s = t.GetSiblingIndex().ToString("D3") + "/" + s; t = t.parent; } return s; }

    /// <summary>Ekranin gorunen halinin ozeti: tiklama sonrasi degismediyse dugme tepkisizdir.</summary>
    string Imza()
    {
        unchecked
        {
            long h = 17;
            foreach (var g in FindObjectsByType<Graphic>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
            {
                if (g is TMPro.TextMeshProUGUI t) h = h * 31 + (t.text ?? "").GetHashCode() + ((Color32)t.color).GetHashCode();
                else if (g is Image i && i.sprite)
                {
                    h = h * 31 + i.sprite.name.GetHashCode() + ((Color32)i.color).GetHashCode();
                    // secim cercevesi yalniz yer degistirir
                    if (i.sprite.name == "secim") h = h * 31 + Mathf.RoundToInt(i.transform.position.x) * 7919 + Mathf.RoundToInt(i.transform.position.y);
                }
            }
            return $"{h}|{Defter.Count}|{DurumOzeti()}|{DunyaGorunum.dur}{DunyaGorunum.hiz}|{Kutu.Acik}|{SeferArayuz.I?.ekran?.GetType().Name}|{TusYakala.Bekliyor}|{(menu ? menu.TestDurum : "")}";
        }
    }

    /// <summary>Zaten secili olan sekme, kart ya da renk: tiklayinca degismemesi dogrudur.</summary>
    static bool SeciliMi(Button b)
    {
        var z = b.targetGraphic as Image;
        if (z && z.sprite && z.sprite.name.EndsWith("_secili")) return true;
        foreach (var i in b.GetComponentsInChildren<Image>())
            if (i.sprite && (i.sprite.name == "secim" || i.sprite.name == "halka" && (Vector4)i.color == (Vector4)UI.Altin)) return true;
        return false;
    }

    /// <summary>Motor durumunun ozeti: gorunuse yansimayan bir degisiklik de tepki sayilir.</summary>
    static string DurumOzeti()
    {
        var d = SeferMotoru.I?.d;
        if (d == null) return "";
        var g = SeferMotoru.I.OyuncuGrup;
        return $"{d.saat:0.0} {d.oyuncu.altin} {d.oyuncu.puan} {d.oyuncu.envanter.Count} {SeferMotoru.SayTum(g.askerler)} {g.durum} {g.erzak:0.0} {d.gorevler.Count} {SeferMotoru.I.karsilasma != null}";
    }

    IEnumerator DugmeTara(ArayuzSenaryo.S s)
    {
        yield return Ac(s);
        yield return Bekle(.25f);
        int n = Dugmeler().Count, ok = 0;
        for (int i = 0; i < n; i++)
        {
            if (i > 0) { yield return Ac(s); yield return Bekle(.18f); }
            var l = Dugmeler();
            if (i >= l.Count) break;
            var b = l[i];
            string ad = b.name + " @ " + (b.transform.parent ? b.transform.parent.name : "");
            string saf = b.name.Replace("dugme ", "");
            if (Atla.Contains(saf)) { ok++; continue; }
            var e = ArayuzDenetim.Ekran((RectTransform)b.transform).center;
            yield return FareGit(e);
            yield return FareGit(e);
            // imlecin altinda gercekten bu dugme mi var
            var ust = ArayuzDenetim.Ustteki(e);
            if (!ust || ust.GetComponentInParent<Button>() != b) { Kal($"{s.ad}: '{ad}' dugmesine ulasilamiyor, ustunde '{(ust ? ust.name : "hicbir sey")}' var"); continue; }
            bool secili = SeciliMi(b);
            foreach (var q in Defter) cagrilan.Add(q.Split(' ')[0] + (q.StartsWith("KarsilasmaSec") ? " " + q.Split(' ')[1] : ""));
            yield return Bekle(.14f);
            string once = Imza();
            yield return Tikla(e);
            yield return FareGit(new Vector2(4, 4));
            yield return Bekle(.2f);
            string sonra = Imza();
            if (once == sonra && !secili)
            {
                // yuklu makinede kare gecikebilir: olu saymadan once bir daha bak, sonra bir kez daha tikla
                yield return Bekle(.6f);
                sonra = Imza();
                if (once == sonra && b)
                {
                    yield return Tikla(e);
                    yield return FareGit(new Vector2(4, 4));
                    yield return Bekle(.8f);
                    sonra = Imza();
                    if (once != sonra) Debug.Log($"TEST NOT {s.ad}: '{ad}' ikinci tiklamada yanit verdi");
                }
            }
            if (once == sonra && !secili) { Kal($"{s.ad}: '{ad}' tepkisiz"); continue; }
            ok++;
            if (Kutu.Acik && !IkinciAtla.Contains(saf))
            {
                // karar penceresi: asil dugmeye de bas
                yield return Bekle(.2f);
                var k = Dugmeler().LastOrDefault(q => q.transform.root.name == "KutuTuval" && q.targetGraphic is Image im && im.sprite && im.sprite.name.StartsWith("dugme_ana"));
                if (!k) { Kal($"{s.ad}: '{ad}' penceresinde onay dugmesi yok"); continue; }
                
                once = Imza();
                string kad = k.name;
                yield return Tikla(ArayuzDenetim.Ekran((RectTransform)k.transform).center);
                yield return Bekle(.25f);
                if (Imza() == once) Kal($"{s.ad}: '{ad}' -> '{kad}' tepkisiz");
            }
            foreach (var q in Defter) cagrilan.Add(q.Split(' ')[0] + (q.StartsWith("KarsilasmaSec") ? " " + q.Split(' ')[1] : ""));
            if (SeferMotoru.I != null && SeferMotoru.I.d.oyuncu.altin < 0) Kal($"{s.ad}: '{ad}' sonrasi altin eksiye dustu");
            Kutu.HepsiniKapat();
        }
        Debug.Log($"TEST TIKLA {s.ad}: {ok}/{n} dugme calisiyor");
        if (ok == n) gecen++;
    }

    void Kapsam(bool hepsi)
    {
        if (motor == null) return;
        string[] gerek =
        {
            "AskerTopla", "AskerGelistir", "AskerBirak", "GarnizonaVer", "GarnizondanAl", "AskerSirala", "SatinAl", "Sat", "MalAl", "MalSat", "ErzakAl", "Kusan", "Cikar", "YerlesimdenCik", "Dinlen", "YapiKur", "KoyYagmala", "GorevAl", "GorevBirak",
            "TurnuvaGir", "SavasIlan", "BarisTeklif", "KusatmaBaslat", "KusatmaHucum", "KusatmaBirak", "KrallikKur", "BaskentYap", "YetenekArtir", "KarsilasmaSec Savas", "KarsilasmaSec Otomatik", "KarsilasmaSec GeriCekil", "KarsilasmaSec Kac", "KarsilasmaSec Konus",
            "GanimetAl", "YeniSefer", "KayitYaz", "KayitOku", "KayitSil", "SefereGir"
        };
        var yok = gerek.Where(g => !cagrilan.Contains(g)).ToList();
        Debug.Log($"TEST KAPSAM motor cagrisi {gerek.Length - yok.Count}/{gerek.Length}" + (yok.Count > 0 ? " eksik: " + string.Join(", ", yok) : ""));
        if (hepsi && yok.Count > 0) Kal("motora hic ulasmayan islemler: " + string.Join(", ", yok));
    }
}
