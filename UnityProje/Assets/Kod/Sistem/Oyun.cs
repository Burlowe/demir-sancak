using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Uygulama akisi: menu ve savas sahnelerini acar, kamera ve yoneticileri kurar.</summary>
public static class Oyun
{
    public static bool hazirligaDon; static bool kuruldu;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Ilk() { if (kuruldu) return; kuruldu = true; OtoTest.Oku(); Ayarlar.Oku(); Application.runInBackground = true; SceneManager.sceneLoaded += Yuklendi; }
    static void Yuklendi(Scene s, LoadSceneMode m)
    {
        Ses.Kur(); Ayarlar.Uygula(); Time.timeScale = 1; AudioListener.pause = false; var h = Object.FindAnyObjectByType<HaritaBilgi>(); if (!h) { if (s.name == "Dunya" && KrallikSinematik.haritaYer >= 0) new GameObject("KrallikHarita").AddComponent<KrallikHarita>(); return; } var g = new GameObject("Kamera"); g.tag = "MainCamera"; var c = g.AddComponent<Camera>(); c.nearClipPlane = .08f; c.farClipPlane = 1800; g.AddComponent<AudioListener>(); var u = g.AddComponent<UniversalAdditionalCameraData>(); u.renderPostProcessing = true; u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; u.renderShadows = true; var kt = g.AddComponent<KameraTakip>(); var bc = new GameObject("Bitkiler").AddComponent<BitkiCizici>(); bc.Kur(h); Yansima(h); Yilbasi.SahneSusle(h); if (s.name == "Menu") { kt.sabit = h.tanitimKamera; new GameObject("Menu").AddComponent<MenuEkran>().Kur(h); return; }
        if (KrallikSinematik.bekliyor) { new GameObject("Sinematik").AddComponent<KrallikSinematik>().Kur(h); return; }
        var sv = new GameObject("Savas").AddComponent<Savas>(); sv.Kur(h, MacAyar.I); var a = new GameObject("Arayuz").AddComponent<SavasArayuz>(); a.Kur(sv); OyuncuKontrol.Imlec(true); Ses.Muzik(sv.KusatmaMi ? "muzik_kusatma" : sv.KarTopuMu ? "muzik_kartopu" : "muzik_savas", .55f); Ses.Ortam(h.ortamSes, .5f); OtoTest.SavasBasladi(sv);
    }
    static void Yansima(HaritaBilgi h) { var p = new GameObject("Yansima").AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.ViaScripting; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce; p.size = Vector3.one * 1500; p.resolution = 128; p.cullingMask = 0; p.clearFlags = ReflectionProbeClearFlags.Skybox; p.importance = 1; p.intensity = .9f; p.transform.position = h.merkez + Vector3.up * 5; p.RenderProbe(); DynamicGI.UpdateEnvironment(); }
    public static void SavasAc()
    {
        KarakterKur.Bosalt();
        Time.timeScale = 1;
        var a = MacAyar.I;
        string s = a.sefer != null ? a.sefer.sahne : a.mod == Mod.Duello ? "Talim" : a.mod == Mod.Kusatma && !a.harita.StartsWith("Kale") ? "Kale" : a.harita;
        if (OtoTest.Acik) SceneManager.LoadScene(s);
        else YuklemeEkrani.Ac(s, a.sefer != null ? a.sefer.baslik : MenuEkran.YerAd(a.mod, s));
    }
    public static void YenidenBasla() { AudioListener.pause = false; Time.timeScale = 1; SavasAc(); } public static void Menu(bool hazirlik = false) { hazirligaDon = hazirlik; AudioListener.pause = false; Time.timeScale = 1; KarakterKur.Bosalt(); MacAyar.I.sefer = null; OyuncuKontrol.Imlec(false); SceneManager.LoadScene("Menu"); }
    /// <summary>Adi verilen sahneyi yukleme ekraniyla (baslik bossa dogrudan) acar.</summary>
    public static void SahneAc(string sahne, string baslik) { AudioListener.pause = false; Time.timeScale = 1; KarakterKur.Bosalt(); if (OtoTest.Acik || baslik == "") SceneManager.LoadScene(sahne); else YuklemeEkrani.Ac(sahne, baslik); }
    /// <summary>Sefer haritasina gecer (SeferMotoru.I hazir olmali).</summary>
    public static void Dunya() { MacAyar.I.sefer = null; AudioListener.pause = false; Time.timeScale = 1; KarakterKur.Bosalt(); OyuncuKontrol.Imlec(false); if (OtoTest.Acik) SceneManager.LoadScene("Dunya"); else YuklemeEkrani.Ac("Dunya", "Sefer"); }
}
