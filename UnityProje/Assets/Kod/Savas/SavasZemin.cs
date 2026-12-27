using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Savas alaninin onbellekli zemini. Arazi yuksekligi diziden okunur; fizik isini yalniz yapi (sur, kopru, ev) yakininda atilir.
/// Yurunebilirlik hucre hucre bir kez sorulur ve saklanir; acik arazide yuruyen asker icin NavMesh cagrisi yapilmaz.
/// </summary>
public static class SavasZemin
{
    const byte Yapi = 1;    // ustunde durulabilen cisim var: zemin icin isin gerekir
    const byte Acik = 2;    // hucrenin tamami yurunebilir
    const byte Kenar = 4;   // engel ya da navmesh kenari yakin: NavMesh'e sor
    const float KenarPay = .8f;
    const int TepeBoy = 3;
    const float EsyaBoy = 2.2f;   // yerdeki fici, saman, dusen kapi gibi fizik esyalarinin azami boyu

    /// <summary>Siper olabilecek engel (agac, kaya, duvar, araba).</summary>
    public struct Engel
    {
        public Vector3 merkez;
        public float yaricap, boy;
    }

    static float[] yuk;
    static int n;
    static float ax, ay, az, tersHucre;

    static byte[] isaret;
    static float[] tepe;
    static int gen, tGen;
    static float gx, gz;

    public static readonly List<Engel> engeller = new List<Engel>();

    public static void Kur(HaritaBilgi h)
    {
        yuk = null;
        var t = h.arazi ? h.arazi : Terrain.activeTerrain;
        if (t) AraziOku(t);
        gen = Mathf.CeilToInt(h.yaricap * 2 + 60);
        tGen = gen / TepeBoy + 2;
        gx = Mathf.Floor(h.merkez.x - gen * .5f);
        gz = Mathf.Floor(h.merkez.z - gen * .5f);
        isaret = new byte[gen * gen];
        tepe = new float[tGen * tGen];
        for (int i = 0; i < tepe.Length; i++) tepe[i] = -999;
        engeller.Clear();
        foreach (var c in Object.FindObjectsByType<Collider>())
        {
            if (c.gameObject.layer == 9 && !c.isTrigger) YapiEkle(c);
        }
    }

    public static void Temizle()
    {
        yuk = null;
        isaret = null;
        engeller.Clear();
    }

    static void AraziOku(Terrain t)
    {
        var td = t.terrainData;
        n = td.heightmapResolution;
        var h = td.GetHeights(0, 0, n, n);
        var p = t.transform.position;
        ax = p.x;
        ay = p.y;
        az = p.z;
        tersHucre = (n - 1) / td.size.x;
        yuk = new float[n * n];
        float b = td.size.y;
        for (int j = 0; j < n; j++)
        {
            for (int i = 0; i < n; i++) yuk[j * n + i] = ay + h[j, i] * b;
        }
    }

    /// <summary>Sonradan kurulan bir cismi (mancinik gibi) izgaraya isler.</summary>
    public static void YapiEkle(Collider c)
    {
        if (isaret == null) return;
        var b = c.bounds;
        bool agac = c is CapsuleCollider;
        float pay = agac ? .3f : .6f;
        Isaretle(b, agac ? Kenar : (byte)(Yapi | Kenar), pay);
        TepeYaz(b);
        float yari = agac ? ((CapsuleCollider)c).radius : Mathf.Max(b.extents.x, b.extents.z);
        if (b.size.y > .8f && yari < 6) engeller.Add(new Engel { merkez = new Vector3(b.center.x, b.min.y, b.center.z), yaricap = yari, boy = b.size.y });
    }

    static void Isaretle(Bounds b, byte ne, float pay)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(b.min.x - pay - gx));
        int x1 = Mathf.Min(gen - 1, Mathf.FloorToInt(b.max.x + pay - gx));
        int z0 = Mathf.Max(0, Mathf.FloorToInt(b.min.z - pay - gz));
        int z1 = Mathf.Min(gen - 1, Mathf.FloorToInt(b.max.z + pay - gz));
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++) isaret[z * gen + x] |= ne;
        }
    }

    static void TepeYaz(Bounds b)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt((b.min.x - gx) / TepeBoy) - 1, 0, tGen - 1);
        int x1 = Mathf.Clamp(Mathf.FloorToInt((b.max.x - gx) / TepeBoy) + 1, 0, tGen - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((b.min.z - gz) / TepeBoy) - 1, 0, tGen - 1);
        int z1 = Mathf.Clamp(Mathf.FloorToInt((b.max.z - gz) / TepeBoy) + 1, 0, tGen - 1);
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++) tepe[z * tGen + x] = Mathf.Max(tepe[z * tGen + x], b.max.y);
        }
    }

    /// <summary>Yurunebilir alan degisti (kapi kirildi): saklanan cevaplar silinir.</summary>
    public static void NavDegisti()
    {
        if (isaret == null) return;
        for (int i = 0; i < isaret.Length; i++) isaret[i] = (byte)((isaret[i] & Yapi) != 0 ? Yapi | Kenar : 0);
    }

    // ---------------------------------------------------------------- yukseklik
    public static bool Hazir => yuk != null;

    public static float Yukseklik(float x, float z)
    {
        float u = (x - ax) * tersHucre;
        float v = (z - az) * tersHucre;
        int i = (int)u;
        int j = (int)v;
        if (u < 0 || v < 0 || i >= n - 1 || j >= n - 1) return ay;
        u -= i;
        v -= j;
        int k = j * n + i;
        float a = yuk[k];
        float d = yuk[k + n + 1];
        if (u > v)
        {
            float b = yuk[k + 1];
            return a + (b - a) * u + (d - b) * v;
        }
        float c = yuk[k + n];
        return a + (d - c) * u + (c - a) * v;
    }

    /// <summary>Verilen yonde egim: metre basina yukselme (+ yokus yukari).</summary>
    public static float Egim(Vector3 p, Vector3 yon)
    {
        if (yuk == null || YapiVar(p.x, p.z)) return 0;
        return (Yukseklik(p.x + yon.x * .8f, p.z + yon.z * .8f) - Yukseklik(p.x - yon.x * .8f, p.z - yon.z * .8f)) / 1.6f;
    }

    static int Yer(float x, float z)
    {
        int i = (int)(x - gx);
        int j = (int)(z - gz);
        if (x < gx || z < gz || i >= gen || j >= gen) return -1;
        return j * gen + i;
    }

    public static bool YapiVar(float x, float z)
    {
        int i = Yer(x, z);
        return i < 0 || (isaret[i] & Yapi) != 0;
    }

    /// <summary>p noktasindan asagi en cok m metre icindeki zemin.</summary>
    public static bool Zemin(Vector3 p, float m, out Vector3 z)
    {
        if (yuk != null && !YapiVar(p.x, p.z))
        {
            float y = Yukseklik(p.x, p.z);
            float d = p.y - y;
            z = d >= 0 && d <= m ? new Vector3(p.x, y, p.z) : p;
            return d >= 0 && d <= m;
        }
        if (Physics.Raycast(p, Vector3.down, out var h, m, Savas.DuvarMaske, QueryTriggerInteraction.Ignore))
        {
            z = h.point;
            return true;
        }
        z = p;
        return false;
    }

    // ---------------------------------------------------------------- yurunebilirlik
    /// <summary>Nokta, cevresiyle birlikte engelsiz arazi mi? Cevap hucre basina bir kez hesaplanir.</summary>
    public static bool Serbest(Vector3 p)
    {
        int i = yuk == null ? -1 : Yer(p.x, p.z);
        if (i < 0) return false;
        byte b = isaret[i];
        if ((b & Kenar) != 0) return false;
        if ((b & Acik) == 0 && !HucreSor(i)) return false;
        return Mathf.Abs(p.y - Yukseklik(p.x, p.z)) < 1.6f;
    }

    static bool HucreSor(int i)
    {
        float x = gx + i % gen + .5f;
        float z = gz + i / gen + .5f;
        var c = new Vector3(x, Yukseklik(x, z), z);
        bool acik = NavMesh.SamplePosition(c, out var h, .7f, NavMesh.AllAreas)
            && Geo.DuzKare(h.position, c) < .02f
            && NavMesh.FindClosestEdge(h.position, out var e, NavMesh.AllAreas)
            && e.distance > KenarPay;
        isaret[i] |= acik ? Acik : Kenar;
        return acik;
    }

    /// <summary>Iki nokta arasi (en cok azami metre) saklanan bilgiyle tamamen acik mi? False: bilinmiyor, NavMesh'e sorulmali.</summary>
    public static bool AcikHat(Vector3 a, Vector3 b, float azami = 40)
    {
        float dx = b.x - a.x;
        float dz = b.z - a.z;
        float m = Mathf.Sqrt(dx * dx + dz * dz);
        if (m < .01f) return true;
        dx /= m;
        dz /= m;
        float son = Mathf.Min(m, azami);
        for (float s = 0; s < son; s += .95f)
        {
            float x = a.x + dx * s;
            float z = a.z + dz * s;
            int i = yuk == null ? -1 : Yer(x, z);
            if (i < 0 || (isaret[i] & Kenar) != 0) return false;
            if ((isaret[i] & Acik) == 0 && !HucreSor(i)) return false;
        }
        return Mathf.Abs(a.y - Yukseklik(a.x, a.z)) < 1.6f;
    }

    /// <summary>Ucan bir cismin a-b adimi icinde carpabilecegi bir sey olabilir mi? False: fizik isini gereksiz.</summary>
    public static bool CarpabilirMi(Vector3 a, Vector3 b)
    {
        if (yuk == null) return true;
        float y = Mathf.Min(a.y, b.y);
        return y < TepeAl(a) || y < TepeAl(b) || y < Yukseklik(a.x, a.z) + EsyaBoy || y < Yukseklik(b.x, b.z) + EsyaBoy;
    }

    static float TepeAl(Vector3 p)
    {
        int i = (int)((p.x - gx) / TepeBoy);
        int j = (int)((p.z - gz) / TepeBoy);
        if (p.x < gx || p.z < gz || i >= tGen || j >= tGen) return 999;
        return tepe[j * tGen + i];
    }
}
