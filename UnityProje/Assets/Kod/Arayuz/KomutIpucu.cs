using UnityEngine;

/// <summary>Savasta birlik kartlarinin altinda duran "Ordu komutları" hatirlatmasinin oyuncu ayari (varsayilan acik, aninda uygulanir).</summary>
public static class KomutIpucu
{
    const string AD = "ordu_komut_ipucu";
    static int deger = -1;

    public static bool Acik
    {
        get
        {
            if (deger < 0) deger = Ayarlar.testte ? 1 : PlayerPrefs.GetInt(AD, 1);
            return deger == 1;
        }
        set
        {
            deger = value ? 1 : 0;
            if (Ayarlar.testte) return;
            PlayerPrefs.SetInt(AD, deger);
            PlayerPrefs.Save();
        }
    }
}
