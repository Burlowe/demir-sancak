using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Kurulus sinematiginin harita bolumu: baskentin ustunden acilir, yeni topraklar altin halkalarla dogar, krallik adi ve komsularin tepkisi gosterilir.
/// Dunya sahnesi acilinca Oyun ekler (KrallikSinematik.haritaYer >= 0 iken); bitince haritayi oldugu gibi oyuncuya birakir.
/// </summary>
[DefaultExecutionOrder(500)]
public class KrallikHarita : MonoBehaviour
{
    static readonly CultureInfo Tr = new CultureInfo("tr-TR");
    readonly List<Canvas> gizli = new List<Canvas>();
    readonly LineRenderer[] halka = new LineRenderer[3];
    DunyaGorunum g;
    SeferArayuz arayuz;
    Canvas tuval;
    CanvasGroup yaziG, komsuG;
    RectTransform komsuR;
    Image perde;
    float parla;
    bool atla, bitti;

    IEnumerator Start()
    {
        int yer = KrallikSinematik.haritaYer;
        KrallikSinematik.haritaYer = -1;
        var m = SeferMotoru.I;
        PerdeKur();
        while (!DunyaGorunum.I || DunyaGorunum.I.kamera == null) yield return null;
        yield return null;                                               // arayuz ayni karede kuruldu; ilk Update'i gecsin
        g = DunyaGorunum.I;
        arayuz = SeferArayuz.I;
        DunyaGorunum.kilit = true;
        DunyaGorunum.dur = true;
        g.takip = false;
        ArayuzGizle();
        g.Tazele();
        YaziKur(m, yer);
        HalkaKur();
        Ses.Muzik("muzik_krallik", 1);
        StartCoroutine(Akis(m, yer));
    }

    // ------------------------------------------------------------------ kurulum
    void PerdeKur()
    {
        tuval = UI.Tuval("SinematikTuval", 60);
        tuval.transform.SetParent(transform);
        perde = UI.Resim(UI.Dolu(tuval.transform, "perde"), null, Color.black);
    }

    /// <summary>Harita gostergeleri ve etiketler sinematik boyunca gorunmez; arayuz de girdi dinlemez.</summary>
    void ArayuzGizle()
    {
        if (arayuz) arayuz.enabled = false;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!c.isRootCanvas || c == tuval || !c.enabled || c.renderMode == RenderMode.WorldSpace) continue;
            c.enabled = false;
            gizli.Add(c);
        }
    }

    void YaziKur(SeferMotoru m, int yer)
    {
        var k = tuval.transform;
        var v = m.DevletAl(SeferMotoru.OYUNCU);
        for (int i = 0; i < 2; i++)
        {
            var s = UI.R(k, "serit", new Vector2(.5f, i), Vector2.zero, new Vector2(0, 104));
            s.anchorMin = new Vector2(0, i);
            s.anchorMax = new Vector2(1, i);
            UI.Resim(s, null, Color.black);
        }
        var y = UI.Dolu(k, "yazi");
        yaziG = y.gameObject.AddComponent<CanvasGroup>();
        yaziG.alpha = 0;
        var ust = new Vector2(.5f, 1);
        UI.Resim(UI.R(y, "arma", ust, new Vector2(0, -132), new Vector2(150, 150)), null).sprite = SancakUret.Arma(v.sancak);
        var ad = UI.Yazi(y, v.ad.ToUpper(Tr), 76, ust, new Vector2(0, -290), new Vector2(1700, 96), TextAlignmentOptions.Center, UI.Altin, true);
        UI.Golge(ad, .8f);
        int kale = 0, koy = 0;
        foreach (var q in m.d.yerlesimler) if (q.devlet == SeferMotoru.OYUNCU) { if (q.tur == YerTur.Koy) koy++; else kale++; }
        string top = $"Başkent {m.Yer(yer).ad}   ·   {kale} kale" + (koy > 0 ? $", {koy} köy" : "") + $"   ·   {SeferMotoru.Say(m.OyuncuGrup.askerler) + 1} kılıç";
        UI.Golge(UI.Yazi(y, top, 28, ust, new Vector2(0, -388), new Vector2(1500, 44), TextAlignmentOptions.Center, UI.Krem), .8f);
        KomsuKur(m, k);
        UI.Golge(UI.Yazi(k, "Esc: geç", 18, new Vector2(1, 0), new Vector2(-30, 38), new Vector2(200, 26), TextAlignmentOptions.Right, UI.Soluk));
        perde.transform.SetAsLastSibling();
    }

    void KomsuKur(SeferMotoru m, Transform k)
    {
        komsuR = UI.R(k, "komsular", new Vector2(.5f, 0), new Vector2(0, 128), new Vector2(1560, 150));
        komsuG = komsuR.gameObject.AddComponent<CanvasGroup>();
        komsuG.alpha = 0;
        var l = new List<Devlet>();
        for (int i = 0; i < 3; i++) if (!m.DevletAl(i).yikildi) l.Add(m.DevletAl(i));
        for (int i = 0; i < l.Count; i++)
        {
            float x = (i - (l.Count - 1) * .5f) * 520;
            var kutu = UI.R(komsuR, "komsu", new Vector2(.5f, .5f), new Vector2(x, 0), new Vector2(490, 140));
            UI.Resim(UI.Dolu(kutu, "zemin"), "ipucu", new Color(1, 1, 1, .92f), true);
            UI.Resim(UI.R(kutu, "arma", new Vector2(0, .5f), new Vector2(18, 0), new Vector2(92, 92)), null).sprite = SancakUret.Arma(l[i].sancak);
            UI.Y(kutu, l[i].hukumdar, 23, 126, 20, 346, 32, TextAlignmentOptions.Left, UI.Altin, true);
            UI.Y(kutu, Tepki(m, l[i]), 20, 126, 54, 346, 70, TextAlignmentOptions.TopLeft, UI.Krem);
        }
    }

    /// <summary>Tepki, devletin o anki gercek durumundan okunur.</summary>
    static string Tepki(SeferMotoru m, Devlet v)
    {
        if (m.Dusman(SeferMotoru.OYUNCU, v.id)) return v.oyuncuIliski < -40 ? "\"O taç başında uzun durmayacak.\"" : "\"Savaş meydanında görüşürüz.\"";
        if (v.kisilik == Kisilik.Tuccar) return "\"Yeni bir taç, yeni bir pazar demek.\"";
        return v.oyuncuIliski < -10 ? "\"Ben böyle bir krallık tanımıyorum.\"" : "\"Şimdilik izleyelim.\"";
    }

    void HalkaKur()
    {
        for (int i = 0; i < halka.Length; i++)
        {
            var o = new GameObject("halka");
            o.transform.SetParent(transform);
            var l = o.AddComponent<LineRenderer>();
            l.loop = true;
            l.useWorldSpace = true;
            l.positionCount = 160;
            l.numCornerVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.material = new Material(Shader.Find("Sprites/Default"));
            l.enabled = false;
            halka[i] = l;
        }
    }

    // ------------------------------------------------------------------ akis
    IEnumerator Akis(SeferMotoru m, int yer)
    {
        var p = m.Yer(yer).konum;
        Alan(m, p, out var orta, out float genis);
        float yon = g.kamera.yonH;
        g.kamera.yonH = yon - 22;
        g.kamera.Git(p, 34, true);
        StartCoroutine(Perde(1, 0, 1.2f));
        for (float t = 0; t < 3; t += Time.unscaledDeltaTime)            // baskentin ustunde agir donus
        {
            g.kamera.yonH = yon - 22 + t * 4;
            yield return null;
        }
        Ses.Cal2("boru_hucum", .8f);
        for (int i = 0; i < halka.Length; i++) StartCoroutine(Halka(halka[i], p, genis * 1.25f, i * .75f));
        StartCoroutine(Parla());
        StartCoroutine(Belir(yaziG, .9f, 1.2f));
        float bas = g.kamera.uzakH;
        const float ACILIS = 5.2f;
        for (float t = 0; t < ACILIS; t += Time.unscaledDeltaTime)       // yukselis: topraklar kadraja girer
        {
            float u = Mathf.SmoothStep(0, 1, t / ACILIS);
            g.kamera.odakH = Vector2.Lerp(p, orta, u);
            g.kamera.uzakH = Mathf.Exp(Mathf.Lerp(Mathf.Log(bas), Mathf.Log(Mathf.Clamp(genis * 3.1f, 240, 560)), u));
            g.kamera.yonH = Mathf.Lerp(yon - 10, yon, u);
            yield return null;
        }
        Ses.Cal2("davul", .7f);
        StartCoroutine(Belir(komsuG, 0, .8f));
        for (float t = 0; t < 4.6f; t += Time.unscaledDeltaTime)
        {
            komsuR.anchoredPosition = new Vector2(0, Mathf.Lerp(88, 128, Mathf.SmoothStep(0, 1, t / .8f)));
            yield return null;
        }
        yield return Birak(m, yer);
    }

    /// <summary>Oyuncu topraklarinin ortasi ve yari genisligi.</summary>
    static void Alan(SeferMotoru m, Vector2 p, out Vector2 orta, out float genis)
    {
        Vector2 a = p, b = p;
        foreach (var y in m.d.yerlesimler)
        {
            if (y.devlet != SeferMotoru.OYUNCU) continue;
            a = Vector2.Min(a, y.konum);
            b = Vector2.Max(b, y.konum);
        }
        orta = (a + b) * .5f;
        genis = Mathf.Max(70, (b - a).magnitude * .5f + 50);
    }

    IEnumerator Halka(LineRenderer l, Vector2 p, float r, float gecik)
    {
        yield return new WaitForSecondsRealtime(gecik);
        l.enabled = true;
        const float SURE = 3.4f;
        for (float t = 0; t < SURE; t += Time.unscaledDeltaTime)
        {
            float u = 1 - Mathf.Pow(1 - t / SURE, 2.2f), rr = Mathf.Lerp(6, r, u);
            for (int i = 0; i < l.positionCount; i++)
            {
                float a = i * Mathf.PI * 2 / l.positionCount;
                var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                l.SetPosition(i, new Vector3(q.x, g.ZeminY(q) + 1.2f, q.y));
            }
            l.widthMultiplier = g.kamera.uzak * .008f;
            var c = UI.Altin;
            c.a = (1 - u) * .95f;
            l.startColor = l.endColor = c;
            yield return null;
        }
        l.enabled = false;
    }

    /// <summary>Sinir boyalari bir sure daha parlak ve kalin cizilir (DunyaGorunum her kare kendi degerini yazar, biz ustune).</summary>
    IEnumerator Parla()
    {
        for (float t = 0; t < 7.5f; t += Time.unscaledDeltaTime)
        {
            parla = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((7.5f - t) / 2.5f) * (.8f + .2f * Mathf.Sin(t * 3.2f));
            yield return null;
        }
        parla = 0;
    }

    void LateUpdate()
    {
        if (parla <= 0) return;
        var a = Shader.GetGlobalVector("_DSD_SinirAyar");
        Shader.SetGlobalVector("_DSD_SinirAyar", new Vector4(Mathf.Min(1, a.x + parla * .3f), a.y * (1 + parla * .8f), a.z, a.w));
    }

    IEnumerator Belir(CanvasGroup c, float gecik, float sure)
    {
        yield return new WaitForSecondsRealtime(gecik);
        for (float t = 0; t < sure; t += Time.unscaledDeltaTime) { c.alpha = t / sure; yield return null; }
        c.alpha = 1;
    }

    IEnumerator Perde(float a, float b, float sure)
    {
        for (float t = 0; t < sure; t += Time.unscaledDeltaTime) { perde.color = new Color(0, 0, 0, Mathf.Lerp(a, b, t / sure)); yield return null; }
        perde.color = new Color(0, 0, 0, b);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || atla || !g || !(k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) return;
        atla = true;
        StopAllCoroutines();
        foreach (var h in halka) if (h) h.enabled = false;
        parla = 0;
        StartCoroutine(Birak(SeferMotoru.I, -1));
    }

    /// <summary>Yazilari soldurur, kamerayi oyuncuya dondurur, arayuzu ve girdiyi geri verir.</summary>
    IEnumerator Birak(SeferMotoru m, int yer)
    {
        if (bitti) yield break;
        bitti = true;
        g.kamera.Git(m.OyuncuGrup.konum, 95);
        float ya = yaziG.alpha, ka = komsuG.alpha, pe = perde.color.a;
        for (float t = 0; t < .7f; t += Time.unscaledDeltaTime)
        {
            float u = 1 - t / .7f;
            yaziG.alpha = ya * u;
            komsuG.alpha = ka * u;
            perde.color = new Color(0, 0, 0, pe * u);
            yield return null;
        }
        foreach (var c in gizli) if (c) c.enabled = true;
        DunyaGorunum.kilit = false;
        g.takip = true;
        if (arayuz) { arayuz.enabled = true; arayuz.Tazele(); }
        Destroy(gameObject);
    }

    void OnDestroy() { foreach (var h in halka) if (h) Destroy(h.sharedMaterial); }
}
