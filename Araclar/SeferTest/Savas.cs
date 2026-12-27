using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Otomatik savas dengesi: oranlara gore kazanma ve kayip tablosu, sinif ustunlukleri.</summary>
public static class SavasTest
{
    static OtoTaraf Yap(params (string t, int n)[] l) { var r = new OtoTaraf(); foreach (var (t, n) in l) r.askerler.Add(new AskerYigin(t, n)); return r; }
    static int Kayip(OtoTaraf t) { int n = 0; foreach (var k in t.kayip.Values) n += k.olen + k.yarali; return n; }
    static float Oran(OtoTaraf a, OtoTaraf b, Arazi ar, out float ka, out float kb, int n = 300)
    {
        var z = new Zar(77);
        int kz = 0;
        ka = kb = 0;
        for (int i = 0; i < n; i++) { if (OtoSavas.Coz(a, b, ar, z)) kz++; ka += Kayip(a); kb += Kayip(b); }
        ka /= n * (float)SeferMotoru.Say(a.askerler);
        kb /= n * (float)SeferMotoru.Say(b.askerler);
        return kz / (float)n;
    }
    static void Yaz(string ad, OtoTaraf a, OtoTaraf b, Arazi ar = Arazi.Ova) { float p = Oran(a, b, ar, out float ka, out float kb);
        Console.WriteLine($"{ad,-44} kazanma %{p * 100,3:0}  kayip %{ka * 100:0} / %{kb * 100:0}"); }

    public static int Calistir()
    {
        T.Sifirla();
        Yaz("esit 40 piyade", Yap(("a_piyade", 40)), Yap(("a_piyade", 40)));
        Yaz("50 - 40", Yap(("a_piyade", 50)), Yap(("a_piyade", 40)));
        Yaz("60 - 40", Yap(("a_piyade", 60)), Yap(("a_piyade", 40)));
        Yaz("80 - 40", Yap(("a_piyade", 80)), Yap(("a_piyade", 40)));
        Yaz("120 - 40", Yap(("a_piyade", 120)), Yap(("a_piyade", 40)));
        Yaz("40 usta - 60 acemi", Yap(("a_agir", 40)), Yap(("a_acemi", 60)));
        Yaz("30 mizrakli - 30 suvari", Yap(("a_karg", 30)), Yap(("a_suvari", 30)));
        Yaz("30 suvari - 30 okcu", Yap(("a_suvari", 30)), Yap(("a_arbalet", 30)));
        Yaz("30 okcu - 30 piyade", Yap(("b_kemankes", 30)), Yap(("a_agir", 30)));
        Yaz("30 piyade - 30 mizrakli", Yap(("a_agir", 30)), Yap(("a_karg", 30)));
        Yaz("suvari ormanda okcuya", Yap(("a_suvari", 30)), Yap(("a_arbalet", 30)), Arazi.Orman);
        var bas = Yap(("a_acemi", 7), ("a_piyade", 3), ("a_okcu", 2)); bas.kahraman = 4; bas.moral = 70;
        Yaz("baslangic 12 - 9 haydut", bas, Yap(("h_serseri", 7), ("h_haydut", 2)));
        Yaz("baslangic 12 - 14 haydut", bas, Yap(("h_serseri", 10), ("h_haydut", 4)));
        foreach (int n in new[] { 30, 40, 50, 60, 70 })
        {
            var a = Yap(("a_acemi", n * 2 / 10), ("a_piyade", n * 3 / 10), ("a_mizrak", n * 2 / 10), ("a_okcu", n * 2 / 10), ("a_agir", n / 10)); a.kahraman = 7; a.moral = 72;
                a.carpan = 1.08f;
            var k = Yap(("h_yamak", 6), ("h_haydut", 6), ("h_pusucu", 6), ("h_kazikli", 3), ("h_serseri", 14)); k.zirh = 1.4f; k.surda = true; k.kahraman = 3; k.carpan = 1.07f; k.moral = 68;
            Yaz($"{n} asker - Kargayuva", a, k);
        }
        T.Ok(Mathf.Abs(Oran(Yap(("a_piyade", 40)), Yap(("a_piyade", 40)), Arazi.Ova, out _, out _) - .5f) < .1f, "esit ordular %50");
        T.Ok(Oran(Yap(("a_piyade", 80)), Yap(("a_piyade", 40)), Arazi.Ova, out float k1, out _) > .97f && k1 < .25f, "iki kat asker ezer");
        T.Ok(Oran(Yap(("a_karg", 30)), Yap(("a_suvari", 30)), Arazi.Ova, out _, out _) > .45f, "mizrak daha pahali suvariyi durdurur");
        T.Ok(Oran(Yap(("a_suvari", 24)), Yap(("a_arbalet", 40)), Arazi.Ova, out _, out _) > .5f, "suvari okcuyu ezer");
        return T.Bitir("savas");
    }
}
