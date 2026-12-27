using UnityEngine;

public enum Mod { Meydan, Kusatma, Duello, KarTopu }

/// <summary>Menuden ya da seferden savasa tasinan ayarlar.</summary>
public class MacAyar
{
    public static MacAyar I = new MacAyar();
    public static readonly string[] ZorlukAd = { "Acemi", "Savaşçı", "Efsane" };

    public Mod mod = Mod.Meydan;
    public int[] kr = { 0, 1 };
    public int[][] ordu = { new[] { 12, 10, 8, 10, 6, 4 }, new[] { 12, 10, 8, 10, 6, 4 } };
    public int zorluk = 1;
    public bool oyuncuSaldiran = true;
    public DonanimSecimi donanim = DonanimSecimi.Varsayilan(0);
    public string rakipSilah = "kilic_a";
    public string rakipKalkan = "kalkan_a";
    public int butce = 5000;
    /// <summary>Kar Topu Savasi'nda takim basina kisi (1-50).</summary>
    public int karTopuSayi = 20;

    string sahne = "Ova";
    SavasGirdi sefer_;
    MacAyar menu;

    /// <summary>Hizli savas haritasi. Kar Topu Savasi koyde (yoksa ovada) oynanir; derlemede olmayan sahne yerine benzeri acilir.</summary>
    public string harita
    {
        get => SavasKopru.Sahne(mod == Mod.KarTopu ? "Koy" : sahne);
        set => sahne = value;
    }

    /// <summary>
    /// null degilse savas seferden geliyor: ordular, sahne, hava, komutanlar buradan kurulur. Atandiginda mod, kultur, zorluk ve
    /// donanim alanlari seferden doldurulur; null yapilinca menunun secimleri geri gelir.
    /// </summary>
    public SavasGirdi sefer
    {
        get => sefer_;
        set
        {
            if (value != null && sefer_ == null) menu = Kopya();
            sefer_ = value;
            if (value != null) SavasKopru.AyariDoldur(this, value);
            else if (menu != null)
            {
                Geri(menu);
                menu = null;
            }
        }
    }

    MacAyar Kopya() => new MacAyar
    {
        mod = mod, kr = (int[])kr.Clone(), zorluk = zorluk, oyuncuSaldiran = oyuncuSaldiran, donanim = donanim, sahne = sahne
    };

    void Geri(MacAyar m)
    {
        mod = m.mod;
        kr = m.kr;
        zorluk = m.zorluk;
        oyuncuSaldiran = m.oyuncuSaldiran;
        donanim = m.donanim;
        sahne = m.sahne;
    }

    public int Toplam(int t)
    {
        int n = 0;
        foreach (var x in ordu[t]) n += x;
        return n;
    }

    public int Tutar(int t)
    {
        int n = 0;
        for (int i = 0; i < 6; i++) n += ordu[t][i] * Tanimlar.Birim(kr[t], (Sinif)i).fiyat;
        return n;
    }

    // hafif, agir, mizrak, okcu, suvari, atli okcu
    static readonly float[][] agirlik = {
        new[] { .22f, .22f, .16f, .18f, .14f, .08f },
        new[] { .14f, .36f, .22f, .22f, .06f, 0 },
        new[] { .14f, .12f, .12f, .10f, .32f, .20f },
        new[] { .16f, .12f, .16f, .36f, .06f, .14f } };

    /// <summary>Butceyi secilen tarza gore siniflara dagitir. tarz: 0 dengeli, 1 savunma, 2 atli, 3 okcu.</summary>
    public static int[] Doldur(int kr, int butce, int tarz)
    {
        var r = new int[6];
        var a = agirlik[Mathf.Clamp(tarz, 0, 3)];
        int kalan = butce;
        for (int i = 0; i < 6; i++)
        {
            int f = Tanimlar.Birim(kr, (Sinif)i).fiyat;
            r[i] = Mathf.FloorToInt(butce * a[i] / f);
            kalan -= r[i] * f;
        }
        int ucuz = Mathf.Max(1, Tanimlar.Birim(kr, Sinif.HafifPiyade).fiyat);
        while (kalan >= ucuz)
        {
            r[0]++;
            kalan -= ucuz;
        }
        return r;
    }
}
