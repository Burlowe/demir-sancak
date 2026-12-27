using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Haritanin solunda beliren parsomen bildirimler; konumu olana tiklayinca kamera oraya gider.</summary>
public class BildirimPaneli
{
    class Serit { public RectTransform r; public CanvasGroup g; public float t, y, boy; public TextMeshProUGUI yazi; public Image simge; public Olay o; }

    const int AZAMI = 6;
    const float BOY = 58, EN = 470;
    readonly RectTransform kok;
    readonly SeferArayuz a;
    readonly List<Serit> acik = new List<Serit>(), bos = new List<Serit>();

    public BildirimPaneli(RectTransform e, SeferArayuz a)
    {
        this.a = a;
        kok = UI.R(e, "bildirimler", new Vector2(0, 1), new Vector2(12, -84), new Vector2(EN, 420));
    }

    Serit Al()
    {
        if (bos.Count > 0) { var b = bos[bos.Count - 1]; bos.RemoveAt(bos.Count - 1); b.r.gameObject.SetActive(true); return b; }
        var r = UI.K(kok, "bildirim", 0, 0, EN, BOY);
        var i = UI.Resim(r, "bildirim", null, true, true);
        var s = new Serit { r = r, g = r.gameObject.AddComponent<CanvasGroup>() };
        s.simge = UI.Simge(r, "olay_0", 18, 13, 28, UI.MurekkepKirmizi);
        s.yazi = UI.Y(r, "", 19, 56, 5, EN - 112, BOY - 14, TextAlignmentOptions.Left, UI.Murekkep);
        UI.Sigdir(s.yazi, true);
        s.yazi.alignment = TextAlignmentOptions.Left;
        s.yazi.fontSizeMin = 15;
        UI.Tikla(i, () => { if (s.o?.konum != null) a.Odakla(s.o.konum.Value); s.t = Mathf.Min(s.t, .12f); });
        return s;
    }

    public void Ekle(Olay o)
    {
        while (acik.Count >= AZAMI) Birak(0);
        var s = Al();
        s.o = o;
        s.t = o.tur == OlayTur.Savas || o.tur == OlayTur.Fetih || o.tur == OlayTur.Krallik ? 9 : 6.5f;
        s.yazi.text = o.metin;
        // iki satirlik haberde serit uzar
        s.boy = s.yazi.GetPreferredValues(o.metin, EN - 112, 0).y > 32 ? BOY + 22 : BOY;
        s.r.sizeDelta = new Vector2(EN, s.boy);
        s.yazi.rectTransform.sizeDelta = new Vector2(EN - 112, s.boy - 12);
        s.simge.rectTransform.anchoredPosition = new Vector2(18, -(s.boy - 30) / 2);
        bool kotu = o.tur == OlayTur.Kotu || o.tur == OlayTur.Savas;
        s.simge.sprite = UI.S("olay_" + (int)o.tur);
        s.simge.color = kotu ? UI.MurekkepKirmizi : o.tur == OlayTur.Iyi ? UI.MurekkepYesil : UI.MurekkepSoluk;
        s.y = 0;
        foreach (var q in acik) s.y += q.boy + 2;
        s.r.anchoredPosition = new Vector2(-60, -s.y);
        s.g.alpha = 0;
        acik.Add(s);
    }

    void Birak(int i)
    {
        var s = acik[i];
        acik.RemoveAt(i);
        s.r.gameObject.SetActive(false);
        s.o = null;
        bos.Add(s);
    }

    public void Adim(float dt)
    {
        for (int i = acik.Count - 1; i >= 0; i--) { acik[i].t -= dt; if (acik[i].t <= 0) Birak(i); }
        float yer = 0;
        for (int i = 0; i < acik.Count; i++)
        {
            var s = acik[i];
            s.y = Mathf.Lerp(s.y, yer, Mathf.Min(1, dt * 10));
            yer += s.boy + 2;
            float al = Mathf.Clamp01(s.t * 2.5f);
            s.g.alpha = Mathf.MoveTowards(s.g.alpha, al, dt * 5);
            s.r.anchoredPosition = new Vector2(Mathf.Lerp(-60, 0, Mathf.SmoothStep(0, 1, s.g.alpha)), -s.y);
        }
    }
}
