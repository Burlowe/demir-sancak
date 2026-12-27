using System;
using System.IO;
using UnityEngine;

/// <summary>-seskayit &lt;dosya.wav&gt;: oyunun son karisimini dinleyiciden alip 32 bit WAV'a yazar, hoparlore sessizlik verir
/// (ses dengesi olcumu icin). Gercek zamanlidir: oto testle birlikte -gercek 1 verilmelidir.</summary>
public class SesKayit : MonoBehaviour
{
    static SesKayit i;
    readonly object kilit = new object();
    FileStream dosya;
    BinaryWriter yaz;
    byte[] ara = new byte[0];
    int kanal, hiz;
    long veri;

    /// <summary>Kaydedilen sure (sn); kayit yoksa 0.</summary>
    public static float Sure => i ? i.veri / 4f / i.kanal / i.hiz : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Baslat()
    {
        var a = Environment.GetCommandLineArgs();
        int k = Array.IndexOf(a, "-seskayit");
        if (k < 0 || k + 1 >= a.Length) return;
        var g = new GameObject("SesKayit");
        DontDestroyOnLoad(g);
        i = g.AddComponent<SesKayit>();
        i.Ac(a[k + 1]);
    }

    void Ac(string yol)
    {
        dosya = File.Create(yol);
        yaz = new BinaryWriter(dosya);
        yaz.Write(new byte[44]);
        kanal = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
        hiz = AudioSettings.outputSampleRate;
        SesSinirlayici.kayit = this;
    }

    /// <summary>Ses is parcacigindan: parcayi dosyaya yazar ve hoparlore gidecek veriyi susturur.</summary>
    public void Al(float[] parca)
    {
        lock (kilit)
        {
            if (dosya == null) return;
            int boy = parca.Length * 4;
            if (ara.Length < boy) ara = new byte[boy];
            Buffer.BlockCopy(parca, 0, ara, 0, boy);
            yaz.Write(ara, 0, boy);
            veri += boy;
        }
        Array.Clear(parca, 0, parca.Length);
    }

    void OnApplicationQuit()
    {
        SesSinirlayici.kayit = null;
        lock (kilit) BaslikYaz();
        Debug.Log($"TEST SESKAYIT {veri / 4 / kanal / (float)hiz:F1} sn, {hiz} Hz, {kanal} kanal");
    }

    void BaslikYaz()
    {
        if (dosya == null) return;
        dosya.Position = 0;
        yaz.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        yaz.Write((int)(36 + veri));
        yaz.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
        yaz.Write(16);
        yaz.Write((short)3);
        yaz.Write((short)kanal);
        yaz.Write(hiz);
        yaz.Write(hiz * kanal * 4);
        yaz.Write((short)(kanal * 4));
        yaz.Write((short)32);
        yaz.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        yaz.Write((int)veri);
        yaz.Dispose();
        dosya = null;
    }
}
