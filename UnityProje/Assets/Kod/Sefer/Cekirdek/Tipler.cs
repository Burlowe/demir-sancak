using System;
using System.Collections.Generic;
using UnityEngine;

// ============================================================================================
// SEFER VERI TIPLERI  (kayit dosyasina aynen yazilir; alan adini degistirmek kaydi bozar -> Kayit.Gocur'a goc adimi ekle)
// Bu klasor (Sefer/Cekirdek) Unity sahnesinden bagimsizdir: yalnizca Vector2/Mathf/Color kullanilir.
// UnityEngine.Random, Time, Debug, Mathf.PerlinNoise, JsonUtility ve GameObject YASAK (konsol testinde calismaz).
// ============================================================================================

public enum YerTur { Sehir, Kale, Koy }
public enum GrupTur { Oyuncu, Lord, Haydut, Kervan, Koylu }
public enum GrupDurum { Bekle, Git, Kovala, Kac, Devriye, Kusat, Yerlesimde, Savasta, Yagma }
public enum HedefTur { Yok, Nokta, Yerlesim, Grup, Kamp }
public enum Yetenek { YakinDovus, Okculuk, Binicilik, Liderlik, Ticaret, Dayaniklilik }
public enum Yapi { Sur, Kapi, OkcuKulesi, Kisla, Ambar }
public enum EsyaTur { Silah, Kalkan, Migfer, Govde, Bacak, Eldiven, Pelerin, Binek, Erzak, Mal }
public enum GorevTur { HaydutAvi, KoyKoruma, KervanEskort, KampTemizle, KomutanYen, ErzakUlastir, KaleSavunma }
public enum GorevDurum { Teklif, Aktif, Tamam, Basarisiz }
public enum OlayTur { Bilgi, Iyi, Kotu, Savas, Fetih, Gorev, Ekonomi, Krallik }
public enum SavasTur { Meydan, KaleSaldiri, KaleSavunma, KampBaskini, KoySavunma, Turnuva }
public enum Kisilik { Dengeli, Saldirgan, Savunmaci, Tuccar }

/// <summary>Sancak tasarimi: desen (zemin bolunmesi) + arma (amblem) + iki renk. Doku calisma aninda SancakUret ile uretilir.</summary>
[Serializable] public class Sancak { public int desen, arma; public string renkA = "2B4580", renkB = "D6D8DC"; public Sancak() { } public Sancak(int d, int ar, string a, string b) { desen = d; arma = ar; renkA = a; renkB = b; } public Sancak Kopya() => new Sancak(desen, arma, renkA, renkB); }

/// <summary>Ayni turden askerler. xp: yigindaki toplam deneyim (gelistirmede harcanir).</summary>
[Serializable] public class AskerYigin { public string tip; public int saglam, yarali; public float xp; public int Toplam => saglam + yarali; public AskerYigin() { } public AskerYigin(string t, int s, int y = 0, float x = 0) { tip = t; saglam = s; yarali = y; xp = x; } }

/// <summary>Envanterdeki esya. kalite: 0 eski, 1 siradan, 2 saglam, 3 usta isi, 4 efsane.</summary>
[Serializable] public class Esya { public string id; public int kalite = 1; public int adet = 1; public Esya() { } public Esya(string i, int k = 1, int a = 1) { id = i; kalite = k; adet = a; } }

[Serializable] public class Karakter
{
    public string ad = "Adsız"; public string kafa = "kafa_a", sac = "sac_kisa", sakal = "sakal_kisa"; public int sacRenk, tenRenk; public int kultur;
    public int seviye = 1; public float xp; public int puan; public int[] yetenek = new int[6]; public float can = 1;   // can: 0-1, savas disinda zamanla dolar
    public int altin = 1000; public float itibar;                                                                    // itibar: gorev ve zaferlerle artar, asker siniri ve fiyatlara etki eder
    public Esya[] kusanilan = new Esya[10];                                                                            // bkz. Yuva sabitleri
    public List<Esya> envanter = new List<Esya>(); public Sancak sancak = new Sancak();
    public int kazanilan, kaybedilen, devirdigi, fethedilen, turnuva, toplamKayip; public double toplamKazanc;
    public const int SILAH1 = 0, SILAH2 = 1, SILAH3 = 2, SILAH4 = 3, MIGFER = 4, GOVDE = 5, BACAK = 6, ELDIVEN = 7, PELERIN = 8, BINEK = 9;   // kalkan bir silah yuvasina takilir
}

[Serializable] public class Devlet
{
    public int id; public string ad, kisa, soz; public int kultur; public Sancak sancak; public bool kurulu = true, yikildi; public float hazine = 5000; public Kisilik kisilik; public int baskent = -1; public string hukumdar;
    public List<int> savasta = new List<int>(); public Dictionary<int, double> ateskes = new Dictionary<int, double>();   // ateskes: devlet id -> biter (saat)
    public float oyuncuIliski;                                                                                            // -100..100
    public double sonStrateji; public int hedefYer = -1;                                                                  // yapay zeka sefer hedefi
    public int seferAsama, toplanYer = -1; public double seferT;                                                          // 0 yok, 1 toplaniyor, 2 yolda/kusatmada; seferT: asama basi ya da sonraki sefer zamani
    public float yorgunluk; public Dictionary<int, double> savasBas = new Dictionary<int, double>();                      // savas yorgunlugu 0-100; savasin basladigi saat
}

[Serializable] public class Lord { public int id, devlet, kultur; public string ad; public Kisilik kisilik; public int seviye = 5; public string migfer, govde, bacak, eldiven, binek; public string[] silah; public string kafa, sac, sakal; public int grup = -1; public double donus; public int yenilgi, zafer; public bool hukumdar; }

[Serializable] public class Grup
{
    public int id; public GrupTur tur; public int devlet; public int lord = -1; public string ad; public Vector2 konum; public float yon; public GrupDurum durum; public HedefTur hedefTur; public int hedefId = -1; public Vector2 hedef;
    public List<AskerYigin> askerler = new List<AskerYigin>(); public float moral = 60, erzak = 5, altin; public int yerlesim = -1;   // yerlesim >= 0: icinde
    public int kaynakId = -1; public double dogum, sonKarar, maasBorcu; public int gorev = -1; public Dictionary<string, float> yuk = new Dictionary<string, float>();
    public int emir, emirYer = -1, ev = -1; public double emirBiter, kovalaBas, gunT; public bool ozel;                            // emir: bkz. SeferMotoru.EMIR_*; ozel: gorev/senaryo grubu, kendi isine bakmaz
    public List<Vector2> yol; public int yolI; public double yolT;                                                        // kaydedilir: yukleyince ayni yoldan devam eder
    [NonSerialized] public float hizi; [NonSerialized] public bool gorunur = true; [NonSerialized] public bool silindi;
}

[Serializable] public class Yerlesim
{
    public int id; public YerTur tur; public string ad; public int devlet, kultur, ilkDevlet; public Vector2 konum; public int bagli = -1;      // koyun bagli oldugu kale/sehir
    public float nufus, zenginlik = 50, sadakat = 60, erzak = 30, vergi; public List<AskerYigin> garnizon = new List<AskerYigin>(); public int[] yapi = new int[5]; public int insaat = -1; public double insaatBiter;
    public List<AskerYigin> havuz = new List<AskerYigin>(); public double havuzT; public List<Esya> dukkan = new List<Esya>(); public double dukkanT; public Dictionary<string, float> stok = new Dictionary<string, float>(); public string uretim;
    public double gunT; public int kusatmaAsama;                                                                         // gunT: sonraki gunluk hesap; kusatmaAsama: 0 hazirlik, 1 hazir, 2 mancinik
    public int kusatan = -1; public double kusatmaBas, yagmaT, sonFetih, turnuvaT; public List<GorevT> teklifler = new List<GorevT>(); public double teklifT;
}

[Serializable] public class HaydutKampi { public int id; public string ad; public Vector2 konum; public bool aktif = true; public float guc = 1; public double dogumT, temizT; public List<AskerYigin> garnizon = new List<AskerYigin>(); }

[Serializable] public class GorevT { public int id; public GorevTur tur; public GorevDurum durum; public string baslik, aciklama; public int veren = -1, hedefYer = -1, hedefGrup = -1, hedefKamp = -1, adet; public string mal; public int odulAltin; public float odulXp, odulItibar; public double biter; public float ilerleme; public bool izlenen = true; public float sure; }   // sure: kabulden sonra taninan saat; adet: cete buyuklugu / teslim miktari

[Serializable] public class Haber { public double saat; public OlayTur tur; public string metin; public Vector2 konum; public bool konumVar; }

/// <summary>Haritada suren yapay zeka savasi (oyuncu yakindaysa katilabilir).</summary>
[Serializable] public class HaritaSavasi { public int id; public Vector2 konum; public int yerlesim = -1; public List<int> saldiran = new List<int>(), savunan = new List<int>(); public double bas, biter; }

[Serializable] public class SeferDurum
{
    public int surum = Kayit_.Surum; public string kayitAd = "Sefer"; public int tohum, zorluk = 1, sonrakiId = 100; public double saat = 8; public double oynanan; public string tarih = ""; public Karakter oyuncu = new Karakter();
    public List<Devlet> devletler = new List<Devlet>(); public List<Lord> lordlar = new List<Lord>(); public List<Yerlesim> yerlesimler = new List<Yerlesim>(); public List<HaydutKampi> kamplar = new List<HaydutKampi>(); public List<Grup> gruplar = new List<Grup>();
    public List<GorevT> gorevler = new List<GorevT>(); public List<Haber> haberler = new List<Haber>(); public List<HaritaSavasi> savaslar = new List<HaritaSavasi>(); public Dictionary<string, float> bayrak = new Dictionary<string, float>();   // serbest olay bayraklari (ogretici, ilk savas...)
    public int hava; public double havaBiter; public bool sinematikGoruldu; public ulong rastgele;
    public Karsilasma acikKarsilasma;                                                                                      // savastan once kaydedilirse yukleyince ayni karsilasma acilir
    public int turnuvaYer = -1, turnuvaTur, turnuvaBahis; public double nufusT, gorevT, oyuncuGunT, dokunulmaz, sonAdimSaat;             // dokunulmaz: bu saate kadar oyuncuya saldirilmaz
    public int Gun => (int)(saat / 24) + 1; public float GunSaati => (float)(saat % 24);
}
public static class Kayit_ { public const int Surum = 1; }

/// <summary>Yeni sefer ekraninin secimleri.</summary>
[Serializable] public class YeniSeferSecim { public string ad = "Alp", kayitAd = "Sefer 1"; public string kafa = "kafa_a", sac = "sac_kisa", sakal = "sakal_kisa"; public int sacRenk, tenRenk, kultur, zorluk = 1, gecmis; public Sancak sancak = new Sancak(1, 0, "7A1F2B", "E3C071"); public int baslangicSeti; public int tohum; }

public struct Cevap { public bool ok; public string mesaj; public static Cevap Tamam(string m = "") => new Cevap { ok = true, mesaj = m }; public static Cevap Hayir(string m) => new Cevap { ok = false, mesaj = m }; }

// ------------------------------------------------------------------------------- karsilasma ve savas koprusu
public enum KarsilasmaTur { GrupSaldirdi, GrubaSaldirdin, KampaSaldirdin, KusatmaHucumu, KaleSavunmasi, KoySavunmasi, SavasaKatil }
public enum KarsilasmaSecim { Savas, Otomatik, GeriCekil, Kac, Konus }
/// <summary>Haritada durdurulmus an: oyuncu karar verene kadar zaman akmaz.</summary>
[Serializable] public class Karsilasma { public KarsilasmaTur tur; public string baslik, metin; public int dusmanGrup = -1, yerlesim = -1, kamp = -1, savas = -1; public List<int> dostlar = new List<int>(), dusmanlar = new List<int>(); public float bizGuc, onlarGuc, kazanmaSansi, kacmaSansi; public int bizSayi, onlarSayi; public bool savasOlur = true, otomatikOlur = true, cekilOlur = true, kacOlur; public Arazi arazi; public bool dusmanca = true, konusOlur; public int harac; }   // dusmanca=false: dostla/tarafsizla rastlasma (Savas secmek savas acar); harac: Konus secilirse odenen altin

/// <summary>Bir tarafin savasa girdisi. askerler yalnizca SAGLAM askerleri icerir.</summary>
[Serializable] public class TarafGirdi { public int devlet; public string ad; public Sancak sancak; public int kultur; public bool saldiran; public List<AskerYigin> askerler = new List<AskerYigin>(); public Lord komutan; public float moral = 60; public int Toplam { get { int n = 0; foreach (var a in askerler) n += a.saglam; return n; } } }
/// <summary>Harita -> savas sahnesi. taraf[0] her zaman oyuncunun tarafidir.</summary>
[Serializable] public class SavasGirdi { public SavasTur tur; public string sahne = "Ova", baslik = "", yerAd = ""; public int hava; public float gunSaati = 14; public TarafGirdi[] taraf = { new TarafGirdi(), new TarafGirdi() }; public int[] yapi = new int[5]; public Karakter oyuncu; public int azami = 110; public int turnuvaTur, turnuvaRakip; public int kusatmaHazirlik; }   // kusatmaHazirlik: 0 kocbasi ve merdiven, 1 ayrica mancinik
[Serializable] public class KayipT { public int giren, olen, yarali, kacan, devirdigi; }
/// <summary>Savas sahnesi -> harita.</summary>
[Serializable] public class SavasSonuc { public bool kazandi, cekildi, otomatik; public float sure, oyuncuCan = 1; public int oyuncuDevirdigi; public float oyuncuHasar; public bool oyuncuDustu; public Dictionary<string, KayipT>[] kayip = { new Dictionary<string, KayipT>(), new Dictionary<string, KayipT>() }; public bool dusmanKomutanDustu; public int kapiKirildi; }
/// <summary>Savas sonrasi harita ozeti (ganimet ekrani).</summary>
[Serializable] public class SavasOzet { public bool kazandi; public string baslik, metin; public int altin; public float xp, itibar; public List<Esya> ganimet = new List<Esya>(); public Dictionary<string, KayipT> bizim = new Dictionary<string, KayipT>(), onlarin = new Dictionary<string, KayipT>(); public int fethedilen = -1; public bool seviyeAtladi; public List<string> notlar = new List<string>(); }

/// <summary>Harita/arayuz icin anlik olay (bildirim, ses, kamera).</summary>
public class Olay { public OlayTur tur; public string metin; public Vector2? konum; public string ses; public int yerlesim = -1; public bool duraklat; }
