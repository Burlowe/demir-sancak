using UnityEngine;

/// <summary>Kar Topu Savasi modunun kurulusu: silahsiz, zirhsiz iki takim, ellerinde yalniz kar topu.</summary>
public partial class Savas
{
    static readonly Sinif[] KarKilik = { Sinif.HafifPiyade, Sinif.Okcu, Sinif.HafifPiyade, Sinif.Mizrakli };

    void KarTopuKur()
    {
        for (int t = 0; t < 2; t++)
        {
            var o = ordular[t];
            Vector3 ile = -o.usYon;
            // takimlar koyun/ovanin ortasina yakin baslar
            o.us = harita.merkez + o.usYon * 24;
            if (SavasZemin.Zemin(o.us + Vector3.up * 60, 120, out var z)) o.us = z;
            float yon = Birlik.Aci(ile);
            var bl = new Birlik { ordu = o, sinif = Sinif.HafifPiyade, ad = "Kar topçular", emir = Emir.Hucum, serbest = true, duzen = Duzen.Genis };
            bl.capa = bl.hedef = o.us;
            bl.yon = bl.hedefYon = yon;
            o.birlikler.Add(bl);
            int n = Mathf.Clamp(ayar.karTopuSayi, 1, 50) - (t == 0 ? 1 : 0);
            var yuvalar = Birlik.Yuvalar(n, Duzen.Genis, 2.6f, false);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = o.us + Quaternion.Euler(0, yon, 0) * new Vector3(yuvalar[i].x, 0, yuvalar[i].y);
                Ekle(KarBirimi(o.kr, i), t, p, yon, bl);
            }
            bl.bas = bl.Sayi;
            if (t == 0) KarOyuncusu(o, yon, ile);
        }
    }

    void KarOyuncusu(Ordu o, float yon, Vector3 ile)
    {
        var d = ayar.donanim.Kopya();
        d.binek = "yok";
        d.silahlar = new[] { "kar_topu", "", "", "" };
        d.kalite = null;
        var b = Kopya(Tanimlar.Birim(o.kr, Sinif.Komutan));
        b.ad = "Sen";
        b.can = 130;
        oyuncu = Ekle(b, 0, o.us + ile * 3, yon, null, d);
        o.komutan = oyuncu;
    }

    static BirimT KarBirimi(int kr, int i)
    {
        var a = Tanimlar.Birim(kr, KarKilik[i % KarKilik.Length]);
        var b = Kopya(a);
        b.sinif = Sinif.HafifPiyade;
        b.silah = new[] { new[] { "kar_topu" } };
        b.binek = null;
        b.ek = null;
        b.can = 100;
        b.hiz = 1.04f;
        b.beceri = .4f + (i * 37 % 10) * .05f;
        return b;
    }
}
