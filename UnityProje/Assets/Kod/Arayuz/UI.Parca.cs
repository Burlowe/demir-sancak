using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum DTur { Normal, Ana, Liste, AnaListe }

/// <summary>Etkilesimli parcalar: dugme, sekme, surgu, onay kutusu, sayi adimlayici, dondurmeli secici, metin kutusu.</summary>
public static partial class UI
{
    // ---------------------------------------------------------------- dugme
    public static Button Dugme(Transform e, string m, Vector2 capa, Vector2 poz, Vector2 boy, Action tik, float yb = 24, Color? yc = null)
        => DugmeKur(R(e, "dugme " + m, capa, poz, boy), m, tik, DTur.Normal, yb, null, yc);

    /// <summary>Sol ust olculu dugme. Simge verilirse yazinin soluna gelir (birlikte ortalanir; Liste turunde sola yaslanir); yazi bossa simge ortalanir.</summary>
    public static Button D(Transform e, string m, float x, float y, float w, float h, Action tik, DTur tur = DTur.Normal, float yb = 0, string simge = null)
        => DugmeKur(K(e, "dugme " + (m == "" ? simge : m), x, y, w, h), m, tik, tur, yb > 0 ? yb : Mathf.Min(24, h * .44f), simge, null);

    static Button DugmeKur(RectTransform r, string m, Action tik, DTur tur, float yb, string simge, Color? yc)
    {
        bool ana = tur == DTur.Ana || tur == DTur.AnaListe, liste = tur == DTur.Liste || tur == DTur.AnaListe;
        string on = ana ? "dugme_ana" : "dugme";
        var i = Resim(r, on, null, true, true);
        var b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = i;
        b.transition = Selectable.Transition.SpriteSwap;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.spriteState = new SpriteState { highlightedSprite = S(on + "_uzer"), pressedSprite = S(on + "_bas"), selectedSprite = null, disabledSprite = S("dugme_pasif") };
        float w = r.sizeDelta.x, h = r.sizeDelta.y;
        var renk = yc ?? (ana ? Renk("FFF0CF") : Krem);
        bool sv = simge != null && Var(simge);
        if (m == "")
        {
            if (sv) { float sb = Mathf.Min(w, h) * .56f; Simge(r, simge, (w - sb) / 2, (h - sb) / 2 - 1, sb, simge == "altin" ? Color.white : renk).name = "simge"; }
        }
        else
        {
            float sb = sv ? Mathf.Min(h * .54f, 34) : 0, bos = sv ? 10 : 0, pay = 14;
            var t = Y(r, m, yb, pay, 0, w - pay * 2, h - 2, sv ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, renk, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (sv)
            {
                float en = Mathf.Min(t.GetPreferredValues(m, 9999, 0).x + 4, w - pay * 2 - sb - bos);
                float x = liste ? 22 : (w - sb - bos - en) / 2;
                Simge(r, simge, x, (h - sb) / 2 - 1, sb, simge == "altin" ? Color.white : Altin).name = "simge";
                t.rectTransform.anchoredPosition = new Vector2(x + sb + bos + (liste ? 6 : 0), 0);
                t.rectTransform.sizeDelta = new Vector2(liste ? w - x - sb - bos - 20 : en, h - 2);
            }
        }
        r.gameObject.AddComponent<UstuneGel>();
        b.onClick.AddListener(() => { Ses.Cal2("tik", .6f); tik?.Invoke(); });
        return b;
    }

    /// <summary>Resmin kendisini tiklanir yapar (kart, satir, yuva). uzer: ustune gelince gorunecek resim adi.</summary>
    public static Button Tikla(Image i, Action tik, string uzer = null, string ses = "tik")
    {
        i.raycastTarget = true;
        var b = i.gameObject.AddComponent<Button>();
        b.targetGraphic = i;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.transition = uzer != null ? Selectable.Transition.SpriteSwap : Selectable.Transition.None;
        if (uzer != null) b.spriteState = new SpriteState { highlightedSprite = S(uzer), pressedSprite = S(uzer) };
        var u = i.gameObject.AddComponent<UstuneGel>();
        u.buyu = false;
        b.onClick.AddListener(() => { if (ses != null) Ses.Cal2(ses, .6f); tik?.Invoke(); });
        return b;
    }

    public static void Secili(Button b, bool s)
    {
        ((Image)b.targetGraphic).sprite = S(s ? "dugme_secili" : "dugme");
        b.spriteState = new SpriteState { highlightedSprite = S(s ? "dugme_secili" : "dugme_uzer"), pressedSprite = S(s ? "dugme_secili" : "dugme_bas"), disabledSprite = S("dugme_pasif") };
        foreach (var t in b.GetComponentsInChildren<TextMeshProUGUI>(true)) t.color = s ? Renk("FFF6DE") : Krem;
    }

    /// <summary>Dugmeyi kapatir ve nedenini ipucu olarak gosterir (neden null: aciktir).</summary>
    public static Button Kosul(Button b, string neden)
    {
        bool acik = neden == null;
        b.interactable = acik;
        foreach (Transform c in b.transform)
        {
            var g = c.GetComponent<Graphic>();
            if (g) { var r = g.color; r.a = acik ? 1 : .42f; g.color = r; }
        }
        if (!acik && neden != "") IpucuBag.Bagla(b.gameObject, () => B(neden, Kirmizi));
        return b;
    }

    /// <summary>Yan yana secenek dugmeleri.</summary>
    public static Button[] Secenek(Transform e, string[] ad, int secili, float x, float y, float w, float h, float ara, Action<int> f, float yb = 0)
    {
        var l = new Button[ad.Length];
        for (int i = 0; i < ad.Length; i++)
        {
            int q = i;
            l[i] = D(e, ad[i], x + i * (w + ara), y, w, h, () => { for (int k = 0; k < l.Length; k++) Secili(l[k], k == q); f(q); }, DTur.Normal, yb);
            Secili(l[i], i == secili);
        }
        return l;
    }

    // ---------------------------------------------------------------- sekmeler
    public static Button[] Sekmeler(Transform e, string[] ad, string[] simge, int secili, float x, float y, float w, float h, Action<int> f)
    {
        var l = new Button[ad.Length];
        for (int i = 0; i < ad.Length; i++)
        {
            int q = i;
            var im = Resim(K(e, "sekme " + ad[i], x + i * (w + 4), y, w, h), i == secili ? "sekme_secili" : "sekme", null, true, true);
            var b = l[i] = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = S(i == secili ? "sekme_secili" : "sekme_uzer"), pressedSprite = S("sekme_uzer") };
            bool sm = simge != null && Var(simge[i]);
            float sb = h * .50f, yb = Mathf.Min(22, h * .42f);
            var renk = i == secili ? Renk("FFF3D4") : Soluk;
            float yer = 14;
            if (sm)
            {
                Simge(im.transform, simge[i], 14, h * .27f, sb, i == secili ? Renk("FFE9B0") : Renk("A88F62"));
                yer = 18 + sb;
            }
            Y(im.transform, ad[i], yb, yer, 5, w - yer - 12, h - 6, sm ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, renk, true);
            im.gameObject.AddComponent<UstuneGel>().buyu = false;
            b.onClick.AddListener(() => { Ses.Cal2("sayfa", .5f); f(q); });
        }
        return l;
    }

    // ---------------------------------------------------------------- surgu
    public static Slider Surgu(Transform e, Vector2 capa, Vector2 poz, Vector2 boy, float mn, float mx, float d, Action<float> dg, bool tam = false)
    {
        var r = R(e, "surgu", capa, poz, boy);
        Resim(Dolu(r, "dokun"), null, new Color(0, 0, 0, 0), false, true);
        Resim(Dolu(r, "zemin", 0, boy.y / 2 - 7, 0, boy.y / 2 - 7), "cubuk_zemin", null, true, true);
        var da = Dolu(r, "dolu", 3, boy.y / 2 - 4, 3, boy.y / 2 - 4);
        var dr = Dolu(da, "d");
        Resim(dr, "cubuk_dolu", Renk("C8953F"));
        var ka = Dolu(r, "kol", 14, 0, 14, 0);
        var k = R(ka, "k", new Vector2(0, .5f), Vector2.zero, new Vector2(34, 34));
        k.pivot = new Vector2(.5f, .5f);
        var ki = Resim(k, "surgu_kol", null, false, true);
        var s = r.gameObject.AddComponent<Slider>();
        s.fillRect = dr;
        s.handleRect = k;
        s.targetGraphic = ki;
        s.navigation = new Navigation { mode = Navigation.Mode.None };
        s.transition = Selectable.Transition.SpriteSwap;
        s.spriteState = new SpriteState { highlightedSprite = S("surgu_kol_uzer"), pressedSprite = S("surgu_kol_uzer") };
        s.minValue = mn;
        s.maxValue = mx;
        s.wholeNumbers = tam;
        s.SetValueWithoutNotify(d);
        s.onValueChanged.AddListener(v => dg(v));
        // Slider kolu yatayda sabitler: boyu elle veriyoruz
        k.sizeDelta = new Vector2(34, 34 - boy.y);
        return s;
    }

    public static Slider Surgu(Transform e, float x, float y, float w, float mn, float mx, float d, Action<float> dg, bool tam = false)
        => Surgu(e, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, 34), mn, mx, d, dg, tam);

    // ---------------------------------------------------------------- onay kutusu
    public static Button Onay(Transform e, string m, float x, float y, float w, bool d, Action<bool> f, float yb = 21, Color? c = null)
    {
        var r = K(e, "onay " + m, x, y, w, 36);
        var dokun = Resim(r, null, new Color(0, 0, 0, 0), false, true);
        var im = Resim(K(r, "kutu", 0, 1, 34, 34), d ? "onay_dolu" : "onay_bos");
        Y(r, m, yb, 44, 0, w - 44, 36, TextAlignmentOptions.Left, c ?? Krem);
        bool v = d;
        return Tikla(dokun, () => { v = !v; im.sprite = S(v ? "onay_dolu" : "onay_bos"); f(v); });
    }

    // ---------------------------------------------------------------- sayi adimlayici
    public class Adim
    {
        public int deger, enAz, enCok;
        public TextMeshProUGUI yazi;
        public Action<int> degisti;
        public Button eksi, arti, hepsi;

        public void Koy(int v, bool bildir = true)
        {
            v = Mathf.Clamp(v, enAz, Mathf.Max(enAz, enCok));
            deger = v;
            yazi.text = Sayi(v);
            // sinirdaki dugme pasif gorunur
            Ac(eksi, v > enAz);
            Ac(arti, v < enCok);
            Ac(hepsi, v < enCok);
            if (bildir) degisti?.Invoke(v);
        }

        static void Ac(Button b, bool v)
        {
            if (!b || b.interactable == v) return;
            b.interactable = v;
            foreach (var g in b.GetComponentsInChildren<Graphic>()) if (g.gameObject != b.gameObject) g.color = new Color(g.color.r, g.color.g, g.color.b, v ? 1 : .35f);
        }
    }

    /// <summary>[−] 12 [+] [Hepsi]; Shift ile beser, Ctrl ile yirmiser.</summary>
    public static Adim Adimlayici(Transform e, float x, float y, float w, float h, int enAz, int enCok, int d, Action<int> f, bool hepsi = true)
    {
        var a = new Adim { enAz = enAz, enCok = Mathf.Max(enAz, enCok), degisti = f };
        float hw = hepsi ? 74 : 0;
        int Kat()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k == null ? 1 : k.leftCtrlKey.isPressed ? 20 : k.leftShiftKey.isPressed ? 5 : 1;
        }
        a.eksi = D(e, "", x, y, h, h, () => a.Koy(a.deger - Kat()), DTur.Normal, 0, "ik_eksi");
        a.eksi.name = "dugme eksi";
        Resim(K(e, "oyuk", x + h + 4, y + 2, w - h * 2 - 8 - (hepsi ? hw + 6 : 0), h - 4), "oyuk", null, true);
        a.yazi = Y(e, "", h * .5f, x + h + 8, y, w - h * 2 - 16 - (hepsi ? hw + 6 : 0), h - 1, TextAlignmentOptions.Center, Krem, true);
        float sx = x + w - h - (hepsi ? hw + 6 : 0);
        a.arti = D(e, "", sx, y, h, h, () => a.Koy(a.deger + Kat()), DTur.Normal, 0, "ik_arti");
        a.arti.name = "dugme arti";
        if (hepsi) a.hepsi = D(e, "Hepsi", x + w - hw, y, hw, h, () => a.Koy(a.enCok), DTur.Normal, 18);
        a.Koy(d, false);
        return a;
    }

    // ---------------------------------------------------------------- dondurmeli secici
    public static TextMeshProUGUI Secici(Transform e, string ad, string[] deger, int secili, float x, float y, float w, Action<int> f)
    {
        float h = 44;
        Y(e, ad, 20, x, y, w * .30f, h, TextAlignmentOptions.Left, Soluk);
        float bx = x + w * .30f, bw = w * .70f;
        Resim(K(e, "oyuk", bx + h - 4, y + 2, bw - h * 2 + 8, h - 4), "oyuk", null, true);
        var t = Y(e, deger[secili], 21, bx + h + 6, y, bw - h * 2 - 12, h - 1, TextAlignmentOptions.Center, Krem, true);
        int i = secili;
        void Git(int d) { i = (i + d + deger.Length) % deger.Length; t.text = deger[i]; f(i); }
        D(e, "", bx, y, h, h, () => Git(-1), DTur.Normal, 0, "ik_geri").name = "dugme onceki " + ad;
        D(e, "", bx + bw - h, y, h, h, () => Git(1), DTur.Normal, 0, "ik_ileri").name = "dugme sonraki " + ad;
        return t;
    }

    /// <summary>Yuvarlak renk ornekleri; secili olan altin halkali.</summary>
    public static void RenkSec(Transform e, Color[] c, int secili, float x, float y, float boy, float ara, int sutun, Action<int> f)
    {
        var l = new Image[c.Length];
        void Sec(int s) { for (int j = 0; j < l.Length; j++) { l[j].color = j == s ? Altin : new Color(.34f, .27f, .19f); l[j].rectTransform.localScale = Vector3.one * (j == s ? 1.10f : 1); } }
        for (int i = 0; i < c.Length; i++)
        {
            int q = i;
            var k = K(e, "renk " + i, x + i % sutun * (boy + ara), y + i / sutun * (boy + ara), boy, boy);
            var d = Resim(k, "daire", new Color(.05f, .035f, .025f), false, true);
            l[i] = Resim(Dolu(k, "halka", -1, -1, -1, -1), "halka");
            Resim(Dolu(k, "renk", 4.5f, 4.5f, 4.5f, 4.5f), "daire", c[i]);
            Tikla(d, () => { Sec(q); f(q); });
        }
        Sec(secili);
    }

    // ---------------------------------------------------------------- metin kutusu
    public static TMP_InputField MetinKutusu(Transform e, float x, float y, float w, float h, string deger, string bos, int sinir, Action<string> f)
    {
        var r = K(e, "metin", x, y, w, h);
        var z = Resim(r, "oyuk", null, true, true);
        var g = Dolu(r, "alan", 14, 4, 14, 4);
        g.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI T(string ad, string m, Color c)
        {
            var q = Dolu(g, ad);
            var t = q.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font(false);
            t.fontSize = h * .48f;
            t.color = c;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.text = m;
            return t;
        }
        var yer = T("bos", bos, new Color(.72f, .64f, .50f, .55f));
        var yaz = T("yazi", "", Krem);
        r.gameObject.SetActive(false);
        var i = r.gameObject.AddComponent<TMP_InputField>();
        i.targetGraphic = z;
        i.textViewport = g;
        i.textComponent = yaz;
        i.placeholder = yer;
        i.fontAsset = Font(false);
        i.pointSize = h * .48f;
        i.characterLimit = sinir;
        i.caretColor = Altin;
        i.customCaretColor = true;
        i.caretWidth = 2;
        i.selectionColor = new Color(.78f, .55f, .22f, .55f);
        i.navigation = new Navigation { mode = Navigation.Mode.None };
        r.gameObject.SetActive(true);
        i.text = deger;
        i.onValueChanged.AddListener(v => f(v));
        i.onSelect.AddListener(_ => z.color = new Color(1.25f, 1.15f, 1f));
        i.onDeselect.AddListener(_ => z.color = Color.white);
        return i;
    }
}
