using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Arayuz icinde canli 3B sahne: haritadan uzakta kurulu kucuk studyo, kendi kamerasi ve isigi; goruntu RawImage'a verilir.</summary>
public class OnizlemeSahne : MonoBehaviour
{
    const int KATMAN = 12;                                   // "Onizleme"
    static readonly Vector3 YER = new Vector3(0, -900, 0);
    public Onizleme karakter;
    Camera kam;
    RenderTexture rt;
    GameObject bez;
    Transform direk;
    Vector3 bak = new Vector3(0, 1.02f, 0);
    float uzak = 4.3f;

    /// <summary>Sahneyi kurar ve goruntuyu verilen alana yayar. Alan yok olunca sahne de kapanir.</summary>
    public static OnizlemeSahne Kur(RectTransform alan, bool donebilir = true)
    {
        var g = new GameObject("OnizlemeSahne");
        g.transform.position = YER;
        var s = g.AddComponent<OnizlemeSahne>();
        s.Hazirla(alan, donebilir);
        return s;
    }

    void Hazirla(RectTransform alan, bool donebilir)
    {
        Canvas.ForceUpdateCanvases();
        var b = alan.rect.size * UI.Olcek;
        rt = new RenderTexture(Mathf.Clamp(Mathf.RoundToInt(b.x), 64, 2400), Mathf.Clamp(Mathf.RoundToInt(b.y), 64, 2200), 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Onizleme" };
        var ri = alan.gameObject.AddComponent<RawImage>();
        ri.texture = rt;
        ri.raycastTarget = donebilir;
        if (donebilir) alan.gameObject.AddComponent<SurukleAlani>().surukle = d => karakter.hedefDon -= d.x * .45f;
        alan.gameObject.AddComponent<YokOlunca>().is_ = () => { if (this) Destroy(gameObject); };

        var kg = new GameObject("kamera");
        kg.transform.SetParent(transform, false);
        kam = kg.AddComponent<Camera>();
        kam.cullingMask = 1 << KATMAN;
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(.045f, .034f, .026f);
        kam.nearClipPlane = .1f;
        kam.farClipPlane = 40;
        kam.fieldOfView = 28;
        kam.targetTexture = rt;
        var u = kg.AddComponent<UniversalAdditionalCameraData>();
        u.renderPostProcessing = true;
        u.renderShadows = true;
        u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        kam.depth = -5;

        // dekor: yuvarlak kaide ve arkada sicak los duvar
        Dekor(PrimitiveType.Cylinder, new Vector3(0, -.06f, 0), new Vector3(2.5f, .06f, 2.5f), new Color(.20f, .165f, .135f));
        Dekor(PrimitiveType.Quad, new Vector3(0, 1.2f, -2.9f), new Vector3(9, 6.4f, 1), new Color(.17f, .145f, .125f)).localRotation = Quaternion.Euler(0, 180, 0);
        Dekor(PrimitiveType.Quad, new Vector3(0, -.12f, 0), new Vector3(9, 9, 1), new Color(.13f, .11f, .095f)).localRotation = Quaternion.Euler(90, 0, 0);
        Isik(new Vector3(-1.9f, 3.1f, 2.6f), new Color(1, .95f, .88f), 6.2f, 9);
        Isik(new Vector3(2.4f, 2.0f, 2.2f), new Color(.70f, .80f, 1), 4.5f, 8);
        Isik(new Vector3(1.2f, 2.8f, -2.0f), new Color(1, .88f, .72f), 1.6f, 6);

        var o = new GameObject("karakter") { layer = KATMAN };
        o.transform.SetParent(transform, false);
        karakter = o.AddComponent<Onizleme>();
        karakter.hedefDon = 14;
        karakter.atYer = new Vector3(-1.5f, 0, -1.15f);
        karakter.atDon = 62;
        Bak(1.02f, 4.3f);
    }

    Transform Dekor(PrimitiveType t, Vector3 p, Vector3 b, Color c)
    {
        var g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.layer = KATMAN;
        g.transform.SetParent(transform, false);
        g.transform.localPosition = p;
        g.transform.localScale = b;
        var r = g.GetComponent<MeshRenderer>();
        r.material = SancakUret.DuzMat(c, c * .35f);
        return g.transform;
    }

    void Isik(Vector3 p, Color c, float g, float r)
    {
        var l = new GameObject("isik").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.transform.localPosition = p;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = g;
        l.range = r;
        l.shadows = LightShadows.None;
    }

    /// <summary>Kameranin baktigi yukseklik ve uzaklik (yuz secerken yaklasir).</summary>
    public void Bak(float y, float u, float x = 0) { bak = new Vector3(x, y, 0); uzak = u; }

    /// <summary>Karakterin arkasina, direkte dalgalanan sancagi koyar (null: kaldirir).</summary>
    public void Sancak(Sancak s, float x = .85f, float z = -.9f, float olcek = 1)
    {
        if (s == null) { if (direk) Destroy(direk.gameObject); direk = null; bez = null; return; }
        if (!direk)
        {
            direk = Dekor(PrimitiveType.Cylinder, new Vector3(x, 1.5f, z), new Vector3(.045f, 1.6f, .045f), new Color(.28f, .19f, .12f));
            var b = new GameObject("bezk") { layer = KATMAN }.transform;
            b.SetParent(direk, false);
            b.localScale = new Vector3(1 / .045f, 1 / 1.6f, 1 / .045f);
            b.localPosition = new Vector3(0, .94f, 0);
            bez = SancakUret.Bez(s, 1.15f * olcek, 1.72f * olcek, b);
            bez.layer = KATMAN;
            // yakin lambalar bezi yakar: renkler secim kutusundakiyle ayni gorunsun
            var pb = new MaterialPropertyBlock();
            pb.SetFloat("_Isik", .5f);
            bez.GetComponent<MeshRenderer>().SetPropertyBlock(pb);
            bez.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return;
        }
        SancakUret.BezDegistir(bez, s);
    }

    void LateUpdate()
    {
        var h = transform.position + bak + new Vector3(0, .12f, uzak);
        kam.transform.position = Vector3.Lerp(kam.transform.position == transform.position ? h : kam.transform.position, h, Mathf.Min(1, Time.unscaledDeltaTime * 6));
        kam.transform.rotation = Quaternion.LookRotation(transform.position + bak - new Vector3(0, 0, 0) - (transform.position + bak + new Vector3(0, .12f, uzak)));
    }

    void OnDestroy()
    {
        if (kam) kam.targetTexture = null;
        if (rt) { rt.Release(); Destroy(rt); }
    }
}
