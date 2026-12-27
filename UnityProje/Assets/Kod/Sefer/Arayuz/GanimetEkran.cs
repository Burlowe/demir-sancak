using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Savas sonrasi: kazanc, kayiplar, deneyim, seviye ve secilerek alinan ganimet.</summary>
public class GanimetEkran : SeferEkran
{
    readonly SavasOzet o;
    readonly HashSet<Esya> al;
    TextMeshProUGUI secilen;
    UnityEngine.UI.Button hepsiB, hicB;

    public GanimetEkran(SavasOzet o) { this.o = o; al = new HashSet<Esya>(o.ganimet); }

    public override string Ad => o.kazandi ? "Zafer" : "Yenilgi";
    public override bool Kapatilir => false;
    protected override Vector2 Boy => new Vector2(1560, 920);

    protected override void Kur()
    {
        UI.Y(ic, o.baslik, 30, 0, 0, W, 42, TextAlignmentOptions.Center, o.kazandi ? UI.Altin : UI.Kirmizi, true);
        UI.Y(ic, o.metin, 20, 120, 42, W - 240, 32, TextAlignmentOptions.Center, UI.Krem);

        // kazanc seridi
        float y = 86, bw = (W - 36) / 4;
        Kazanc(0, y, bw, "altin", UI.Isaretli(o.altin), "Altın", o.altin >= 0 ? UI.Altin : UI.Kirmizi, true);
        Kazanc(bw + 12, y, bw, "ik_xp", UI.Isaretli(o.xp), "Deneyim", UI.Mavi);
        Kazanc((bw + 12) * 2, y, bw, "ik_itibar", UI.Isaretli(o.itibar), "İtibar", o.itibar >= 0 ? UI.Yesil : UI.Kirmizi);
        var sv = UI.P(ic, (bw + 12) * 3, y, bw, 84);
        UI.Y(sv.transform, o.seviyeAtladi ? $"Seviye {M.O.seviye}!" : $"Seviye {M.O.seviye}", 24, 20, 10, bw - 40, 32, TextAlignmentOptions.Left, o.seviyeAtladi ? UI.Altin : UI.Krem, true);
        UI.Y(sv.transform, o.seviyeAtladi ? "Yeni yetenek puanı kazandın" : $"{M.O.xp:0} / {M.SeviyeXp(M.O.seviye):0} deneyim", 16.5f, 20, 41, bw - 40, 22, TextAlignmentOptions.Left, UI.Soluk);
        UI.Cubuk(sv.transform, 20, 64, bw - 40, 10, UI.Altin, M.O.xp / Mathf.Max(1, M.SeviyeXp(M.O.seviye)));

        // kayiplar
        float kw = 720, ky = 184;
        var kp = UI.P(ic, 0, ky, kw, H - ky);
        Tablo(kp.transform, "Ordumuz", o.bizim, 24, 14, kw - 48, 7, true);
        Tablo(kp.transform, "Düşman", o.onlarin, 24, 306, kw - 48, 5, false);
        if (o.notlar.Count > 0) UI.Y(kp.transform, string.Join("\n", o.notlar), 18, 24, H - ky - 26 - Mathf.Min(3, o.notlar.Count) * 25, kw - 48, Mathf.Min(3, o.notlar.Count) * 25 + 8, TextAlignmentOptions.TopLeft, UI.Altin);

        // ganimet
        float gx = kw + 20, gw = W - gx;
        var gp = UI.P(ic, gx, ky, gw, H - ky - 72);
        var baslik = UI.Baslik(gp.transform, "Ganimet", 24, 14, gw - 48);
        secilen = UI.Y(gp.transform, "", 19, gw - 344, 16, 320, 30, TextAlignmentOptions.Right, UI.Soluk);
        const float b = 98, ara = 10;
        int sut = Mathf.FloorToInt((gw - 48 + ara) / (b + ara));
        if (o.ganimet.Count == 0) UI.Y(gp.transform, o.kazandi ? "İşe yarar bir şey bırakmamışlar." : "Ganimet düşmanın oldu.", 21, 24, 80, gw - 48, 40, TextAlignmentOptions.Center, UI.Soluk);
        var l = Liste.Kur(gp.transform, 24, 64, gw - 40, H - ky - 72 - 84, b, (e, w, h) => new Yuva(e, b, this), (r, i) => ((Yuva)r).Koy(i < o.ganimet.Count ? o.ganimet[i] : null), sut, ara);
        l.Goster(o.ganimet.Count);
        if (o.ganimet.Count > 0) UI.Y(gp.transform, "Tıklayarak seç ya da bırak. Altın her durumda senin.", 17, 24, H - ky - 72 - 34, gw - 48, 24, TextAlignmentOptions.Left, UI.Soluk);

        float dw = (gw - 24) / 3;
        if (o.ganimet.Count > 0)
        {
            hepsiB = UI.D(ic, "Hepsini seç", gx, H - 58, dw, 56, () => { al.UnionWith(o.ganimet); l.Goster(o.ganimet.Count); Ozet(); });
            hicB = UI.D(ic, "Hiçbirini seçme", gx + dw + 12, H - 58, dw, 56, () => { al.Clear(); l.Goster(o.ganimet.Count); Ozet(); });
            UI.D(ic, "Al ve devam et", gx + (dw + 12) * 2, H - 58, dw, 56, Bitir, DTur.Ana);
        }
        else UI.D(ic, "Devam et", gx + (dw + 12) * 2, H - 58, dw, 56, Bitir, DTur.Ana);
        Ozet();
        Ses.Cal2(o.altin > 0 ? "para" : "sayfa", .6f);
    }

    void Kazanc(float x, float y, float w, string simge, string deger, string ad, Color c, bool renkli = false)
    {
        var k = UI.P(ic, x, y, w, 84);
        UI.Simge(k.transform, simge, 20, 18, 48, renkli ? Color.white : c);
        UI.Y(k.transform, deger, 32, 84, 8, w - 100, 42, TextAlignmentOptions.Left, c, true);
        UI.Y(k.transform, ad, 18, 84, 48, w - 100, 26, TextAlignmentOptions.Left, UI.Soluk);
    }

    static void Tablo(Transform t, string ad, Dictionary<string, KayipT> l, float x, float y, float w, int azami, bool biz)
    {
        var s = l.OrderByDescending(q => Askerler.Bul(q.Key)?.guc ?? 0).ToList();
        int gir = s.Sum(q => q.Value.giren), ol = s.Sum(q => q.Value.olen), ya = s.Sum(q => q.Value.yarali), ka = s.Sum(q => q.Value.kacan), dv = s.Sum(q => q.Value.devirdigi);
        float[] kx = { w * .39f, w * .50f, w * .615f, w * .73f, w * .885f };
        float kw = w * .115f;
        string[] kb = { "Giren", "Ölen", "Yaralı", "Kaçan", "Devirdiği" };
        UI.Baslik(t, ad, x, y, w, 23);
        for (int i = 0; i < 5; i++) UI.Y(t, kb[i], 16.5f, x + kx[i] - 14, y + 5, kw + 14, 26, TextAlignmentOptions.Right, UI.Soluk);
        void Sat(string ad_, float yy, int[] v, Color c, bool kalin)
        {
            UI.Y(t, ad_, 18.5f, x, yy, w * .38f, 28, TextAlignmentOptions.Left, c, kalin);
            for (int i = 0; i < 5; i++) UI.Y(t, v[i] == 0 && i > 0 ? "–" : v[i].ToString(), 18.5f, x + kx[i], yy, kw, 28, TextAlignmentOptions.Right, i == 1 && v[i] > 0 && biz ? UI.Kirmizi : i == 4 && v[i] > 0 && biz ? UI.Yesil : c, kalin);
        }
        float yy2 = y + 42;
        for (int i = 0; i < s.Count && i < azami; i++, yy2 += 29)
        {
            var q = s[i];
            if (i == azami - 1 && s.Count > azami)
            {
                var d = s.Skip(i).ToList();
                Sat($"Diğer ({d.Count} tür)", yy2, new[] { d.Sum(z => z.Value.giren), d.Sum(z => z.Value.olen), d.Sum(z => z.Value.yarali), d.Sum(z => z.Value.kacan), d.Sum(z => z.Value.devirdigi) }, UI.Krem, false);
                yy2 += 29;
                break;
            }
            Sat(Askerler.Bul(q.Key)?.ad ?? q.Key, yy2, new[] { q.Value.giren, q.Value.olen, q.Value.yarali, q.Value.kacan, q.Value.devirdigi }, UI.Krem, false);
        }
        Sat("Toplam", yy2 + 3, new[] { gir, ol, ya, ka, dv }, UI.Altin, true);
    }

    class Yuva : Liste.ISatir
    {
        public RectTransform R { get; }
        readonly EsyaBilgi.YuvaG g;
        readonly UnityEngine.UI.Image isaret;
        readonly GanimetEkran a;
        Esya e;

        public Yuva(Transform t, float b, GanimetEkran a)
        {
            this.a = a;
            g = EsyaBilgi.Kur(t, 0, 0, b);
            R = g.r;
            isaret = UI.Simge(R, "onay_dolu", b - 34, 4, 30);
            UI.Tikla(g.zemin, () => { if (!a.al.Remove(e)) a.al.Add(e); Koy(e); a.Ozet(); }, null, "kusan");
            IpucuBag.Bagla(R.gameObject, () => EsyaBilgi.Ipucu(e, M.O, $"Değeri {UI.Sayi(Esyalar.Fiyat(e) * e.adet)} altın"));
        }

        public void Koy(Esya e)
        {
            this.e = e;
            g.Koy(e);
            bool v = a.al.Contains(e);
            isaret.enabled = v;
            g.simge.color = new Color(g.simge.color.r, g.simge.color.g, g.simge.color.b, v ? 1 : .32f);
        }
    }

    void Ozet()
    {
        if (hepsiB) hepsiB.interactable = al.Count < o.ganimet.Count;
        if (hicB) hicB.interactable = al.Count > 0;
        secilen.text = o.ganimet.Count == 0 ? "" : $"{al.Count} / {o.ganimet.Count} seçili · {UI.B(UI.Sayi(al.Sum(e => Esyalar.Fiyat(e) * e.adet)), UI.Altin)} altın değerinde";
    }

    void Bitir()
    {
        M.GanimetAl(o, o.ganimet.Where(e => al.Contains(e)).ToList());
        if (al.Count > 0) Ses.Cal2("para", .7f);
        A.Kapat();
        if (o.fethedilen >= 0) A.SancakDegisti();
    }
}
