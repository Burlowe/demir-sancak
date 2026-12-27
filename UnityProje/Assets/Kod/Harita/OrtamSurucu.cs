using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Ortam'in sahnedeki eli: durumu isiga, goge, sise, renk duzeltmeye ve yagisa uygular; gecisleri yurutur.</summary>
public class OrtamSurucu : MonoBehaviour
{
    public HaritaBilgi harita;

    OrtamDurum bas, son, su;
    float gecT, gecSure;
    bool kuruldu, tema;
    Light isik;
    Material gok, yagmurMat, karMat, sicramaMat, huzmeMat;
    GraphicsBuffer huzmeYer;
    Bulutlar bulutlar;
    ReflectionProbe yansima;
    Bloom isilti;
    ColorAdjustments renk;
    WhiteBalance beyaz;
    VolumeProfile profil;

    static readonly int pRuzgar = Shader.PropertyToID("_DS_Ruzgar"), pKar = Shader.PropertyToID("_DS_Kar"), pIslak = Shader.PropertyToID("_DS_Islak"), pYagmur = Shader.PropertyToID("_DS_Yagmur"), pGece = Shader.PropertyToID("_DS_Gece");
    static readonly int pSis = Shader.PropertyToID("_DS_Sis"), pUfuk = Shader.PropertyToID("_DS_UfukRenk"), pUfukG = Shader.PropertyToID("_DS_UfukGunes"), pYon = Shader.PropertyToID("_DS_GunesYon"), pBulutG = Shader.PropertyToID("_DS_BulutGolge");

    public static OrtamSurucu Yarat(HaritaBilgi h)
    {
        var o = new GameObject("Ortam").AddComponent<OrtamSurucu>();
        o.harita = h;
        o.Baglan();
        return o;
    }

    void Baglan()
    {
        var s = harita.set;
        isik = RenderSettings.sun;
        if (!isik)
        {
            isik = new GameObject("Gunes").AddComponent<Light>();
            isik.type = LightType.Directional;
            RenderSettings.sun = isik;
        }
        isik.shadows = LightShadows.Soft;
        gok = new Material(s.gok);
        gok.SetTexture("_Gurultu", s.gurultu2);
        RenderSettings.skybox = gok;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        yagmurMat = new Material(s.yagmur);
        karMat = new Material(s.karYagisi);
        sicramaMat = new Material(s.sicrama);
        bulutlar = new Bulutlar(s);
        HuzmeKur();
        var v = FindAnyObjectByType<Volume>();
        if (!v) return;
        profil = v.profile;     // calisma kopyasi: varlik degismez
        profil.TryGet(out isilti);
        profil.TryGet(out renk);
        profil.TryGet(out beyaz);
    }

    void OnDestroy()
    {
        bulutlar?.Birak();
        Destroy(gok);
        Destroy(yagmurMat);
        Destroy(karMat);
        Destroy(sicramaMat);
        Destroy(huzmeMat);
        huzmeYer?.Release();
        // Bu sahneye ozel genel degerler sonraki sahneye (sefer haritasi) tasinmasin
        Shader.SetGlobalVector(pSis, Vector4.zero);
        Shader.SetGlobalVector(pBulutG, Vector4.zero);
        Shader.SetGlobalFloat(pIslak, 0);
        Shader.SetGlobalFloat(pYagmur, 0);
        Shader.SetGlobalFloat(pGece, 0);
        Shader.SetGlobalFloat(pKar, Yilbasi.KarOrtu);
        Ortam.karanlik = 0;
        Ortam.yagis = 0;
        Ortam.soguk = false;
    }

    public void Gec(in OrtamDurum yeni, float sure)
    {
        tema = Yilbasi.Acik;
        if (!kuruldu || sure <= 0)
        {
            su = bas = son = yeni;
            gecSure = 0;
            Isle();
            bulutlar.Pisir(su, true);
            GokBagla();
            YansimaTazele();
            kuruldu = true;
            return;
        }
        bas = su;
        son = yeni;
        gecT = 0;
        gecSure = sure;
    }

    void LateUpdate()
    {
        if (!kuruldu) return;
        if (tema != Yilbasi.Acik) Ortam.Gecis(Ortam.hava, Ortam.saat, 2.5f);
        if (gecSure > 0)
        {
            gecT += Time.deltaTime / gecSure;
            su = OrtamDurum.Karistir(bas, son, Mathf.SmoothStep(0, 1, gecT));
            Isle();
            bulutlar.Pisir(su, false);
            GokBagla();
            if (gecT >= 1)
            {
                gecSure = 0;
                YansimaTazele();
            }
        }
        else if (bulutlar.Suruyor)
        {
            bulutlar.Ilerle();
            GokBagla();
        }
        var kayma = new Vector2(su.ruzgar * Time.time * .0011f, Time.time * .0007f);
        Shader.SetGlobalVector(pBulutG, new Vector4(su.bulutGolge, .0036f, kayma.x, kayma.y));
        YagisCiz();
        HuzmeCiz();
    }

    void HuzmeKur()
    {
        var y = harita.huzmeler;
        if (y == null || y.Length == 0 || !harita.set.huzme || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        huzmeYer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, y.Length, 16);
        huzmeYer.SetData(y);
        huzmeMat = new Material(harita.set.huzme);
        huzmeMat.SetBuffer("_Ornek", huzmeYer);
    }

    /// <summary>Alcak gunes + hafif pus varken agaclar arasinda isik huzmeleri (tek cizim).</summary>
    void HuzmeCiz()
    {
        if (!huzmeMat || Ayarlar.efekt == 0) return;
        float g = .07f * (1 - su.tavan) * (1 - su.gece) * Mathf.Clamp01(1.35f - su.gunesYon.y) * Mathf.Clamp01(su.isikGuc / 2);
        if (g < .01f) return;
        huzmeMat.SetFloat("_Guc", g);
        var r = new RenderParams(huzmeMat) { worldBounds = new Bounds(harita.merkez, Vector3.one * 600), shadowCastingMode = ShadowCastingMode.Off };
        Graphics.RenderMeshPrimitives(r, harita.set.kartMesh, 0, harita.huzmeler.Length);
    }

    void Isle()
    {
        Ortam.durum = su;
        Ortam.karanlik = Mathf.Clamp01(Mathf.Max(su.gece, 1 - su.isikGuc / 1.15f) * (1 - Mathf.Clamp01((su.isikGuc - 1.3f) * 2)));
        Ortam.yagis = Mathf.Max(su.yagmur, su.karYagisi);
        Ortam.yagisKar = su.karYagisi > su.yagmur;
        Ortam.soguk = su.kar > .35f;
        isik.transform.rotation = Quaternion.LookRotation(-su.isikYon);
        isik.color = su.isik;
        isik.intensity = su.isikGuc;
        isik.shadowStrength = su.golgeGuc;
        RenderSettings.ambientSkyColor = su.ortamUst.gamma;
        RenderSettings.ambientEquatorColor = su.ortamYan.gamma;
        RenderSettings.ambientGroundColor = su.ortamAlt.gamma;
        // Kendi golgelendiricilerimiz _DS_Sis'i, digerleri (karakter, parcacik) URP sisini okur: ikisi yakin tutulur
        RenderSettings.fogDensity = su.sis + su.yerSisi * .35f;
        RenderSettings.fogColor = Color.Lerp(su.ufuk, su.ufukGunes, .25f).gamma;
        gok.SetColor("_Tepe", su.tepe.gamma);
        gok.SetColor("_Ufuk", su.ufuk.gamma);
        gok.SetColor("_Alt", (su.ortamAlt * 1.4f).gamma);
        gok.SetColor("_Gunes", su.gunesRenk.gamma);
        gok.SetColor("_BulutIsik", su.bulutIsik.gamma);
        gok.SetColor("_BulutOrtam", su.bulutOrtam.gamma);
        gok.SetVector("_GunesYon", su.gunesYon);
        gok.SetVector("_AyYon", su.ayYon);
        gok.SetFloat("_Hale", su.hale);
        gok.SetFloat("_Gece", su.gece);
        gok.SetFloat("_Ince", su.ince);
        gok.SetFloat("_Tavan", su.tavan);
        Shader.SetGlobalVector(pRuzgar, new Vector4(.8f, .6f, su.ruzgar, Mathf.Lerp(.85f, 1.25f, su.ruzgar * .5f)));
        Shader.SetGlobalFloat(pKar, su.kar);
        Shader.SetGlobalFloat(pIslak, su.islak);
        Shader.SetGlobalFloat(pYagmur, su.yagmur);
        Shader.SetGlobalFloat(pGece, Ortam.karanlik);
        Shader.SetGlobalVector(pSis, new Vector4(su.sis, .085f, su.sisKot, su.yerSisi));
        Shader.SetGlobalVector(pUfuk, new Vector4(su.ufuk.r, su.ufuk.g, su.ufuk.b, su.azamiSis));
        Shader.SetGlobalVector(pUfukG, new Vector4(su.ufukGunes.r, su.ufukGunes.g, su.ufukGunes.b, 5));
        var gy = su.gece > .5f ? su.ayYon : su.gunesYon;
        Shader.SetGlobalVector(pYon, new Vector4(gy.x, Mathf.Max(gy.y, .08f), gy.z, 0));
        if (isilti) isilti.intensity.Override(su.isilti);
        if (renk)
        {
            renk.postExposure.Override(su.pozlama);
            renk.contrast.Override(su.karsitlik);
            renk.saturation.Override(su.doygunluk);
        }
        if (beyaz) beyaz.temperature.Override(su.sicaklik);
    }

    void GokBagla() => gok.SetTexture("_BulutDoku", bulutlar.Doku);

    void YansimaTazele()
    {
        if (!yansima)
        {
            var g = GameObject.Find("Yansima");
            if (g) yansima = g.GetComponent<ReflectionProbe>();
        }
        if (yansima) yansima.RenderProbe();
        DynamicGI.UpdateEnvironment();
    }

    void YagisCiz()
    {
        var c = KameraTakip.I ? KameraTakip.I.kam : Camera.main;
        if (!c || Ayarlar.efekt == 0 && su.yagmur < .5f && su.karYagisi < .5f) return;
        float pay = Ayarlar.efekt == 0 ? .45f : Ayarlar.efekt == 1 ? .75f : 1;
        var s = harita.set;
        if (su.yagmur > .02f)
        {
            yagmurMat.SetFloat("_Miktar", su.yagmur * pay);
            sicramaMat.SetFloat("_Miktar", su.yagmur * pay * .45f);
            Ciz(yagmurMat, c);
            Ciz(sicramaMat, c);
        }
        if (su.karYagisi > .02f)
        {
            karMat.SetFloat("_Miktar", su.karYagisi * pay);
            Ciz(karMat, c);
        }

        void Ciz(Material m, Camera k)
        {
            var r = new RenderParams(m) { worldBounds = new Bounds(k.transform.position, Vector3.one * 40), shadowCastingMode = ShadowCastingMode.Off, camera = k };
            Graphics.RenderMesh(r, s.yagisMesh, 0, Matrix4x4.identity);
        }
    }
}
