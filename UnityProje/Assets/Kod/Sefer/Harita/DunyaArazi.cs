using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Arazi: yukseklik sorgulari ve parca parca cizim. Tek izgara orgu, yukseklik dokusuyla ekran kartinda bukulur;
/// yakin parcalar sik, uzaklar seyrek izgara kullanir (etekler catlagi kapatir).
/// </summary>
public sealed class DunyaArazi : IDisposable
{
    public const float HUCRE = 40;
    public const int HX = 35, HY = 29;                                  // 1400 x 1160 / 40
    const int KADEME = 4;

    readonly DunyaVeri v;
    NativeArray<ushort> h;
    readonly int w, b;
    readonly float[] altY = new float[HX * HY], ustY = new float[HX * HY];
    readonly Mesh[] izgara = new Mesh[KADEME];
    readonly MaterialPropertyBlock[] mpb = new MaterialPropertyBlock[KADEME];
    readonly Vector4[][] parca = new Vector4[KADEME][];
    readonly int[] parcaN = new int[KADEME];
    readonly GraphicsBuffer tampon;

    // gorunen hucreler (butun ornekli cizimler ortak kullanir)
    public readonly int[] gorunen = new int[HX * HY];
    public readonly float[] uzaklik = new float[HX * HY];
    public int gorunenN;
    readonly Plane[] pl = new Plane[6], pl2 = new Plane[6];

    public DunyaArazi(DunyaVeri veri)
    {
        v = veri;
        w = v.yuk.width;
        b = v.yuk.height;
        h = v.yuk.GetPixelData<ushort>(0);
        for (int k = 0; k < KADEME; k++)
        {
            izgara[k] = Izgara(new[] { 80, 40, 20, 10 }[k]);
            mpb[k] = new MaterialPropertyBlock();
            parca[k] = new Vector4[HX * HY];
        }
        tampon = new GraphicsBuffer(GraphicsBuffer.Target.Structured, HX * HY * KADEME, 16);
        for (int k = 0; k < KADEME; k++)
        {
            mpb[k].SetBuffer("_Parca", tampon);
            mpb[k].SetInteger("_ParcaBas", k * HX * HY);
        }
        for (int y = 0; y < HY; y++)
            for (int x = 0; x < HX; x++)
            {
                float a = 1e9f, u = -1e9f;
                for (int j = 0; j <= 10; j++)
                    for (int i = 0; i <= 10; i++)
                    {
                        float q = Yuk(DunyaVeri.X0 + (x + i * .1f) * HUCRE, DunyaVeri.Z0 + (y + j * .1f) * HUCRE);
                        a = Mathf.Min(a, q);
                        u = Mathf.Max(u, q);
                    }
                altY[y * HX + x] = a - 1;
                ustY[y * HX + x] = u + 5;                                // agac ve yapi payi
            }
        Shader.SetGlobalVector("_DSD_Alan", new Vector4(DunyaVeri.X0, DunyaVeri.Z0, 1 / DunyaVeri.EN, 1 / DunyaVeri.BOY));
        Shader.SetGlobalTexture("_DSD_YukDoku", v.yuk);
        Shader.SetGlobalTexture("_DSD_BiyomDoku", v.biyom);
        Shader.SetGlobalTexture("_DSD_GurDoku", v.gurultu);
        Shader.SetGlobalTexture("_DSD_BulutDoku", v.bulut);
        Shader.SetGlobalVectorArray("_DSD_Ort", v.ort);
    }

    public void Dispose()
    {
        tampon.Dispose();
        foreach (var m in izgara) UnityEngine.Object.Destroy(m);
    }

    /// <summary>0-1 kare izgara + asagi sarkan etek.</summary>
    static Mesh Izgara(int n)
    {
        int s = n + 1;
        var p = new Vector3[s * s + s * 4];
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                p[y * s + x] = new Vector3(x / (float)n, 0, y / (float)n);
        var t = new int[n * n * 6 + n * 4 * 6];
        int k = 0;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int a = y * s + x;
                t[k++] = a; t[k++] = a + s; t[k++] = a + s + 1;
                t[k++] = a; t[k++] = a + s + 1; t[k++] = a + 1;
            }
        for (int e = 0; e < 4; e++)
        {
            int o = s * s + e * s;
            for (int i = 0; i < s; i++)
            {
                int kay = e == 0 ? i : e == 1 ? i * s + n : e == 2 ? n * s + (n - i) : (n - i) * s;
                p[o + i] = p[kay] + Vector3.down;
                if (i == n) continue;
                int son = e == 0 ? i + 1 : e == 1 ? (i + 1) * s + n : e == 2 ? n * s + (n - i - 1) : (n - i - 1) * s;
                t[k++] = kay; t[k++] = son; t[k++] = o + i + 1;
                t[k++] = kay; t[k++] = o + i + 1; t[k++] = o + i;
            }
        }
        var m = new Mesh { name = "AraziIzgara" + n, indexFormat = p.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.vertices = p;
        m.triangles = t;
        m.bounds = new Bounds(new Vector3(.5f, 0, .5f), Vector3.one * 200);
        m.UploadMeshData(true);
        return m;
    }

    /// <summary>Arazi yuksekligi (iki yonlu dogrusal ara deger).</summary>
    public float Yuk(float x, float z)
    {
        float fx = (x - DunyaVeri.X0) / DunyaVeri.EN * w - .5f, fy = (z - DunyaVeri.Z0) / DunyaVeri.BOY * b - .5f;
        int ix = Mathf.Clamp((int)fx, 0, w - 2), iy = Mathf.Clamp((int)fy, 0, b - 2);
        fx = Mathf.Clamp01(fx - ix);
        fy = Mathf.Clamp01(fy - iy);
        int k = iy * w + ix;
        float a = h[k] + (h[k + 1] - h[k]) * fx, c = h[k + w] + (h[k + w + 1] - h[k + w]) * fx;
        return (a + (c - a) * fy) * (100f / 65535f) - 10;
    }

    /// <summary>Isinin araziye (ya da deniz yuzeyine) degdigi yer.</summary>
    public bool Isin(Ray r, out Vector3 p)
    {
        p = default;
        if (r.direction.y > -.02f) return false;
        float t = Mathf.Max(0, (62 - r.origin.y) / r.direction.y), son = (-1 - r.origin.y) / r.direction.y;
        float once = t;
        for (int i = 0; i < 400 && t < son; i++)
        {
            var q = r.GetPoint(t);
            float y = Mathf.Max(0, Yuk(q.x, q.z)), f = q.y - y;
            if (f < .02f)
            {
                for (int j = 0; j < 8; j++)
                {
                    float o = (once + t) * .5f;
                    q = r.GetPoint(o);
                    if (q.y < Mathf.Max(0, Yuk(q.x, q.z))) t = o; else once = o;
                }
                p = r.GetPoint(t);
                return true;
            }
            once = t;
            t += Mathf.Max(.25f, f * .45f);
        }
        p = r.GetPoint(son);
        p.y = 0;
        return true;
    }

    /// <summary>Kameralarin gordugu hucreleri bulur; ikinci kamera (yerlesim ekrani) istege bagli.</summary>
    public void Ele(Camera k1, Camera k2)
    {
        GeometryUtility.CalculateFrustumPlanes(k1, pl);
        if (k2) GeometryUtility.CalculateFrustumPlanes(k2, pl2);
        Vector3 c1 = k1.transform.position, c2 = k2 ? k2.transform.position : c1;
        gorunenN = 0;
        for (int y = 0; y < HY; y++)
            for (int x = 0; x < HX; x++)
            {
                int i = y * HX + x;
                float pay = 6 + (ustY[i] - altY[i]) * .8f;                // gorus disindan dusen golgeler
                var o = new Vector3(DunyaVeri.X0 + (x + .5f) * HUCRE, (altY[i] + ustY[i]) * .5f, DunyaVeri.Z0 + (y + .5f) * HUCRE);
                var e = new Vector3(HUCRE * .5f + pay, (ustY[i] - altY[i]) * .5f + 2, HUCRE * .5f + pay);
                bool g = Icinde(pl, o, e);
                float d = Uzak(c1, o, e);
                if (k2 && Icinde(pl2, o, e))
                {
                    float d2 = Uzak(c2, o, e);
                    d = g ? Mathf.Min(d, d2) : d2;
                    g = true;
                }
                if (!g) continue;
                gorunen[gorunenN] = i;
                uzaklik[gorunenN++] = d;
            }
    }

    static bool Icinde(Plane[] p, Vector3 o, Vector3 e)
    {
        for (int k = 0; k < 6; k++)
        {
            var n = p[k].normal;
            if (n.x * o.x + n.y * o.y + n.z * o.z + p[k].distance + Mathf.Abs(n.x) * e.x + Mathf.Abs(n.y) * e.y + Mathf.Abs(n.z) * e.z < 0) return false;
        }
        return true;
    }

    static float Uzak(Vector3 c, Vector3 o, Vector3 e)
    {
        float x = Mathf.Max(0, Mathf.Abs(c.x - o.x) - e.x), y = Mathf.Max(0, Mathf.Abs(c.y - o.y) - e.y), z = Mathf.Max(0, Mathf.Abs(c.z - o.z) - e.z);
        return Mathf.Sqrt(x * x + y * y + z * z);
    }

    public void Ciz(float kalite)
    {
        for (int k = 0; k < KADEME; k++) parcaN[k] = 0;
        for (int q = 0; q < gorunenN; q++)
        {
            int i = gorunen[q];
            float d = uzaklik[q] / kalite;
            int k = d < 95 ? 0 : d < 300 ? 1 : d < 620 ? 2 : 3;
            bool dis = i % HX < 4 || i / HX < 4 || i % HX > 30 || i / HX > 24;
            if (dis) k = Mathf.Min(KADEME - 1, k + 1);
            parca[k][parcaN[k]++] = new Vector4(DunyaVeri.X0 + (i % HX) * HUCRE, DunyaVeri.Z0 + (i / HX) * HUCRE, HUCRE, 1.5f + k);
        }
        for (int k = 0; k < KADEME; k++)
        {
            if (parcaN[k] == 0) continue;
            tampon.SetData(parca[k], 0, k * HX * HY, parcaN[k]);
            var rp = new RenderParams(v.mArazi) { matProps = mpb[k], shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = DunyaCizim.Dunya };
            Graphics.RenderMeshPrimitives(rp, izgara[k], 0, parcaN[k]);
        }
    }
}
