using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Sefer haritasinin butun arayuzu. DunyaGorunum bu bileseni ekler ve Kur() cagirir.
/// Harita ustu gostergeleri tutar, ekranlari acar/kapatir, motorun olaylarini bildirime cevirir, kisayollari dinler.
/// </summary>
public class SeferArayuz : MonoBehaviour
{
    public static SeferArayuz I;
    public Canvas tuval;
    public RectTransform harita, ekranKok;
    public SeferEkran ekran { get; private set; }

    UstCubuk ust;
    ZamanKutusu zaman;
    AltMenu menu;
    MiniHarita mini;
    GorevIzle gorev;
    BildirimPaneli bildirim;
    KusatmaPaneli kusatma;
    HaritaIpucu ipucu;
    MesajSeridi mesaj;
    Ogretici ogretici;
    float tazeT;
    int sonYer = -2;
    double sonOtoGun;
    bool kuruldu;
    static MotorKapi M => MotorKapi.M;

    public void Kur()
    {
        I = this;
        tuval = UI.Tuval("SeferArayuz", 20);
        tuval.transform.SetParent(transform);
        var kok = (RectTransform)tuval.transform;
        harita = UI.Dolu(kok, "harita");
        ekranKok = UI.AltTuval(kok, "ekranlar", true);
        ust = new UstCubuk(harita);
        zaman = new ZamanKutusu(harita);
        menu = new AltMenu(harita, this);
        mini = new MiniHarita(harita);
        gorev = new GorevIzle(harita, this);
        bildirim = new BildirimPaneli(harita, this);
        kusatma = new KusatmaPaneli(harita, this);
        ogretici = new Ogretici(harita, this);
        mesaj = new MesajSeridi();
        ipucu = new HaritaIpucu();
        kuruldu = true;
        DunyaGorunum.kilit = false;
        sonOtoGun = M.D.Gun;
        Tazele();
        // savastan donus: ganimet ekrani
        if (SeferMotoru.I.sonOzet != null) { var o = SeferMotoru.I.sonOzet; SeferMotoru.I.sonOzet = null; Ac(new GanimetEkran(o)); }
        ogretici.Baslat();
    }

    void OnDestroy()
    {
        if (I != this) return;
        I = null;
        DunyaGorunum.kilit = false;
        Kutu.HepsiniKapat();
        ipucu?.Kapat();
        mesaj?.Yok();
    }

    // ---------------------------------------------------------------- ekranlar
    public void Ac(SeferEkran e)
    {
        KapatIc();
        ekran = e;
        DunyaGorunum.kilit = true;
        e.Ac(this, ekranKok);
        Ses.Cal2("sayfa", .6f);
    }

    public void Kapat()
    {
        if (ekran == null) return;
        KapatIc();
        Tazele();
    }

    void KapatIc()
    {
        if (ekran == null) return;
        var e = ekran;
        ekran = null;
        DunyaGorunum.kilit = false;
        e.Kapandi();
    }

    /// <summary>Ayni ekran aciksa kapatir, degilse acar (kisayol davranisi).</summary>
    public void Gecis<T>(Func<T> yap) where T : SeferEkran
    {
        if (ekran is T) { Kapat(); return; }
        if (ekran != null && !ekran.Kapatilir) return;
        Ac(yap());
    }

    /// <summary>Motor cevabini oyuncuya bildirir, basariliysa sesi calar ve her seyi tazeler.</summary>
    public bool Yap(Cevap c, string ses = null)
    {
        if (!string.IsNullOrEmpty(c.mesaj)) mesaj.Goster(c.mesaj, c.ok ? UI.Krem : UI.Kirmizi);
        if (c.ok && ses != null) Ses.Cal2(ses, .7f);
        ekran?.Yenile();
        Tazele();
        return c.ok;
    }

    public void Mesaj(string m, Color? c = null) => mesaj.Goster(m, c ?? UI.Krem);

    /// <summary>Harita ustundeki butun gostergeleri hemen tazeler.</summary>
    public void Tazele()
    {
        if (!kuruldu) return;
        tazeT = .25f;
        ust.Tazele();
        zaman.Tazele();
        menu.Tazele();
        gorev.Tazele();
        kusatma.Tazele();
        mini.Tazele();
    }

    // ---------------------------------------------------------------- dongu
    void Update()
    {
        if (!kuruldu || SeferMotoru.I == null) return;
        float dt = Time.unscaledDeltaTime;
        OlaylariIsle();
        KarsilasmaBak();
        YerlesimBak();
        OtoKayit();
        Kisayol();
        tazeT -= dt;
        if (tazeT <= 0) Tazele();
        bool haritaAcik = ekran == null && !Kutu.Acik;
        if (harita.gameObject.activeSelf != haritaAcik && !(ekran is DuraklatEkran)) harita.gameObject.SetActive(haritaAcik || ekran == null);
        ipucu.Adim(haritaAcik);
        bildirim.Adim(dt);
        mini.Adim();
        ogretici.Adim(haritaAcik);
        mesaj.Adim(dt);
        ekran?.Adim(dt);
        M.D.oynanan += dt;
    }

    void OlaylariIsle()
    {
        var q = SeferMotoru.I.olaylar;
        for (int i = 0; i < 6 && q.Count > 0; i++)
        {
            var o = q.Dequeue();
            // varis bildirimi yalniz yer adidir; ekran zaten acilacagi icin yazilmaz
            bool varis = o.yerlesim >= 0 && o.duraklat && o.metin == M.D.yerlesimler[o.yerlesim].ad;
            if (!string.IsNullOrEmpty(o.metin) && !varis) bildirim.Ekle(o);
            if (!string.IsNullOrEmpty(o.ses)) Ses.Cal2(o.ses, .7f);
            if (o.duraklat) DunyaGorunum.dur = true;
            // giremedigimiz bir yerlesimin kapisina vardik
            if (o.yerlesim >= 0 && o.duraklat && M.G.yerlesim < 0 && ekran == null && SeferMotoru.I.karsilasma == null && KapidaMi(o.yerlesim)) Ac(new YerlesimEkran(o.yerlesim));
        }
    }

    static bool KapidaMi(int yer) => M.KapidakiYer == yer && M.G.durum != GrupDurum.Kusat && !M.Girilir(yer);

    void KarsilasmaBak()
    {
        var k = SeferMotoru.I.karsilasma;
        if (k == null || ekran is KarsilasmaEkran || Kutu.Acik) return;
        if (ekran is GanimetEkran) return;
        Ac(new KarsilasmaEkran(k));
    }

    void YerlesimBak()
    {
        int y = M.G.yerlesim;
        if (y == sonYer) return;
        sonYer = y;
        if (y >= 0 && ekran == null) Ac(new YerlesimEkran(y));
    }

    /// <summary>Her oyun gununde bir otomatik kayit.</summary>
    void OtoKayit()
    {
        if (M.D.Gun == (int)sonOtoGun || ekran != null || SeferMotoru.I.karsilasma != null) return;
        sonOtoGun = M.D.Gun;
        M.KayitYaz(Kayit.OTOMATIK);
    }

    void Kisayol()
    {
        var k = Keyboard.current;
        if (k == null || UI.Yaziliyor) return;
        if (k.escapeKey.wasPressedThisFrame)
        {
            if (Kutu.Geri()) return;
            if (ekran != null) { if (ekran.Kapatilir) ekran.EscIle(this); return; }
            Ac(new DuraklatEkran());
            return;
        }
        if (Kutu.Acik) return;
        if (TusAyar.Basildi(Tus.Envanter)) Gecis(() => new EnvanterEkran());
        else if (TusAyar.Basildi(Tus.Ordu)) Gecis(() => new OrduEkran());
        else if (TusAyar.Basildi(Tus.Karakter)) Gecis(() => new KarakterEkran());
        else if (TusAyar.Basildi(Tus.Gorevler)) Gecis(() => new GorevEkran());
        else if (TusAyar.Basildi(Tus.Krallik)) Gecis(() => new KrallikEkran(0));
        else if (TusAyar.Basildi(Tus.HizliKayit) && ekran == null) Yap(M.KayitYaz("yuva_1"), "muhur");
        if (ekran != null) return;
        if (TusAyar.Basildi(Tus.HaritaDur)) zaman.Dur();
        else if (TusAyar.Basildi(Tus.Hiz1)) zaman.Hiz(0);
        else if (TusAyar.Basildi(Tus.Hiz2)) zaman.Hiz(1);
        else if (TusAyar.Basildi(Tus.Hiz3)) zaman.Hiz(2);
    }

    // ---------------------------------------------------------------- kolayliklar
    /// <summary>Kamerayi noktaya goturur; acik ekran varsa kapatir.</summary>
    public void Odakla(Vector2 p)
    {
        if (ekran != null && ekran.Kapatilir) Kapat();
        if (DunyaGorunum.I) DunyaGorunum.I.Odakla(p);
    }

    /// <summary>Karsilasma secimini uygular ve gereken yere gecer.</summary>
    public void KarsilasmaSonuc(KarsilasmaSecim s)
    {
        if (s == KarsilasmaSecim.Savas) M.KayitYaz(Kayit.SAVASONCESI);
        var g = M.KarsilasmaSec(s);
        KapatIc();
        if (g != null) { M.SavasaGir(g); return; }
        var o = SeferMotoru.I.sonOzet;
        SeferMotoru.I.sonOzet = null;
        if (o != null) Ac(new GanimetEkran(o));
        if (DunyaGorunum.I) DunyaGorunum.I.Tazele();
        Tazele();
    }

    public void SancakDegisti() { if (DunyaGorunum.I) DunyaGorunum.I.Tazele(); Tazele(); }
}
