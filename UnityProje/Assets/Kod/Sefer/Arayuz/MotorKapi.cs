using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arayuzun sefer motoruna tek kapisi. Butun cagrilar SeferMotoru.I'ye gider; yalniz -arayuztest calisirken OrnekMotor bunun yerine gecer.
/// </summary>
public class MotorKapi
{
    public static MotorKapi M = new MotorKapi();
    protected SeferMotoru S => SeferMotoru.I;
    public SeferDurum D => SeferMotoru.I.d;
    public Karakter O => D.oyuncu;
    public Grup G => SeferMotoru.I.OyuncuGrup;
    public const int OYUNCU = SeferMotoru.OYUNCU, HAYDUT = SeferMotoru.HAYDUT;

    // ---------------------------------------------------------------- sorgular
    public virtual float Hiz(Grup g) => S.Hiz(g);
    public virtual string HizAciklama(Grup g) => S.HizAciklama(g);
    public virtual int AzamiAsker() => S.AzamiAsker();
    public virtual string AzamiAskerAciklama() => S.AzamiAskerAciklama();
    public virtual float GunlukMaas(Grup g) => S.GunlukMaas(g);
    public virtual float GarnizonMaasi(int devlet) => S.GarnizonMaasi(devlet);
    public virtual float GunlukErzak(Grup g) => S.GunlukErzak(g);
    public virtual float ErzakGun(Grup g) => S.ErzakGun(g);
    public virtual float GunlukGelir(int devlet) => S.GunlukGelir(devlet);
    public virtual float GunlukGider(int devlet) => S.GunlukGider(devlet);
    public virtual float VergiGeliri(int yer) => S.VergiGeliri(yer);
    /// <summary>Motor, icerideki butun dost birlikleri savunan sayar; baskasinin sehrindeyken kendi ordumuz bu sayiya katilmaz.</summary>
    public virtual float SavunmaGucu(int yer)
    {
        var g = G;
        if (g.yerlesim != yer || D.yerlesimler[yer].devlet == OYUNCU) return S.SavunmaGucu(yer);
        g.yerlesim = -1;
        float v = S.SavunmaGucu(yer);
        g.yerlesim = yer;
        return v;
    }
    public virtual string MoralAciklama(Grup g) => S.MoralAciklama(g);
    public virtual float SeviyeXp(int seviye) => S.SeviyeXp(seviye);
    public virtual string YetenekAciklama(Yetenek y, int v) => S.YetenekAciklama(y, v);
    public virtual bool Dusman(int a, int b) => S.Dusman(a, b);
    public virtual int GarnizonSiniri(int yer) => S.GarnizonSiniri(yer);
    public virtual float DevletGucu(int devlet) => S.DevletGucu(devlet);
    public virtual float YukAgirligi() => S.YukAgirligi();
    public virtual float YukSiniri() => S.YukSiniri();
    // kazanma tahminleri (0-1): birkac deneme savasi cozer, her kare cagrilmaz
    public virtual float SaldiriSansi(Grup g) => S.SaldiriSansi(g);
    public virtual float HucumSansi(int yer) => S.HucumSansi(yer);
    public virtual float KampSansi(int kamp) => S.KampSansi(kamp);
    public virtual string ZeminAd(Vector2 p) => S.ZeminAd(p);

    // ---------------------------------------------------------------- ordu
    public virtual int IseAlimFiyat(int yer, string tip) => S.IseAlimFiyat(yer, tip);
    public virtual Cevap AskerTopla(int yer, string tip, int n) => S.AskerTopla(yer, tip, n);
    public virtual int Gelistirilebilir(string tip) => S.Gelistirilebilir(tip);
    public virtual int Gelistirilebilir(string tip, string hedef) => S.Gelistirilebilir(tip, hedef);
    public virtual Cevap AskerGelistir(string tip, string hedef, int n) => S.AskerGelistir(tip, hedef, n);
    public virtual Cevap AskerBirak(string tip, int n) => S.AskerBirak(tip, n);
    public virtual Cevap GarnizonaVer(int yer, string tip, int n) => S.GarnizonaVer(yer, tip, n);
    public virtual Cevap GarnizondanAl(int yer, string tip, int n) => S.GarnizondanAl(yer, tip, n);
    public virtual void AskerSirala(int eski, int yeni) => S.AskerSirala(eski, yeni);

    // ---------------------------------------------------------------- pazar ve envanter
    public virtual int AlisFiyat(int yer, Esya e) => S.AlisFiyat(yer, e);
    public virtual int SatisFiyat(int yer, Esya e) => S.SatisFiyat(yer, e);
    public virtual Cevap SatinAl(int yer, int sira, int n) => S.SatinAl(yer, sira, n);
    public virtual Cevap Sat(int yer, int sira, int n) => S.Sat(yer, sira, n);
    public virtual Cevap EsyalariSat(int yer) => S.EsyalariSat(yer);
    public virtual int MalFiyat(int yer, string mal, bool alis) => S.MalFiyat(yer, mal, alis);
    public virtual int MalTutar(int yer, string mal, int n, bool alis) => S.MalTutar(yer, mal, n, alis);
    public virtual Cevap MalAl(int yer, string mal, int n) => S.MalAl(yer, mal, n);
    public virtual Cevap MalSat(int yer, string mal, int n) => S.MalSat(yer, mal, n);
    public virtual int ErzakFiyat(int yer) => S.ErzakFiyat(yer);
    public virtual Cevap ErzakAl(int yer, int n) => S.ErzakAl(yer, n);
    public virtual bool YuvayaUyar(Esya e, int yuva) => S.YuvayaUyar(e, yuva);
    public virtual Cevap Kusan(int sira, int yuva) => S.Kusan(sira, yuva);
    public virtual Cevap Cikar(int yuva) => S.Cikar(yuva);

    // ---------------------------------------------------------------- yerlesim
    public virtual void YerlesimdenCik() => S.YerlesimdenCik();
    public virtual Cevap Dinlen(int yer, float saat) => S.Dinlen(yer, saat);
    public virtual int DinlenBedeli(int yer, float saat) => S.DinlenBedeli(yer, saat);
    public virtual Cevap YapiKur(int yer, Yapi y) => S.YapiKur(yer, y);
    public virtual int YapiFiyat(int yer, Yapi y) => S.YapiFiyat(yer, y);
    public virtual float YapiSure(int yer, Yapi y) => S.YapiSure(yer, y);
    public virtual string YapiAciklama(Yapi y, int v) => S.YapiAciklama(y, v);
    public virtual bool YapiUygun(int yer, Yapi y) => S.YapiUygun(yer, y);
    public virtual Cevap KoyYagmala(int yer) => S.KoyYagmala(yer);
    public virtual bool Girilir(int yer) => S.Girilir(yer);
    /// <summary>Kapisinda durulan yerlesim; yoksa -1.</summary>
    public virtual int KapidakiYer => S.KapidakiYer;

    // ---------------------------------------------------------------- gorev ve turnuva
    public virtual Cevap GorevAl(int yer, int sira) => S.GorevAl(yer, sira);
    public virtual Cevap GorevBirak(int id) => S.GorevBirak(id);
    public virtual Vector2? GorevHedefi(GorevT g) => S.GorevHedefi(g);
    public virtual bool TurnuvaVar(int yer) => S.TurnuvaVar(yer);
    public virtual int TurnuvaOdulu(int bahis) => S.TurnuvaOdulu(bahis);
    public virtual Cevap TurnuvaGir(int yer, int bahis) => S.TurnuvaGir(yer, bahis);

    // ---------------------------------------------------------------- savas, kusatma, krallik
    public virtual Cevap SavasIlan(int devlet) => S.SavasIlan(devlet);
    public virtual int BarisBedeli(int devlet) => S.BarisBedeli(devlet);
    public virtual Cevap BarisTeklif(int devlet, int altin) => S.BarisTeklif(devlet, altin);
    public virtual Cevap KusatmaBaslat(int yer) => S.KusatmaBaslat(yer);
    public virtual Cevap KusatmaHucum() => S.KusatmaHucum();
    public virtual void KusatmaBirak() => S.KusatmaBirak();
    public virtual string KusatmaDurumu() => S.KusatmaDurumu();
    public virtual float KusatmaHazirlik() => S.KusatmaHazirlik();
    public virtual bool KrallikKurulabilir() => S.KrallikKurulabilir();
    public virtual Cevap KrallikKur(string ad, Sancak s, int baskent) => S.KrallikKur(ad, s, baskent);
    public virtual Cevap BaskentYap(int yer) => S.BaskentYap(yer);
    public virtual Cevap YetenekArtir(Yetenek y) => S.YetenekArtir(y);
    public virtual SavasGirdi KarsilasmaSec(KarsilasmaSecim s) => S.KarsilasmaSec(s);
    public virtual void GanimetAl(SavasOzet o, List<Esya> l) => S.GanimetAl(o, l);

    // ---------------------------------------------------------------- kayit
    public virtual SeferDurum YeniSefer(YeniSeferSecim s) => SeferMotoru.YeniSefer(s);
    public virtual List<KayitBilgi> Kayitlar() { KlasorKur(); return Kayit.Listele(); }
    public virtual string SonKayit() { KlasorKur(); return Kayit.SonKayit(); }
    public virtual Cevap KayitYaz(string dosya)
    {
        KlasorKur();
        S?.KayitOncesi();
        return Kayit.Yaz(D, dosya);
    }
    public virtual SeferDurum KayitOku(string dosya, out string hata) { KlasorKur(); return Kayit.Oku(dosya, out hata); }
    public virtual Cevap KayitSil(string dosya) { KlasorKur(); return Kayit.Sil(dosya); }

    static void KlasorKur() { if (string.IsNullOrEmpty(Kayit.Klasor)) Kayit.Klasor = Application.persistentDataPath + (Ayarlar.testte ? "/KayitlarTest" : "/Kayitlar"); }

    /// <summary>Yeni ya da yuklenmis durumu calistirip haritaya gecer.</summary>
    public virtual void SefereGir(SeferDurum d) { new SeferMotoru(d); Oyun.Dunya(); }
    /// <summary>Savas sahnesine gecer; mod, taraf ve donanimi SavasKopru girdiden kurar.</summary>
    public virtual void SavasaGir(SavasGirdi g) { MacAyar.I.sefer = g; Oyun.SavasAc(); }
}
