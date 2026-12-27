using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Yordamsal cimi cizer: gorunen 4 m'lik hucreleri uzakliga gore 4 ayrinti orgusune dagitir. Yaprak konumlari golgelendiricide uretilir, islemci yalniz hucre listesi tutar.</summary>
public class CimCizici : MonoBehaviour
{
    const float H = 4;
    const int LOD = 4, AZAMI = 2600;
    /// <summary>LOD sinirlari, menzile oran degil metre (LOD0, LOD1, LOD2 sonu).</summary>
    static readonly float[] sinir = { 11, 27, 56 };

    HaritaBilgi h;
    Material mat;
    GraphicsBuffer tampon;
    readonly Vector4[][] liste = new Vector4[LOD][];
    readonly int[] say = new int[LOD];
    readonly Vector4[] hepsi = new Vector4[AZAMI];
    readonly Plane[] pl = new Plane[6];
    readonly MaterialPropertyBlock[] mpb = new MaterialPropertyBlock[LOD];
    bool[] dolu;
    float[] kot;                        // hucre orta yuksekligi (her karede arazi sorgusu yapilmasin)
    /// <summary>Test icin: islemci suresi (ms, kayan ortalama).</summary>
    public static float sure;
    int hucreN;
    float kose;
    static readonly int pOrnek = Shader.PropertyToID("_Ornek"), pBas = Shader.PropertyToID("_OrnekBas"), pAyar = Shader.PropertyToID("_CimAyar"), pUzak = Shader.PropertyToID("_CimUzak");

    public void Kur(HaritaBilgi hb)
    {
        h = hb;
        if (!h.arazi || !h.renk || h.set.cimMesh.Length < LOD || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        mat = new Material(h.set.cim);
        mat.SetTexture("_Renk", h.renk);
        mat.SetTexture("_Tur", h.cimTur);
        float b = h.arazi.terrainData.size.x;
        kose = h.arazi.transform.position.x;
        mat.SetVector("_Kutu", new Vector4(kose, h.arazi.transform.position.z, 1 / b, 0));
        mat.SetFloat("_Boy", h.cimBoy);
        mat.SetFloat("_En", h.cimEn);
        tampon = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AZAMI, 16);
        mat.SetBuffer(pOrnek, tampon);
        for (int i = 0; i < LOD; i++)
        {
            liste[i] = new Vector4[AZAMI];
            mpb[i] = new MaterialPropertyBlock();
        }
        DoluKur(b);
    }

    /// <summary>Otu olmayan hucreleri (yol, kaya, avlu) bastan ele.</summary>
    void DoluKur(float b)
    {
        hucreN = Mathf.CeilToInt(b / H);
        dolu = new bool[hucreN * hucreN];
        var px = h.renk.GetPixels32(0);
        int n = h.renk.width;
        kot = new float[hucreN * hucreN];
        var td = h.arazi.terrainData;
        for (int z = 0; z < hucreN; z++)
            for (int x = 0; x < hucreN; x++) kot[z * hucreN + x] = td.GetInterpolatedHeight((x + .5f) * H / b, (z + .5f) * H / b) + h.arazi.transform.position.y;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                if (px[z * n + x].a > 14)
                    dolu[Mathf.Min((int)((z + .5f) / n * b / H), hucreN - 1) * hucreN + Mathf.Min((int)((x + .5f) / n * b / H), hucreN - 1)] = true;
    }

    void OnDestroy()
    {
        tampon?.Release();
        Destroy(mat);
    }

    void LateUpdate()
    {
        float menzil = Ayarlar.OtUzak, yog = Ayarlar.OtYogun * (h ? h.otYogun : 0);
        if (!mat || menzil <= 0 || yog <= 0) return;
        var c = KameraTakip.I ? KameraTakip.I.kam : Camera.main;
        if (!c) return;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        GeometryUtility.CalculateFrustumPlanes(c, pl);
        Topla(c.transform.position, menzil);
        Ciz(c, menzil, yog);
        sure = Mathf.Lerp(sure, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency, .05f);
    }

    void Topla(Vector3 k, float menzil)
    {
        for (int i = 0; i < LOD; i++) say[i] = 0;
        float z0 = h.arazi.transform.position.z;
        int ax = Mathf.Max(0, (int)((k.x - menzil - kose) / H)), bx = Mathf.Min(hucreN - 1, (int)((k.x + menzil - kose) / H));
        int az = Mathf.Max(0, (int)((k.z - menzil - z0) / H)), bz = Mathf.Min(hucreN - 1, (int)((k.z + menzil - z0) / H));
        for (int z = az; z <= bz; z++)
            for (int x = ax; x <= bx; x++)
            {
                if (!dolu[z * hucreN + x]) continue;
                float cx = kose + (x + .5f) * H, cz = z0 + (z + .5f) * H, dx = cx - k.x, dz = cz - k.z, u = Mathf.Sqrt(dx * dx + dz * dz);
                if (u > menzil + 2) continue;
                if (u > 5 && !Gorunur(new Vector3(cx, kot[z * hucreN + x] + .3f, cz), 3.6f)) continue;
                float yakin = Mathf.Max(0, u - 2.83f);
                int l = yakin < sinir[0] ? 0 : yakin < sinir[1] ? 1 : yakin < sinir[2] ? 2 : 3;
                if (say[l] < AZAMI) liste[l][say[l]++] = new Vector4(kose + x * H, z0 + z * H, H, 0);
            }
    }

    bool Gorunur(Vector3 p, float r)
    {
        for (int i = 0; i < 5; i++) if (pl[i].GetDistanceToPoint(p) < -r) return false;
        return true;
    }

    void Ciz(Camera c, float menzil, float yog)
    {
        int n = 0;
        for (int l = 0; l < LOD; l++)
        {
            int k = Mathf.Min(say[l], AZAMI - n);
            System.Array.Copy(liste[l], 0, hepsi, n, k);
            say[l] = k;
            n += k;
        }
        if (n == 0) return;
        tampon.SetData(hepsi, 0, 0, n);
        var ayar = new Vector4(menzil, CimOrgu.YOGUN, Ayarlar.cim >= 3 ? .92f : Ayarlar.cim == 1 ? 1.35f : 1.05f, yog);
        var r = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, camera = c };
        int bas = 0;
        for (int l = 0; l < LOD; l++)
        {
            if (say[l] == 0) continue;
            mpb[l].SetInt(pBas, bas);
            mpb[l].SetVector(pAyar, ayar);
            r.matProps = mpb[l];
            r.worldBounds = new Bounds(c.transform.position + c.transform.forward * (l == 0 ? 4 : sinir[l - 1]), Vector3.one * (menzil * 2));
            Graphics.RenderMeshPrimitives(r, h.set.cimMesh[l], 0, say[l]);
            bas += say[l];
        }
        Shader.SetGlobalFloat(pUzak, menzil);
    }
}

/// <summary>Cim hucre orguleri: her yaprak birkac kose; x yaprak no, y boy, z yan.</summary>
public static class CimOrgu
{
    /// <summary>Kameranin dibindeki yogunluk (yaprak / m2). Uzakta golgelendirici seyreltir ve genisletir.</summary>
    public const float YOGUN = 150;
    static readonly int[] bolum = { 3, 2, 1, 1 };
    /// <summary>LOD basina hucredeki yaprak sayisi (4x4 m); golgelendiricideki Yog() egrisinin ust siniri.</summary>
    static readonly int[] adet = { 2400, 1280, 512, 150 };

    public static Mesh Uret(int l)
    {
        int b = bolum[l], n = adet[l], kose = b * 2 + 1;
        var v = new Vector3[n * kose];
        var t = new int[n * (b * 2 - 1) * 3];
        int ti = 0;
        for (int i = 0; i < n; i++)
        {
            int o = i * kose;
            for (int j = 0; j < b; j++)
            {
                float y = j / (float)b;
                v[o + j * 2] = new Vector3(i, y, -1);
                v[o + j * 2 + 1] = new Vector3(i, y, 1);
                if (j == 0) continue;
                int q = o + j * 2;
                t[ti++] = q - 2; t[ti++] = q - 1; t[ti++] = q;
                t[ti++] = q; t[ti++] = q - 1; t[ti++] = q + 1;
            }
            v[o + kose - 1] = new Vector3(i, 1, 0);
            t[ti++] = o + kose - 3; t[ti++] = o + kose - 2; t[ti++] = o + kose - 1;
        }
        var m = new Mesh { name = "Cim" + l, indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 10);
        return m;
    }
}
