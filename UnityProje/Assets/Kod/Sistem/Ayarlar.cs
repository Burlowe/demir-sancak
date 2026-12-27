using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Kalici ses, grafik ve kontrol ayarlari. Grafik: 4 hazir duzey + tek tek ayarlar; ilk acilista donanima gore secilir.</summary>
public static class Ayarlar
{
    // ------------------------------------------------------------ ses ve kontrol
    public static float sesGenel = .8f, sesMuzik = .5f, sesEfekt = .9f, fare = 1f;
    public static bool tersY, vsync = true, tamEkran = true, savunYardim = true, sarsinti = true;
    /// <summary>Otomatik test: ayarlar okunmaz, yazilmaz.</summary>
    public static bool testte;

    // ------------------------------------------------------------ grafik
    /// <summary>Hazir duzey (GrafikAd sirasi). Atanip Uygula() cagrilinca tek tek ayarlar bu duzeye gelir; tek ayar degisirse 4 (Özel) olur.</summary>
    public static int grafik = 2;
    public static int golge = 2, cim = 2, efekt = 2, ao = 1, kenar = 3, model = 2;
    /// <summary>Ic cozunurluk orani (.5-1). 1'in altinda yukseltici devreye girer.</summary>
    public static float goruntuOlcek = 1;
    public static int yukseltici = 2;

    public static readonly string[] GrafikAd = { "Düşük", "Orta", "Yüksek", "Çok Yüksek" };
    public static readonly string[] GolgeAd = { "Kapalı", "Düşük", "Orta", "Yüksek", "Çok Yüksek" };
    public static readonly string[] CimAd = { "Kapalı", "Seyrek", "Yoğun", "Çok yoğun" };
    public static readonly string[] EfektAd = { "Az", "Orta", "Tam" };
    public static readonly string[] AoAd = { "Kapalı", "Açık", "Yüksek" };
    public static readonly string[] KenarAd = { "Kapalı", "SMAA", "TAA", "MSAA 2x", "MSAA 4x" };
    public static readonly string[] ModelAd = { "Düşük", "Orta", "Yüksek", "Çok Yüksek" };
    public static readonly string[] YukselticiAd = { "Basit", "FSR 1.0", "STP (zamansal)" };
    static readonly string[] yukselticiKimlik = { "unity.bilinear", "amd.fsr1", "unity.stp" };

    // hazir duzeyler: golge, cim, efekt, ao, kenar, model
    static readonly int[][] hazir =
    {
        new[] { 1, 0, 0, 0, 1, 0 },
        new[] { 2, 1, 1, 1, 1, 1 },
        new[] { 3, 2, 2, 1, 3, 2 },
        new[] { 4, 3, 2, 2, 4, 3 },
    };
    static int sonHazir = -1;
    static bool okundu;

    // ------------------------------------------------------------ tureyen degerler
    public static float LodK => new[] { .6f, .82f, 1f, 1.35f }[model];
    public static float OtYogun => new[] { 0f, .55f, .92f, 1.05f }[cim];
    public static float OtUzak => new[] { 0f, 48f, 84f, 112f }[cim];
    public static float GolgeUzak => new[] { 0f, 48f, 75f, 105f, 150f }[golge];
    public static int Msaa => kenar == 3 ? 2 : kenar == 4 ? 4 : 1;

    // ------------------------------------------------------------ kayit
    public static void Oku()
    {
        if (okundu) return;
        okundu = true;
        if (testte) return;
        sesGenel = PlayerPrefs.GetFloat("sg", .8f);
        sesMuzik = PlayerPrefs.GetFloat("sm", .5f);
        sesEfekt = PlayerPrefs.GetFloat("se", .9f);
        fare = PlayerPrefs.GetFloat("fare", 1);
        tersY = PlayerPrefs.GetInt("tersY", 0) == 1;
        vsync = PlayerPrefs.GetInt("vsync", 1) == 1;
        tamEkran = PlayerPrefs.GetInt("tam", 1) == 1;
        savunYardim = PlayerPrefs.GetInt("yardim", 1) == 1;
        sarsinti = PlayerPrefs.GetInt("sars", 1) == 1;
        if (!PlayerPrefs.HasKey("g2_duzey"))
        {
            OtoSec();
            Yaz();
            return;
        }
        grafik = PlayerPrefs.GetInt("g2_duzey", 2);
        if (grafik < 4) Hazir(grafik);
        golge = PlayerPrefs.GetInt("g2_golge", golge);
        cim = PlayerPrefs.GetInt("g2_cim", cim);
        efekt = PlayerPrefs.GetInt("g2_efekt", efekt);
        ao = PlayerPrefs.GetInt("g2_ao", ao);
        kenar = PlayerPrefs.GetInt("g2_kenar", kenar);
        model = PlayerPrefs.GetInt("g2_model", model);
        goruntuOlcek = PlayerPrefs.GetFloat("olcek", goruntuOlcek);
        yukseltici = PlayerPrefs.GetInt("g2_yukseltici", yukseltici);
        sonHazir = grafik;
    }

    public static void Yaz()
    {
        if (testte) return;
        PlayerPrefs.SetFloat("sg", sesGenel);
        PlayerPrefs.SetFloat("sm", sesMuzik);
        PlayerPrefs.SetFloat("se", sesEfekt);
        PlayerPrefs.SetFloat("fare", fare);
        PlayerPrefs.SetInt("tersY", tersY ? 1 : 0);
        PlayerPrefs.SetInt("vsync", vsync ? 1 : 0);
        PlayerPrefs.SetInt("tam", tamEkran ? 1 : 0);
        PlayerPrefs.SetInt("yardim", savunYardim ? 1 : 0);
        PlayerPrefs.SetInt("sars", sarsinti ? 1 : 0);
        PlayerPrefs.SetInt("g2_duzey", grafik);
        PlayerPrefs.SetInt("g2_golge", golge);
        PlayerPrefs.SetInt("g2_cim", cim);
        PlayerPrefs.SetInt("g2_efekt", efekt);
        PlayerPrefs.SetInt("g2_ao", ao);
        PlayerPrefs.SetInt("g2_kenar", kenar);
        PlayerPrefs.SetInt("g2_model", model);
        PlayerPrefs.SetInt("g2_yukseltici", yukseltici);
        PlayerPrefs.SetFloat("olcek", goruntuOlcek);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------ duzey secimi
    /// <summary>Hazir duzeyin tek tek ayarlarini yukler (cozunurluk olcegi haric: onu oyuncu ya da OtoSec belirler).</summary>
    public static void Hazir(int d)
    {
        d = Mathf.Clamp(d, 0, hazir.Length - 1);
        var h = hazir[d];
        golge = h[0];
        cim = h[1];
        efekt = h[2];
        ao = h[3];
        kenar = h[4];
        model = h[5];
        grafik = sonHazir = d;
    }

    /// <summary>Tek bir ayar degisince arayuz bunu cagirir: duzey "Özel" sayilir.</summary>
    public static void OzelYap() => grafik = sonHazir = 4;

    public static string DuzeyAdi => grafik < 4 ? GrafikAd[grafik] : "Özel";

    /// <summary>Ilk acilis: ekran karti belleği, adi ve cozunurluge gore duzey ve olcek onerir.</summary>
    public static void OtoSec()
    {
        int vram = SystemInfo.graphicsMemorySize, puan = vram >= 11500 ? 3 : vram >= 7500 ? 2 : vram >= 3800 ? 1 : 0;
        string ad = SystemInfo.graphicsDeviceName.ToLowerInvariant();
        bool tumlesik = ad.Contains("intel") && !ad.Contains("arc") || ad.Contains("radeon(tm) graphics") || ad.Contains("vega") && vram < 3000;
        if (tumlesik) puan = 0;
        bool ust = false;
        foreach (var a in new[] { "rtx 4080", "rtx 4090", "rtx 5080", "rtx 5090", "rtx 5070 ti", "rx 7900", "rx 9070" }) ust |= ad.Contains(a);
        if (ust) puan = 3;
        var e = Screen.currentResolution;
        float yuk = e.width * (float)e.height / (2560f * 1440f);
        int d = puan;
        goruntuOlcek = 1;
        if (yuk > 1.6f)
        {
            // 4K: ust kartlar dogal cozunurlukte Yüksek; digerleri STP ile
            if (puan == 3) d = 2;
            if (!ust) goruntuOlcek = puan >= 3 ? .77f : puan == 2 ? .67f : .5f;
            if (puan == 2) d = 1;
        }
        if (d == 0) goruntuOlcek = Mathf.Min(goruntuOlcek, .75f);
        Hazir(d);
        yukseltici = tumlesik ? 1 : 2;
        Debug.Log($"AYAR oto: {SystemInfo.graphicsDeviceName} {vram} MB {e.width}x{e.height} -> {GrafikAd[d]}, olcek {goruntuOlcek:F2}");
    }

    // ------------------------------------------------------------ uygulama
    public static void Uygula(bool ekran = false)
    {
        if (grafik != sonHazir && grafik < 4) Hazir(grafik);
        AudioListener.volume = sesGenel;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) BoruHatti(u);
        QualitySettings.vSyncCount = vsync && !testte ? 1 : 0;
        Application.targetFrameRate = -1;
        QualitySettings.globalTextureMipmapLimit = model == 0 ? 1 : 0;
        Ragdoll.Sinir = new[] { 10, 18, 28, 40 }[model];
        if (Ortam.saat < 0) Shader.SetGlobalVector("_DS_Ruzgar", new Vector4(.8f, .6f, 1, 1));
        KameraAyarla(KameraTakip.I ? KameraTakip.I.kam : null);
        if (ekran && !testte && !Application.isEditor) EkranKur();
    }

    static void BoruHatti(UniversalRenderPipelineAsset u)
    {
        u.supportsMainLightShadows_Ayarla(golge > 0);
        u.shadowDistance = Mathf.Max(10, GolgeUzak);
        u.shadowCascadeCount = golge <= 1 ? 2 : golge == 2 ? 3 : 4;
        u.cascade2Split = .22f;
        u.cascade3Split = new Vector2(.11f, .36f);
        u.cascade4Split = golge >= 4 ? new Vector3(.055f, .16f, .42f) : new Vector3(.075f, .20f, .48f);
        u.cascadeBorder = .12f;
        u.mainLightShadowmapResolution = new[] { 512, 1024, 2048, 4096, 4096 }[golge];
        u.shadowDepthBias = 1.0f;
        u.shadowNormalBias = .6f;
        u.msaaSampleCount = goruntuOlcek < .96f && yukseltici == 2 || kenar == 2 ? 1 : Msaa;
        u.renderScale = goruntuOlcek > .96f ? 1 : goruntuOlcek;
        YukselticiKur();
        AoKur(u);
    }

    static void EkranKur()
    {
        var r = Screen.currentResolution;
        if (tamEkran) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(Mathf.Min(1600, r.width * 3 / 4), Mathf.Min(900, r.height * 3 / 4), FullScreenMode.Windowed);
    }

    /// <summary>Kenar yumusatma turunu kameraya yazar (kamera sahneyle birlikte kurulur).</summary>
    public static void KameraAyarla(Camera c)
    {
        if (!c || !c.TryGetComponent<UniversalAdditionalCameraData>(out var k)) return;
        bool stp = goruntuOlcek < .96f && yukseltici == 2;
        k.antialiasing = kenar == 2 || stp ? AntialiasingMode.TemporalAntiAliasing : kenar == 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
        k.antialiasingQuality = AntialiasingQuality.High;
    }

    // ---- URP'nin disariya acmadigi uc ayar (surum degisirse sessizce atlanir)
    const BindingFlags GIZLI = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static void YukselticiKur()
    {
        var y = typeof(UniversalRenderPipeline).GetField("upscaling", GIZLI)?.GetValue(null);
        y?.GetType().GetMethod("SetActiveUpscaler", new[] { typeof(string) })?.Invoke(y, new object[] { yukselticiKimlik[Mathf.Clamp(yukseltici, 0, 2)] });
    }

    static void supportsMainLightShadows_Ayarla(this UniversalRenderPipelineAsset u, bool acik)
    {
        typeof(UniversalRenderPipelineAsset).GetField("m_MainLightShadowsSupported", GIZLI)?.SetValue(u, acik);
    }

    static void AoKur(UniversalRenderPipelineAsset u)
    {
        foreach (var r in u.rendererDataList)
        {
            if (!r) continue;
            foreach (var f in r.rendererFeatures)
            {
                if (!f || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                f.SetActive(ao > 0);
                var s = f.GetType().GetField("m_Settings", GIZLI)?.GetValue(f);
                if (s == null) continue;
                void Yaz(string ad, object d) => s.GetType().GetField(ad, GIZLI)?.SetValue(s, d);
                Yaz("Downsample", ao < 2);
                var ornek = s.GetType().GetField("Samples", GIZLI);
                if (ornek != null) ornek.SetValue(s, Enum.ToObject(ornek.FieldType, ao < 2 ? 1 : 0));
            }
        }
    }
}
