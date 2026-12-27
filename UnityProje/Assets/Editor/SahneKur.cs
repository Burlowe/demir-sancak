using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Savas haritalarini kurar: arazi, zemin boyama, bitki, yapi, isik ve yurunebilir alan.
/// Bu dosya ortak araclardir; haritalar SahneKur.Doga / SahneKur.Yerlesim / SahneKur.Kale dosyalarinda, zemin ve ufuk SahneKur.Zemin'dedir.
/// </summary>
public static partial class SahneKur
{
    const string U = CevreDoku.U + "/Harita";
    /// <summary>Bu gorevin kurdugu sahneler (EditorBuildSettings'te baska sahneler korunur).</summary>
    public static readonly string[] Sahneler = { "Menu", "Ova", "Gecit", "Orman", "Bozkir", "Kar", "Dag", "Koy", "Kamp", "Talim", "Kale", "KaleBozkir", "KaleKuzey" };

    static Varliklar V => AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
    static CevreSeti SET;
    static HaritaBilgi H;
    static Terrain T;
    static Transform esya, carpan;
    /// <summary>Dolu yerler (xz konum, w yaricap), 8 m'lik hucrelerde. Bitki ve kaya serpilirken bunlardan kacinilir.</summary>
    static readonly Dictionary<long, List<Vector4>> dolu = new Dictionary<long, List<Vector4>>();
    const float DOLU_HUCRE = 8;

    // ------------------------------------------------------------------ gurultu ve bicim
    static float P(float x, float z, float f, int s = 0) => Mathf.PerlinNoise(x * f + 137.1f + s * 31.7f, z * f + 71.3f + s * 17.9f) * 2 - 1;

    static float Fbm(float x, float z, float f, int oktav, int s = 0)
    {
        float r = 0, a = 1, t = 0;
        for (int i = 0; i < oktav; i++)
        {
            r += a * P(x, z, f * (1 << i), s + i);
            t += a;
            a *= .5f;
        }
        return r / t;
    }

    /// <summary>Yumusak gecis: a'da 0, b'de 1.</summary>
    static float Y(float a, float b, float x)
    {
        x = Mathf.Clamp01((x - a) / (b - a));
        return x * x * (3 - 2 * x);
    }

    static float Uzaklik(float x, float z, float cx, float cz) => Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));

    static float Tepe(float x, float z, float cx, float cz, float r, float h)
    {
        float d = Uzaklik(x, z, cx, cz) / r;
        return h * Mathf.Exp(-d * d * 1.6f);
    }

    /// <summary>Kirik cizgiye uzaklik (yol, dere).</summary>
    static float Cizgi(float x, float z, params float[] n)
    {
        float en = 1e9f;
        for (int i = 0; i + 3 < n.Length; i += 2)
        {
            float ax = n[i], az = n[i + 1], bx = n[i + 2] - ax, bz = n[i + 3] - az;
            float t = Mathf.Clamp01(((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz));
            en = Mathf.Min(en, Uzaklik(x, z, ax + bx * t, az + bz * t));
        }
        return en;
    }

    // ------------------------------------------------------------------ yerlestirme
    static float Yer(float x, float z) => T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y;
    static Vector3 Yk(float x, float z, float dy = 0) => new Vector3(x, Yer(x, z) + dy, z);
    static long DoluAnahtar(int x, int z) => ((long)(x + 8192) << 20) | (uint)(z + 8192);

    static void Dolu(float x, float z, float r)
    {
        var v = new Vector4(x, 0, z, r);
        int x0 = Mathf.FloorToInt((x - r) / DOLU_HUCRE), x1 = Mathf.FloorToInt((x + r) / DOLU_HUCRE), z0 = Mathf.FloorToInt((z - r) / DOLU_HUCRE), z1 = Mathf.FloorToInt((z + r) / DOLU_HUCRE);
        for (int i = x0; i <= x1; i++)
            for (int j = z0; j <= z1; j++)
            {
                long k = DoluAnahtar(i, j);
                if (!dolu.TryGetValue(k, out var l)) dolu[k] = l = new List<Vector4>();
                l.Add(v);
            }
    }

    enum Carp { Yok, Orgu, Kutu }

    /// <summary>Esya koyar. Varsa _LOD1 ile ayrinti grubu, _carp ile sade carpisma kurar.</summary>
    static GameObject E(string ad, Vector3 p, float yon = 0, float olcek = 1, Carp carp = Carp.Orgu, Transform ust = null, int katman = 9, Material mat = null)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ust ? ust : esya);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yon, 0));
        g.transform.localScale = Vector3.one * olcek;
        g.layer = katman;
        g.isStatic = true;
        var m = V.Esya(ad);
        if (!m)
        {
            Debug.LogError("esya yok " + ad);
            return g;
        }
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat ? mat : V.cevreMat;
        LodEkle(g, V.Esya(ad + "_LOD1"));
        var c = V.Esya(ad + "_carp");
        if (carp == Carp.Orgu) g.AddComponent<MeshCollider>().sharedMesh = c ? c : m;
        else if (carp == Carp.Kutu)
        {
            var b = g.AddComponent<BoxCollider>();
            b.center = m.bounds.center;
            b.size = m.bounds.size;
        }
        return g;
    }

    static void LodEkle(GameObject g, Mesh m1)
    {
        if (!m1) return;
        var r0 = g.GetComponent<MeshRenderer>();
        var o = new GameObject("LOD1");
        o.transform.SetParent(g.transform, false);
        o.layer = g.layer;
        o.isStatic = true;
        o.AddComponent<MeshFilter>().sharedMesh = m1;
        var r1 = o.AddComponent<MeshRenderer>();
        r1.sharedMaterial = r0.sharedMaterial;
        var l = g.AddComponent<LODGroup>();
        l.SetLODs(new[] { new LOD(.34f, new Renderer[] { r0 }), new LOD(.012f, new Renderer[] { r1 }) });
        l.RecalculateBounds();
    }

    static GameObject Ek(string ad, float x, float z, float yon = 0, float olcek = 1, Carp carp = Carp.Orgu, float dy = 0) => E(ad, Yk(x, z, dy), yon, olcek, carp);

    /// <summary>Krallik rengine burunen esya (cadir, tezgah). taraf: 0 guney (us0), 1 kuzey (us1)</summary>
    static GameObject Kr(string orgu, Vector3 p, float yon, int taraf, Carp carp = Carp.Orgu, float olcek = 1)
    {
        var g = E(orgu + "_A", p, yon, olcek, carp);
        g.isStatic = false;
        var k = g.AddComponent<KrallikEsya>();
        k.mesh = orgu;
        k.taraf = taraf;
        return g;
    }

    static void Bayrak(Vector3 p, float yon, int taraf, float boy = 6.5f, float olcek = 1.6f, bool direk = true)
    {
        if (direk)
        {
            var d = E("bayrak_direk", p, yon, 1, Carp.Yok);
            d.transform.localScale = new Vector3(1, boy / 6.5f, 1);
        }
        BayrakBez(p + Vector3.up * (boy - .12f), Quaternion.Euler(0, yon - 90, 0), taraf, olcek, olcek * 1.5f);      // SancakUret bezi yerel +x yonune uzanir
    }

    static void BayrakBez(Vector3 p, Quaternion q, int taraf, float en, float boy)
    {
        var g = new GameObject("bayrak");
        g.transform.SetParent(esya);
        g.transform.SetPositionAndRotation(p, q);
        var k = g.AddComponent<KrallikEsya>();
        k.bayrak = true;
        k.taraf = taraf;
        k.en = en;
        k.boy = boy;
    }

    static Transform N(string ad, Vector3 p, float yon = 0)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(H.transform);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yon, 0));
        return g.transform;
    }

    /// <summary>Devrilebilen esya (fici, sandik, saman).</summary>
    static void Fizik(string ad, Vector3 p, float yon)
    {
        p.y = Yer(p.x, p.z) + .015f;
        var g = E(ad, p, yon, 1, Carp.Kutu, null, 11);
        g.isStatic = false;
        // egime yatik koy: oyun baslarken yuvarlanip ziplamasin
        var td = T.terrainData;
        var n = td.GetInterpolatedNormal((p.x - T.transform.position.x) / td.size.x, (p.z - T.transform.position.z) / td.size.z);
        g.transform.rotation = Quaternion.FromToRotation(Vector3.up, n) * g.transform.rotation;
        var r = g.AddComponent<Rigidbody>();
        r.mass = ad == "saman" ? 18 : 32;
        r.angularDamping = .6f;
        r.sleepThreshold = .05f;
    }

    static void Mesale(float x, float z) => MesaleKoy(Yk(x, z));

    static void MesaleKoy(Vector3 p)
    {
        E("mesale", p, p.x * 40, 1, Carp.Yok);
        H.mesaleler = H.mesaleler.Append(N("mesale", p)).ToArray();
    }

    static void AtesYak(Vector3 p)
    {
        E("ates", p, p.x * 57, 1, Carp.Yok);
        H.atesler = H.atesler.Append(N("ates", p)).ToArray();
        Dolu(p.x, p.z, 1.4f);
    }

    static Transform[] Cephane(params Vector3[] p) => p.Select(q =>
    {
        E("fici", q, 20, 1, Carp.Kutu);
        E("sandik", q + new Vector3(.95f, 0, .15f), 8, 1, Carp.Kutu);
        E("fici", q + new Vector3(.35f, 0, -.85f), 70, 1, Carp.Kutu);
        E("cuval", q + new Vector3(1.0f, 0, -.9f), 30, 1, Carp.Kutu);
        Dolu(q.x + .4f, q.z, 2.4f);
        return N("cephane", q + new Vector3(.4f, 0, 1f));
    }).ToArray();

    /// <summary>Ordu kampi: buyuk cadir, kucuk cadirlar, ates, silahlik, araba, mesaleler.</summary>
    static void OrduKampi(float x, float z, int taraf, float don, int toh, bool buyuk = true)
    {
        var r = new System.Random(toh);
        float R() => (float)r.NextDouble();
        if (buyuk)
        {
            Kr("cadir_buyuk", Yk(x, z, -.05f), don, taraf);
            Bayrak(Yk(x + 4.2f, z + 1), 90, taraf, 7);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * .92f + .4f + don * Mathf.Deg2Rad, d = 9 + R() * 4;
            float cx = x + Mathf.Sin(a) * d, cz = z + Mathf.Cos(a) * d;
            Kr("cadir", Yk(cx, cz, -.03f), Mathf.Atan2(x - cx, z - cz) * Mathf.Rad2Deg + 180 + R() * 40 - 20, taraf);
        }
        E("silahlik", Yk(x - 5, z + 3.4f), 30, 1, Carp.Kutu);
        E("araba", Yk(x + 7, z - 4), R() * 360, 1, Carp.Kutu);
        E("odun", Yk(x - 6.4f, z - 1.5f), R() * 360, 1, Carp.Kutu);
        E("cuval", Yk(x + 5.4f, z - 2.4f), R() * 360, 1, Carp.Kutu);
        E("testi", Yk(x - 2.2f, z + 3.6f), R() * 360, 1, Carp.Yok);
        AtesYak(Yk(x - 3, z + 6.5f));
        Mesale(x + 3.4f, z + 5.5f);
        Mesale(x - 7.5f, z + 6.5f);
        Dolu(x, z, 17);
    }

    // ------------------------------------------------------------------ bitki ve kaya
    /// <summary>
    /// Bitki serper. yogun: 0-1 olasilik; araM: ayni ve onceki turlere en az aralik; r: kapladigi yaricap; gov: govde carpisma yaricapi (0: yok).
    /// </summary>
    static void Bitki(string ad, int deneme, float araM, Func<float, float, float> yogun, float o0, float o1, float r = 0, float gov = 0, int toh = 0, float egimSon = 40)
    {
        var l = new List<Vector4>();
        var rs = new System.Random(StableHash(ad) ^ toh ^ 77);
        float R() => (float)rs.NextDouble();
        float b = T.terrainData.size.x / 2 - 4, boy = T.terrainData.size.x;
        for (int i = 0; i < deneme; i++)
        {
            float x = (R() * 2 - 1) * b, z = (R() * 2 - 1) * b, zar = R(), olc = R();
            if (zar > yogun(x, z)) continue;
            if (T.terrainData.GetSteepness((x + boy / 2) / boy, (z + boy / 2) / boy) > egimSon) continue;
            if (araM >= 0 && Cakisir(x, z, araM)) continue;
            float o = Mathf.Lerp(o0, o1, olc);
            l.Add(new Vector4(x, Yer(x, z) - .04f, z, o));
            if (r > 0) Dolu(x, z, r);
            if (gov > 0 && Mathf.Max(Mathf.Abs(x - H.merkez.x), Mathf.Abs(z - H.merkez.z)) < H.yaricap + 8) Govde(x, z, gov * o);
        }
        BitkiEkle(ad, l);
    }

    static int StableHash(string s)
    {
        int h = 17;
        foreach (char c in s) h = h * 31 + c;
        return h;
    }

    static bool Cakisir(float x, float z, float ara)
    {
        int x0 = Mathf.FloorToInt((x - ara) / DOLU_HUCRE), x1 = Mathf.FloorToInt((x + ara) / DOLU_HUCRE), z0 = Mathf.FloorToInt((z - ara) / DOLU_HUCRE), z1 = Mathf.FloorToInt((z + ara) / DOLU_HUCRE);
        for (int i = x0; i <= x1; i++)
            for (int j = z0; j <= z1; j++)
            {
                if (!dolu.TryGetValue(DoluAnahtar(i, j), out var l)) continue;
                foreach (var q in l)
                {
                    float d = (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z), m = ara + q.w;
                    if (d < m * m) return true;
                }
            }
        return false;
    }

    static void Govde(float x, float z, float r)
    {
        var g = new GameObject("a");
        g.transform.SetParent(carpan);
        g.layer = 9;
        g.isStatic = true;
        g.transform.position = new Vector3(x, Yer(x, z), z);
        var c = g.AddComponent<CapsuleCollider>();
        c.radius = r;
        c.height = 6;
        c.center = Vector3.up * 2.6f;
    }

    static void BitkiEkle(string ad, List<Vector4> l)
    {
        if (l.Count == 0) return;
        var g = H.bitkiler.Find(x => x.ad == ad);
        if (g == null) H.bitkiler.Add(new HaritaBilgi.BitkiGrup { ad = ad, yer = l.ToArray() });
        else g.yer = g.yer.Concat(l).ToArray();
    }

    /// <summary>Kaya serper (carpismali). buyukler gomulu durur, egime uyar.</summary>
    static void Kaya(int n, Func<float, float, float> yogun, float o0, float o1, int toh)
    {
        var rs = new System.Random(toh);
        float R() => (float)rs.NextDouble();
        float b = T.terrainData.size.x / 2 - 6;
        int k = 0;
        for (int i = 0; i < n * 40 && k < n; i++)
        {
            float x = (R() * 2 - 1) * b, z = (R() * 2 - 1) * b;
            if (R() > yogun(x, z)) continue;
            float o = Mathf.Lerp(o0, o1, R() * R());
            if (Cakisir(x, z, o)) continue;
            k++;
            KayaKoy("kaya" + rs.Next(5), x, z, R() * 360, o);
        }
    }

    static void KayaKoy(string ad, float x, float z, float yon, float o, float gom = .22f)
    {
        float boy = T.terrainData.size.x;
        var g = E(ad, Yk(x, z, -gom * o), yon, o, Carp.Orgu, null, 9, SET.kaya);
        var n = T.terrainData.GetInterpolatedNormal((x + boy / 2) / boy, (z + boy / 2) / boy);
        g.transform.rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, .6f)) * g.transform.rotation;
        Dolu(x, z, o * 1.15f);
    }

    /// <summary>Kaya obegi: bir buyuk, cevresinde kucukler.</summary>
    static void KayaObek(float x, float z, float o, int toh)
    {
        var rs = new System.Random(toh);
        float R() => (float)rs.NextDouble();
        KayaKoy("kaya4", x, z, R() * 360, o, .28f);
        int n = 3 + rs.Next(3);
        for (int i = 0; i < n; i++)
        {
            float a = i * 6.28f / n + R(), d = o * (1.1f + .7f * R());
            KayaKoy("kaya" + rs.Next(4), x + Mathf.Sin(a) * d, z + Mathf.Cos(a) * d, R() * 360, o * (.28f + .4f * R()));
        }
    }

    /// <summary>Agaclarin arasina isik huzmesi yerleri serper.</summary>
    static void Huzme(int n, Func<float, float, float> yogun, int toh)
    {
        var rs = new System.Random(toh);
        float R() => (float)rs.NextDouble();
        var l = new List<Vector4>();
        for (int i = 0; i < n * 60 && l.Count < n; i++)
        {
            float x = (R() * 2 - 1) * H.yaricap, z = (R() * 2 - 1) * H.yaricap;
            if (R() < yogun(x, z)) l.Add(new Vector4(x, Yer(x, z), z, Mathf.Lerp(1.8f, 5.5f, R() * R())));
        }
        H.huzmeler = l.ToArray();
    }

    static void Ucurum(string ad, float x, float z, float yon, float o, float dy = 0)
    {
        E(ad, Yk(x, z, dy - .4f * o), yon, o, Carp.Orgu, null, 9, SET.kaya);
        Dolu(x, z, 3.4f * o);
    }

    // ------------------------------------------------------------------ sahne acilis ve kapanis
    static T0[] Bul<T0>() where T0 : Component => EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T0>(true)).ToArray();

    static VolumeProfile Profil()
    {
        string y = "Assets/Ayar/Isik.asset";
        AssetDatabase.DeleteAsset(y);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, y);
        T0 A<T0>() where T0 : VolumeComponent
        {
            var c = p.Add<T0>(true);
            c.name = typeof(T0).Name;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
        var b = A<Bloom>();
        b.threshold.Override(1.15f);
        b.intensity.Override(.30f);
        b.scatter.Override(.62f);
        A<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var r = A<ColorAdjustments>();
        r.postExposure.Override(.10f);
        r.contrast.Override(6);
        r.saturation.Override(0);
        A<WhiteBalance>().temperature.Override(4);
        var s = A<ShadowsMidtonesHighlights>();
        s.shadows.Override(new Vector4(.96f, .99f, 1.06f, .03f));
        s.highlights.Override(new Vector4(1.03f, 1.0f, .96f, 0));
        var vg = A<Vignette>();
        vg.intensity.Override(.17f);
        vg.smoothness.Override(.5f);
        EditorUtility.SetDirty(p);
        var v = V;
        v.isikProfili = p;
        EditorUtility.SetDirty(v);
        return p;
    }

    /// <summary>Sahnenin ortami: renkler Ortam/OrtamDurum'da saatten hesaplanir; burada yalniz isik nesnesi, renk profili ve harita ayari kurulur.</summary>
    static void Isik(OrtamAyar a)
    {
        H.ortam = a;
        var l = new GameObject("Gunes").AddComponent<Light>();
        l.type = LightType.Directional;
        l.shadows = LightShadows.Soft;
        var d = OrtamDurum.Hesapla(a, a.hava, a.saat, false);
        l.color = d.isik;
        l.intensity = d.isikGuc;
        l.transform.rotation = Quaternion.LookRotation(-d.isikYon);
        l.gameObject.AddComponent<UniversalAdditionalLightData>().softShadowQuality = SoftShadowQuality.Medium;
        RenderSettings.sun = l;
        RenderSettings.skybox = SET.gok;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = d.ortamUst.gamma;
        RenderSettings.ambientEquatorColor = d.ortamYan.gamma;
        RenderSettings.ambientGroundColor = d.ortamAlt.gamma;
        RenderSettings.fog = true;      // karakter golgelendiricileri URP sisini kullanir (FOG_EXP2 derlemede kalsin)
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = d.sis;
        RenderSettings.fogColor = d.ufuk.gamma;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = .9f;
        var v = new GameObject("Isik Ayari").AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Ayar/Isik.asset");
    }

    static void Tanitim(float x, float z, float y, float hx, float hz, float hy)
    {
        H.tanitimKamera = N("tanitim", Yk(x, z, y));
        H.tanitimKamera.LookAt(Yk(hx, hz, hy));
    }

    static NavMeshData Nav(string ad, float voksel = .22f)
    {
        var ks = new List<NavMeshBuildSource>();
        var b = new Bounds(H.merkez + Vector3.up * 10, new Vector3(H.yaricap * 2 + 24, 160, H.yaricap * 2 + 24));
        Physics.SyncTransforms();
        NavMeshBuilder.CollectSources(b, 1 << 8 | 1 << 9, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), ks);
        var s = NavMesh.GetSettingsByID(0);
        s.agentRadius = .42f;
        s.agentHeight = 1.9f;
        s.agentSlope = 42;
        s.agentClimb = .42f;
        s.overrideVoxelSize = true;
        s.voxelSize = voksel;
        s.minRegionArea = 6;
        s.overrideTileSize = true;
        s.tileSize = 256;
        var d = NavMeshBuilder.BuildNavMeshData(s, ks, b, Vector3.zero, Quaternion.identity);
        d.name = ad;
        string y = $"{U}/{ad}.asset";
        AssetDatabase.DeleteAsset(y);
        AssetDatabase.CreateAsset(d, y);
        return d;
    }

    static void Bitir(string ad)
    {
        if (!H.nav) H.nav = Nav(ad + "Nav");
        foreach (var f in Bul<MeshRenderer>())
            if (f.gameObject.isStatic) GameObjectUtility.SetStaticEditorFlags(f.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        NavMesh.RemoveAllNavMeshData();
        var i = NavMesh.AddNavMeshData(H.nav);
        foreach (var (n, p) in new[] { ("us0", H.us0), ("us1", H.us1) })
            if (!NavMesh.SamplePosition(p.position, out _, 3, NavMesh.AllAreas)) Debug.LogError($"SAHNE {ad} {n} navmesh disinda");
        var yol = new NavMeshPath();
        NavMesh.CalculatePath(H.us0.position, H.us1.position, NavMesh.AllAreas, yol);
        Debug.Log($"SAHNE {ad}: yol {yol.status} kose {yol.corners.Length}, bitki {H.bitkiler.Sum(x => x.yer.Length)} ({string.Join(" ", H.bitkiler.Select(x => x.ad + ":" + x.yer.Length))}), esya {esya.childCount}, carpan {carpan.childCount}, acik alan %{AcikAlan():F0}");
        Kopukluk(ad);
        i.Remove();
        HavadaKalan(ad);
        Directory.CreateDirectory("Assets/Sahneler");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"Assets/Sahneler/{ad}.unity");
    }

    /// <summary>Savas alaninin yurunebilir orani (tasarim denetimi).</summary>
    static float AcikAlan()
    {
        int n = 0, t = 0;
        float r = H.yaricap * .8f;
        for (float x = -r; x <= r; x += 6)
            for (float z = -r; z <= r; z += 6)
            {
                t++;
                var p = new Vector3(H.merkez.x + x, Yer(H.merkez.x + x, H.merkez.z + z), H.merkez.z + z);
                if (NavMesh.SamplePosition(p, out var k, 1.2f, NavMesh.AllAreas)) n++;
            }
        return 100f * n / t;
    }

    /// <summary>Birbirine yakin ama yolu cok uzun ya da kesik nokta ciftleri: iki ordunun karsi karsiya takilacagi gorunmez engelleri bulur.</summary>
    static void Kopukluk(string ad)
    {
        var r = new System.Random(7);
        var yol = new NavMeshPath();
        int n = 0, kotu = 0;
        float yr = H.yaricap * .75f;
        var yer = new Dictionary<Vector2Int, int>();
        for (int k = 0; k < 4000; k++)
        {
            float x = H.merkez.x + ((float)r.NextDouble() * 2 - 1) * yr, z = H.merkez.z + ((float)r.NextDouble() * 2 - 1) * yr, a = (float)r.NextDouble() * 6.283f;
            float x2 = x + Mathf.Cos(a) * 9, z2 = z + Mathf.Sin(a) * 9;
            if (!NavMesh.SamplePosition(new Vector3(x, Yer(x, z), z), out var p, 1.3f, NavMesh.AllAreas) || !NavMesh.SamplePosition(new Vector3(x2, Yer(x2, z2), z2), out var q, 1.3f, NavMesh.AllAreas)) continue;
            n++;
            float boy = 0;
            if (NavMesh.CalculatePath(p.position, q.position, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete)
                for (int i = 1; i < yol.corners.Length; i++) boy += Vector3.Distance(yol.corners[i - 1], yol.corners[i]);
            else boy = 999;
            if (boy < 27) continue;
            kotu++;
            var h = new Vector2Int(Mathf.RoundToInt(x / 20) * 20, Mathf.RoundToInt(z / 20) * 20);
            yer[h] = yer.TryGetValue(h, out int s) ? s + 1 : 1;
        }
        Debug.Log($"SAHNE {ad} kopukluk %{100f * kotu / Mathf.Max(1, n):F1} ({kotu}/{n}) {string.Join(" ", yer.OrderByDescending(y => y.Value).Take(6).Select(y => $"({y.Key.x},{y.Key.y}):{y.Value}"))}");
    }

    /// <summary>Alt kenari yerden yuksekte kalan esyalari bildirir.</summary>
    static void HavadaKalan(string ad)
    {
        foreach (Transform c in esya)
        {
            var r = c.GetComponent<MeshRenderer>();
            if (!r || c.position.y > 5.5f && ad.StartsWith("Kale")) continue;
            var b = r.bounds;
            float en = 1e9f;
            foreach (var (u, w) in new[] { (0f, 0f), (.4f, .4f), (-.4f, .4f), (.4f, -.4f), (-.4f, -.4f) })
                en = Mathf.Min(en, b.min.y - Yer(b.center.x + b.size.x * u, b.center.z + b.size.z * w));
            if (en > .12f && !c.name.StartsWith("kapi")) Debug.LogWarning($"SAHNE {ad} havada: {c.name} {c.position} {en:F2} m");
        }
    }

    // ------------------------------------------------------------------ giris noktalari
    public static void Tam()
    {
        VarlikKur.Ayar();
        VarlikKur.Varlik();
        AnimKur.Kur();
        Hepsi();
    }

    public static void AnimVeSahne()
    {
        AnimKur.Kur();
        Hepsi();
        Derle.Win();
    }

    public static void VarlikVeSahne()
    {
        VarlikKur.Varlik();
        AnimKur.Kur();
        Hepsi();
    }

    public static void CevreVeDerle()
    {
        Hepsi();
        Derle.Win();
    }

    /// <summary>Komut satirindan secili haritalar: -sahne Ova,Kale</summary>
    public static void Secili()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-sahne");
        Kur(i >= 0 ? a[i + 1].Split(',') : Sahneler);
        if (Array.IndexOf(a, "-derle") >= 0) Derle.Win();
    }

    /// <summary>Cevre varliklari + butun haritalar. VarlikKur.Hepsi esya listesini bosalttigi icin ondan SONRA kosulur.</summary>
    public static void Hepsi()
    {
        CevreKur.Varlik();
        Kur(Sahneler);
    }

    static void Kur(string[] adlar)
    {
        Directory.CreateDirectory(U);
        AssetDatabase.Refresh();
        BoruHatti();
        Profil();
        foreach (var ad in adlar)
        {
            var m = typeof(SahneKur).GetMethod(ad, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            if (m == null)
            {
                Debug.LogError("SAHNE yok " + ad);
                continue;
            }
            SET = AssetDatabase.LoadAssetAtPath<CevreSeti>(CevreKur.SET);
            try { m.Invoke(null, null); }
            catch (Exception e) { Debug.LogException(e.InnerException ?? e); }
        }
        SahneListesi();
        AssetDatabase.SaveAssets();
        foreach (var t in SET.turler)
            if (t.ad == "mese0") Debug.Log($"SAHNE mese0 sinir x {t.lod[0].bounds.min.x:F2}..{t.lod[0].bounds.max.x:F2} kart {t.kartBoy:F2}");
        Debug.Log("SAHNE hepsi tamam");
    }

    /// <summary>Derleme listesi: Menu ilk, sonra bizimkiler, baskasinin sahneleri (or. Dunya) korunur.</summary>
    static void SahneListesi()
    {
        var bizim = Sahneler.Select(a => $"Assets/Sahneler/{a}.unity").Where(File.Exists).ToList();
        var baska = EditorBuildSettings.scenes.Where(s => !bizim.Contains(s.path) && File.Exists(s.path)).ToList();
        EditorBuildSettings.scenes = bizim.Select(y => new EditorBuildSettingsScene(y, true)).Concat(baska).ToArray();
    }

    /// <summary>URP varligi: SSAO opaklardan sonra ve derinlikten (ek geometri gecisi yok), yukseltici secenekleri, golge kademeleri.</summary>
    static void BoruHatti()
    {
        var u = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Ayar/URP.asset");
        if (!u) return;
        var s = new SerializedObject(u);
        void B(string ad, Action<SerializedProperty> a)
        {
            var p = s.FindProperty(ad);
            if (p != null) a(p);
            else Debug.Log("URP alani yok " + ad);
        }
        B("m_ScalingMode", p => p.enumValueIndex = 1);
        B("m_UpscalerPriority", p =>
        {
            var l = new[] { ("unity.stp", "Spatial-Temporal Post-Processing"), ("amd.fsr1", "FidelityFX Super Resolution 1.0"), ("unity.bilinear", "Bilinear"), ("unity.auto", "Auto (Bilinear or Nearest-Neighbor)") };
            p.arraySize = l.Length;
            for (int i = 0; i < l.Length; i++)
            {
                p.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerId").stringValue = l[i].Item1;
                p.GetArrayElementAtIndex(i).FindPropertyRelative("upscalerName").stringValue = l[i].Item2;
            }
        });
        B("m_SoftShadowQuality", p => p.intValue = (int)SoftShadowQuality.Medium);
        B("m_ConservativeEnclosingSphere", p => p.boolValue = true);
        B("m_MainLightShadowmapResolution", p => p.intValue = 4096);
        s.ApplyModifiedPropertiesWithoutUndo();
        u.maxAdditionalLightsCount = 8;
        EditorUtility.SetDirty(u);
        foreach (var r in u.rendererDataList)
        {
            if (!r) continue;
            foreach (var f in r.rendererFeatures)
            {
                if (!f || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var a = new SerializedObject(f);
                void S(string ad, Action<SerializedProperty> y)
                {
                    var p = a.FindProperty("m_Settings." + ad);
                    if (p != null) y(p);
                    else Debug.Log("SSAO alani yok " + ad);
                }
                S("AfterOpaque", p => p.boolValue = true);
                S("Source", p => p.enumValueIndex = 0);
                S("NormalSamples", p => p.enumValueIndex = 0);
                S("Downsample", p => p.boolValue = true);
                S("Intensity", p => p.floatValue = 1.15f);
                S("Radius", p => p.floatValue = .42f);
                S("Falloff", p => p.floatValue = 70);
                S("Samples", p => p.enumValueIndex = 1);
                S("BlurQuality", p => p.enumValueIndex = 1);
                a.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
            }
            EditorUtility.SetDirty(r);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Menudeki harita resimleri: calisan oyundan alinan karelerden (Loglar/kucuk/&lt;Sahne&gt;_0.png) kirpilir.</summary>
    public static void Kucuk()
    {
        foreach (var ad in Sahneler)
        {
            string k = $"../Loglar/kucuk/{ad}_0.png";
            if (!File.Exists(k)) continue;
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(k));
            var o = new Texture2D(1032, 252, TextureFormat.RGB24, false);
            float en = t.width, boy = en * 252 / 1032, y0 = (t.height - boy) * .45f;
            for (int y = 0; y < 252; y++)
                for (int x = 0; x < 1032; x++) o.SetPixel(x, y, t.GetPixelBilinear((x + .5f) / 1032, (y0 + (y + .5f) / 252 * boy) / t.height));
            File.WriteAllBytes($"Assets/Arayuz/harita_{ad.ToLowerInvariant()}.png", o.EncodeToPNG());
        }
        VarlikKur.Spritelar();
    }
}
