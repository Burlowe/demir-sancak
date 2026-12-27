using System.Collections.Generic;
using UnityEngine;

/// <summary>Haritanin canli susleri: kus surulerı, rotasinda gezen gemiler, limanda salinan tekneler, kopru ve deniz ayrintilari.</summary>
public sealed class DunyaCanli
{
    sealed class Gemi { public Transform t; public Vector2[] n; public float s, boy, hiz; public float[] top; }
    struct Suru { public Vector2 o; public float r, faz, y, hiz; public int n; }

    readonly DunyaGorunum d;
    readonly DunyaFigurler f;
    readonly List<Gemi> gemi = new List<Gemi>();
    readonly List<Transform> bagli = new List<Transform>(), cark = new List<Transform>();
    readonly Suru[] suru = new Suru[9];
    readonly int fKus, fAt0, fAt1, fKoyun;

    /// <summary>Yilki ve koyun suruleri: agir agir otlar, yilkilar arada bir kosar.</summary>
    sealed class Yilki { public Vector2 o; public float r, faz, adim, hiz; public int n; public bool at; }
    readonly Yilki[] yilki = {
        new Yilki { o = new Vector2(694, 286), r = 9, n = 8, at = true }, new Yilki { o = new Vector2(848, 206), r = 10, n = 9, at = true }, new Yilki { o = new Vector2(806, 362), r = 8, n = 6, at = true },
        new Yilki { o = new Vector2(926, 292), r = 9, n = 8, at = true }, new Yilki { o = new Vector2(684, 150), r = 9, n = 7, at = true }, new Yilki { o = new Vector2(286, 196), r = 4, n = 11 }, new Yilki { o = new Vector2(176, 318), r = 4, n = 12 }, new Yilki { o = new Vector2(420, 224), r = 4, n = 10 } };

    public DunyaCanli(DunyaGorunum g, DunyaVeri v, DunyaFigurler fig, DunyaYerler y)
    {
        d = g;
        f = fig;
        fKus = f.No("kus");
        fAt0 = f.No("f_at0");
        fAt1 = f.No("f_at1");
        fKoyun = f.No("f_koyun");
        for (int i = 0; i < yilki.Length; i++) yilki[i].faz = i * 1.7f;
        var kok = new GameObject("Gemiler").transform;
        kok.SetParent(g.transform, false);
        for (int i = 0; i < v.gemiRota.Count; i++)
        {
            var r = v.gemiRota[i];
            int n = r.orgu == "gemi_0" ? 4 : r.orgu == "kayik" ? 2 : 2;
            for (int k = 0; k < n; k++)
            {
                var o = new GameObject(r.orgu);
                o.transform.SetParent(kok, false);
                o.AddComponent<MeshFilter>().sharedMesh = v.Orgu(r.orgu);
                o.AddComponent<MeshRenderer>().sharedMaterial = y.SahipMat(g.SancakAl(r.orgu == "gemi_2" ? 2 : k % 2 == 0 ? 0 : 1, false));
                o.transform.localScale = Vector3.one * (r.orgu == "kayik" ? 1.1f : 1.35f);
                var q = new Gemi { t = o.transform, n = Egri(r.n), hiz = r.orgu == "kayik" ? .5f : 1.5f + .3f * k };
                q.top = new float[q.n.Length + 1];
                for (int j = 1; j <= q.n.Length; j++) q.top[j] = q.top[j - 1] + (q.n[j % q.n.Length] - q.n[j - 1]).magnitude;
                q.boy = q.top[q.n.Length];
                q.s = q.boy * k / n;
                gemi.Add(q);
            }
        }
        foreach (var r in GameObject.Find("Kesif").GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name == "sudeg" && v.NoktaBul("sudeg", "cark") is { } n) cark.Add(Cark(v, r.transform, n));
            if (!r.name.StartsWith("gemi") && r.name != "kayik") continue;
            bagli.Add(r.transform);
            r.sharedMaterial = y.SahipMat(g.SancakAl(r.name == "gemi_2" ? 2 : 0, false));
        }
        var z = new System.Random(5);
        for (int i = 0; i < suru.Length; i++)
            suru[i] = new Suru { o = new Vector2(120 + (float)z.NextDouble() * 780, 80 + (float)z.NextDouble() * 600), r = 14 + (float)z.NextDouble() * 22, faz = (float)z.NextDouble() * 6, y = 17 + (float)z.NextDouble() * 9, hiz = 4 + (float)z.NextDouble() * 2, n = 5 + z.Next(8) };
        suru[0].o = new Vector2(452, 584);                                // Hrafnborg kuzgunlari
        suru[0].r = 9;
        suru[0].n = 12;
        suru[1].o = new Vector2(70, 230);
        suru[2].o = new Vector2(432, 66);
    }

    void Yilkilar(float dt)
    {
        if (d.kamera.uzak > 210) return;
        for (int i = 0; i < yilki.Length; i++)
        {
            var y = yilki[i];
            if ((y.o - d.kamera.odak).sqrMagnitude > 170 * 170) continue;
            float kos = y.at ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, .75f, Mathf.Sin(Time.time * .10f + i * 2.1f))) : 0;
            y.hiz = Mathf.MoveTowards(y.hiz, y.at ? kos * 5.5f : 0, dt * 2.5f);
            y.faz += dt * y.hiz / y.r;
            y.adim += dt * Mathf.Min(y.hiz / 2.3f, 2.4f);
            for (int k = 0; k < y.n; k++)
            {
                float a = y.faz - (k / 2) * (y.at ? .20f : .52f), r = y.r + (k % 2 == 0 ? -.9f : .9f) + Mathf.Sin(k * 2.7f) * .7f, ot = Mathf.Sin(k * 5.1f + i);
                var p = new Vector2(y.o.x + Mathf.Cos(a) * r, y.o.y + Mathf.Sin(a) * r);
                var q = d.Konum3(p);
                if (q.y < .5f) continue;
                // otlarken herkes baska yone bakar, kosarken akis yonune
                float yon = Mathf.LerpAngle((-a + ot * 1.6f) * Mathf.Rad2Deg, -a * Mathf.Rad2Deg, Mathf.Clamp01(y.hiz * .6f)) * Mathf.Deg2Rad;
                f.Ekle(y.at ? k % 3 == 0 ? fAt1 : fAt0 : fKoyun, q, yon, y.adim + k * .23f, y.hiz < .2f ? 0 : Mathf.Lerp(.5f, 1, y.hiz / 5), y.at ? .82f : .8f, 1, Color.white, Color.white);
                if (y.hiz > 3 && Random.value < dt * .8f) d.efekt.Toz(q, 1, false);
            }
        }
    }

    static Transform Cark(DunyaVeri v, Transform e, DunyaVeri.Nokta n)
    {
        var g = new GameObject("cark");
        g.transform.SetParent(e, false);
        g.transform.localPosition = n.p;
        g.AddComponent<MeshFilter>().sharedMesh = v.Orgu("cark");
        g.AddComponent<MeshRenderer>().sharedMaterial = v.mMinyatur;
        return g.transform;
    }

    static Vector2[] Egri(Vector2[] n)
    {
        var l = new List<Vector2>();
        int m = n.Length;
        for (int k = 0; k < m; k++)
        {
            Vector2 a = n[(k + m - 1) % m], b = n[k], c = n[(k + 1) % m], e = n[(k + 2) % m];
            for (int j = 0; j < 10; j++)
            {
                float t = j / 10f, t2 = t * t, t3 = t2 * t;
                l.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * t2 + (3 * b - a - 3 * c + e) * t3));
            }
        }
        return l.ToArray();
    }

    static Vector2 Al(Gemi g, float s)
    {
        s = Mathf.Repeat(s, g.boy);
        int a = 0, b = g.n.Length;
        while (b - a > 1) { int o = (a + b) / 2; if (g.top[o] <= s) a = o; else b = o; }
        return Vector2.Lerp(g.n[a], g.n[(a + 1) % g.n.Length], (s - g.top[a]) / Mathf.Max(.001f, g.top[a + 1] - g.top[a]));
    }

    public void Guncelle(float dt)
    {
        float t = Time.time;
        foreach (var g in gemi)
        {
            g.s += dt * g.hiz;
            Vector2 p = Al(g, g.s), q = Al(g, g.s + 5);
            var y = q - p;
            g.t.SetPositionAndRotation(new Vector3(p.x, -.04f + Mathf.Sin(t * .9f + g.s) * .05f, p.y), Quaternion.Euler(Mathf.Sin(t * .8f + g.boy) * 2.0f, Mathf.Atan2(y.x, y.y) * Mathf.Rad2Deg, 3 + Mathf.Sin(t * 1.1f + g.boy) * 3.0f));
        }
        foreach (var c in cark) c.localRotation *= Quaternion.Euler(0, 0, 36 * dt);
        for (int i = 0; i < bagli.Count; i++)
        {
            var e = bagli[i].eulerAngles;
            bagli[i].rotation = Quaternion.Euler(Mathf.Sin(t * .9f + i * 2) * 1.8f, e.y, Mathf.Sin(t * 1.2f + i) * 3.2f);
        }
        Yilkilar(dt);
        if (d.isik.gece > .8f || d.isik.Yagmur > .6f || d.kamera.uzak > 260) return;
        for (int i = 0; i < suru.Length; i++)
        {
            ref var s = ref suru[i];
            s.faz += dt * s.hiz / s.r;
            if ((s.o - d.kamera.odak).sqrMagnitude > 200 * 200) continue;
            for (int k = 0; k < s.n; k++)
            {
                float a = s.faz - k * .11f - (k % 2) * .06f, r = s.r + Mathf.Sin(a * 3 + k) * 2.4f + (k % 3 - 1) * 1.3f;
                var p = new Vector3(s.o.x + Mathf.Cos(a) * r * 1.4f, s.y + Mathf.Sin(a * 2 + k) * 1.6f, s.o.y + Mathf.Sin(a) * r);
                p.y += d.ZeminY(new Vector2(p.x, p.z)) * .6f;
                f.Ekle(fKus, p, Mathf.Atan2(-Mathf.Sin(a) * 1.4f, Mathf.Cos(a)), Time.time * 2.6f + k * .37f, 1, 1.15f, 1, Color.white, Color.white);
            }
        }
    }
}
