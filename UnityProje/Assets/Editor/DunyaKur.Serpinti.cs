using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Agac, kaya, cali, cim ve ekin yerleri: iklime, egime, orman yogunluguna gore; yol, nehir, tarla ve yerlesimler bos kalir.</summary>
public static partial class DunyaKur
{
    static readonly Dictionary<string, List<Vector4>> serp = new Dictionary<string, List<Vector4>>();

    static float Zar(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777216f;
        }
    }

    static void Koy(string ad, float x, float z, float olcek, float gomme = 0)
    {
        lock (serp)
        {
            if (!serp.TryGetValue(ad, out var l)) serp[ad] = l = new List<Vector4>();
            l.Add(new Vector4(x, Al(yuk, x, z) - gomme, z, olcek));
        }
    }

    static float Egim(float x, float z)
    {
        float a = Al(yuk, x - .8f, z) - Al(yuk, x + .8f, z), b = Al(yuk, x, z - .8f) - Al(yuk, x, z + .8f);
        return Mathf.Sqrt(a * a + b * b) / 1.6f;
    }

    static bool Bos(float x, float z, float yolPay, float yerPay)
    {
        if (Al(yolU, x, z) < yolPay || Al(nehU, x, z) < 1 || TarlaTur(x, z) != 0) return false;
        var p = new Vector2(x, z);
        for (int s = 0; s < DunyaUret.Yerler.Length; s++)
            if ((DunyaUret.Yerler[s].p - p).magnitude < Yaricap(s) + yerPay) return false;
        foreach (var c in DunyaUret.Kamplar) if ((c.p - p).magnitude < 6.4f + yerPay) return false;
        foreach (var k in kesifYer) if ((new Vector2(k.x, k.z) - p).magnitude < k.w + yerPay) return false;
        return true;
    }

    static readonly List<Vector4> kesifYer = new List<Vector4>();        // xz konum, w yaricap

    static void Izgara(float ara, int tohum, Action<float, float, int, int> f)
    {
        int nx = (int)(1080 / ara), ny = (int)(840 / ara);
        Parallel.For(0, ny, j =>
        {
            for (int i = 0; i < nx; i++)
                f(-40 + (i + .1f + .8f * Zar(i, j, tohum)) * ara, -40 + (j + .1f + .8f * Zar(i, j, tohum + 1)) * ara, i, j);
        });
    }

    static void SerpintiKur()
    {
        serp.Clear();
        Agaclar();
        KayalarCalilar();
        Cimler();
        Ekinler();
        MinyaturAgaclari();
        // hucre sirasina diz ve yaz
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(serp.Count);
        int top = 0;
        var adlar = new List<string>(serp.Keys);
        adlar.Sort(StringComparer.Ordinal);
        foreach (var ad in adlar)
        {
            var l = serp[ad];
            l.Sort((a, b) =>
            {
                int c = DunyaCizim.Hucre(a.x, a.z).CompareTo(DunyaCizim.Hucre(b.x, b.z));
                if (c == 0) c = a.x.CompareTo(b.x);
                return c != 0 ? c : a.z.CompareTo(b.z);
            });
            w.Write(ad);
            w.Write(l.Count);
            foreach (var o in l) { w.Write(o.x); w.Write(o.y); w.Write(o.z); w.Write(o.w); }
            top += l.Count;
            Debug.Log($"DUNYA serpinti {ad}: {l.Count}");
        }
        File.WriteAllBytes(D + "serpinti.bytes", ms.ToArray());
        Debug.Log($"DUNYA serpinti toplam {top}");
    }

    static void Agaclar()
    {
        Izgara(1.72f, 1, (x, z, i, j) =>
        {
            float h = Al(yuk, x, z);
            if (h < .75f || Al(kiyiU, x, z) < 3 || h > 27) return;
            float kz = DunyaUret.Kuzey(x, z), bz = DunyaUret.Bozkirlik(x, z), o = DunyaUret.Orman(x, z), dag = Al(dagM, x, z), z0 = Zar(i, j, 5), z1 = Zar(i, j, 6);
            float ol = Yum(.16f, .55f, o) * .95f;
            float koru = Gurultu.Fbm(x, z, .055f, 3, 91);
            if (ol < .1f) ol = Mathf.Max(ol, Mathf.Lerp(Mathf.Lerp(.30f, .05f, bz), .20f, kz) * Yum(.20f, .42f, koru) + Mathf.Lerp(.014f, .006f, bz));
            if (dag > .2f) ol = Mathf.Max(ol, Yum(-.10f, .22f, Gurultu.Fbm(x, z, .035f, 3, 92)) * Yum(27, 13, h) * .85f * (1 - bz * .6f));
            if (z0 > ol) return;
            float eg = Egim(x, z);
            if (eg > 1.05f || !Bos(x, z, 1.55f, 1.4f)) return;
            float b = (.78f + .46f * z1) * Mathf.Lerp(.80f, 1.06f, Yum(.2f, .8f, o));
            var p = new Vector2(x, z);
            float sik = Mathf.Max(1 - Yum(20, 60, (p - new Vector2(562, 262)).magnitude), 1 - Yum(18, 52, (p - new Vector2(120, 424)).magnitude));
            float t = Zar(i, j, 7);
            string ad;
            if (kz > .35f || h > 9.5f && dag > .15f) ad = t < .45f ? "cam0" : t < .75f ? "cam1" : t < .97f ? "cam2" : "kuru";
            else if (sik > .2f && t < .62f * sik) ad = t < .30f ? "cam0" : "cam2";
            else if (bz > .5f) ad = t < .55f ? "agac2" : t < .80f ? "agac0" : t < .90f ? "kuru" : "agac3";
            else ad = t < .42f ? "agac0" : t < .70f ? "agac1" : t < .92f ? "agac2" : "agac3";
            Koy(ad, x, z, b, .06f + eg * .22f);
        });
        // nehir boyunda kavak ve sogutler
        Izgara(3.1f, 11, (x, z, i, j) =>
        {
            float u = Al(nehU, x, z);
            if (u < 1.6f || u > 5.5f || Zar(i, j, 12) > .34f || Al(kiyiU, x, z) < 8) return;
            if (DunyaUret.Kuzey(x, z) > .4f || Egim(x, z) > .8f || !Bos(x, z, 1.7f, 1.5f)) return;
            Koy(Zar(i, j, 13) < .5f ? "agac3" : "agac1", x, z, .75f + .4f * Zar(i, j, 14), .1f);
        });
    }

    static void KayalarCalilar()
    {
        Izgara(3.4f, 21, (x, z, i, j) =>
        {
            float h = Al(yuk, x, z), k = Al(kiyiU, x, z);
            if (h < -.6f || k < -3) return;
            float eg = Egim(x, z), dag = Al(dagM, x, z), bz = DunyaUret.Bozkirlik(x, z), z0 = Zar(i, j, 22), z1 = Zar(i, j, 23);
            float ol = .012f + .035f * bz + dag * Yum(.35f, 1.0f, eg) * .34f + dag * .05f;
            if (k < 9 && eg > .35f) ol = .55f;
            if (Al(nehU, x, z) < 3 && Al(nehU, x, z) > -.6f) ol = Mathf.Max(ol, .10f);
            if (z0 > ol || Al(yolU, x, z) < 1.7f || TarlaTur(x, z) != 0) return;
            if (Al(nehU, x, z) > 1 && !Bos(x, z, 1.7f, 1.2f)) return;
            float b = (dag > .3f ? .8f : .42f) * (.5f + 1.3f * z1 * z1);
            float t = Zar(i, j, 24);
            Koy(dag > .4f && t < .45f ? "kaya1" : t < .7f ? "kaya0" : "kaya2", x, z, b, .10f * b);
        });
        Izgara(2.3f, 31, (x, z, i, j) =>
        {
            float h = Al(yuk, x, z);
            if (h < .8f || h > 16 || Al(kiyiU, x, z) < 4) return;
            float bz = DunyaUret.Bozkirlik(x, z), kz = DunyaUret.Kuzey(x, z), o = DunyaUret.Orman(x, z), n = Gurultu.Fbm(x, z, .08f, 3, 93);
            float kenar = Yum(.02f, .2f, o) * (1 - Yum(.4f, .7f, o));
            float ol = Mathf.Lerp(.035f, .10f, bz) * (1 + 3 * Yum(.1f, .4f, n)) * (1 - kz * .8f) + kenar * .30f;
            if (Zar(i, j, 32) > ol || Egim(x, z) > .9f || !Bos(x, z, 1.5f, 1.2f)) return;
            Koy(bz > .5f && Zar(i, j, 33) < .55f ? "cali1" : "cali0", x, z, .65f + .7f * Zar(i, j, 34), .03f);
        });
        // tarla kenarlarinda calidan cit
        for (int q = 0; q < citler.Count; q++)
        {
            var (a, b) = citler[q];
            int n = (int)((b - a).magnitude / .46f);
            for (int k = 0; k <= n; k++)
            {
                var p = Vector2.Lerp(a, b, k / (float)Mathf.Max(1, n));
                float x = p.x + (Zar(q, k, 41) - .5f) * .2f, z = p.y + (Zar(q, k, 42) - .5f) * .2f;
                if (Zar(q, k / 5, 44) < .16f || Al(yolU, x, z) < 1.3f || Al(nehU, x, z) < 1.5f) continue;
                if (Zar(q, k, 45) < .045f) Koy("agac0", x, z, .6f + .3f * Zar(q, k, 46), .06f);
                else Koy("cali0", x, z, .52f + .25f * Zar(q, k, 43), .05f);
            }
        }
    }

    static void Cimler()
    {
        Izgara(1.02f, 51, (x, z, i, j) =>
        {
            if (x < 0 || z < 0 || x > 1000 || z > 760) return;
            float h = Al(yuk, x, z);
            if (h < .7f || h > 15 || Al(kiyiU, x, z) < 4.5f) return;
            float kz = DunyaUret.Kuzey(x, z);
            if (kz > .30f) return;
            float o = DunyaUret.Orman(x, z), n = Gurultu.Fbm(x, z, .10f, 2, 94), bz = DunyaUret.Bozkirlik(x, z);
            if (Zar(i, j, 52) > .50f + n * .9f - o * .35f || Egim(x, z) > .75f || !Bos(x, z, 1.25f, .4f)) return;
            float t = Zar(i, j, 53);
            string ad = bz + (t - .5f) * .5f > .5f ? "ot1" : t > .93f - .12f * Yum(.1f, .4f, Gurultu.Fbm(x, z, .03f, 2, 95)) ? "ot2" : "ot0";
            Koy(ad, x, z, .85f + .75f * Zar(i, j, 54), .02f);
        });
    }

    static void Ekinler()
    {
        for (int q = 0; q < parseller.Count; q++)
        {
            var (m, tur, yon, w, d) = parseller[q];
            Vector2 ex = new Vector2(Mathf.Cos(yon), Mathf.Sin(yon)), ey = new Vector2(-ex.y, ex.x);
            float r = Mathf.Sqrt(w * w + d * d) / 2 + .5f;
            if (tur == 1 || tur == 2)
            {
                float a = tur == 1 ? .40f : .52f, b = tur == 1 ? .30f : .65f;
                int nx = (int)(r / a), ny = (int)(r / b);
                for (int j = -ny; j <= ny; j++)
                    for (int i = -nx; i <= nx; i++)
                    {
                        var p = m + ex * ((i + (Zar(i, j, q + 61) - .5f) * .3f) * a) + ey * (j * b);
                        if (TarlaTur(p.x, p.y) != tur || Al(yolU, p.x, p.y) < 1.2f) continue;
                        Koy(tur == 1 ? "ekin0" : "ekin1", p.x, p.y, .95f + .35f * Zar(i, j, q + 62), .02f);
                    }
            }
            else if (tur == 4)
                for (int k = 0; k < 5; k++)
                {
                    var p = m + new Vector2(Zar(q, k, 63) - .5f, Zar(q, k, 64) - .5f) * Mathf.Min(w, d) * .85f;
                    if (TarlaTur(p.x, p.y) == 4) Koy(Zar(q, k, 65) < .45f ? "saman" : "balya", p.x, p.y, .8f + .25f * Zar(q, k, 66), .02f);
                }
        }
    }

    /// <summary>Yerlesim icindeki bos yerlere Blender'in biraktigi agac isaretleri.</summary>
    static void MinyaturAgaclari()
    {
        for (int k = 0; k < veri.noktalar.Count; k++)
        {
            var n = veri.noktalar[k];
            if (!n.sahip.StartsWith("yer_")) continue;
            string ad = n.ad == "agac" ? (Zar(k, 1, 71) < .6f ? "agac0" : "agac1") : n.ad == "agac_kuru" ? (Zar(k, 1, 72) < .55f ? "agac3" : "agac2") : n.ad == "cam_kar" ? "cam1" : n.ad == "kuru_agac" ? "kuru" : null;
            if (ad == null) continue;
            var y = DunyaUret.Yerler[int.Parse(n.sahip.Substring(4))].p;
            Koy(ad, y.x + n.p.x, y.y + n.p.z, n.boy * .62f, .04f);
        }
    }
}
