using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Yilbasi parcalarini tek orguye toplar: ekleme, egri boyunca bukme (girland), ip ve isik kareleri.</summary>
public class YilbasiOrgu
{
    class Veri
    {
        public Vector3[] v, n;
        public Vector4[] t;
        public Color32[] c;
        public Vector2[] u;
        public readonly List<Vector3> u1 = new List<Vector3>();
        public int[][] ix;
    }

    static readonly Dictionary<Mesh, Veri> onb = new Dictionary<Mesh, Veri>();
    readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), U1 = new List<Vector3>();
    readonly List<Vector4> T = new List<Vector4>();
    readonly List<Color32> C = new List<Color32>();
    readonly List<Vector2> U = new List<Vector2>();
    readonly List<int>[] ix = { new List<int>(), new List<int>(), new List<int>() };
    const float DalSalinim = .35f;                              // YilbasiDal._Salinim ile ayni

    public int Kose => V.Count;

    static Veri Oku(Mesh m)
    {
        if (onb.TryGetValue(m, out var r) && r.v.Length == m.vertexCount) return r;
        r = new Veri { v = m.vertices, n = m.normals, t = m.tangents, c = m.colors32, u = m.uv, ix = new int[m.subMeshCount][] };
        m.GetUVs(1, r.u1);
        for (int i = 0; i < m.subMeshCount; i++) r.ix[i] = m.GetTriangles(i);
        return onb[m] = r;
    }

    void Ucgen(Veri d, int maske, int o)
    {
        int s = 0;
        for (int k = 0; k < 3; k++)
        {
            if ((maske & 1 << k) == 0) continue;
            var a = d.ix[s++];
            for (int i = 0; i < a.Length; i++) ix[k].Add(a[i] + o);
        }
    }

    /// <summary>Modeli M ile yerlestirir; sal: asili parcanin salinimi (m).</summary>
    public void Ekle(YilbasiVarlik.Model m, int lod, Matrix4x4 M, float sal = 0)
    {
        if (m == null) return;
        lod = Mathf.Min(lod, m.lod.Length - 1);
        var d = Oku(m.lod[lod]);
        int o = V.Count;
        byte sr = (byte)Mathf.Clamp(Mathf.RoundToInt(sal / DalSalinim * 255), 0, 255);
        float ol = M.lossyScale.x;
        for (int i = 0; i < d.v.Length; i++)
        {
            V.Add(M.MultiplyPoint3x4(d.v[i]));
            N.Add(M.MultiplyVector(d.n[i]).normalized);
            var q = M.MultiplyVector(d.t[i]).normalized;
            T.Add(new Vector4(q.x, q.y, q.z, d.t[i].w));
            var c = d.c[i];
            c.r = sal > 0 && Dal(d, i) ? sr : c.r;
            C.Add(c);
            U.Add(d.u[i]);
            var w = d.u1[i];
            if (Parilti(w)) w.x *= ol; else w.z = Mathf.Max(w.z, sal);
            U1.Add(w);
        }
        Ucgen(d, m.maske[lod], o);
    }

    static bool Dal(Veri d, int i) => d.u1[i].x < -.5f && d.u1[i].x > -1.5f;      // dal koseleri: uv1.x = -1
    static bool Parilti(Vector3 w) => w.z > 5;                                     // parilti koseleri: rastgele + 10

    /// <summary>1 m'lik dilimi (yerel -x boyunca 0..1) a-b arasinda sarkan egriye dizer.</summary>
    public void Egri(YilbasiVarlik.Model m, int lod, Vector3 a, Vector3 b, float sark, float kalin, float sal)
    {
        lod = Mathf.Min(lod, m.lod.Length - 1);
        var d = Oku(m.lod[lod]);
        float L = Uzunluk(a, b, sark);
        int n = Mathf.Max(1, Mathf.RoundToInt(L / Mathf.Max(.4f, kalin)));
        for (int k = 0; k < n; k++)
        {
            int o = V.Count;
            for (int i = 0; i < d.v.Length; i++)
            {
                float t = (k - d.v[i].x) / n;
                Cerceve(a, b, sark, Mathf.Clamp01(t), out var p, out var x, out var y, out var z);
                p += x * ((t - Mathf.Clamp01(t)) * L);
                float yy = d.v[i].y * kalin, zz = d.v[i].z * kalin;
                V.Add(p + y * yy + z * zz);
                N.Add((-x * d.n[i].x + y * d.n[i].y + z * d.n[i].z).normalized);
                var q = -x * d.t[i].x + y * d.t[i].y + z * d.t[i].z;
                T.Add(new Vector4(q.x, q.y, q.z, d.t[i].w));
                float s = sal * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                var c = d.c[i];
                bool dal = Dal(d, i);
                if (dal) c.r = (byte)Mathf.Clamp(Mathf.RoundToInt(s / DalSalinim * 255), 0, 255);
                C.Add(c);
                U.Add(d.u[i]);
                var w = d.u1[i];
                if (!dal) w.z = s;
                U1.Add(w);
            }
            Ucgen(d, m.maske[lod], o);
        }
    }

    public static float Uzunluk(Vector3 a, Vector3 b, float sark)
    {
        float l = Vector3.Distance(a, b);
        return l + 8f / 3f * sark * sark / Mathf.Max(l, .1f);
    }

    public static Vector3 Nokta(Vector3 a, Vector3 b, float sark, float t) => Vector3.Lerp(a, b, t) + Vector3.down * (4 * sark * t * (1 - t));

    static void Cerceve(Vector3 a, Vector3 b, float sark, float t, out Vector3 p, out Vector3 x, out Vector3 y, out Vector3 z)
    {
        p = Nokta(a, b, sark, t);
        x = (b - a + Vector3.down * (4 * sark * (1 - 2 * t))).normalized;
        z = Vector3.Cross(Vector3.up, x);
        z = z.sqrMagnitude < 1e-4f ? Vector3.forward : z.normalized;
        y = Vector3.Cross(x, z);
    }

    /// <summary>Egri boyunca ip (rope dilimi).</summary>
    public void Ip(Vector3 a, Vector3 b, float sark, float r, float sal, int parca = 14, int yan = 5, int dilim = 14)
    {
        int o = V.Count;
        float L = Uzunluk(a, b, sark);
        for (int i = 0; i <= parca; i++)
        {
            float t = i / (float)parca;
            Cerceve(a, b, sark, t, out var p, out var x, out var y, out var z);
            for (int j = 0; j <= yan; j++)
            {
                float q = j * Mathf.PI * 2 / yan;
                var n = y * Mathf.Cos(q) + z * Mathf.Sin(q);
                V.Add(p + n * r);
                N.Add(n);
                T.Add(new Vector4(x.x, x.y, x.z, 1));
                C.Add(new Color32(200, 170, 130, 255));
                U.Add(new Vector2(j / (float)yan, t * L / .09f));
                U1.Add(new Vector3(dilim, 0, sal * Mathf.Sin(t * Mathf.PI)));
            }
        }
        int m = yan + 1;
        for (int i = 0; i < parca; i++)
            for (int j = 0; j < yan; j++)
            {
                int k = o + i * m + j;
                ix[0].AddRange(new[] { k, k + m, k + 1, k + 1, k + m, k + m + 1 });
            }
    }

    /// <summary>Isik karesi ekler (tur: 0 alev, 1 hale, 2 ates, 3 genis hale).</summary>
    public void Isik(Vector3 p, float boy, int tur, float rast)
    {
        int o = V.Count;
        for (int k = 0; k < 4; k++)
        {
            V.Add(p);
            N.Add(Vector3.up);
            T.Add(new Vector4(1, 0, 0, 1));
            C.Add(new Color32(255, 255, 255, 255));
            U.Add(new Vector2(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1));
            U1.Add(new Vector3(boy, tur, 10 + rast));
        }
        ix[2].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
    }

    public Mesh Bitir(string ad, out int maske, float pay = 0)
    {
        var m = new Mesh { name = ad, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        m.SetVertices(V);
        m.SetNormals(N);
        m.SetTangents(T);
        m.SetColors(C);
        m.SetUVs(0, U);
        m.SetUVs(1, U1);
        maske = 0;
        int s = 0;
        for (int k = 0; k < 3; k++) if (ix[k].Count > 0) { maske |= 1 << k; s++; }
        m.subMeshCount = s;
        s = 0;
        for (int k = 0; k < 3; k++) if (ix[k].Count > 0) m.SetTriangles(ix[k], s++);
        m.RecalculateBounds();
        if (pay > 0)
        {
            var b = m.bounds;
            b.Expand(pay * 2);
            m.bounds = b;
        }
        return m;
    }
}
