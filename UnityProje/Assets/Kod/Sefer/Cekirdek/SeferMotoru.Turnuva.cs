using System;
using UnityEngine;

/// <summary>Sehir turnuvalari: uc tur duello. Her turun girdisi bekleyenSavas'ta durur; SavasBitti siradaki turu kurar.</summary>
public partial class SeferMotoru
{
    const float TURNUVA_SURE = 48;
    public const int TURNUVA_AZAMI_BAHIS = 300;
    static readonly string[][] TurnuvaAd =
    {
        new[] { "Genç Volkmar", "Silahtar Dietlind", "Demir Bilek Ansgar", "Kılıç Ustası Reinold", "Gece Nöbetçisi Uta" },
        new[] { "Çevik Tuğrul", "Pala Ustası Bengü", "Güreşçi Yağmur", "Kırık Diş Toygar", "Bozkır Yeli Aysun" },
        new[] { "Uzun Eirik", "Balta Dansçısı Solveig", "Sessiz Ulf", "Buz Yumruk Hakon", "Kızıl Astrid" }
    };

    public bool TurnuvaVar(int yer)
    {
        var y = Yer(yer);
        return y != null && y.tur == YerTur.Sehir && y.kusatan < 0 && d.saat >= y.turnuvaT && d.saat <= y.turnuvaT + TURNUVA_SURE && Girilir(y, out _);
    }

    /// <summary>Kazanilirsa eline gececek toplam altin.</summary>
    public int TurnuvaOdulu(int bahis) => 180 + 12 * d.oyuncu.seviye + bahis * 3;

    public Cevap TurnuvaGir(int yer, int bahis)
    {
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Şimdi olmaz.");
        if (Yer(yer) == null || OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Turnuva için şehirde olmalısın.");
        if (!TurnuvaVar(yer)) return Cevap.Hayir("Bu şehirde şu an turnuva yok.");
        if (bahis < 0 || bahis > TURNUVA_AZAMI_BAHIS) return Cevap.Hayir($"Bahis 0 ile {TURNUVA_AZAMI_BAHIS} arasında olmalı.");
        if (d.oyuncu.altin < bahis) return Cevap.Hayir("Altının yetmiyor.");
        if (d.oyuncu.can < .35f) return Cevap.Hayir("Yaraların ağır; önce dinlen.");
        d.oyuncu.altin -= bahis;
        d.turnuvaYer = yer;
        d.turnuvaTur = 1;
        d.turnuvaBahis = bahis;
        Yer(yer).turnuvaT = d.saat + 24 * zar.A(5, 9);
        bekleyenSavas = TurnuvaGirdi();
        d.rastgele = zar.s;
        return Cevap.Tamam($"Turnuva başlıyor. Ödül: {TurnuvaOdulu(bahis)} altın.");
    }

    SavasGirdi TurnuvaGirdi()
    {
        var y = Yer(d.turnuvaYer);
        int t = d.turnuvaTur, kr = t == 2 ? zar.I(0, 3) : y.kultur, i = zar.I(0, 5);
        var g = new SavasGirdi { tur = SavasTur.Turnuva, sahne = "Talim",
            baslik = $"{y.ad} turnuvası: {(t == 1 ? "birinci tur" : t == 2 ? "ikinci tur" : "final")}", yerAd = y.ad, gunSaati = 14, oyuncu = d.oyuncu,
            turnuvaTur = t, turnuvaRakip = i, azami = 1 };
        string[] mig = { "ketil,burunluk,bascinet", "kurk,sivri,sivri_lam", "c_kurt,c_konik,c_gozluk" }, gov = { "gambeson,zincir,surkot", "kaftan,deri,lamel",
            "c_yun,c_halka,c_kurklu" }, bac = { "cizme,zincir,zincir", "salvar,cizme,pul", "c_kurk,c_kurk,c_demir" };
        string[][] silah = { new[] { "balta_a,kalkan_a", "kilic_a,kalkan_a2", "cift_kilic" }, new[] { "balta_b,kalkan_b2", "kilic_b,kalkan_b",
            "topuz_b,kalkan_b" }, new[] { "balta_c,kalkan_c", "kilic_c,kalkan_c", "uzun_balta_c" } };
        string ad = TurnuvaAd[kr][i];
        bool kadin = ad.EndsWith("Dietlind") || ad.EndsWith("Uta") || ad.EndsWith("Bengü") || ad.EndsWith("Aysun") || ad.EndsWith("Solveig") || ad.EndsWith("Astrid");
        g.taraf[0] = new TarafGirdi { devlet = OYUNCU, ad = d.oyuncu.ad, sancak = d.oyuncu.sancak.Kopya(), kultur = d.oyuncu.kultur, saldiran = true };
        g.taraf[1] = new TarafGirdi
        {
            devlet = y.devlet, ad = ad, sancak = d.devletler[y.devlet].sancak.Kopya(), kultur = kr,
            komutan = new Lord
            {
                id = -1, devlet = y.devlet, kultur = kr, ad = ad, seviye = 2 + t * 3 + d.oyuncu.seviye / 3, migfer = mig[kr].Split(',')[t - 1],
                    govde = gov[kr].Split(',')[t - 1], bacak = bac[kr].Split(',')[t - 1],
                eldiven = "deri", binek = "yok", silah = silah[kr][t - 1].Split(','), kafa = kadin ? "kafa_e" : "kafa_b", sac = kadin ? "sac_orgu"
                    : "sac_kisa", sakal = kadin ? "" : "sakal_kisa"
            }
        };
        return g;
    }

    SavasOzet TurnuvaSonuc(SavasSonuc s)
    {
        var o = d.oyuncu;
        var y = Yer(d.turnuvaYer);
        var oz = new SavasOzet { kazandi = s.kazandi };
        o.can = Mathf.Max(.55f, Mathf.Min(o.can, s.oyuncuCan + .4f));                  // korunmus silahlar: agir yara yok
        if (!s.kazandi)
        {
            oz.baslik = "Turnuvada elendin";
            oz.metin = d.turnuvaBahis > 0 ? $"{d.turnuvaBahis} altınlık bahsin yandı." : "Halk yine de adını duydu.";
            oz.xp = 10 * d.turnuvaTur;
            d.turnuvaYer = -1;
        }
        else if (d.turnuvaTur < 3)
        {
            oz.xp = 20 + 10 * d.turnuvaTur;
            oz.baslik = d.turnuvaTur == 1 ? "Birinci tur senin" : "Finaldesin";
            oz.metin = "Sıradaki rakip meydana çıkıyor.";
            d.turnuvaTur++;
            bekleyenSavas = TurnuvaGirdi();
        }
        else
        {
            int odul = TurnuvaOdulu(d.turnuvaBahis);
            oz.xp = 70;
            oz.altin = odul;
            oz.itibar = 4;
            oz.baslik = "Turnuva şampiyonu!";
            oz.metin = $"{Dil.In(y != null ? y.ad : "Şehir")} meydanında adın haykırılıyor.";
            o.altin += odul;
            o.toplamKazanc += odul;
            o.turnuva++;
            ItibarVer(4);
            if (y != null) IliskiDegistir(y.devlet, 4);
            Duyur(OlayTur.Iyi, $"{d.oyuncu.ad} {(y != null ? y.ad + " turnuvasını" : "turnuvayı")} kazandı: {odul} altın.", y != null ? y.konum : (Vector2?)null,
                "zafer");
            d.turnuvaYer = -1;
        }
        oz.seviyeAtladi = XpVer(oz.xp);
        d.rastgele = zar.s;
        return oz;
    }
}
