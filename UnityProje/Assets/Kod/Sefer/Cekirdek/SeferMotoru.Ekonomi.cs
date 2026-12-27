using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Gelir, pazar, mallar, dukkan, gonullu havuzu, yapilar ve yerlesimlerin gunluk hesabi.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ gelir ve gider
    const float YZ_MAAS = .42f;                                     // yapay zeka birlikleri indirimli maas alir
    const float DEVLET_TABAN = 170;                                 // hukumdarin kendi malikaneleri: toprak kaybeden devlet hemen cokmesin

    /// <summary>Yerlesimin gunluk vergisi.</summary>
    public float VergiGeliri(int yer)
    {
        var y = Yer(yer);
        if (y == null || y.devlet == HAYDUT || y.kusatan >= 0) return 0;
        float k = y.tur == YerTur.Sehir ? .085f : y.tur == YerTur.Kale ? .20f : .13f;
        float v = y.nufus * k * (.35f + .75f * y.zenginlik / 100) * (.35f + .65f * y.sadakat / 100) * (1 + .08f * y.yapi[(int)Yapi.Ambar]);
        if (d.saat - y.yagmaT < 120) v *= .4f;
        if (y.devlet == OYUNCU)
        {
            // yapay zekanin aksine oyuncunun taban geliri yok: ilk kaleler bol kazandirir, genis topraklarin yonetimi pahalidir
            v *= Mathf.Lerp(1.4f, .8f, (KaleSayisi(OYUNCU) - 1) / 7f) * (1 + .02f * Yt(Yetenek.Ticaret));
            if (KrallikVar && DevletAl(OYUNCU).baskent == yer) v = v * 1.35f + 80;                // hukumdarin kendi gelirleri
        }
        return v;
    }

    public float GunlukGelir(int devlet)
    {
        float t = devlet < 3 && !d.devletler[devlet].yikildi ? DEVLET_TABAN : 0;
        foreach (var y in d.yerlesimler) if (y.devlet == devlet) t += VergiGeliri(y.id);
        return t;
    }

    public float GunlukGider(int devlet)
    {
        if (devlet == OYUNCU) return GunlukMaas(OyuncuGrup) + GarnizonMaasi(OYUNCU);
        float t = GarnizonMaasi(devlet) * YZ_MAAS;
        foreach (var g in d.gruplar) if (g.devlet == devlet && g.tur == GrupTur.Lord) t += HamMaas(g.askerler) * YZ_MAAS;
        return t;
    }

    // ------------------------------------------------------------------------------------------ mallar: arz talep
    static readonly Dictionary<string, float> tuketim = new Dictionary<string, float>
    {
        ["bugday"] = 1.6f, ["tuz"] = .8f, ["balik"] = 1.1f, ["odun"] = 1.2f, ["demir"] = .8f, ["kurk"] = .5f, ["deri"] = .7f, ["yun"] = .8f, ["kumas"] = .45f,
            ["at"] = .35f
    };

    static float Ihtiyac(Yerlesim y, string mal) => (y.tur == YerTur.Sehir ? 28 : y.tur == YerTur.Kale ? 13 : 11) * (tuketim.TryGetValue(mal, out var t) ? t : .6f);

    /// <summary>Malin bu yerlesimde kendiliginden varacagi stok: ureten yerde bol, uzak kulturde kit.</summary>
    float DengeStok(Yerlesim y, string mal)
    {
        float k = .50f;
        if (y.uretim == mal) k = 2.4f;
        else foreach (var t in DunyaUret.Yerler) if (t.uretim == mal && t.kultur == y.kultur) { k = 1.25f; break; }
        return Ihtiyac(y, mal) * k;
    }

    /// <summary>1 = taban fiyat. Stok azaldikca yukselir.</summary>
    float MalK(Yerlesim y, string mal, float ekStok = 0)
    {
        float i = Ihtiyac(y, mal), s = (y.stok.TryGetValue(mal, out var v) ? v : i) + ekStok;
        float k = Mathf.Pow((i + 1) / (Mathf.Max(0, s) + 1), .72f);
        if (y.kusatan >= 0) k *= 1.3f;
        return Mathf.Clamp(k, .45f, 2.1f);
    }

    static string MalKimlik(string mal) => mal != null && mal.StartsWith("mal:", StringComparison.Ordinal) ? mal.Substring(4) : mal;

    /// <summary>Bir birimin fiyati. alis: oyuncu satin alirken. mal "demir" ya da "mal:demir" olabilir.</summary>
    public int MalFiyat(int yer, string mal, bool alis) => MalBirim(Yer(yer), MalKimlik(mal), alis, 0);

    int MalBirim(Yerlesim y, string mal, bool alis, float ekStok)
    {
        var t = Esyalar.Bul("mal:" + mal);
        if (y == null || t == null) return 0;
        float k = MalK(y, mal, ekStok) * t.fiyat;
        int al = Mathf.Max(2, Mathf.RoundToInt(k * 1.06f * (1 - .015f * Yt(Yetenek.Ticaret))));
        return alis ? al : Mathf.Clamp(Mathf.RoundToInt(k * .80f * (1 + .006f * Yt(Yetenek.Ticaret))), 1, al - 1);
    }

    /// <summary>Toplu alimin toplam bedeli (her birim fiyati biraz yukseltir).</summary>
    public int MalTutar(int yer, string mal, int adet, bool alis)
    {
        mal = MalKimlik(mal);
        int t = 0;
        for (int i = 0; i < adet; i++) t += MalBirim(Yer(yer), mal, alis, alis ? -i : i);
        return t;
    }

    public Cevap MalAl(int yer, string mal, int adet)
    {
        mal = MalKimlik(mal);
        var y = Yer(yer);
        if (y == null || adet <= 0 || Esyalar.Bul("mal:" + mal) == null) return Cevap.Hayir("Geçersiz istek.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Alışveriş için içeride olmalısın.");
        int n = 0, tutar = 0;
        while (n < adet && y.stok.TryGetValue(mal, out var s) && s >= 1)
        {
            int f = MalBirim(y, mal, true, 0);
            if (d.oyuncu.altin < f) break;
            d.oyuncu.altin -= f;
            tutar += f;
            y.stok[mal] = s - 1;
            n++;
        }
        if (n == 0) return Cevap.Hayir(y.stok.TryGetValue(mal, out var kalan) && kalan >= 1 ? "Altının yetmiyor." : "Bu maldan burada kalmadı.");
        EnvanterEkle(new Esya("mal:" + mal, 1, n));
        GorevVaris(y);
        return Cevap.Tamam($"{n} {Esyalar.Bul("mal:" + mal).ad} alındı: {tutar} altın.");
    }

    public Cevap MalSat(int yer, string mal, int adet)
    {
        mal = MalKimlik(mal);
        var y = Yer(yer);
        if (y == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Satış için içeride olmalısın.");
        Esya e = null;
        foreach (var q in d.oyuncu.envanter) if (q.id == "mal:" + mal) { e = q; break; }
        if (e == null) return Cevap.Hayir("Bu maldan sende yok.");
        int n = Mathf.Min(adet, e.adet), tutar = 0;
        for (int i = 0; i < n; i++)
        {
            tutar += MalBirim(y, mal, false, 0);
            y.stok[mal] = (y.stok.TryGetValue(mal, out var s) ? s : 0) + 1;
        }
        e.adet -= n;
        if (e.adet <= 0) d.oyuncu.envanter.Remove(e);
        d.oyuncu.altin += tutar;
        d.oyuncu.toplamKazanc += tutar;
        y.zenginlik = Mathf.Min(100, y.zenginlik + n * .06f);
        return Cevap.Tamam($"{n} {Esyalar.Bul("mal:" + mal).ad} satıldı: {tutar} altın.");
    }

    // ------------------------------------------------------------------------------------------ erzak
    public int ErzakFiyat(int yer)
    {
        var y = Yer(yer);
        if (y == null) return 9;
        float k = (y.tur == YerTur.Koy ? .85f : y.tur == YerTur.Sehir ? 1 : 1.1f) * Mathf.Lerp(1, (MalK(y, "bugday") + MalK(y, "balik")) * .5f,
            .5f) * (1 - .02f * Yt(Yetenek.Ticaret));
        return Mathf.Max(3, Mathf.RoundToInt(9 * k));
    }

    public Cevap ErzakAl(int yer, int adet)
    {
        var y = Yer(yer);
        if (y == null || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Erzak almak için içeride olmalısın.");
        int f = ErzakFiyat(yer), n = Mathf.Min(adet, d.oyuncu.altin / f);
        if (n <= 0) return Cevap.Hayir("Altının yetmiyor.");
        d.oyuncu.altin -= n * f;
        OyuncuGrup.erzak += n;
        GorevVaris(y);
        return Cevap.Tamam($"{n} erzak alındı ({ErzakGun(OyuncuGrup):0} günlük).");
    }

    // ------------------------------------------------------------------------------------------ dukkan
    public int AlisFiyat(int yer, Esya e)
    {
        if (e == null) return 0;
        var t = Esyalar.Bul(e.id);
        if (t == null) return 0;
        if (t.tur == EsyaTur.Mal) return MalFiyat(yer, e.id, true);
        if (t.tur == EsyaTur.Erzak) return ErzakFiyat(yer);
        var y = Yer(yer);
        float k = 1.12f * (1 - .02f * Yt(Yetenek.Ticaret));
        if (y != null && y.devlet < 3) k *= 1 - Mathf.Clamp(d.devletler[y.devlet].oyuncuIliski, -50, 50) * .0015f;
        if (y != null && t.kultur >= 0 && t.kultur != y.kultur) k *= 1.15f;
        return Mathf.Max(1, Mathf.RoundToInt(Esyalar.Fiyat(e) * k));
    }

    public int SatisFiyat(int yer, Esya e)
    {
        if (e == null) return 0;
        var t = Esyalar.Bul(e.id);
        if (t == null) return 0;
        if (t.tur == EsyaTur.Mal) return MalFiyat(yer, e.id, false);
        var y = Yer(yer);
        float k = .46f * (1 + .03f * Yt(Yetenek.Ticaret)) * (y != null && y.tur == YerTur.Koy ? .85f : 1);
        if (t.tur == EsyaTur.Erzak) return Mathf.Max(1, ErzakFiyat(yer) / 2);
        return Mathf.Max(1, Mathf.RoundToInt(Esyalar.Fiyat(e) * k));
    }

    public Cevap SatinAl(int yer, int dukkanSira, int adet)
    {
        var y = Yer(yer);
        if (y == null || dukkanSira < 0 || dukkanSira >= y.dukkan.Count || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Alışveriş için içeride olmalısın.");
        var e = y.dukkan[dukkanSira];
        int f = AlisFiyat(yer, e), n = Mathf.Min(adet, e.adet, d.oyuncu.altin / Mathf.Max(1, f));
        if (n <= 0) return Cevap.Hayir("Altının yetmiyor.");
        d.oyuncu.altin -= n * f;
        e.adet -= n;
        if (e.adet <= 0) y.dukkan.RemoveAt(dukkanSira);
        EnvanterEkle(new Esya(e.id, e.kalite, n));
        return Cevap.Tamam($"{Esyalar.Ad(e)} alındı: {n * f} altın.");
    }

    public Cevap Sat(int yer, int envanterSira, int adet)
    {
        var y = Yer(yer);
        var l = d.oyuncu.envanter;
        if (y == null || envanterSira < 0 || envanterSira >= l.Count || adet <= 0) return Cevap.Hayir("Geçersiz istek.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Satış için içeride olmalısın.");
        var e = l[envanterSira];
        var t = Esyalar.Bul(e.id);
        if (t != null && t.tur == EsyaTur.Mal) return MalSat(yer, e.id, adet);
        int n = Mathf.Min(adet, e.adet), f = SatisFiyat(yer, e);
        d.oyuncu.altin += n * f;
        d.oyuncu.toplamKazanc += n * f;
        e.adet -= n;
        if (e.adet <= 0) l.RemoveAt(envanterSira);
        if (y.dukkan.Count < 32) y.dukkan.Add(new Esya(e.id, e.kalite, n));
        return Cevap.Tamam($"{Esyalar.Ad(e)} satıldı: {n * f} altın.");
    }

    /// <summary>Butun silah, zirh ve binekleri satar (mallar ve erzak kalir). Arayuzde "Ganimeti sat" dugmesi icin.</summary>
    public Cevap EsyalariSat(int yer)
    {
        var l = d.oyuncu.envanter;
        int once = d.oyuncu.altin, n = 0;
        for (int i = l.Count - 1; i >= 0; i--)
        {
            var t = Esyalar.Bul(l[i].id);
            if (t == null || t.tur == EsyaTur.Mal || t.tur == EsyaTur.Erzak) continue;
            int a = l[i].adet;
            var c = Sat(yer, i, a);
            if (!c.ok) return c;
            n += a;
        }
        return n == 0 ? Cevap.Hayir("Satılacak eşya yok.") : Cevap.Tamam($"{n} parça satıldı: {d.oyuncu.altin - once} altın.");
    }

    public void EnvanterEkle(Esya e)
    {
        var t = e == null ? null : Esyalar.Bul(e.id);
        if (t == null || e.adet <= 0) return;
        if (t.tur == EsyaTur.Erzak) { OyuncuGrup.erzak += e.adet; return; }
        foreach (var q in d.oyuncu.envanter) if (q.id == e.id && q.kalite == e.kalite) { q.adet += e.adet; return; }
        d.oyuncu.envanter.Add(new Esya(e.id, e.kalite, e.adet));
    }

    // ------------------------------------------------------------------------------------------ kusanma
    public bool YuvayaUyar(Esya e, int yuva)
    {
        var t = e == null ? null : Esyalar.Bul(e.id);
        if (t == null || yuva < 0 || yuva > 9) return false;
        switch (t.tur)
        {
            case EsyaTur.Silah: case EsyaTur.Kalkan: return yuva <= Karakter.SILAH4;
            case EsyaTur.Migfer: return yuva == Karakter.MIGFER;
            case EsyaTur.Govde: return yuva == Karakter.GOVDE;
            case EsyaTur.Bacak: return yuva == Karakter.BACAK;
            case EsyaTur.Eldiven: return yuva == Karakter.ELDIVEN;
            case EsyaTur.Pelerin: return yuva == Karakter.PELERIN;
            case EsyaTur.Binek: return yuva == Karakter.BINEK;
            default: return false;
        }
    }

    public Cevap Kusan(int envanterSira, int yuva)
    {
        var l = d.oyuncu.envanter;
        if (envanterSira < 0 || envanterSira >= l.Count) return Cevap.Hayir("Geçersiz istek.");
        var e = l[envanterSira];
        if (!YuvayaUyar(e, yuva)) return Cevap.Hayir("Bu eşya buraya takılamaz.");
        var eski = d.oyuncu.kusanilan[yuva];
        e.adet--;
        if (e.adet <= 0) l.RemoveAt(envanterSira);
        d.oyuncu.kusanilan[yuva] = new Esya(e.id, e.kalite, 1);
        if (eski != null) EnvanterEkle(eski);
        return Cevap.Tamam(Esyalar.Ad(e) + " kuşanıldı.");
    }

    public Cevap Cikar(int yuva)
    {
        if (yuva < 0 || yuva > 9 || d.oyuncu.kusanilan[yuva] == null) return Cevap.Hayir("Bu yuva boş.");
        var e = d.oyuncu.kusanilan[yuva];
        d.oyuncu.kusanilan[yuva] = null;
        EnvanterEkle(e);
        return Cevap.Tamam(Esyalar.Ad(e) + " çıkarıldı.");
    }

    // ------------------------------------------------------------------------------------------ gonullu havuzu ve dukkan tazeleme
    void HavuzTazele(Yerlesim y)
    {
        y.havuzT = d.saat + 48 + zar.A(-6, 6);
        y.havuz.Clear();
        if (y.devlet == HAYDUT) return;
        float k = (.72f + .6f * y.zenginlik / 100) * (y.devlet == OYUNCU ? 1.25f : 1) * (1 + .22f * y.yapi[(int)Yapi.Kisla]);
        float oyuncuK = 1 + Mathf.Clamp(d.oyuncu.itibar, 0, 60) * .006f;
        if (d.saat - y.yagmaT < 96) k *= .35f;
        int a, b, c;
        switch (y.tur)
        {
            case YerTur.Sehir: a = 7 + zar.I(0, 4); b = 4 + zar.I(0, 3); c = 1 + zar.I(0, 3); break;
            case YerTur.Kale: a = 3 + zar.I(0, 3); b = 2 + zar.I(0, 3); c = zar.I(0, 2); break;
            default: a = 7 + zar.I(0, 4); b = zar.I(0, 3); c = 0; break;
        }
        a = Mathf.RoundToInt(a * k * oyuncuK);
        b = Mathf.RoundToInt(b * k * oyuncuK);
        c = Mathf.RoundToInt(c * k);
        for (int i = 0; i < a; i++) Ekle(y.havuz, TurSec(y.kultur, 1, zar).id, 1);
        for (int i = 0; i < b; i++) Ekle(y.havuz, TurSec(y.kultur, 2, zar).id, 1);
        for (int i = 0; i < c; i++) Ekle(y.havuz, TurSec(y.kultur, 3, zar).id, 1);
    }

    static List<EsyaT> dukkanAday = new List<EsyaT>();

    void DukkanDoldur(Yerlesim y)
    {
        y.dukkanT = d.saat + 72 + zar.A(-8, 8);
        y.dukkan.Clear();
        if (y.devlet == HAYDUT) return;
        int ust = y.tur == YerTur.Sehir ? 4 : y.tur == YerTur.Kale ? 3 : 1, n = y.tur == YerTur.Sehir ? 15 : y.tur == YerTur.Kale ? 7 : 4;
        n = Mathf.RoundToInt(n * (.75f + .5f * y.zenginlik / 100));
        if (y.tur != YerTur.Koy)                                                  // temel turler hep bulunsun
        {
            DukkanEkle(y, EsyaTur.Silah, ust);
            DukkanEkle(y, EsyaTur.Kalkan, ust);
            DukkanEkle(y, EsyaTur.Govde, ust);
            DukkanEkle(y, EsyaTur.Migfer, ust);
            DukkanEkle(y, EsyaTur.Bacak, ust);
        }
        if (y.tur == YerTur.Sehir || y.uretim == "at") { DukkanEkle(y, EsyaTur.Binek, 4); DukkanEkle(y, EsyaTur.Binek, 4); }
        for (int i = y.dukkan.Count; i < n; i++)
        {
            float r = zar.F();
            DukkanEkle(y, r < .40f ? EsyaTur.Silah : r < .52f ? EsyaTur.Kalkan : r < .68f ? EsyaTur.Govde : r < .82f ? EsyaTur.Migfer : r < .92f ? EsyaTur.Bacak
                : r < .97f ? EsyaTur.Eldiven : EsyaTur.Pelerin, ust);
        }
    }

    void DukkanEkle(Yerlesim y, EsyaTur tur, int ustKademe)
    {
        dukkanAday.Clear();
        bool yabanci = y.tur == YerTur.Sehir && zar.O(.12f);
        foreach (var t in Esyalar.Hepsi)
        {
            if (t.tur != tur || t.kademe > ustKademe || t.id == "m:tac" || t.id == "s:kilic_sancak" || t.id == "m:kral" || t.id == "m:han"
                || t.id == "m:c_kral") continue;
            if (t.kultur == 3 ? y.tur != YerTur.Koy : !yabanci && t.kultur >= 0 && t.kultur != y.kultur) continue;
            dukkanAday.Add(t);
        }
        if (dukkanAday.Count == 0) return;
        var s = dukkanAday[zar.I(0, dukkanAday.Count)];
        float r = zar.F() - (y.tur == YerTur.Sehir ? .04f : 0) - y.yapi[(int)Yapi.Kisla] * .02f;
        int kalite = r < .01f ? 4 : r < .06f ? 3 : r < .24f ? 2 : r < .86f ? 1 : 0;
        if (y.tur == YerTur.Koy) kalite = Mathf.Min(kalite, 2);
        foreach (var e in y.dukkan) if (e.id == s.id && e.kalite == kalite) { if (s.fiyat < 100) e.adet++; return; }
        y.dukkan.Add(new Esya(s.id, kalite, 1));
    }

    // ------------------------------------------------------------------------------------------ yapilar
    static readonly int[] yapiFiyat = { 520, 380, 460, 420, 300 };
    static readonly float[] yapiCarpan = { 1, 2.1f, 3.8f }, yapiGun = { 1.5f, 3, 5 };
    public static readonly string[] YapiAd = { "Sur", "Kapı", "Okçu Kulesi", "Kışla", "Ambar" };

    /// <summary>Koylerde yalniz Ambar ve Kisla kurulur.</summary>
    public bool YapiUygun(int yer, Yapi y) { var s = Yer(yer); return s != null && (s.tur != YerTur.Koy || y == Yapi.Ambar || y == Yapi.Kisla); }

    /// <summary>Sonraki seviyenin bedeli; en ust seviyede ya da uygun degilse 0.</summary>
    public int YapiFiyat(int yer, Yapi y)
    {
        var s = Yer(yer);
        if (s == null || !YapiUygun(yer, y) || s.yapi[(int)y] >= 3) return 0;
        float k = s.tur == YerTur.Sehir ? 1.35f : s.tur == YerTur.Koy ? .6f : 1;
        return Mathf.RoundToInt(yapiFiyat[(int)y] * yapiCarpan[s.yapi[(int)y]] * k / 10) * 10;
    }

    /// <summary>Sonraki seviyenin suresi (saat).</summary>
    public float YapiSure(int yer, Yapi y)
    {
        var s = Yer(yer);
        if (s == null || s.yapi[(int)y] >= 3) return 0;
        return yapiGun[s.yapi[(int)y]] * 24 * (s.tur == YerTur.Koy ? .7f : 1);
    }

    public string YapiAciklama(Yapi y, int seviye)
    {
        switch (y)
        {
            case Yapi.Sur: return $"Savunma +%{16 * seviye}; surlar ve mazgallar yükselir, okçular daha iyi korunur.";
            case Yapi.Kapi: return $"Kapı canı +%{35 * seviye}, kuşatma hazırlığı +{2 * seviye} saat.";
            case Yapi.OkcuKulesi: return $"Savunma +%{10 * seviye}; {4 * seviye} kule okçusu yuvası.";
            case Yapi.Kisla: return $"Garnizon sınırı +{20 * seviye}, gönüllü sayısı +%{22 * seviye}, garnizon zamanla deneyim kazanır.";
            default: return $"Vergi +%{8 * seviye}, kuşatmada {3 + 2 * seviye} günlük dayanma, sadakat ve zenginlik daha hızlı artar.";
        }
    }

    public Cevap YapiKur(int yer, Yapi y)
    {
        var s = Yer(yer);
        if (s == null || (int)y < 0 || (int)y > 4) return Cevap.Hayir("Geçersiz istek.");
        if (s.devlet != OYUNCU) return Cevap.Hayir("Burası senin değil.");
        if (!YapiUygun(yer, y)) return Cevap.Hayir("Köylere yalnızca Ambar ve Kışla kurulabilir.");
        if (s.insaat >= 0) return Cevap.Hayir($"{YapiAd[s.insaat]} inşaatı sürüyor ({Dil.Sure(s.insaatBiter - d.saat)}).");
        if (s.kusatan >= 0) return Cevap.Hayir("Kuşatma altında inşaat yapılamaz.");
        if (s.yapi[(int)y] >= 3) return Cevap.Hayir("Bu yapı en üst seviyede.");
        int f = YapiFiyat(yer, y);
        if (d.oyuncu.altin < f) return Cevap.Hayir($"{f} altın gerekiyor.");
        d.oyuncu.altin -= f;
        s.insaat = (int)y;
        s.insaatBiter = d.saat + YapiSure(yer, y);
        return Cevap.Tamam($"{YapiAd[(int)y]} inşaatı başladı: {Dil.Sure(YapiSure(yer, y))}.");
    }

    void InsaatBitir(Yerlesim y)
    {
        int i = y.insaat;
        y.insaat = -1;
        if (i < 0 || i > 4) return;
        y.yapi[i] = Mathf.Min(3, y.yapi[i] + 1);
        if (y.devlet == OYUNCU) Duyur(OlayTur.Iyi, $"{Dil.De(y.ad)} {YapiAd[i]} seviye {y.yapi[i]} tamamlandı.", y.konum, "insaat", y.id);
    }

    // ------------------------------------------------------------------------------------------ savunma
    /// <summary>Surlarin savunmaya katkisi (1 = acik arazi).</summary>
    static float SurK(Yerlesim y) => y.tur == YerTur.Koy ? 1.05f : (y.tur == YerTur.Sehir ? 1.42f
        : 1.36f) + .16f * y.yapi[(int)Yapi.Sur] + .06f * y.yapi[(int)Yapi.Kapi] + .10f * y.yapi[(int)Yapi.OkcuKulesi];

    /// <summary>Saldiranin karsisina cikacak guc: garnizon ve iceridekiler, sur etkisiyle.</summary>
    public float SavunmaGucu(int yer)
    {
        var y = Yer(yer);
        if (y == null) return 0;
        float g = Guc(y.garnizon);
        if (y.tur == YerTur.Koy) g += MilisSayisi(y) * .8f;
        foreach (var q in d.gruplar) if (q.yerlesim == yer && !q.silindi && !Dusman(q.devlet, y.devlet) && q.tur != GrupTur.Kervan
            && q.tur != GrupTur.Koylu) g += GrupGuc(q);
        return g * SurK(y);
    }

    /// <summary>Asker basina ortalama guc (1 = acemi, 2 = usta).</summary>
    static float OrtGuc(List<AskerYigin> l) { int n = Say(l); return n > 0 ? Guc(l) / n : 0; }

    static int MilisSayisi(Yerlesim y) => Mathf.Clamp(Mathf.RoundToInt(y.nufus / 45), 3, 12);

    static int GarnizonHedef(Yerlesim y) => y.id == KARGAYUVA && y.devlet == HAYDUT ? 34 : (y.tur == YerTur.Sehir ? 58 : 38) + 8 * y.yapi[(int)Yapi.Kisla];

    // ------------------------------------------------------------------------------------------ gunluk
    void YerlesimGunluk(Yerlesim y)
    {
        y.gunT += 24;
        bool kusatma = y.kusatan >= 0, bizim = y.devlet == OYUNCU;
        float nufusTavan = y.tur == YerTur.Sehir ? 4200 : y.tur == YerTur.Kale ? 950 : 560;
        if (!kusatma) y.nufus += (nufusTavan - y.nufus) * .006f * (.5f + y.zenginlik / 100);
        float zh = (y.tur == YerTur.Sehir ? 60 : y.tur == YerTur.Kale ? 46 : 50) + 6 * y.yapi[(int)Yapi.Ambar] + (bizim ? Mathf.Min(10, d.oyuncu.itibar * .1f) : 0);
        y.zenginlik = Mathf.Clamp(y.zenginlik + (kusatma ? -3 : (zh - y.zenginlik) * .05f), 5, 100);
        float sh = (y.ilkDevlet == y.devlet ? 72 : y.kultur == d.devletler[y.devlet].kultur ? 58 : 48) + 4 * y.yapi[(int)Yapi.Ambar] + (bizim
            ? Mathf.Clamp(d.oyuncu.itibar * .15f, -10, 16) : 0);
        y.sadakat = Mathf.Clamp(y.sadakat + (kusatma ? -1 : (sh - y.sadakat) * .07f), 0, 100);
        if (!kusatma)
        {
            float tavan = 60 + 30 * y.yapi[(int)Yapi.Ambar];
            y.erzak = Mathf.Min(tavan, y.erzak + tavan * .2f);
            foreach (var (mal, _, _, _) in Esyalar.Mallar)
            {
                float s = y.stok.TryGetValue(mal, out var v) ? v : 0;
                y.stok[mal] = s + (DengeStok(y, mal) - s) * .13f;
            }
            if (d.saat >= y.havuzT) HavuzTazele(y);
            if (d.saat >= y.dukkanT) DukkanDoldur(y);
            if (d.saat >= y.teklifT) TeklifTazele(y);
        }
        foreach (var a in y.garnizon) a.xp += a.saglam * (.8f + 1.6f * y.yapi[(int)Yapi.Kisla]);
        if (y.tur == YerTur.Sehir && d.saat > y.turnuvaT + TURNUVA_SURE) y.turnuvaT = d.saat + 24 * zar.A(4, 8);
        Iyilestir(y.garnizon, 24, .4f);
        if (bizim)
        {
            if (y.tur == YerTur.Koy) return;
            // halk kendi kalesini bos birakmaz: sadakat yerindeyse garnizona gonullu yazilir
            int gonullu = 20 + 7 * y.yapi[(int)Yapi.Kisla] + (y.tur == YerTur.Sehir ? 10 : 0);
            if (!kusatma && y.sadakat > 30 && SayTum(y.garnizon) < gonullu) Ekle(y.garnizon, Askerler.Acemi(y.kultur), Mathf.Min(y.sadakat > 55 ? 3
                : 2, gonullu - SayTum(y.garnizon)));
            if (!kusatma && OrtGuc(y.garnizon) < 1.45f + .15f * y.yapi[(int)Yapi.Kisla]) Terfi(y.garnizon, 2 + y.yapi[(int)Yapi.Kisla], zar);   // surda talim
            if (y.ilkDevlet != OYUNCU) SadakatUyari(y);
            return;
        }
        if (y.devlet == HAYDUT)
        {
            if (!kusatma && y.tur != YerTur.Koy && SayTum(y.garnizon) < GarnizonHedef(y)) AskerUret(y.garnizon, 3, 2, .3f, zar);
            return;
        }
        YzYerlesimGunluk(y, kusatma);
    }

    /// <summary>Yapay zeka devletinin yerlesimi: vergi hazineye, garnizon takviyesi, insaat, isyan.</summary>
    void YzYerlesimGunluk(Yerlesim y, bool kusatma)
    {
        var v = d.devletler[y.devlet];
        v.hazine += VergiGeliri(y.id) - HamMaas(y.garnizon) * GARNIZON_MAAS * YZ_MAAS;
        if (y.tur == YerTur.Koy || kusatma) return;
        int hedef = Mathf.RoundToInt(GarnizonHedef(y) * (d.zorluk == 2 && y.devlet < 3 ? 1.1f : 1)), var_ = SayTum(y.garnizon);
        if (var_ < hedef && v.hazine > 60)
        {
            int n = Mathf.Min(hedef - var_, var_ < hedef / 2 ? 6 : 3, (int)(v.hazine / 26));
            AskerUret(y.garnizon, y.kultur, n, .34f, zar);
            v.hazine -= n * 26;
        }
        else if (v.hazine > 900 && zar.O(.35f) && OrtGuc(y.garnizon) < 1.95f) { v.hazine -= 60 * Terfi(y.garnizon, 2, zar); }
        if (y.insaat < 0 && v.hazine > 3600 && zar.O(v.kisilik == Kisilik.Tuccar || v.kisilik == Kisilik.Savunmaci ? .14f : .07f))
        {
            int s = zar.I(0, 5);
            if (y.yapi[s] < 3)
            {
                v.hazine -= YapiFiyat(y.id, (Yapi)s) * .8f;
                y.insaat = s;
                y.insaatBiter = d.saat + YapiSure(y.id, (Yapi)s);
            }
        }
        // isyan: fethedilmis, sevilmeyen ve bos birakilmis kale eski sahibine doner
        if (y.ilkDevlet == y.devlet || y.ilkDevlet > 2 || d.saat - y.sonFetih < 24 * 6) return;
        int genis = Mathf.Max(0, KaleSayisi(y.devlet) - 4);
        if ((y.sadakat < 42 && var_ < 24 && zar.O(.10f)) || (genis > 0 && y.sadakat < 56 && zar.O(.02f * genis))) Isyan(y);
    }

    void SadakatUyari(Yerlesim y)
    {
        if (y.sadakat < 24 && SayTum(y.garnizon) < 8 && d.saat - y.sonFetih > 24 * 6)
        {
            if (Bayrak("isyan" + y.id) < 1) { BayrakYaz("isyan" + y.id, 1);
                Duyur(OlayTur.Kotu, $"{Dil.De(y.ad)} huzursuzluk büyüyor. Garnizon bırakmazsan isyan çıkabilir.", y.konum, "yenilgi", y.id); }
            else if (zar.O(.2f) && !(y.ilkDevlet == HAYDUT)) Isyan(y);
        }
        else if (Bayrak("isyan" + y.id) > 0 && y.sadakat > 35) BayrakYaz("isyan" + y.id, 0);
    }

    // ------------------------------------------------------------------------------------------ yerlesime girme, dinlenme, yagma
    /// <summary>Oyuncu bu yerlesime girebilir mi? Giremiyorsa nedeni.</summary>
    public bool Girilir(Yerlesim y, out string neden)
    {
        neden = "";
        if (y == null) { neden = "Yer bulunamadı."; return false; }
        if (y.kusatan >= 0 && y.kusatan != 0) { neden = $"{y.ad} kuşatma altında; içeri girmek için kuşatmayı yarmalısın."; return false; }
        if (y.devlet == OYUNCU) return true;
        if (y.devlet == HAYDUT) { neden = $"{y.ad} haydutların elinde. Kapılar kapalı, surlarda okçular var."; return false; }
        if (Dusman(OYUNCU, y.devlet)) { neden = $"{y.ad} {Dil.In(DevletAl(y.devlet).ad)} toprağı ve onlarla savaştasın."; return false; }
        if (DevletAl(y.devlet).oyuncuIliski <= -60) { neden = $"{Dil.De(y.ad)} istenmiyorsun; nöbetçiler kapıyı açmıyor."; return false; }
        return true;
    }
    public bool Girilir(int yer) => Girilir(Yer(yer), out _);

    /// <summary>Yakindaki (12 birim) yerlesime girer. GitYerlesim varinca bunu kendisi cagirir.</summary>
    public Cevap YerlesimeGir(int yer)
    {
        var y = Yer(yer);
        var g = OyuncuGrup;
        if (y == null) return Cevap.Hayir("Yer bulunamadı.");
        if (g.yerlesim == yer) return Cevap.Tamam();
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Önce karşılaşmayı çöz.");
        if (Uz(g.konum, y.konum) > 12) return Cevap.Hayir("Önce yanına gitmelisin.");
        if (!Girilir(y, out string neden)) { Dur(); return Cevap.Hayir(neden); }
        if (g.durum == GrupDurum.Kusat) KusatmaBirak();
        g.yerlesim = yer;
        g.konum = y.konum;
        g.durum = GrupDurum.Yerlesimde;
        g.hedefTur = HedefTur.Yok;
        g.hedefId = -1;
        YolSil(g);
        Bildir(OlayTur.Bilgi, y.ad, y.konum, null, yer, true);
        GorevVaris(y);
        Imece(y);
        if (y.tur == YerTur.Koy) Ipucu("koy", "Köylerde gönüllü toplayabilir, ucuz erzak alabilir ve köylülerin işlerini üstlenebilirsin.");
        else if (y.tur == YerTur.Sehir) Ipucu("sehir", "Şehirlerde en iyi silahlar, usta askerler ve turnuvalar vardır. Ganimetini burada sat.");
        else if (y.devlet == OYUNCU) Ipucu("kale", "Kalende garnizon bırak, surları güçlendir. Boş kale davetiyedir.");
        return Cevap.Tamam(y.ad);
    }

    /// <summary>Dibe vurana el uzatilir: parasiz ve askersiz kalan oyuncu ayni islere bastan mahkum olmasin (sekiz gunde bir).</summary>
    void Imece(Yerlesim y)
    {
        var g = OyuncuGrup;
        if (SayTum(g.askerler) >= 8 || d.oyuncu.altin >= 90 || d.saat < 72 || d.saat < Bayrak("imece")) return;
        BayrakYaz("imece", (float)d.saat + 24 * 8);
        Ekle(g.askerler, Askerler.Acemi(y.kultur), 6);
        d.oyuncu.altin += 160;
        g.maasBorcu = 0;
        g.erzak += 6;
        g.moral = Mathf.Max(g.moral, 50);
        Duyur(OlayTur.Iyi, $"{y.ad} halkı seni unutmamış: 6 gönüllü, 160 altın ve yol azığı verdiler.", y.konum, "gorev", y.id);
    }

    /// <summary>Yerlesimden cikar. Kusatma altindaysa huruc karsilasmasi acilir.</summary>
    public void YerlesimdenCik()
    {
        var g = OyuncuGrup;
        if (g.yerlesim < 0 || karsilasma != null) return;
        var y = Yer(g.yerlesim);
        if (y.kusatan > 0 && GrupBul(y.kusatan) is Grup ks && Dusman(OYUNCU, ks.devlet))
        {
            KarsilasmaAc(KarsilasmaTur.GrubaSaldirdin, ks, y.id);
            return;
        }
        g.yerlesim = -1;
        g.durum = GrupDurum.Bekle;
    }

    /// <summary>Handa dinlenme bedeli (kendi yerlesiminde bedava).</summary>
    public int DinlenBedeli(int yer, float saat)
    {
        var y = Yer(yer);
        return y == null || y.devlet == OYUNCU ? 0 : Mathf.CeilToInt((4 + SayTum(OyuncuGrup.askerler) * .25f) * saat / 8);
    }

    /// <summary>Zamani saat kadar ileri sarar; can ve yaralilar hizli iyilesir. Kusatma ya da karsilasma olursa yarida kesilir.</summary>
    public Cevap Dinlen(int yer, float saat)
    {
        var y = Yer(yer);
        var g = OyuncuGrup;
        if (y == null || g.yerlesim != yer) return Cevap.Hayir("Dinlenmek için yerleşimin içinde olmalısın.");
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Şimdi dinlenilemez.");
        if (!(saat > 0)) return Cevap.Hayir("Geçersiz süre.");
        saat = Mathf.Min(saat, 72);
        int bedel = Mathf.Min(DinlenBedeli(yer, saat), d.oyuncu.altin);            // parasi yetmeyen ahirda yatar: dinlenme hic engellenmez
        d.oyuncu.altin -= bedel;
        bool kusatmaVardi = y.kusatan >= 0;
        float gecen = 0;
        while (gecen < saat && karsilasma == null)
        {
            AltAdim(AZAMI_ADIM);
            gecen += AZAMI_ADIM;
            d.oyuncu.can = Mathf.Min(1, d.oyuncu.can + AZAMI_ADIM / 24 * 1.2f);
            Iyilestir(g.askerler, AZAMI_ADIM, .5f);
            if (!kusatmaVardi && y.kusatan >= 0) break;
            if (g.yerlesim != yer) break;
        }
        d.rastgele = zar.s;
        return gecen + .3f >= saat ? Cevap.Tamam($"{Dil.Sure(saat)} dinlendiniz.") : Cevap.Tamam($"Dinlenme {Dil.Sure(gecen)} sonra yarıda kesildi.");
    }

    /// <summary>Koyu yagmalar: altin, erzak, mal; itibar ve iliski duser, o devletle savas demektir.</summary>
    public Cevap KoyYagmala(int yer)
    {
        var y = Yer(yer);
        var g = OyuncuGrup;
        if (y == null || y.tur != YerTur.Koy) return Cevap.Hayir("Yalnızca köyler yağmalanabilir.");
        if (y.devlet == OYUNCU) return Cevap.Hayir("Kendi köyünü yağmalayamazsın.");
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Önce karşılaşmayı çöz.");
        if (g.yerlesim != yer && Uz(g.konum, y.konum) > KAPI + 4) return Cevap.Hayir("Önce köye yaklaşmalısın.");
        if (d.saat - y.yagmaT < 24 * 6) return Cevap.Hayir("Köyde alınacak bir şey kalmamış.");
        if (Say(g.askerler) < 8) return Cevap.Hayir("Köylüler direnir; en az 8 sağlam asker gerekir.");
        g.yerlesim = -1;
        g.durum = GrupDurum.Bekle;
        int altin = Mathf.RoundToInt(y.nufus * .45f * (.4f + y.zenginlik / 100));
        d.oyuncu.altin += altin;
        d.oyuncu.toplamKazanc += altin;
        g.erzak += 12;
        if (!string.IsNullOrEmpty(y.uretim)) EnvanterEkle(new Esya("mal:" + y.uretim, 1, 5));
        YagmaIsle(y);
        ItibarVer(-8);
        IliskiDegistir(y.devlet, -25);
        if (y.devlet < 3 && !Dusman(OYUNCU, y.devlet)) SavasBaslat(OYUNCU, y.devlet, $"{Dil.In(y.ad)} yağmalanması");
        HaberYaz(OlayTur.Kotu, $"{d.oyuncu.ad} {Dil.I(y.ad)} yağmaladı.", y.konum);
        return Cevap.Tamam($"Yağma: {altin} altın, 12 erzak" + (string.IsNullOrEmpty(y.uretim) ? "." : $", 5 {Esyalar.Bul("mal:" + y.uretim).ad}."));
    }

    void YagmaIsle(Yerlesim y)
    {
        y.yagmaT = d.saat;
        y.zenginlik = Mathf.Max(5, y.zenginlik - 26);
        y.nufus *= .93f;
        y.sadakat = Mathf.Max(0, y.sadakat - 12);
        y.havuz.Clear();
        foreach (var (mal, _, _, _) in Esyalar.Mallar) if (y.stok.TryGetValue(mal, out var s)) y.stok[mal] = s * .4f;
    }
}
