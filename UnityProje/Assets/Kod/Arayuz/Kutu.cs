using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Kucuk karar pencereleri: onay, bilgi, sayi ve metin sorma. Hepsi en ustteki ortak tuvalde acilir.</summary>
public static class Kutu
{
    static readonly List<(Pencere p, Action vazgec)> yigin = new List<(Pencere, Action)>();
    static Canvas tuval;

    /// <summary>Acik bir karar penceresi var mi (arkadaki ekran kisayollari dinlemesin).</summary>
    public static bool Acik { get { Ayikla(); return yigin.Count > 0; } }

    static void Ayikla() { for (int i = yigin.Count - 1; i >= 0; i--) if (!yigin[i].p.kok) yigin.RemoveAt(i); }

    static Transform Kok()
    {
        if (!tuval) tuval = UI.Tuval("KutuTuval", 200);
        return tuval.transform;
    }

    static Pencere Ac(string baslik, float w, float h, Action vazgec, bool kapatilir = true)
    {
        Pencere p = null;
        Action v = () => { Kapat(p); vazgec?.Invoke(); };
        p = Pencere.Ac(Kok(), baslik, w, h, kapatilir ? v : null, .55f, false);
        yigin.Add((p, kapatilir ? v : null));
        return p;
    }

    static void Kapat(Pencere p)
    {
        yigin.RemoveAll(x => x.p == p);
        p.Kapat();
    }

    /// <summary>Esc: en ustteki pencereyi kapatir. Kapatacak bir sey varsa true.</summary>
    public static bool Geri()
    {
        Ayikla();
        if (yigin.Count == 0) return false;
        yigin[yigin.Count - 1].vazgec?.Invoke();
        return true;
    }

    public static void HepsiniKapat() { Ayikla(); foreach (var x in yigin.ToArray()) Kapat(x.p); }

    static float MetinBoy(string m, float w, float yb) => Mathf.Clamp(Mathf.Ceil(m.Length * yb * .46f / w + 1 + m.Split('\n').Length * .4f) * yb * 1.35f, 60, 420);

    /// <summary>Karar penceresi. ucuncu verilirse ortaya ikinci bir secenek gelir (kaydetmeden cik gibi).</summary>
    public static void Onay(string baslik, string metin, string evet, Action is_, string hayir = "Vazgeç", bool tehlike = false, Action vazgec = null, string ucuncu = null, Action ucuncuIs = null)
    {
        float w = ucuncu == null ? 640 : 860, mh = MetinBoy(metin, w - 100, 22);
        var p = Ac(baslik, w, mh + 222, vazgec);
        UI.Y(p.ic, metin, 22, 10, 14, p.W - 20, mh, TextAlignmentOptions.Center, UI.Krem);
        UI.D(p.ic, hayir, 10, p.H - 62, 250, 56, () => { Kapat(p); vazgec?.Invoke(); });
        UI.D(p.ic, evet, p.W - 270, p.H - 62, 260, 56, () => { Kapat(p); is_?.Invoke(); }, DTur.Ana);
        if (ucuncu != null) UI.D(p.ic, ucuncu, p.W / 2 - 125, p.H - 62, 250, 56, () => { Kapat(p); ucuncuIs?.Invoke(); });
    }

    public static void Bilgi(string baslik, string metin, Action son = null, string dugme = "Tamam")
    {
        float w = 640, mh = MetinBoy(metin, w - 100, 22);
        var p = Ac(baslik, w, mh + 222, son);
        UI.Y(p.ic, metin, 22, 10, 14, p.W - 20, mh, TextAlignmentOptions.Center, UI.Krem);
        UI.D(p.ic, dugme, p.W / 2 - 130, p.H - 62, 260, 56, () => { Kapat(p); son?.Invoke(); }, DTur.Ana);
    }

    /// <summary>Sayi sorar; ozet(deger) altta canli yazilir (tutar gibi).</summary>
    public static void SayiSor(string baslik, string metin, int enAz, int enCok, int d, Func<int, string> ozet, string evet, Action<int> is_)
    {
        var p = Ac(baslik, 640, 392, null);
        UI.Y(p.ic, metin, 22, 10, 6, p.W - 20, 60, TextAlignmentOptions.Center, UI.Krem);
        var oz = UI.Y(p.ic, "", 22, 10, 162, p.W - 20, 32, TextAlignmentOptions.Center, UI.Altin, true);
        UnityEngine.UI.Slider s = null;
        var a = UI.Adimlayici(p.ic, 110, 74, p.W - 220, 46, enAz, enCok, d, v => { oz.text = ozet(v); if (s) s.SetValueWithoutNotify(v); });
        s = UI.Surgu(p.ic, 110, 126, p.W - 220, enAz, Mathf.Max(enAz + 1, enCok), d, v => a.Koy(Mathf.RoundToInt(v)), true);
        s.interactable = enCok > enAz;
        oz.text = ozet(a.deger);
        UI.D(p.ic, "Vazgeç", 10, p.H - 62, 250, 56, () => Kapat(p));
        UI.D(p.ic, evet, p.W - 270, p.H - 62, 260, 56, () => { Kapat(p); is_(a.deger); }, DTur.Ana);
    }

    public static void MetinSor(string baslik, string metin, string d, int sinir, string evet, Action<string> is_)
    {
        var p = Ac(baslik, 640, 340, null);
        UI.Y(p.ic, metin, 22, 10, 6, p.W - 20, 56, TextAlignmentOptions.Center, UI.Krem);
        string v = d;
        UI.MetinKutusu(p.ic, 60, 76, p.W - 120, 54, d, "", sinir, x => v = x);
        UI.D(p.ic, "Vazgeç", 10, p.H - 62, 250, 56, () => Kapat(p));
        UI.D(p.ic, evet, p.W - 270, p.H - 62, 260, 56, () =>
        {
            if (string.IsNullOrWhiteSpace(v)) return;
            Kapat(p);
            is_(v.Trim());
        }, DTur.Ana);
    }
}
