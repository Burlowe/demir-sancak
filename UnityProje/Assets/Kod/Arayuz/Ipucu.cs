using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Imleci izleyen tek ipucu karti (yanda karsilastirma karti olabilir). Ekran disina tasmaz.</summary>
public class Ipucu : MonoBehaviour
{
    class Kart { public RectTransform r; public TextMeshProUGUI baslik, alt, metin, dip; public GameObject cizgi; public float w, h; }

    static Ipucu i;
    RectTransform kok;
    CanvasGroup g;
    readonly Kart[] k = new Kart[2];
    object sahip;
    IpucuVeri veri;
    float bekle;
    bool iki;

    static void Kur()
    {
        if (i) return;
        var c = UI.Tuval("IpucuTuval", 400);
        DontDestroyOnLoad(c.gameObject);
        Destroy(c.GetComponent<GraphicRaycaster>());
        i = c.gameObject.AddComponent<Ipucu>();
        i.kok = (RectTransform)c.transform;
        i.g = c.gameObject.AddComponent<CanvasGroup>();
        i.g.blocksRaycasts = false;
        i.g.alpha = 0;
        for (int n = 0; n < 2; n++) i.k[n] = KartKur(i.kok);
    }

    static Kart KartKur(Transform e)
    {
        var r = UI.K(e, "ipucu", 0, 0, 300, 100);
        UI.Resim(UI.Dolu(r, "golge", -22, -26, -22, -18), "golge", new Color(1, 1, 1, .8f), true);
        UI.Resim(UI.Dolu(r, "zemin"), "ipucu", null, true);
        TextMeshProUGUI T(float boy, bool kalin, Color c)
        {
            var t = UI.Yazi(r, "", boy, new Vector2(0, 1), Vector2.zero, new Vector2(100, 30), TextAlignmentOptions.TopLeft, c, kalin);
            t.lineSpacing = 6;
            return t;
        }
        var q = new Kart { r = r, baslik = T(23, true, UI.Altin), alt = T(17.5f, false, UI.Soluk), metin = T(19, false, UI.Krem), dip = T(17.5f, false, UI.Soluk) };
        q.cizgi = UI.Resim(UI.K(r, "cizgi", 18, 0, 10, 1.5f), null, new Color(.72f, .56f, .30f, .6f)).gameObject;
        return q;
    }

    public static void Goster(IpucuVeri v, object sahip)
    {
        if (v == null) { Gizle(sahip); return; }
        Kur();
        bool yeni = i.sahip != sahip;
        i.sahip = sahip;
        i.veri = v;
        if (yeni) i.bekle = .12f;
        i.iki = v.kiyas != null;
        i.Doldur(i.k[0], v);
        if (i.iki) i.Doldur(i.k[1], v.kiyas);
        i.k[1].r.gameObject.SetActive(i.iki);
        i.enabled = true;
        i.Yerlestir();
    }

    public static void Gizle(object sahip)
    {
        if (!i || i.sahip != sahip) return;
        i.sahip = null;
        i.veri = null;
    }

    public static bool Acik => i && i.sahip != null;

    void Doldur(Kart q, IpucuVeri v)
    {
        const float pay = 18, enAz = 120, enCok = 430;
        float w = enAz;
        float G(TextMeshProUGUI t, string m)
        {
            bool var_ = !string.IsNullOrEmpty(m);
            t.gameObject.SetActive(var_);
            if (!var_) return 0;
            t.text = m;
            return Mathf.Min(enCok, t.GetPreferredValues(m, enCok, 0).x + 2);
        }
        w = Mathf.Max(w, G(q.baslik, v.baslik), G(q.alt, v.alt), Mathf.Max(G(q.metin, v.metin), G(q.dip, v.dip)));
        q.baslik.color = v.renk;
        float y = 14;
        void Yer(TextMeshProUGUI t, float ara)
        {
            if (!t.gameObject.activeSelf) return;
            float h = t.GetPreferredValues(t.text, w, 0).y;
            t.rectTransform.anchoredPosition = new Vector2(pay, -y);
            t.rectTransform.sizeDelta = new Vector2(w, h);
            y += h + ara;
        }
        Yer(q.baslik, 1);
        Yer(q.alt, 2);
        bool cz = q.metin.gameObject.activeSelf && q.baslik.gameObject.activeSelf;
        q.cizgi.SetActive(cz);
        if (cz)
        {
            var c = (RectTransform)q.cizgi.transform;
            c.anchoredPosition = new Vector2(pay, -y - 4);
            c.sizeDelta = new Vector2(w, 1.5f);
            y += 12;
        }
        Yer(q.metin, 4);
        if (q.dip.gameObject.activeSelf) y += 4;
        Yer(q.dip, 0);
        q.w = w + pay * 2;
        q.h = y + 12;
        q.r.sizeDelta = new Vector2(q.w, q.h);
    }

    void LateUpdate()
    {
        float hedef = sahip != null && (bekle -= Time.unscaledDeltaTime) <= 0 ? 1 : 0;
        g.alpha = Mathf.MoveTowards(g.alpha, hedef, Time.unscaledDeltaTime * 9);
        if (sahip == null && g.alpha <= 0) { enabled = false; return; }
        if (sahip is Object o && !o) { sahip = null; return; }
        Yerlestir();
    }

    void Yerlestir()
    {
        if (Mouse.current == null) return;
        var b = kok.rect.size;
        Vector2 f = Mouse.current.position.ReadValue();
        float x = f.x / Mathf.Max(1, Screen.width) * b.x + 22, y = (1 - f.y / Mathf.Max(1, Screen.height)) * b.y + 20;
        float tw = k[0].w + (iki ? k[1].w + 8 : 0), th = Mathf.Max(k[0].h, iki ? k[1].h : 0);
        if (x + tw > b.x - 10) x = Mathf.Max(10, x - tw - 40);
        if (y + th > b.y - 10) y = Mathf.Max(10, b.y - th - 10);
        k[0].r.anchoredPosition = new Vector2(x, -y);
        if (iki) k[1].r.anchoredPosition = new Vector2(x + k[0].w + 8, -y);
    }
}
