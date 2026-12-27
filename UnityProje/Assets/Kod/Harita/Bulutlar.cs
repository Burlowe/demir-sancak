using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Hacimsel bulut kubbesini dilim dilim dokuya pisirir; hazir olunca on dokuyla yer degistirir. Kare basina maliyet: yalniz gecis sirasinda bir dilim.</summary>
public class Bulutlar
{
    const int DILIM = 16;
    readonly Material mat;
    RenderTexture on, arka;
    int sira = -1;
    Vector3 sonYon;
    float sonBulut = -1;

    public Texture Doku => on ? on : (Texture)Texture2D.blackTexture;
    public bool Suruyor => sira >= 0;

    public Bulutlar(CevreSeti s)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !s.bulutPisir) return;
        mat = new Material(s.bulutPisir);
        mat.SetTexture("_Gurultu3", s.gurultu3);
        mat.SetTexture("_Gurultu2", s.gurultu2);
        on = Yarat("Bulut on");
        arka = Yarat("Bulut arka");
    }

    static RenderTexture Yarat(string ad)
    {
        int en = Ayarlar.grafik >= 2 ? 8192 : Ayarlar.grafik == 1 ? 4096 : 2048;
        var r = new RenderTexture(en, en / 4, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
        {
            name = ad,
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            useMipMap = false,
        };
        r.Create();
        return r;
    }

    /// <summary>hemen: butun dilimler bu karede (sahne acilisi).</summary>
    public void Pisir(in OrtamDurum d, bool hemen)
    {
        if (!mat) return;
        var yon = d.gece > .5f ? d.ayYon : d.gunesYon;
        bool ayni = Vector3.Angle(yon, sonYon) < 3 && Mathf.Abs(d.bulut - sonBulut) < .03f;
        if (!hemen && (ayni || Suruyor))
        {
            if (Suruyor) Ilerle();
            return;
        }
        sonYon = yon;
        sonBulut = d.bulut;
        mat.SetVector("_Bulut", new Vector4(Mathf.Clamp01(d.bulut), .034f * d.bulutYogun, 1100, 2700));
        mat.SetVector("_Isik", new Vector4(yon.x, yon.y, yon.z, .37f));
        mat.SetVector("_Sekil", new Vector4(1f / 5200, .62f, .85f, Ayarlar.grafik >= 2 ? 128 : 64));
        sira = 0;
        if (!hemen) return;
        while (Suruyor) Ilerle();
    }

    public void Ilerle()
    {
        if (sira < 0) return;
        float en = arka.width / (float)DILIM;
        mat.SetVector("_Dilim", new Vector4(sira / (float)DILIM, (sira + 1) / (float)DILIM, 0, 0));
        var k = new CommandBuffer { name = "Bulut pisir" };
        k.SetRenderTarget(arka);
        k.SetViewport(new Rect(sira * en, 0, en, arka.height));
        k.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3);
        Graphics.ExecuteCommandBuffer(k);
        k.Release();
        if (++sira < DILIM) return;
        sira = -1;
        var y = new CommandBuffer { name = "Bulut yumusat" };
        mat.SetTexture("_Kaynak", arka);
        y.SetRenderTarget(on);
        y.DrawProcedural(Matrix4x4.identity, mat, 1, MeshTopology.Triangles, 3);
        Graphics.ExecuteCommandBuffer(y);
        y.Release();
    }

    public void Birak()
    {
        if (on) on.Release();
        if (arka) arka.Release();
        Object.Destroy(on);
        Object.Destroy(arka);
        Object.Destroy(mat);
    }
}
