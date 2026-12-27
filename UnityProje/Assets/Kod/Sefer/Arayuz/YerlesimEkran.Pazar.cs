using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Yerlesim ekrani: silah ve zirh pazari, ticaret mallari.</summary>
public partial class YerlesimEkran
{
    int pazarSuz;
    static readonly string[] PazarSuz = { "Hepsi", "Silah", "Zırh", "Binek" };

    class EsyaSatir : Liste.ISatir { public RectTransform R { get; set; } public EsyaBilgi.YuvaG g; public TextMeshProUGUI ad, alt, fiyat; public Image ok; public Button b; public int sira; public Esya e; }

    static bool Uyar(EsyaT t, int s) => t != null && !EsyaBilgi.Mal(t) && (s == 0 || s == 1 && (t.tur == EsyaTur.Silah || t.tur == EsyaTur.Kalkan) || s == 2 && t.tur >= EsyaTur.Migfer && t.tur <= EsyaTur.Pelerin || s == 3 && t.tur == EsyaTur.Binek);

    void PazarS()
    {
        float w = (AlanW - 24) / 2;
        Esyalik(0, w, "Tezgâhlar", Y.dukkan, true);
        Esyalik(w + 24, w, "Çantan", M.O.envanter, false);
    }

    void Esyalik(float x, float w, string ad, List<Esya> l, bool al)
    {
        var p = UI.P(icerik, x, 0, w, AlanH, "panel", true);
        UI.Baslik(p.transform, ad, 24, 14, w - 48);
        var g = new List<int>();
        for (int i = 0; i < l.Count; i++) if (Uyar(Esyalar.Bul(l[i].id), pazarSuz)) g.Add(i);
        if (al) UI.Secenek(p.transform, PazarSuz, pazarSuz, w - 24 - 4 * 108 + 6, 12, 102, 38, 6, i => { pazarSuz = i; Yenile(); }, 17);
        else
        {
            int tut = 0, n = 0;
            foreach (var e in l) if (!EsyaBilgi.Mal(Esyalar.Bul(e.id))) { tut += M.SatisFiyat(yer, e) * e.adet; n += e.adet; }
            UI.Kosul(UI.D(p.transform, "Bütün ganimeti sat", w - 284, 10, 260, 42, () => HepsiniSat(n, tut), DTur.Normal, 18, "altin"), n > 0 ? null : "Satılacak bir şey yok.");
        }
        var li = Liste.Kur(p.transform, 18, 66, w - 34, AlanH - 84, 84, (e, lw, h) =>
        {
            var z = Parca.Kart(e, lw, h);
            var s = new EsyaSatir { R = z.rectTransform };
            s.g = EsyaBilgi.Kur(s.R, 10, 7, 70);
            s.ad = UI.Y(s.R, "", 20, 94, 9, lw - 330, 30, TextAlignmentOptions.Left, UI.Krem, true);
            s.alt = UI.Y(s.R, "", 16.5f, 94, 43, lw - 330, 26, TextAlignmentOptions.Left, UI.Soluk);
            s.ok = UI.Simge(s.R, "ik_yukari", lw - 226, 30, 22, UI.Yesil);
            s.fiyat = UI.Y(s.R, "", 21, lw - 222, 0, 104, h - 2, TextAlignmentOptions.Right, UI.Altin, true);
            s.b = UI.D(s.R, al ? "Al" : "Sat", lw - 106, 19, 92, 46, () => Islem(s, al), al ? DTur.Ana : DTur.Normal, 20);
            IpucuBag.Bagla(z.gameObject, () => s.e == null ? null : EsyaBilgi.Ipucu(s.e, M.O));
            return s;
        }, (r, i) =>
        {
            var s = (EsyaSatir)r;
            s.sira = g[i];
            var e = s.e = l[g[i]];
            s.g.Koy(e);
            s.ad.text = Esyalar.Ad(e);
            s.ad.color = EsyaBilgi.Renk(e);
            s.alt.text = EsyaBilgi.Ozet(e);
            int f = al ? M.AlisFiyat(yer, e) : M.SatisFiyat(yer, e);
            s.fiyat.text = UI.Sayi(f);
            var kus = EsyaBilgi.Kusanilan(M.O, e);
            s.ok.enabled = kus != null && Esyalar.Fiyat(e) > Esyalar.Fiyat(kus) * 1.15f;
            UI.Kosul(s.b, al && f > M.O.altin ? "Altının yetmiyor." : null);
        });
        li.Goster(g.Count, al ? "Tezgâhta bu türden bir şey yok." : "Çantanda satılacak silah ya da zırh yok.");
    }

    void Islem(EsyaSatir s, bool al)
    {
        if (al) { A.Yap(M.SatinAl(yer, s.sira, 1), "para"); return; }
        if (s.e.kalite >= 3) Kutu.Onay("Değerli eşya", $"{Esyalar.Ad(s.e)} {UI.Sayi(M.SatisFiyat(yer, s.e))} altına satılsın mı?", "Sat", () => A.Yap(M.Sat(yer, s.sira, 1), "para"));
        else A.Yap(M.Sat(yer, s.sira, 1), "para");
    }

    // ---------------------------------------------------------------- ticaret
    class MalSatir : Liste.ISatir { public RectTransform R { get; set; } public Image im; public TextMeshProUGUI ad, stok, alis, satis, elde, durum; public UI.Adim adim; public Button al, sat; public string mal; }

    void TicaretS()
    {
        float w = AlanW;
        var p = UI.P(icerik, 0, 0, w, AlanH, "panel", true);
        var t = p.transform;
        UI.Baslik(t, "Ticaret malları", 24, 14, w - 48);
        UI.Y(t, "Ucuz yerden al, uzakta pahalıya sat. Üretildiği yerde mal ucuzdur; kıtlık ve savaş fiyatı yükseltir.", 17.5f, w - 964, 18, 940, 28, TextAlignmentOptions.Right, UI.Soluk);
        float[] x = { 24, 356, 470, 610, 750, 990 };
        string[] b = { "Mal", "Stok", "Alış", "Satış", "Burada fiyat", "Çantanda" };
        for (int i = 0; i < 6; i++) UI.Y(t, b[i], 17, x[i] + 12, 62, i == 0 ? 200 : 120, 26, i == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, UI.Soluk);
        float rh = Mathf.Min(78, (AlanH - 106) / 10 - 5);
        var li = Liste.Kur(t, 24, 92, w - 40, AlanH - 106, rh, (e, lw, h) =>
        {
            var z = Parca.Kart(e, lw, h);
            var s = new MalSatir { R = z.rectTransform };
            float cy = (h - 30) / 2;
            s.im = UI.Simge(s.R, "mal_tuz", 12, 5, h - 10);
            s.im.enabled = true;
            s.ad = UI.Y(s.R, "", 21, 20 + h, cy, 230, 30, TextAlignmentOptions.Left, UI.Krem, true);
            s.stok = UI.Y(s.R, "", 20, x[1] - 12, cy, 120, 30, TextAlignmentOptions.Center);
            s.alis = UI.Y(s.R, "", 21, x[2] - 12, cy, 120, 30, TextAlignmentOptions.Center, UI.Altin, true);
            s.satis = UI.Y(s.R, "", 21, x[3] - 12, cy, 120, 30, TextAlignmentOptions.Center, UI.Krem, true);
            s.durum = UI.Y(s.R, "", 18, x[4] - 12, cy, 200, 30, TextAlignmentOptions.Center);
            s.elde = UI.Y(s.R, "", 21, x[5] - 12, cy, 120, 30, TextAlignmentOptions.Center, UI.Krem, true);
            float bh = Mathf.Min(46, h - 14);
            s.adim = UI.Adimlayici(s.R, lw - 494, (h - bh) / 2, 190, bh, 1, 999, 1, v => Kos(s), false);
            s.al = UI.D(s.R, "Al", lw - 294, (h - bh) / 2, 136, bh, () => A.Yap(M.MalAl(yer, s.mal, s.adim.deger), "para"), DTur.Ana, 20);
            s.sat = UI.D(s.R, "Sat", lw - 150, (h - bh) / 2, 136, bh, () => A.Yap(M.MalSat(yer, s.mal, s.adim.deger), "para"), DTur.Normal, 20);
            IpucuBag.Bagla(z.gameObject, () => new IpucuVeri(Esyalar.Bul("mal:" + s.mal).ad, Esyalar.Bul("mal:" + s.mal).aciklama));
            return s;
        }, (r, i) =>
        {
            var s = (MalSatir)r;
            var m = Esyalar.Mallar[i];
            s.mal = m.id;
            s.im.sprite = UI.S("mal_" + m.id);
            s.ad.text = m.ad;
            s.stok.text = $"{(Y.stok.TryGetValue(m.id, out var q) ? q : 0):0}";
            int a = M.MalFiyat(yer, m.id, true), sf = M.MalFiyat(yer, m.id, false);
            s.alis.text = a.ToString();
            s.satis.text = sf.ToString();
            float o = (a + sf) * .5f / m.fiyat - 1;
            s.durum.text = o < -.18f ? UI.B($"Ucuz  −%{-o * 100:0}", UI.Yesil) : o > .18f ? UI.B($"Pahalı  +%{o * 100:0}", UI.Kirmizi) : UI.B("Olağan", UI.Soluk);
            s.elde.text = Elde(m.id).ToString();
            s.adim.Koy(5, false);
            Kos(s);
        });
        li.Goster(10);
    }

    static int Elde(string mal) { int n = 0; foreach (var e in M.O.envanter) if (e.id == "mal:" + mal) n += e.adet; return n; }

    void Kos(MalSatir s)
    {
        int n = s.adim.deger;
        float st = Y.stok.TryGetValue(s.mal, out var q) ? q : 0;
        UI.Kosul(s.al, n > st ? "Pazarda bu kadar yok." : M.MalTutar(yer, s.mal, n, true) > M.O.altin ? "Altının yetmiyor." : null);
        UI.Kosul(s.sat, n > Elde(s.mal) ? "Çantanda bu kadar yok." : null);
    }
}
