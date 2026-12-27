using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Yerlesim ekrani icin yakin 3B goruntu: ayni dunyada, minyaturun cevresinde agir agir donen ikinci kamera.</summary>
public sealed class DunyaYakin
{
    readonly DunyaGorunum d;
    public Camera kam { get; private set; }
    RenderTexture doku;
    int yer = -1, maske;
    bool gizli;                                                          // ana kamera dunyayi cizmiyor
    float aci;

    public bool Acik => kam && yer >= 0;
    /// <summary>Yakin kameranin minyature uzakligi (golge ayari icin).</summary>
    public float Uzak { get; private set; } = 40;

    public DunyaYakin(DunyaGorunum g) { d = g; }

    public RenderTexture Ac(int id)
    {
        if (id < 0 || id >= DunyaUret.Yerler.Length) { Kapat(); return null; }
        if (!doku)
        {
            doku = new RenderTexture(1920, 1080, 24, RenderTextureFormat.DefaultHDR) { name = "YerlesimSahnesi", antiAliasing = 4 };
            doku.Create();
        }
        if (!kam)
        {
            var g = new GameObject("YakinKamera");
            g.transform.SetParent(d.transform, false);
            kam = g.AddComponent<Camera>();
            kam.fieldOfView = 34;
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.targetTexture = doku;
            kam.depth = -5;
            kam.nearClipPlane = .4f;
            kam.farClipPlane = 420;
            var u = g.AddComponent<UniversalAdditionalCameraData>();
            u.renderPostProcessing = true;
            u.renderShadows = true;
        }
        if (yer != id) aci = 35 + id * 47;
        yer = id;
        d.yerler.YakinMod = id;
        kam.gameObject.SetActive(true);
        // yerlesim ekrani tam ekran ve opaktir: arkadaki harita bosuna cizilmesin
        if (!gizli) { gizli = true; maske = d.kam.cullingMask; d.kam.cullingMask = 0; }
        Guncelle(0);
        return doku;
    }

    void Kapat()
    {
        yer = -1;
        d.yerler.YakinMod = -1;
        if (gizli && d.kam) d.kam.cullingMask = maske;
        gizli = false;
        if (kam) kam.gameObject.SetActive(false);
        if (doku) { if (kam) kam.targetTexture = null; doku.Release(); Object.Destroy(doku); doku = null; }
        if (kam) { Object.Destroy(kam.gameObject); kam = null; }
    }

    public void Birak() => Kapat();

    public void Guncelle(float dt)
    {
        if (yer < 0 || !kam) return;
        aci += dt * 2.6f;
        var y = DunyaUret.Yerler[yer];
        float r = d.veri.yaricap[yer], u = r * (y.tur == YerTur.Koy ? 2.5f : 2.7f) + 3, eg = 21 + 4 * Mathf.Sin(Time.unscaledTime * .11f);
        Uzak = u;
        var o = d.Konum3(y.p) + Vector3.up * (y.tur == YerTur.Koy ? 1.1f : 2.0f);
        var q = Quaternion.Euler(eg, aci, 0);
        var p = o - q * Vector3.forward * u;
        p.y = Mathf.Max(p.y, d.ZeminY(new Vector2(p.x, p.z)) + 2.2f);
        kam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(o - p));
        kam.backgroundColor = d.kam.backgroundColor;
    }
}
