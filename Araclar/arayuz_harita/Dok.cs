using System;
using System.IO;
using UnityEngine;

/// <summary>DunyaUret'in cografyasini parsomen harita cizimi (arayuz_harita.py) icin ham dosyalara doker.</summary>
public static class Dok
{
    public static int Main(string[] a)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.CultureInfo.CurrentCulture = inv;
        var d = DunyaUret.I;
        const int W = 1000, H = 760;
        using (var o = new BinaryWriter(File.Create(Path.Combine(a[0], "harita.bin"))))
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + .5f, py = y + .5f;
                    o.Write(d.Yukseklik(px, py));
                    o.Write(DunyaUret.Kara(px, py));
                    o.Write(DunyaUret.Kuzey(px, py));
                    o.Write(DunyaUret.Bozkirlik(px, py));
                    o.Write(DunyaUret.Orman(px, py));
                }
        using (var o = new StreamWriter(Path.Combine(a[0], "harita.txt"), false, new System.Text.UTF8Encoding(false)))
        {
            foreach (var r in d.nehirler) { o.Write("nehir"); foreach (var p in r) o.Write(" " + p.x.ToString("F1") + "," + p.y.ToString("F1")); o.WriteLine(); }
            foreach (var r in d.yollar) { o.Write("yol"); foreach (var p in r) o.Write(" " + p.x.ToString("F1") + "," + p.y.ToString("F1")); o.WriteLine(); }
            foreach (var y in DunyaUret.Yerler) o.WriteLine("yer " + (int)y.tur + " " + y.devlet + " " + y.p.x.ToString("F1") + " " + y.p.y.ToString("F1") + " " + y.ad);
            foreach (var k in DunyaUret.Kamplar) o.WriteLine("kamp " + k.p.x.ToString("F1") + " " + k.p.y.ToString("F1") + " " + k.ad);
        }
        return 0;
    }
}
