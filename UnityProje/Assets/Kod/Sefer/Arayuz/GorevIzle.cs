using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Haritanin saginda izlenen gorevler: baslik, kalan sure ve hedefe odaklanma.</summary>
public class GorevIzle
{
    const int AZAMI = 4;
    readonly RectTransform r;
    readonly SeferArayuz a;
    string son = "";
    static MotorKapi M => MotorKapi.M;

    public GorevIzle(RectTransform e, SeferArayuz a)
    {
        this.a = a;
        r = UI.R(e, "gorevler", Vector2.one, new Vector2(-14, -140), new Vector2(330, 400));
    }

    public void Tazele()
    {
        var s = new StringBuilder();
        int n = 0;
        foreach (var g in M.D.gorevler)
            if (g.durum == GorevDurum.Aktif && g.izlenen && n++ < AZAMI) s.Append(g.id).Append(':').Append(Parca.Sure(g.biter - M.D.saat)).Append((int)(g.ilerleme * 100)).Append(';');
        string y_ = s.ToString();
        if (y_ == son) return;
        son = y_;
        UI.Temizle(r);
        float y = 0;
        n = 0;
        foreach (var g in M.D.gorevler)
        {
            if (g.durum != GorevDurum.Aktif || !g.izlenen || n++ >= AZAMI) continue;
            var q = g;
            var k = UI.P(r, 0, y, 330, 64, "kart", true);
            k.color = new Color(1, 1, 1, .97f);
            UI.Tikla(k, () => { var p = M.GorevHedefi(q); if (p != null) a.Odakla(p.Value); else a.Mesaj("Bu görevin haritada belli bir hedefi yok."); }, "kart_uzer");
            UI.Simge(k.transform, "gorev_" + (int)g.tur, 12, 14, 36, UI.Altin);
            UI.Y(k.transform, g.baslik, 19.5f, 58, 6, 262, 27, TextAlignmentOptions.Left, UI.Krem, true);
            double kal = g.biter - M.D.saat;
            UI.Y(k.transform, "Kalan: " + Parca.Sure(kal), 16.5f, 58, 33, 150, 22, TextAlignmentOptions.Left, kal < 24 ? UI.Kirmizi : UI.Soluk);
            UI.Cubuk(k.transform, 214, 40, 102, 11, UI.Altin, g.ilerleme);
            y += 70;
        }
        if (y > 0) UI.Engel(UI.K(r, "aralik", 0, 0, 330, y - 6), 3);
        if (y > 0) r.Find("aralik").SetAsFirstSibling();
    }
}
