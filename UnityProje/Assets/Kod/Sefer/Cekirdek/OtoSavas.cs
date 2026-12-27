using System.Collections.Generic;
using UnityEngine;

/// <summary>Otomatik savasin bir tarafi: girdi ve sonuc.</summary>
public class OtoTaraf
{
    public readonly List<AskerYigin> askerler = new List<AskerYigin>();     // yalniz saglam sayilari okunur
    public float moral = 60;
    public float carpan = 1;                                                // komutan, yetenek, zorluk
    public float zirh = 1;                                                  // sur ve mevzi: alinan kaybi boler
    public float kahraman;                                                  // savasan komutan/oyuncu gucu (asker gucu birimiyle)
    public float yaraliOran = .4f;                                          // kaybin yarali payi
    public bool surda;                                                      // sur ustunde savunan
    // ---- sonuc
    public readonly Dictionary<string, KayipT> kayip = new Dictionary<string, KayipT>();
    public bool bozuldu;                                                    // kacarak dagildi
    public float kayipOrani;                                                // 0-1 (olen+yarali)
    public void Sifirla() { askerler.Clear(); kayip.Clear(); moral = 60; carpan = zirh = 1; kahraman = 0; yaraliOran = .4f; surda = bozuldu = false; kayipOrani = 0; }
    public void EkleYigin(List<AskerYigin> l) { foreach (var a in l) if (a.saglam > 0) SeferMotoru.Ekle(askerler, a.tip, a.saglam); }
}

/// <summary>
/// Turlar halinde otomatik savas. Kayip hesabi asker turune (guc), sinif ustunlugune (mizrak > suvari > okcu > piyade > mizrak), araziye,
/// sura ve moral bozulmasina dayanir. Yapay zeka savaslari ve oyuncunun "Otomatik" secenegi ayni kurali kullanir.
/// </summary>
public static class OtoSavas
{
    const int AZAMI_TUR = 70, AZAMI_BIRIM = 48;
    const float TEMPO = .052f;                                              // esit ordularda tur basina kayip orani

    struct Birim { public AskerT t; public int giren, kume; public float kalan, saldiri, dayanma, devirdigi; }

    static readonly Birim[][] b = { new Birim[AZAMI_BIRIM], new Birim[AZAMI_BIRIM] };
    static readonly int[] sayi = new int[2];
    static readonly float[] sans = new float[2], moral = new float[2], esik = new float[2], cesaret = new float[2], bas = new float[2];
    static readonly float[,] pay = new float[2, 5];
    static readonly OtoTaraf[] taraf = new OtoTaraf[2];

    // kume: 0 piyade, 1 mizrakli, 2 okcu, 3 suvari, 4 atli okcu        [saldiran, hedef]
    static readonly float[,] Ustunluk =
    {
        { 1.00f, 1.22f, 1.12f, .80f, .75f },
        { .92f, 1.00f, .98f, 1.65f, 1.15f },
        { 1.18f, 1.12f, 1.00f, .82f, .95f },
        { 1.22f, .62f, 1.70f, 1.00f, 1.20f },
        { 1.10f, 1.02f, .98f, .92f, 1.00f }
    };
    static readonly float[] Maruz = { 1, 1, .55f, .95f, .6f };              // on safta olmayanlar daha az vurulur

    static int Kume(Sinif s) => s == Sinif.Mizrakli ? 1 : s == Sinif.Okcu ? 2 : s == Sinif.Suvari ? 3 : s == Sinif.AtliOkcu ? 4 : 0;

    static float AraziK(Arazi a, int kume)
    {
        switch (a)
        {
            case Arazi.Orman: case Arazi.KarOrman: return kume == 3 ? .74f : kume == 4 ? .72f : kume == 2 ? .82f : 1.04f;
            case Arazi.Tepe: case Arazi.Dag: return kume == 3 ? .84f : kume == 4 ? .88f : kume == 2 ? 1.12f : 1;
            case Arazi.Bozkir: return kume == 3 ? 1.12f : kume == 4 ? 1.14f : 1;
            case Arazi.Ova: return kume == 3 ? 1.08f : 1;
            case Arazi.Kar: return kume >= 3 ? .92f : 1;
            default: return 1;
        }
    }

    static void Kur(int k, OtoTaraf t)
    {
        taraf[k] = t;
        int n = 0;
        float c = 0, top = 0;
        foreach (var a in t.askerler)
        {
            var at = Askerler.Bul(a.tip);
            if (at == null || a.saglam <= 0) continue;
            int j = -1;
            for (int i = 0; i < n; i++) if (b[k][i].t == at) { j = i; break; }
            if (j < 0)
            {
                if (n == AZAMI_BIRIM) continue;
                j = n++;
                b[k][j] = new Birim { t = at, kume = Kume(at.sinif), saldiri = Mathf.Pow(at.guc, .56f), dayanma = Mathf.Pow(at.guc, .44f) };
            }
            b[k][j].giren += a.saglam;
            b[k][j].kalan += a.saglam;
            c += at.b.cesaret * a.saglam;
            top += a.saglam;
        }
        sayi[k] = n;
        bas[k] = top;
        cesaret[k] = top > 0 ? c / top : 50;
        moral[k] = 36 + .45f * t.moral;                                       // harita morali yumusatilir: birkac puan savasi tersine cevirmesin
        esik[k] = t.surda ? 6 : 20;
        t.bozuldu = false;
        t.kayip.Clear();
        t.kayipOrani = 0;
    }

    static float Kalan(int k) { float n = 0; for (int i = 0; i < sayi[k]; i++) n += b[k][i].kalan; return n; }

    static void PayHesapla(int k)
    {
        for (int j = 0; j < 5; j++) pay[k, j] = 0;
        float t = 0;
        for (int i = 0; i < sayi[k]; i++)
        {
            float w = b[k][i].kalan * Maruz[b[k][i].kume];
            pay[k, b[k][i].kume] += w;
            t += w;
        }
        if (t <= 0) return;
        for (int j = 0; j < 5; j++) pay[k, j] /= t;
    }

    /// <summary>k tarafinin bu turda verdigi zarar.</summary>
    static float Zarar(int k, int tur, Arazi arazi, Zar z)
    {
        int r = 1 - k;
        float n = Kalan(k), m = Kalan(r);
        // sayi ustunlugunun fazlasi tam verimle savasamaz (cephe darligi)
        float verim = n > m ? 1 - .38f * (n - m) / n : 1;
        if (taraf[r].surda && n > m) verim *= .92f;
        float s = 0;
        for (int i = 0; i < sayi[k]; i++)
        {
            ref var a = ref b[k][i];
            if (a.kalan <= 0) continue;
            float u = 0;
            for (int j = 0; j < 5; j++) u += pay[r, j] * Ustunluk[a.kume, j];
            bool menzilli = a.kume == 2 || a.kume == 4;
            float f = tur < 2 ? (menzilli ? 1.15f : .25f) : 1;               // ilk turlar ok atismasi
            if (taraf[k].surda) f *= menzilli ? 1.35f : a.kume == 3 ? .7f : 1;
            if (taraf[r].surda && a.kume >= 3) f *= .6f;                       // suvari sura karsi yaya savasir
            float kuv = a.kalan * a.saldiri * u * f * AraziK(arazi, a.kume);
            a.devirdigi += kuv;
            s += kuv;
        }
        s = s * verim * taraf[k].carpan * (.72f + .5f * moral[k] / 100) + taraf[k].kahraman;
        return s * TEMPO * sans[k] * z.A(.88f, 1.12f) / taraf[r].zirh;
    }

    static float Uygula(int k, float zarar)
    {
        float w = 0, once = Kalan(k);
        for (int i = 0; i < sayi[k]; i++) w += b[k][i].kalan * Maruz[b[k][i].kume];
        if (w <= 0) return 0;
        for (int i = 0; i < sayi[k]; i++)
        {
            ref var a = ref b[k][i];
            a.kalan = Mathf.Max(0, a.kalan - zarar * a.kalan * Maruz[a.kume] / w / a.dayanma);
        }
        return once > 0 ? (once - Kalan(k)) / bas[k] : 0;
    }

    /// <summary>Savasi cozer; a kazandiysa true. Kayiplar taraflarin kayip sozlugune yazilir (yaz=false: yalniz sonuc).</summary>
    public static bool Coz(OtoTaraf a, OtoTaraf c, Arazi arazi, Zar z, bool yaz = true)
    {
        Kur(0, a);
        Kur(1, c);
        if (bas[0] <= 0 && a.kahraman <= 0) { if (yaz) { Yaz(0, z); Yaz(1, z); } return false; }
        if (bas[1] <= 0) { if (yaz) { Yaz(0, z); Yaz(1, z); } return true; }
        // savasin talihi: mevzi, baskin, komutanin o gunku karari
        sans[0] = z.A(.77f, 1.23f);
        sans[1] = z.A(.77f, 1.23f);
        int kaybeden = -1;
        for (int tur = 0; tur < AZAMI_TUR && kaybeden < 0; tur++)
        {
            PayHesapla(0);
            PayHesapla(1);
            float z0 = Zarar(0, tur, arazi, z), z1 = Zarar(1, tur, arazi, z);
            float k1 = Uygula(1, z0), k0 = Uygula(0, z1);
            MoralDus(0, k0, k1);
            MoralDus(1, k1, k0);
            bool d0 = moral[0] < esik[0] || Kalan(0) < bas[0] * .06f || Kalan(0) < .5f, d1 = moral[1] < esik[1] || Kalan(1) < bas[1] * .06f || Kalan(1) < .5f;
            if (d0 && d1) kaybeden = moral[0] - esik[0] < moral[1] - esik[1] ? 0 : 1;
            else if (d0) kaybeden = 0;
            else if (d1) kaybeden = 1;
        }
        if (kaybeden < 0) kaybeden = Kalan(0) * (1 + moral[0] / 100) < Kalan(1) * (1 + moral[1] / 100) ? 0 : 1;
        taraf[kaybeden].bozuldu = true;
        Takip(kaybeden, z);
        if (yaz) { Yaz(0, z); Yaz(1, z); }
        return kaybeden == 1;
    }

    static void MoralDus(int k, float bizim, float onlar)
    {
        float c = Mathf.Pow(56 / Mathf.Max(20, cesaret[k]), .6f);
        moral[k] -= bizim * 122 * c - onlar * 34;
        if (Kalan(1 - k) > Kalan(k) * 1.7f && !taraf[k].surda) moral[k] -= .9f * c;
        moral[k] = Mathf.Min(moral[k], 100);
    }

    /// <summary>Bozulan tarafin pesine dusulur: kazananin atlilari ve sayi ustunlugu ne kadar coksa o kadar kayip.</summary>
    static void Takip(int k, Zar z)
    {
        float atli = 0, n = Kalan(1 - k);
        for (int i = 0; i < sayi[1 - k]; i++) if (b[1 - k][i].kume >= 3) atli += b[1 - k][i].kalan;
        float kalan = Mathf.Max(1, Kalan(k)), cevirme = Mathf.Clamp01((n / kalan - 1) / 3);
        float p = Mathf.Clamp01((.14f + (n > 0 ? .4f * atli / n : 0) + .42f * cevirme) * z.A(.8f, 1.2f));
        for (int i = 0; i < sayi[k]; i++)
        {
            float kac = b[k][i].kume >= 3 ? .45f : 1;
            b[k][i].kalan *= 1 - p * kac;
        }
    }

    static int Yuvarla(float v, Zar z) { int n = Mathf.FloorToInt(v); return z.F() < v - n ? n + 1 : n; }

    static void Yaz(int k, Zar z)
    {
        var t = taraf[k];
        float dusen = 0, dev = 0;
        for (int i = 0; i < sayi[1 - k]; i++) dusen += b[1 - k][i].giren - b[1 - k][i].kalan;
        for (int i = 0; i < sayi[k]; i++) dev += b[k][i].devirdigi;
        float top = 0;
        for (int i = 0; i < sayi[k]; i++)
        {
            ref var a = ref b[k][i];
            int kayip = Mathf.Clamp(Yuvarla(a.giren - a.kalan, z), 0, a.giren);
            int yarali = 0;
            for (int j = 0; j < kayip; j++) if (z.F() < t.yaraliOran) yarali++;
            t.kayip[a.t.id] = new KayipT
            {
                giren = a.giren, olen = kayip - yarali, yarali = yarali, kacan = t.bozuldu ? a.giren - kayip : 0,
                devirdigi = dev > 0 ? Mathf.RoundToInt(dusen * a.devirdigi / dev) : 0
            };
            top += kayip;
        }
        t.kayipOrani = bas[k] > 0 ? top / bas[k] : 0;
    }

    static readonly Zar tahminZar = new Zar(1);

    /// <summary>a tarafinin kazanma olasiligi (0.02-0.98). Oyunun zarini ilerletmez.</summary>
    public static float Tahmin(OtoTaraf a, OtoTaraf c, Arazi arazi, int deneme = 24)
    {
        tahminZar.s = 0x1234567890ABCDEFUL;
        int k = 0;
        for (int i = 0; i < deneme; i++) if (Coz(a, c, arazi, tahminZar, false)) k++;
        return Mathf.Clamp(k / (float)deneme, .02f, .98f);
    }
}
