using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Oyuncunun birligi: sinir, maas, erzak, moral, asker toplama, gelistirme, garnizon, yetenek ve seviye.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ sinir
    int KrallikSinirEk()
    {
        int n = KrallikVar ? 8 : 0;
        foreach (var y in d.yerlesimler) if (y.devlet == OYUNCU) n += y.tur == YerTur.Sehir ? 12 : y.tur == YerTur.Kale ? 6 : 0;
        return n;
    }
    int ItibarSinirEk() => Mathf.Clamp(Mathf.FloorToInt(d.oyuncu.itibar / 4), 0, 20);

    /// <summary>Oyuncunun yaninda tasiyabilecegi en cok asker (yaralilar dahil).</summary>
    public int AzamiAsker() => 40 + 3 * d.oyuncu.seviye + 7 * Yt(Yetenek.Liderlik) + ItibarSinirEk() + KrallikSinirEk();

    public string AzamiAskerAciklama()
    {
        var b = new StringBuilder("Taban 40");
        b.Append($"\nSeviye {d.oyuncu.seviye}: +{3 * d.oyuncu.seviye}");
        if (Yt(Yetenek.Liderlik) > 0) b.Append($"\nLiderlik {Yt(Yetenek.Liderlik)}: +{7 * Yt(Yetenek.Liderlik)}");
        if (ItibarSinirEk() > 0) b.Append($"\nİtibar: +{ItibarSinirEk()}");
        if (KrallikSinirEk() > 0) b.Append($"\n{(KrallikVar ? "Krallık ve topraklar" : "Topraklar")}: +{KrallikSinirEk()}");
        return b.ToString();
    }

    public int GarnizonSiniri(int yer)
    {
        var y = Yer(yer);
        if (y == null) return 0;
        if (y.tur == YerTur.Koy) return 12;
        return (y.tur == YerTur.Sehir ? 80 : 50) + 20 * y.yapi[(int)Yapi.Kisla];
    }

    // ------------------------------------------------------------------------------------------ gider
    /// <summary>AskerT.maas degerine uygulanan zorluk carpani (arayuz: bir askerin gunlugu = maas * MaasK).</summary>
    public float MaasK => ZorlukMaas[Zorluk];
    const float GARNIZON_MAAS = .5f;                                // garnizondaki asker yari maas alir

    static float HamMaas(List<AskerYigin> l) { float m = 0; foreach (var a in l) m += a.Toplam * Askerler.Bul(a.tip).maas; return m; }

    public float GunlukMaas(Grup g)
    {
        float m = HamMaas(g.askerler);
        return g.tur == GrupTur.Oyuncu ? m * ZorlukMaas[Zorluk] : m;
    }

    /// <summary>Oyuncunun yerlesimlerindeki garnizonlarin gunluk maasi.</summary>
    public float GarnizonMaasi(int devlet)
    {
        float m = 0;
        foreach (var y in d.yerlesimler) if (y.devlet == devlet) m += HamMaas(y.garnizon) * GARNIZON_MAAS;
        return devlet == OYUNCU ? m * ZorlukMaas[Zorluk] * .7f : m;                 // kale halki yemegi ve yatagi karsilar
    }

    public float GunlukErzak(Grup g) => (SayTum(g.askerler) + (g.tur == GrupTur.Oyuncu ? 1 : 0)) / 10f;
    public float ErzakGun(Grup g) { float t = GunlukErzak(g); return t <= 0 ? 99 : g.erzak / t; }

    // ------------------------------------------------------------------------------------------ surekli bakim: erzak, iyilesme, moral
    void OyuncuBakim(Grup g, float dt)
    {
        float once = g.erzak;
        g.erzak = Mathf.Max(0, g.erzak - GunlukErzak(g) * dt / 24);
        if (once > 0 && g.erzak <= 0) Bildir(OlayTur.Kotu, "Erzak bitti! Askerler aç yürüyor; moral düşüyor.", g.konum, "yenilgi");
        float hedef = MoralHedef(g);
        g.moral += (hedef - g.moral) * Mathf.Min(1, dt * (hedef < g.moral ? .05f : .035f));
        bool icerde = g.yerlesim >= 0;
        d.oyuncu.can = Mathf.Min(1, d.oyuncu.can + dt / 24 * (icerde ? 1.6f : .6f) * (1 + .08f * Yt(Yetenek.Dayaniklilik)));
        Iyilestir(g.askerler, dt, (icerde ? .55f : .22f) * (1 + .06f * Yt(Yetenek.Dayaniklilik)) * ZorlukIyilesme[Zorluk] * (g.erzak > 0 ? 1 : .3f));
        // yuruyuste talim: kucuk deneyim
        foreach (var a in g.askerler) a.xp += a.saglam * dt / 24 * (1.2f + .35f * Yt(Yetenek.Liderlik));
    }

    /// <summary>Gunde oran kadar yarali iyilesir (rastgele yuvarlama yok: kesir zara biner).</summary>
    void Iyilestir(List<AskerYigin> l, float dt, float gunluk)
    {
        for (int i = 0; i < l.Count; i++)
        {
            var a = l[i];
            if (a.yarali <= 0) continue;
            float b = (a.yarali * gunluk + .25f) * dt / 24;
            int n = (int)b;
            if (zar.F() < b - n) n++;
            n = Mathf.Min(n, a.yarali);
            a.yarali -= n;
            a.saglam += n;
        }
    }

    float MoralHedef(Grup g)
    {
        float m = 58 + 2 * Yt(Yetenek.Liderlik) + Mathf.Min(8, d.oyuncu.itibar * .12f) + Bayrak("moralEtki");
        if (g.erzak <= 0) m -= 34;
        else if (ErzakGun(g) < 1) m -= 5;
        if (g.maasBorcu > 0) m -= Mathf.Min(38, 14 + (float)g.maasBorcu / Mathf.Max(1, GunlukMaas(g)) * 9);
        int fazla = SayTum(g.askerler) - AzamiAsker();
        if (fazla > 0) m -= Mathf.Min(20, fazla);
        if (g.yerlesim >= 0) m += 5;
        return Mathf.Clamp(m, 4, 96);
    }

    public string MoralAciklama(Grup g)
    {
        if (g.tur != GrupTur.Oyuncu) return $"Moral {g.moral:0}";
        var b = new StringBuilder($"Moral {g.moral:0} (gidişat {MoralHedef(g):0})");
        if (Yt(Yetenek.Liderlik) > 0) b.Append($"\nLiderlik +{2 * Yt(Yetenek.Liderlik)}");
        if (d.oyuncu.itibar >= 8) b.Append($"\nİtibar +{Mathf.Min(8, d.oyuncu.itibar * .12f):0}");
        float e = Bayrak("moralEtki");
        if (e >= 1) b.Append($"\nSon zaferler +{e:0}");
        else if (e <= -1) b.Append($"\nSon yenilgi -{-e:0}");
        if (g.erzak <= 0) b.Append("\nAçlık -34");
        else if (ErzakGun(g) < 1) b.Append("\nErzak azalıyor -5");
        if (g.maasBorcu > 0) b.Append("\nÖdenmemiş maaş -" + Mathf.RoundToInt(Mathf.Min(38, 14 + (float)g.maasBorcu / Mathf.Max(1, GunlukMaas(g)) * 9)));
        int fazla = SayTum(g.askerler) - AzamiAsker();
        if (fazla > 0) b.Append($"\nSınırın üstünde {fazla} asker -{Mathf.Min(20, fazla)}");
        if (g.yerlesim >= 0) b.Append("\nDinleniyor +5");
        return b.ToString();
    }

    void MoralEtki(float v) => BayrakYaz("moralEtki", Mathf.Clamp(Bayrak("moralEtki") + v, -25, 20));

    // ------------------------------------------------------------------------------------------ gunluk hesap (sabah 7)
    /// <summary>Son gunun gelir gider ozeti: arayuz kasa ipucunda gosterebilir.</summary>
    public string sonGunluk = "";

    void OyuncuGunluk()
    {
        var g = OyuncuGrup;
        var o = d.oyuncu;
        float vergi = 0;
        foreach (var y in d.yerlesimler) if (y.devlet == OYUNCU) { y.vergi = VergiGeliri(y.id); vergi += y.vergi; }
        float maas = GunlukMaas(g), garnizon = GarnizonMaasi(OYUNCU);
        o.altin += Mathf.RoundToInt(vergi);
        o.toplamKazanc += vergi;
        float borc = maas + garnizon + (float)g.maasBorcu;
        int odenen = Mathf.Min(o.altin, Mathf.RoundToInt(borc));
        o.altin -= odenen;
        g.maasBorcu = borc - odenen < 1 ? 0 : Mathf.Min(borc - odenen, (maas + garnizon) * 3);   // borc uc gunluk maasi gecmez
        sonGunluk = $"Vergi +{vergi:0}, maaş -{maas:0}" + (garnizon > 0 ? $", garnizon -{garnizon:0}" : "");
        if (g.maasBorcu > 0) Bildir(OlayTur.Kotu, $"Maaşlar ödenemedi: {g.maasBorcu:0} altın borcun var.", null, "para");
        else if (o.altin < (maas + garnizon - vergi) * 2 && maas + garnizon > vergi && d.saat > Bayrak("keseUyari"))
        {
            BayrakYaz("keseUyari", (float)d.saat + 70);
            Bildir(OlayTur.Ekonomi, "Kesen boşalıyor: iki günlük maaştan azı kaldı.", null, "para");
        }
        float e = Bayrak("moralEtki");
        if (e != 0) BayrakYaz("moralEtki", Mathf.Abs(e) < 1 ? 0 : e * .72f);
        if (g.moral < 26 && SayTum(g.askerler) > 3) Firar(g, g.moral < 14 ? .16f : .08f);
        OyuncuBarisGunluk();
    }

    void Firar(Grup g, float oran)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(Say(g.askerler) * oran)), giden = 0;
        for (int i = 0; i < n && g.askerler.Count > 0; i++)
        {
            var a = g.askerler[zar.I(0, g.askerler.Count)];
            giden += Cikar(g.askerler, a, 1);
        }
        g.maasBorcu *= 1 - Mathf.Clamp01(giden / (float)Mathf.Max(1, giden + SayTum(g.askerler)));   // giden alacagini da birakir
        if (giden > 0) Duyur(OlayTur.Kotu, $"{giden} asker gece ordugâhtan firar etti.", g.konum, "yenilgi");
    }

    // ------------------------------------------------------------------------------------------ asker toplama ve gelistirme
    public int IseAlimFiyat(int yer, string tip)
    {
        var y = Yer(yer);
        var t = Askerler.Bul(tip);
        if (t == null) return 0;
        float k = 1 - .015f * Yt(Yetenek.Liderlik);
        if (y != null)
        {
            if (y.devlet == OYUNCU) k *= .85f;
            else k *= 1 - Mathf.Clamp(d.devletler[y.devlet].oyuncuIliski, -60, 60) * .002f;
        }
        return Mathf.Max(1, Mathf.RoundToInt(t.ucret * k));
    }

    public Cevap AskerTopla(int yer, string tip, int adet)
    {
        var y = Yer(yer);
        var g = OyuncuGrup;
        if (y == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (g.yerlesim != yer) return Cevap.Hayir("Asker toplamak için yerleşimin içinde olmalısın.");
        var h = YiginBul(y.havuz, tip);
        if (h == null || h.saglam <= 0) return Cevap.Hayir("Burada bu türden gönüllü kalmadı.");
        int yerVar = AzamiAsker() - SayTum(g.askerler);
        if (yerVar <= 0) return Cevap.Hayir($"Ordun dolu ({AzamiAsker()} asker). Seviye, Liderlik ve itibar sınırı artırır.");
        int fiyat = IseAlimFiyat(yer, tip);
        if (d.oyuncu.altin < fiyat) return Cevap.Hayir("Altının yetmiyor.");
        int n = Mathf.Min(adet, h.saglam, yerVar, d.oyuncu.altin / fiyat);
        d.oyuncu.altin -= n * fiyat;
        h.saglam -= n;
        if (h.saglam <= 0) y.havuz.Remove(h);
        Ekle(g.askerler, tip, n);
        return Cevap.Tamam($"{n} {Askerler.Bul(tip).ad} katıldı.");
    }

    static int DeneyimliSayi(AskerYigin a, AskerT t) => Mathf.FloorToInt(a.xp / Mathf.Max(1, t.xpGerek) + .001f);

    public int Gelistirilebilir(string tip) => Gelistirilebilir(tip, null);

    /// <summary>Altin ve deneyime gore en cok kac asker gelistirilebilir. hedefTip null: en ucuz yol.</summary>
    public int Gelistirilebilir(string tip, string hedefTip)
    {
        var a = YiginBul(OyuncuGrup.askerler, tip);
        var t = Askerler.Bul(tip);
        if (a == null || t == null || t.yukselt.Length == 0) return 0;
        int bedel = int.MaxValue;
        foreach (var y in t.yukselt) if (hedefTip == null || y == hedefTip) bedel = Mathf.Min(bedel, Askerler.Bul(y).gelisim);
        if (bedel == int.MaxValue) return 0;
        int n = Mathf.Min(a.saglam, DeneyimliSayi(a, t));
        return bedel <= 0 ? n : Mathf.Min(n, d.oyuncu.altin / bedel);
    }

    public Cevap AskerGelistir(string tip, string hedefTip, int adet)
    {
        var g = OyuncuGrup;
        var a = YiginBul(g.askerler, tip);
        AskerT t = Askerler.Bul(tip), h = Askerler.Bul(hedefTip);
        if (a == null || t == null || h == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (Array.IndexOf(t.yukselt, hedefTip) < 0) return Cevap.Hayir($"{t.ad} bu türe yükselemez.");
        if (a.saglam <= 0) return Cevap.Hayir("Yaralılar iyileşmeden gelişemez.");
        if (DeneyimliSayi(a, t) <= 0) return Cevap.Hayir("Yeterli deneyimleri yok; savaştıkça kazanırlar.");
        if (d.oyuncu.altin < h.gelisim) return Cevap.Hayir("Altının yetmiyor.");
        int n = Mathf.Min(adet, Gelistirilebilir(tip, hedefTip));
        if (n <= 0) return Cevap.Hayir("Geliştirilecek asker yok.");
        d.oyuncu.altin -= n * h.gelisim;
        a.xp = Mathf.Max(0, a.xp - n * t.xpGerek);
        a.saglam -= n;
        int sira = g.askerler.IndexOf(a);
        var yeni = YiginBul(g.askerler, hedefTip);
        if (yeni != null) yeni.saglam += n;
        else g.askerler.Insert(sira + 1, new AskerYigin(hedefTip, n));
        if (a.Toplam <= 0) g.askerler.Remove(a);
        return Cevap.Tamam($"{n} asker artık {h.ad}.");
    }

    public Cevap AskerBirak(string tip, int adet)
    {
        var a = YiginBul(OyuncuGrup.askerler, tip);
        if (a == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        int n = Cikar(OyuncuGrup.askerler, a, adet);
        if (n < adet && a.yarali > 0)                                             // saglam bitince yaralilar da birakilabilir
        {
            int y = Mathf.Min(adet - n, a.yarali);
            a.yarali -= y;
            n += y;
            Temizle(OyuncuGrup.askerler);
        }
        return Cevap.Tamam($"{n} asker terhis edildi.");
    }

    public Cevap GarnizonaVer(int yer, string tip, int adet)
    {
        var y = Yer(yer);
        var a = YiginBul(OyuncuGrup.askerler, tip);
        if (y == null || a == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (y.devlet != OYUNCU) return Cevap.Hayir("Burası senin değil.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Garnizon düzenlemek için içeride olmalısın.");
        int yerVar = GarnizonSiniri(yer) - SayTum(y.garnizon);
        if (yerVar <= 0) return Cevap.Hayir($"Garnizon dolu ({GarnizonSiniri(yer)}). Kışla sınırı artırır.");
        int n = Mathf.Min(adet, yerVar, a.Toplam), t = a.Toplam, s = Mathf.Min(n, a.saglam), yr = n - s;
        float xp = a.xp * n / t;
        a.xp -= xp;
        a.saglam -= s;
        a.yarali -= yr;
        Temizle(OyuncuGrup.askerler);
        Ekle(y.garnizon, tip, s, yr, xp);
        return Cevap.Tamam($"{n} asker garnizona katıldı.");
    }

    public Cevap GarnizondanAl(int yer, string tip, int adet)
    {
        var y = Yer(yer);
        if (y == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        var a = YiginBul(y.garnizon, tip);
        if (a == null) return Cevap.Hayir("Garnizonda böyle asker yok.");
        if (y.devlet != OYUNCU) return Cevap.Hayir("Burası senin değil.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Garnizon düzenlemek için içeride olmalısın.");
        int yerVar = AzamiAsker() - SayTum(OyuncuGrup.askerler);
        if (yerVar <= 0) return Cevap.Hayir("Ordun dolu.");
        int n = Mathf.Min(adet, yerVar, a.Toplam), t = a.Toplam, s = Mathf.Min(n, a.saglam), yr = n - s;
        float xp = a.xp * n / t;
        a.xp -= xp;
        a.saglam -= s;
        a.yarali -= yr;
        Temizle(y.garnizon);
        Ekle(OyuncuGrup.askerler, tip, s, yr, xp);
        return Cevap.Tamam($"{n} asker orduya katıldı.");
    }

    /// <summary>Asker listesindeki siralamayi degistirir (savasta one cikma sirasi).</summary>
    public void AskerSirala(int eski, int yeni)
    {
        var l = OyuncuGrup.askerler;
        if (eski < 0 || eski >= l.Count) return;
        yeni = Mathf.Clamp(yeni, 0, l.Count - 1);
        var a = l[eski];
        l.RemoveAt(eski);
        l.Insert(yeni, a);
    }

    // ------------------------------------------------------------------------------------------ seviye ve yetenek
    public float SeviyeXp(int seviye) => 90 + 65 * (seviye - 1) + 12 * (seviye - 1) * (seviye - 1);

    /// <summary>Deneyim verir; seviye atladiysa true.</summary>
    bool XpVer(float xp)
    {
        var o = d.oyuncu;
        if (xp <= 0) return false;
        o.xp += xp;
        bool atladi = false;
        while (o.xp >= SeviyeXp(o.seviye) && o.seviye < 60)
        {
            o.xp -= SeviyeXp(o.seviye);
            o.seviye++;
            o.puan += o.seviye % 3 == 0 ? 2 : 1;
            atladi = true;
        }
        if (atladi) Bildir(OlayTur.Iyi, $"Seviye {o.seviye}! Dağıtılacak {o.puan} yetenek puanın var.", null, "seviye");
        return atladi;
    }

    public Cevap YetenekArtir(Yetenek y)
    {
        var o = d.oyuncu;
        int i = (int)y;
        if (i < 0 || i >= o.yetenek.Length) return Cevap.Hayir("Geçersiz yetenek.");
        if (o.puan <= 0) return Cevap.Hayir("Dağıtılacak puanın yok.");
        if (o.yetenek[i] >= 10) return Cevap.Hayir("Bu yetenek en üst kademede.");
        o.puan--;
        o.yetenek[i]++;
        return Cevap.Tamam($"{YetenekAd[i]} {o.yetenek[i]}");
    }

    public static readonly string[] YetenekAd = { "Yakın Dövüş", "Okçuluk", "Binicilik", "Liderlik", "Ticaret", "Dayanıklılık" };

    public string YetenekAciklama(Yetenek y, int deger)
    {
        switch (y)
        {
            case Yetenek.YakinDovus: return $"Yakın dövüş hasarı +%{3 * deger}, vuruş hızı +%{1.5f * deger:0.#}";
            case Yetenek.Okculuk: return $"Ok sapması -%{6 * deger}, ok hasarı +%{2.5f * deger:0.#}, yay germe +%{3 * deger}, görüş +%{1.5f * deger:0.#}";
            case Yetenek.Binicilik: return $"At hızı +%{1.5f * deger:0.#}, manevra +%{3 * deger}, hücum hasarı +%{4 * deger}, harita hızı +%{2 * deger}";
            case Yetenek.Liderlik: return $"Asker sınırı +{7 * deger}, moral +{2 * deger}, asker ücreti -%{1.5f * deger:0.#}, talim hızı artar";
            case Yetenek.Ticaret: return $"Eşya alışı -%{2 * deger}, satışı +%{3 * deger}, mal fiyatları %{1.5f * deger:0.#} daha iyi, vergi +%{2 * deger}";
            default: return $"Can +{8 * deger}, dayanıklılık yenilenmesi +%{4 * deger}, yaralılar +%{6 * deger} daha çabuk iyileşir";
        }
    }

    void IliskiDegistir(int devlet, float v)
    {
        if (devlet < 0 || devlet > 2) return;
        var dv = d.devletler[devlet];
        dv.oyuncuIliski = Mathf.Clamp(dv.oyuncuIliski + v, -100, 100);
    }

    void ItibarVer(float v) => d.oyuncu.itibar = Mathf.Clamp(d.oyuncu.itibar + v, -50, 200);
}
