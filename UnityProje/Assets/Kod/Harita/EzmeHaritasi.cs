using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Askerlerin ve atlarin bastigi yerleri dokuya isler: ot yatar, kar ve toprak iz tutar. Iz yavas silinir.</summary>
public class EzmeHaritasi : MonoBehaviour
{
    const int BOY = 1024, AZAMI = 512;
    RenderTexture doku;
    GraphicsBuffer yerler;
    readonly Vector4[] v = new Vector4[AZAMI];
    Material mat;
    CommandBuffer k;
    int kare;
    static readonly int pKutu = Shader.PropertyToID("_DS_EzmeKutu"), pDoku = Shader.PropertyToID("_DS_Ezme");

    public void Kur(HaritaBilgi h)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !h.set.ezme) return;
        float b = Mathf.Min(h.yaricap * 2 + 40, 330);
        mat = new Material(h.set.ezme);
        doku = new RenderTexture(BOY, BOY, 0, RenderTextureFormat.RG16, RenderTextureReadWrite.Linear) { name = "Ezme", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        doku.Create();
        yerler = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AZAMI, 16);
        mat.SetBuffer("_Basilan", yerler);
        k = new CommandBuffer { name = "Ezme" };
        k.SetRenderTarget(doku);
        k.ClearRenderTarget(false, true, Color.clear);
        Graphics.ExecuteCommandBuffer(k);
        Shader.SetGlobalTexture(pDoku, doku);
        Shader.SetGlobalVector(pKutu, new Vector4(h.merkez.x - b / 2, h.merkez.z - b / 2, 1 / b, 1));
    }

    void OnDestroy()
    {
        Shader.SetGlobalVector(pKutu, Vector4.zero);
        yerler?.Release();
        k?.Release();
        if (doku) doku.Release();
        Destroy(doku);
        Destroy(mat);
    }

    void LateUpdate()
    {
        if (!mat || !Savas.I || (++kare & 1) != 0) return;
        List<Savasci> l = Savas.I.hepsi;
        int n = 0;
        for (int i = 0; i < l.Count && n < AZAMI; i++)
        {
            var s = l[i];
            if (!s || !s.Canli) continue;
            bool atli = s.Atli;
            var p = atli ? s.binek.Konum : s.Konum;
            v[n++] = new Vector4(p.x, p.z, atli ? 1.0f : .55f, 1);
        }
        k.Clear();
        k.SetRenderTarget(doku);
        if (kare % 24 == 0)
        {
            mat.SetFloat("_Solma", .985f);
            k.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3);
        }
        if (n > 0)
        {
            yerler.SetData(v, 0, 0, n);
            k.DrawProcedural(Matrix4x4.identity, mat, 1, MeshTopology.Triangles, n * 6);
        }
        Graphics.ExecuteCommandBuffer(k);
    }
}
