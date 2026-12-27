using UnityEngine;

/// <summary>Harita parcaciklari: baca ve yangin dumani, alev, toz, yavas bulutlar. Butun yayimlar elle (GC'siz).</summary>
public sealed class DunyaEfekt
{
    readonly ParticleSystem duman, alev, toz, bulut;
    ParticleSystem.EmitParams e;
    readonly Transform kok;

    public DunyaEfekt(DunyaVeri v, Transform ebeveyn)
    {
        kok = new GameObject("Efektler").transform;
        kok.SetParent(ebeveyn, false);
        duman = Kur("duman", v.mDuman, 1800, .45f, 2.3f, .02f);
        toz = Kur("toz", v.mDuman, 900, .5f, 1.9f, 0);
        alev = Kur("alev", v.mAlev, 700, 1, .25f, 0);
        bulut = Kur("bulut", v.mBulut, 60, 1, 1.05f, 0);
        for (int i = 0; i < 26; i++) Bulut(Random.value * 160);
    }

    ParticleSystem Kur(string ad, Material m, int azami, float bas, float son, float ruzgar)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(kok, false);
        var p = g.AddComponent<ParticleSystem>();
        p.Stop();
        var a = p.main;
        a.maxParticles = azami;
        a.simulationSpace = ParticleSystemSimulationSpace.World;
        a.playOnAwake = false;
        a.loop = true;
        a.startSpeed = 0;
        a.useUnscaledTime = false;
        var em = p.emission;
        em.enabled = false;
        var s = p.shape;
        s.enabled = false;
        var ts = p.textureSheetAnimation;
        ts.enabled = true;
        ts.numTilesX = ts.numTilesY = 2;
        ts.animation = ParticleSystemAnimationType.WholeSheet;
        ts.frameOverTime = new ParticleSystem.MinMaxCurve(0);
        ts.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
        var c = p.colorOverLifetime;
        c.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .14f), new GradientAlphaKey(.62f, .55f), new GradientAlphaKey(0, 1) });
        c.color = gr;
        var b = p.sizeOverLifetime;
        b.enabled = true;
        b.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, bas, 1, son));
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.maxParticleSize = 4;
        r.sortMode = ParticleSystemSortMode.Distance;
        if (ruzgar > 0)
        {
            var f = p.forceOverLifetime;
            f.enabled = true;
            f.space = ParticleSystemSimulationSpace.World;
            f.x = .16f;
            f.z = .10f;
        }
        p.Play();
        return p;
    }

    void Yay(ParticleSystem p, Vector3 k, Vector3 v, float omur, float boy, Color c)
    {
        e.position = k;
        e.velocity = v;
        e.startLifetime = omur;
        e.startSize = boy;
        e.startColor = c;
        e.rotation = Random.value * 360;
        e.angularVelocity = (Random.value - .5f) * 24;
        p.Emit(e, 1);
    }

    public void Baca(Vector3 p, float b) => Yay(duman, p, new Vector3(.12f, .42f + Random.value * .16f, .07f), 4.6f + Random.value * 2f, .46f * b, new Color(.84f, .85f, .88f, .24f));
    public void Kara(Vector3 p, float b) => Yay(duman, p + Random.insideUnitSphere * .4f * b, new Vector3(.25f, 1.0f + Random.value * .5f, .15f), 4 + Random.value * 2, .95f * b, new Color(.20f, .18f, .17f, .60f));
    public void Alev(Vector3 p, float b) => Yay(alev, p + new Vector3(Random.value - .5f, 0, Random.value - .5f) * .35f * b, new Vector3(0, .9f + Random.value * .7f, 0) * b, .45f + Random.value * .35f, .62f * b, new Color(1, .36f + Random.value * .22f, .10f, .85f));
    public void Toz(Vector3 p, float b, bool kar)
    {
        var c = kar ? new Color(.92f, .95f, 1, .34f) : new Color(.78f, .67f, .50f, .34f);
        Yay(toz, p + new Vector3(Random.value - .5f, .1f, Random.value - .5f) * .5f, new Vector3((Random.value - .5f) * .5f, .28f + Random.value * .2f, (Random.value - .5f) * .5f), .8f + Random.value * .7f, .55f * b, c);
    }
    public void SavasTozu(Vector3 p, float b, bool kar) => Yay(toz, p + new Vector3(Random.value - .5f, .1f, Random.value - .5f) * 3.4f * b, new Vector3((Random.value - .5f) * .4f, .4f, (Random.value - .5f) * .4f), 1.8f + Random.value, 1.5f * b, kar ? new Color(.92f, .95f, 1, .30f) : new Color(.72f, .62f, .48f, .32f));

    void Bulut(float yas)
    {
        // bir bulut: yan yana birkac puf
        var o = new Vector3(Random.value * 1160 - 120, 66 + Random.value * 16, Random.value * 900 - 80) + new Vector3(1.6f, 0, .7f) * yas;
        int n = 3 + Random.Range(0, 4);
        for (int i = 0; i < n && bulut.particleCount < 58; i++)
            Yay(bulut, o + new Vector3((Random.value - .5f) * 46, (Random.value - .5f) * 5, (Random.value - .5f) * 20), new Vector3(1.6f, 0, .7f), 170 - yas * .5f, 30 + Random.value * 26, new Color(1, 1, 1, .17f));
    }

    public void Guncelle(float dt)
    {
        if (bulut.particleCount < 44 && Random.value < dt * .4f) Bulut(0);
    }
}
