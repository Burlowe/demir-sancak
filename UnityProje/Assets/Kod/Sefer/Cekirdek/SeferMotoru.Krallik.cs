using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Fetih, devletlerin yikilisi ve isyan, oyuncunun kralligi, savas ilani ve baris.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ el degistirme
    /// <summary>Yerlesim (ve bagli koyleri) el degistirir. fatih: kaleyi alan yapay zeka grubu ya da null.</summary>
    void Fethet(Yerlesim y, int devlet, Grup fatih)
    {
        int eski = y.devlet;
        if (eski == devlet || devlet < 0) return;
        var yeni = d.devletler[devlet];
        KusatmaKaldir(y);
        y.devlet = devlet;
        y.garnizon.Clear();
        y.sonFetih = d.saat;
        y.sadakat = y.ilkDevlet == devlet ? 60 : 32;
        y.zenginlik = Mathf.Max(12, y.zenginlik * .82f);
        y.nufus *= .94f;
        y.insaat = -1;
        y.teklifler.Clear();
        y.teklifT = d.saat + 20;
        y.havuzT = d.saat + 6;
        y.erzak = Mathf.Max(y.erzak, 20);
        if (y.dukkan.Count == 0) y.dukkanT = d.saat + 6;
        BayrakYaz("isyan" + y.id, 0);
        foreach (var q in d.yerlesimler)
        {
            if (q.bagli != y.id || q.devlet == devlet || q.devlet != eski) continue;
            q.devlet = devlet;
            q.sadakat = q.ilkDevlet == devlet ? 62 : 38;
            q.teklifler.Clear();
        }
        foreach (var g in d.gruplar)
        {
            if (g.silindi || g.yerlesim < 0) continue;
            var q = Yer(g.yerlesim);
            if (q.devlet != devlet || !Dusman(g.devlet, devlet)) continue;
            g.yerlesim = -1;                                                          // artik dusman topraginda: disari cikar
            if (g.id == 0) { g.durum = GrupDurum.Bekle; d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + 4); }
            else { DurumKur(g, GrupDurum.Devriye); g.sonKarar = d.saat + .2; }
        }
        // garnizon
        if (devlet == OYUNCU) Ekle(y.garnizon, Askerler.Acemi(y.kultur), 8);
        else if (fatih != null && !fatih.silindi)
        {
            GarnizonBirak(fatih, y, .38f);
            foreach (var g in d.gruplar) if (g != fatih && !g.silindi && g.devlet == devlet && g.tur == GrupTur.Lord && g.yerlesim < 0
                && Uz2(g.konum, y.konum) < 14 * 14) GarnizonBirak(g, y, .25f);
            if (fatih.tur == GrupTur.Lord) { fatih.ozel = false; EmirSil(fatih); GrupGirer(fatih, y); }
        }
        else AskerUret(y.garnizon, yeni.kultur, 16, .2f, zar);
        // baskentler
        var v = d.devletler[eski];
        if (eski < 3) v.yorgunluk = Mathf.Min(100, v.yorgunluk + 9);
        if (devlet < 3) { yeni.yorgunluk = Mathf.Max(0, yeni.yorgunluk - 4); if (yeni.seferAsama > 0 && yeni.hedefYer == y.id) SeferBitir(yeni, zar.A(80, 150)); }
        if (v.baskent == y.id) v.baskent = BaskentSec(eski);
        if (yeni.baskent < 0 && (devlet != OYUNCU || KrallikVar)) yeni.baskent = y.id;
        // duyurular
        if (devlet == OYUNCU)
        {
            d.oyuncu.fethedilen++;
            Duyur(OlayTur.Fetih, $"{y.ad} artık senin! Sancağın burçta dalgalanıyor.", y.konum, "fetih", y.id, true);
            if (!KrallikVar) Ipucu("krallik", "Bir kalen var. Artık kendi krallığını ilan edebilirsin; ama komşular bunu hoş karşılamaz.");
            if (eski < 3) IliskiDegistir(eski, -15);
        }
        else if (eski == OYUNCU) Duyur(OlayTur.Kotu, $"{Dil.I(y.ad)} {yeni.ad} aldı!", y.konum, "yenilgi", y.id, true);
        else Duyur(OlayTur.Fetih, $"{yeni.ad} {Dil.I(y.ad)} ele geçirdi.", y.konum, null, y.id);
        if (eski < 3 && KaleSayisi(eski) == 0) DevletYikildi(v, devlet);
        if (eski == OYUNCU && KrallikVar && KaleSayisi(OYUNCU) == 0) Duyur(OlayTur.Krallik,
            "Topraksız kaldın; ama sancağın hâlâ elinde. Yeni bir kale al ve yeniden başla.", null, "yenilgi", -1, true);
        TamFetihDenetle();
    }

    void GarnizonBirak(Grup g, Yerlesim y, float oran)
    {
        int n = Mathf.Min(Mathf.RoundToInt(SayTum(g.askerler) * oran), Mathf.Max(0, GarnizonHedef(y) - SayTum(y.garnizon)));
        for (int i = 0; i < n && g.askerler.Count > 0; i++)
        {
            var a = g.askerler[zar.I(0, g.askerler.Count)];
            if (a.yarali > 0) { a.yarali--; Ekle(y.garnizon, a.tip, 0, 1); }
            else if (a.saglam > 0) { a.saglam--; Ekle(y.garnizon, a.tip, 1); }
            if (a.Toplam <= 0) g.askerler.Remove(a);
        }
    }

    int BaskentSec(int devlet)
    {
        int s = -1;
        float e = -1;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != devlet || y.tur == YerTur.Koy) continue;
            float w = (y.tur == YerTur.Sehir ? 5000 : 0) + y.nufus;
            if (w > e) { e = w; s = y.id; }
        }
        return s;
    }

    void DevletYikildi(Devlet v, int kimden)
    {
        v.yikildi = true;
        v.baskent = -1;
        v.seferAsama = 0;
        for (int i = 0; i < d.devletler.Count; i++)
        {
            d.devletler[i].savasta.Remove(v.id);
            d.devletler[i].savasBas.Remove(v.id);
        }
        v.savasta.Clear();
        v.savasBas.Clear();
        foreach (var g in d.gruplar)
        {
            if (g.devlet != v.id || g.silindi || g.id == 0) continue;
            g.silindi = true;
            var l = g.lord >= 0 ? LordBul(g.lord) : null;
            if (l != null) l.grup = -1;
            GorevGrupBitti(g, kimden);
        }
        foreach (var y in d.yerlesimler) if (y.devlet == v.id) y.devlet = Yer(y.bagli) != null ? Yer(y.bagli).devlet : kimden;
        Duyur(OlayTur.Krallik, $"{v.ad} tarihe karıştı. {v.hukumdar} sürgüne gitti.", null, "fetih", -1, true);
        TamFetihDenetle();
    }

    /// <summary>Bos ve huzursuz kale ilk sahibine doner; devlet yikildiysa yeniden dogar.</summary>
    void Isyan(Yerlesim y)
    {
        int eski = y.devlet, dv = y.ilkDevlet;
        var v = d.devletler[dv];
        if (v.yikildi)
        {
            v.yikildi = false;
            v.hazine = 1500;
            v.yorgunluk = 30;
            v.baskent = y.id;
            foreach (var l in d.lordlar) if (l.devlet == dv) l.donus = d.saat + zar.A(6, 90);
        }
        HaberYaz(OlayTur.Krallik, $"{Dil.De(y.ad)} halk ayaklandı ve {Dil.In(d.devletler[eski].ad)} garnizonunu kovdu.", y.konum);
        if (eski == OYUNCU) Bildir(OlayTur.Kotu, $"{Dil.De(y.ad)} isyan! Garnizonun kovuldu.", y.konum, "yenilgi", y.id, true);
        if (!Dusman(eski, dv) && !AteskesVar(eski, dv, out _)) SavasBaslat(dv, eski, $"{y.ad} isyanı");
        Fethet(y, dv, null);
        y.garnizon.Clear();
        AskerUret(y.garnizon, y.kultur, 26, .25f, zar);
        y.sadakat = 70;
    }

    void TamFetihDenetle()
    {
        if (Bayrak("tamFetih") > 0) return;
        foreach (var y in d.yerlesimler) if (y.devlet != OYUNCU) return;
        BayrakYaz("tamFetih", (float)d.saat);
        Duyur(OlayTur.Krallik, "Bütün diyar sancağının altında.", OyuncuGrup.konum, "fetih", -1, true);
    }

    // ------------------------------------------------------------------------------------------ oyuncunun kralligi
    public bool KrallikKurulabilir() => !KrallikVar && KaleSayisi(OYUNCU) > 0;

    public Cevap KrallikKur(string ad, Sancak s, int baskent)
    {
        if (KrallikVar) return Cevap.Hayir("Zaten bir krallığın var.");
        if (KaleSayisi(OYUNCU) == 0) return Cevap.Hayir("Önce bir kale ya da şehir ele geçirmelisin.");
        ad = (ad ?? "").Trim();
        if (ad.Length < 2 || ad.Length > 32) return Cevap.Hayir("Krallığın adı 2 ile 32 harf arasında olmalı.");
        for (int i = 0; i < d.devletler.Count; i++) if (i != OYUNCU && string.Equals(d.devletler[i].ad, ad,
            StringComparison.OrdinalIgnoreCase)) return Cevap.Hayir("Bu ad kullanılıyor.");
        var y = Yer(baskent);
        if (y == null || y.devlet != OYUNCU || y.tur == YerTur.Koy) return Cevap.Hayir("Başkent, sahip olduğun bir kale ya da şehir olmalı.");
        var v = d.devletler[OYUNCU];
        v.kurulu = true;
        v.ad = ad;
        v.kisa = ad;
        v.hukumdar = d.oyuncu.ad;
        v.kultur = d.oyuncu.kultur;
        v.sancak = (s ?? d.oyuncu.sancak).Kopya();
        d.oyuncu.sancak = v.sancak.Kopya();
        v.baskent = baskent;
        y.sadakat = Mathf.Min(100, y.sadakat + 15);
        EnvanterEkle(new Esya("m:tac", 1, 1));
        EnvanterEkle(new Esya("s:kilic_sancak", 1, 1));
        ItibarVer(8);
        XpVer(120);
        MoralEtki(8);
        BayrakYaz("krallikT", (float)d.saat);
        Duyur(OlayTur.Krallik, $"{ad} kuruldu! Başkent {y.ad}. Kurucu tacı ve Sancaktar'ın Kılıcı artık senin.", y.konum, "fetih", y.id, true);
        // komsularin tepkisi
        for (int i = 0; i < 3; i++)
        {
            var k = d.devletler[i];
            if (k.yikildi) continue;
            IliskiDegistir(i, k.kisilik == Kisilik.Tuccar ? -4 : -14);
            HaberYaz(OlayTur.Krallik, k.kisilik == Kisilik.Tuccar ? $"{k.hukumdar} yeni krallığa bir ticaret heyeti yolladı."
                : $"{k.hukumdar} yeni tacı tanımadığını duyurdu.");
        }
        BuyukSaldiriKur();
        return Cevap.Tamam($"{ad} kuruldu.");
    }

    public Cevap BaskentYap(int yer)
    {
        var y = Yer(yer);
        if (!KrallikVar) return Cevap.Hayir("Önce krallığını kurmalısın.");
        if (y == null || y.devlet != OYUNCU || y.tur == YerTur.Koy) return Cevap.Hayir("Başkent, sahip olduğun bir kale ya da şehir olmalı.");
        var v = d.devletler[OYUNCU];
        if (v.baskent == yer) return Cevap.Hayir("Burası zaten başkentin.");
        v.baskent = yer;
        HaberYaz(OlayTur.Krallik, $"Başkent {Dil.E(y.ad)} taşındı.", y.konum);
        return Cevap.Tamam($"Yeni başkent {y.ad}.");
    }

    // ------------------------------------------------------------------------------------------ savas ve baris (oyuncu)
    public Cevap SavasIlan(int devlet)
    {
        if (devlet < 0 || devlet > 2) return Cevap.Hayir("Geçersiz devlet.");
        var v = d.devletler[devlet];
        if (v.yikildi) return Cevap.Hayir("Bu devlet artık yok.");
        if (Dusman(OYUNCU, devlet)) return Cevap.Hayir("Zaten savaştasınız.");
        if (AteskesVar(OYUNCU, devlet, out double kalan)) return Cevap.Hayir($"Ateşkes sürüyor ({Dil.Sure(kalan)}).");
        SavasBaslat(OYUNCU, devlet, null);
        return Cevap.Tamam($"{Dil.E(v.ad)} savaş ilan edildi.");
    }

    /// <summary>Baris icin istenen altin; elcileri geldiyse ya da ezildilerse 0. Savasta degilsek 0.</summary>
    public int BarisBedeli(int devlet)
    {
        if (devlet < 0 || devlet > 2 || !Dusman(OYUNCU, devlet)) return 0;
        var v = d.devletler[devlet];
        if (Bayrak("elci" + devlet) > d.saat) return 0;
        float bizim = Mathf.Max(5, DevletGucu(OYUNCU)), onlar = DevletGucu(devlet), oran = onlar / bizim;
        float b = 420 + 460 * Mathf.Clamp(oran - .5f, -.8f, 3) - v.yorgunluk * 9 - v.oyuncuIliski * 4;
        foreach (var y in d.yerlesimler) if (y.devlet == OYUNCU && y.ilkDevlet == devlet) b += y.tur == YerTur.Sehir ? 700 : y.tur == YerTur.Kale ? 320 : 60;
        if ((int)Bayrak("saldiriDevlet") == devlet + 1 && Bayrak("saldiriBitti") < 1) b *= 1.6f;
        return Mathf.Max(0, Mathf.RoundToInt(b * new[] { .8f, 1, 1.25f }[Zorluk] / 10) * 10);
    }

    public Cevap BarisTeklif(int devlet, int altin)
    {
        if (devlet < 0 || devlet > 2) return Cevap.Hayir("Geçersiz devlet.");
        var v = d.devletler[devlet];
        if (!Dusman(OYUNCU, devlet)) return Cevap.Hayir("Bu devletle savaşta değilsin.");
        if (altin < 0 || altin > d.oyuncu.altin) return Cevap.Hayir("Altının yetmiyor.");
        if (Bayrak("teklif" + devlet) > d.saat) return Cevap.Hayir($"Elçin az önce döndü. {Dil.Sure(Bayrak("teklif" + devlet) - d.saat)} sonra yeniden dene.");
        int bedel = BarisBedeli(devlet);
        if (altin < bedel)
        {
            float p = bedel > 0 ? Mathf.Clamp01(altin / (float)bedel - .6f) : 1;
            if (!zar.O(p))
            {
                BayrakYaz("teklif" + devlet, (float)d.saat + 12);
                return Cevap.Hayir($"{v.hukumdar} teklifi reddetti. En az {bedel} altın bekliyor.");
            }
        }
        d.oyuncu.altin -= altin;
        v.hazine += altin;
        BarisYap(OYUNCU, devlet, 12);
        IliskiDegistir(devlet, 8);
        return Cevap.Tamam($"{v.ad} ile 12 günlük ateşkes yapıldı.");
    }

    /// <summary>Yorulan ya da ezilen dusman kendi elcisini yollar (bedelsiz baris iki gun gecerli).</summary>
    void OyuncuBarisGunluk()
    {
        for (int i = 0; i < 3; i++)
        {
            if (!Dusman(OYUNCU, i) || Bayrak("elci" + i) > d.saat || SavasSuresi(d.devletler[i], OYUNCU) < 24 * 6) continue;
            var v = d.devletler[i];
            bool ezik = DevletGucu(i) < DevletGucu(OYUNCU) * .6f;
            if (!(v.yorgunluk > 45 || ezik) || !zar.O(ezik ? .2f : .1f)) continue;
            BayrakYaz("elci" + i, (float)d.saat + 48);
            Duyur(OlayTur.Krallik, $"{Dil.Den(v.ad)} elçi geldi: bedel istemeden barışa razılar. Krallık ekranından iki gün içinde kabul edebilirsin.", null,
                "gorev", -1, true);
        }
    }
}
