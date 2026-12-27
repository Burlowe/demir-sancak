using System.Collections.Generic;
using UnityEngine;

/// <summary>Test sirasinda savas betiklerinin kare basina suresini ve bellek ayirmasini olcer. Test disinda hicbir sey yapmaz.</summary>
public static class SavasOlcum
{
    public static readonly Dictionary<string, List<float>> sure = new Dictionary<string, List<float>>();
    /// <summary>Bolum bolum toplam bellek artisi (bayt).</summary>
    public static readonly Dictionary<string, double> ayiran = new Dictionary<string, double>();
    public static readonly List<float> toplam = new List<float>(32768);
    /// <summary>Kare basina yonetilen bellek artisi (bayt); toplama olan kareler atlanir.</summary>
    public static readonly List<float> ayirma = new List<float>(32768);

    static readonly System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
    static readonly double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    static long son;
    static double kare;
    static long bellek;
    static double ayrilan;
    static bool Acik => OtoTest.Acik;

    /// <summary>-gciz 1: ayirmanin hangi asker isinde oldugunu ornekler (ayirma 4 KB sayfa olarak gorunur).</summary>
    public static readonly bool Iz = OtoTest.P("gciz", out _);
    static long izBellek;
    static readonly double[] iz = new double[128];

    public static void IzBasla() => izBellek = System.GC.GetTotalMemory(false);

    public static void IzBirak(Eylem e, bool yakin)
    {
        long b = System.GC.GetTotalMemory(false);
        if (b > izBellek) iz[(int)e * 2 + (yakin ? 1 : 0)] += b - izBellek;
        izBellek = b;
    }

    /// <summary>Izleri rapor sozlugune aktarir.</summary>
    public static void IzDok()
    {
        for (int i = 0; i < iz.Length; i++)
        {
            if (iz[i] > 0) ayiran[$"iz {(Eylem)(i / 2)} {(i % 2 == 1 ? "yakin" : "uzak")}"] = iz[i];
        }
    }

    public static void Basla()
    {
        if (!Acik) return;
        if (!sw.IsRunning) sw.Start();
        kare = 0;
        ayrilan = 0;
        bellek = System.GC.GetTotalMemory(false);
        son = sw.ElapsedTicks;
    }

    public static void Devam()
    {
        if (!Acik) return;
        bellek = System.GC.GetTotalMemory(false);
        son = sw.ElapsedTicks;
    }

    public static void Yaz(string ad)
    {
        if (!Acik) return;
        long t = sw.ElapsedTicks;
        double d = (t - son) * ms;
        kare += d;
        long b = System.GC.GetTotalMemory(false);
        ayrilan += b - bellek;
        if (b > bellek)
        {
            ayiran.TryGetValue(ad, out double e);
            ayiran[ad] = e + (b - bellek);
        }
        if (!sure.TryGetValue(ad, out var l)) sure[ad] = l = new List<float>(32768);
        l.Add((float)d);
        bellek = System.GC.GetTotalMemory(false);
        son = sw.ElapsedTicks;
    }

    public static void Bitir()
    {
        if (!Acik) return;
        Yaz("kamera");
        toplam.Add((float)kare);
        if (ayrilan >= 0) ayirma.Add((float)ayrilan);
    }
}
