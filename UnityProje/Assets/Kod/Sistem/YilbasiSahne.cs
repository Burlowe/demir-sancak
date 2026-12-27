using System.Collections.Generic;
using UnityEngine;

/// <summary>Sahnedeki yilbasi suslerinin koku: gece katsayisi, en cok 8 gercek isik havuzu, nefes bugusu, baca dumani, can sesi.</summary>
public class YilbasiSahne : MonoBehaviour
{
    public const int AzamiIsik = 8;
    public class Kaynak { public Vector3 p; public float guc, menzil; public int isik = -1; }
    public readonly List<Kaynak> kaynaklar = new List<Kaynak>();
    public readonly List<Vector3> bacalar = new List<Vector3>();
    /// <summary>Kokun disina takilan parcalar (kapi kanadindaki celenk gibi); tema kapaninca silinir.</summary>
    public readonly List<GameObject> disari = new List<GameObject>();
    public HaritaBilgi harita;
    public float gece;
    /// <summary>Gercek isik verilen en uzak kaynak (sefer haritasinda kamera yuksektedir).</summary>
    public float isikUzak = 75;

    readonly Light[] isik = new Light[AzamiIsik];
    readonly Kaynak[] sahip = new Kaynak[AzamiIsik];
    readonly float[] acik = new float[AzamiIsik];
    readonly List<Transform> figurBas = new List<Transform>();
    float secT, geceT, bacaT, nefesT, figurT = 1.2f;
    int nefesI;
    static readonly int pGece = Shader.PropertyToID("_DS_YbGece");

    void Start()
    {
        for (int i = 0; i < AzamiIsik; i++)
        {
            var g = new GameObject("yb_isik");
            g.transform.SetParent(transform, false);
            var l = isik[i] = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.color = new Color(1, .60f, .28f);
            l.enabled = false;
        }
        GeceOlc();
    }

    void OnDestroy()
    {
        Shader.SetGlobalFloat(pGece, 0);
        if (atesSes > 0) Ses.OrtamEk(2, null, 0);
    }

    // ---------------------------------------------------------------- sesler: seyrek ve kisik
    struct SesNokta { public string ad; public Vector3 p; public float g, menzil; public bool savasta; }
    readonly List<SesNokta> sesNoktalari = new List<SesNokta>();
    readonly List<int> duyulan = new List<int>();
    readonly List<Vector3> atesler = new List<Vector3>();
    float sesT = 6, atesT, atesSes;

    /// <summary>Ara sira calinan yer sesi (can, cingirak, kahkaha). savasta false: yalniz savas disinda (menu, kurulum, harita).</summary>
    public void SesEkle(string ad, Vector3 p, float g, float menzil, bool savasta) => sesNoktalari.Add(new SesNokta { ad = ad, p = p, g = g, menzil = menzil, savasta = savasta });

    /// <summary>Yaninda odun citirtisi duyulan ates; basinda ara sira gulusulur.</summary>
    public void AtesEkle(Vector3 p)
    {
        atesler.Add(p);
        SesEkle("kahkaha", p, .30f, 26, false);
    }

    /// <summary>Gunesin gucu ve yuksekliginden gece katsayisi (0 gunduz, 1 aksam/gece).</summary>
    public void GeceOlc()
    {
        var s = RenderSettings.sun;
        float g = 1;
        if (s && s.isActiveAndEnabled)
        {
            var c = s.color;
            float e = s.intensity * (c.r * .3f + c.g * .55f + c.b * .15f) * Mathf.Clamp01(-s.transform.forward.y);
            g = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .95f, e));
        }
        gece = g;
        Shader.SetGlobalFloat(pGece, g);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        geceT -= dt;
        if (geceT < 0) { geceT = .5f; GeceOlc(); }
        if (KameraTakip.Dinleyici(out var k)) { Isiklar(k, dt); Sesler(k, dt); }
        bacaT -= dt;
        if (bacaT < 0 && bacalar.Count > 0) { bacaT = .42f; foreach (var b in bacalar) YilbasiEfekt.Baca(b); }
        nefesT -= dt;
        if (nefesT < 0 && harita) { nefesT = .1f; Nefes(k); }
    }

    bool isikKapali;
    /// <summary>Olcum icin gercek isiklari kapatir.</summary>
    public void IsikKapat(bool k) => isikKapali = k;

    void Isiklar(Vector3 k, float dt)
    {
        secT -= dt;
        if (secT < 0) { secT = .35f; Sec(k); }
        for (int i = 0; i < AzamiIsik; i++)
        {
            var s = sahip[i];
            bool var_ = s != null && s.isik == i;
            acik[i] = Mathf.MoveTowards(acik[i], var_ ? 1 : 0, dt * 2.2f);
            if (!var_ && acik[i] <= 0) { sahip[i] = null; if (isik[i].enabled) isik[i].enabled = false; continue; }
            if (s == null) continue;
            float t = Time.time * 1.7f + i * 57.3f, tit = .90f + .07f * Mathf.Sin(t * 3.1f) + .05f * Mathf.Sin(t * 7.3f);
            float g = s.guc * acik[i] * tit * Mathf.InverseLerp(.08f, 1, gece);          // gunduz hic isik cizilmez
            isik[i].intensity = g;
            isik[i].enabled = g > .02f && !isikKapali;
        }
    }

    readonly List<(float p, Kaynak k)> aday = new List<(float, Kaynak)>();
    static readonly System.Comparison<(float p, Kaynak k)> sirala = (a, b) => b.p.CompareTo(a.p);

    /// <summary>Kameraya gore en etkili kaynaklara isik verir; sahipli olanlar hafif oncelikli (titreme olmasin).</summary>
    void Sec(Vector3 k)
    {
        int azami = Ayarlar.grafik >= 3 ? AzamiIsik : 2 + Ayarlar.grafik;          // dusuk 2, orta 3, yuksek 4, cok yuksek 8
        aday.Clear();
        foreach (var s in kaynaklar)
        {
            float d = Vector3.Distance(k, s.p);
            if (d > isikUzak) { s.isik = -1; continue; }
            aday.Add((s.guc * s.menzil / (6 + d) * (s.isik >= 0 ? 1.25f : 1), s));
        }
        aday.Sort(sirala);
        for (int i = 0; i < aday.Count; i++) if (i >= azami) aday[i].k.isik = -1;
        for (int i = 0; i < aday.Count && i < azami; i++)
        {
            var s = aday[i].k;
            if (s.isik >= 0) continue;
            for (int j = 0; j < azami; j++)
            {
                if (sahip[j] != null) continue;
                sahip[j] = s;
                s.isik = j;
                isik[j].transform.position = s.p;
                isik[j].range = s.menzil;
                break;
            }
        }
    }

    void Sesler(Vector3 k, float dt)
    {
        atesT -= dt;
        if (atesT < 0)
        {
            atesT = .4f;
            float g = 0;
            for (int i = 0; i < atesler.Count; i++) g = Mathf.Max(g, .35f * Mathf.Clamp01(1 - (Vector3.Distance(k, atesler[i]) - 3) / 15));
            if (!Yilbasi.SesVar("ates_citirti")) g = 0;
            if (Mathf.Abs(g - atesSes) > .02f || g == 0 && atesSes > 0)
            {
                atesSes = g;
                Ses.OrtamEk(2, g > 0 ? "ates_citirti" : null, g);
            }
        }
        sesT -= dt;
        if (sesT > 0) return;
        sesT = Random.Range(24f, 55f);                              // butun sahne icin tek sayac: bir seferde bir ses
        bool savas = Savas.I && Savas.I.asama == Savas.Asama.Savas;
        duyulan.Clear();
        for (int i = 0; i < sesNoktalari.Count; i++)
        {
            var n = sesNoktalari[i];
            if ((n.savasta || !savas) && (n.p - k).sqrMagnitude < n.menzil * n.menzil) duyulan.Add(i);
        }
        if (duyulan.Count == 0) { sesT = 5; return; }
        var s = sesNoktalari[duyulan[Random.Range(0, duyulan.Count)]];
        Yilbasi.SesCal(s.ad, s.p, s.g, Random.Range(.94f, 1.08f));
    }

    void Nefes(Vector3 k)
    {
        var sv = Savas.I;
        if (sv)
        {
            int n = sv.hepsi.Count;
            for (int q = 0; q < 24 && q < n; q++)                  // tur basina 24 asker: hepsi ~1-2 sn'de bir gozden gecer
            {
                nefesI = (nefesI + 1) % n;
                var s = sv.hepsi[nefesI];
                if (!s || !s.Canli || s.uzaklik > 17 || !s.kBas || Random.value > .5f) continue;
                var y = s.Ileri;
                YilbasiEfekt.Soluk(s.kBas.position + y * .15f + Vector3.up * .05f, y, 1);
                if (s.Atli && Random.value < .6f) YilbasiEfekt.Soluk(s.binek.Konum + s.binek.tr.forward * 1.45f + Vector3.up * 1.75f, s.binek.tr.forward, 1.9f);
            }
            return;
        }
        figurT -= .1f;
        if (figurT < 0)                                             // menu: ates basindaki askerler
        {
            figurT = 3;
            figurBas.Clear();
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) foreach (var t in a.GetComponentsInChildren<Transform>()) if (t.name == "head") figurBas.Add(t);
        }
        if (figurBas.Count == 0 || Random.value > .22f) return;
        var b = figurBas[Random.Range(0, figurBas.Count)];
        if (!b) return;
        var kk = b;
        while (kk.parent && kk.name != "fig" && kk.name != "Kahraman" && kk.name != "At") kk = kk.parent;
        var yon = kk.forward;
        bool at = kk.name == "At";
        YilbasiEfekt.Soluk(b.position + yon * (at ? .45f : .15f) + Vector3.up * .04f, yon, at ? 1.9f : 1.05f);
    }
}
