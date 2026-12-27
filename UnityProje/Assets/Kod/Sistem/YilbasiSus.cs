using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Yilbasi yapi taslari: LOD'lu parca koyma, kardan adam, cam agaci, girland, fener dizisi, celenk, sacak buzu. Sahne tarifleri YilbasiSahneKur'dadir.</summary>
public static class YilbasiSus
{
    static YilbasiVarlik V => YilbasiVarlik.I;
    /// <summary>Sefer haritasinda LOD gecisi solmadan olur (parcalar kucuk; noktali yari saydam kalmasinlar).</summary>
    public static bool gecissiz;

    /// <summary>LODGroup kurar: uzak[i] = i. LOD'un bittigi uzaklik (60 derece gorus icin).</summary>
    public static void LodKur(GameObject g, Mesh[] m, int[] maske, float[] uzak, bool golge, bool hafifGolge = false)
    {
        var l = new LOD[m.Length];
        float boy = .1f;
        for (int i = 0; i < m.Length; i++)
        {
            var o = i == 0 ? g : new GameObject("lod" + i);
            if (i > 0) { o.transform.SetParent(g.transform, false); o.layer = g.layer; }
            o.AddComponent<MeshFilter>().sharedMesh = m[i];
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterials = V.Malzemeler(maske[i]);
            r.shadowCastingMode = golge && i < 2 && !(hafifGolge && i + 1 < m.Length) ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Simple;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            var s = m[i].bounds.size;
            boy = Mathf.Max(boy, s.x, Mathf.Max(s.y, s.z));
            l[i].renderers = new Renderer[] { r };
            if (!golge || !hafifGolge || i > 1 || i + 1 >= m.Length) continue;
            // yogun orgulerde golgeyi bir alt LOD dusurur (4 golge kademesinde kose yuku ucte bire iner)
            var g2 = new GameObject("golge" + i) { layer = g.layer };
            g2.transform.SetParent(g.transform, false);
            g2.AddComponent<MeshFilter>().sharedMesh = m[i + 1];
            var rg = g2.AddComponent<MeshRenderer>();
            rg.sharedMaterials = V.Malzemeler(maske[i + 1]);
            rg.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            rg.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            l[i].renderers = new Renderer[] { r, rg };
        }
        var gr = g.AddComponent<LODGroup>();
        float ol = g.transform.lossyScale.x, bias = QualitySettings.lodBias, k = Mathf.Clamp(Ayarlar.LodK, .6f, 1.5f), once = 1;
        for (int i = 0; i < m.Length; i++)
        {
            float h = boy * ol * bias / (2 * uzak[i] * k * .577f);
            l[i].screenRelativeTransitionHeight = once = Mathf.Min(once * .98f, h);
        }
        bool gecis = m.Length > 1 && !gecissiz;
        gr.fadeMode = gecis ? LODFadeMode.CrossFade : LODFadeMode.None;
        gr.animateCrossFading = gecis;
        gr.SetLODs(l);
        gr.size = boy;
        gr.localReferencePoint = m[0].bounds.center;
    }

    /// <summary>Modeli koyar (on yuzu yon derecesine bakar), isik kaynaklarini kaydeder.</summary>
    public static GameObject Koy(string ad, Vector3 p, float yon, float ol, Transform kok, bool golge = true) => Koy(ad, p, Quaternion.Euler(0, yon, 0), ol, kok, golge);

    public static GameObject Koy(string ad, Vector3 p, Quaternion q, float ol, Transform kok, bool golge = true)
    {
        var m = V.Al(ad);
        if (m == null) { Debug.LogWarning("Yilbasi modeli yok: " + ad); return null; }
        var g = new GameObject(ad);
        g.transform.SetParent(kok, true);
        g.transform.SetPositionAndRotation(p, q);
        g.transform.localScale = Vector3.one * ol;
        var s = m.lod[0].bounds.size;
        float boy = Mathf.Max(s.x, Mathf.Max(s.y, s.z)) * ol;
        float d0 = Mathf.Clamp(boy * 5, 7, 17), d1 = Mathf.Clamp(boy * 13, 18, 52), d2 = Mathf.Clamp(boy * 60, 44, 360);
        LodKur(g, m.lod, m.maske, m.lod.Length == 1 ? new[] { d2 } : m.lod.Length == 2 ? new[] { d0, d2 } : new[] { d0, d1, d2 }, golge, !ad.StartsWith("kardan"));          // kardan adamin duz yuzeyinde kaba golge leke yapar
        IsikKaydet(m, g.transform);
        return g;
    }

    static void IsikKaydet(YilbasiVarlik.Model m, Transform t)
    {
        var S = Yilbasi.Sahne;
        if (!S) return;
        bool ates = false;
        for (int i = 0; i < m.isik.Length; i++)
        {
            int tur = m.isikTur[i];
            var p = t.TransformPoint(m.isik[i]);
            if (tur == 1) S.kaynaklar.Add(new YilbasiSahne.Kaynak { p = p + Vector3.up * .30f, guc = 2.3f, menzil = 7.5f });
            else if (tur == 2 && !ates) { ates = true; S.kaynaklar.Add(new YilbasiSahne.Kaynak { p = p + Vector3.up * .8f, guc = 11, menzil = 15 }); }
        }
    }

    static void Tetik(GameObject g, float r, float boy, YilbasiNesne n)
    {
        g.layer = 11;
        var c = g.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        c.radius = r;
        c.height = boy;
        c.center = Vector3.up * boy * .5f;
        var b = g.AddComponent<Rigidbody>();
        b.isKinematic = true;
        b.useGravity = false;
        n.enabled = true;
    }

    static readonly string[] kardan = { "kardan_sovalye", "kardan_kovali", "kardan_kucuk" }, sapkalar = { "p_migfer", "p_kova", "p_kalkan" };

    /// <summary>tip 0 sovalye, 1 kovali, 2 kucuk. Tetik carpistirici: ok ve kar topu isabet eder, yolu kapatmaz.</summary>
    public static GameObject Kardan(int tip, Vector3 p, float yon, float ol, Transform kok)
    {
        var g = Koy(kardan[tip], p + Vector3.down * .02f, yon, ol, kok);
        if (!g) return null;
        var n = g.AddComponent<YilbasiNesne>();
        n.R = tip == 2 ? .36f : .5f;
        n.H = (tip == 2 ? 1.05f : 1.85f) * ol;
        n.sapka = sapkalar[tip];
        Tetik(g, tip == 2 ? .32f : .42f, tip == 2 ? 1.05f : 1.85f, n);
        return g;
    }

    /// <summary>Isikli cam. NavMesh uzerindeyse govdesi kucuk bir engel olur (YZ cevresinden dolasir), carpistiricisi yalniz tetiktir.</summary>
    public static GameObject Cam(bool buyuk, Vector3 p, float yon, float ol, Transform kok, bool engel = true)
    {
        var g = Koy(buyuk ? "cam_buyuk" : "cam_kucuk", p + Vector3.down * .03f, yon, ol, kok);
        if (!g) return null;
        var n = g.AddComponent<YilbasiNesne>();
        n.agac = true;
        n.R = (buyuk ? 1.7f : .6f) * ol;
        n.H = (buyuk ? 6.4f : 2.3f) * ol;
        Tetik(g, buyuk ? .9f : .4f, buyuk ? 5.2f : 2.1f, n);
        if (buyuk) Yilbasi.Sahne.kaynaklar.Add(new YilbasiSahne.Kaynak { p = p + Quaternion.Euler(0, yon, 0) * new Vector3(0, 3.1f, 3.1f) * ol, guc = 8f * ol, menzil = 11 * ol });
        Yilbasi.Sahne.SesEkle("can_kucuk", p + Vector3.up * n.H * .7f, buyuk ? .32f : .22f, buyuk ? 38 : 20, true);
        if (engel && NavMesh.SamplePosition(p, out _, .6f, NavMesh.AllAreas))
        {
            var o = g.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Capsule;
            o.radius = buyuk ? .85f : .34f;
            o.height = 3;
            o.center = Vector3.up;
            o.carving = true;
        }
        return g;
    }

    static GameObject Bitir(string ad, Vector3 orta, YilbasiOrgu a, YilbasiOrgu b, Transform kok, float d0, float d1, float pay, bool golge)
    {
        var ma = a.Bitir(ad + "0", out int k0, pay);
        var mb = b.Bitir(ad + "1", out int k1, pay);
        return Tak(ad, orta, Quaternion.identity, ma, mb, k0, k1, kok, d0, d1, golge);
    }

    static GameObject Tak(string ad, Vector3 orta, Quaternion q, Mesh ma, Mesh mb, int k0, int k1, Transform kok, float d0, float d1, bool golge)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(kok, true);
        g.transform.SetPositionAndRotation(orta, q);
        g.AddComponent<YilbasiOrguSil>().orgu = new[] { ma, mb };
        LodKur(g, new[] { ma, mb }, new[] { k0, k1 }, new[] { d0, d1 }, golge, true);
        g.transform.Find("lod1").GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    static readonly string[] susler = { "as_yildiz", "as_can", "as_portakal", "as_kozalak", "as_yildiz", "as_puskul", "as_can", "as_portakal" };

    static readonly Dictionary<(Vector3Int, Vector3Int, Vector3Int, int), (Mesh a, Mesh b, int k0, int k1)> ortak = new Dictionary<(Vector3Int, Vector3Int, Vector3Int, int), (Mesh, Mesh, int, int)>();
    /// <summary>Yeni sahne kurulurken cagrilir: onceki sahnenin (silinen) ortak girland orguleri birakilir.</summary>
    public static void OrtakSil() => ortak.Clear();

    /// <summary>Iki nokta arasina sarkan cam dali girlandi: saman yildizi, can, portakal, kozalak; uclarda fiyonk. disari: suslerin baktigi yon.</summary>
    public static GameObject Girland(Vector3 a, Vector3 b, float sark, Vector3 disari, Transform kok, float kalin = 1, bool uc0 = true, bool uc1 = true, float sus = .62f, int tohum = 0, Quaternion? cerceve = null)
    {
        // Yerel cercevede orulur: ayni boydaki girlandlar (cit, sur, ev) tek orguyu paylasir, kurulum ve bellek azalir
        disari.y = 0;
        var F = cerceve ?? Quaternion.LookRotation(disari.sqrMagnitude < .01f ? Vector3.forward : disari);
        var orta = (a + b) * .5f;
        a = Quaternion.Inverse(F) * (a - orta);
        b = Quaternion.Inverse(F) * (b - orta);
        disari = Vector3.forward;
        tohum = (tohum % susler.Length + susler.Length) % susler.Length;
        float boy = YilbasiOrgu.Uzunluk(a, b, sark), d1 = Mathf.Clamp(60 + boy * 6, 70, 130);
        var anahtar = (Vector3Int.RoundToInt(a * 50), Vector3Int.RoundToInt(b * 50), Vector3Int.RoundToInt(new Vector3(sark, kalin, sus) * 100), tohum | (uc0 ? 16 : 0) | (uc1 ? 32 : 0));
        if (ortak.TryGetValue(anahtar, out var hz) && hz.a && hz.b) return Tak("girland", orta, F, hz.a, hz.b, hz.k0, hz.k1, kok, 12, d1, true);
        var o0 = new YilbasiOrgu();
        var o1 = new YilbasiOrgu();
        float L = YilbasiOrgu.Uzunluk(a, b, sark), sal = Mathf.Min(.05f, sark * .12f);
        o0.Egri(V.Al("girland"), 0, a, b, sark, kalin, sal);
        o1.Egri(V.Al("girland"), 1, a, b, sark, kalin * 1.15f, sal);
        var q = Quaternion.LookRotation(disari);
        var on = q * Vector3.forward;
        if (sus > 0)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(L / sus));
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n;
                var p = YilbasiOrgu.Nokta(a, b, sark, t) + on * .075f * kalin + Vector3.down * .055f * kalin;
                var M = Matrix4x4.TRS(p, q * Quaternion.Euler(0, (i * 37 + tohum * 13) % 40 - 20, 0), Vector3.one * kalin * 1.15f);
                var m = V.Al(susler[(i + tohum) % susler.Length]);
                float s = sal * Mathf.Sin(t * Mathf.PI);
                o0.Ekle(m, 0, M, s);
                if (i % 2 == 0) o1.Ekle(m, 1, M, s);
            }
        }
        var f = V.Al("as_fiyonk");
        for (int i = 0; i < 2; i++)
        {
            if (i == 0 ? !uc0 : !uc1) continue;
            var M = Matrix4x4.TRS((i == 0 ? a : b) + on * .10f * kalin, q, Vector3.one * kalin * 1.25f);
            o0.Ekle(f, 0, M);
            o1.Ekle(f, 1, M);
        }
        hz.a = o0.Bitir("girland0", out hz.k0, .12f);
        hz.b = o1.Bitir("girland1", out hz.k1, .12f);
        ortak[anahtar] = hz;
        return Tak("girland", orta, F, hz.a, hz.b, hz.k0, hz.k1, kok, 12, d1, true);
    }

    /// <summary>Iki nokta arasina ip + sallanan demir fenerler.</summary>
    public static GameObject FenerDizisi(Vector3 a, Vector3 b, float sark, Transform kok, float aralik = 1.9f, float ol = .82f)
    {
        var orta = (a + b) * .5f;
        var S = Yilbasi.Sahne;
        a -= orta;
        b -= orta;
        var o0 = new YilbasiOrgu();
        var o1 = new YilbasiOrgu();
        float L = YilbasiOrgu.Uzunluk(a, b, sark), sal = .05f;
        o0.Ip(a, b, sark, .011f, sal, Mathf.Clamp((int)(L * 1.4f), 8, 30));
        o1.Ip(a, b, sark, .014f, sal, Mathf.Clamp((int)(L * .6f), 5, 12), 3);
        var m = V.Al("fener");
        int n = Mathf.Max(1, Mathf.RoundToInt(L / aralik) - 1);
        var d = b - a;
        for (int i = 1; i <= n; i++)
        {
            float t = i / (n + 1f);
            var p = YilbasiOrgu.Nokta(a, b, sark, t);
            var M = Matrix4x4.TRS(p, Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + i * 31, 0), Vector3.one * ol);
            float s = sal * Mathf.Sin(t * Mathf.PI);
            o0.Ekle(m, 0, M, s);
            o1.Ekle(m, 1, M, s);
            if (S) S.kaynaklar.Add(new YilbasiSahne.Kaynak { p = orta + p + Vector3.down * .3f, guc = 2.2f, menzil = 5.2f });
        }
        return Bitir("fener_dizisi", orta, o0, o1, kok, 13, 190, .5f, false);
    }

    /// <summary>Duvara asilan celenk; n: duvar normali.</summary>
    public static GameObject Celenk(Vector3 p, Vector3 n, float ol, Transform kok)
    {
        n.y = 0;
        return Koy("celenk", p + n.normalized * .03f, Quaternion.LookRotation(n), ol, kok);
    }

    /// <summary>a-b sacagi boyunca buz sarkitlari (uc noktasi yukseklikleri ayni olmali).</summary>
    public static void Sarkit(Vector3 a, Vector3 b, Transform kok, System.Random r, float ol = 1)
    {
        var d = b - a;
        float L = d.magnitude;
        int n = Mathf.Max(1, Mathf.RoundToInt(L / (1.9f * ol)));
        for (int i = 0; i < n; i++)
        {
            if (r.NextDouble() < .12) continue;
            var p = a + d * ((i + .5f) / n);
            float g = L / n / 2f;
            var o = Koy("buz_sarkit_a", p, Quaternion.LookRotation(Vector3.Cross(d, Vector3.up) * (r.Next(2) * 2 - 1)), g, kok, false);
            if (o) o.transform.localScale = new Vector3(g, ol * (.7f + .7f * (float)r.NextDouble()), ol);
        }
    }
}
