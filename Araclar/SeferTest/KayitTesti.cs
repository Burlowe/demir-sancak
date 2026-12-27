using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEngine;

/// <summary>Kayit: gidis donus, bozulma, yedek, goc, belirlenimcilik.</summary>
public static class KayitTest
{
    static string Ham(SeferDurum d) { d.tarih = ""; return Json.Yaz(d); }

    static void Ilerlet(SeferMotoru m, float saat, float adim = .04f)
    {
        int n = Mathf.RoundToInt(saat / adim);
        for (int i = 0; i < n; i++)
        {
            if (m.karsilasma != null) { m.KarsilasmaSec(KarsilasmaSecim.Otomatik); if (m.sonOzet != null) m.GanimetAl(m.sonOzet, null); }
            m.Adim(adim);
        }
    }

    static string Fark(string a, string b)
    {
        int n = Math.Min(a.Length, b.Length), i = 0;
        while (i < n && a[i] == b[i]) i++;
        if (i == n && a.Length == b.Length) return null;
        int s = Math.Max(0, i - 160);
        return $"konum {i}: ...{a.Substring(s, Math.Min(230, a.Length - s))}  <>  ...{b.Substring(Math.Max(0, i - 20), Math.Min(90, b.Length - Math.Max(0, i - 20)))}";
    }

    public static int Calistir()
    {
        T.Sifirla();
        string kl = Path.Combine(Path.GetTempPath(), "demir_sancak_kayit_testi_" + Process.GetCurrentProcess().Id);
        Kayit.Klasor = kl;
        try
        {
            JsonTest();
            // ---- gidis donus: oynanmis bir durum
            var b = new Bot(37, 1);
            b.Oyna(26 * 60);
            var d = b.m.d;
            var sw = Stopwatch.StartNew();
            var c = Kayit.Yaz(d, "yuva_1");
            double yaz = sw.Elapsed.TotalMilliseconds;
            T.Ok(c.ok, "yaz", c.mesaj);
            sw.Restart();
            var r = Kayit.Oku("yuva_1", out string hata);
            double oku = sw.Elapsed.TotalMilliseconds;
            T.Ok(r != null && hata == "", "oku", hata);
            string f = Fark(Ham(d), Ham(r));
            T.Ok(f == null, "gidis donus ayni", f);
            Console.WriteLine($"kayit boyu {new FileInfo(Path.Combine(kl, "yuva_1.json")).Length / 1024} KB, yazma {yaz:0.0} ms (ilk), okuma {oku:0.0} ms (ilk)");
            sw.Restart(); Kayit.Yaz(d, "yuva_1"); Console.WriteLine($"ikinci yazma {sw.Elapsed.TotalMilliseconds:0.0} ms");
            sw.Restart(); var l = Kayit.Listele(); Console.WriteLine($"listeleme {sw.Elapsed.TotalMilliseconds:0.00} ms");
            T.Ok(l.Count == 1 && l[0].dosya == "yuva_1" && !l[0].bozuk && l[0].gun == d.Gun && l[0].altin == d.oyuncu.altin && l[0].karakter == "Alp", "listele",
                l.Count + " " + (l.Count > 0 ? l[0].ozet : ""));
            T.Ok(l[0].ozet.Contains("asker"), "ozet", l[0].ozet);
            // ---- bozulma
            string yol = Path.Combine(kl, "yuva_1.json");
            var veri = File.ReadAllBytes(yol);
            veri[veri.Length / 2] ^= 0x15;
            File.WriteAllBytes(yol, veri);
            r = Kayit.Oku("yuva_1", out hata);
            T.Ok(r != null && hata.Contains("yedek"), "bozuk ana dosyada yedege duser", hata);
            File.WriteAllBytes(yol, new byte[0]);
            r = Kayit.Oku("yuva_1", out hata);
            T.Ok(r != null && hata.Contains("yedek"), "bos ana dosyada yedege duser", hata);
            T.Ok(Kayit.Listele().Count == 1 && !Kayit.Listele()[0].bozuk, "bos ana dosya listede yedekten gorunur");
            T.Ok(Kayit.Yaz(d, "yuva_1").ok && File.Exists(yol + Kayit.YEDEK), "bozuk ana dosyanin ustune yazinca yedek korunur");
            r = Kayit.Oku("yuva_1", out hata);
            T.Ok(r != null && hata == "", "yeniden yazilan kayit saglam", hata);
            File.Delete(yol);
            T.Ok(Kayit.Oku("yuva_1", out hata) != null, "ana dosya yoksa yedek");
            File.WriteAllText(yol, "cop"); File.WriteAllText(yol + Kayit.YEDEK, "cop");
            r = Kayit.Oku("yuva_1", out hata);
            T.Ok(r == null && hata != "", "iki dosya da bozuksa null ve ileti", hata);
            T.Ok(Kayit.Listele()[0].bozuk && Kayit.SonKayit() == null, "bozuk kayit isaretli, SonKayit atlar");
            // yarim yazim (gecici dosya kalmis)
            T.Ok(Kayit.Yaz(d, "yuva_2").ok, "yuva 2");
            File.WriteAllText(Path.Combine(kl, "yuva_2.json.gecici"), "yarim");
            T.Ok(Kayit.Oku("yuva_2", out hata) != null && hata == "" && Kayit.SonKayit() == "yuva_2", "yarim gecici dosya zarar vermez");
            T.Ok(Kayit.Sil("yuva_1").ok && !File.Exists(yol) && !File.Exists(yol + Kayit.YEDEK) && !Kayit.Sil("yuva_1").ok, "sil");
            T.Ok(!Kayit.Yaz(d, "../kotu").ok && !Kayit.Yaz(null, "x").ok && Kayit.Oku("yok", out hata) == null && hata != "", "gecersiz adlar");
            // ---- goc
            string eski = Ham(d).Replace("\"surum\":1,", "\"surum\":0,").Replace(",\"oyuncu\":{", ",\"kahraman\":{").Replace(",\"saat\":" + d.saat.ToString("G17",
                System.Globalization.CultureInfo.InvariantCulture).Split('.')[0], ",\"zaman\":" + d.saat.ToString("G17", System.Globalization.CultureInfo.InvariantCulture).Split('.')[0]);
            T.Ok(eski.Contains("\"kahraman\"") && eski.Contains("\"zaman\""), "eski surum metni hazir");
            Kayit.HamYaz("eski", eski, 0);
            r = Kayit.Oku("eski", out hata);
            T.Ok(r != null && r.oyuncu.seviye == d.oyuncu.seviye && r.oyuncu.altin == d.oyuncu.altin && Math.Abs(r.saat - d.saat) < 1e-6 && r.surum == Kayit_.Surum, "surum 0 gocu", hata);
            Kayit.HamYaz("yeni", Ham(d).Replace("\"surum\":1,", "\"surum\":99,"), 99);
            T.Ok(Kayit.Oku("yeni", out hata) == null && hata.Contains("daha yeni"), "gelecek surum reddedilir", hata);
            // eksik ve fazla alan
            string oynak = Ham(d).Replace("\"sinematikGoruldu\":false,", "\"bilinmeyen\":{\"a\":[1,2,{\"b\":null}]},").Replace("\"hava\":", "\"havaEski\":");
            Kayit.HamYaz("oynak", oynak, 1);
            T.Ok(Kayit.Oku("oynak", out hata) != null, "eksik ve bilinmeyen alanlar hos gorulur", hata);
            Kayit.HamYaz("bozuk_icerik", "{\"surum\":1,\"gruplar\":[]}", 1);
            T.Ok(Kayit.Oku("bozuk_icerik", out hata) == null, "oynanamaz icerik reddedilir");

            Belirlenim();
            SavasOncesi();
        }
        finally { try { Directory.Delete(kl, true); } catch { } }
        return T.Bitir("kayit");
    }

    /// <summary>Ayni durumdan: duz kosu ile yarida kaydet-yukle kosusu birebir ayni bitmeli.</summary>
    static void Belirlenim()
    {
        for (int t = 1; t <= 6; t++)
        {
            Kayit.Klasor = Kayit.Klasor;
            string bas;
            if (t <= 3) { var m0 = DunyaTest.Kur(t * 555, 1, t % 3); m0.Adim(24 * t * 4); bas = Ham(m0.d); m0.KayitOncesi(); bas = Ham(m0.d); }
            else { var b = new Bot(t * 91, 1); b.Oyna((t - 2) * 9 * 60); b.m.KayitOncesi(); bas = Ham(b.m.d); }
            SeferMotoru Yap() => new SeferMotoru(Json.Oku<SeferDurum>(bas));
            var a = Yap();
            Emir(a);
            Ilerlet(a, 120);
            a.KayitOncesi();
            string sonA = Ham(a.d);
            var c = Yap();
            Emir(c);
            for (int k = 0; k < 4; k++)
            {
                Ilerlet(c, 30);
                T.Ok(Kayit.Yaz(c.d, "ara").ok, "ara kayit");
                var d = Kayit.Oku("ara", out string h);
                T.Ok(d != null && h == "", "ara yukleme", h);
                c = new SeferMotoru(d);
            }
            c.KayitOncesi();
            string f = Fark(sonA, Ham(c.d));
            T.Ok(Fark(sonA, bas) != null && sonA.Length > 20000, "durum gercekten ilerledi");
            var e = Yap();                                                                // duyarlilik: tek altinlik fark yakalanmali
            Emir(e);
            e.d.oyuncu.altin += 1;
            Ilerlet(e, 120);
            e.KayitOncesi();
            T.Ok(Fark(sonA, Ham(e.d)) != null, "karsilastirma duyarli");
            T.Ok(f == null, $"belirlenimcilik {t}: 5 gun, 4 kez kaydet-yukle = duz kosu", f);
        }
    }

    static void Emir(SeferMotoru m) { if (m.karsilasma == null) { m.d.oyuncu.altin += 4000; m.OyuncuGrup.erzak += 60; m.GitYerlesim(m.OyuncuGrup.yerlesim == 0 ? 4 : 0); } }

    /// <summary>Savastan once alinan kayit yuklenince ayni karsilasma acilir.</summary>
    static void SavasOncesi()
    {
        var m = DunyaTest.Kur(4242);
        var h = m.d.gruplar.Find(g => g.tur == GrupTur.Haydut);
        h.konum = m.OyuncuGrup.konum + new Vector2(1, 0);
        h.durum = GrupDurum.Bekle;
        m.GitGrup(h.id);
        m.Adim(.2f);
        T.Ok(m.karsilasma != null, "karsilasma acildi");
        Kayit.Yaz(m.d, Kayit.SAVASONCESI);
        var g1 = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        T.Ok(g1 != null, "savas girdisi");
        T.Ok(Kayit.Yaz(m.d, Kayit.OTOMATIK).ok, "savas surerken kayit");
        foreach (var ad in new[] { Kayit.SAVASONCESI, Kayit.OTOMATIK })
        {
            var m2 = new SeferMotoru(Kayit.Oku(ad, out _));
            T.Ok(m2.karsilasma != null && m2.karsilasma.dusmanGrup == h.id, ad + ": karsilasma geri gelir");
            var g2 = m2.KarsilasmaSec(KarsilasmaSecim.Savas);
            T.Ok(g2 != null && g2.taraf[1].Toplam == g1.taraf[1].Toplam && g2.sahne == g1.sahne, ad + ": ayni girdi");
        }
    }

    class Deneme { public int a = 7; public float f = 1.5f; public double dd; public ulong u; public string s; public Vector2 v; public Vector2? n; public YerTur e;
        public int[] dizi = new int[4]; public List<string> l = new List<string>(); public Dictionary<int, double> sz = new Dictionary<int, double>(); public Deneme ic;
        [NonSerialized] public int gizli = 3; }

    static void JsonTest()
    {
        var x = new Deneme { a = -5, f = .1f, dd = 1.0 / 3, u = ulong.MaxValue, s = "Türkçe \"ğ\" \\ \n\t İıŞş", v = new Vector2(1.1f, -2e-7f), n = new Vector2(3, 4),
            e = YerTur.Koy, dizi = new[] { 1, 2 }, ic = new Deneme(), gizli = 99 };
        x.l.Add(null); x.l.Add("a"); x.sz[4] = 1e300; x.sz[-2] = .5;
        var y = Json.Oku<Deneme>(Json.Yaz(x));
        T.Ok(y.a == x.a && y.f == x.f && y.dd == x.dd && y.u == x.u && y.s == x.s && y.v == x.v && y.n == x.n && y.e == x.e, "json temel turler");
        T.Ok(y.dizi.Length == 4 && y.dizi[1] == 2 && y.l.Count == 2 && y.l[0] == null && y.sz[4] == 1e300 && y.sz[-2] == .5 && y.ic != null && y.ic.a == 7
            && y.gizli == 3, "json kapsayicilar");
        var z = new Zar(5);
        bool tam = true;
        for (int i = 0; i < 20000; i++) { float f = BitConverter.ToSingle(BitConverter.GetBytes((uint)z.U()), 0); if (float.IsNaN(f) || float.IsInfinity(f)) continue;
            if (Json.Oku<Deneme>(Json.Yaz(new Deneme { f = f })).f != f) tam = false; }
        T.Ok(tam, "json float kayipsiz");
        foreach (var k in new[] { "", "{", "{\"a\":}", "[1,2", "{\"a\":1}x", "{\"s\":\"abc}", "{a:1}" })
        {
            bool h = false;
            try { Json.Ayristir(k); } catch (Json.Hata) { h = true; }
            T.Ok(h, "json bozuk metin reddi: " + k);
        }
        T.Ok(Json.Oku<Deneme>("{\"a\":\"12\",\"f\":null,\"dizi\":5,\"yok\":[{}]}").a == 12, "json tur uyumsuzlugu hos gorulur");
    }
}
