using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SEFER MOTORU: haritanin butun kurallari. Arayuz ve harita gorunumu yalnizca bu sinifin genel uyelerini kullanir.
/// Parcalar: Kurulum (yeni sefer), Hareket (zaman, yurume), Ordu, Ekonomi (pazar, gelir, yapi), YapayZeka (lord), Haydut (haydut, kervan, koylu),
/// Strateji (devletler), Karsilasma, Savas (sonuc), HaritaSavas, Kusatma, Krallik (fetih, diplomasi), Gorev, Turnuva.
/// Zaman birimi oyun saatidir. Oyun hizi 1x iken 1 gun = 40 gercek saniye (SaatHizi). Karsilasma varken Adim hicbir sey yapmaz.
/// Butun kalici durum SeferDurum'dadir; burada yalniz yeniden kurulabilen onbellekler tutulur (kayit/yukleme simulasyonu degistirmez).
/// </summary>
public partial class SeferMotoru
{
    public static SeferMotoru I;
    public SeferDurum d;
    public DunyaUret dunya => DunyaUret.I;
    public Zar zar;
    public const float SaatHizi = 24f / 40f;                       // 1x hizda gercek saniye basina oyun saati
    public readonly Queue<Olay> olaylar = new Queue<Olay>();       // arayuz bosaltir
    public Karsilasma karsilasma;                                  // null degilse zaman durur, arayuz karsilasma penceresini acar
    public SavasGirdi bekleyenSavas;                               // savas sahnesindeyken dolu
    public SavasOzet sonOzet;                                      // son savasin ozeti; ganimet ekrani okur

    public SeferMotoru(SeferDurum durum)
    {
        d = durum;
        I = this;
        zar = new Zar(d.rastgele == 0 ? (ulong)(d.tohum + 1) * 7919UL : d.rastgele);
        karsilasma = d.acikKarsilasma;
        if (d.turnuvaYer >= 0) { d.oyuncu.altin += d.turnuvaBahis; d.turnuvaYer = -1; }   // turnuva ortasinda yuklendi: bahis geri
        if (d.gruplar.Count > 0) GorunurlukTazele();
    }

    // ------------------------------------------------------------------ kisayollar
    public Grup OyuncuGrup => d.gruplar[0];                         // gruplar[0] her zaman oyuncudur (id 0)
    public Devlet DevletAl(int id) => d.devletler[id];             // 0 Aldermark, 1 Boran, 2 Skarnvik, 3 oyuncu kralligi, 4 haydutlar
    public const int OYUNCU = 3, HAYDUT = 4;
    public Yerlesim Yer(int id) => id >= 0 && id < d.yerlesimler.Count ? d.yerlesimler[id] : null;
    public Grup GrupBul(int id) { foreach (var g in d.gruplar) if (g.id == id) return g; return null; }
    public Lord LordBul(int id) { foreach (var l in d.lordlar) if (l.id == id) return l; return null; }
    public HaydutKampi Kamp(int id) => id >= 0 && id < d.kamplar.Count ? d.kamplar[id] : null;
    public bool KrallikVar => d.devletler[OYUNCU].kurulu;
    public static int Say(List<AskerYigin> l) { int n = 0; foreach (var a in l) n += a.saglam; return n; }
    public static int SayYarali(List<AskerYigin> l) { int n = 0; foreach (var a in l) n += a.yarali; return n; }
    public static int SayTum(List<AskerYigin> l) { int n = 0; foreach (var a in l) n += a.saglam + a.yarali; return n; }
    public static float Guc(List<AskerYigin> l) { float n = 0; foreach (var a in l) { var t = Askerler.Bul(a.tip); if (t != null) n += a.saglam * t.guc; } return n; }

    /// <summary>Iki devlet savasta mi? Haydutlar herkese dusmandir.</summary>
    public bool Dusman(int devletA, int devletB)
    {
        if (devletA == devletB || devletA < 0 || devletB < 0 || devletA >= d.devletler.Count || devletB >= d.devletler.Count) return false;
        if (devletA == HAYDUT || devletB == HAYDUT) return true;
        return d.devletler[devletA].savasta.Contains(devletB);
    }

    public string DevletAd(int id)
    {
        if (id == OYUNCU && !KrallikVar) return d.oyuncu.ad + " birliği";
        return d.devletler[id].ad;
    }

    // ------------------------------------------------------------------ asker yigini islemleri
    /// <summary>Ayni turden yigina ekler, yoksa yeni yigin acar. xp: eklenen toplam deneyim.</summary>
    public static AskerYigin Ekle(List<AskerYigin> l, string tip, int saglam, int yarali = 0, float xp = 0)
    {
        foreach (var a in l)
        {
            if (a.tip != tip) continue;
            a.saglam += saglam;
            a.yarali += yarali;
            a.xp += xp;
            return a;
        }
        var y = new AskerYigin(tip, saglam, yarali, xp);
        l.Add(y);
        return y;
    }

    public static AskerYigin YiginBul(List<AskerYigin> l, string tip) { foreach (var a in l) if (a.tip == tip) return a; return null; }

    /// <summary>Saglam askerlerden adet kadarini cikarir; deneyimi oraninca duser. Cikan sayiyi dondurur.</summary>
    static int Cikar(List<AskerYigin> l, AskerYigin a, int adet)
    {
        adet = Mathf.Clamp(adet, 0, a.saglam);
        int t = a.Toplam;
        if (t > 0) a.xp *= (t - adet) / (float)t;
        a.saglam -= adet;
        if (a.Toplam <= 0) l.Remove(a);
        return adet;
    }

    static void Temizle(List<AskerYigin> l) { for (int i = l.Count - 1; i >= 0; i--) if (l[i].Toplam <= 0) l.RemoveAt(i); }

    // ------------------------------------------------------------------ olay ve haber
    /// <summary>Arayuze anlik bildirim.</summary>
    void Bildir(OlayTur tur, string metin, Vector2? konum = null, string ses = null, int yer = -1, bool duraklat = false)
    {
        while (olaylar.Count > 80) olaylar.Dequeue();
        olaylar.Enqueue(new Olay { tur = tur, metin = metin, konum = konum, ses = ses, yerlesim = yer, duraklat = duraklat });
    }

    /// <summary>Haber defterine yazar (kalici).</summary>
    void HaberYaz(OlayTur tur, string metin, Vector2? konum = null)
    {
        if (d.haberler.Count >= 160) d.haberler.RemoveRange(0, 40);
        d.haberler.Add(new Haber { saat = d.saat, tur = tur, metin = metin, konum = konum ?? Vector2.zero, konumVar = konum.HasValue });
    }

    /// <summary>Hem bildirim hem haber.</summary>
    void Duyur(OlayTur tur, string metin, Vector2? konum = null, string ses = null, int yer = -1, bool duraklat = false)
    {
        HaberYaz(tur, metin, konum);
        Bildir(tur, metin, konum, ses, yer, duraklat);
    }

    // ------------------------------------------------------------------ bayraklar
    public float Bayrak(string ad) => d.bayrak.TryGetValue(ad, out var v) ? v : 0;
    void BayrakYaz(string ad, float v) => d.bayrak[ad] = v;

    /// <summary>Bir kez gosterilen ogretici ipucu.</summary>
    void Ipucu(string ad, string metin)
    {
        if (Bayrak("ipucu_" + ad) > 0) return;
        BayrakYaz("ipucu_" + ad, 1);
        Bildir(OlayTur.Bilgi, metin);
    }

    // ------------------------------------------------------------------ zorluk ve kucuk yardimcilar
    static readonly float[] ZorlukMaas = { .55f, .72f, .9f }, ZorlukHaydut = { .82f, 1f, 1.2f }, ZorlukYz = { .85f, 1f, 1.18f }, ZorlukIyilesme = { 1.35f, 1f, .8f };
    int Zorluk => Mathf.Clamp(d.zorluk, 0, 2);
    int Yt(Yetenek y) => d.oyuncu.yetenek[(int)y];
    static float Uz(Vector2 a, Vector2 b) => (a - b).magnitude;
    static float Uz2(Vector2 a, Vector2 b) => (a - b).sqrMagnitude;

    /// <summary>Kayittan hemen once: zar ve acik karsilasma durumu SeferDurum'a islenir.</summary>
    public void KayitOncesi()
    {
        d.rastgele = zar.s;
        if (karsilasma != null) d.acikKarsilasma = karsilasma;
    }
}
