using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Yerlesim ekrani: gorev teklifleri ve yapilar.</summary>
public partial class YerlesimEkran
{
    void GorevS()
    {
        var l = Y.teklifler;
        if (l.Count == 0)
        {
            var b = UI.P(icerik, 0, 0, 760, 120, "panel", true);
            UI.Y(b.transform, "Şu an kimsenin senden istediği bir iş yok. Birkaç gün sonra yine sor.", 21, 24, 20, 712, 80, TextAlignmentOptions.Center, UI.Soluk);
            return;
        }
        float w = 560, h = 470;
        int sut = Mathf.Max(1, Mathf.FloorToInt((AlanW + 24) / (w + 24)));
        for (int i = 0; i < l.Count && i < sut * 2; i++)
        {
            int q = i;
            var r = UI.K(icerik, "gorev", i % sut * (w + 24), i / sut * (h + 16), w, h);
            GorevKart(r, l[i], w, h);
            UI.D(r, "Görevi üstlen", w / 2 - 140, h - 84, 280, 52, () => A.Yap(M.GorevAl(yer, q), "muhur"), DTur.Ana, 21);
        }
    }

    /// <summary>Parsomen uzerinde gorev metni: tur, aciklama, hedef, sure ve odul.</summary>
    public static void GorevKart(RectTransform r, GorevT g, float w, float h)
    {
        var y = UI.Yaprak(r, 0, 0, w, h, true);
        UI.Simge(y, "gorev_" + (int)g.tur, 40, 36, 54, UI.MurekkepKirmizi);
        UI.Y(y, g.baslik, 25, 110, 32, w - 150, 36, TextAlignmentOptions.Left, UI.MurekkepKirmizi, true);
        UI.Y(y, Parca.GorevAd[(int)g.tur], 18, 110, 68, w - 150, 26, TextAlignmentOptions.Left, UI.MurekkepSoluk);
        UI.Y(y, g.aciklama, 20, 40, 110, w - 80, h - 336, TextAlignmentOptions.TopLeft, UI.Murekkep);
        float yy = h - 216;
        UI.Resim(UI.K(y, "cizgi", 40, yy - 8, w - 80, 1.5f), null, new Color(.42f, .30f, .17f, .6f));
        Parca.Satir(y, "Süre", g.sure > 0 ? Parca.Sure(g.sure) : "Süresiz", 40, yy, w - 80, null, 19, true);
        Parca.Satir(y, "Ödül", $"{UI.Sayi(g.odulAltin)} altın", 40, yy + 30, w - 80, null, 19, true);
        Parca.Satir(y, "Ayrıca", $"{g.odulXp:0} deneyim, {UI.Isaretli(g.odulItibar)} itibar", 40, yy + 60, w - 80, null, 19, true);
    }

    // ---------------------------------------------------------------- yapilar
    void YapiS()
    {
        float w = Mathf.Min(1320, AlanW);
        var p = UI.P(icerik, 0, 0, w, AlanH, "panel", true);
        var t = p.transform;
        UI.Baslik(t, "Yapılar", 24, 14, w - 48);
        UI.Y(t, Y.insaat >= 0 ? $"Ustalar çalışıyor: {Parca.YapiAd[Y.insaat]}, bitmesine {Parca.Sure(Y.insaatBiter - M.D.saat)}" : "Aynı anda tek yapı yükseltilebilir.", 18, w - 724, 18, 700, 28, TextAlignmentOptions.Right, Y.insaat >= 0 ? UI.Altin : UI.Soluk);
        float rh = (AlanH - 78) / 5 - 8;
        int n = 0;
        for (int i = 0; i < 5; i++)
        {
            if (!M.YapiUygun(yer, (Yapi)i)) continue;
            int q = i;
            int v = Y.yapi[i];
            var k = UI.P(t, 20, 64 + n++ * (rh + 8), w - 40, rh, "kart").transform;
            float cy = rh / 2;
            UI.Simge(k, "yapi_" + i, 24, cy - 36, 72, UI.Altin);
            UI.Y(k, Parca.YapiAd[i], 24, 120, cy - 40, 260, 34, TextAlignmentOptions.Left, UI.Krem, true);
            for (int s = 0; s < 3; s++) UI.Resim(UI.K(k, "seviye", 122 + s * 34, cy + 4, 28, 14), "cubuk_dolu", s < v ? UI.Altin : new Color(.26f, .21f, .15f));
            UI.Y(k, v == 0 ? "Yok" : $"{v}. seviye", 17, 232, cy - 4, 140, 28, TextAlignmentOptions.Left, UI.Soluk);
            float ax = 400, aw = w - 40 - ax - 310;
            UI.Y(k, v > 0 ? M.YapiAciklama((Yapi)i, v) : "Henüz kurulmadı.", 18.5f, ax, cy - 42, aw, 40, TextAlignmentOptions.Left, UI.Krem);
            if (v < 3) UI.Y(k, UI.B("Sonraki: ", UI.Altin) + M.YapiAciklama((Yapi)i, v + 1), 17.5f, ax, cy + 2, aw, 40, TextAlignmentOptions.Left, UI.Soluk);
            float bx = w - 40 - 290;
            if (Y.insaat == i)
            {
                float top = Mathf.Max(.1f, M.YapiSure(yer, (Yapi)i));
                UI.Y(k, "Yapım sürüyor", 18, bx, cy - 30, 270, 28, TextAlignmentOptions.Center, UI.Altin);
                UI.Cubuk(k, bx, cy + 2, 270, 16, UI.Altin, 1 - (float)(Y.insaatBiter - M.D.saat) / top);
                continue;
            }
            if (v >= 3) { UI.Y(k, "Tamamlandı", 20, bx, cy - 16, 270, 32, TextAlignmentOptions.Center, UI.Yesil, true); continue; }
            int f = M.YapiFiyat(yer, (Yapi)i);
            var b = UI.D(k, v == 0 ? "Kur" : "Yükselt", bx, cy - 36, 270, 46, () => A.Yap(M.YapiKur(yer, (Yapi)q), "para"), DTur.Ana, 21, "ik_cekic");
            UI.Kosul(b, Y.insaat >= 0 ? "Önce süren inşaat bitmeli." : f > M.O.altin ? "Altının yetmiyor." : null);
            UI.Y(k, $"{UI.Sayi(f)} altın · {Parca.Sure(M.YapiSure(yer, (Yapi)i))}", 17.5f, bx, cy + 14, 270, 26, TextAlignmentOptions.Center, f > M.O.altin ? UI.Kirmizi : UI.Soluk);
        }
    }
}
