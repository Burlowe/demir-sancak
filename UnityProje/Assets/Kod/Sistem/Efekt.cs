using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Kan yerine toz, kivilcim, kiymik ve toprak kullanan stilize efektler. Butun parcaciklar sahne basina bir kez kurulan havuzlardan cikar;
/// zemin turune (HaritaBilgi.ZeminAl) ve havaya (Ortam) gore renk ve tur degistirir.
/// </summary>
public static class Efekt
{
    static ParticleSystem toz, kivilcim, tahta, darbe, duman, ates, parca, yaprak, nefes, damla;
    static Transform kok;
    static HaritaBilgi harita;
    static readonly Queue<GameObject> dusen = new Queue<GameObject>();
    static Material yaprakMat, alevMat, halkaMat;

    public static Color tozRenk = new Color(.58f, .50f, .38f, .5f);

    // ------------------------------------------------------------------ kurulum
    public static void Kur()
    {
        kok = new GameObject("Efektler").transform;
        dusen.Clear();
        harita = Object.FindAnyObjectByType<HaritaBilgi>();
        var v = Varliklar.I;
        if (!yaprakMat)
        {
            yaprakMat = new Material(v.dumanMat);
            yaprakMat.SetFloat("_Tur", 4);
            alevMat = new Material(v.isiltiMat);
            alevMat.SetFloat("_Tur", 5);
            halkaMat = new Material(v.dumanMat);
            halkaMat.SetFloat("_Tur", 6);
        }
        toz = Sistem("toz", v.dumanMat, 900, -.015f);
        Soluk(toz, .45f, 1.6f);
        kivilcim = Sistem("kivilcim", v.isiltiMat, 500, .9f, true, true);
        tahta = Sistem("kiymik", v.cevreMat, 300, 1f, false, true);
        OrguYap(tahta, KutuOrgu("kiymik", new Vector3(.25f, .12f, 1), new Color(.85f, .70f, .52f, 1)));
        parca = Sistem("toprak parcasi", v.dumanMat, 500, 1.15f, false, true);
        darbe = Sistem("darbe", v.dumanMat, 300, 0);
        Soluk(darbe, .6f, 1.4f);
        duman = Sistem("duman", v.dumanMat, 500, -.05f);
        Soluk(duman, .35f, 1.8f);
        ates = Sistem("ates", alevMat, 500, -.10f);
        Soluk(ates, 1, .25f);
        nefes = Sistem("nefes", v.dumanMat, 160, -.01f);
        Soluk(nefes, .3f, 1.9f);
        damla = Sistem("damla", halkaMat, 220, 0);
        Soluk(damla, .25f, 1.3f);
        var d = damla.GetComponent<ParticleSystemRenderer>();
        d.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        yaprak = Sistem("yaprak", yaprakMat, 220, .035f);
        YaprakKur();
    }

    static ParticleSystem Sistem(string ad, Material m, int azami, float yercekimi, bool gerdir = false, bool carpar = false)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(kok);
        var p = g.AddComponent<ParticleSystem>();
        p.Stop();
        var a = p.main;
        a.maxParticles = azami;
        a.simulationSpace = ParticleSystemSimulationSpace.World;
        a.gravityModifier = yercekimi;
        a.playOnAwake = false;
        a.loop = true;
        a.startSpeed = 0;
        var e = p.emission;
        e.enabled = false;
        var s = p.shape;
        s.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.minParticleSize = 0;
        r.maxParticleSize = 2;
        if (gerdir)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1.5f;
            r.velocityScale = .045f;
        }
        if (carpar)
        {
            var c = p.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.World;
            c.collidesWith = 1 << 8 | 1 << 9;
            c.bounce = .3f;
            c.dampen = .4f;
            c.quality = ParticleSystemCollisionQuality.Medium;
            c.maxCollisionShapes = 32;
        }
        p.Play();
        return p;
    }

    static void Soluk(ParticleSystem p, float bas, float son)
    {
        var c = p.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .10f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0, 1) });
        c.color = g;
        var s = p.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, bas, 1, son));
        var l = p.limitVelocityOverLifetime;
        l.enabled = true;
        l.limit = .35f;
        l.dampen = .06f;
    }

    static void OrguYap(ParticleSystem p, Mesh m)
    {
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = m;
        var d = p.rotationOverLifetime;
        d.enabled = true;
        d.separateAxes = true;
        d.x = d.y = d.z = 6;
    }

    static Mesh kutu;

    static Mesh KutuOrgu(string ad, Vector3 olcek, Color renk)
    {
        if (kutu) return kutu;
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var s = g.GetComponent<MeshFilter>().sharedMesh;
        var v = s.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], olcek);
        kutu = new Mesh { name = ad, vertices = v, normals = s.normals, triangles = s.triangles, tangents = s.tangents, uv = s.uv };
        var u = new Vector2[v.Length];
        var c = new Color[v.Length];
        int dilim = harita && harita.set ? harita.set.kirisDilim : 6;
        for (int i = 0; i < u.Length; i++)
        {
            u[i] = new Vector2(dilim, 0);
            c[i] = renk;
        }
        kutu.uv2 = u;
        kutu.colors = c;
        Object.Destroy(g);
        return kutu;
    }

    /// <summary>Ormanlik haritalarda kameranin cevresinde agir agir dusen yapraklar.</summary>
    static void YaprakKur()
    {
        bool var_ = harita && harita.ortam.iklim == OrtamAyar.Iklim.Orman && Ayarlar.efekt > 0 && !Yilbasi.Acik;
        yaprak.gameObject.SetActive(var_);
        if (!var_) return;
        var r = yaprak.GetComponent<ParticleSystemRenderer>();
        r.alignment = ParticleSystemRenderSpace.World;
        var d = yaprak.rotationOverLifetime;
        d.enabled = true;
        d.separateAxes = true;
        d.x = new ParticleSystem.MinMaxCurve(-3, 3);
        d.y = new ParticleSystem.MinMaxCurve(-2, 2);
        d.z = new ParticleSystem.MinMaxCurve(-3, 3);
        var n = yaprak.noise;
        n.enabled = true;
        n.strength = .7f;
        n.frequency = .35f;
        yaprak.gameObject.AddComponent<YaprakDokum>().Kur(yaprak);
    }

    // ------------------------------------------------------------------ yardimcilar
    static void At(ParticleSystem p, Vector3 k, Vector3 v, float omur, float boy, Color c)
    {
        var q = new ParticleSystem.EmitParams { position = k, velocity = v, startLifetime = omur, startSize = boy, startColor = c, rotation = Random.Range(0, 360) };
        p.Emit(q, 1);
    }

    static bool Uzak(Vector3 p, float d) => !KameraTakip.Dinleyici(out var k) || (k - p).sqrMagnitude > d * d;

    static int Adet(float n)
    {
        n *= Ayarlar.efekt == 0 ? .5f : Ayarlar.efekt == 1 ? .8f : 1;
        int t = (int)n;
        return Random.value < n - t ? t + 1 : t;
    }

    /// <summary>Zeminin toz rengi; a: ne kadar tozar.</summary>
    static Color ZeminToz(Vector3 p)
    {
        if (!harita) return tozRenk;
        if (Ortam.durum.kar > .45f) return new Color(.92f, .95f, 1, .60f);
        var c = tozRenk;
        switch (harita.ZeminAl(p))
        {
            case HaritaBilgi.Zemin.Cimen: c = new Color(.46f, .44f, .30f, .26f); break;
            case HaritaBilgi.Zemin.KuruOt: c = new Color(.62f, .54f, .38f, .44f); break;
            case HaritaBilgi.Zemin.OrmanTabani: c = new Color(.38f, .30f, .21f, .34f); break;
            case HaritaBilgi.Zemin.Kaya:
            case HaritaBilgi.Zemin.Cakil: c = new Color(.58f, .56f, .52f, .36f); break;
            case HaritaBilgi.Zemin.Camur: c = new Color(.30f, .23f, .16f, .30f); break;
            case HaritaBilgi.Zemin.Arnavut: c = new Color(.56f, .52f, .46f, .28f); break;
            case HaritaBilgi.Zemin.Kar: c = new Color(.92f, .95f, 1, .60f); break;
            case HaritaBilgi.Zemin.Bozkir: c = new Color(.70f, .58f, .42f, .58f); break;
        }
        if (Ortam.durum.islak > .4f) c.a *= .25f;
        return c;
    }

    // ------------------------------------------------------------------ genel efektler
    /// <summary>Ayak/nal/dusme tozu; islak zeminde su sicrar, karda kar savrulur.</summary>
    public static void Toz(Vector3 p, int n, float g)
    {
        if (!toz || Uzak(p, 90)) return;
        var c = ZeminToz(p);
        int a = Adet(n);
        for (int i = 0; i < a; i++)
        {
            var r = Random.insideUnitSphere * .35f * g;
            r.y = Mathf.Abs(r.y);
            At(toz, p + r + Vector3.up * .10f, new Vector3(r.x * 1.8f, .25f + Random.value * .5f, r.z * 1.8f), Random.Range(.8f, 1.9f), Random.Range(.5f, 1.15f) * g, new Color(c.r, c.g, c.b, c.a * Random.Range(.5f, 1f)));
        }
        if (Ortam.durum.islak > .4f)
        {
            At(damla, p + Vector3.up * .03f, Vector3.zero, .45f, .7f * g, new Color(.75f, .80f, .85f, .5f));
            ToprakSac(p, Adet(n * .8f), g, new Color(.70f, .76f, .82f, .7f), .035f);
        }
        else if (n >= 2 && g > .5f && !Uzak(p, 45)) ToprakSac(p, Adet(n * .7f), g, new Color(c.r * .55f, c.g * .52f, c.b * .5f, 1), .045f);
    }

    static void ToprakSac(Vector3 p, int n, float g, Color c, float boy)
    {
        for (int i = 0; i < n; i++)
        {
            var y = Random.insideUnitSphere;
            At(parca, p + y * .12f * g + Vector3.up * .06f, new Vector3(y.x * 1.6f, 1.3f + Random.value * 1.7f, y.z * 1.6f) * Mathf.Sqrt(g), Random.Range(.35f, .8f), boy * Random.Range(.5f, 1.4f) * Mathf.Sqrt(g), c);
        }
    }

    public static void Kivilcim(Vector3 p, Vector3 n, int s)
    {
        if (!kivilcim || Uzak(p, 60)) return;
        int a = Adet(s);
        for (int i = 0; i < a; i++)
            At(kivilcim, p, (n + Random.insideUnitSphere * .9f).normalized * Random.Range(2f, 7.5f), Random.Range(.12f, .42f), Random.Range(.018f, .042f), new Color(1, Random.Range(.55f, .85f), .30f, 1));
        At(kivilcim, p, Vector3.zero, .06f, .38f, new Color(1, .82f, .5f, .7f));
    }

    /// <summary>Kalkan, kapi ve sap kiymiklari.</summary>
    public static void Tahta(Vector3 p, int n)
    {
        if (!tahta || Uzak(p, 60)) return;
        int a = Adet(n);
        for (int i = 0; i < a; i++)
            At(tahta, p + Random.insideUnitSphere * .1f, Random.insideUnitSphere * 2.8f + Vector3.up * 1.8f, Random.Range(.8f, 1.8f), Random.Range(.04f, .15f), new Color(.8f, .62f, .45f, 1));
        if (n > 3) At(darbe, p, Vector3.up * .3f, .5f, .5f, new Color(.70f, .58f, .42f, .35f));
    }

    public static void Darbe(Vector3 p, Vector3 y, bool zirh)
    {
        if (!darbe || Uzak(p, 60)) return;
        if (zirh) Kivilcim(p, -y, 7);
        int a = Adet(4);
        for (int i = 0; i < a; i++)
            At(darbe, p, y * Random.Range(.4f, 1.6f) + Random.insideUnitSphere * .7f, Random.Range(.25f, .5f), Random.Range(.16f, .34f), new Color(.86f, .80f, .70f, .45f));
        At(kivilcim, p, Vector3.zero, .08f, .45f, new Color(1, .9f, .72f, .45f));
    }

    /// <summary>Okun yere/duvara saplanmasi: kucuk toprak sicramasi.</summary>
    public static void OkSaplan(Vector3 p, Vector3 normal)
    {
        if (!toz || Uzak(p, 55)) return;
        var c = ZeminToz(p);
        At(toz, p + normal * .05f, normal * .6f, .7f, .32f, new Color(c.r, c.g, c.b, Mathf.Max(.25f, c.a * .8f)));
        ToprakSac(p, Adet(3), .5f, new Color(c.r * .55f, c.g * .52f, c.b * .5f, 1), .04f);
    }

    public static void Duman(Vector3 p, float g, Color c)
    {
        if (!duman) return;
        var r = Ortam.durum.ruzgar;
        At(duman, p + Random.insideUnitSphere * .15f * g, new Vector3(.45f * r, 1.1f, .3f * r) * g + Random.insideUnitSphere * .2f, Random.Range(2.5f, 5f), Random.Range(.7f, 1.4f) * g, c);
    }

    public static void Ates(Vector3 p, float g)
    {
        if (!ates) return;
        At(ates, p + new Vector3(Random.Range(-.16f, .16f), 0, Random.Range(-.16f, .16f)) * g, new Vector3(Random.Range(-.1f, .1f), Random.Range(.9f, 1.7f), Random.Range(-.1f, .1f)) * g, Random.Range(.35f, .70f), Random.Range(.45f, .80f) * g, new Color(1, 1, 1, .62f));
    }

    /// <summary>Atesten yukselen tek kor.</summary>
    public static void Kor(Vector3 p)
    {
        if (kivilcim) At(kivilcim, p, new Vector3(Random.Range(-.4f, .4f), Random.Range(4.5f, 7.5f), Random.Range(-.4f, .4f)), Random.Range(.7f, 1.2f), .022f, new Color(1, .55f, .2f, 1));
    }

    /// <summary>Soguk havada agizdan cikan buhar.</summary>
    public static void Nefes(Vector3 p, Vector3 yon)
    {
        if (!nefes || !Ortam.soguk || Ayarlar.efekt == 0 || Uzak(p, 14)) return;
        for (int i = 0; i < 2; i++)
            At(nefes, p + yon * .06f * i, yon * Random.Range(.5f, .8f) + Vector3.up * .12f, Random.Range(.7f, 1.1f), Random.Range(.12f, .20f), new Color(.92f, .95f, 1, .20f));
    }

    public static void Patlama(Vector3 p)
    {
        Toz(p, 26, 3);
        ToprakSac(p, Adet(40), 3, new Color(.36f, .30f, .23f, 1), .07f);
        for (int i = 0; i < 9; i++)
            At(duman, p + Random.insideUnitSphere, Random.insideUnitSphere * 2.4f + Vector3.up * 2, Random.Range(1.5f, 3.2f), Random.Range(1.5f, 3.2f), new Color(.60f, .55f, .47f, .62f));
        Tahta(p, 14);
    }

    /// <summary>Elden dusen silah/kalkan: fizik verilir, 40'tan fazlasi en eskiden silinir.</summary>
    public static void EsyaDusur(GameObject g, Vector3 v, float boy)
    {
        if (Uzak(g.transform.position, 70))
        {
            Object.Destroy(g);
            return;
        }
        g.transform.SetParent(kok, true);
        g.layer = 11;
        var c = g.AddComponent<BoxCollider>();
        var m = g.GetComponent<MeshFilter>();
        if (m)
        {
            c.center = m.sharedMesh.bounds.center;
            c.size = Vector3.Max(m.sharedMesh.bounds.size, Vector3.one * .05f);
        }
        var r = g.AddComponent<Rigidbody>();
        r.mass = 1.6f;
        r.linearVelocity = v + Vector3.up * 1.5f;
        r.angularVelocity = Random.insideUnitSphere * 6;
        dusen.Enqueue(g);
        while (dusen.Count > 40)
        {
            var o = dusen.Dequeue();
            if (o) Object.Destroy(o);
        }
    }
}
