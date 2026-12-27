using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

/// <summary>Kayit listesinde gosterilen bilgi (dosyanin yalniz ilk satirindan okunur).</summary>
public class KayitBilgi
{
    public string dosya, ad, tarih, karakter, ozet;
    public double oynanan;
    public int gun, seviye, altin, surum;
    public bool otomatik, bozuk;
    public long zaman;                     // siralama icin (UTC tick)
}

/// <summary>
/// Kayit dosyalari. Bicim: 1. satir kucuk JSON baslik, 2. satir "CRC32 xxxxxxxx", 3. satir butun durumun JSON'u.
/// Yazma guvenlidir: gecici dosya + diske bosaltma + yer degistirme; bir onceki surum .yedek olarak kalir.
/// Okurken ana dosya bozuksa kendiliginden yedege dusulur. Surum degisirse Gocur adimlari agac uzerinde calisir.
/// </summary>
public static class Kayit
{
    public static string Klasor;           // Unity tarafi acilista Application.persistentDataPath + "/Kayitlar" atar; testte ayri klasor
    public const string OTOMATIK = "otomatik", SAVASONCESI = "savas_oncesi";   // elle kayitlar: yuva_1 .. yuva_12
    public const string UZANTI = ".json", YEDEK = ".yedek";
    const string BICIM = "DEMIR_SANCAK_KAYIT";

    class Baslik
    {
        public string bicim = BICIM, ad, tarih, karakter, ozet;
        public double oynanan;
        public int gun, seviye, altin, surum, uzunluk;
        public bool otomatik;
        public long zaman;
    }

    // ------------------------------------------------------------------------------------------ genel uyeler
    public static List<KayitBilgi> Listele()
    {
        var r = new List<KayitBilgi>();
        if (string.IsNullOrEmpty(Klasor) || !Directory.Exists(Klasor)) return r;
        var adlar = new List<string>();
        try
        {
            foreach (var f in Directory.GetFiles(Klasor))
            {
                string ad = Path.GetFileName(f);
                if (ad.EndsWith(UZANTI + YEDEK, StringComparison.OrdinalIgnoreCase)) ad = ad.Substring(0, ad.Length - UZANTI.Length - YEDEK.Length);
                else if (ad.EndsWith(UZANTI, StringComparison.OrdinalIgnoreCase)) ad = ad.Substring(0, ad.Length - UZANTI.Length);
                else continue;
                if (!adlar.Contains(ad)) adlar.Add(ad);
            }
        }
        catch (Exception) { return r; }
        foreach (var ad in adlar)
        {
            var b = BaslikOku(Yol(ad)) ?? BaslikOku(Yol(ad) + YEDEK);
            if (b == null)
            {
                r.Add(new KayitBilgi { dosya = ad, ad = ad, bozuk = true, tarih = "", karakter = "", ozet = "Dosya okunamıyor" });
                continue;
            }
            r.Add(new KayitBilgi { dosya = ad, ad = b.ad, tarih = b.tarih, karakter = b.karakter, ozet = b.ozet, oynanan = b.oynanan, gun = b.gun,
                seviye = b.seviye, altin = b.altin, surum = b.surum, otomatik = b.otomatik, zaman = b.zaman });
        }
        r.Sort((x, y) => y.zaman.CompareTo(x.zaman));
        return r;
    }

    public static Cevap Yaz(SeferDurum d, string dosya)
    {
        if (d == null) return Cevap.Hayir("Kaydedilecek sefer yok.");
        if (!AdGecerli(dosya)) return Cevap.Hayir("Kayıt adı geçersiz.");
        if (string.IsNullOrEmpty(Klasor)) return Cevap.Hayir("Kayıt klasörü ayarlanmamış.");
        try
        {
            var m = SeferMotoru.I;
            if (m != null && m.d == d) m.KayitOncesi();
            d.surum = Kayit_.Surum;
            var simdi = DateTime.Now;
            d.tarih = simdi.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
            string govde = Json.Yaz(d);
            var b = new Baslik
            {
                ad = d.kayitAd, tarih = d.tarih, karakter = d.oyuncu.ad, ozet = Ozet(d), oynanan = d.oynanan, gun = d.Gun, seviye = d.oyuncu.seviye,
                    altin = d.oyuncu.altin,
                surum = d.surum, uzunluk = Encoding.UTF8.GetByteCount(govde), otomatik = dosya == OTOMATIK || dosya == SAVASONCESI, zaman = simdi.ToUniversalTime().Ticks
            };
            Directory.CreateDirectory(Klasor);
            GuvenliYaz(Yol(dosya), Paketle(Json.Yaz(b), govde));
            return Cevap.Tamam("Kaydedildi.");
        }
        catch (Exception e) { return Cevap.Hayir("Kaydedilemedi: " + e.Message); }
    }

    /// <summary>Kaydi okur. Ana dosya bozuksa yedegi dener; o zaman donus dolu, hata ise uyari metnidir.</summary>
    public static SeferDurum Oku(string dosya, out string hata)
    {
        hata = "";
        if (!AdGecerli(dosya)) { hata = "Kayıt adı geçersiz."; return null; }
        if (string.IsNullOrEmpty(Klasor)) { hata = "Kayıt klasörü ayarlanmamış."; return null; }
        string yol = Yol(dosya);
        if (!File.Exists(yol) && !File.Exists(yol + YEDEK)) { hata = "Kayıt bulunamadı."; return null; }
        var d = DosyaOku(yol, out string h1);
        if (d != null) return d;
        d = DosyaOku(yol + YEDEK, out _);
        if (d != null) { hata = "Kayıt dosyası bozulmuştu; bir önceki yedekten açıldı."; return d; }
        hata = h1;
        return null;
    }

    public static Cevap Sil(string dosya)
    {
        if (!AdGecerli(dosya) || string.IsNullOrEmpty(Klasor)) return Cevap.Hayir("Kayıt adı geçersiz.");
        try
        {
            string y = Yol(dosya);
            if (!File.Exists(y) && !File.Exists(y + YEDEK)) return Cevap.Hayir("Kayıt bulunamadı.");
            File.Delete(y);
            File.Delete(y + YEDEK);
            File.Delete(y + ".gecici");
            return Cevap.Tamam("Kayıt silindi.");
        }
        catch (Exception e) { return Cevap.Hayir("Silinemedi: " + e.Message); }
    }

    /// <summary>En yeni saglam kaydin dosya adi ("Devam et" dugmesi); yoksa null.</summary>
    public static string SonKayit()
    {
        foreach (var b in Listele()) if (!b.bozuk && b.surum <= Kayit_.Surum) return b.dosya;
        return null;
    }

    // ------------------------------------------------------------------------------------------ dosya
    static string Yol(string dosya) => Path.Combine(Klasor, dosya + UZANTI);

    static bool AdGecerli(string s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 60) return false;
        foreach (char c in s) if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-')) return false;
        return true;
    }

    static void GuvenliYaz(string yol, byte[] veri)
    {
        string gecici = yol + ".gecici", yedek = yol + YEDEK;
        using (var f = new FileStream(gecici, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            f.Write(veri, 0, veri.Length);
            f.Flush(true);
        }
        if (!File.Exists(yol)) { File.Move(gecici, yol); return; }
        if (!BaslikVar(yol)) { File.Delete(yol); File.Move(gecici, yol); return; }   // bozuk ana dosya saglam yedegin ustune yazilmasin
        try { File.Replace(gecici, yol, yedek, true); }
        catch (Exception)
        {
            File.Copy(yol, yedek, true);
            File.Delete(yol);
            File.Move(gecici, yol);
        }
    }

    static byte[] Paketle(string bas, string govde) => Encoding.UTF8.GetBytes(bas + "\nCRC32 " + Crc(bas + "\n" + govde).ToString("x8") + "\n" + govde);

    /// <summary>Hazir govdeyi (JSON) oldugu gibi yazar: goc testleri ve kayit onarma araclari icin.</summary>
    public static void HamYaz(string dosya, string govde, int surum)
    {
        Directory.CreateDirectory(Klasor);
        var b = new Baslik { ad = dosya, surum = surum, uzunluk = Encoding.UTF8.GetByteCount(govde), zaman = DateTime.UtcNow.Ticks };
        GuvenliYaz(Yol(dosya), Paketle(Json.Yaz(b), govde));
    }

    static bool BaslikVar(string yol) => BaslikOku(yol) != null;

    /// <summary>Yalniz ilk satiri okur; dosya boyu baslikla uyusmuyorsa (yarim yazim) null.</summary>
    static Baslik BaslikOku(string yol)
    {
        try
        {
            if (!File.Exists(yol)) return null;
            using (var f = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var t = new byte[8192];
                int n = f.Read(t, 0, t.Length), i = Array.IndexOf(t, (byte)'\n', 0, n);
                if (i <= 0) return null;
                var b = Json.Oku<Baslik>(Encoding.UTF8.GetString(t, 0, i));
                if (b == null || b.bicim != BICIM) return null;
                return f.Length == i + 1 + 15 + b.uzunluk ? b : null;                // "CRC32 xxxxxxxx\n" = 15 bayt
            }
        }
        catch (Exception) { return null; }
    }

    static SeferDurum DosyaOku(string yol, out string hata)
    {
        hata = "Kayıt dosyası bozuk.";
        try
        {
            if (!File.Exists(yol)) return null;
            string s = File.ReadAllText(yol, Encoding.UTF8);
            int a = s.IndexOf('\n'), b = a < 0 ? -1 : s.IndexOf('\n', a + 1);
            if (b < 0) return null;
            string bas = s.Substring(0, a), crc = s.Substring(a + 1, b - a - 1), govde = s.Substring(b + 1);
            if (crc != "CRC32 " + Crc(bas + "\n" + govde).ToString("x8")) return null;
            if (!(Json.Ayristir(govde) is Dictionary<string, object> kok)) return null;
            int surum = kok.TryGetValue("surum", out var v) && v is Json.Sayi sy ? (int)sy.D : 0;
            if (surum > Kayit_.Surum) { hata = "Bu kayıt oyunun daha yeni bir sürümüyle yapılmış."; return null; }
            Gocur(kok, surum);
            var d = Json.Bagla<SeferDurum>(kok);
            if (d == null || !Onar(d)) return null;
            d.surum = Kayit_.Surum;
            hata = "";
            return d;
        }
        catch (Exception e) { hata = "Kayıt okunamadı: " + e.Message; return null; }
    }

    // ------------------------------------------------------------------------------------------ surum gocu
    /// <summary>Her adim agaci bir surum ileri tasir: Adimlar[n], n surumunden n+1'e. Alan adi degisince Kayit_.Surum'u artir ve sona adim ekle.</summary>
    static readonly Action<Dictionary<string, object>>[] Adimlar =
    {
        // 0 -> 1: gelistirme surumlerindeki alan adlari
        k => { AdDegistir(k, "kahraman", "oyuncu"); AdDegistir(k, "zaman", "saat"); AdDegistir(k, "kralliklar", "devletler"); }
    };

    public static void Gocur(Dictionary<string, object> kok, int surum)
    {
        for (int s = Math.Max(0, surum); s < Kayit_.Surum && s < Adimlar.Length; s++) Adimlar[s](kok);
        kok["surum"] = new Json.Sayi(Kayit_.Surum);
    }

    static void AdDegistir(Dictionary<string, object> k, string eski, string yeni)
    {
        if (k.ContainsKey(yeni) || !k.TryGetValue(eski, out var v)) return;
        k[yeni] = v;
        k.Remove(eski);
    }

    /// <summary>Eksik parcalari ilk degerleriyle tamamlar; oynanamaz durumdaysa false.</summary>
    static bool Onar(SeferDurum d)
    {
        if (d.gruplar == null || d.gruplar.Count == 0 || d.gruplar[0] == null || d.gruplar[0].tur != GrupTur.Oyuncu) return false;
        if (d.devletler == null || d.devletler.Count < 5 || d.yerlesimler == null || d.yerlesimler.Count < DunyaUret.Yerler.Length) return false;
        if (d.oyuncu == null) return false;
        d.gruplar.RemoveAll(g => g == null || g.askerler == null);
        d.oyuncu.sancak = d.oyuncu.sancak ?? new Sancak();
        d.gorevler = d.gorevler ?? new List<GorevT>();
        d.haberler = d.haberler ?? new List<Haber>();
        d.savaslar = d.savaslar ?? new List<HaritaSavasi>();
        d.bayrak = d.bayrak ?? new Dictionary<string, float>();
        foreach (var g in d.gruplar) g.askerler.RemoveAll(a => a == null || Askerler.Bul(a.tip) == null);
        foreach (var y in d.yerlesimler) y.garnizon.RemoveAll(a => a == null || Askerler.Bul(a.tip) == null);
        d.oyuncu.envanter.RemoveAll(e => e == null || Esyalar.Bul(e.id) == null);
        for (int i = 0; i < d.oyuncu.kusanilan.Length; i++) if (d.oyuncu.kusanilan[i] != null
            && Esyalar.Bul(d.oyuncu.kusanilan[i].id) == null) d.oyuncu.kusanilan[i] = null;
        return true;
    }

    static string Ozet(SeferDurum d)
    {
        int asker = 0, yer = 0;
        foreach (var a in d.gruplar[0].askerler) asker += a.saglam + a.yarali;
        foreach (var y in d.yerlesimler) if (y.devlet == SeferMotoru.OYUNCU) yer++;
        string kr = d.devletler[SeferMotoru.OYUNCU].kurulu ? d.devletler[SeferMotoru.OYUNCU].ad + " · " : "";
        return $"{kr}Gün {d.Gun} · {asker} asker" + (yer > 0 ? $" · {yer} yerleşim" : "");
    }

    // ------------------------------------------------------------------------------------------ CRC32
    static uint[] tablo;
    static uint Crc(string s)
    {
        if (tablo == null)
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                t[i] = c;
            }
            tablo = t;
        }
        uint r = 0xFFFFFFFFu;
        foreach (byte b in Encoding.UTF8.GetBytes(s)) r = tablo[(r ^ b) & 255] ^ (r >> 8);
        return r ^ 0xFFFFFFFFu;
    }
}
