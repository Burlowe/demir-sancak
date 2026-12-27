using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ordu: asker listesi (kademe, saglam/yarali, deneyim, maas, sira) ve secilen turun gelisim agaci, terfi ve terhis.</summary>
public class OrduEkran : SeferEkran
{
    string sec;
    Liste liste;
    RectTransform sag;

    /// <summary>tip verilirse o birlik secili acilir.</summary>
    public OrduEkran(string tip = null) { sec = tip; }

    public override string Ad => "Ordu";
    protected override Vector2 Boy => new Vector2(1720, 940);

    class Satir : Liste.ISatir
    {
        public RectTransform R { get; set; }
        public Image zemin, xp; public RectTransform asker; public TextMeshProUGUI ad, alt, say, yarali, maas; public Button yukari, asagi; public GameObject terfi; public int i;
    }

    protected override void Kur()
    {
        var g = M.G;
        const float lw = 930;
        // ozet
        var o = UI.P(ic, 0, 0, lw, 74);
        int top = 0;
        foreach (var a in g.askerler) top += a.Toplam;
        (string s, string ad, string v)[] l = { ("ik_asker", "Asker", $"{top} / {M.AzamiAsker()}"), ("ik_yarali", "Yaralı", SeferMotoru.SayYarali(g.askerler).ToString()), ("ik_maas", "Günlük maaş", UI.Sayi(M.GunlukMaas(g))), ("ik_moral", "Moral", $"{g.moral:0}"), ("ik_guc", "Güç", $"{SeferMotoru.Guc(g.askerler):0}") };
        for (int i = 0; i < l.Length; i++)
        {
            float x = 20 + i * 180;
            UI.Simge(o.transform, l[i].s, x, 19, 34, UI.Altin);
            UI.Y(o.transform, l[i].v, 22, x + 44, 9, 130, 30, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(o.transform, l[i].ad, 16.5f, x + 44, 38, 130, 24, TextAlignmentOptions.Left, UI.Soluk);
        }
        var p_ = UI.P(ic, 0, 86, lw, H - 86);
        liste = Liste.Kur(p_.transform, 14, 14, lw - 24, H - 86 - 28, 76, Yarat, Doldur);
        sag = UI.K(ic, "sag", lw + 20, 0, W - lw - 20, H);
        if (sec == null || g.askerler.Find(a => a.tip == sec) == null) sec = g.askerler.Count > 0 ? g.askerler[0].tip : null;
        liste.Goster(g.askerler.Count, "Ordun boş. Köy ve şehirlerde asker topla.");
        Ayrinti();
    }

    public override void Yenile()
    {
        float y = liste ? ((RectTransform)liste.transform.Find("pencere/ic")).anchoredPosition.y : 0;
        UI.Temizle(ic);
        Kur();
        ((RectTransform)liste.transform.Find("pencere/ic")).anchoredPosition = new Vector2(0, y);
        liste.Goster(M.G.askerler.Count);
    }

    Liste.ISatir Yarat(Transform e, float w, float h)
    {
        var s = new Satir { zemin = Parca.Kart(e, w, h) };
        s.R = s.zemin.rectTransform;
        UI.Tikla(s.zemin, () => { sec = M.G.askerler[s.i].tip; liste.Goster(M.G.askerler.Count); Ayrinti(); });
        s.asker = Parca.Asker(s.R, null, 12, 10, 56);
        s.ad = UI.Y(s.R, "", 21, 82, 8, 270, 30, TextAlignmentOptions.Left, UI.Krem, true);
        s.alt = UI.Y(s.R, "", 16.5f, 82, 40, 270, 24, TextAlignmentOptions.Left, UI.Soluk);
        s.say = UI.Y(s.R, "", 25, 356, 8, 70, 34, TextAlignmentOptions.Right, UI.Krem, true);
        s.yarali = UI.Y(s.R, "", 17, 336, 42, 90, 24, TextAlignmentOptions.Right, UI.Kirmizi);
        s.xp = UI.Cubuk(s.R, 456, 40, 190, 12, UI.Mavi, 0);
        UI.Y(s.R, "Deneyim", 16.5f, 456, 12, 120, 24, TextAlignmentOptions.Left, UI.Soluk);
        s.terfi = UI.Y(s.R, "Terfi hazır", 16.5f, 536, 12, 110, 24, TextAlignmentOptions.Right, UI.Yesil, true).gameObject;
        s.maas = UI.Y(s.R, "", 20, 660, 0, 112, h - 2, TextAlignmentOptions.Right, UI.Altin);
        s.yukari = UI.D(s.R, "", w - 104, 16, 44, 44, () => Sirala(s.i, -1), DTur.Normal, 0, "ik_yukari");
        s.asagi = UI.D(s.R, "", w - 54, 16, 44, 44, () => Sirala(s.i, 1), DTur.Normal, 0, "ik_asagi");
        s.yukari.name = "dugme yukari";
        s.asagi.name = "dugme asagi";
        return s;
    }

    void Sirala(int i, int y) { M.AskerSirala(i, i + y); liste.Goster(M.G.askerler.Count); }

    void Doldur(Liste.ISatir r, int i)
    {
        var s = (Satir)r;
        s.i = i;
        var a = M.G.askerler[i];
        var t = Askerler.Bul(a.tip);
        Parca.Sec(s.zemin, a.tip == sec);
        Parca.AskerKoy(s.asker, a.tip);
        s.ad.text = t.ad;
        s.alt.text = $"{Tanimlar.SinifAd[(int)t.sinif]} · {t.kademe}. kademe";
        s.say.text = a.saglam.ToString();
        s.yarali.text = a.yarali > 0 ? $"+{a.yarali} yaralı" : "";
        bool ust = t.yukselt.Length > 0;
        UI.Doldur(s.xp, ust ? a.xp / Mathf.Max(1, t.xpGerek * Mathf.Max(1, a.saglam)) : 1);
        s.xp.color = ust ? UI.Mavi : UI.Altin;
        s.terfi.SetActive(ust && M.Gelistirilebilir(a.tip) > 0);
        s.maas.text = $"{UI.Sayi(t.maas * a.Toplam)}<size=75%>{UI.B(" / gün", UI.Soluk)}</size>";
        UI.Kosul(s.yukari, i > 0 ? null : "");
        UI.Kosul(s.asagi, i < M.G.askerler.Count - 1 ? null : "");
    }

    // ---------------------------------------------------------------- sag: ayrinti ve gelisim agaci
    void Ayrinti()
    {
        UI.Temizle(sag);
        float w = W - 950;
        var p_ = UI.P(sag, 0, 0, w, H);
        var t = p_.transform;
        var a = M.G.askerler.Find(q => q.tip == sec);
        if (a == null) return;
        var at = Askerler.Bul(sec);
        Parca.Asker(t, sec, 22, 20, 92);
        UI.Y(t, at.ad, 27, 132, 18, w - 154, 38, TextAlignmentOptions.Left, UI.Altin, true);
        UI.Y(t, $"{Tanimlar.SinifAd[(int)at.sinif]} · {Tanimlar.KrallikKisa[at.kultur]} · {at.kademe}. kademe", 18, 132, 55, w - 154, 26, TextAlignmentOptions.Left, UI.Soluk);
        UI.Y(t, at.b.aciklama, 18, 132, 81, w - 154, 36, TextAlignmentOptions.TopLeft, UI.Krem);
        float y = 132;
        float sw = (w - 68) / 2;
        Parca.Satir(t, "Can", at.b.can.ToString("0"), 22, y, sw);
        Parca.Satir(t, "Beceri", (at.b.beceri * 100).ToString("0"), 46 + sw, y, sw);
        Parca.Satir(t, "Gövde zırhı", at.b.zirh[1].ToString("0"), 22, y + 30, sw);
        Parca.Satir(t, "Cesaret", at.b.cesaret.ToString("0"), 46 + sw, y + 30, sw);
        Parca.Satir(t, "Kişi başı maaş", at.maas.ToString("0.#", UI.Tr) + " altın", 22, y + 60, sw);
        Parca.Satir(t, "Güç", at.guc.ToString("0.0", UI.Tr), 46 + sw, y + 60, sw);

        UI.Baslik(t, "Gelişim ağacı", 22, y + 102, w - 44);
        Agac(t, at, 22, y + 150, w - 44);

        // terfi
        float ty = H - 214;
        if (at.yukselt.Length == 0) UI.Y(t, "Bu asker ustalığının zirvesinde.", 20, 22, ty + 20, w - 44, 40, TextAlignmentOptions.Center, UI.Altin);
        else
        {
            int n = M.Gelistirilebilir(sec);
            UI.Baslik(t, "Terfi ettir", 22, ty - 4, w - 44, 21);
            if (n <= 0)
            {
                float gerek = at.xpGerek - (a.saglam > 0 ? a.xp : 0);
                UI.Y(t, gerek > 0 ? $"Bir terfi için {gerek:0} deneyim daha gerekiyor. Askerler savaşta ve talimde pişer." : "Terfi için altının yetmiyor.", 18.5f, 22, ty + 40, w - 44, 52, TextAlignmentOptions.Left, UI.Soluk);
            }
            else
            {
                float bw = (w - 44 - (at.yukselt.Length - 1) * 10) / at.yukselt.Length;
                for (int i = 0; i < at.yukselt.Length; i++)
                {
                    var h = Askerler.Bul(at.yukselt[i]);
                    // her hedefin bedeli ayri: birine yeten altin digerine yetmeyebilir
                    int nh = M.Gelistirilebilir(sec, at.yukselt[i]);
                    UI.Kosul(UI.D(t, h.ad, 22 + i * (bw + 10), ty + 42, bw, 50, () => Terfi(h, nh), DTur.Ana, 18), nh > 0 ? null : "Altının bu terfiye yetmiyor.");
                    UI.Y(t, $"{h.gelisim} altın / kişi", 16, 22 + i * (bw + 10), ty + 93, bw, 22, TextAlignmentOptions.Center, UI.Soluk);
                }
            }
        }
        UI.D(t, "Terhis et", 22, H - 68, w - 44, 48, () => Kutu.SayiSor("Terhis", $"Kaç {at.ad} evine dönsün? Terhis edilen asker geri gelmez.", 1, Mathf.Max(1, a.saglam), 1, v => $"Günlük maaştan {UI.Sayi(v * at.maas)} altın kesilir", "Terhis et", v => A.Yap(M.AskerBirak(sec, v), "tik")), DTur.Normal, 20, "emir_cekil");
    }

    void Terfi(AskerT h, int n) => Kutu.SayiSor("Terfi", $"Kaç asker {h.ad} olsun?", 1, n, n, v => $"Tutar: {UI.Sayi(v * h.gelisim)} altın", "Terfi ettir", v => A.Yap(M.AskerGelistir(sec, h.id, v), "kusan"));

    /// <summary>Kulturun butun agaci: kademeler soldan saga, secili tur ve yollari vurgulu.</summary>
    void Agac(Transform e, AskerT at, float x, float y, float w)
    {
        var l = new List<AskerT>[5];
        for (int i = 0; i < 5; i++) l[i] = new List<AskerT>();
        foreach (var t in Askerler.Hepsi) if (t.kultur == at.kultur) l[t.kademe].Add(t);
        // dallari anneleriyle ayni hizaya getir
        for (int k = 2; k < 5; k++) { int kk = k; l[k].Sort((a, b) => Anne(l[kk - 1], a).CompareTo(Anne(l[kk - 1], b))); }
        float h = H - 214 - 16 - y - 10;
        const float b_ = 54;
        int enc = 1;
        for (int k = 1; k < 5; k++) enc = Mathf.Max(enc, l[k].Count);
        float ay = Mathf.Min(66, h / enc);
        var yer = new Dictionary<string, Vector2>();
        for (int k = 1; k < 5; k++)
            for (int i = 0; i < l[k].Count; i++)
                yer[l[k][i].id] = new Vector2(x + 18 + (k - 1) * ((w - b_ - 36) / 3), y + (h - l[k].Count * ay) / 2 + i * ay + (ay - b_) / 2);
        var yol = Yol(at);
        foreach (var t in Askerler.Hepsi)
        {
            if (t.kultur != at.kultur || !yer.ContainsKey(t.id)) continue;
            foreach (var u in t.yukselt)
            {
                if (!yer.TryGetValue(u, out var q)) continue;
                bool v = yol.Contains(t.id) && yol.Contains(u);
                Cizgi(e, yer[t.id] + new Vector2(b_, b_ / 2), q + new Vector2(0, b_ / 2), v);
            }
        }
        foreach (var q in yer)
        {
            var r = Parca.Asker(e, q.Key, q.Value.x, q.Value.y, b_);
            bool v = q.Key == at.id;
            if (v) UI.Resim(UI.Dolu(r, "sec", -4, -4, -4, -4), "secim", null, true).fillCenter = false;
            if (!yol.Contains(q.Key)) r.gameObject.AddComponent<CanvasGroup>().alpha = .42f;
        }
    }

    static int Anne(List<AskerT> ust, AskerT t) { for (int i = 0; i < ust.Count; i++) if (System.Array.IndexOf(ust[i].yukselt, t.id) >= 0) return i * 10 + System.Array.IndexOf(ust[i].yukselt, t.id); return 99; }

    static HashSet<string> Yol(AskerT a)
    {
        var r = new HashSet<string> { a.id };
        void Alt(AskerT t) { foreach (var u in t.yukselt) { r.Add(u); var q = Askerler.Bul(u); if (q != null) Alt(q); } }
        void Ust(string id) { foreach (var t in Askerler.Hepsi) if (System.Array.IndexOf(t.yukselt, id) >= 0 && r.Add(t.id)) Ust(t.id); }
        Alt(a);
        Ust(a.id);
        return r;
    }

    static void Cizgi(Transform e, Vector2 a, Vector2 b, bool v)
    {
        var d = new Vector2(b.x - a.x, -(b.y - a.y));
        var r = UI.R(e, "dal", new Vector2(0, 1), new Vector2(a.x, -a.y), new Vector2(d.magnitude, v ? 3.5f : 2), new Vector2(0, .5f));
        r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        UI.Resim(r, null, v ? UI.Altin : new Color(.5f, .42f, .30f, .45f));
    }
}
