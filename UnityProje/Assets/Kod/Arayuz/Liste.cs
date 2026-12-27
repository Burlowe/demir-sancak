using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Kaydirmali liste: yalniz gorunen satirlar yaratilir ve yeniden kullanilir. Kaydirma yeri yenilemede korunur.</summary>
public class Liste : MonoBehaviour
{
    public interface ISatir { RectTransform R { get; } }

    ScrollRect sr;
    RectTransform ic, pencere;
    Func<Transform, float, float, ISatir> yarat;
    Action<ISatir, int> doldur;
    readonly List<ISatir> satir = new List<ISatir>();
    readonly List<int> sira = new List<int>();
    float boy, ara, en;
    int sutun = 1, sayi;
    TMPro.TextMeshProUGUI bos;

    public int Sayi => sayi;

    /// <summary>satirBoy: satir yuksekligi, sutun: yan yana kart sayisi. yarat(ebeveyn, en, boy) bos satir kurar; doldur(satir, sira) icerigini yazar.</summary>
    public static Liste Kur(Transform e, float x, float y, float w, float h, float satirBoy, Func<Transform, float, float, ISatir> yarat, Action<ISatir, int> doldur, int sutun = 1, float ara = 6)
    {
        var r = UI.K(e, "liste", x, y, w, h);
        UI.Resim(r, null, new Color(0, 0, 0, 0), false, true);
        var l = r.gameObject.AddComponent<Liste>();
        l.boy = satirBoy;
        l.ara = ara;
        l.sutun = sutun;
        l.yarat = yarat;
        l.doldur = doldur;
        l.pencere = UI.Dolu(r, "pencere", 0, 0, 22, 0);
        l.pencere.gameObject.AddComponent<RectMask2D>();
        l.ic = UI.R(l.pencere, "ic", new Vector2(0, 1), Vector2.zero, new Vector2(w - 22, 10));
        l.en = (w - 22 - ara * (sutun - 1)) / sutun;
        var ray = UI.R(r, "ray", new Vector2(1, .5f), Vector2.zero, new Vector2(12, h));
        UI.Resim(ray, "oyuk", null, true, true);
        var kol = UI.Dolu(ray, "kol", 1, 1, 1, 1);
        var ki = UI.Resim(kol, "kart_uzer", null, true, true);
        ki.pixelsPerUnitMultiplier = 6;
        var sb = ray.gameObject.AddComponent<Scrollbar>();
        sb.handleRect = kol;
        sb.targetGraphic = ki;
        sb.direction = Scrollbar.Direction.BottomToTop;
        sb.navigation = new Navigation { mode = Navigation.Mode.None };
        var s = l.sr = r.gameObject.AddComponent<ScrollRect>();
        s.viewport = l.pencere;
        s.content = l.ic;
        s.horizontal = false;
        s.movementType = ScrollRect.MovementType.Clamped;
        s.scrollSensitivity = satirBoy * .8f;
        s.inertia = false;
        s.verticalScrollbar = sb;
        s.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        s.onValueChanged.AddListener(_ => l.Guncelle(false));
        l.bos = UI.Y(r, "", 21, 20, 20, w - 60, 90, TMPro.TextAlignmentOptions.Top, UI.Soluk);
        return l;
    }

    /// <summary>Oge sayisini koyar ve gorunen satirlari yeniden doldurur.</summary>
    public void Goster(int n, string bosMetin = "")
    {
        sayi = n;
        bos.text = n == 0 ? bosMetin : "";
        int satirSay = (n + sutun - 1) / sutun;
        float h = Mathf.Max(0, satirSay * (boy + ara) - ara), gor = pencere.rect.height;
        ic.sizeDelta = new Vector2(ic.sizeDelta.x, h);
        var p = ic.anchoredPosition;
        p.y = Mathf.Clamp(p.y, 0, Mathf.Max(0, h - gor));
        ic.anchoredPosition = p;
        Guncelle(true);
    }

    public void Basa() { ic.anchoredPosition = Vector2.zero; Guncelle(true); }

    /// <summary>Verilen ogeyi gorunur alana getirir.</summary>
    public void Odakla(int i)
    {
        float y = i / sutun * (boy + ara), gor = pencere.rect.height;
        var p = ic.anchoredPosition;
        if (y < p.y) p.y = y;
        else if (y + boy > p.y + gor) p.y = y + boy - gor;
        ic.anchoredPosition = p;
        Guncelle(true);
    }

    void Guncelle(bool hepsi)
    {
        float gor = pencere.rect.height;
        int ilk = Mathf.Max(0, Mathf.FloorToInt(ic.anchoredPosition.y / (boy + ara))) * sutun;
        int gerek = Mathf.Min(sayi, (Mathf.CeilToInt(gor / (boy + ara)) + 1) * sutun);
        while (satir.Count < gerek)
        {
            var y = yarat(ic, en, boy);
            satir.Add(y);
            sira.Add(-1);
        }
        for (int k = 0; k < satir.Count; k++)
        {
            // satir k, ilk'ten baslayarak donusumlu oge tasir
            int n = satir.Count;
            int i = ilk + ((k - ilk) % n + n) % n;
            bool var_ = i < sayi;
            var g = satir[k].R.gameObject;
            if (g.activeSelf != var_) g.SetActive(var_);
            if (!var_) { sira[k] = -1; continue; }
            if (sira[k] == i && !hepsi) continue;
            sira[k] = i;
            satir[k].R.anchoredPosition = new Vector2(i % sutun * (en + ara), -(i / sutun) * (boy + ara));
            doldur(satir[k], i);
        }
    }
}
