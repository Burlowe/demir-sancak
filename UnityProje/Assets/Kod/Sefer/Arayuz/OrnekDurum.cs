using System.Collections.Generic;
using UnityEngine;

/// <summary>Arayuz testi icin zengin, sahte bir sefer durumu (motor cagrilmaz).</summary>
public static class OrnekDurum
{
    static AskerYigin A(string t, int s, int y = 0, float x = 0) => new AskerYigin(t, s, y, x);
    static Esya E(string id, int k = 1, int a = 1) => new Esya(id, k, a);

    public static SeferDurum Kur(bool krallik = true)
    {
        var d = new SeferDurum { kayitAd = "Demir Yemin", tohum = 11, zorluk = 1, saat = 24 * 18 + 15.4, oynanan = 4210, hava = 1 };
        var o = d.oyuncu;
        o.ad = "Alp Tuğrul"; o.kafa = "kafa_b"; o.sac = "sac_uzun"; o.sakal = "sakal_kisa"; o.sacRenk = 1; o.tenRenk = 1; o.seviye = 9; o.xp = 640; o.puan = 2; o.can = .82f; o.altin = 12480; o.itibar = 46;
        o.yetenek = new[] { 4, 2, 3, 5, 1, 2 };
        o.sancak = new Sancak(3, 6, "7A1F2B", "E3C071");
        o.kazanilan = 14; o.kaybedilen = 2; o.devirdigi = 87; o.fethedilen = 2; o.turnuva = 1; o.toplamKayip = 41; o.toplamKazanc = 18350;
        o.kusanilan = new[] { E("s:kilic_a", 3), E("s:kalkan_a2", 2), E("s:yay_a"), E("s:kargi_a", 1), E("m:burunluk", 2), E("g:zincir", 3), E("b:cizme"), E("e:deri", 0), E("p:pelerin", 1), E("a:ova", 2) };
        o.envanter = new List<Esya>
        {
            E("s:kilic_b", 1), E("s:cift_kilic", 4), E("s:cekic", 2), E("s:balta_c", 0), E("s:arbalet", 3), E("s:kalkan_b", 1), E("m:sivri", 1), E("m:bascinet", 3), E("g:levha", 4), E("g:lamel", 1), E("b:levha", 2),
            E("e:celik", 1), E("a:bozkir", 1), E("mal:kurk", 1, 12), E("mal:demir", 1, 6), E("mal:tuz", 1, 9), E("s:mizrak_a", 1), E("g:deri", 0), E("s:topuz_b", 2), E("m:kurk", 1), E("s:yay_b", 2), E("s:cirit", 1), E("g:gambeson", 1)
        };
        DevletKur(d, krallik);
        YerKur(d, krallik);
        var g = new Grup { id = 0, tur = GrupTur.Oyuncu, devlet = MotorKapi.OYUNCU, ad = o.ad, konum = new Vector2(372, 408), durum = GrupDurum.Bekle, moral = 74, erzak = 31 };
        g.askerler = new List<AskerYigin> { A("a_muhafiz", 9, 2), A("a_piyade", 14, 3, 640), A("a_karg", 8, 0, 300), A("a_arbalet", 11, 1, 700), A("a_suvari", 6, 2, 480), A("b_firtina", 5, 0, 120), A("a_acemi", 12, 0, 310), A("c_kardes", 4, 1, 90) };
        d.gruplar.Add(g);
        LordKur(d);
        for (int i = 0; i < DunyaUret.Kamplar.Length; i++) d.kamplar.Add(new HaydutKampi { id = i, ad = DunyaUret.Kamplar[i].ad, konum = DunyaUret.Kamplar[i].p, guc = 1 + i * .3f, garnizon = { A("h_serseri", 9), A("h_haydut", 6), A("h_pusucu", 4) } });
        GorevKur(d);
        string[] haber = { "Boran Hanlığı Demirkapı'yı kuşattı.", "Kurtkaya'da hasat bereketli geçti.", "Kral Sigvarn Hrafnborg'dan sefere çıktı.", "Karaçalı Kampı yakınında bir kervan soyuldu.", "Grauwacht garnizonu güçlendirildi.", "Alp Tuğrul haydut çetesini dağıttı.", "Skarnvik Krallığı Boran Hanlığı'na savaş ilan etti.", "Aldenhal'de turnuva başlıyor." };
        for (int i = 0; i < 26; i++) d.haberler.Add(new Haber { saat = d.saat - i * 7.5, tur = (OlayTur)(i % 8), metin = haber[i % haber.Length], konum = d.yerlesimler[i % 22].konum, konumVar = i % 5 != 4 });
        return d;
    }

    static void DevletKur(SeferDurum d, bool krallik)
    {
        d.devletler.Add(new Devlet { id = 0, ad = "Aldermark Krallığı", kisa = "Aldermark", soz = "\"Kule yıkılmaz.\"", kultur = 0, sancak = new Sancak(0, 0, "2B4580", "D6D8DC"), hazine = 14200, kisilik = Kisilik.Savunmaci, baskent = 0, hukumdar = "Kral Aldric", oyuncuIliski = 34 });
        d.devletler.Add(new Devlet { id = 1, ad = "Boran Hanlığı", kisa = "Boran", soz = "\"Kurt geri dönmez.\"", kultur = 1, sancak = new Sancak(0, 1, "8C241F", "DEA645"), hazine = 9800, kisilik = Kisilik.Saldirgan, baskent = 1, hukumdar = "Alp Tarkan Han", oyuncuIliski = -62 });
        d.devletler.Add(new Devlet { id = 2, ad = "Skarnvik Krallığı", kisa = "Skarnvik", soz = "\"Kuzgun önce uçar.\"", kultur = 2, sancak = new Sancak(0, 2, "21543D", "DBDED1"), hazine = 11050, kisilik = Kisilik.Tuccar, baskent = 2, hukumdar = "Kral Sigvarn", oyuncuIliski = 8 });
        d.devletler.Add(new Devlet { id = 3, ad = krallik ? "Kartalyuva Krallığı" : "Alp Tuğrul Beyliği", kisa = krallik ? "Kartalyuva" : "Beylik", soz = "\"Demir eğilir, sancak eğilmez.\"", kultur = 0, sancak = d.oyuncu.sancak.Kopya(), hazine = 0, baskent = krallik ? 3 : -1, hukumdar = d.oyuncu.ad, kurulu = krallik });
        d.devletler.Add(new Devlet { id = 4, ad = "Başıbozuklar", kisa = "Haydut", soz = "\"Yol bizimdir.\"", kultur = 3, sancak = new Sancak(0, 3, "2A2522", "85382A"), hukumdar = "Kara Rüstem" });
        d.devletler[0].savasta.Add(1); d.devletler[1].savasta.Add(0);
        d.devletler[1].savasta.Add(3); d.devletler[3].savasta.Add(1);
        d.devletler[0].ateskes[3] = d.saat + 60;
    }

    static void YerKur(SeferDurum d, bool krallik)
    {
        string[] on = { "a", "b", "c", "h" };
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            var t = DunyaUret.Yerler[i];
            var y = new Yerlesim { id = i, tur = t.tur, ad = t.ad, devlet = t.devlet, ilkDevlet = t.devlet, kultur = t.kultur, konum = t.p, bagli = t.bagli, uretim = t.uretim, nufus = t.tur == YerTur.Sehir ? 3120 : t.tur == YerTur.Kale ? 640 : 380, zenginlik = 38 + i * 7 % 50, sadakat = 45 + i * 11 % 50, erzak = 40 };
            if (i == 3 || i == 9 || i == 10) y.devlet = MotorKapi.OYUNCU;
            string k = on[t.kultur];
            if (t.tur != YerTur.Koy) y.garnizon = k == "b" ? new List<AskerYigin> { A("b_lamel", 18), A("b_kemankes", 14), A("b_kargili", 10), A("b_akinci", 16) } : k == "c" ? new List<AskerYigin> { A("c_kardes", 16), A("c_kurtavci", 12), A("c_piyade", 18) } : new List<AskerYigin> { A("a_agir", 16), A("a_arbalet", 14), A("a_mizrak", 12), A("a_piyade", 12, 2) };
            y.yapi = new[] { i % 3, (i + 1) % 3, i % 2, 1, (i + 2) % 3 };
            y.havuz = k == "b" ? new List<AskerYigin> { A("b_acemi", 9), A("b_okcu", 4), A("b_atli", 3) } : k == "c" ? new List<AskerYigin> { A("c_acemi", 8), A("c_piyade", 5), A("c_avci", 3), A("c_atli", 1) } : new List<AskerYigin> { A("a_acemi", 11), A("a_piyade", 5), A("a_okcu", 4), A("a_atli", 2) };
            if (t.tur == YerTur.Sehir) y.havuz.Add(A(k + (k == "a" ? "_agir" : k == "b" ? "_lamel" : "_kardes"), 3));
            y.dukkan = new List<Esya> { E("s:kilic_a", 2), E("s:balta_a"), E("s:cift_balta", 1), E("s:yay_a", 3), E("s:arbalet"), E("s:kalkan_a", 2), E("s:kalkan_a3"), E("m:ketil"), E("m:buyuk", 2), E("g:surkot", 1), E("g:gambeson", 2), E("b:zincir"), E("e:celik", 3), E("a:sovalye", 1), E("a:ova"), E("s:firlatma_balta", 1), E("p:pelerin"), E("g:levha", 1) };
            foreach (var m in Esyalar.Mallar) y.stok[m.id] = 8 + (i * 5 + m.id.Length * 7) % 40;
            y.teklifler = new List<GorevT>
            {
                new GorevT { id = 500 + i * 4, tur = GorevTur.HaydutAvi, baslik = "Yol kesenlere ders", aciklama = $"{t.ad} yakınında dolaşan bir haydut çetesi tüccarları soyuyor. Çeteyi bul ve dağıt.", veren = i, adet = 14, odulAltin = 320, odulXp = 60, odulItibar = 4, biter = d.saat + 96 },
                new GorevT { id = 501 + i * 4, tur = GorevTur.ErzakUlastir, baslik = "Kış ambarı", aciklama = "Demirkapı'nın ambarı boşaldı. 20 buğday götür; kar yolları kapamadan yetişmeli.", veren = i, hedefYer = 3, adet = 20, mal = "bugday", odulAltin = 540, odulXp = 40, odulItibar = 6, biter = d.saat + 120 },
                new GorevT { id = 502 + i * 4, tur = GorevTur.KampTemizle, baslik = "Karaçalı'nın külleri", aciklama = "Ormandaki kampı bas, çadırları yak. Ganimetin yarısı köyün olsun.", veren = i, hedefKamp = 0, adet = 1, odulAltin = 460, odulXp = 110, odulItibar = 8, biter = d.saat + 200 }
            };
            d.yerlesimler.Add(y);
        }
        d.yerlesimler[3].insaat = 2;
        d.yerlesimler[3].insaatBiter = d.saat + 19;
        if (!krallik) return;
        d.devletler[3].baskent = 3;
    }

    static void LordKur(SeferDurum d)
    {
        string[] ad = { "Kral Aldric", "Lord Eberhart", "Leydi Isolde", "Alp Tarkan Han", "Tuğrul Bey", "Börü Noyan", "Kral Sigvarn", "Jarl Hakon", "Yengeç Ulf" };
        for (int i = 0; i < 9; i++)
        {
            int dv = i / 3;
            d.lordlar.Add(new Lord { id = i, devlet = dv, kultur = dv, ad = ad[i], seviye = 6 + i, hukumdar = i % 3 == 0, grup = 10 + i, zafer = i, yenilgi = i % 2 });
            string k = new[] { "a", "b", "c" }[dv];
            var g = new Grup { id = 10 + i, tur = GrupTur.Lord, devlet = dv, lord = i, ad = ad[i], konum = d.yerlesimler[dv].konum + new Vector2(24 + i * 9, 18 - i * 6), durum = GrupDurum.Devriye, moral = 60 + i, erzak = 12 };
            g.askerler = k == "b" ? new List<AskerYigin> { A("b_firtina", 22), A("b_lamel", 14), A("b_kargili", 12), A("b_akinci", 26), A("b_kurt", 8) } : k == "c" ? new List<AskerYigin> { A("c_kardes", 20), A("c_piyade", 24), A("c_kurtavci", 12) } : new List<AskerYigin> { A("a_muhafiz", 10), A("a_arbalet", 18), A("a_karg", 12), A("a_suvari", 7) };
            d.gruplar.Add(g);
        }
        d.gruplar.Add(new Grup { id = 40, tur = GrupTur.Haydut, devlet = 4, ad = "Karaçalı Çetesi", konum = new Vector2(396, 380), moral = 42, erzak = 3, askerler = { A("h_serseri", 13), A("h_haydut", 8), A("h_pusucu", 6), A("h_atli", 3), A("h_yamak", 2) } });
        d.gruplar.Add(new Grup { id = 41, tur = GrupTur.Kervan, devlet = 0, ad = "Aldenhal kervanı", konum = new Vector2(330, 300), moral = 60, erzak = 9, askerler = { A("a_piyade", 8), A("a_okcu", 5) } });
    }

    static void GorevKur(SeferDurum d)
    {
        d.gorevler.Add(new GorevT { id = 1, tur = GorevTur.HaydutAvi, durum = GorevDurum.Aktif, baslik = "Karaçalı çetesi", aciklama = "Rosenbach muhtarı yolları kesen çetenin dağıtılmasını istiyor. Çete en son orman kıyısında görüldü.", veren = 10, hedefKamp = 0, hedefGrup = 40, adet = 30, odulAltin = 420, odulXp = 80, odulItibar = 5, biter = d.saat + 70, ilerleme = .4f });
        d.gorevler.Add(new GorevT { id = 2, tur = GorevTur.ErzakUlastir, durum = GorevDurum.Aktif, baslik = "Demirkapı'ya buğday", aciklama = "Garnizon komutanı kıştan önce 20 buğday istiyor.", veren = 0, hedefYer = 3, adet = 20, mal = "bugday", odulAltin = 540, odulXp = 40, odulItibar = 6, biter = d.saat + 31, ilerleme = .6f });
        d.gorevler.Add(new GorevT { id = 3, tur = GorevTur.KervanEskort, durum = GorevDurum.Aktif, baslik = "Kervanı Grauwacht'a ulaştır", aciklama = "Tuz yüklü kervanın yanından ayrılma. Yol kesenler pusuda.", veren = 13, hedefYer = 4, adet = 1, odulAltin = 380, odulXp = 55, odulItibar = 3, biter = d.saat + 50, izlenen = false });
        d.gorevler.Add(new GorevT { id = 4, tur = GorevTur.KoyKoruma, durum = GorevDurum.Tamam, baslik = "Weizenfeld'i koru", aciklama = "Köyü yağmacılardan korudun.", veren = 12, hedefYer = 12, odulAltin = 300, odulXp = 70, odulItibar = 7, ilerleme = 1 });
        d.gorevler.Add(new GorevT { id = 5, tur = GorevTur.KomutanYen, durum = GorevDurum.Basarisiz, baslik = "Börü Noyan'ı durdur", aciklama = "Noyan'ın akıncıları geri çekildi, fırsat kaçtı.", veren = 0, odulAltin = 900, odulXp = 150, odulItibar = 12 });
    }

    public static Karsilasma Karsilasma(SeferDurum d, KarsilasmaTur t = KarsilasmaTur.GrupSaldirdi) => t == KarsilasmaTur.KusatmaHucumu
        ? new Karsilasma { tur = t, baslik = "Kurtkaya'ya hücum", metin = "Koçbaşı ve merdivenler hazır. Emir sende.", yerlesim = 5, bizGuc = 92, onlarGuc = 118, kazanmaSansi = .38f, bizSayi = 70, onlarSayi = 58 }
        : new Karsilasma { tur = t, baslik = "Karaçalı Çetesi saldırıyor!", metin = "\"Kesenizi bırakın, canınız sizde kalsın!\" Geçiş için 340 altın istiyorlar. Yanında: Lord Eberhart.", dusmanGrup = 40, dostlar = { 11 }, dusmanlar = { 40 }, bizGuc = 118, onlarGuc = 41, kazanmaSansi = .87f, kacmaSansi = .52f, bizSayi = 116, onlarSayi = 32, kacOlur = true, cekilOlur = true, konusOlur = true, harac = 340, arazi = Arazi.Orman };

    static KayipT K(int g, int o, int y, int k, int d) => new KayipT { giren = g, olen = o, yarali = y, kacan = k, devirdigi = d };

    public static SavasOzet Ozet(SeferDurum d) => new SavasOzet
    {
        kazandi = true, baslik = "Karaçalı Çetesi dağıtıldı", metin = "Haydutların reisi orman yolunda kıstırıldı. Kaçanların bıraktıkları senindir.", altin = 640, xp = 92, itibar = 5, seviyeAtladi = true,
        ganimet = new List<Esya> { E("s:kilic_b", 2), E("s:balta_b"), E("s:yay_b", 3), E("m:sivri"), E("g:deri", 1), E("s:kalkan_b2"), E("s:kama", 0), E("a:bozkir", 1), E("mal:kurk", 1, 4), E("mal:deri", 1, 6), E("g:pul", 4), E("e:deri", 2) },
        bizim = new Dictionary<string, KayipT> { ["a_muhafiz"] = K(9, 0, 1, 0, 11), ["a_piyade"] = K(14, 2, 3, 0, 8), ["a_karg"] = K(8, 1, 1, 0, 4), ["a_arbalet"] = K(11, 0, 0, 0, 7), ["a_suvari"] = K(6, 0, 1, 0, 6), ["b_firtina"] = K(5, 0, 0, 0, 3), ["a_acemi"] = K(12, 3, 2, 1, 2) },
        onlarin = new Dictionary<string, KayipT> { ["h_serseri"] = K(13, 9, 0, 4, 3), ["h_haydut"] = K(8, 6, 0, 2, 2), ["h_pusucu"] = K(6, 4, 0, 2, 1), ["h_atli"] = K(3, 2, 0, 1, 0), ["h_yamak"] = K(2, 2, 0, 0, 1) },
        notlar = new List<string> { "9. seviyeye ulaştın: 1 yetenek puanı.", "Rosenbach halkı sana minnettar (+8 ilişki)." }
    };

    public static List<KayitBilgi> Kayitlar() => new List<KayitBilgi>
    {
        new KayitBilgi { dosya = "otomatik", ad = "Demir Yemin", tarih = "27.12.2026 13:58", karakter = "Alp Tuğrul", ozet = "Kartalyuva Krallığı, Demirkapı yakınında", oynanan = 4210, gun = 19, seviye = 9, altin = 12480, surum = 1, otomatik = true },
        new KayitBilgi { dosya = "yuva_1", ad = "Demir Yemin", tarih = "27.12.2026 13:40", karakter = "Alp Tuğrul", ozet = "Aldenhal'de", oynanan = 3600, gun = 16, seviye = 8, altin = 9120, surum = 1 },
        new KayitBilgi { dosya = "savas_oncesi", ad = "Demir Yemin", tarih = "27.12.2026 13:12", karakter = "Alp Tuğrul", ozet = "Karaçalı Çetesi karşısında", oynanan = 2900, gun = 13, seviye = 7, altin = 6400, surum = 1, otomatik = true },
        new KayitBilgi { dosya = "yuva_2", ad = "Kuzey Yolu", tarih = "26.12.2026 22:31", karakter = "Ragna", ozet = "Skarnheim'de", oynanan = 7800, gun = 31, seviye = 12, altin = 22150, surum = 1 },
        new KayitBilgi { dosya = "yuva_4", ad = "Bozuk kayıt", tarih = "20.12.2026 10:02", karakter = "", ozet = "", bozuk = true, surum = 1 }
    };
}
