using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gorev defteri: suren ve biten gorevler, ayrinti parsomeni, izleme, haritada gosterme ve birakma.</summary>
public class GorevEkran : SeferEkran
{
    int sec = -1;
    bool biten;
    public override string Ad => "Görevler";
    protected override Vector2 Boy => new Vector2(1440, 880);

    class Satir : Liste.ISatir { public RectTransform R { get; set; } public Image z, s; public TextMeshProUGUI ad, alt, sag; public Image cubuk; public int i; }

    protected override void Kur()
    {
        const float lw = 660;
        var l = new List<GorevT>();
        foreach (var g in M.D.gorevler) if (g.durum == GorevDurum.Aktif != biten) l.Add(g);
        if (!l.Exists(g => g.id == sec)) sec = l.Count > 0 ? l[0].id : -1;
        UI.Sekmeler(ic, new[] { "Süren", "Biten" }, null, biten ? 1 : 0, 6, 0, 200, 48, i => { biten = i == 1; sec = -1; Yenile(); });
        var p_ = UI.P(ic, 0, 46, lw, H - 46);
        var li = Liste.Kur(p_.transform, 14, 16, lw - 24, H - 46 - 32, 84, (e, w, h) =>
        {
            var s = new Satir { z = Parca.Kart(e, w, h) };
            s.R = s.z.rectTransform;
            UI.Tikla(s.z, () => { sec = l[s.i].id; Yenile(); });
            s.s = UI.Simge(s.R, "gorev_0", 16, 18, 46, UI.Altin);
            s.ad = UI.Y(s.R, "", 21, 80, 10, w - 260, 30, TextAlignmentOptions.Left, UI.Krem, true);
            s.alt = UI.Y(s.R, "", 17, 80, 43, w - 260, 26, TextAlignmentOptions.Left, UI.Soluk);
            s.sag = UI.Y(s.R, "", 17.5f, w - 176, 12, 160, 28, TextAlignmentOptions.Right);
            s.cubuk = UI.Cubuk(s.R, w - 176, 50, 160, 12, UI.Altin, 0);
            return s;
        }, (r, i) =>
        {
            var s = (Satir)r;
            s.i = i;
            var g = l[i];
            Parca.Sec(s.z, g.id == sec);
            s.s.sprite = UI.S("gorev_" + (int)g.tur);
            s.ad.text = g.baslik;
            s.alt.text = Parca.GorevAd[(int)g.tur] + (g.veren >= 0 ? $" · {M.D.yerlesimler[g.veren].ad}" : "");
            double kal = g.biter - M.D.saat;
            s.sag.text = g.durum == GorevDurum.Tamam ? UI.B("Tamamlandı", UI.Yesil) : g.durum == GorevDurum.Basarisiz ? UI.B("Başarısız", UI.Kirmizi) : UI.B(Parca.Sure(kal), kal < 24 ? UI.Kirmizi : UI.Soluk);
            s.cubuk.transform.parent.parent.gameObject.SetActive(g.durum == GorevDurum.Aktif);
            UI.Doldur(s.cubuk, g.ilerleme);
        });
        li.Goster(l.Count, biten ? "Henüz tamamlanan görev yok." : "Süren görevin yok. Şehir ve köylerde \"Görevler\" sekmesine bak.");

        // ayrinti
        var q = l.Find(g => g.id == sec);
        float x = lw + 24, wd = W - x;
        if (q == null)
        {
            var b = UI.Yaprak(ic, x, 46, wd, H - 46);
            UI.Y(b, "Soldan bir görev seç.", 21, 40, 60, wd - 80, 40, TextAlignmentOptions.Center, UI.MurekkepSoluk);
            return;
        }
        bool ak = q.durum == GorevDurum.Aktif;
        var k = UI.K(ic, "kart", x, 46, wd, H - 46 - (ak ? 124 : 0));
        YerlesimEkran.GorevKart(k, q, wd, H - 46 - (ak ? 124 : 0));
        if (!ak) return;
        float bw = (wd - 12) / 2;
        var hedef = M.GorevHedefi(q);
        UI.Kosul(UI.D(ic, "Haritada göster", x, H - 112, bw, 50, () => A.Odakla(hedef.Value), DTur.Ana, 20, "ik_odak"), hedef == null ? "Belli bir hedefi yok." : null);
        UI.D(ic, q.izlenen ? "İzlemeyi bırak" : "İzle", x + bw + 12, H - 112, bw, 50, () => { q.izlenen = !q.izlenen; Yenile(); A.Tazele(); }, DTur.Normal, 20, "ik_ara");
        UI.D(ic, "Görevi bırak", x, H - 52, wd, 48, () => Kutu.Onay("Görevi bırak", $"\"{q.baslik}\" bırakılacak. Söz verip dönmek itibarını düşürür.", "Bırak", () => A.Yap(M.GorevBirak(q.id)), "Vazgeç", true), DTur.Normal, 20, "ik_kapat");
    }
}
