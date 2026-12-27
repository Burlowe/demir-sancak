using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Sefer koprusu testleri: haritadan gelebilecek her savas turu icin girdi kurar, biten savasin muhasebesini kesin olarak denetler.</summary>
public partial class OtoTest
{
    static Dictionary<string, int>[] beklenen;

    static SavasGirdi SeferGirdisi(string ad)
    {
        var g = new SavasGirdi { oyuncu = DenemeKarakteri(), gunSaati = Ondalik("saat", 14), hava = Tam("hava", 0), azami = Tam("azami", 110) };
        int n = Tam("asker", 50);
        g.taraf[0] = Taraf(3, "Oyuncunun ordusu", 0, new Sancak(1, 0, "7A1F2B", "E3C071"), false);
        g.taraf[1] = Taraf(1, "Boran Hanlığı", 1, new Sancak(0, 1, "8C241F", "DEA645"), true);
        Yigin(g.taraf[0], n, "a_muhafiz:2,a_agir:3,a_mizrak:3,a_piyade:4,a_arbalet:3,a_suvari:2,a_acemi:2");
        Yigin(g.taraf[1], n, "b_pullu:1,b_lamel:3,b_mizrak:3,b_akinci:4,b_okcu:3,b_kurt:2,b_firtina:2,b_acemi:2");
        g.taraf[1].komutan = DenemeLordu(1);
        if (ad.Contains("orman")) g.sahne = "Orman";
        else if (ad.Contains("karisik"))
        {
            g.taraf[0].askerler.Clear();
            g.taraf[1].askerler.Clear();
            Yigin(g.taraf[0], n, "a_muhafiz:1,b_okcu:2,c_piyade:3,c_kardes:2,b_firtina:2,a_mizrak:2,h_haydut:2");
            Yigin(g.taraf[1], n, "c_kuzgun:2,c_uzunbalta:2,c_mizrak:3,c_avci:3,c_suvari:2,c_piyade:4");
            g.taraf[1].kultur = 2;
            g.taraf[1].sancak = new Sancak(0, 2, "21543D", "DBDED1");
            g.taraf[1].komutan = DenemeLordu(2);
            g.sahne = "Kar";
        }
        else if (ad.Contains("kalesavun"))
        {
            g.tur = SavasTur.KaleSavunma;
            g.sahne = "KaleKuzey";
            g.yapi = new[] { 2, 2, 1, 0, 0 };
            g.taraf[0].askerler.Clear();
            Yigin(g.taraf[0], Mathf.RoundToInt(n * .62f), "a_muhafiz:2,a_agir:3,a_mizrak:3,a_piyade:4,a_arbalet:5");
        }
        else if (ad.Contains("kale"))
        {
            g.tur = SavasTur.KaleSaldiri;
            g.sahne = "KaleBozkir";
            g.yapi = new[] { 1, 1, 1, 0, 0 };
            g.taraf[1].askerler.Clear();
            Yigin(g.taraf[1], Mathf.RoundToInt(n * .62f), "b_pullu:1,b_lamel:3,b_mizrak:3,b_akinci:4,b_okcu:5");
        }
        else if (ad.Contains("kademe"))
        {
            // esit sayida usta ve acemi
            g.taraf[0].askerler.Clear();
            g.taraf[1].askerler.Clear();
            P("bizde", out var a0);
            P("onlarda", out var a1);
            Yigin(g.taraf[0], n, a0 ?? "a_muhafiz:3,a_kapibey:2");
            Yigin(g.taraf[1], n, a1 ?? "a_acemi:1");
            g.taraf[1].komutan = null;
        }
        else if (ad.Contains("kamp")) Haydut(g, SavasTur.KampBaskini, "Kamp", n);
        else if (ad.Contains("koy")) Haydut(g, SavasTur.KoySavunma, "Koy", n);
        else if (ad.Contains("turnuva"))
        {
            g.tur = SavasTur.Turnuva;
            g.turnuvaTur = Tam("tur", 1);
            g.turnuvaRakip = Tam("rakipno", 4);
            g.taraf[0].askerler.Clear();
            g.taraf[1].askerler.Clear();
            g.taraf[1].komutan = null;
        }
        g.baslik = ad;
        beklenen = new[] { Say(g.taraf[0]), Say(g.taraf[1]) };
        return g;
    }

    static Dictionary<string, int> Say(TarafGirdi t)
    {
        var d = new Dictionary<string, int>();
        foreach (var a in t.askerler)
        {
            d.TryGetValue(a.tip, out int n);
            d[a.tip] = n + a.saglam;
        }
        return d;
    }

    static void Haydut(SavasGirdi g, SavasTur tur, string sahne, int n)
    {
        g.tur = tur;
        g.sahne = sahne;
        var t = g.taraf[1] = Taraf(4, "Başıbozuklar", 3, new Sancak(0, 3, "2A2522", "85382A"), tur == SavasTur.KoySavunma);
        Yigin(t, n, "h_serseri:4,h_haydut:4,h_kazikli:2,h_pusucu:3,h_yamak:1,h_atli:1");
        t.komutan = null;
    }

    static TarafGirdi Taraf(int devlet, string ad, int kultur, Sancak s, bool saldiran) =>
        new TarafGirdi { devlet = devlet, ad = ad, kultur = kultur, sancak = s, saldiran = saldiran, moral = 60 };

    /// <summary>"tip:pay,..." tarifini toplam n askere dagitir.</summary>
    static void Yigin(TarafGirdi t, int n, string tarif)
    {
        var l = tarif.Split(',').Select(x => x.Split(':')).Select(x => (tip: x[0], pay: int.Parse(x[1]))).ToList();
        int top = l.Sum(x => x.pay);
        int kalan = n;
        for (int k = 0; k < l.Count; k++)
        {
            int a = k == l.Count - 1 ? kalan : Mathf.RoundToInt(n * l[k].pay / (float)top);
            a = Mathf.Clamp(a, 0, kalan);
            kalan -= a;
            if (a > 0) t.askerler.Add(new AskerYigin(l[k].tip, a));
        }
    }

    static Karakter DenemeKarakteri()
    {
        var k = new Karakter { ad = "Alp", kultur = 0, can = .8f, sancak = new Sancak(1, 0, "7A1F2B", "E3C071") };
        k.yetenek = new[] { 3, 2, 2, 4, 0, 3 };
        k.kusanilan[Karakter.SILAH1] = new Esya("s:kilic_a", 3);
        k.kusanilan[Karakter.SILAH2] = new Esya("s:kalkan_a", 2);
        k.kusanilan[Karakter.SILAH3] = new Esya("s:yay_a", 1);
        k.kusanilan[Karakter.MIGFER] = new Esya("m:burunluk", 1);
        k.kusanilan[Karakter.GOVDE] = new Esya("g:zincir", 2);
        k.kusanilan[Karakter.BACAK] = new Esya("b:cizme", 1);
        k.kusanilan[Karakter.BINEK] = new Esya("a:ova", 1);
        return k;
    }

    static Lord DenemeLordu(int kr) => kr == 2
        ? new Lord { id = 7, ad = "Jarl Hrodvar", kultur = 2, seviye = 8, kisilik = Kisilik.Dengeli, migfer = "c_gozluk", govde = "c_ayi", bacak = "c_demir", eldiven = "deri", binek = "kuzey_zirh", silah = new[] { "balta_c", "kalkan_c2", "kargi_c" }, kafa = "kafa_b", sac = "sac_orgu", sakal = "sakal_orgu" }
        : new Lord { id = 5, ad = "Noyan Temür", kultur = 1, seviye = 9, kisilik = Kisilik.Saldirgan, migfer = "sivri_lam", govde = "pul", bacak = "pul", eldiven = "deri", binek = "pullu", silah = new[] { "kilic_b", "kalkan_b", "kargi_b" }, kafa = "kafa_c", sac = "sac_topuz", sakal = "sakal_pala" };

    // ---------------------------------------------------------------- muhasebe
    void SonucDenetle(Savas s)
    {
        var r = SavasKopru.Topla(s);
        bool turnuva = s.ozetTur == SavasTur.Turnuva;
        for (int t = 0; t < 2 && !turnuva; t++) TarafDenetle(s, r, t);
        T("sure ve sonuc", r.sure > 1 && r.kazandi == s.kazandi && r.cekildi == s.cekildi, $"{r.sure:F0} sn kazandi {r.kazandi} cekildi {r.cekildi}");
        bool dustu = !s.ilkOyuncu.Canli;
        T("oyuncunun cani", r.oyuncuDustu == dustu && r.oyuncuCan >= 0 && r.oyuncuCan <= 1, $"{r.oyuncuCan:F2} dustu {r.oyuncuDustu} devirdigi {r.oyuncuDevirdigi}");
        var k = s.ordular[1];
        if (k.komutanIlk) T("dusman komutani", r.dusmanKomutanDustu == (!k.komutan || !k.komutan.Canli), $"dustu {r.dusmanKomutanDustu}");
        if (s.kusatma) T("kapi durumu", r.kapiKirildi == (s.harita.kapi.Kirik ? 1 : 0), r.kapiKirildi.ToString());
        if (turnuva)
        {
            T("turnuva rakibi", s.ordular[1].hepsi.Count == 1 && s.ordular[0].hepsi.Count == 1, $"{k.komutan.ad} beceri {k.komutan.birim.beceri:F2} can {k.komutan.canMax:F0} zirh {k.komutan.zGovde:F0}");
            return;
        }
        T("sancak rengi taraftan", s.ordular[0].sancak.renkA == "7A1F2B", s.ordular[0].sancak.renkA);
        T("kart sayisi", s.ordular[0].birlikler.Count(b => b.bas > 0) <= 8, s.ordular[0].birlikler.Count.ToString());
        if (Var_("cekil")) T("cekilme", r.cekildi && !r.kazandi, $"artci {s.artci}");
        int azami = MacAyar.I.sefer.azami;
        for (int t = 0; t < 2; t++)
        {
            int n = beklenen[t].Values.Sum();
            if (n > azami) T($"taraf {t} takviye", s.ordular[t].takviyeNo > 0 || s.ordular[t].Kalan > azami * .8f, $"grup {s.ordular[t].takviyeNo} kalan yedek {s.ordular[t].yedek}");
        }
    }

    void TarafDenetle(Savas s, SavasSonuc r, int t)
    {
        var yedek = new Dictionary<string, int>();
        foreach (var y in s.ordular[t].YedekTurleri())
        {
            yedek.TryGetValue(y, out int n);
            yedek[y] = n + 1;
        }
        bool tamam = true;
        int giren = 0;
        int olen = 0;
        int yarali = 0;
        int kacan = 0;
        int devirdi = 0;
        string fark = "";
        foreach (var e in beklenen[t])
        {
            r.kayip[t].TryGetValue(e.Key, out var k);
            k ??= new KayipT();
            yedek.TryGetValue(e.Key, out int yd);
            int ayakta = s.ordular[t].hepsi.Count(q => q.seferTip == e.Key && q.Canli && !(q.yz != null && q.yz.kaciyor));
            bool ok = k.giren + yd == e.Value && k.giren == k.olen + k.yarali + k.kacan + ayakta;
            if (!ok) fark += $" {e.Key}: beklenen {e.Value} giren {k.giren}+{yd} olen {k.olen} yarali {k.yarali} kacan {k.kacan} ayakta {ayakta};";
            tamam &= ok;
            giren += k.giren;
            olen += k.olen;
            yarali += k.yarali;
            kacan += k.kacan;
            devirdi += k.devirdigi;
        }
        tamam &= r.kayip[t].Keys.All(x => beklenen[t].ContainsKey(x));
        T($"taraf {t} tur tur muhasebe", tamam, $"giren {giren} olen {olen} yarali {yarali} kacan {kacan} devirdigi {devirdi}{fark}");
        var ky = s.kayit;
        int d = 1 - t;
        int dusen = ky.Dusen(t) + ky.tipsizDusen[t];
        int deviren = ky.Deviren(d) + ky.tipsizDeviren[d] + (d == 0 ? ky.oyuncuDevirdigi : 0) + ky.sahipsizDusen[t];
        T($"taraf {t} dusen = karsinin devirdigi", dusen == deviren, $"{dusen} = {deviren}");
        if (olen + yarali >= 10)
        {
            float o = olen / (float)(olen + yarali);
            T($"taraf {t} olu/yarali orani", Mathf.Abs(o - SavasKayit.OlumOrani) < .11f, o.ToString("F2"));
        }
    }
}
