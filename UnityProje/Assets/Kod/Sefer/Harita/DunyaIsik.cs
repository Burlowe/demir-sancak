using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Gun dongusu ve hava: gunesin yonu/rengi, ortam isigi, pus, harita kenari, bulut golgesi, islaklik, kar ortusu, yagis.
/// Hava: 0 acik, 1 bulutlu, 2 yagmur, 3 sis, 4 kar. Gece de haritayi okutacak kadar aydinliktir (ay isigi).
/// </summary>
public sealed class DunyaIsik
{
    struct An
    {
        public float s, guc, pus, gece;
        public Color gun, ust, orta, alt, sis, kenar;
        public An(float saat, string g, float gu, string u, string o, string a, string si, float p, string k, float ge)
        {
            s = saat; guc = gu; pus = p; gece = ge;
            gun = R(g); ust = R(u); orta = R(o); alt = R(a); sis = R(si); kenar = R(k);
        }
        static Color R(string h) => SancakUret.Renk(h);
        public static An Kar(An a, An b, float t)
        {
            var r = a;
            r.guc = Mathf.Lerp(a.guc, b.guc, t); r.pus = Mathf.Lerp(a.pus, b.pus, t); r.gece = Mathf.Lerp(a.gece, b.gece, t);
            r.gun = Color.Lerp(a.gun, b.gun, t); r.ust = Color.Lerp(a.ust, b.ust, t); r.orta = Color.Lerp(a.orta, b.orta, t);
            r.alt = Color.Lerp(a.alt, b.alt, t); r.sis = Color.Lerp(a.sis, b.sis, t); r.kenar = Color.Lerp(a.kenar, b.kenar, t);
            return r;
        }
    }

    static readonly An[] gun = {
        new An(0,     "A9BEEA", 1.15f, "5E76B4", "4C5E90", "363F60", "4C5F8C", 1.0f, "4A5878", 1),
        new An(4.2f,  "A9BEEA", 1.10f, "5A6EA6", "4C5886", "363E5C", "56688F", 1.1f, "505E7E", 1),
        new An(5.6f,  "FFB27A", 1.0f, "7E8CB4", "8A7C8C", "4A4248", "C9A79C", 1.35f, "C4AC9E", .75f),
        new An(7.2f,  "FFD09A", 1.9f, "90AAD4", "A49C94", "5C5042", "DCCBB4", 1.15f, "E2D4BC", .10f),
        new An(10,    "FFEBCF", 2.35f, "9EBCE6", "A6AEA8", "64594A", "C8D8E4", .9f, "EADFC8", 0),
        new An(14,    "FFF0D8", 2.45f, "A0BEE8", "A8B0AA", "665A4A", "C6D8E6", .85f, "ECE1CB", 0),
        new An(17.2f, "FFD7A4", 2.35f, "9EB4DC", "B0A498", "665642", "E0CBAE", 1.05f, "E8D4B4", 0),
        new An(19.2f, "FFB684", 2.15f, "98A2CE", "A892A0", "62545A", "DDAF98", 1.3f, "DCB8A0", .40f),
        new An(20.6f, "B8A4D8", .95f, "5A6A9E", "54547E", "32344E", "7E7C9E", 1.3f, "7A7894", .95f),
        new An(22,    "A9BEEA", 1.15f, "5E76B4", "4C5E90", "363F60", "4C5F8C", 1.0f, "4A5878", 1),
        new An(24,    "A9BEEA", 1.15f, "5E76B4", "4C5E90", "363F60", "4C5F8C", 1.0f, "4A5878", 1) };

    readonly Light gunes;
    readonly Material yagis;
    readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    float kapali, yagmur, karY, sis, islak, karOrtu;
    Vector2 bulut;
    bool ilk = true;
    public float gece;                                                   // 0-1: pencereler, atesler
    public float Yagmur => yagmur;

    static readonly int SIS = Shader.PropertyToID("_DSD_SisRenk"), SISA = Shader.PropertyToID("_DSD_SisAyar"), KEN = Shader.PropertyToID("_DSD_KenarRenk"), BUL = Shader.PropertyToID("_DSD_Bulut"), GEC = Shader.PropertyToID("_DSD_Gece"), ODK = Shader.PropertyToID("_DSD_Odak"), KAR = Shader.PropertyToID("_DS_Kar"), KUT = Shader.PropertyToID("_Kutu"), GUC = Shader.PropertyToID("_Guc"), KARM = Shader.PropertyToID("_Kar"), RUZ = Shader.PropertyToID("_DS_Ruzgar");
    static readonly int[] YAGMUR_N = { 5000, 8000, 12000, 16000 }, KAR_N = { 5000, 9000, 14000, 20000 };
    readonly Material yagmurM, karM;

    // harita golge ayarini her kare degistirir; cikarken savas sahnelerinin degerleri geri konur
    readonly float golgeUzak = 130, bol2 = .25f;
    readonly Vector3 bol4 = new Vector3(.07f, .19f, .46f);
    readonly ColorAdjustments renk;
    readonly WhiteBalance beyaz;

    public DunyaIsik(Light g, Material yagisM)
    {
        gunes = g;
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p) (golgeUzak, bol4, bol2) = (p.shadowDistance, p.cascade4Split, p.cascade2Split);
        var hacim = Object.FindAnyObjectByType<Volume>();
        if (hacim) { hacim.profile.TryGet(out renk); hacim.profile.TryGet(out beyaz); }
        yagis = yagisM;
        yagmurM = new Material(yagis);
        karM = new Material(yagis);
        karM.SetFloat(KARM, 1);
    }

    public void Birak()
    {
        Object.Destroy(yagmurM);
        Object.Destroy(karM);
        Shader.SetGlobalFloat(KAR, Yilbasi.KarOrtu);
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p) (p.shadowDistance, p.cascade4Split, p.cascade2Split) = (golgeUzak, bol4, bol2);
    }

    static An Saat(float s)
    {
        for (int i = 1; i < gun.Length; i++)
            if (s <= gun[i].s) return An.Kar(gun[i - 1], gun[i], Mathf.SmoothStep(0, 1, (s - gun[i - 1].s) / (gun[i].s - gun[i - 1].s)));
        return gun[0];
    }

    public void Guncelle(float dt, float saat, int hava, DunyaKamera k, Camera kam, float golgeU)
    {
        if (hava == 0 && Yilbasi.Acik) hava = 4;                          // tema: varsayilan hava hafif kar
        bool hafif = Yilbasi.Acik && hava == 4;
        float a = ilk ? 1 : 1 - Mathf.Exp(-dt * .9f);
        ilk = false;
        kapali = Mathf.Lerp(kapali, hava == 0 ? 0 : hava == 1 ? .75f : hava == 2 ? 1 : hava == 3 ? .85f : hafif ? .38f : .85f, a);
        yagmur = Mathf.Lerp(yagmur, hava == 2 ? 1 : 0, a);
        karY = Mathf.Lerp(karY, hava == 4 ? (hafif ? .42f : 1) : 0, a);
        sis = Mathf.Lerp(sis, hava == 3 ? .36f : hava == 2 ? .12f : hava == 4 && !hafif ? .14f : 0, a);
        islak = Mathf.MoveTowards(islak, hava == 2 ? 1 : 0, (a >= 1 ? 1 : dt * (hava == 2 ? .35f : .07f)));
        karOrtu = Mathf.MoveTowards(karOrtu, hava == 4 && !hafif ? .62f : 0, a >= 1 ? 1 : dt * .05f);

        var z = Saat(Mathf.Repeat(saat, 24));
        gece = Mathf.Clamp01(z.gece + kapali * .12f * (yagmur > .5f ? 1 : 0));
        // gunes dogudan batiya; gece ay kuzeybatidan. gecisler ufukta (los) olur
        float g = Mathf.InverseLerp(4.9f, 20.1f, saat);
        bool gunduz = g > 0 && g < 1;
        float yuks = gunduz ? Mathf.Lerp(13, 52, Mathf.Pow(Mathf.Sin(g * Mathf.PI), .8f)) : 46;
        float az = gunduz ? Mathf.Lerp(88, 268, g) : 318;
        float sol = gunduz ? Mathf.Min(1, Mathf.Min(g, 1 - g) * 14) : Mathf.Clamp01(Mathf.Min(Mathf.Abs(saat - 20.1f), Mathf.Abs(saat - 4.9f)) * 1.6f);
        gunes.transform.rotation = Quaternion.Euler(yuks, az + 180, 0);
        var kap = Color.Lerp(z.gun, new Color(.80f, .86f, .95f), kapali * .7f);
        gunes.color = kap;
        gunes.intensity = z.guc * sol * Mathf.Lerp(1, hava == 4 ? .50f : .38f, kapali);
        gunes.shadowStrength = Mathf.Lerp(.94f, .55f, kapali);
        float ek = Mathf.Lerp(1, 1.28f, kapali) * 1.18f, kr = 1 + Mathf.Max(karOrtu, Yilbasi.KarOrtu) * .10f;
        var gri = new Color(.60f, .66f, .74f) * Mathf.Lerp(1, .42f, z.gece);
        RenderSettings.ambientSkyColor = Color.Lerp(z.ust, gri, kapali * .55f) * (ek * kr);
        RenderSettings.ambientEquatorColor = Color.Lerp(z.orta, gri * .92f, kapali * .55f) * (ek * kr);
        RenderSettings.ambientGroundColor = Color.Lerp(z.alt, gri * .5f, kapali * .4f) * (ek * kr);

        float u = k.uzak;
        var sc = Color.Lerp(z.sis, gri * 1.12f, kapali * .6f).linear;
        Shader.SetGlobalVector(SIS, new Vector4(sc.r, sc.g, sc.b, z.pus * Mathf.Lerp(.00042f, .0011f, kapali)));
        Shader.SetGlobalVector(SISA, new Vector4(u * .95f, sis, (1 - kapali) * .22f, 9));
        var kc = Color.Lerp(z.kenar, gri * 1.2f, kapali * .35f);
        if (Yilbasi.Acik) kc = Color.Lerp(kc, new Color(.90f, .93f, .97f) * Mathf.Lerp(1, .5f, z.gece), .5f);
        kc = kc.linear * 1.05f;
        Shader.SetGlobalVector(KEN, kc);
        kam.backgroundColor = kc.gamma * .92f;
        bulut += new Vector2(.0036f, .0017f) * (dt * (1 + yagmur));
        Shader.SetGlobalVector(BUL, new Vector4(bulut.x, bulut.y, Mathf.Lerp(.42f, .16f, kapali) * (1 - z.gece * .6f), .0021f));
        float tit = 1 + (Mathf.PerlinNoise(Time.time * 5, 0) - .5f) * .12f;
        Shader.SetGlobalVector(GEC, new Vector4(gece, tit, k.Oran, islak));
        Shader.SetGlobalVector(ODK, new Vector4(k.odak.x, k.odak.y, u, 0));
        Shader.SetGlobalFloat(KAR, Mathf.Max(karOrtu, Yilbasi.KarOrtu));
        Shader.SetGlobalVector(RUZ, new Vector4(.8f, .6f, 1 + yagmur * .5f, 1));
        // gece ve kapali havada renkler sakinlesir
        if (renk) renk.saturation.Override(Mathf.Lerp(Mathf.Lerp(0, -14, kapali), -34, z.gece));
        if (beyaz) beyaz.temperature.Override(Mathf.Lerp(Mathf.Lerp(4, -4, kapali), Mathf.Max(karOrtu, Yilbasi.KarOrtu) > .3f ? -10 : -24, z.gece));
        Golge(golgeU);
        Yagis(k);
    }

    /// <summary>Golge uzakligi ve kademeleri bakis uzakligina uyar: yakinda keskin, uzakta butun harita.</summary>
    static void Golge(float u)
    {
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p)
        {
            float s = Mathf.Clamp(u * 1.9f + 30, 60, 1400);
            p.shadowDistance = s;
            p.cascade4Split = new Vector3(.40f, .56f, .76f);
            p.cascade2Split = .55f;
        }
    }

    void Yagis(DunyaKamera k)
    {
        float r = Mathf.Clamp(k.uzak * .66f, 16, 560);
        mpb.SetVector(KUT, new Vector4(k.odak.x, r * .40f, k.odak.y, r));
        int g = Mathf.Clamp(Ayarlar.grafik, 0, 3);
        if (yagmur > .02f) { yagmurM.SetFloat(GUC, yagmur); Ciz(yagmurM, YAGMUR_N[g]); }
        if (karY > .02f) { karM.SetFloat(GUC, karY); Ciz(karM, KAR_N[g]); }
    }

    void Ciz(Material m, int n)
    {
        var rp = new RenderParams(m) { matProps = mpb, worldBounds = DunyaCizim.Dunya, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        Graphics.RenderPrimitives(rp, MeshTopology.Triangles, n * 6);
    }
}
