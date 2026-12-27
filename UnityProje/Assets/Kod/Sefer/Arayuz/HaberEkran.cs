using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Haber defteri: gecmis olaylar, turune gore suzme, tiklayinca haritada gosterme.</summary>
public class HaberEkran : SeferEkran
{
    int suz;
    static readonly string[] Ad_ = { "Hepsi", "Savaş", "Krallıklar", "Ekonomi", "Görev" };
    public override string Ad => "Haberler";
    protected override Vector2 Boy => new Vector2(1180, 880);

    class Satir : Liste.ISatir { public RectTransform R { get; set; } public Image s, git; public Button b; public TextMeshProUGUI m, t; public int i; }

    static bool Uyar(OlayTur t, int s) => s == 0 || s == 1 && (t == OlayTur.Savas || t == OlayTur.Fetih || t == OlayTur.Kotu) || s == 2 && (t == OlayTur.Krallik || t == OlayTur.Fetih) || s == 3 && t == OlayTur.Ekonomi || s == 4 && t == OlayTur.Gorev;

    protected override void Kur()
    {
        var l = new List<Haber>();
        for (int i = M.D.haberler.Count - 1; i >= 0; i--) if (Uyar(M.D.haberler[i].tur, suz)) l.Add(M.D.haberler[i]);
        l.Sort((a, b) => b.saat.CompareTo(a.saat));
        UI.Sekmeler(ic, Ad_, null, suz, 6, 0, 170, 48, i => { suz = i; Yenile(); });
        var p_ = UI.P(ic, 0, 46, W, H - 46);
        var li = Liste.Kur(p_.transform, 14, 16, W - 24, H - 46 - 32, 60, (e, w, h) =>
        {
            var z = Parca.Kart(e, w, h);
            var s = new Satir { R = z.rectTransform };
            s.b = UI.Tikla(z, () => A.Odakla(l[s.i].konum), "kart_uzer");
            s.s = UI.Simge(s.R, "olay_0", 16, 14, 32);
            s.m = UI.Y(s.R, "", 20, 64, 0, w - 300, h - 2, TextAlignmentOptions.Left);
            s.t = UI.Y(s.R, "", 17, w - 228, 0, 164, h - 2, TextAlignmentOptions.Right, UI.Soluk);
            s.git = UI.Simge(s.R, "ik_odak", w - 48, 17, 26, UI.Soluk);
            return s;
        }, (r, i) =>
        {
            var s = (Satir)r;
            s.i = i;
            var q = l[i];
            s.s.sprite = UI.S("olay_" + (int)q.tur);
            s.s.color = Parca.OlayRenk[(int)q.tur];
            s.m.text = q.metin;
            s.t.text = $"{(int)(q.saat / 24) + 1}. gün, {Parca.Saat((float)(q.saat % 24))}";
            s.git.enabled = q.konumVar;
            s.b.interactable = q.konumVar;
        });
        li.Goster(l.Count, "Bu konuda haber yok.");
    }
}
