using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ses kumesi: es zamanli ses siniri, oncelik ve kisma kurallari kumeye gore verilir.</summary>
public enum SesGrup { Carpma, Savurma, Ayak, Nal, Insan, Hayvan, Ok, Buyuk, Kalabalik, Boru, Arayuz }

/// <summary>Bir ses anahtarinin oynatma kurallari ve klip torbasi (ayni klip art arda calmaz).</summary>
public sealed class SesTanim
{
    public string ad;
    public SesGrup grup;
    /// <summary>Kazanc (0-1) ve duyulma uzakligi (m).</summary>
    public float kazanc = 1, azami = 90;
    /// <summary>Bu anahtardan ayni anda calabilecek ses sayisi.</summary>
    public int sinir = 4;
    /// <summary>Iki calis arasi en kisa sure (sn), yakinda.</summary>
    public float ara = .03f;
    /// <summary>Rastgele perde (+-oran) ve guc (0-oran) oynamasi.</summary>
    public float perde = .05f, guc = .15f;
    /// <summary>Calarken muzigi kisma derinligi (0 kismaz).</summary>
    public float kis;
    /// <summary>Uzakta bunun yerine calan anahtar ve esik (m).</summary>
    public string uzakAd;
    public float uzakEsik = 45;
    /// <summary>Zemine gore Ses.Adim / Ses.Nal'a yonlenir.</summary>
    public bool yuzeyli;

    [NonSerialized] public AudioClip[] klipler;
    [NonSerialized] public SesTanim uzak;
    [NonSerialized] public int etkin;
    [NonSerialized] public float son = -9, son2 = -9;
    int[] torba;
    int sira, sonKlip = -1;

    /// <summary>Torbadan siradaki klip: hepsi bir kez calmadan tekrar etmez, torba yenilenirken son klip basa gelmez.</summary>
    public AudioClip Cek()
    {
        int n = klipler.Length;
        if (n == 1) return klipler[0];
        if (torba == null)
        {
            torba = new int[n];
            for (int k = 0; k < n; k++) torba[k] = k;
            sira = n;
        }
        if (sira >= n)
        {
            for (int k = n - 1; k > 0; k--) Takas(k, UnityEngine.Random.Range(0, k + 1));
            if (torba[0] == sonKlip) Takas(0, UnityEngine.Random.Range(1, n));
            sira = 0;
        }
        sonKlip = torba[sira++];
        return klipler[sonKlip];
    }

    void Takas(int a, int b) => (torba[a], torba[b]) = (torba[b], torba[a]);
}

/// <summary>Butun anahtarlarin oynatma tablosu. Listede olmayan anahtar kumenin varsayilanlariyla calar.</summary>
public static class SesTablo
{
    static Dictionary<string, SesTanim> tablo;

    /// <summary>Kume basina es zamanli ses siniri (SesGrup sirasi).</summary>
    public static readonly int[] GrupSinir = { 12, 5, 6, 8, 7, 3, 7, 5, 3, 3, 6 };
    /// <summary>Kume onceligi: kanal kalmayinca dusuk olan susar.</summary>
    public static readonly float[] GrupOnem = { 1.0f, .55f, .35f, .5f, 1.1f, .9f, .8f, 1.6f, 2.0f, 4.0f, 3.0f };
    /// <summary>Mekan yankisina (SesYanki) giden pay.</summary>
    public static readonly float[] GrupYanki = { .75f, .3f, .5f, .7f, .8f, .8f, .5f, 1.0f, 1.0f, 1.0f, 0f };

    public static SesTanim Bul(string ad)
    {
        if (tablo == null) Doldur();
        return tablo.TryGetValue(ad, out var t) ? t : null;
    }

    public static IEnumerable<SesTanim> Hepsi { get { if (tablo == null) Doldur(); return tablo.Values; } }

    static void T(string adlar, SesGrup g, float kazanc, float azami, int sinir, float ara = .03f, float perde = .05f, float kis = 0, string uzakAd = null, float uzakEsik = 45, bool yuzeyli = false)
    {
        foreach (var ad in adlar.Split(' '))
            tablo[ad] = new SesTanim { ad = ad, grup = g, kazanc = kazanc, azami = azami, sinir = sinir, ara = ara, perde = perde, kis = kis, uzakAd = uzakAd, uzakEsik = uzakEsik, yuzeyli = yuzeyli };
    }

    static void Doldur()
    {
        tablo = new Dictionary<string, SesTanim>(192);
        Carpmalar();
        Hareketler();
        Canlilar();
        Buyukler();
        Isaretler();
        Arayuz();
        foreach (var a in Varliklar.I.sesler)
        {
            if (a.klipler == null || a.klipler.Length == 0) continue;
            if (!tablo.TryGetValue(a.ad, out var t)) tablo[a.ad] = t = new SesTanim { ad = a.ad, grup = SesGrup.Carpma };
            t.klipler = a.klipler;
        }
        foreach (var t in tablo.Values)
            if (t.uzakAd != null && tablo.TryGetValue(t.uzakAd, out var u) && u.klipler != null) t.uzak = u;
    }

    static void Carpmalar()
    {
        const string u = "carpisma_uzak";
        T("kilic metal", SesGrup.Carpma, .80f, 110, 4, .030f, .06f, 0, u);
        T("parry", SesGrup.Carpma, 1.0f, 110, 2, .05f, .025f, .15f);
        T("savun_kir", SesGrup.Carpma, 1.0f, 100, 2, .05f, .04f, .10f);
        T("zirh vur_kilic_plaka vur_balta_plaka vur_topuz_plaka vur_mizrak_plaka", SesGrup.Carpma, .85f, 100, 4, .03f, .06f, 0, u);
        T("vur_kilic_zincir vur_balta_zincir vur_topuz_zincir vur_mizrak_zincir", SesGrup.Carpma, .82f, 90, 4, .03f, .06f, 0, u);
        T("et vur_kilic_kumas vur_balta_kumas vur_topuz_kumas vur_mizrak_kumas vur_kilic_deri vur_balta_deri vur_topuz_deri vur_mizrak_deri", SesGrup.Carpma, .80f, 75, 4, .03f, .06f, 0, u, 40);
        T("tekme", SesGrup.Carpma, .80f, 60, 2);
        T("ezme kargi_vur", SesGrup.Carpma, 1.0f, 95, 3, .05f);
        T("kalkan kalkan_kilic kalkan_balta kalkan_topuz kalkan_mizrak kalkan_kenar kalkan_agir", SesGrup.Carpma, .85f, 110, 4, .03f, .06f, 0, u);
        T("kalkan_catla", SesGrup.Carpma, .95f, 100, 2, .05f);
        T("kirilma kargi_kir", SesGrup.Carpma, 1.0f, 130, 2, .06f, .05f, .08f);
        T("dusus dusus_kumas dusus_zincir dusus_plaka", SesGrup.Carpma, .72f, 70, 3, .05f, .07f);
        T("esya_dus", SesGrup.Carpma, .45f, 45, 3, .05f, .08f);
        T("carpisma_uzak", SesGrup.Carpma, .60f, 180, 4, .10f, .10f);
        T("kar_topu_isabet", SesGrup.Carpma, .75f, 70, 5, .03f, .09f);
    }

    static void Hareketler()
    {
        T("savur", SesGrup.Savurma, .70f, 40, 3, .05f, .07f);
        T("savur_agir", SesGrup.Savurma, .80f, 50, 3, .05f, .07f);
        T("firlat kar_topu", SesGrup.Savurma, .75f, 45, 4, .04f, .07f);
        T("yay", SesGrup.Ok, .60f, 85, 4, .035f, .05f);
        T("arbalet", SesGrup.Ok, .78f, 100, 4, .035f, .05f);
        T("yay_ger", SesGrup.Ok, .34f, 16, 2, .10f, .05f);
        T("arb_kur", SesGrup.Ok, .40f, 20, 2, .15f, .04f);
        T("ok_gecis", SesGrup.Ok, .62f, 14, 3, .08f, .08f);
        T("ok_kalkan ok_ahsap ok_zirh ok_et ok_tas", SesGrup.Ok, .72f, 75, 4, .035f, .06f);
        T("ok_toprak", SesGrup.Ok, .50f, 45, 3, .045f, .08f);
        T("adim adim_zirh", SesGrup.Ayak, .80f, 28, 4, .045f, .07f, 0, null, 45, true);
        T("adim_ot adim_toprak adim_kar", SesGrup.Ayak, .80f, 28, 4, .045f, .08f);
        T("adim_tas adim_ahsap adim_su", SesGrup.Ayak, .90f, 34, 4, .045f, .06f);
        T("zirh_adim", SesGrup.Ayak, .50f, 24, 3, .06f, .06f);
        T("nal", SesGrup.Nal, .80f, 75, 6, .025f, .07f, 0, "nal_uzak", 42, true);
        T("nal_ot nal_toprak nal_kar nal_su", SesGrup.Nal, .80f, 75, 6, .025f, .07f, 0, "nal_uzak", 42);
        T("nal_tas nal_ahsap", SesGrup.Nal, .85f, 85, 6, .025f, .06f, 0, "nal_uzak", 48);
        T("nal_uzak", SesGrup.Nal, .60f, 170, 2, .60f, .06f);
        T("kosum cingirak", SesGrup.Nal, .40f, 26, 2, .12f, .06f);
        T("kusan eyer", SesGrup.Savurma, .60f, 28, 3, .05f);
    }

    static void Canlilar()
    {
        T("efor", SesGrup.Insan, .62f, 45, 3, .07f, .05f);
        T("aci", SesGrup.Insan, .80f, 60, 3, .07f, .05f);
        T("olum", SesGrup.Insan, .90f, 80, 3, .08f, .05f);
        T("yanit", SesGrup.Insan, .72f, 60, 4, .09f, .05f);
        T("kacis", SesGrup.Insan, .72f, 80, 3, .15f, .05f);
        T("nara", SesGrup.Insan, 1.0f, 180, 2, .20f, .03f, .35f);
        T("kahkaha", SesGrup.Insan, .40f, 60, 2, .40f, .05f);
        T("islik", SesGrup.Insan, .60f, 90, 1, .20f, .02f);
        T("kisneme at_aci", SesGrup.Hayvan, .80f, 110, 2, .15f, .06f);
        T("at_soluk", SesGrup.Hayvan, .60f, 28, 2, .15f, .07f);
        T("nara_ordu", SesGrup.Kalabalik, 1.0f, 320, 2, .30f, .04f, .40f);
        T("hucum_kukre", SesGrup.Kalabalik, 1.0f, 380, 2, .50f, .04f, .40f);
        T("zafer_tezahurat", SesGrup.Kalabalik, .95f, 380, 2, .50f, .02f, .25f);
        T("bozgun", SesGrup.Kalabalik, .85f, 260, 2, .60f, .04f, .20f);
    }

    static void Buyukler()
    {
        T("gulle", SesGrup.Buyuk, 1.0f, 320, 3, .06f, .08f, .20f);
        T("duvar_yikil kapi_kir", SesGrup.Buyuk, 1.0f, 380, 1, .30f, .03f, .35f);
        T("kocbasi kapi", SesGrup.Buyuk, 1.0f, 260, 2, .06f, .05f, .12f);
        T("mancinik", SesGrup.Buyuk, .95f, 240, 2, .10f, .05f, .10f);
        T("kapi_ac", SesGrup.Buyuk, .75f, 140, 1, .30f, .03f);
        T("tekerlek", SesGrup.Buyuk, .55f, 70, 2, .40f, .06f);
        T("merdiven merdiven_dus", SesGrup.Buyuk, .85f, 150, 2, .10f, .05f);
        T("can_kucuk", SesGrup.Buyuk, .50f, 70, 3, .10f, .02f);
    }

    static void Isaretler()
    {
        T("boru_hucum boru_takip boru_cekil boru_dur boru_ilerle boru_duzen boru_ates boru_ateskes boru_kusatma boru_dusman", SesGrup.Boru, .85f, 420, 2, .15f, .012f, .50f);
        T("davul_hucum davul_ilerle davul_dur davul_cekil davul_takip", SesGrup.Boru, .85f, 380, 2, .15f, .015f, .35f);
        T("zafer yenilgi", SesGrup.Boru, .95f, 400, 1, .50f, 0, .80f);
    }

    static void Arayuz()
    {
        T("tik uzer", SesGrup.Arayuz, 1.0f, 60, 2, .03f, .03f);
        T("sayfa para muhur insaat bildirim hata", SesGrup.Arayuz, .85f, 60, 2, .06f, .03f);
        T("gorev seviye", SesGrup.Arayuz, .90f, 60, 1, .20f, 0, .35f);
        T("fetih", SesGrup.Arayuz, .95f, 60, 1, .20f, 0, .60f);
    }
}
