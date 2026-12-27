using System;
/// <summary>Esya ve asker listelerini yazar (denge ayari icin).</summary>
public static class Liste
{
    public static void Yaz()
    {
        foreach (var e in Esyalar.Hepsi) Console.WriteLine($"{e.id,-20} {e.tur,-8} kr{e.kultur,2} kd{e.kademe} {e.fiyat,5}  {e.ad}");
        foreach (var a in Askerler.Hepsi) Console.WriteLine($"{a.id,-14} {a.sinif,-12} kd{a.kademe} guc {a.guc:F2} ucret {a.ucret} gel {a.gelisim} maas {a.maas:F1} xp {a.xpGerek} -> {string.Join(",", a.yukselt)}");
    }
}
