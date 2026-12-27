using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Komut satiri testleri: -ototest &lt;ad&gt; [-asker n] [-sure s] [-tohum t] [-tekrar n] [-kare klasor]. Savasi yapay zeka oynar, sonuc gunluge
/// "TEST ..." satirlariyla yazilir. Adlar: meydan, gecit, kusatma, kusatma_savun, duello, kartopu, denge, birim, mekanik, girdi, sefer_*, menu, *_saf.
/// Parcalar: Birim (V1 mekanikleri), Mekanik (V2 kurallari), Girdi (sanal klavye/fare), Sefer (harita koprusu), Kosu (savas kosusu ve olcum).
/// </summary>
public partial class OtoTest : MonoBehaviour
{
    public static bool Acik;
    public static bool Ayrintili = true;
    public static string ad = "", klasor = "";
    public static float sure = 60, hiz = 1;
    public static bool cik = true;

    static readonly Dictionary<string, string> p = new Dictionary<string, string>();
    static OtoTest i;
    static int hata;

    int gecen, toplam;

    // ---------------------------------------------------------------- bayraklar
    public static bool P(string k, out string v) => p.TryGetValue(k, out v);
    static bool Var_(string k) => p.ContainsKey(k);
    static int Tam(string k, int y) => p.TryGetValue(k, out var s) ? int.Parse(s) : y;
    static float Ondalik(string k, float y) => p.TryGetValue(k, out var s) ? float.Parse(s, CultureInfo.InvariantCulture) : y;

    static void BayraklariOku()
    {
        var a = Environment.GetCommandLineArgs();
        for (int k = 0; k + 1 < a.Length; k++)
        {
            bool sayi = a[k + 1].StartsWith("-") && !float.TryParse(a[k + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out _);
            if (a[k].StartsWith("-") && !sayi) p[a[k].Substring(1)] = a[k + 1];
        }
    }

    public static void Oku()
    {
        BayraklariOku();
        if (!p.TryGetValue("ototest", out ad)) return;
        Acik = true;
        Ayarlar.testte = true;
        sure = Ondalik("sure", 60);
        hiz = Ondalik("hiz", 1);
        p.TryGetValue("kare", out klasor);
        klasor ??= "";
        Ayarlar.grafik = Tam("grafik", Ayarlar.grafik);
        Application.logMessageReceived += HataSay;
        if (Var_("tohum")) UnityEngine.Random.InitState(Tam("tohum", 0));
        AyarKur();
    }

    static void HataSay(string m, string st, LogType t)
    {
        if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
        hata++;
        if (hata < 12) Debug.Log("TEST HATA " + m + " @ " + st.Split('\n').FirstOrDefault());
    }

    static void AyarKur()
    {
        var A = MacAyar.I;
        if (ad.StartsWith("kusatma"))
        {
            A.mod = Mod.Kusatma;
            A.oyuncuSaldiran = !ad.Contains("savun");
        }
        else if (ad.StartsWith("duello")) A.mod = Mod.Duello;
        else if (ad.StartsWith("kartopu")) A.mod = Mod.KarTopu;
        else A.mod = Mod.Meydan;
        if (ad.Contains("gecit")) A.harita = "Gecit";
        if (P("harita", out var h)) A.harita = h;
        A.kr[0] = Tam("k0", A.kr[0]);
        A.kr[1] = Tam("k1", A.kr[1]);
        A.donanim = DonanimSecimi.Varsayilan(Mathf.Min(2, A.kr[0]));
        A.rakipSilah = A.kr[1] == 0 ? "kilic_a" : A.kr[1] == 2 ? "balta_c" : "kilic_b";
        A.rakipKalkan = A.kr[1] == 0 ? "kalkan_a" : A.kr[1] == 2 ? "kalkan_c" : "kalkan_b";
        A.zorluk = Tam("zorluk", A.zorluk);
        A.karTopuSayi = Tam("asker", 20);
        OrduDoldur(A);
        if (P("binek", out var s)) A.donanim.binek = s;
        if (P("silah", out s)) A.donanim.silahlar = s.Split(',');
        if (P("rakip", out s)) A.rakipSilah = s;
        if (ad.StartsWith("sefer")) A.sefer = SeferGirdisi(ad);
        if (Gercek) A.sefer = GercekGirdi();
    }

    /// <summary>-ordu0 "12,10,8,10,6,4" kesin sayi; -sinif0 2 -butce 2000 tek sinif, esit bedel; yoksa -asker sayisina gore dengeli ordu.</summary>
    static void OrduDoldur(MacAyar A)
    {
        int n = Tam("asker", 50);
        for (int t = 0; t < 2; t++)
        {
            if (P("ordu" + t, out var s))
            {
                A.ordu[t] = s.Split(',').Select(int.Parse).ToArray();
                continue;
            }
            if (Var_("sinif" + t))
            {
                int c = Tam("sinif" + t, 0);
                A.ordu[t] = new int[6];
                A.ordu[t][c] = Mathf.Max(1, Mathf.RoundToInt(Ondalik("butce" + t, Ondalik("butce", 2000)) / Tanimlar.Birim(A.kr[t], (Sinif)c).fiyat));
                continue;
            }
            bool savunan = A.mod == Mod.Kusatma && (t == 0) != A.oyuncuSaldiran;
            float hedef = n * (savunan ? .62f : 1) * Ondalik("oran" + t, 1);
            for (int b = 800; b < 26000; b += 50)
            {
                A.ordu[t] = MacAyar.Doldur(A.kr[t], b, Tam("tarz" + t, 0));
                if (A.Toplam(t) >= hedef) break;
            }
        }
    }

    // ---------------------------------------------------------------- akis
    static void Var()
    {
        if (i) return;
        var g = new GameObject("OtoTest");
        DontDestroyOnLoad(g);
        i = g.AddComponent<OtoTest>();
    }

    public static void MenuAcildi(MenuEkran m)
    {
        if (!Acik) return;
        Var();
        if (ad == "menu") i.StartCoroutine(i.MenuTest(m));
        else Oyun.SavasAc();
    }

    public static void SavasBasladi(Savas s)
    {
        if (!Acik) return;
        Var();
        i.StopAllCoroutines();
        i.StartCoroutine(i.SavasTest(s));
    }

    IEnumerator SavasTest(Savas s)
    {
        if (ad.Contains("girdi")) return Girdi(s);
        if (ad.Contains("saf")) return Saf(s);
        if (ad.Contains("birim")) return Birim(s);
        if (ad.Contains("mekanik")) return Mekanik(s);
        return Kosu(s);
    }

    /// <summary>Tek denetim: gecti/kaldi satiri yazar.</summary>
    void T(string a, bool d, string e = "")
    {
        toplam++;
        if (d) gecen++;
        Debug.Log($"TEST {(d ? "GECTI" : "KALDI")} {a} {e}");
    }

    static IEnumerator B(float sn)
    {
        for (float t = 0; t < sn; t += Time.deltaTime) yield return null;
    }

    void Ozetle(string baslik)
    {
        Debug.Log($"TEST {baslik} {gecen}/{toplam} hata {hata}");
        Bitir(gecen == toplam && hata == 0 ? 0 : 3);
    }

    // ---------------------------------------------------------------- menu goruntuleri
    IEnumerator MenuTest(MenuEkran m)
    {
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Kare("menu_ana");
        m.HazirlikAc(Mod.Meydan);
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Kare("menu_savas");
        foreach (var (sekme, dosya) in new[] { ("Ordum", "menu_ordu"), ("Donanım", "menu_donanim"), ("Rakip", "menu_rakip") })
        {
            m.SekmeAc(sekme);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Kare(dosya);
        }
        var cv = FindAnyObjectByType<Canvas>().transform;
        var a1 = AyarPanel.Ayar(cv, () => { });
        yield return new WaitForSecondsRealtime(.5f);
        yield return Kare("menu_ayar");
        Destroy(a1);
        AyarPanel.Kontrol(cv, () => { });
        yield return new WaitForSecondsRealtime(.5f);
        yield return Kare("menu_kontrol");
        Bitir(0);
    }

    // ---------------------------------------------------------------- sunum: iki ordu karsi karsiya, sabit kareler
    IEnumerator Saf(Savas s)
    {
        yield return new WaitForSecondsRealtime(1);
        s.kontrol.otomatik = true;
        if (P("basla", out var bs))
        {
            s.Basla();
            s.ordular[0].yz = s.KusatmaMi || s.DuelloMu || s.KarTopuMu ? null : new KomutanYZ(s.ordular[0]);
            float bt = float.Parse(bs, CultureInfo.InvariantCulture);
            Time.timeScale = 3;
            while (s.sure < bt && s.asama == Savas.Asama.Savas) yield return null;
            Time.timeScale = 1;
        }
        if (Var_("hudsuz")) s.arayuz.GetComponentInChildren<Canvas>().enabled = false;
        for (int k = 0; k < 30; k++) yield return null;
        if (P("kam", out var v))
        {
            var f = v.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            int n = 0;
            for (int q = 0; q + 5 < f.Length; q += 6)
            {
                var kt = KameraTakip.I;
                kt.sinema = 9;
                kt.sinePos = new Vector3(f[q], f[q + 1], f[q + 2]);
                kt.sineRot = Quaternion.LookRotation(new Vector3(f[q + 3], f[q + 4], f[q + 5]) - kt.sinePos);
                for (int k = 0; k < 25; k++) yield return null;
                yield return Kare($"{ad}_{n++}");
            }
        }
        Bitir(0);
    }

    IEnumerator Kare(string a)
    {
        if (klasor == "" || Application.isBatchMode) yield break;
        Directory.CreateDirectory(klasor);
        string y = Path.Combine(klasor, a + ".png");
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        if (!t) yield break;
        File.WriteAllBytes(y, t.EncodeToPNG());
        Destroy(t);
        Debug.Log("TEST kare " + a);
    }

    static void Bitir(int kod)
    {
        Debug.Log("TEST bitti kod " + kod);
        Time.timeScale = 1;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(kod);
#else
        Application.Quit(kod);
#endif
    }
}
