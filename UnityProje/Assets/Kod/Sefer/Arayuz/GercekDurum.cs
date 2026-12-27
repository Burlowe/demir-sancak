using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Arayuz testinin gercek motorlu durumu: YeniSefer ile baslar, on iki gun oynatilir, gorev alinir, kale sahibi olunur, kayda yazilir.
/// Her ekran bu kayittan yeniden yuklenerek acilir; boylece kayit okuma da sinanir.
/// </summary>
public static class GercekDurum
{
    static bool hazir;
    static readonly Dictionary<string, byte[]> asil = new Dictionary<string, byte[]>();
    static SeferMotoru S => SeferMotoru.I;

    static void Hazirla()
    {
        if (hazir) return;
        hazir = true;
        // her calistirmanin kendi klasoru: ayni anda iki test birbirinin kaydini bozmaz
        Kayit.Klasor = Path.Combine(Application.temporaryCachePath, "ArayuzTest_" + System.Diagnostics.Process.GetCurrentProcess().Id);
        if (Directory.Exists(Kayit.Klasor)) Directory.Delete(Kayit.Klasor, true);
        Application.quitting += () => { if (Directory.Exists(Kayit.Klasor)) Directory.Delete(Kayit.Klasor, true); };
        var on = OrnekDurum.Kur();
        var d = SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "Alp Tuğrul", kayitAd = "Demir Yemin", tohum = 7, sancak = on.oyuncu.sancak.Kopya(), sac = "sac_uzun" });
        new SeferMotoru(d);
        var o = d.oyuncu;
        o.altin = 12480;
        o.seviye = 9;
        o.xp = 640;
        o.puan = 2;
        o.itibar = 46;
        o.yetenek = on.oyuncu.yetenek;
        o.kusanilan = on.oyuncu.kusanilan;
        o.envanter = on.oyuncu.envanter;
        S.OyuncuGrup.askerler = on.gruplar[0].askerler;
        S.OyuncuGrup.erzak = 90;
        for (int i = 0; i < 12 * 24; i++)
        {
            Coz();
            S.Adim(1);
        }
        Coz();
        // iki kale ve bir koy bizim; savas ve gorevler gercek cagrilarla
        foreach (int i in new[] { 3, 9, 10 }) d.yerlesimler[i].devlet = SeferMotoru.OYUNCU;
        if (!S.Dusman(SeferMotoru.OYUNCU, 1)) S.SavasIlan(1);
        Git(0);
        Debug.Log("TEST GERCEK giris: " + S.YerlesimeGir(0).mesaj);
        for (int i = 0; i < 3; i++) if (d.yerlesimler[0].teklifler.Count > 0) Debug.Log("TEST GERCEK gorev: " + S.GorevAl(0, 0).mesaj);
        S.YerlesimdenCik();
        S.OyuncuGrup.askerler = OrnekDurum.Kur().gruplar[0].askerler;
        S.OyuncuGrup.moral = 74;
        o.altin = 12480;
        S.OyuncuGrup.konum = new Vector2(372, 408);
        S.karsilasma = null;
        S.olaylar.Clear();
        Kayit.Yaz(d, "hazir_beylik");
        Debug.Log("TEST GERCEK krallik: " + S.KrallikKur("Kartalyuva Krallığı", o.sancak, 3).mesaj);
        S.olaylar.Clear();
        Kayit.Yaz(d, "hazir_krallik");
        Kayit.Yaz(d, "yuva_1");
        Kayit.Yaz(d, "yuva_1");
        Kayit.Yaz(d, Kayit.OTOMATIK);
        // ana dosyasi bozuk, yedegi saglam kayit
        Kayit.Yaz(d, "yuva_4");
        Kayit.Yaz(d, "yuva_4");
        File.WriteAllText(Path.Combine(Kayit.Klasor, "yuva_4.json"), "bozuk");
        foreach (var f in Directory.GetFiles(Kayit.Klasor)) asil[f] = File.ReadAllBytes(f);
        Debug.Log($"TEST GERCEK durum: gun {d.Gun}, haber {d.haberler.Count}, grup {d.gruplar.Count}, gorev {d.gorevler.Count}, altin {o.altin}");
    }

    /// <summary>Simulasyon sirasinda acilan karsilasmayi kapatir.</summary>
    static void Coz()
    {
        for (int i = 0; i < 4 && S.karsilasma != null; i++) S.KarsilasmaSec(i == 0 && S.karsilasma.cekilOlur ? KarsilasmaSecim.GeriCekil : KarsilasmaSecim.Otomatik);
        S.sonOzet = null;
    }

    public static SeferDurum Kur(bool krallik)
    {
        Hazirla();
        // onceki ekranin sildigi ya da ustune yazdigi kayitlar geri gelir
        foreach (var f in Directory.GetFiles(Kayit.Klasor)) if (!asil.ContainsKey(f)) File.Delete(f);
        foreach (var q in asil) File.WriteAllBytes(q.Key, q.Value);
        var d = Kayit.Oku(krallik ? "hazir_krallik" : "hazir_beylik", out string h);
        if (d == null || h != "") Debug.Log("TEST KALDI gercek durum okunamadi: " + h);
        return d;
    }

    public static void Git(int yer) { S.OyuncuGrup.konum = S.Yer(yer).konum + new Vector2(0, -3); S.OyuncuGrup.yerlesim = -1; S.OyuncuGrup.durum = GrupDurum.Bekle; }

    /// <summary>Kapisi aciksa iceri girer, dusmanca ise kapisinda durur.</summary>
    public static void Gir(int yer)
    {
        Git(yer);
        S.YerlesimeGir(yer);
        S.olaylar.Clear();
    }

    /// <summary>Kosula uyan ilk grubun yanina gidip karsilasmayi motora actirir.</summary>
    public static void Karsilas(System.Predicate<Grup> uyar)
    {
        var g = S.d.gruplar.Find(q => q.id != 0 && !q.silindi && q.yerlesim < 0 && uyar(q));
        if (g == null) { Debug.Log("TEST KALDI karsilasacak grup yok"); return; }
        g.durum = GrupDurum.Devriye;
        S.OyuncuGrup.konum = g.konum + new Vector2(2.5f, 0);
        S.OyuncuGrup.yerlesim = -1;
        S.GitGrup(g.id);
        for (int i = 0; i < 80 && S.karsilasma == null; i++) S.Adim(.1f);
        if (S.karsilasma == null) Debug.Log($"TEST KALDI karsilasma acilmadi ({g.ad})");
        S.olaylar.Clear();
    }

    public static bool Haydut(Grup g) => g.tur == GrupTur.Haydut;
    public static bool Tarafsiz(Grup g) => g.tur == GrupTur.Lord && !S.Dusman(SeferMotoru.OYUNCU, g.devlet) && g.durum != GrupDurum.Savasta;
    public static bool DusmanLord(Grup g) => g.tur == GrupTur.Lord && S.Dusman(SeferMotoru.OYUNCU, g.devlet) && g.durum != GrupDurum.Savasta;

    /// <summary>Dusman kaleyi kusatir; hazir istenirse kocbasi bitene kadar bekler.</summary>
    public static void Kusat(int yer, bool bekle)
    {
        Git(yer);
        foreach (var g in S.d.gruplar) if (g.id != 0 && g.yerlesim < 0 && (g.konum - S.OyuncuGrup.konum).magnitude < 60) g.konum += new Vector2(0, 120);
        var c = S.KusatmaBaslat(yer);
        if (!c.ok) Debug.Log("TEST KALDI kusatma baslamadi: " + c.mesaj);
        for (int i = 0; bekle && i < 200 && S.karsilasma == null && S.Yer(yer).kusatmaAsama < 1; i++) S.Adim(.2f);
        S.olaylar.Clear();
    }

    /// <summary>Haydutlarla otomatik savas: ozet motorun kendi sonucudur.</summary>
    public static SavasOzet Savas_(bool kazan)
    {
        for (int i = 0; i < 6; i++)
        {
            if (!kazan) S.OyuncuGrup.askerler = new List<AskerYigin> { new AskerYigin("a_acemi", 9, 0, 0), new AskerYigin("a_okcu", 3, 0, 0) };
            Karsilas(kazan ? Haydut : (System.Predicate<Grup>)DusmanLord);
            if (S.karsilasma == null) break;
            S.KarsilasmaSec(KarsilasmaSecim.Otomatik);
            var o = S.sonOzet;
            S.sonOzet = null;
            if (o != null && o.kazandi == kazan) return o;
            Kur(true);
            new SeferMotoru(Kur(true));
        }
        Debug.Log("TEST KALDI istenen savas sonucu cikmadi");
        return OrnekDurum.Ozet(S.d);
    }
}
