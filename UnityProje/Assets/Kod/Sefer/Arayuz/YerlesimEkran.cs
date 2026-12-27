using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sehir, kale ve koy ekrani. Arkada yerlesimin canli 3B goruntusu; sekmelerde toplama, pazar, ticaret, gorev, garnizon ve yapilar.
/// Bu dosya: cerceve ve genel sekmesi.</summary>
public partial class YerlesimEkran : SeferEkran
{
    readonly int yer;
    string sekme;
    GameObject kok;
    RectTransform k, icerik;
    Acilis acilis;
    RenderTexture goruntu;
    TextMeshProUGUI altinY, erzakY, askerY;
    RectTransform YerlesimPanel;

    Yerlesim Y => M.D.yerlesimler[yer];
    bool Bizim => Y.devlet == MotorKapi.OYUNCU;
    /// <summary>Iceri girebildik mi (yoksa kapida duruyoruz).</summary>
    bool Icerde => M.G.yerlesim == yer;

    public YerlesimEkran(int yer, string sekme = "Genel") { this.yer = yer; this.sekme = sekme; }
    public override string Ad => Y.ad;

    public override void Ac(SeferArayuz a, Transform e)
    {
        A = a;
        k = UI.Dolu(e, "yerlesim");
        kok = k.gameObject;
        UI.Resim(k, null, new Color(.03f, .022f, .016f), false, true);
        var ar = UI.Dolu(k, "arka");
        if (DunyaGorunum.I) goruntu = DunyaGorunum.I.YerlesimSahnesi(yer);
        var ri = ar.gameObject.AddComponent<RawImage>();
        ri.raycastTarget = false;
        if (goruntu) { ri.texture = goruntu; ri.gameObject.AddComponent<Kapla>().oran = goruntu.width / (float)goruntu.height; }
        else
        {
            // 3B goruntu yoksa parsomen haritadan yakin kesit
            ri.texture = UI.S("harita_parsomen")?.texture;
            var p = Y.konum;
            const float w = .26f, h = w * .5625f * DunyaUret.En / DunyaUret.Boy;
            ri.uvRect = new Rect(Mathf.Clamp(p.x / DunyaUret.En - w * .42f, 0, 1 - w), Mathf.Clamp(p.y / DunyaUret.Boy - h * .5f, 0, 1 - h), w, h);
            ri.color = new Color(.62f, .56f, .48f);
        }
        UI.Resim(UI.Dolu(k, "vinyet"), "vinyet", new Color(0, 0, 0, .80f));
        acilis = Acilis.Ekle(kok, null);
        Ses.Muzik("muzik_sehir", .6f);
        Ses.OrtamEk(1, Y.tur == YerTur.Koy ? "ortam_koy" : "ortam_pazar", .45f);
        Kur();
    }

    public override void Kapandi()
    {
        Ses.Muzik("muzik_dunya", .5f);
        Ses.OrtamEk(1, null);
        if (DunyaGorunum.I && goruntu) DunyaGorunum.I.YerlesimSahnesi(-1);
        var o = kok;
        acilis.Kapat(() => { if (o) UnityEngine.Object.Destroy(o); });
    }

    public override void EscIle(SeferArayuz a) => Ayril();

    void Ayril()
    {
        if (Icerde) M.YerlesimdenCik();
        A.Kapat();
        Ses.Cal2("tik", .5f);
    }

    public override void Yenile()
    {
        // icindeyken sahip ya da durum degistiyse sekme gecersiz kalabilir
        for (int i = k.childCount - 1; i >= 2; i--) { var c = k.GetChild(i).gameObject; c.SetActive(false); c.transform.SetParent(null); UnityEngine.Object.Destroy(c); }
        Kur();
    }

    protected override void Kur()
    {
        Ustluk();
        var l = Sekmeler();
        if (!l.Contains(sekme)) sekme = l[0];
        var simge = new Dictionary<string, string> { ["Genel"] = "yer_" + (int)Y.tur, ["Asker topla"] = "ik_asker", ["Pazar"] = "sl_0", ["Ticaret"] = "ik_pazar", ["Görevler"] = "olay_5", ["Garnizon"] = "yapi_3", ["Yapılar"] = "ik_cekic" };
        var ad = l.ToArray();
        UI.Sekmeler(UI.K(k, "sekmeler", 40, 122, 1600, 54), ad, Array.ConvertAll(ad, q => simge[q]), l.IndexOf(sekme), 0, 0, 196, 54, i => { sekme = ad[i]; Yenile(); });
        icerik = UI.Dolu(k, "icerik", 40, 40, 40, 175);
        switch (sekme)
        {
            case "Asker topla": AskerS(); break;
            case "Pazar": PazarS(); break;
            case "Ticaret": TicaretS(); break;
            case "Görevler": GorevS(); break;
            case "Garnizon": GarnizonS(); break;
            case "Yapılar": YapiS(); break;
            default: GenelS(); break;
        }
    }

    List<string> Sekmeler()
    {
        var l = new List<string> { "Genel" };
        if (!Icerde) return l;
        l.Add("Asker topla");
        if (Y.tur == YerTur.Sehir || Y.dukkan.Count > 0) l.Add("Pazar");
        if (Y.tur != YerTur.Kale) l.Add("Ticaret");
        if (Y.tur != YerTur.Kale || Y.teklifler.Count > 0) l.Add("Görevler");
        if (Bizim && Y.tur != YerTur.Koy) l.Add("Garnizon");
        if (Bizim) l.Add("Yapılar");
        return l;
    }

    void Ustluk()
    {
        var u = UI.R(k, "ustluk", new Vector2(0, 1), Vector2.zero, new Vector2(0, 108));
        u.anchorMax = Vector2.one;
        u.sizeDelta = new Vector2(0, 108);
        UI.Gecis(UI.Dolu(u, "golge", 0, -90), new Color(0, 0, 0, .96f));
        var dv = M.D.devletler[Y.devlet];
        Parca.Arma(u, dv.sancak, 40, 14, 84);
        UI.Golge(UI.Y(u, Y.ad, 44, 142, 10, 620, 58, TextAlignmentOptions.Left, UI.Altin, true));
        UI.Golge(UI.Y(u, $"{Parca.YerTurAd[(int)Y.tur]} · {UI.B(dv.ad, Parca.DevletYazi(Y.devlet))}" + (dv.baskent == yer ? " · Başkent" : "") + (Y.bagli >= 0 ? $" · {M.D.yerlesimler[Y.bagli].ad} bölgesi" : ""), 21, 144, 66, 700, 32, TextAlignmentOptions.Left, UI.Krem));
        // sag: kaynaklar ve cikis
        var s = UI.R(u, "sag", Vector2.one, new Vector2(-40, 0), new Vector2(820, 108));
        TextMeshProUGUI D(float x, string sm, string v, Color? c = null) { UI.Simge(s, sm, x, 38, 32, c ?? UI.Altin); var t = UI.Y(s, v, 23, x + 42, 34, 130, 40, TextAlignmentOptions.Left, UI.Krem, true); UI.Golge(t); return t; }
        altinY = D(60, "altin", UI.Sayi(M.O.altin), Color.white);
        erzakY = D(236, "ik_erzak", $"{M.ErzakGun(M.G):0.#} gün");
        int top = 0;
        foreach (var a in M.G.askerler) top += a.Toplam;
        askerY = D(412, "ik_asker", $"{top} / {M.AzamiAsker()}", UI.Mavi);
        UI.D(s, Icerde ? "Ayrıl" : "Uzaklaş", 610, 28, 210, 54, Ayril, DTur.Ana, 23, "ik_geri").name = "dugme Ayrıl";
    }

    // ---------------------------------------------------------------- genel
    void GenelS()
    {
        // sol kart: tanitim ve durum
        var p = UI.P(icerik, 0, 0, 560, 640, "panel", true);
        var t = p.transform;
        YerlesimPanel = p.rectTransform;
        float w = 560 - 48;
        var by = UI.Yaprak(t, 20, 20, 520, 118);
        UI.Y(by, DunyaUret.Yerler[yer].bilgi, 20, 34, 18, 452, 84, TextAlignmentOptions.Center, UI.Murekkep);
        float y = 156;
        void S(string ad, string v, Color? c = null, Func<string> ip = null)
        {
            var q = Parca.Satir(t, ad, v, 24, y, w, c);
            if (ip != null) IpucuBag.Bagla(q.gameObject, ip);
            y += 35;
        }
        S("Nüfus", UI.Sayi(Y.nufus));
        S("Zenginlik", Olcek(Y.zenginlik), Renk(Y.zenginlik), () => "Zengin yerleşim daha çok vergi verir, pazarında daha iyi mal bulunur.");
        S("Sadakat", Olcek(Y.sadakat), Renk(Y.sadakat), () => "Sadakati düşük yerleşimde isyan çıkabilir. Garnizon, görevler ve barış sadakati yükseltir.");
        if (!string.IsNullOrEmpty(Y.uretim)) S("Üretimi", Esyalar.Bul("mal:" + Y.uretim)?.ad ?? "-");
        if (Y.tur != YerTur.Koy)
        {
            S("Garnizon", $"{SeferMotoru.Say(Y.garnizon)} asker");
            S("Savunma gücü", $"{M.SavunmaGucu(yer):0}");
            S("Surlar", $"{Y.yapi[0]}. seviye");
        }
        if (Bizim) S("Günlük vergi", UI.B(UI.Isaretli(M.VergiGeliri(yer)), UI.Yesil));
        else S("Seninle ilişkisi", M.Dusman(MotorKapi.OYUNCU, Y.devlet) ? "Savaşta" : $"{M.D.devletler[Y.devlet].oyuncuIliski:0}", M.Dusman(MotorKapi.OYUNCU, Y.devlet) ? UI.Kirmizi : UI.Krem);
        if (Y.kusatan >= 0) S("Durum", "Kuşatma altında", UI.Kirmizi);
        else if (Y.insaat >= 0) S("İnşaat", $"{Parca.YapiAd[Y.insaat]}: {Parca.Sure(Y.insaatBiter - M.D.saat)}", UI.Altin);

        YerlesimPanel.sizeDelta = new Vector2(560, y + 20);

        // sag: eylemler
        var l = Eylemler();
        const float ew = 560, eh = 82;
        var r = UI.R(icerik, "eylemler", Vector2.one, Vector2.zero, new Vector2(ew, l.Count * (eh + 8)));
        for (int i = 0; i < l.Count; i++)
        {
            var (ad, simge, alt, neden, is_, tehlike) = l[i];
            var c = UI.Resim(UI.K(r, "dugme " + ad, 0, i * (eh + 8), ew, eh), "kart", neden == null ? Color.white : new Color(.66f, .64f, .62f), true, true);
            if (neden == null) UI.Tikla(c, is_, "kart_uzer");
            UI.Simge(c.transform, simge, 22, 19, 44, neden != null ? new Color(.5f, .45f, .38f) : tehlike ? UI.Kirmizi : UI.Altin);
            UI.Y(c.transform, ad, 23, 88, 9, ew - 110, 34, TextAlignmentOptions.Left, neden != null ? UI.Soluk : UI.Krem, true);
            UI.Y(c.transform, neden ?? alt, 17.5f, 88, 43, ew - 110, 28, TextAlignmentOptions.Left, neden != null ? UI.Kirmizi : UI.Soluk);
        }
    }

    static string Olcek(float v) => v < 20 ? "Çok düşük" : v < 40 ? "Düşük" : v < 60 ? "Orta" : v < 80 ? "İyi" : "Çok iyi";
    static Color Renk(float v) => v < 30 ? UI.Kirmizi : v < 50 ? UI.Altin : v < 80 ? UI.Krem : UI.Yesil;

    List<(string ad, string simge, string alt, string neden, Action is_, bool tehlike)> Eylemler()
    {
        var l = new List<(string, string, string, string, Action, bool)>();
        bool dusman = M.Dusman(MotorKapi.OYUNCU, Y.devlet);
        if (Icerde)
        {
            int f = M.ErzakFiyat(yer), enCok = Mathf.Min(200, M.O.altin / Mathf.Max(1, f));
            l.Add(("Erzak al", "ik_erzak", $"Birimi {f} altın · 1 erzak 10 askeri bir gün doyurur", enCok < 1 ? "Altının yetmiyor." : null, () =>
                Kutu.SayiSor("Erzak al", $"Ambarında {M.G.erzak:0} erzak var ({M.ErzakGun(M.G):0.#} gün).", 1, enCok, Mathf.Min(enCok, 20), v => $"Tutar {UI.Sayi(v * f)} altın · {(M.G.erzak + v) / Mathf.Max(.1f, M.GunlukErzak(M.G)):0.#} gün yeter", "Satın al", v => A.Yap(M.ErzakAl(yer, v), "para")), false));
            if (Y.tur == YerTur.Sehir || Y.dukkan.Count > 0)
            {
                int n = 0, tut = 0;
                foreach (var e in M.O.envanter) if (!EsyaBilgi.Mal(Esyalar.Bul(e.id))) { n += e.adet; tut += M.SatisFiyat(yer, e) * e.adet; }
                l.Add(("Bütün ganimeti sat", "altin", $"Kuşanmadığın {n} silah ve zırh: {UI.Sayi(tut)} altın", n == 0 ? "Satılacak silah ya da zırhın yok." : null, () => HepsiniSat(n, tut), false));
            }
            int d8 = M.DinlenBedeli(yer, 8), d24 = M.DinlenBedeli(yer, 24);
            l.Add(("Dinlen: 8 saat", "ik_dinlen", (d8 > 0 ? $"Han {d8} altın · " : "Ücretsiz · ") + "yaralılar ve sen daha çabuk iyileşirsiniz", d8 > M.O.altin ? "Altının yetmiyor." : null, () => A.Yap(M.Dinlen(yer, 8)), false));
            l.Add(("Dinlen: bir gün", "ik_gece", d24 > 0 ? $"Han {d24} altın" : "Ücretsiz", d24 > M.O.altin ? "Altının yetmiyor." : null, () => A.Yap(M.Dinlen(yer, 24)), false));
            if (Y.tur == YerTur.Sehir) l.Add(("Turnuvaya gir", "ik_turnuva", "Üç tur düello. Kendine bahis oynayabilirsin.", M.TurnuvaVar(yer) ? null : "Bugün turnuva yok. Birkaç gün sonra yine gel.", Turnuva, false));
            if (Bizim && M.D.devletler[MotorKapi.OYUNCU].kurulu && Y.tur != YerTur.Koy) l.Add(("Başkent yap", "s_komutan", "Krallığının merkezi burası olsun", M.D.devletler[MotorKapi.OYUNCU].baskent == yer ? "Burası zaten başkentin." : null, () => A.Yap(M.BaskentYap(yer), "muhur"), false));
        }
        if (Bizim && !Icerde && Y.kusatan >= 0) KusatilmisKale(l);
        if (!Bizim && Y.tur != YerTur.Koy)
        {
            string neden = SeferMotoru.Say(M.G.askerler) < 10 ? "Kuşatma için en az 10 sağlam asker gerekir." : Y.kusatan >= 0 ? "Kale zaten kuşatma altında." : null;
            void Is() { if (A.Yap(M.KusatmaBaslat(yer), "boru_hucum")) A.Kapat(); }
            l.Add(("Kuşat", "ik_kusatma", $"Garnizon {SeferMotoru.Say(Y.garnizon)} asker, savunma gücü {M.SavunmaGucu(yer):0} · bizim güç {SeferMotoru.Guc(M.G.askerler):0}", neden, () =>
            {
                if (dusman) Is();
                else Kutu.Onay("Savaş ilanı", $"{Y.ad} kuşatılırsa {M.D.devletler[Y.devlet].ad} ile savaşa girersin.", "Kuşat", Is, "Vazgeç", true);
            }, true));
        }
        if (!Bizim && Y.tur == YerTur.Koy)
            l.Add(("Köyü yağmala", "ik_yagma", "Altın ve erzak getirir; itibarını düşürür, savaş sebebidir", SeferMotoru.Say(M.G.askerler) < 8 ? "Köylüler direnir; en az 8 sağlam asker gerekir." : null, () =>
                Kutu.Onay("Köyü yağmala", $"{Y.ad} yakılıp yıkılacak. İtibarın düşer, {M.D.devletler[Y.devlet].ad} bunu unutmaz.", "Yağmala", () => { if (A.Yap(M.KoyYagmala(yer), "para")) A.Kapat(); }, "Vazgeç", true), true));
        return l;
    }

    /// <summary>Kendi kalemiz kusatilmis ve disaridayiz: iceri girilmez, ama yakinda bekleyen oyuncu hucum baslayinca savunmaya komuta eder.</summary>
    void KusatilmisKale(List<(string, string, string, string, Action, bool)> l)
    {
        Grup k = null;
        foreach (var g in M.D.gruplar) if (g.id == Y.kusatan && !g.silindi) k = g;
        l.Add(("Savunmayı bekle", "yer_1", "Yakında kal: hücum başlayınca savunmaya sen komuta edersin", null, () => { A.Kapat(); DunyaGorunum.dur = false; }, false));
        if (k == null) return;
        int id = k.id;
        l.Add(("Kuşatanlara saldır", "ik_guc", $"{k.ad}: {SeferMotoru.Say(k.askerler)} asker, güç {SeferMotoru.Guc(k.askerler):0} · bizim güç {SeferMotoru.Guc(M.G.askerler):0}", SeferMotoru.Say(M.G.askerler) < 1 ? "Savaşacak sağlam askerin yok." : null, () =>
        {
            A.Kapat();
            SeferMotoru.I?.GitGrup(id);
            DunyaGorunum.dur = false;
        }, true));
    }

    void HepsiniSat(int n, int tut) => Kutu.Onay("Bütün ganimeti sat", $"Kuşanmadığın {n} eşya toplam {UI.Sayi(tut)} altına satılacak. Ticaret mallarına dokunulmaz.", "Hepsini sat", () => A.Yap(M.EsyalariSat(yer), "para"));

    void Turnuva() => Kutu.SayiSor("Turnuva", "Kazanacağına ne kadar güveniyorsun? Bahis üç katıyla döner.", 0, Mathf.Min(300, M.O.altin), Mathf.Min(100, M.O.altin), v => $"Üç turu kazanırsan: {UI.Sayi(M.TurnuvaOdulu(v))} altın", "Meydana çık", v =>
    {
        var c = M.TurnuvaGir(yer, v);
        A.Yap(c, "boru_takip");
        if (c.ok && SeferMotoru.I.bekleyenSavas != null) M.SavasaGir(SeferMotoru.I.bekleyenSavas);
    });
}
