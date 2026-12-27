using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Yilbasi parcaciklari: kar patlamasi, dokulen kar, soluk bugusu, baca dumani, dagilan kardan adam parcalari.</summary>
public static class YilbasiEfekt
{
    static ParticleSystem kar, topak, buhar, duman;
    static Transform kok;

    static ParticleSystem P(string ad, Material m, int azami, float yercekimi, bool carp, Mesh orgu = null)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(kok, false);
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
        if (orgu)
        {
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = orgu;
            r.alignment = ParticleSystemRenderSpace.World;               // uv1 akisi yok: golgelendirici dilim 0'i (kar) okur
            r.enableGPUInstancing = false;
        }
        if (carp)
        {
            var c = p.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.World;
            c.collidesWith = 1 << 8 | 1 << 9;
            c.bounce = .15f;
            c.dampen = .55f;
            c.quality = ParticleSystemCollisionQuality.Medium;
        }
        p.Play();
        return p;
    }

    static void Soluk(ParticleSystem p, float bas, float son, float giris = .1f)
    {
        var c = p.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, giris), new GradientAlphaKey(.6f, .5f), new GradientAlphaKey(0, 1) });
        c.color = g;
        var s = p.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, bas, 1, son));
    }

    public static void Kur(Transform ebeveyn)
    {
        kok = new GameObject("YilbasiEfekt").transform;
        kok.SetParent(ebeveyn, false);
        var v = Varliklar.I;
        kar = P("kar_tozu", v.dumanMat, 500, .06f, false);
        Soluk(kar, .5f, 1.7f, .05f);
        topak = P("kar_topak", YilbasiVarlik.I.yuzey, 260, 1, true, YilbasiVarlik.I.Al("kar_topu").lod[^1]);
        var b = topak.sizeOverLifetime;
        b.enabled = true;
        b.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.8f, 1), new Keyframe(1, 0)));
        buhar = P("soluk", v.dumanMat, 220, -.015f, false);
        Soluk(buhar, .35f, 1.6f, .15f);
        duman = P("baca", v.dumanMat, 260, -.02f, false);
        Soluk(duman, .5f, 2.1f, .12f);
    }

    static void E(ParticleSystem p, Vector3 k, Vector3 v, float omur, float boy, Color c)
    {
        var q = new ParticleSystem.EmitParams { position = k, velocity = v, startLifetime = omur, startSize = boy, startColor = c, rotation3D = Random.insideUnitSphere * 180 };
        p.Emit(q, 1);
    }

    static bool Uzak(Vector3 p, float d) => !KameraTakip.Dinleyici(out var k) || (k - p).sqrMagnitude > d * d;

    /// <summary>Kar topu / ok isabeti: toz bulutu + firlayan topaklar. g: buyukluk (1 = kar topu).</summary>
    public static void Patlat(Vector3 p, Vector3 yon, float g)
    {
        if (!kar || Uzak(p, 90)) return;
        int n = Mathf.RoundToInt(9 * g);
        for (int i = 0; i < n; i++) E(kar, p + Random.insideUnitSphere * .12f * g, yon * Random.Range(.2f, 1.4f) + Random.insideUnitSphere * 1.5f * Mathf.Sqrt(g) + Vector3.up * .5f, Random.Range(.35f, .95f), Random.Range(.25f, .60f) * Mathf.Sqrt(g), new Color(.95f, .97f, 1, Random.Range(.35f, .75f)));
        n = Mathf.RoundToInt(7 * g);
        for (int i = 0; i < n; i++) E(topak, p + Random.insideUnitSphere * .08f * g, yon * Random.Range(.3f, 2f) + Random.insideUnitSphere * 2.2f + Vector3.up * 1.4f, Random.Range(.8f, 2f), Random.Range(.18f, .60f) * Mathf.Sqrt(g), Color.white);
    }

    /// <summary>Agactan dokulen kar perdesi.</summary>
    public static void Dok(Vector3 taban, float R, float H, int n)
    {
        if (!kar || Uzak(taban, 80)) return;
        for (int i = 0; i < n; i++)
        {
            float t = Random.value, a = Random.value * 6.28f, r = R * (1 - t * .85f) * Random.Range(.5f, 1f);
            var p = taban + new Vector3(Mathf.Sin(a) * r, H * (.12f + .8f * t), Mathf.Cos(a) * r);
            E(kar, p, new Vector3(0, Random.Range(-2.2f, -.6f), 0) + Random.insideUnitSphere * .3f, Random.Range(.7f, 1.6f), Random.Range(.3f, .8f), new Color(.95f, .97f, 1, Random.Range(.3f, .6f)));
            if (i % 2 == 0) E(topak, p, Random.insideUnitSphere * .5f, Random.Range(1.2f, 2.2f), Random.Range(.4f, 1.4f), Color.white);
        }
    }

    /// <summary>Soguk havada nefes. p: agiz onu, yon: bakis yonu.</summary>
    public static void Soluk(Vector3 p, Vector3 yon, float g)
    {
        if (!buhar) return;
        for (int i = 0; i < 2; i++) E(buhar, p + yon * (.04f * i), yon * Random.Range(.35f, .6f) + Vector3.up * .12f + Random.insideUnitSphere * .05f, Random.Range(.9f, 1.5f), Random.Range(.13f, .20f) * g, new Color(.93f, .95f, 1, .17f));
    }

    public static void Baca(Vector3 p)
    {
        if (!duman || Uzak(p, 160)) return;
        E(duman, p + Random.insideUnitSphere * .08f, new Vector3(.32f, Random.Range(.65f, .95f), .22f), Random.Range(5f, 7.5f), Random.Range(.55f, .85f), new Color(.72f, .72f, .75f, .34f));
    }

    /// <summary>Kardan adamin sapkasini, kalkanini savurur (dusen esya kurallariyla: en cok 40, uzaktaysa hic).</summary>
    public static void Savur(string ad, Vector3 p, Vector3 hiz)
    {
        var m = YilbasiVarlik.I.Al(ad);
        if (m == null) return;
        var g = new GameObject(ad);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Random.value * 360, 0));
        g.AddComponent<MeshFilter>().sharedMesh = m.lod[0];
        g.AddComponent<MeshRenderer>().sharedMaterials = YilbasiVarlik.I.Malzemeler(m.maske[0]);
        Efekt.EsyaDusur(g, hiz, 1);
    }
}
