using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Susleme yeri arama: arazi egimi, engel boslugu, savas icin onemli noktalara uzaklik. Hicbir susleme yurunebilir alani kapatmaz.</summary>
public class YilbasiYer
{
    const int Arazi = 1 << 8, Engel = 1 << 9 | 1 << 11;
    public readonly System.Random rs;
    readonly List<Vector4> yasak = new List<Vector4>();           // xyz, yaricap
    readonly HaritaBilgi h;
    readonly NavMeshPath yol = new NavMeshPath();
    readonly List<Vector3> anaYol = new List<Vector3>();

    public IReadOnlyList<Vector3> AnaYol => anaYol;

    public YilbasiYer(HaritaBilgi h, int tohum)
    {
        this.h = h;
        rs = new System.Random(tohum);
        bool menu = h.gameObject.scene.name == "Menu", talim = h.yaricap < 30;
        if (!menu && !talim)
        {
            Yasakla(h.us0, 30);
            if (h.avlu) Yasakla(h.us1, 7); else Yasakla(h.us1, 30);
        }
        if (talim) Yasakla(h.merkezT, h.yaricap + 1.2f);
        Yasakla(h.avlu, 9.5f);
        foreach (var t in h.cephane) Yasakla(t, 2.4f);
        foreach (var t in h.mancinik) Yasakla(t, 6);
        foreach (var t in h.merdivenAlt) Yasakla(t, 3.2f);
        foreach (var t in h.merdivenUst) Yasakla(t, 2.2f);
        foreach (var t in h.icYuva) Yasakla(t, menu ? .7f : 1.5f);
        foreach (var t in h.surYuva) Yasakla(t, 1.2f);
        foreach (var t in h.atesler) Yasakla(t, 1.1f);
        if (h.kocBas && h.kocSon)
            for (int i = 0; i <= 40; i++) yasak.Add(Yaz(Vector3.Lerp(h.kocBas.position, h.kocSon.position, i / 40f), 3.3f));
        if (h.kapi)
        {
            var k = h.kapi.transform;
            for (int i = -4; i <= 6; i++) yasak.Add(Yaz(k.position + k.forward * (i * 2.4f), 3.2f));
        }
        foreach (var g in h.bitkiler)                              // agac ve cali GPU ile cizilir, carpistiricisi olmayabilir
        {
            if (!System.Array.Exists(new[]{"mese","kayin","hus","guz","ladin","cam","kuru","cali"}, a => g.ad.StartsWith(a))) continue;
            float r = g.ad.StartsWith("cali") || g.ad.StartsWith("egrelti") ? .55f : 1.5f;
            foreach (var y in g.yer)
            {
                var k = Hucre(y.x, y.z);
                if (!bitki.TryGetValue(k, out var l)) bitki[k] = l = new List<Vector3>();
                l.Add(new Vector3(y.x, r * y.w, y.z));
            }
        }
        YolBul();
    }

    readonly Dictionary<Vector2Int, List<Vector3>> bitki = new Dictionary<Vector2Int, List<Vector3>>();   // x, yaricap, z

    static Vector2Int Hucre(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / 6), Mathf.FloorToInt(z / 6));

    bool BitkiVar(Vector3 p, float r)
    {
        var c = Hucre(p.x, p.z);
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                if (bitki.TryGetValue(new Vector2Int(c.x + i, c.y + j), out var l))
                    foreach (var b in l) if ((b.x - p.x) * (b.x - p.x) + (b.z - p.z) * (b.z - p.z) < (b.y + r) * (b.y + r)) return true;
        return false;
    }

    static Vector4 Yaz(Vector3 p, float r) => new Vector4(p.x, p.y, p.z, r);

    void Yasakla(Transform t, float r) { if (t) yasak.Add(Yaz(t.position, r)); }

    public void Yasakla(Vector3 p, float r) => yasak.Add(Yaz(p, r));

    void YolBul()
    {
        if (!h.us0 || !h.us1) return;
        var son = h.avlu && h.kapi ? h.kapi.transform.position - h.kapi.transform.forward * 5 : h.us1.position;
        if (NavMesh.SamplePosition(h.us0.position, out var a, 4, NavMesh.AllAreas) && NavMesh.SamplePosition(son, out var b, 6, NavMesh.AllAreas) && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, yol))
            anaYol.AddRange(yol.corners);
        else { anaYol.Add(h.us0.position); anaYol.Add(son); }
    }

    public float R(float a, float b) => a + (float)rs.NextDouble() * (b - a);

    public static bool Zemin(Vector3 p, out RaycastHit z) => Physics.Raycast(new Vector3(p.x, p.y + 60, p.z), Vector3.down, out z, 160, Arazi, QueryTriggerInteraction.Ignore);

    public static Vector3 Yere(Vector3 p) => Zemin(p, out var z) ? z.point : p;

    /// <summary>Ana yola (iki ordu arasi en kisa yol) uzaklik.</summary>
    public float YolUzak(Vector3 p)
    {
        float e = 1e9f;
        for (int i = 1; i < anaYol.Count; i++)
        {
            var a = anaYol[i - 1];
            var b = anaYol[i];
            a.y = b.y = p.y;
            var d = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(.01f, d.sqrMagnitude));
            e = Mathf.Min(e, (p - a - d * t).magnitude);
        }
        return e;
    }

    /// <summary>p cevresinde r yaricapli, boy yuksekliginde bos ve duz yer var mi; yer = zemine oturmus nokta.</summary>
    public bool Uygun(Vector3 p, float r, float boy, out Vector3 yer, float egim = .90f, bool yasakBak = true)
    {
        yer = p;
        if (!Zemin(p, out var z) || z.normal.y < egim) return false;
        yer = z.point;
        if (yasakBak)
            foreach (var y in yasak)
            {
                float dx = y.x - yer.x, dz = y.z - yer.z, m = y.w + r;
                if (dx * dx + dz * dz < m * m && Mathf.Abs(y.y - yer.y) < 5) return false;
            }
        if (BitkiVar(yer, r)) return false;
        // catinin altinda ya da duvarin icinde olmasin
        if (Physics.Raycast(yer + Vector3.up * 40, Vector3.down, out var u, 39.6f, Engel, QueryTriggerInteraction.Ignore) && u.point.y > yer.y + .3f) return false;
        return !Physics.CheckCapsule(yer + Vector3.up * (r + .25f), yer + Vector3.up * Mathf.Max(r + .3f, boy - r), r, Engel, QueryTriggerInteraction.Ignore);
    }

    /// <summary>c cevresindeki r0-r1 halkasinda en yuksek puanli uygun yer.</summary>
    public bool Ara(Vector3 c, float r0, float r1, float acik, float boy, out Vector3 yer, System.Func<Vector3, float> puan = null, int deneme = 90, bool yasakBak = true)
    {
        yer = c;
        float en = -1e9f;
        for (int i = 0; i < deneme; i++)
        {
            float a = R(0, Mathf.PI * 2), d = Mathf.Sqrt(R(r0 * r0, r1 * r1));
            var p = c + new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d);
            if (!Uygun(p, acik, boy, out var y, .90f, yasakBak)) continue;
            float q = puan != null ? puan(y) : R(0, 1);
            if (q <= en) continue;
            en = q;
            yer = y;
        }
        return en > -1e8f;
    }

    /// <summary>Gorunen yapi orguleri: yerlestirme surerken bu katmana gecici carpistirici konur (oyundaki carpistiricilar sadelestirilmis olabilir).</summary>
    public const int Kalip = 12;

    /// <summary>Duvar bul: p'den d yonune isin, gorunen yapi yuzeyine.</summary>
    public static bool Duvar(Vector3 p, Vector3 d, float uz, out RaycastHit v) => Physics.Raycast(p, d, out v, uz, 1 << Kalip, QueryTriggerInteraction.Ignore);

    /// <summary>Merdiven, kapi gibi noktalara d'den yakin mi (duvar dibi susleri icin).</summary>
    public bool KritikYakin(Vector3 p, float d)
    {
        foreach (var t in h.merdivenAlt) if (t && Yatay(t.position, p) < d) return true;
        foreach (var t in h.merdivenUst) if (t && Yatay(t.position, p) < d) return true;
        if (h.kapi && Yatay(h.kapi.transform.position, p) < 3.2f + d) return true;
        return false;
    }

    public static float Yatay(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
}
