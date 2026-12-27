using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Kodla kurulan arayuzun temeli: renkler, yazi tipi, tuval ve temel parcalar. Olculer 1920x1080 biriminde; resimler birim basina 2 piksel.</summary>
public static partial class UI
{
    // ---------------------------------------------------------------- renkler
    public static readonly Color Altin = Renk("EDC26B"), Krem = Renk("EFE3C8"), Soluk = Renk("B8A888"), Koyu = Renk("33241A"), Yesil = Renk("94C46E"), Kirmizi = Renk("E4684C"), Mavi = Renk("8DB6EA");
    /// <summary>Parsomen uzerinde kullanilan murekkep tonlari.</summary>
    public static readonly Color Murekkep = Renk("2B1C10"), MurekkepSoluk = Renk("6A4E31"), MurekkepKirmizi = Renk("8A2318"), MurekkepYesil = Renk("3B5A22");
    /// <summary>Esya kalitesi: eski, siradan, saglam, usta isi, efsane.</summary>
    public static readonly Color[] Kalite = { Renk("A79C8B"), Renk("EFE3C8"), Renk("8FD070"), Renk("7DB4F2"), Renk("FFBE55") };
    public static readonly CultureInfo Tr = new CultureInfo("tr-TR");
    public const float DilimK = 2;

    public static Color Renk2(string h) => Renk(h);
    static Color Renk(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    /// <summary>Zengin yazi: metni renklendirir.</summary>
    public static string B(string m, Color c) => $"<color={Hex(c)}>{m}</color>";
    public static string Buyuk(string m) => m.ToUpper(Tr);
    /// <summary>12.345 bicimi.</summary>
    public static string Sayi(float v) => Mathf.RoundToInt(v).ToString("N0", Tr);
    public static string Isaretli(float v) => (v >= 0 ? "+" : "−") + Sayi(Mathf.Abs(v));

    // ---------------------------------------------------------------- yazi tipi
    static TMP_FontAsset yazi, kalin;
    static readonly Material[] golgeMat = new Material[2];
    const string Harfler = "ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZabcçdefgğhıijklmnoöpqrsştuüvwxyzâîûÂÎÛ0123456789 .,:;!?'\"()[]{}<>%+-−–—×=/\\&*#@°·•…‘’“”«»‹›≈½";

    public static TMP_FontAsset Font(bool k)
    {
        if (!yazi) FontKur();
        return k ? kalin : yazi;
    }

    static void FontKur()
    {
        foreach (var a in new[] { "Palatino Linotype", "Constantia", "Georgia", "Cambria", "Times New Roman" })
        {
            try
            {
                yazi = TMP_FontAsset.CreateFontAsset(a, "Regular", 72);
                if (!yazi) continue;
                kalin = TMP_FontAsset.CreateFontAsset(a, "Bold", 80);
                break;
            }
            catch (Exception) { }
        }
        if (!yazi) yazi = TMP_Settings.defaultFontAsset;
        if (!kalin) kalin = yazi;
        // eksik harf kalmasin: ikinci yazi tipi yedek
        TMP_FontAsset yedek = null;
        try { yedek = TMP_FontAsset.CreateFontAsset("Segoe UI", "Regular", 64); } catch (Exception) { }
        foreach (var f in new[] { yazi, kalin })
        {
            if (yedek && f != TMP_Settings.defaultFontAsset) f.fallbackFontAssetTable = new List<TMP_FontAsset> { yedek };
            f.TryAddCharacters(Harfler, out string eksik);
            if (!string.IsNullOrEmpty(eksik)) Debug.Log("Yazi tipinde eksik, yedekten: " + eksik);
        }
    }

    /// <summary>Koyu golgeli ortak malzeme (yazi basina ayri malzeme cizimleri boler, o yuzden paylasilir).</summary>
    static Material GolgeMat(bool k)
    {
        int i = k ? 1 : 0;
        if (golgeMat[i]) return golgeMat[i];
        var m = new Material(Font(k).material);
        if (Varliklar.I.yaziMat) m.shader = Varliklar.I.yaziMat.shader;
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0, 0, 0, .92f));
        m.SetFloat("_UnderlayOffsetX", .32f);
        m.SetFloat("_UnderlayOffsetY", -.32f);
        m.SetFloat("_UnderlayDilate", .28f);
        m.SetFloat("_UnderlaySoftness", .48f);
        return golgeMat[i] = m;
    }

    public static void Golge(TextMeshProUGUI t, float g = .55f)
    {
        t.extraPadding = true;
        t.fontSharedMaterial = GolgeMat(t.font == kalin);
    }

    // ---------------------------------------------------------------- tuval ve kutular
    public static Sprite S(string ad) => string.IsNullOrEmpty(ad) ? null : Varliklar.I.S(ad);
    public static bool Var(string ad) => S(ad) != null;

    public static Canvas Tuval(string ad, int sira)
    {
        var g = new GameObject(ad);
        g.layer = 5;
        var c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = sira;
        c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
        var s = g.AddComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // tuval hicbir oranda 1920x1080'den kucuk olmaz
        // olcek bir sonraki kareyi beklemeden uygulansin
        s.enabled = false;
        s.enabled = true;
        g.AddComponent<GraphicRaycaster>();
        if (!EventSystem.current)
        {
            var e = new GameObject("EventSystem");
            e.AddComponent<EventSystem>().sendNavigationEvents = false;
            e.AddComponent<InputSystemUIInputModule>();
        }
        return c;
    }

    /// <summary>Tuvalin birim olarak boyu. Yeni acilan tuvalin rect'i ilk karede henuz olceklenmemistir; yerlesim hesabi bunu kullanir.</summary>
    public static Vector2 TuvalBoy => new Vector2(Screen.width, Screen.height) / Olcek;
    /// <summary>Bir arayuz biriminin kac piksel ettigi (4K'da 2).</summary>
    public static float Olcek => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);

    /// <summary>Kendi basina yeniden cizilen alt tuval: sik degisen parcalar digerlerini bozmaz.</summary>
    public static RectTransform AltTuval(Transform e, string ad, bool tiklanir = false)
    {
        var r = Dolu(e, ad);
        r.gameObject.AddComponent<Canvas>();
        if (tiklanir) r.gameObject.AddComponent<GraphicRaycaster>();
        return r;
    }

    public static RectTransform R(Transform e, string ad, Vector2 capa, Vector2 poz, Vector2 boy, Vector2? pivot = null)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = 5 };
        var r = (RectTransform)g.transform;
        r.SetParent(e, false);
        r.anchorMin = r.anchorMax = capa;
        r.pivot = pivot ?? capa;
        r.anchoredPosition = poz;
        r.sizeDelta = boy;
        return r;
    }

    /// <summary>Sol ust koseden olculen kutu (x saga, y asagi).</summary>
    public static RectTransform K(Transform e, string ad, float x, float y, float w, float h) => R(e, ad, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

    public static RectTransform Dolu(Transform e, string ad, float sol = 0, float alt = 0, float sag = 0, float ust = 0)
    {
        var r = R(e, ad, Vector2.zero, Vector2.zero, Vector2.zero);
        r.pivot = new Vector2(.5f, .5f);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(sol, alt);
        r.offsetMax = new Vector2(-sag, -ust);
        return r;
    }

    // ---------------------------------------------------------------- resim ve panel
    public static Image Resim(RectTransform r, string sp, Color? c = null, bool dilim = false, bool tikla = false)
    {
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = S(sp);
        i.color = c ?? Color.white;
        if (dilim) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = DilimK; }
        i.raycastTarget = tikla;
        return i;
    }

    public static Image Panel(Transform e, string ad, Vector2 capa, Vector2 poz, Vector2 boy, bool acik = false, float a = 1)
        => Resim(R(e, ad, capa, poz, boy), acik ? "panel_acik" : "panel", new Color(1, 1, 1, a), true, true);

    /// <summary>Sol ust koseden olculen dilimli panel.</summary>
    public static Image P(Transform e, float x, float y, float w, float h, string sp = "panel", bool tikla = false) => Resim(K(e, sp, x, y, w, h), sp, null, true, tikla);

    /// <summary>Kare simge; oran korunur.</summary>
    public static Image Simge(Transform e, string sp, float x, float y, float boy, Color? c = null)
    {
        var i = Resim(K(e, sp ?? "simge", x, y, boy, boy), sp, c);
        i.preserveAspect = true;
        i.enabled = i.sprite;
        return i;
    }

    /// <summary>Doseme dokulu zemin (mese, parsomen, demir).</summary>
    public static DokuZemin Doku(RectTransform r, string ad, Color? c = null, bool tikla = false)
    {
        var d = r.gameObject.AddComponent<DokuZemin>();
        d.texture = S(ad) ? S(ad).texture : null;
        d.color = c ?? Color.white;
        d.raycastTarget = tikla;
        return d;
    }

    /// <summary>Parsomen yaprak: belge niteligindeki metinlerin zemini. Icerik icin bos kutu dondurur.</summary>
    public static RectTransform Yaprak(Transform e, float x, float y, float w, float h, bool tikla = false)
    {
        var r = K(e, "yaprak", x, y, w, h);
        Doku(Dolu(r, "doku"), "doku_parsomen", null, tikla);
        Resim(Dolu(r, "kenar"), "cerceve_parsomen", null, true).fillCenter = false;
        return r;
    }

    // ---------------------------------------------------------------- yazi
    public static TextMeshProUGUI Yazi(Transform e, string m, float boy, Vector2 capa, Vector2 poz, Vector2 alan, TextAlignmentOptions h = TextAlignmentOptions.Left, Color? c = null, bool k = false)
    {
        var r = R(e, "yazi", capa, poz, alan);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font(k);
        t.fontSize = boy;
        t.alignment = h;
        t.color = c ?? Krem;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.text = m;
        return t;
    }

    /// <summary>Sol ust olculu yazi. Kutuya sigmazsa kendiliginden kuculur (en az %72); tek satirlik kutuda alta gecmez.</summary>
    public static TextMeshProUGUI Y(Transform e, string m, float boy, float x, float y, float w, float h, TextAlignmentOptions hiza = TextAlignmentOptions.Left, Color? c = null, bool k = false)
    {
        bool cok = h > boy * 1.95f;
        var t = Yazi(e, "", boy, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h), cok ? hiza : Ortala(hiza), c, k);
        Sigdir(t, cok);
        t.text = m;
        return t;
    }

    /// <summary>Tek satirda buyuk harf yuksekligine gore dikey ortalama: yazi simge ve dugmeyle ayni hizada durur.</summary>
    static TextAlignmentOptions Ortala(TextAlignmentOptions h) => h == TextAlignmentOptions.Left ? TextAlignmentOptions.CaplineLeft : h == TextAlignmentOptions.Center ? TextAlignmentOptions.Capline : h == TextAlignmentOptions.Right ? TextAlignmentOptions.CaplineRight : h;

    public static void Sigdir(TextMeshProUGUI t, bool cokSatir)
    {
        t.enableAutoSizing = true;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = Mathf.Max(12, t.fontSize * .72f);
        t.textWrappingMode = cokSatir ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
    }

    /// <summary>Yalniz degisen metni yazar (tuvali gereksiz yere bozmaz).</summary>
    public static void Yaz(TextMeshProUGUI t, string m) { if (t && t.text != m) t.text = m; }

    /// <summary>Bolum basligi: altin yazi, altinda ince cizgi.</summary>
    public static TextMeshProUGUI Baslik(Transform e, string m, float x, float y, float w, float boy = 24, bool parsomen = false)
    {
        var t = Y(e, m, boy, x, y, w, boy * 1.35f, TextAlignmentOptions.Left, parsomen ? MurekkepKirmizi : Altin, true);
        Resim(K(e, "cizgi", x, y + boy * 1.42f, w, 1.5f), null, parsomen ? new Color(.42f, .30f, .17f, .75f) : new Color(.72f, .56f, .30f, .55f));
        return t;
    }

    /// <summary>Dugme kumesinin arasindaki bosluklar da tiklamayi yakalasin: yanlis tik haritaya yuruyus emri olarak gecmesin.</summary>
    public static void Engel(RectTransform r, float pay = 6)
    {
        var i = Resim(Dolu(r, "engel", -pay, -pay, -pay, -pay), null, new Color(0, 0, 0, 0), false, true);
        i.transform.SetAsFirstSibling();
    }

    /// <summary>Yukaridan asagi (ters: asagidan yukari) koyulasan gecis.</summary>
    public static Image Gecis(RectTransform r, Color c, bool ters = false)
    {
        r.pivot = new Vector2(.5f, .5f);
        r.localScale = new Vector3(1, ters ? 1 : -1, 1);
        return Resim(r, "gecis_dik", c);
    }

    public static Image Ayrac(Transform e, float x, float y, float w) => Resim(K(e, "ayrac", x, y, w, 20), "ayrac", null, true);

    // ---------------------------------------------------------------- cubuk
    public static Image Cubuk(Transform e, Vector2 capa, Vector2 poz, Vector2 boy, Color c, out RectTransform kok)
    {
        kok = R(e, "cubuk", capa, poz, boy);
        Resim(kok, "cubuk_zemin", null, true);
        var alan = Dolu(kok, "alan", 2.5f, 2.5f, 2.5f, 2.5f);
        var d = Dolu(alan, "d");
        d.pivot = new Vector2(0, .5f);
        return Resim(d, "cubuk_dolu", c);
    }

    public static Image Cubuk(Transform e, float x, float y, float w, float h, Color c, float oran)
    {
        var i = Cubuk(e, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h), c, out _);
        Doldur(i, oran);
        return i;
    }

    public static void Doldur(Image i, float o)
    {
        var r = (RectTransform)i.transform;
        float v = Mathf.Clamp01(o);
        if (Mathf.Abs(r.anchorMax.x - v) < .0015f && i.enabled == v > .001f) return;
        i.enabled = v > .001f;
        r.anchorMax = new Vector2(v, 1);
        r.offsetMax = Vector2.zero;
    }

    public static void KartSec(Image i, bool s) { var y = S(s ? "panel_secili" : "panel"); if (i.sprite != y) i.sprite = y; }

    /// <summary>Cocuklari siler. Ayni karede cizilmesinler diye once kapatir.</summary>
    public static void Temizle(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var g = t.GetChild(i).gameObject;
            g.SetActive(false);
            g.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(g);
        }
    }

    /// <summary>Bir metin kutusuna yazilirken kisayollar calismasin.</summary>
    public static bool Yaziliyor
    {
        get
        {
            var e = EventSystem.current;
            var g = e ? e.currentSelectedGameObject : null;
            return g && g.TryGetComponent<TMP_InputField>(out var f) && f.isFocused;
        }
    }
}
