using UnityEngine;
using UnityEngine.UI;

/// <summary>Yilbasi temasi acikken arayuzun olculu suslemesi: cam dali, celenk ve menude kar yagisi. Kapaliyken hicbir sey eklemez.</summary>
public static class ArayuzSus
{
    public static bool Acik => Yilbasi.Acik;

    static Image Koy(Transform e, string sp, Vector2 capa, Vector2 poz, float boy, bool ters = false)
    {
        var r = UI.R(e, sp, capa, poz, new Vector2(boy, boy), new Vector2(.5f, .5f));
        if (ters) r.localScale = new Vector3(-1, 1, 1);
        var i = UI.Resim(r, sp);
        i.preserveAspect = true;
        return i;
    }

    /// <summary>Pencerenin iki ust kosesine dal; icerik alanina tasmaz.</summary>
    public static void Pencere(RectTransform g)
    {
        if (!Acik) return;
        const float b = 138;
        Koy(g, "yb_dal", new Vector2(0, 1), new Vector2(b / 2 - 26, -b / 2 + 26), b);
        Koy(g, "yb_dal", new Vector2(1, 1), new Vector2(-b / 2 + 26, -b / 2 + 26), b, true);
    }

    public static Image Celenk(Transform e, Vector2 capa, Vector2 poz, float boy) => Acik ? Koy(e, "yb_celenk", capa, poz, boy) : null;
    public static Image Dal(Transform e, Vector2 capa, Vector2 poz, float boy, bool ters = false) => Acik ? Koy(e, "yb_dal", capa, poz, boy, ters) : null;
    public static Image Can(Transform e, Vector2 capa, Vector2 poz, float boy) => Acik ? Koy(e, "yb_can", capa, poz, boy) : null;
    public static Image Mum(Transform e, Vector2 capa, Vector2 poz, float boy) => Acik ? Koy(e, "yb_mum", capa, poz, boy) : null;

    /// <summary>Yavas dusen kar taneleri (yazinin arkasinda kalacak bicimde ilk sirada cizilir).</summary>
    public static void Kar(Transform e, int adet = 90)
    {
        if (!Acik) return;
        var r = UI.AltTuval(e, "kar");
        r.SetAsFirstSibling();
        r.gameObject.AddComponent<KarYagisi>().Kur(adet);
    }
}
