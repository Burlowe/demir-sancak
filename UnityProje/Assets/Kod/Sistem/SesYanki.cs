using UnityEngine;

/// <summary>Kapali / surla cevrili mekan yankisi: 3B kanallarin gonderdigi ses, erken yansimalar + 8 hatli geri beslemeli
/// gecikme agindan gecip son karisima eklenir. Muzik, ortam ve arayuz sesleri yankilanmaz. Ses is parcaciginda calisir.</summary>
public static class SesYanki
{
    const int Hat = 8, OnBoy = 8192;                            // OnBoy: erken yansima bellegi (2'nin kuvveti)
    static readonly int[] boy48 = { 1123, 1291, 1499, 1733, 1949, 2221, 2503, 2801 };
    static readonly float[] erkenMs = { 9, 17, 31, 47, 68, 12, 21, 27, 53, 74 };                // ilk bes sol, son bes sag
    static readonly float[] erkenG = { .55f, .42f, .33f, .24f, .17f, .50f, .40f, .35f, .22f, .15f };
    static readonly float[][] hat = new float[Hat][];
    static readonly int[] yer = new int[Hat];
    static readonly float[] geri = new float[Hat], alcak = new float[Hat], cik = new float[Hat];
    static readonly int[] erkenYer = new int[10];
    static readonly float[] on = new float[OnBoy], gonderi = new float[8192];
    static int onYer, hiz;
    static float yuksek, onceki, kuyruk;
    static volatile float islak;
    static volatile bool acik;

    /// <summary>Yanki acikken kanallar gonderir; kapaliyken hicbir islem yapilmaz.</summary>
    public static bool Acik => acik;

    /// <summary>y: 0 acik alan (kapali), 0,45 kale avlusu, 1 buyuk tas salon.</summary>
    public static void Kur(float y)
    {
        y = Mathf.Clamp01(y);
        if (y < .01f)
        {
            acik = false;
            return;
        }
        if (hiz == 0)
        {
            hiz = AudioSettings.outputSampleRate;
            for (int k = 0; k < Hat; k++) hat[k] = new float[(int)(boy48[k] * (hiz / 48000f))];
            for (int k = 0; k < erkenMs.Length; k++) erkenYer[k] = Mathf.Min(OnBoy - 1, (int)(erkenMs[k] * .001f * hiz));
        }
        float sure = Mathf.Lerp(.7f, 2.4f, y);                  // -60 dB'ye sonme suresi
        for (int k = 0; k < Hat; k++) geri[k] = Mathf.Pow(10, -3f * hat[k].Length / (sure * hiz));
        islak = Mathf.Lerp(.32f, .80f, y);
        acik = true;
    }

    /// <summary>Bir 3B kanalin parcasini gonderi yoluna ekler.</summary>
    public static void Gonder(float[] veri, int kanal, float g)
    {
        int adet = Mathf.Min(veri.Length / kanal, gonderi.Length);
        g /= kanal;
        for (int n = 0, j = 0; n < adet; n++)
        {
            float x = 0;
            for (int c = 0; c < kanal; c++) x += veri[j++];
            gonderi[n] += x * g;
        }
    }

    /// <summary>Gonderiyi yankilayip son karisima ekler. Dinleyicideki suzgecten, parcada bir kez cagrilir.</summary>
    public static void Isle(float[] cikis, int kanal)
    {
        if (hiz == 0 || !acik && kuyruk < 1e-5f) return;
        int adet = Mathf.Min(cikis.Length / kanal, gonderi.Length);
        float w = islak, tepe = 0;
        for (int n = 0; n < adet; n++)
        {
            float x = gonderi[n];
            gonderi[n] = 0;
            yuksek = .982f * (yuksek + x - onceki);             // 140 Hz alti yankiya girmez: ugultu birikmesin
            onceki = x;
            on[onYer] = yuksek;
            float sol = 0, sag = 0;
            for (int k = 0; k < 5; k++)
            {
                sol += on[onYer - erkenYer[k] & OnBoy - 1] * erkenG[k];
                sag += on[onYer - erkenYer[k + 5] & OnBoy - 1] * erkenG[k + 5];
            }
            float gir = on[onYer - erkenYer[1] & OnBoy - 1] * .35f + 1e-18f;
            onYer = onYer + 1 & OnBoy - 1;
            float top = 0;
            for (int k = 0; k < Hat; k++)
            {
                alcak[k] += (hat[k][yer[k]] - alcak[k]) * .62f;  // havanin ve tasin tizleri yutmasi
                cik[k] = alcak[k] * geri[k];
                top += cik[k];
            }
            top *= 2f / Hat;                                    // Householder dagitimi: enerji korunur, renk vermez
            for (int k = 0; k < Hat; k++)
            {
                hat[k][yer[k]] = gir + cik[k] - top;
                if (++yer[k] == hat[k].Length) yer[k] = 0;
            }
            sol = (sol + cik[0] - cik[2] + cik[4] - cik[6]) * w;
            sag = (sag + cik[1] - cik[3] + cik[5] - cik[7]) * w;
            float a = sol < 0 ? -sol : sol;
            if (a > tepe) tepe = a;
            cikis[n * kanal] += sol;
            if (kanal > 1) cikis[n * kanal + 1] += sag;
        }
        kuyruk = tepe;
    }
}
