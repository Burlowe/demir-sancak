using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Demir kusakli mese pencere: baslik levhasi, mum muhurlu kapatma dugmesi ve icerik alani.</summary>
public class Pencere
{
    public GameObject kok;
    public RectTransform govde, ic;
    public TMPro.TextMeshProUGUI baslik;
    public float W, H;
    Acilis acilis;
    bool kapandi;

    /// <summary>Ekranin ortasinda pencere acar. kapat null ise kapatma dugmesi olmaz (karar verilmesi gereken anlar).</summary>
    public static Pencere Ac(Transform e, string ad, float w, float h, Action kapat, float karart = .62f, bool sus = true)
    {
        var p = new Pencere { W = w - 80, H = h - 112 };
        var k = UI.Dolu(e, "pencere " + ad);
        p.kok = k.gameObject;
        UI.Resim(k, null, new Color(.012f, .008f, .005f, karart), false, true);
        var g = p.govde = UI.R(k, "govde", new Vector2(.5f, .5f), Vector2.zero, new Vector2(w, h));
        UI.Resim(UI.Dolu(g, "golge", -36, -44, -36, -30), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(g, "mese", 3, 3, 3, 3), "doku_mese", null, true);
        UI.Resim(UI.Dolu(g, "cerceve"), "cerceve_pencere", null, true).fillCenter = false;
        p.ic = UI.Dolu(g, "ic", 40, 40, 40, 72);
        if (!string.IsNullOrEmpty(ad))
        {
            float lw = Mathf.Clamp(ad.Length * 19 + 190, 360, w - 220);
            var l = UI.R(g, "levha", new Vector2(.5f, 1), new Vector2(0, 26), new Vector2(lw, 60));
            UI.Resim(l, "levha", null, true);
            p.baslik = UI.Y(l, UI.Buyuk(ad), 27, 44, 2, lw - 88, 52, TMPro.TextAlignmentOptions.Center, UI.Altin, true);
            p.baslik.characterSpacing = 3;
        }
        if (sus) ArayuzSus.Pencere(g);
        if (kapat != null) MuhurKapat(g, kapat);
        p.acilis = Acilis.Ekle(p.kok, g);
        return p;
    }

    static void MuhurKapat(RectTransform g, Action kapat)
    {
        var m = UI.R(g, "dugme kapat", Vector2.one, new Vector2(4, 4), new Vector2(58, 58), new Vector2(.5f, .5f));
        m.anchoredPosition = new Vector2(-16, -16);
        var i = UI.Resim(m, "muhur", null, false, true);
        var b = m.gameObject.AddComponent<Button>();
        b.targetGraphic = i;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState { highlightedSprite = UI.S("muhur_uzer"), pressedSprite = UI.S("muhur") };
        m.gameObject.AddComponent<UstuneGel>();
        b.onClick.AddListener(() => { Ses.Cal2("muhur", .5f); kapat(); });
        IpucuBag.Bagla(m.gameObject, () => "Kapat  " + UI.B("Esc", UI.Altin));
    }

    /// <summary>Kapanis canlandirmasiyla yok eder.</summary>
    public void Kapat()
    {
        if (kapandi || !kok) return;
        kapandi = true;
        var o = kok;
        acilis.Kapat(() => { if (o) UnityEngine.Object.Destroy(o); });
    }
}
