using System;

/// <summary>Sefer cekirdegi konsol testleri. Kullanim: bash Araclar/sefertest.sh birim | dunya [tohum sayisi] [gun] | oyuncu [tohum sayisi] [zorluk] [ayrintili tohum] [tohum kaydirma] | fetih [tohum] [zorluk] [gun] | kayit | haber [tohum] [gun] | savas | performans | metin [tohum] [dk] | harita cikti.ppm | liste</summary>
public static class Program
{
    public static int Main(string[] a)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        string k = a.Length > 0 ? a[0] : "yardim";
        int S(int i, int v) => a.Length > i && int.TryParse(a[i], out int n) ? n : v;
        switch (k)
        {
            case "harita": HaritaCiz.Ciz(a.Length > 1 ? a[1] : "harita.ppm"); return 0;
            case "liste": Liste.Yaz(); return 0;
            case "birim": return BirimTest.Calistir();
            case "savas": return SavasTest.Calistir();
            case "dunya": return DunyaTest.Calistir(S(1, 12), S(2, 100), S(3, 1));
            case "oyuncu": return OyuncuTest.Calistir(S(1, 24), S(2, 1), S(3, 0), S(4, 0));
            case "performans": return DunyaTest.Performans(S(1, 3), S(2, 20));
            case "fetih": return OyuncuTest.Fetih(S(1, 12), S(2, 1), S(3, 80), S(4, 0));
            case "metin": Metin.Yaz(S(1, 37), S(2, 40)); return 0;
            case "haber": DunyaTest.HaberYaz(S(1, 101), S(2, 40)); return 0;
            case "kayit": return KayitTest.Calistir();
        }
        Console.WriteLine("komutlar: birim, dunya, oyuncu, kayit, savas, harita, liste");
        return k == "yardim" ? 0 : 2;
    }
}

/// <summary>PASS/FAIL sayaci.</summary>
public static class T
{
    public static int gecen, kalan;
    public static void Sifirla() { gecen = kalan = 0; }
    public static bool Ok(bool kosul, string ad, string ek = "")
    {
        if (kosul) { gecen++; if (ayrinti) Console.WriteLine("PASS " + ad); }
        else { kalan++; Console.WriteLine("FAIL " + ad + (ek != "" ? "  [" + ek + "]" : "")); }
        return kosul;
    }
    public static bool ayrinti = false;
    public static int Bitir(string ad)
    {
        Console.WriteLine($"{(kalan == 0 ? "PASS" : "FAIL")} {ad}: {gecen} gecti, {kalan} kaldi");
        return kalan == 0 ? 0 : 1;
    }
}
