using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Envanter: canli karakter, 10 yuva, savunma degerleri ve suzulebilir esya izgarasi. Tikla ya da surukle: kusan.</summary>
public class EnvanterEkran : SeferEkran
{
    static readonly string[] Suzgec = { "Hepsi", "Silah", "Zırh", "Binek", "Mal" };
    static readonly string[] SuzgecSimge = { "ik_maas", "sl_0", "sl_5", "sl_9", "ik_pazar" };
    int suz, elde;
    OnizlemeSahne sahne;
    readonly EsyaBilgi.YuvaG[] yuva = new EsyaBilgi.YuvaG[10];
    readonly List<int> gorunen = new List<int>();
    Liste liste;
    RectTransform deger;
    TextMeshProUGUI altin, yuk;
    Button[] sekme;
    RectTransform sag;

    public override string Ad => "Envanter";
    protected override Vector2 Boy => new Vector2(1760, 960);

    protected override void Kur()
    {
        // sol: karakter
        var sol = UI.P(ic, 0, 0, 800, H);
        var t = sol.transform;
        var alan = UI.K(t, "karakter", 128, 16, 544, H - 196);
        sahne = OnizlemeSahne.Kur(alan);
        UI.Resim(UI.K(t, "cerceve", 124, 12, 552, H - 188), "kalite_0", null, true).fillCenter = false;
        float[] ys = { 16, 126, 236, 346 };
        for (int i = 0; i < 4; i++) Yuva(t, i, 18, ys[i] + i * 6);
        for (int i = 0; i < 6; i++) Yuva(t, i + 4, 684, 16 + i * 106);
        UI.Golge(UI.Y(t, "Sürükle: döndür", 16, 140, H - 212, 520, 26, TextAlignmentOptions.Center, UI.Soluk));
        deger = UI.K(t, "deger", 18, H - 172, 764, 160);

        // sag: esyalar
        sag = UI.K(ic, "sag", 820, 0, W - 820, H);
        Sekmeler();
        var p2 = UI.P(sag, 0, 48, W - 820, H - 48);
        liste = Liste.Kur(p2.transform, 18, 18, W - 820 - 32, H - 48 - 82, 104, (e, w, h) => new Kutucuk(e, this), (r, i) => ((Kutucuk)r).Koy(gorunen[i]), 7, 10);
        altin = UI.Y(p2.transform, "", 21, 60, H - 48 - 50, 260, 34, TextAlignmentOptions.Left, UI.Krem, true);
        UI.Simge(p2.transform, "altin", 20, H - 48 - 51, 34);
        yuk = UI.Y(p2.transform, "", 19, 190, H - 48 - 50, 260, 34, TextAlignmentOptions.Left, UI.Soluk);
        IpucuBag.Bagla(yuk.gameObject, () => "Eşya ve mal yükü. Asker sayısı ve yedek atlar sınırı büyütür; sınırı aşınca haritada yavaşlarsın.");
        UI.Y(p2.transform, "Tıkla: kuşan · Kuşanılana tıkla: çıkar", 17.5f, W - 820 - 400, H - 48 - 50, 380, 34, TextAlignmentOptions.Right, UI.Soluk);
        Tazele(true);
    }

    void Sekmeler()
    {
        if (sekme != null) foreach (var b in sekme) if (b) Object.Destroy(b.gameObject);
        sekme = UI.Sekmeler(sag, Suzgec, SuzgecSimge, suz, 6, 0, 160, 50, i => { suz = i; Sekmeler(); liste.Basa(); Tazele(false); });
    }

    void Yuva(Transform t, int no, float x, float y)
    {
        const float b = 98;
        var g = yuva[no] = EsyaBilgi.Kur(t, x, y, b);
        UI.Tikla(g.zemin, () => { if (M.O.kusanilan[no] != null && A.Yap(M.Cikar(no), "kusan")) { } }, null, null);
        var bi = g.r.gameObject.AddComponent<Birak>();
        bi.is_ = i => Kusan(i, no);
        IpucuBag.Bagla(g.r.gameObject, () =>
        {
            var e = M.O.kusanilan[no];
            return e == null ? new IpucuVeri(EsyaBilgi.Yuva(no), "Boş yuva. Sağdan uygun bir eşya seç.") : EsyaBilgi.Ipucu(e, null, "Tıkla: çıkar");
        });
        if (no < 4) UI.Golge(UI.Y(g.r, (no + 1).ToString(), 17, 9, 5, 24, 24, TextAlignmentOptions.TopLeft, UI.Altin, true));
    }

    static bool Uyar(EsyaT t, int s) => s switch
    {
        1 => t.tur == EsyaTur.Silah || t.tur == EsyaTur.Kalkan,
        2 => t.tur >= EsyaTur.Migfer && t.tur <= EsyaTur.Pelerin,
        3 => t.tur == EsyaTur.Binek,
        4 => EsyaBilgi.Mal(t),
        _ => true
    };

    public override void Yenile() => Tazele(true);

    void Tazele(bool model)
    {
        var o = M.O;
        for (int i = 0; i < 10; i++) yuva[i].Koy(o.kusanilan[i], i < 3 ? 0 : i);
        gorunen.Clear();
        for (int i = 0; i < o.envanter.Count; i++) { var t = Esyalar.Bul(o.envanter[i].id); if (t != null && Uyar(t, suz)) gorunen.Add(i); }
        gorunen.Sort((a, b) => Sira(o.envanter[a]).CompareTo(Sira(o.envanter[b])));
        liste.Goster(gorunen.Count, "Burada eşya yok. Savaş ganimeti ve pazarlar envanterini doldurur.");
        altin.text = UI.Sayi(o.altin);
        float ya = M.YukAgirligi(), ys = M.YukSiniri();
        yuk.text = $"Yük  {UI.B($"{ya:0} / {ys:0} kg", ya > ys ? UI.Kirmizi : UI.Krem)}";
        if (model) sahne.karakter.Goster(Esyalar.Donanim(o), o.kultur, elde, M.D.devletler[MotorKapi.OYUNCU].sancak ?? o.sancak);
        Degerler();
    }

    static float Sira(Esya e) { var t = Esyalar.Bul(e.id); return (int)t.tur * 100000 - Esyalar.Fiyat(e); }

    void Degerler()
    {
        UI.Temizle(deger);
        var d = Esyalar.Donanim(M.O);
        UI.Resim(UI.K(deger, "cizgi", 0, 0, 764, 1.5f), null, new Color(.72f, .56f, .30f, .45f));
        (string ad, float v, string s)[] l = { ("Kafa", d.Kafa, "sl_4"), ("Gövde", d.Govde, "sl_5"), ("Kol", d.Kol, "sl_7"), ("Bacak", d.Bacak, "sl_6") };
        for (int i = 0; i < 4; i++)
        {
            float x = i * 191;
            UI.Simge(deger, l[i].s, x + 4, 16, 30, UI.Altin);
            UI.Y(deger, l[i].ad, 18, x + 42, 12, 80, 26, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(deger, l[i].v.ToString("0"), 24, x + 112, 8, 60, 34, TextAlignmentOptions.Right, UI.Krem, true);
            UI.Cubuk(deger, x + 42, 44, 130, 9, UI.Altin, l[i].v / 80f);
        }
        float ag = d.ToplamAgirlik, hz = 1 - Mathf.Clamp01((ag - 5) / 55) * .34f;
        Parca.Satir(deger, "Üstündeki ağırlık", ag.ToString("0.0", UI.Tr) + " kg", 4, 70, 360);
        Parca.Satir(deger, "Hareket hızı", $"%{hz * 100:0}", 396, 70, 360, hz < .8f ? UI.Kirmizi : hz < .9f ? UI.Altin : UI.Yesil);
        UI.Y(deger, ag > 34 ? "Ağır donanım: yavaşsın, dayanıklılığın geç dolar ama darbeler sekip gider." : ag > 20 ? "Orta ağırlık: koruma ile çeviklik arasında dengelisin." : "Hafifsin: hızlı ve çevik, ama tek bir iyi darbe seni yıkabilir.", 18, 4, 108, 756, 30, TextAlignmentOptions.Left, UI.Soluk);
    }

    /// <summary>Esyayi uygun yuvaya takar: once bos, yoksa ayni turden dolu yuva.</summary>
    void OtoKusan(int sira)
    {
        var e = M.O.envanter[sira];
        int hedef = -1;
        for (int i = 0; i < 10; i++) if (M.YuvayaUyar(e, i) && M.O.kusanilan[i] == null) { hedef = i; break; }
        if (hedef < 0)
        {
            var kus = EsyaBilgi.Kusanilan(M.O, e);
            for (int i = 0; i < 10; i++) if (kus != null && ReferenceEquals(M.O.kusanilan[i], kus)) hedef = i;
            if (hedef < 0) for (int i = 0; i < 10; i++) if (M.YuvayaUyar(e, i)) { hedef = i; break; }
        }
        if (hedef < 0) { A.Mesaj(EsyaBilgi.Mal(Esyalar.Bul(e.id)) ? "Ticaret malları kuşanılmaz; pazarda satabilirsin." : "Bu eşya kuşanılamaz.", UI.Kirmizi); return; }
        Kusan(sira, hedef);
    }

    void Kusan(int sira, int no)
    {
        if (no < 4) { elde = 0; for (int i = 0; i < no; i++) { var q = M.O.kusanilan[i]; if (q != null && Esyalar.Bul(q.id)?.tur == EsyaTur.Silah) elde++; } }
        A.Yap(M.Kusan(sira, no), "kusan");
    }

    /// <summary>Izgaradaki tek esya.</summary>
    class Kutucuk : Liste.ISatir
    {
        public RectTransform R { get; }
        readonly EsyaBilgi.YuvaG g;
        readonly Image ok;
        int sira;

        public Kutucuk(Transform t, EnvanterEkran a)
        {
            g = EsyaBilgi.Kur(t, 0, 0, 104);
            R = g.r;
            ok = UI.Simge(R, "ik_yukari", 78, 8, 18, UI.Yesil);
            UI.Tikla(g.zemin, () => a.OtoKusan(sira), null, null);
            var s = R.gameObject.AddComponent<Tasi>();
            s.sira = () => sira;
            s.resim = () => g.simge.sprite;
            IpucuBag.Bagla(R.gameObject, () =>
            {
                if (sira >= M.O.envanter.Count) return null;
                var e = M.O.envanter[sira];
                return EsyaBilgi.Ipucu(e, M.O, $"Değeri {UI.Sayi(Esyalar.Fiyat(e) * e.adet)} altın" + (EsyaBilgi.Mal(Esyalar.Bul(e.id)) ? "" : " · Tıkla: kuşan"));
            });
        }

        public void Koy(int s)
        {
            sira = s;
            var e = M.O.envanter[s];
            g.Koy(e);
            var k = EsyaBilgi.Kusanilan(M.O, e);
            ok.enabled = k != null && Esyalar.Fiyat(e) > Esyalar.Fiyat(k) * 1.15f;
        }
    }
}
