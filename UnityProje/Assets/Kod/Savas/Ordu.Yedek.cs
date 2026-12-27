using System.Collections.Generic;
using UnityEngine;

/// <summary>Sahaya sigmayan askerler: boru sesiyle, gruplar halinde usten katilirlar.</summary>
public partial class Ordu
{
    /// <summary>Sahaya girmeyi bekleyen asker sayisi.</summary>
    public int yedek;
    /// <summary>Sahadaki azami asker (0: sinirsiz).</summary>
    public int azami;
    /// <summary>Kac takviye grubu geldi.</summary>
    [System.NonSerialized] public int takviyeNo;

    readonly List<string> kuyruk = new List<string>();
    float yedekT = 12;

    const int GrupAz = 8, GrupCok = 18;
    const float GrupAra = 14;

    public void YedekEkle(string tip)
    {
        kuyruk.Add(tip);
        yedek = kuyruk.Count;
    }

    /// <summary>Hala bekleyenlerin turleri (sonuc denetimi icin).</summary>
    public IEnumerable<string> YedekTurleri() => kuyruk;

    void YedekAdim(float dt)
    {
        if (yedek == 0 || Savas.I.asama != Savas.Asama.Savas) return;
        yedekT -= dt;
        if (yedekT > 0) return;
        yedekT = 1;
        int bosluk = azami - kalanS;
        if (bosluk < Mathf.Min(GrupAz, yedek)) return;
        int n = Mathf.Min(bosluk, Mathf.Min(GrupCok, yedek));
        yedekT = GrupAra;
        takviyeNo++;
        for (int i = 0; i < n; i++) Savas.I.TakviyeEkle(this, kuyruk[i], i, n);
        kuyruk.RemoveRange(0, n);
        yedek = kuyruk.Count;
        for (int i = 0; i < birlikler.Count; i++) birlikler[i].Diz(true);
        Ses.Cal(takim == 0 ? "boru_takip" : "boru_dusman", us, 1, 1.1f);
        Savas.I.Bildir(takim == 0 ? $"Takviye geldi: {n} asker!" : $"Düşmana takviye geldi: {n} asker!", takim == 0 ? 0 : 1);
    }
}
