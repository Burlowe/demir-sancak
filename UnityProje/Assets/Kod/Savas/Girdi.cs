using UnityEngine;

/// <summary>Bir savascinin o karedeki istegi. Oyuncu ve yapay zeka ayni yapiyi doldurur, ayni kurallarla dovusur.</summary>
public struct Girdi
{
    public Vector3 hareket;
    public bool kos, savun, saldir, zipla, tekme, nisan;
    public float sapma, egim;
    public Yon yon, savunYon;
    public bool geriVites;
    /// <summary>Gerili yayda nefes tutma: sapmayi azaltir, dayaniklilik harcar.</summary>
    public bool nefes;
    /// <summary>Savunurken yana ya da geriye siyrilma adimi.</summary>
    public bool siyril;
    /// <summary>Yilbasi temasi: kar topu firlat.</summary>
    public bool karTopu;
}

/// <summary>Savascinin eylemi. Yeni degerler sona eklenir (gorunum kodu bu adlari kullanir).</summary>
public enum Eylem
{
    Yok, Hazirla, Hazir, Vur, Savun, Sars, Sendele, Yerde, Kalkis,
    YayGer, YayBirak, YayAl, ArbNisan, ArbAt, ArbKur, FirlatHazir, FirlatVur,
    Tekme, Bin, In, Tirman, It, KargiHucum, Gosteri, Olu,
    KalkanVur, KarTopu, KarYap
}
