using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Sag alttaki parsomen kucuk harita: yerlesimler sahip renginde, oyuncu, gorunen gruplar ve gorev hedefleri. Tiklayinca kamera oraya gider.</summary>
public class MiniHarita
{
    const float W = 300, H = W * DunyaUret.Boy / DunyaUret.En;
    readonly RectTransform r, oyuncu;
    readonly TextMeshProUGUI bolge;
    readonly List<Image> yer = new List<Image>(), grup = new List<Image>(), hedef = new List<Image>();
    static MotorKapi M => MotorKapi.M;

    public MiniHarita(RectTransform e)
    {
        var k = UI.R(e, "minimap", new Vector2(1, 0), new Vector2(-16, 16), new Vector2(W + 14, H + 14));
        UI.Resim(UI.Dolu(k, "golge", -24, -28, -24, -20), "golge", null, true).fillCenter = false;
        r = UI.K(k, "harita", 7, 7, W, H);
        UI.Resim(r, "harita_parsomen", null, false, true);
        r.gameObject.AddComponent<TiklamaAlani>().tik = Git;
        UI.Resim(UI.Dolu(k, "cerceve"), "kalite_0", null, true).fillCenter = false;
        foreach (var y in M.D.yerlesimler)
        {
            float b = y.tur == YerTur.Sehir ? 15 : y.tur == YerTur.Kale ? 12 : 8;
            var i = UI.Resim(Nokta(b), y.tur == YerTur.Koy ? "daire" : null);
            i.rectTransform.localRotation = Quaternion.Euler(0, 0, y.tur == YerTur.Sehir ? 45 : 0);
            var c = UI.Resim(UI.Dolu(i.transform, "k", -1.5f, -1.5f, -1.5f, -1.5f), y.tur == YerTur.Koy ? "daire" : null, new Color(.13f, .08f, .04f));
            c.transform.SetAsFirstSibling();
            var on = UI.Resim(UI.Dolu(i.transform, "renk", 1, 1, 1, 1), y.tur == YerTur.Koy ? "daire" : null);
            yer.Add(on);
            Koy(i.rectTransform, y.konum);
        }
        oyuncu = Nokta(22);
        var oi = UI.Resim(oyuncu, "ok_isaret", UI.Krem);
        UI.Resim(UI.Dolu(oyuncu, "k", -3, -3, -3, -3), "ok_isaret", new Color(.10f, .05f, .02f)).transform.SetAsFirstSibling();
        UI.Resim(UI.Dolu(oyuncu, "o"), "ok_isaret", new Color(.98f, .86f, .52f));
        oi.enabled = false;
        bolge = UI.Y(k, "", 19, 0, -28, W + 14, 26, TextAlignmentOptions.Right, UI.Krem, true);
        UI.Golge(bolge);
    }

    RectTransform Nokta(float b) => UI.R(r, "n", Vector2.zero, Vector2.zero, new Vector2(b, b), new Vector2(.5f, .5f));
    static void Koy(RectTransform n, Vector2 p) => n.anchoredPosition = new Vector2(p.x / DunyaUret.En * W, p.y / DunyaUret.Boy * H);
    void Git(Vector2 o) { if (DunyaGorunum.I) DunyaGorunum.I.Odakla(new Vector2(o.x * DunyaUret.En, o.y * DunyaUret.Boy)); }

    public void Tazele()
    {
        var d = M.D;
        for (int i = 0; i < yer.Count && i < d.yerlesimler.Count; i++) yer[i].color = Parca.DevletRenk(d.yerlesimler[i].devlet);
        int n = 0;
        foreach (var g in d.gruplar)
        {
            if (g.id == 0 || !g.gorunur || g.yerlesim >= 0) continue;
            if (n >= grup.Count) grup.Add(UI.Resim(Nokta(6), "daire"));
            grup[n].gameObject.SetActive(true);
            grup[n].color = M.Dusman(MotorKapi.OYUNCU, g.devlet) ? new Color(.78f, .12f, .08f) : new Color(.16f, .30f, .52f);
            Koy(grup[n++].rectTransform, g.konum);
        }
        for (int i = n; i < grup.Count; i++) grup[i].gameObject.SetActive(false);
        n = 0;
        foreach (var q in d.gorevler)
        {
            if (q.durum != GorevDurum.Aktif || !q.izlenen) continue;
            var p = M.GorevHedefi(q);
            if (p == null) continue;
            if (n >= hedef.Count) hedef.Add(UI.Resim(Nokta(20), "ik_yildiz", new Color(.80f, .16f, .10f)));
            hedef[n].gameObject.SetActive(true);
            Koy(hedef[n++].rectTransform, p.Value);
        }
        for (int i = n; i < hedef.Count; i++) hedef[i].gameObject.SetActive(false);
        oyuncu.SetAsLastSibling();
        UI.Yaz(bolge, Bolge(M.G.konum));
    }

    public void Adim()
    {
        var g = M.G;
        Koy(oyuncu, g.konum);
        oyuncu.localRotation = Quaternion.Euler(0, 0, -g.yon);
    }

    /// <summary>"Demirkapı yakını" gibi en yakin yerlesime gore bolge adi.</summary>
    public static string Bolge(Vector2 p)
    {
        Yerlesim e = null;
        float ed = 1e9f;
        foreach (var y in M.D.yerlesimler) { float q = (y.konum - p).sqrMagnitude; if (q < ed) { ed = q; e = y; } }
        if (e == null) return "";
        return ed < 40 * 40 ? e.ad + " yakını" : DunyaUret.Kuzey(p.x, p.y) > .5f ? "Kuzey karlıkları" : DunyaUret.Bozkirlik(p.x, p.y) > .5f ? "Boran bozkırı" : "Aldermark ovası";
    }
}
