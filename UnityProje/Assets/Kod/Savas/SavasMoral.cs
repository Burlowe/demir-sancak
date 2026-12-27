using System.Collections.Generic;
using UnityEngine;

/// <summary>Ani moral olaylari: yara, olum, ok yagmuru, ezilme, sancak ve komutan kaybi, bozgun bulasmasi, nara.</summary>
public static class SavasMoral
{
    static readonly List<Savasci> yk = new List<Savasci>(64);

    /// <summary>Ani olaylar saglam bir birligi tek basina bozamaz: moral, birligin hedefinin en cok bu kadar altina iner.</summary>
    const float SarsintiPayi = 24;
    /// <summary>Sancagin ya da komutanin dusmesi butun orduyu daha derinden sarsar.</summary>
    const float OrduPayi = 42;

    static void Ekle(Savasci s, float d, float pay = SarsintiPayi)
    {
        if (d < 0 && s.birlik != null) d = Mathf.Max(d, Mathf.Min(0, s.birlik.moralHedef - pay - s.moral));
        s.moral = Mathf.Clamp(s.moral + d, 0, 100);
    }

    public static void Yaralandi(Savasci s, float d, Vector3 yon)
    {
        float k = Vector3.Dot(s.Ileri, Geo.Duz(yon)) > .4f ? .26f : .15f;   // arkadan gelen darbe daha cok korkutur
        Ekle(s, -d * k);
    }

    public static void OkIsabet(Savasci s, bool kalkan)
    {
        Ekle(s, kalkan ? -.3f : -1.5f);
        if (s.birlik != null) s.birlik.sonOk = Time.time;
    }

    /// <summary>Suvari ezmesi: devrilenin cevresi de sarsilir.</summary>
    public static void Ezildi(Savasci s, float hiz)
    {
        Savas.I.izgara.Ara(s.Konum, 5, yk);
        float d = -.25f * hiz;
        for (int i = 0; i < yk.Count; i++)
        {
            if (yk[i].takim == s.takim) Ekle(yk[i], yk[i] == s ? d * 1.5f : d * .5f);
        }
    }

    public static void Dustu(Savasci s, Savasci vuran)
    {
        Savas.I.izgara.Ara(s.Konum, 9, yk);
        for (int i = 0; i < yk.Count; i++) Ekle(yk[i], yk[i].takim == s.takim ? -1.1f : .7f);
        if (!vuran) return;
        Ekle(vuran, 4);
        if (!vuran.oyuncu) return;
        // hukumdarin on safta dovusmesi yanindakileri coşturur
        Savas.I.izgara.Ara(vuran.Konum, 14, yk);
        for (int i = 0; i < yk.Count; i++)
        {
            if (yk[i].takim == vuran.takim) Ekle(yk[i], 1.6f);
        }
    }

    public static void YanBaskini(Birlik b, bool arka)
    {
        float d = arka ? -20 : -14;
        for (int i = 0; i < b.uye.Count; i++)
        {
            Ekle(b.uye[i], d);
            b.uye[i].denge = Mathf.Min(b.uye[i].denge, 70);
        }
    }

    public static void BirlikBozuldu(Birlik b)
    {
        Yay(b.ordu, b.merkez, 38, -4);
        Yay(b.ordu.dusman, b.merkez, 50, 3);
    }

    public static void SancakDustu(Ordu o)
    {
        Yay(o, o.us, 9999, -11);
        Yay(o.dusman, o.us, 9999, 6);
    }

    public static void KomutanDustu(Ordu o, bool oyuncu)
    {
        Yay(o, o.us, 9999, oyuncu ? -9 : -14);
        Yay(o.dusman, o.us, 9999, 7);
    }

    static void Yay(Ordu o, Vector3 p, float r, float d)
    {
        for (int i = 0; i < o.hepsi.Count; i++)
        {
            var s = o.hepsi[i];
            if (s.Canli && Geo.DuzKare(s.Konum, p) < r * r) Ekle(s, d, r > 999 ? OrduPayi : SarsintiPayi);
        }
    }

    /// <summary>Komutan narasi. Cosan dost sayisini dondurur.</summary>
    public static int Nara(Savasci k)
    {
        int n = 0;
        var l = Savas.I.hepsi;
        for (int i = 0; i < l.Count; i++)
        {
            var s = l[i];
            if (!s.Canli || s == k) continue;
            float d = Geo.DuzMesafe(s.Konum, k.Konum);
            if (s.takim == k.takim && d < 22)
            {
                s.naraEtki = 14;
                Ekle(s, 24);
                s.dayan = Mathf.Min(100, s.dayan + 15);
                n++;
                if (Random.value < .35f) s.Gosteri("nara");
            }
            else if (s.takim != k.takim && d < 16) Ekle(s, -8);
        }
        k.naraEtki = 14;
        return n;
    }
}
