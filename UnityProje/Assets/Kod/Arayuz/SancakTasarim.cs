using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sancak tasarlama bolumu: desen, arma ve iki renk. Yeni sefer ve krallik kurulusu ortak kullanir.</summary>
public class SancakTasarim
{
    readonly Sancak s;
    readonly Action degisti;
    readonly Image[] desenK, armaK;
    readonly Image[] desenI;

    static readonly Sancak[] kultur = { new Sancak(0, 0, "2B4580", "D6D8DC"), new Sancak(0, 1, "8C241F", "DEA645"), new Sancak(0, 2, "21543D", "DBDED1"), new Sancak(0, 3, "2A2522", "85382A") };
    /// <summary>Kulturlerin (ve haydutlarin) degismez sancaklari.</summary>
    public static Sancak Kultur(int kr) => kultur[Mathf.Clamp(kr, 0, 3)];

    /// <summary>w x 560 birimlik alana kurulur.</summary>
    public SancakTasarim(Transform e, float x, float y, float w, Sancak s, Action degisti)
    {
        this.s = s;
        this.degisti = degisti;
        // genis alanda daha buyuk ornekler
        float b = w > 940 ? 74 : 62;
        const float ara = 8;
        int sut = Mathf.FloorToInt((w + ara) / (b + ara));
        UI.Baslik(e, "Desen", x, y, w);
        int nd = SancakUret.DesenAd.Length;
        desenK = new Image[nd];
        desenI = new Image[nd];
        for (int i = 0; i < nd; i++)
        {
            int q = i;
            var k = Kare(e, x + i % sut * (b + ara), y + 44 + i / sut * (b + ara), b, () => { s.desen = q; Tazele(); });
            desenK[i] = k;
            desenI[i] = Ic(k, null);
            IpucuBag.Bagla(k.gameObject, () => SancakUret.DesenAd[q]);
        }
        float y2 = y + 44 + (nd + sut - 1) / sut * (b + ara) + 12;
        UI.Baslik(e, "Arma", x, y2, w);
        armaK = new Image[16];
        for (int i = 0; i < 16; i++)
        {
            int q = i;
            var k = Kare(e, x + i % sut * (b + ara), y2 + 44 + i / sut * (b + ara), b, () => { s.arma = q; Tazele(); });
            armaK[i] = k;
            Ic(k, "sancak_arma_" + i).color = new Color(.93f, .84f, .64f);
            IpucuBag.Bagla(k.gameObject, () => SancakUret.ArmaAd[q]);
        }
        float y3 = y2 + 44 + (16 + sut - 1) / sut * (b + ara) + 12;
        var c = new Color[SancakUret.Boya.Length];
        for (int i = 0; i < c.Length; i++) c[i] = SancakUret.Renk(SancakUret.Boya[i]);
        float yar = (w - 24) / 2;
        int sr = 8;
        float rb = Mathf.Min(w > 940 ? 46 : 38, (yar - (sr - 1) * 10) / sr);
        UI.Baslik(e, "Zemin rengi", x, y3, yar, 21);
        UI.RenkSec(e, c, Array.IndexOf(SancakUret.Boya, s.renkA), x + 4, y3 + 44, rb, 10, sr, i => { s.renkA = SancakUret.Boya[i]; Tazele(); });
        UI.Baslik(e, "Arma rengi", x + yar + 24, y3, yar, 21);
        UI.RenkSec(e, c, Array.IndexOf(SancakUret.Boya, s.renkB), x + yar + 28, y3 + 44, rb, 10, sr, i => { s.renkB = SancakUret.Boya[i]; Tazele(); });
        Sec();
    }

    static Image Kare(Transform e, float x, float y, float b, Action t)
    {
        var i = UI.Resim(UI.K(e, "secenek", x, y, b, b), "yuva", null, true, true);
        UI.Tikla(i, t);
        return i;
    }

    static Image Ic(Image k, string sp)
    {
        var i = UI.Resim(UI.Dolu(k.transform, "ic", 7, 7, 7, 7), sp);
        i.preserveAspect = true;
        return i;
    }

    void Sec()
    {
        for (int i = 0; i < desenK.Length; i++)
        {
            // desen ornekleri secili renklerle, armasiz gosterilir
            desenI[i].sprite = SancakUret.DesenOrnek(i, s.renkA, s.renkB);
            Cerceve(desenK[i], i == s.desen);
        }
        for (int i = 0; i < armaK.Length; i++) Cerceve(armaK[i], i == s.arma);
    }

    static void Cerceve(Image k, bool v)
    {
        var c = k.transform.Find("secili");
        if (!c)
        {
            if (!v) return;
            c = UI.Dolu(k.transform, "secili", -2, -2, -2, -2);
            UI.Resim((RectTransform)c, "secim", null, true).fillCenter = false;
        }
        c.gameObject.SetActive(v);
    }

    void Tazele() { Sec(); degisti(); }
}
