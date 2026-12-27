using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Harita ustu yazilar: yerlesim levhalari (arma, ad, garnizon), birlik sayilari, kesif noktasi adlari, gorev isaretleri.
/// Ust uste binenlerden onemsiz olan solar; uzaklastikca koyler ve kucuk gruplar gizlenir.
/// </summary>
public sealed class DunyaEtiketler
{
    sealed class Etiket
    {
        public RectTransform r;
        public CanvasGroup g;
        public Image plaka, arma;
        public TextMeshProUGUI ad, sayi;
        public int deger = -1, devlet = -2, durum = -1;
        public float a, hedef, oncelik;
        public Vector2 p, boy;
        public Vector3 yer;
        public bool acik;
    }

    readonly DunyaGorunum d;
    readonly Canvas tuval;
    readonly RectTransform kok;
    readonly List<Etiket> yer = new List<Etiket>(), kesif = new List<Etiket>(), gorev = new List<Etiket>(), savas = new List<Etiket>();
    readonly Dictionary<int, Etiket> grup = new Dictionary<int, Etiket>();
    readonly Stack<Etiket> havuz = new Stack<Etiket>();
    readonly List<Etiket> hepsi = new List<Etiket>();
    readonly List<int> sil = new List<int>();
    static readonly System.Comparison<Etiket> SIRA = (x, y) => y.oncelik.CompareTo(x.oncelik);
    readonly Texture2D plakaT, savasT;
    readonly Sprite plakaS, savasS;

    static readonly Color DUSMAN = new Color(1, .52f, .42f), DOST = new Color(1, .86f, .52f), NOTR = new Color(.95f, .92f, .84f);

    public DunyaEtiketler(DunyaGorunum g)
    {
        d = g;
        tuval = UI.Tuval("HaritaEtiketleri", -20);
        tuval.transform.SetParent(g.transform, false);
        var cr = tuval.GetComponent<GraphicRaycaster>();
        if (cr) Object.Destroy(cr);
        kok = (RectTransform)tuval.transform;
        plakaT = PlakaDoku();
        plakaS = Sprite.Create(plakaT, new Rect(0, 0, 96, 64), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
        savasT = SavasDoku();
        savasS = Sprite.Create(savasT, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 100);
        for (int i = 0; i < DunyaUret.Yerler.Length; i++) yer.Add(YerEtiketi(i));
        foreach (var k in g.veri.kesif)
        {
            if (string.IsNullOrEmpty(k.ad)) continue;
            var e = Yeni("kesif", 0);
            e.ad = Yazi(e.r, k.ad, 13.5f, new Color(.93f, .88f, .74f), TextAlignmentOptions.Center);
            e.ad.fontStyle = FontStyles.Italic;
            e.boy = new Vector2(Gen(e.ad) + 10, 20);
            e.yer = k.p + Vector3.up * (k.orgu == "uluagac" ? 4.6f : k.orgu == "ykule" ? 4.4f : 2.9f);
            e.oncelik = 1;
            kesif.Add(e);
        }
    }

    public void Birak()
    {
        Object.Destroy(plakaS);
        Object.Destroy(plakaT);
        Object.Destroy(savasS);
        Object.Destroy(savasT);
    }

    // ------------------------------------------------------------------ kurulum
    /// <summary>Koyu, yumusak kenarli, ince altin cerceveli levha.</summary>
    static Texture2D PlakaDoku()
    {
        const int w = 96, h = 64;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var c = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float r = 15, dx = Mathf.Max(Mathf.Abs(x + .5f - w / 2f) - (w / 2f - 6 - r), 0), dy = Mathf.Max(Mathf.Abs(y + .5f - h / 2f) - (h / 2f - 6 - r), 0), u = Mathf.Sqrt(dx * dx + dy * dy) - r;
                float ic = Mathf.Clamp01(-u + .5f), cz = Mathf.Clamp01(1.3f - Mathf.Abs(u + 2.2f)), go = Mathf.Clamp01(1 - u / 6) * .45f * (1 - ic);
                var k = Color.Lerp(new Color(.085f, .068f, .055f, .80f), new Color(.82f, .66f, .38f, .85f), cz * .75f);
                k = Color.Lerp(new Color(0, 0, 0, go * go * 1.4f), k, ic);
                c[y * w + x] = k;
            }
        t.SetPixels32(c);
        t.Apply(false, true);
        return t;
    }

    /// <summary>Capraz iki kilic: savas isareti.</summary>
    static Texture2D SavasDoku()
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        var c = new Color32[n * n];
        float Dik(Vector2 p, Vector2 o, Vector2 b) { var q = new Vector2(Mathf.Abs(p.x - o.x), Mathf.Abs(p.y - o.y)) - b; return Mathf.Max(q.x, q.y); }
        float Kilic(Vector2 p, float s)
        {
            float a = .7071f;
            var q = new Vector2((p.x * a + p.y * a * s), (-p.x * a * s + p.y * a));
            float en = .055f * Mathf.Clamp01((.46f - q.y) * 9), f = Mathf.Max(Mathf.Abs(q.x) - en, Mathf.Max(q.y - .46f, -.20f - q.y));
            f = Mathf.Min(f, Dik(q, new Vector2(0, -.22f), new Vector2(.14f, .028f)));
            f = Mathf.Min(f, Dik(q, new Vector2(0, -.32f), new Vector2(.03f, .09f)));
            return Mathf.Min(f, (q - new Vector2(0, -.42f)).magnitude - .045f);
        }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + .5f) / n - .5f, (y + .5f) / n - .5f);
                float f = Mathf.Min(Kilic(p, 1), Kilic(p, -1)) * n, ic = Mathf.Clamp01(-f + .5f), dis = Mathf.Clamp01(-(f - 4.5f) + .5f);
                c[y * n + x] = new Color(ic, ic * .96f, ic * .88f, Mathf.Max(ic, dis * .85f));
            }
        t.SetPixels32(c);
        t.Apply(true, true);
        return t;
    }

    Etiket Yeni(string ad, float plakaAlfa)
    {
        var r = UI.R(kok, ad, Vector2.zero, Vector2.zero, new Vector2(100, 30), new Vector2(.5f, 0));
        var e = new Etiket { r = r, g = r.gameObject.AddComponent<CanvasGroup>() };
        e.g.blocksRaycasts = false;
        e.g.interactable = false;
        e.g.alpha = 0;
        if (plakaAlfa > 0)
        {
            var z = UI.Dolu(r, "plaka");
            e.plaka = z.gameObject.AddComponent<Image>();
            e.plaka.sprite = plakaS;
            e.plaka.type = Image.Type.Sliced;
            e.plaka.pixelsPerUnitMultiplier = 2.2f;
            e.plaka.color = new Color(1, 1, 1, plakaAlfa);
            e.plaka.raycastTarget = false;
        }
        hepsi.Add(e);
        return e;
    }

    static TextMeshProUGUI Yazi(Transform e, string m, float boy, Color c, TextAlignmentOptions h)
    {
        var t = UI.Yazi(e, m, boy, new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 40), h, c, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        UI.Golge(t, .35f);
        return t;
    }

    static Image Arma(Transform e, float x, float b)
    {
        var r = UI.R(e, "arma", new Vector2(0, .5f), new Vector2(x, 0), new Vector2(b, b), new Vector2(0, .5f));
        var i = r.gameObject.AddComponent<Image>();
        i.raycastTarget = false;
        i.preserveAspect = true;
        return i;
    }

    /// <summary>Nesne kapaliyken de dogru yazi genisligi.</summary>
    static float Gen(TextMeshProUGUI t)
    {
        bool ac = t.transform.parent.gameObject.activeSelf;
        if (!ac) t.transform.parent.gameObject.SetActive(true);
        float w = t.preferredWidth;
        if (!ac) t.transform.parent.gameObject.SetActive(false);
        return w;
    }

    static void Yasla(TextMeshProUGUI t, float x, float w)
    {
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0, .5f);
        r.pivot = new Vector2(0, .5f);
        r.anchoredPosition = new Vector2(x, 0);
        r.sizeDelta = new Vector2(w, 40);
        t.alignment = TextAlignmentOptions.Left;
    }

    Etiket YerEtiketi(int i)
    {
        var y = DunyaUret.Yerler[i];
        float b = y.tur == YerTur.Sehir ? 23 : y.tur == YerTur.Kale ? 19.5f : 16, h = b * 1.62f, a = b * 1.62f;
        var e = Yeni("yer " + y.ad, y.tur == YerTur.Koy ? .80f : .95f);
        e.arma = Arma(e.r, 5, a);
        e.ad = Yazi(e.r, y.ad, b, NOTR, TextAlignmentOptions.Left);
        float w = Gen(e.ad);
        Yasla(e.ad, 9 + a, w + 8);
        e.sayi = Yazi(e.r, "", b * .78f, new Color(.80f, .76f, .66f), TextAlignmentOptions.Left);
        Yasla(e.sayi, 9 + a + w + 9, 60);
        e.boy = new Vector2(a + w + 20, h);
        e.yer = d.Konum3(y.p) + Vector3.up * (y.tur == YerTur.Sehir ? 11.5f : y.tur == YerTur.Kale ? 10.5f : 5.2f);
        return e;
    }

    // ------------------------------------------------------------------ her kare
    void Sayi(Etiket e, int n)
    {
        if (e.deger == n) return;
        e.deger = n;
        e.sayi.text = n > 0 ? n.ToString() : "";
    }

    public void Guncelle(float dt)
    {
        var m = d.motor;
        float u = d.kamera.uzak;
        for (int i = 0; i < yer.Count; i++)
        {
            var e = yer[i];
            var y = m.Yer(i);
            bool ust = d.ustYerlesim == i;
            if (e.devlet != y.devlet)
            {
                e.devlet = y.devlet;
                e.arma.sprite = SancakUret.Arma(d.SancakAl(y.devlet, false));
            }
            int du = d.OyuncuyaDusman(y.devlet) ? 1 : y.devlet == SeferMotoru.OYUNCU ? 2 : 0;
            if (e.durum != du) { e.durum = du; e.ad.color = du == 1 ? DUSMAN : du == 2 ? DOST : NOTR; }
            int g = SeferMotoru.Say(y.garnizon);
            if (e.deger != g)
            {
                Sayi(e, g);
                float x = e.ad.rectTransform.anchoredPosition.x + Gen(e.ad);
                e.boy.x = g > 0 ? x + 12 + Gen(e.sayi) + 11 : x + 13;
                e.sayi.enabled = g > 0;
            }
            e.oncelik = (ust ? 100 : 0) + (y.tur == YerTur.Sehir ? 50 : y.tur == YerTur.Kale ? 40 : 24);
            e.hedef = y.tur == YerTur.Koy ? ust ? 1 : Mathf.InverseLerp(330, 250, u) : 1;
            if (u < 40 && !ust) e.hedef *= .80f;
            e.acik = true;
            Yerlestir(e, u, y.tur == YerTur.Koy ? .92f : 1);
        }
        foreach (var e in kesif)
        {
            e.hedef = Mathf.InverseLerp(135, 95, u);
            e.acik = true;
            Yerlestir(e, u, 1);
        }
        Gruplar(u);
        Savaslar(u);
        Gorevler(u);
        Ayikla();
        float kat = tuval.scaleFactor;
        foreach (var e in hepsi)
        {
            float h = e.acik ? e.hedef : 0;
            e.a = Mathf.MoveTowards(e.a, h, dt * 5);
            bool gor = e.a > .01f;
            if (e.r.gameObject.activeSelf != gor) e.r.gameObject.SetActive(gor);
            if (!gor) continue;
            e.g.alpha = e.a;
            // tam piksele oturt: yazi titremesin
            e.r.anchoredPosition = new Vector2(Mathf.Round(e.p.x * kat) / kat, Mathf.Round(e.p.y * kat) / kat);
            e.r.sizeDelta = e.boy;
        }
    }

    void Yerlestir(Etiket e, float u, float olcek)
    {
        var s = d.kam.WorldToScreenPoint(e.yer);
        float k = tuval.scaleFactor;
        e.p = new Vector2(s.x / k, s.y / k);
        if (s.z < 0 || s.x < -200 || s.y < -80 || s.x > d.kam.pixelWidth + 200 || s.y > d.kam.pixelHeight + 80) e.hedef = 0;
        float b = olcek * Mathf.Lerp(1.0f, .90f, Mathf.InverseLerp(60, 380, u));
        if (Mathf.Abs(e.r.localScale.x - b) > .004f) e.r.localScale = Vector3.one * b;
    }

    void Gruplar(float u)
    {
        var l = d.gruplar.liste;
        foreach (var e in grup.Values) e.acik = false;
        for (int i = 0; i < l.Count; i++)
        {
            var v = l[i];
            if (v.gorun < .3f) continue;
            bool oy = v.g.tur == GrupTur.Oyuncu, ust = d.ustGrup == v.g.id, dus = d.OyuncuyaDusman(v.g.devlet), lord = v.g.tur == GrupTur.Lord, gorevli = !oy && d.motor.GorevHedefiMi(v.g);
            if (!grup.TryGetValue(v.g.id, out var e))
            {
                e = havuz.Count > 0 ? havuz.Pop() : GrupEtiketi();
                e.devlet = -2;
                e.deger = -1;
                e.durum = -1;
                grup[v.g.id] = e;
            }
            e.acik = true;
            if (e.devlet != v.g.devlet)
            {
                e.devlet = v.g.devlet;
                e.arma.sprite = SancakUret.Arma(d.SancakAl(v.g.devlet, oy));
            }
            // yakinda ya da imlec altinda ad da gorunur
            bool uzun = ust || (oy || lord || gorevli) && u < 105;
            int du = (dus ? 1 : oy ? 2 : 0) + (uzun ? 4 : 0);
            if (e.durum != du || e.deger != v.asker)
            {
                Sayi(e, v.asker);
                e.durum = du;
                e.sayi.color = dus ? DUSMAN : oy ? DOST : NOTR;
                e.ad.enabled = uzun;
                float x = 26 + Gen(e.sayi) + 6;
                if (uzun)
                {
                    e.ad.text = v.g.ad ?? "";
                    e.ad.color = e.sayi.color;
                    e.ad.rectTransform.anchoredPosition = new Vector2(x, 0);
                    x += Gen(e.ad) + 8;
                }
                e.boy = new Vector2(x + 2, 28);
            }
            e.yer = v.yer + Vector3.up * (3.9f * d.FigurBuyut * 1.05f);
            e.hedef = (oy || ust || gorevli ? 1 : dus ? Mathf.InverseLerp(400, 330, u) : lord ? Mathf.InverseLerp(330, 270, u) : Mathf.InverseLerp(210, 165, u)) * Mathf.Clamp01(v.gorun * 1.6f - .4f);
            e.oncelik = oy ? 90 : ust ? 95 : gorevli ? 60 : dus ? 36 : lord ? 30 : 12;
            Yerlestir(e, u, 1);
        }
        sil.Clear();
        foreach (var k in grup) if (!k.Value.acik && k.Value.a <= .01f) sil.Add(k.Key);
        foreach (int k in sil) { havuz.Push(grup[k]); grup.Remove(k); }
    }

    Etiket GrupEtiketi()
    {
        var e = Yeni("grup", .88f);
        e.arma = Arma(e.r, 4, 22);
        e.sayi = Yazi(e.r, "", 17, NOTR, TextAlignmentOptions.Left);
        Yasla(e.sayi, 27, 60);
        e.ad = Yazi(e.r, "", 15.5f, NOTR, TextAlignmentOptions.Left);
        Yasla(e.ad, 60, 200);
        return e;
    }

    void Savaslar(float u)
    {
        var l = d.motor.d.savaslar;
        while (savas.Count < l.Count)
        {
            var e = Yeni("savas", 0);
            e.arma = Arma(e.r, 0, 44);
            e.arma.sprite = savasS;
            e.boy = new Vector2(44, 44);
            savas.Add(e);
        }
        for (int i = 0; i < savas.Count; i++)
        {
            var e = savas[i];
            e.acik = i < l.Count && d.Gorunur(l[i].konum);
            if (!e.acik) continue;
            e.yer = d.Konum3(l[i].konum) + Vector3.up * 5.6f;
            e.hedef = .85f + .15f * Mathf.Sin(Time.time * 5);
            e.oncelik = 97;
            Yerlestir(e, u, 1 + .06f * Mathf.Sin(Time.time * 5));
        }
    }

    void Gorevler(float u)
    {
        var l = d.motor.d.gorevler;
        int n = 0;
        foreach (var g in l)
        {
            if (g.durum != GorevDurum.Aktif || !g.izlenen) continue;
            var h = d.motor.GorevHedefi(g);
            if (!h.HasValue) continue;
            if (n == gorev.Count)
            {
                var y = Yeni("gorev", .95f);
                y.ad = Yazi(y.r, "", 14.5f, new Color(1, .84f, .42f), TextAlignmentOptions.Center);
                gorev.Add(y);
            }
            var e = gorev[n++];
            e.acik = true;
            if (e.deger != g.id)
            {
                e.deger = g.id;
                e.ad.text = "<size=120%>!</size>  " + g.baslik;
                e.boy = new Vector2(Gen(e.ad) + 26, 27);
            }
            var hg = g.hedefGrup >= 0 ? d.gruplar.Bul(g.hedefGrup) : null;
            float yk = hg != null ? 4.1f * d.FigurBuyut + u * .024f : g.hedefKamp >= 0 ? 6.5f : g.hedefYer >= 0 ? 11.5f + u * .024f : 6.5f;
            e.yer = (hg != null ? hg.yer : d.Konum3(h.Value)) + Vector3.up * yk + Vector3.up * (Mathf.Sin(Time.time * 2.4f) * .25f);
            e.hedef = 1;
            e.oncelik = 80;
            Yerlestir(e, u, 1);
        }
        for (; n < gorev.Count; n++) gorev[n].acik = false;
    }

    /// <summary>Onem sirasina gore yerlestir; ust uste binen onemsizler solar.</summary>
    void Ayikla()
    {
        hepsi.Sort(SIRA);
        for (int i = 0; i < hepsi.Count; i++)
        {
            var e = hepsi[i];
            if (!e.acik || e.hedef < .02f) continue;
            float sx = e.r.localScale.x;
            for (int k = 0; k < i; k++)
            {
                var o = hepsi[k];
                if (!o.acik || o.hedef < .25f) continue;
                float ox = o.r.localScale.x;
                float dx = Mathf.Abs(e.p.x - o.p.x) - (e.boy.x * sx + o.boy.x * ox) * .5f, dy = Mathf.Abs(e.p.y + e.boy.y * sx * .5f - o.p.y - o.boy.y * ox * .5f) - (e.boy.y * sx + o.boy.y * ox) * .5f;
                if (dx < -2 && dy < -3) { e.hedef = 0; break; }
            }
        }
    }
}
