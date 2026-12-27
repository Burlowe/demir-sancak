using System;
using System.Collections.Generic;

/// <summary>Oyuncunun gorecegi metinleri toplar: olaylar, karsilasmalar, ozetler (dil ve anlam denetimi icin).</summary>
public static class Metin
{
    public static void Yaz(int tohum, int dakika)
    {
        var b = new Bot(tohum, 1);
        var gorulen = new HashSet<string>();
        void S(string t, string m) { if (!string.IsNullOrEmpty(m) && gorulen.Add(m)) Console.WriteLine($"{t,-10} {m.Replace("\n", " | ")}"); }
        b.dinle = (o, k, z) =>
        {
            if (o != null) S("olay:" + o.tur + (o.duraklat ? "*" : "") + (o.ses != null ? " [" + o.ses + "]" : ""), o.metin);
            if (k != null) S("KARSILASMA", $"{k.baslik} -- {k.metin} (biz {k.bizSayi}, onlar {k.onlarSayi}, sans %{k.kazanmaSansi * 100:0}, kacma %{k.kacmaSansi * 100:0}, harac {k.harac}; savas {k.savasOlur} oto {k.otomatikOlur} cekil {k.cekilOlur} kac {k.kacOlur} konus {k.konusOlur})");
            if (z != null) S("OZET", $"{z.baslik} -- {z.metin} altin {z.altin} xp {z.xp:0} itibar {z.itibar:0.0} fetih {z.fethedilen} notlar: {string.Join(" / ", z.notlar)} ganimet: {string.Join(", ", z.ganimet.ConvertAll(e => e.adet + "x " + Esyalar.Ad(e)))}");
        };
        b.Oyna(dakika * 60);
        for (int i = 0; i < 400 && b.sn < dakika * 60 + 1800; i++) b.Kampanya();
        var m = b.m;
        Console.WriteLine("---- aciklamalar");
        Console.WriteLine(m.HizAciklama(m.OyuncuGrup));
        Console.WriteLine(m.MoralAciklama(m.OyuncuGrup));
        Console.WriteLine(m.AzamiAskerAciklama());
        Console.WriteLine(m.sonGunluk);
        for (int i = 0; i < 6; i++) Console.WriteLine(SeferMotoru.YetenekAd[i] + ": " + m.YetenekAciklama((Yetenek)i, 3));
        for (int i = 0; i < 5; i++) Console.WriteLine(SeferMotoru.YapiAd[i] + ": " + m.YapiAciklama((Yapi)i, 2));
    }
}
