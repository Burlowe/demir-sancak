using System.Collections.Generic;
using UnityEngine;

/// <summary>Yipranan kalkanin gorunen hali: kenarindan parcalar kopmus orguler calisma aninda uretilir ve saklanir.</summary>
public static class KalkanHasar
{
    static readonly Dictionary<string, Mesh[]> onbellek = new Dictionary<string, Mesh[]>();
    static readonly List<Vector3> v = new List<Vector3>();
    static readonly List<int> uc = new List<int>();

    /// <summary>kademe 0: saglam, 1: yarik, 2: paramparca.</summary>
    public static Mesh Al(string ad, int kademe)
    {
        // karakter gorevinin hazirladigi kirik model varsa o kullanilir
        var hazir = kademe >= 2 ? Varliklar.I.Silah(ad + "_kirik") : null;
        if (hazir) return hazir;
        var m = Varliklar.I.Silah(ad);
        if (kademe <= 0 || !m || !m.isReadable) return m;
        if (!onbellek.TryGetValue(ad, out var l)) onbellek[ad] = l = new Mesh[3];
        if (!l[kademe]) l[kademe] = Kopar(m, kademe, ad.Length * 7 + kademe);
        return l[kademe];
    }

    /// <summary>Kalkan yuzunde (yerel x-y) birkac kama bicimli gedik acar.</summary>
    static Mesh Kopar(Mesh m, int kademe, int tohum)
    {
        var r = Object.Instantiate(m);
        r.name = m.name + "_hasar" + kademe;
        m.GetVertices(v);
        var rs = new System.Random(tohum);
        int gedik = kademe == 1 ? 2 : 5;
        float derin = kademe == 1 ? .30f : .52f;
        Vector3 c = m.bounds.center;
        Vector3 e = m.bounds.extents;
        var aci = new float[gedik];
        var en = new float[gedik];
        for (int i = 0; i < gedik; i++)
        {
            aci[i] = (float)rs.NextDouble() * Mathf.PI * 2;
            en[i] = .16f + (float)rs.NextDouble() * .16f;
        }
        for (int s = 0; s < m.subMeshCount; s++)
        {
            m.GetTriangles(uc, s);
            int k = 0;
            for (int i = 0; i < uc.Count; i += 3)
            {
                Vector3 o = (v[uc[i]] + v[uc[i + 1]] + v[uc[i + 2]]) / 3;
                if (Gedikte((o.x - c.x) / Mathf.Max(.01f, e.x), (o.y - c.y) / Mathf.Max(.01f, e.y), aci, en, derin)) continue;
                uc[k] = uc[i];
                uc[k + 1] = uc[i + 1];
                uc[k + 2] = uc[i + 2];
                k += 3;
            }
            uc.RemoveRange(k, uc.Count - k);
            r.SetTriangles(uc, s);
        }
        return r;
    }

    static bool Gedikte(float x, float y, float[] aci, float[] en, float derin)
    {
        float u = Mathf.Sqrt(x * x + y * y);
        float a = Mathf.Atan2(y, x);
        for (int i = 0; i < aci.Length; i++)
        {
            float f = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, aci[i] * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            if (f < en[i] && u > 1 - derin * (1 - f / en[i])) return true;
        }
        return false;
    }
}
