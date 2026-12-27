using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Yeni sefer: karakter, devletler, lordlar, yerlesimler, kamplar ve ilk gruplar. Ayrica asker birligi uretimi.</summary>
public partial class SeferMotoru
{
    /// <summary>Lord kalibi: donanim kimlikleri Tanimlar'dan.</summary>
    class LordT
    {
        public int devlet; public string ad; public Kisilik kisilik; public int seviye; public bool hukumdar;
        public string migfer, govde, bacak, eldiven, binek, kafa, sac, sakal; public string[] silah;
    }

    static LordT L(int dv, string ad, Kisilik k, int sv, string mig, string gov, string bac, string el, string at, string silah, string kafa, string sac,
        string sakal, bool huk = false) =>
        new LordT { devlet = dv, ad = ad, kisilik = k, seviye = sv, hukumdar = huk, migfer = mig, govde = gov, bacak = bac, eldiven = el, binek = at,
            silah = silah.Split(','), kafa = kafa, sac = sac, sakal = sakal };

    static readonly LordT[] Lordlar =
    {
        L(0, "Kral Eberhart", Kisilik.Savunmaci, 12, "kral", "levha", "levha", "celik", "sovalye", "kilic_a,kalkan_a2,kargi_a", "kafa_f", "sac_kisa", "sakal_gur", true),
        L(0, "Kontes Adelheid", Kisilik.Dengeli, 9, "burunluk", "surkot", "zincir", "celik", "sovalye", "kilic_a,kalkan_a,kargi_a", "kafa_e", "sac_orgu", ""),
        L(0, "Baron Gerwin", Kisilik.Savunmaci, 8, "bascinet", "surkot", "levha", "celik", "ova", "cekic,kalkan_a3", "kafa_b", "sac_kisa", "sakal_biyik"),
        L(0, "Kont Ruprecht", Kisilik.Saldirgan, 9, "buyuk", "levha", "levha", "celik", "sovalye", "cift_kilic,kilic_a", "kafa_d", "", "sakal_kisa"),
        L(0, "Şövalye Lothar", Kisilik.Savunmaci, 7, "burunluk", "zincir", "zincir", "deri", "ova", "kilic_a,kalkan_a,arbalet", "kafa_a", "sac_uzun", "sakal_kisa"),
        L(1, "Alpagut Han", Kisilik.Saldirgan, 12, "han", "pul", "pul", "celik", "pullu", "kilic_b,kalkan_b,yay_b,kargi_b", "kafa_f", "sac_topuz", "sakal_pala", true),
        L(1, "Aybars Bey", Kisilik.Saldirgan, 9, "maske", "pul", "pul", "deri", "pullu", "kargi_b,topuz_b,kalkan_b2", "kafa_c", "sac_topuz", "sakal_pala"),
        L(1, "Tolun Hatun", Kisilik.Dengeli, 9, "sivri_lam", "lamel", "pul", "deri", "bozkir", "yay_b,kilic_b", "kafa_e", "sac_orgu", ""),
        L(1, "Sungur Bey", Kisilik.Saldirgan, 8, "sivri", "lamel", "cizme", "deri", "bozkir", "kilic_b,kalkan_b2,cirit", "kafa_d", "sac_uzun", "sakal_biyik"),
        L(1, "Karaca Bey", Kisilik.Dengeli, 7, "sivri", "deri", "cizme", "deri", "bozkir", "yay_b,topuz_b", "kafa_c", "sac_uzun", ""),
        L(2, "Kral Haldor", Kisilik.Tuccar, 12, "c_kral", "c_kurklu", "c_demir", "celik", "kuzey_zirh", "kilic_c,kalkan_c2,kargi_c", "kafa_f", "sac_uzun",
            "sakal_orgu", true),
        L(2, "Jarl Yrsa", Kisilik.Saldirgan, 9, "c_gozluk", "c_ayi", "c_demir", "deri", "kuzey", "balta_c,kalkan_c", "kafa_e", "sac_orgu", ""),
        L(2, "Jarl Sigvard", Kisilik.Dengeli, 9, "c_gozluk", "c_kurklu", "c_demir", "celik", "kuzey_zirh", "uzun_balta_c,kilic_c", "kafa_b", "sac_topuz", "sakal_orgu"),
        L(2, "Jarl Torkel", Kisilik.Tuccar, 8, "c_konik", "c_halka", "c_demir", "deri", "kuzey", "balta_c,kalkan_c2", "kafa_d", "sac_orgu", "sakal_gur"),
        L(2, "Jarl Ingvar", Kisilik.Dengeli, 7, "c_konik", "c_halka", "c_kurk", "deri", "kuzey", "mizrak_c,balta_c", "kafa_a", "sac_uzun", "sakal_gur"),
        L(4, "Kara Rüstem", Kisilik.Savunmaci, 10, "sivri_lam", "zincir", "cizme", "celik", "yok", "cift_balta,kama", "kafa_f", "", "sakal_pala", true)
    };

    // arma sirasi: 0 kule, 1 kurt, 2 kuzgun, 3 capraz kama (SancakUret ile ayni)
    static readonly (string ad, string kisa, string soz, int kultur, Kisilik k, int baskent, float hazine, Sancak s)[] Devletler =
    {
        ("Aldermark Krallığı", "Aldermark", "\"Kule yıkılmaz.\"", 0, Kisilik.Savunmaci, 0, 6000, new Sancak(0, 0, "2B4580", "D6D8DC")),
        ("Boran Hanlığı", "Boran", "\"Kurt geri dönmez.\"", 1, Kisilik.Saldirgan, 1, 5500, new Sancak(0, 1, "8C241F", "DEA645")),
        ("Skarnvik Krallığı", "Skarnvik", "\"Kuzgun önce uçar.\"", 2, Kisilik.Tuccar, 2, 7500, new Sancak(0, 2, "21543D", "DBDED1")),
        ("", "", "\"Sancağımız düşmez.\"", 0, Kisilik.Dengeli, -1, 0, new Sancak()),
        ("Başıbozuklar", "Haydut", "\"Yol bizimdir.\"", 3, Kisilik.Saldirgan, -1, 0, new Sancak(0, 3, "2A2522", "85382A"))
    };

    public static SeferDurum YeniSefer(YeniSeferSecim s)
    {
        s = s ?? new YeniSeferSecim();
        int kr = Mathf.Clamp(s.kultur, 0, 2), z = Mathf.Clamp(s.zorluk, 0, 2);
        int tohum = s.tohum != 0 ? Mathf.Abs(s.tohum) : (int)(DateTime.Now.Ticks / 10000 % 1000000000) + 1;
        var sancak = s.sancak != null ? s.sancak.Kopya() : new Sancak();
        var d = new SeferDurum { kayitAd = string.IsNullOrWhiteSpace(s.kayitAd) ? "Sefer" : s.kayitAd.Trim(), tohum = tohum, zorluk = z, saat = 8 };
        d.oyuncu = KarakterYap(s, kr, z, sancak);
        var once = I;
        d.gruplar.Add(new Grup { id = 0, tur = GrupTur.Oyuncu, devlet = OYUNCU, ad = d.oyuncu.ad, konum = DunyaUret.Baslangic, moral = 70, durum = GrupDurum.Bekle });
        for (int i = 0; i < Devletler.Length; i++)
        {
            var t = Devletler[i];
            d.devletler.Add(new Devlet
            {
                id = i, ad = t.ad, kisa = t.kisa, soz = t.soz, kultur = t.kultur, kisilik = t.k, baskent = t.baskent, hazine = t.hazine, sancak = t.s.Kopya(),
                kurulu = i != OYUNCU, oyuncuIliski = i < 3 ? (i == kr ? 12 : 0) : 0, seferT = 60 + i * 9, sonStrateji = 9 + i * 3
            });
        }
        var biz = d.devletler[OYUNCU];
        biz.kultur = kr;
        biz.sancak = sancak.Kopya();
        biz.hukumdar = d.oyuncu.ad;
        biz.ad = biz.kisa = d.oyuncu.ad + " Beyliği";

        var m = new SeferMotoru(d);
        m.YerlesimleriKur();
        m.LordlariKur();
        m.SavasBaslat(0, 1, null);
        foreach (var (ad, p) in DunyaUret.Kamplar)
        {
            var k = new HaydutKampi { id = d.kamplar.Count, ad = ad, konum = p, guc = 1 };
            AskerUret(k.garnizon, 3, 9 + m.zar.I(0, 5), .25f, m.zar);
            d.kamplar.Add(k);
        }
        m.BaslangicOrdusu(kr);
        m.IlkGruplar();
        foreach (var y in d.yerlesimler) m.TeklifTazele(y);
        m.IlkGorev();
        m.GorunurlukTazele();
        m.olaylar.Clear();
        d.oyuncuGunT = 24 + 7;
        d.havaBiter = 20;
        m.KayitOncesi();
        I = once;
        return d;
    }

    // ------------------------------------------------------------------ oyuncu karakteri
    static Karakter KarakterYap(YeniSeferSecim s, int kr, int z, Sancak sancak)
    {
        var k = new Karakter
        {
            ad = string.IsNullOrWhiteSpace(s.ad) ? "Adsız" : s.ad.Trim(), kafa = s.kafa, sac = s.sac, sakal = s.sakal, sacRenk = s.sacRenk, tenRenk = s.tenRenk,
            kultur = kr, sancak = sancak, altin = new[] { 1500, 1000, 700 }[z], puan = 1
        };
        // gecmis: 0 asker cocugu, 1 avci, 2 at yetistiricisi, 3 tuccar
        switch (s.gecmis)
        {
            case 1: k.yetenek[(int)Yetenek.Okculuk] += 2; break;
            case 2: k.yetenek[(int)Yetenek.Binicilik] += 2; break;
            case 3: k.yetenek[(int)Yetenek.Ticaret] += 2; break;
            default: k.yetenek[(int)Yetenek.YakinDovus]++; k.yetenek[(int)Yetenek.Liderlik]++; break;
        }
        string[] kilic = { "s:kilic_a", "s:kilic_b", "s:kilic_c" }, kalkan = { "s:kalkan_a", "s:kalkan_b2", "s:kalkan_c" }, yay = { "s:yay_a", "s:yay_b", "s:yay_c" };
        string[] mizrak = { "s:mizrak_a", "s:mizrak_b", "s:mizrak_c" }, ciftEl = { "s:cift_kilic", "s:cift_kilic", "s:uzun_balta_c" },
            yedek = { "s:balta_a", "s:balta_b", "s:balta_c" };
        switch (s.baslangicSeti)
        {
            case 1: k.kusanilan[0] = new Esya(yay[kr]); k.kusanilan[1] = new Esya(kilic[kr], 0); break;
            case 2: k.kusanilan[0] = new Esya(mizrak[kr]); k.kusanilan[1] = new Esya(yedek[kr], 0); k.kusanilan[2] = new Esya(kalkan[kr], 0); break;
            case 3: k.kusanilan[0] = new Esya(ciftEl[kr]); k.kusanilan[1] = new Esya(yedek[kr], 0); break;
            default: k.kusanilan[0] = new Esya(kilic[kr]); k.kusanilan[1] = new Esya(kalkan[kr]); break;
        }
        k.kusanilan[Karakter.MIGFER] = new Esya(new[] { "m:kukuleta", "m:kurk", "m:c_kurt" }[kr]);
        k.kusanilan[Karakter.GOVDE] = new Esya(new[] { "g:gambeson", "g:kaftan", "g:c_yun" }[kr], kr == 0 ? 0 : 1);
        k.kusanilan[Karakter.BACAK] = new Esya(new[] { "b:cizme", "b:cizme", "b:c_kurk" }[kr]);
        k.kusanilan[Karakter.ELDIVEN] = new Esya("e:deri");
        k.kusanilan[Karakter.BINEK] = new Esya(new[] { "a:ova", "a:bozkir", "a:kuzey" }[kr]);
        return k;
    }

    void BaslangicOrdusu(int kr)
    {
        var g = OyuncuGrup;
        string on = new[] { "a", "b", "c" }[kr];
        Ekle(g.askerler, on + "_acemi", 7, 0, 40);
        Ekle(g.askerler, new[] { "a_piyade", "b_akinci", "c_piyade" }[kr], 3);
        Ekle(g.askerler, new[] { "a_okcu", "b_okcu", "c_avci" }[kr], 2);
        g.erzak = Mathf.Ceil(GunlukErzak(g) * 6);
    }

    // ------------------------------------------------------------------ yerlesimler
    void YerlesimleriKur()
    {
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            var t = DunyaUret.Yerler[i];
            var y = new Yerlesim
            {
                id = i, tur = t.tur, ad = t.ad, devlet = t.devlet, ilkDevlet = t.devlet, kultur = t.kultur, konum = t.p, bagli = t.bagli, uretim = t.uretim,
                nufus = t.tur == YerTur.Sehir ? 3000 : t.tur == YerTur.Kale ? 650 : 380, zenginlik = t.tur == YerTur.Sehir ? 60 : 48, sadakat = 68,
                erzak = t.tur == YerTur.Koy ? 20 : 60, gunT = d.saat + i * 24f / DunyaUret.Yerler.Length + .5f, sonFetih = -10000, yagmaT = -10000
            };
            d.yerlesimler.Add(y);
            if (i == KARGAYUVA)
            {
                y.zenginlik = 30;
                y.nufus = 420;
                y.yapi[(int)Yapi.Sur] = y.yapi[(int)Yapi.Kapi] = 1;
                KargayuvaGarnizonu(y);
            }
            else if (t.tur != YerTur.Koy)
            {
                AskerUret(y.garnizon, y.kultur, GarnizonHedef(y), .42f, zar);
                y.yapi[(int)Yapi.Sur] = t.tur == YerTur.Sehir ? 1 : zar.I(0, 2);
                y.yapi[(int)Yapi.Kapi] = zar.I(0, 2);
                y.yapi[(int)Yapi.Ambar] = t.tur == YerTur.Sehir ? 1 : 0;
            }
            foreach (var (mal, _, _, _) in Esyalar.Mallar) y.stok[mal] = DengeStok(y, mal);
            HavuzTazele(y);
            DukkanDoldur(y);
            if (t.tur == YerTur.Sehir) y.turnuvaT = 26 + zar.A(0, 60);
        }
    }

    public const int KARGAYUVA = 9;

    void KargayuvaGarnizonu(Yerlesim y)
    {
        int n = Mathf.RoundToInt((35 + zar.I(0, 4)) * (d.zorluk == 0 ? .9f : 1));
        y.garnizon.Clear();
        int ust = Mathf.RoundToInt(n * .40f), orta = Mathf.RoundToInt(n * .46f);
        Ekle(y.garnizon, "h_yamak", ust);
        Ekle(y.garnizon, "h_pusucu", orta * 2 / 5);
        Ekle(y.garnizon, "h_haydut", orta * 2 / 5);
        Ekle(y.garnizon, "h_kazikli", orta - orta * 2 / 5 * 2);
        Ekle(y.garnizon, "h_serseri", n - ust - orta);
    }

    // ------------------------------------------------------------------ lordlar
    void LordlariKur()
    {
        foreach (var t in Lordlar)
        {
            var l = new Lord
            {
                id = d.lordlar.Count, devlet = t.devlet, kultur = t.devlet == HAYDUT ? 3 : t.devlet, ad = t.ad, kisilik = t.kisilik, seviye = t.seviye,
                    hukumdar = t.hukumdar,
                migfer = t.migfer, govde = t.govde, bacak = t.bacak, eldiven = t.eldiven, binek = t.binek, silah = t.silah, kafa = t.kafa, sac = t.sac, sakal = t.sakal
            };
            d.lordlar.Add(l);
            if (l.hukumdar) d.devletler[l.devlet].hukumdar = l.ad;
            if (l.devlet == HAYDUT) continue;                                          // Kara Rustem kaleden cikmaz
            LordGrubuKur(l, 30 + zar.I(0, 12) + (l.hukumdar ? 10 : 0));
        }
    }

    /// <summary>Lorda kendi topraklarinda yeni birlik verir. Yeri yoksa null.</summary>
    Grup LordGrubuKur(Lord l, int asker, int yer = -1)
    {
        if (yer < 0) yer = LordYurdu(l);
        if (yer < 0) return null;
        var y = Yer(yer);
        var g = new Grup
        {
            id = d.sonrakiId++, tur = GrupTur.Lord, devlet = l.devlet, lord = l.id, ad = l.ad, konum = y.konum, yerlesim = yer, durum = GrupDurum.Yerlesimde,
            moral = 65, erzak = 8, ev = yer, dogum = d.saat, sonKarar = d.saat + zar.A(.2f, 6), gunT = d.saat + zar.A(4, 24)
        };
        AskerUret(g.askerler, l.kultur, asker, LordKalite(l), zar);
        d.gruplar.Add(g);
        l.grup = g.id;
        l.donus = 0;
        return g;
    }

    static float LordKalite(Lord l) => Mathf.Clamp(.26f + l.seviye * .02f, .2f, .6f);

    /// <summary>Lordun dogal ussu: kalelere sirayla dagitilir, hukumdar baskentte.</summary>
    int LordYurdu(Lord l)
    {
        var v = d.devletler[l.devlet];
        if (l.hukumdar && v.baskent >= 0 && Yer(v.baskent).devlet == v.id && Yer(v.baskent).kusatan < 0) return v.baskent;
        int n = 0, sec = -1;
        foreach (var y in d.yerlesimler) if (y.devlet == v.id && y.tur != YerTur.Koy && y.kusatan < 0) n++;
        if (n == 0) return -1;
        int hedef = l.id % n;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != v.id || y.tur == YerTur.Koy || y.kusatan >= 0) continue;
            sec = y.id;
            if (hedef-- == 0) break;
        }
        return sec;
    }

    // ------------------------------------------------------------------ ilk gruplar
    void IlkGruplar()
    {
        // Rosenbach cevresinde iki zayif cete: ilk savas birkac dakika icinde bulunabilsin
        HaydutGrubu(new Vector2(302, 300), 7, 0, "Aç serseriler").dogum = d.saat + 48;
        HaydutGrubu(new Vector2(232, 196), 8, 0, "Yol kesiciler").dogum = d.saat + 48;
        for (int k = 0; k < d.kamplar.Count; k++) HaydutGrubu(d.kamplar[k].konum + new Vector2(zar.A(-20, 20), zar.A(-20, 20)), 8 + zar.I(0, 5), k);
        HaydutGrubu(Yer(KARGAYUVA).konum + new Vector2(-24, -14), 11, -1, "Rüstem'in adamları");
        for (int i = 0; i < 3; i++) KervanCikar(i);
        for (int i = 0; i < 4; i++) KoyluCikar(Yer(10 + i * 3));
    }

    /// <summary>Ilk gorev hep Rosenbach'ta ve kolay: yakindaki cete.</summary>
    void IlkGorev()
    {
        var y = Yer(10);
        y.teklifler.Clear();
        TeklifEkle(y, GorevTur.HaydutAvi);
        TeklifEkle(y, GorevTur.ErzakUlastir);
        y.teklifT = d.saat + 60;
    }

    // ------------------------------------------------------------------ asker birligi uretimi
    static readonly float[][] KulturSinif =     // hafif+agir piyade, mizrakli, okcu, suvari+atli okcu
    {
        new[] { .44f, .24f, .22f, .10f }, new[] { .22f, .16f, .26f, .36f }, new[] { .54f, .20f, .18f, .08f }, new[] { .56f, .16f, .20f, .08f }
    };
    static readonly Dictionary<int, List<AskerT>> kademeler = new Dictionary<int, List<AskerT>>();

    static int SinifKume(Sinif s) => s == Sinif.Mizrakli ? 1 : s == Sinif.Okcu ? 2 : s == Sinif.Suvari || s == Sinif.AtliOkcu ? 3 : 0;

    static List<AskerT> Kademe(int kultur, int kademe)
    {
        int a = kultur * 10 + kademe;
        if (kademeler.TryGetValue(a, out var l)) return l;
        l = new List<AskerT>();
        foreach (var t in Askerler.Hepsi) if (t.kultur == kultur && t.kademe == kademe) l.Add(t);
        return kademeler[a] = l;
    }

    /// <summary>Kulturun agirliklarina gore rastgele bir tur secer.</summary>
    static AskerT TurSec(int kultur, int kademe, Zar z)
    {
        var l = Kademe(kultur, kademe);
        if (l.Count == 0) l = Kademe(kultur, Mathf.Max(1, kademe - 1));
        float t = 0;
        foreach (var a in l) t += KulturSinif[kultur][SinifKume(a.sinif)] + .02f;
        t *= z.F();
        foreach (var a in l)
        {
            t -= KulturSinif[kultur][SinifKume(a.sinif)] + .02f;
            if (t <= 0) return a;
        }
        return l[l.Count - 1];
    }

    /// <summary>Yigin listesine asker ekler. kalite 0-1: ust kademe orani.</summary>
    public static void AskerUret(List<AskerYigin> l, int kultur, int adet, float kalite, Zar z)
    {
        kultur = Mathf.Clamp(kultur, 0, 3);
        for (int i = 0; i < adet; i++)
        {
            float r = z.F(), k4 = kalite * kalite * kalite * .30f, k3 = kalite * kalite * .62f, k2 = kalite * .95f;
            int kd = r < k4 ? 4 : r < k4 + k3 ? 3 : r < k4 + k3 + k2 ? 2 : 1;
            if (kultur == 3 && kd == 4) kd = 3;
            Ekle(l, TurSec(kultur, kd, z).id, 1);
        }
    }

    /// <summary>Yapay zeka askerlerinin yetismesi: n rastgele asker bir ust kademeye cikar.</summary>
    static int Terfi(List<AskerYigin> l, int n, Zar z)
    {
        int yapilan = 0;
        for (int deneme = 0; deneme < n * 3 && yapilan < n && l.Count > 0; deneme++)
        {
            var a = l[z.I(0, l.Count)];
            var t = Askerler.Bul(a.tip);
            if (a.saglam <= 0 || t == null || t.yukselt.Length == 0) continue;
            string yeni = t.yukselt[z.I(0, t.yukselt.Length)];
            Cikar(l, a, 1);
            Ekle(l, yeni, 1);
            yapilan++;
        }
        return yapilan;
    }
}
