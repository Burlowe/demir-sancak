using UnityEngine;
using UnityEngine.AI;

/// <summary>Savas doktrinleri: her ordu arazisine, sayisina, birliklerine ve kulturune gore farkli dovusur.</summary>
public enum Doktrin
{
    /// <summary>Yuksek mevzide bekle, yorulani karsi hucumla kir.</summary>
    TepeSavunmasi,
    /// <summary>Piyade onden tutar, suvari yandan ve arkadan vurur.</summary>
    OrsCekic,
    /// <summary>Boran: kisa temastan sonra kacar gibi yap, kovalayani cembere al.</summary>
    SahteRicat,
    /// <summary>Skarnvik: kalkan duvariyla yuru, son adimda yuklen.</summary>
    KalkanDuvari,
    OkDuellosu,
    /// <summary>Guclu kanat ileride, zayif kanat geride.</summary>
    EgikHat,
    Topyekun,
    KampSavunmasi,
    Yagma
}

public partial class KomutanYZ
{
    static readonly string[] Soz = {
        "Düşman yüksek araziyi tutuyor.", "Düşman piyadesi önde, atlıları iki yanda.", "Düşman hafif birliklerini öne aldı; acele etmiyor.",
        "Düşman kalkan duvarı örüyor.", "Düşman okçularını topluyor.", "Düşman bir kanadını ağırlaştırdı, ötekini geride tutuyor.",
        "Düşman savaş düzeni alıyor.", "Haydutlar kampta toparlanıyor.", "Yağmacılar köye doğru yayılıyor!" };

    string DoktrinSozu() => Soz[(int)doktrin];

    /// <summary>Test bayragi -doktrin N ile sabitlenebilir.</summary>
    void DoktrinSec()
    {
        mevzi = MevziBul(out float yukselti);
        var tur = Savas.I.ozetTur;
        if (o.takim == 1 && tur == SavasTur.KampBaskini)
        {
            doktrin = Doktrin.KampSavunmasi;
            mevzi = Savas.I.hedef.Merkez;
            return;
        }
        if (o.takim == 1 && tur == SavasTur.KoySavunma)
        {
            doktrin = Doktrin.Yagma;
            return;
        }
        if (OtoTest.P("doktrin" + o.takim, out var ds))
        {
            doktrin = (Doktrin)int.Parse(ds);
            return;
        }
        float agir = Pay(o, Sinif.AgirPiyade);
        float at = Pay(o, Sinif.Suvari);
        float karsiMizrak = Pay(D, Sinif.Mizrakli);
        var ks = KomutanKisiligi();
        var p = new float[7];
        p[(int)Doktrin.TepeSavunmasi] = yukselti * 5 + (oran < .85f ? 18 : 0) + (okBiz > okOnlar ? 8 : 0) + (o.kr == 0 ? 9 : 0) + (ks == Kisilik.Savunmaci ? 12 : 0);
        p[(int)Doktrin.OrsCekic] = (at > .12f ? 8 + at * 90 : -20) + agir * 25 - karsiMizrak * 25;
        p[(int)Doktrin.SahteRicat] = (o.kr == 1 ? 22 : -40) + okBiz * 45;
        p[(int)Doktrin.KalkanDuvari] = (o.kr == 2 ? 22 : 0) + (agir > .15f ? agir * 50 : -30) + (okOnlar > .2f ? 9 : 0);
        p[(int)Doktrin.OkDuellosu] = okBiz > .18f ? 6 + (okBiz - okOnlar) * 120 : -30;
        p[(int)Doktrin.EgikHat] = o.birlikler.Count >= 4 ? 10 + agir * 25 : -30;
        p[(int)Doktrin.Topyekun] = (oran > 1.4f ? 24 : 0) + (ks == Kisilik.Saldirgan ? 12 : 0) + (o.kr == 3 ? 15 : 0) + (okOnlar - okBiz > .12f ? 14 : 0);
        int en = 0;
        for (int i = 0; i < p.Length; i++)
        {
            p[i] += Random.value * 15;
            if (p[i] > p[en]) en = i;
        }
        doktrin = (Doktrin)en;
    }

    Kisilik KomutanKisiligi()
    {
        var g = MacAyar.I.sefer;
        var l = g?.taraf[o.takim].komutan;
        if (l != null) return l.kisilik;
        return o.kr == 0 ? Kisilik.Savunmaci : o.kr == 1 || o.kr == 3 ? Kisilik.Saldirgan : Kisilik.Dengeli;
    }

    /// <summary>Kendi tarafinda, dusmana gore yuksek ve onu yokusa zorlayan bir yer arar.</summary>
    Vector3 MevziBul(out float yukselti)
    {
        float en = -1e9f;
        Vector3 e = biz;
        yukselti = 0;
        for (int i = -3; i <= 3; i++)
        {
            for (int j = -2; j <= 4; j++)
            {
                Vector3 p = biz + sag * (i * 14) + ile * (j * 11);
                if (Savas.SinirDisi(p) || !SavasZemin.Zemin(p + Vector3.up * 60, 160, out var z)) continue;
                if (!SavasZemin.Zemin(z + ile * 22 + Vector3.up * 60, 160, out var on)) continue;
                if (!NavMesh.SamplePosition(z, out _, 2, NavMesh.AllAreas)) continue;
                float q = z.y + (z.y - on.y) * 1.3f - Mathf.Abs(i) * .55f - Mathf.Abs(j - 1) * .45f;
                if (q <= en) continue;
                en = q;
                e = z;
                yukselti = Mathf.Max(0, z.y - on.y) + Mathf.Max(0, z.y - onlar.y) * .5f;
            }
        }
        return e;
    }
}
