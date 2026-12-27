using TMPro;
using UnityEngine;

/// <summary>Savas arayuzu: birlik kartlarinin altindaki kucuk "Ordu komutları" hatirlatmasi. Tiklanmaz; tus degisince yeniden yazilir.</summary>
public partial class SavasArayuz
{
    const float KOMUT_EN = 268, KOMUT_PAY = 14, KOMUT_SATIR = 21.5f, KOMUT_YAZI = 16;

    RectTransform komutR;
    bool komutOkcu, komutAcik;
    int tusSurum;

    static string Ts(Tus t) => UI.B(TusAyar.Yazi(t), UI.Altin);

    bool OkcuVar()
    {
        var l = sv.ordular[0].birlikler;
        for (int i = 0; i < l.Count; i++) if ((l[i].sinif == Sinif.Okcu || l[i].sinif == Sinif.AtliOkcu) && l[i].Sayi > 0) return true;
        return false;
    }

    /// <summary>Paneli verilen yukseklikten baslayarak kurar; kapladigi boyu dondurur.</summary>
    float KomutKur(float ust)
    {
        if (komutR) Destroy(komutR.gameObject);
        komutR = null;
        komutOkcu = OkcuVar();
        komutAcik = KomutIpucu.Acik;
        if (!komutAcik || sv.ordular[0].birlikler.Count == 0) return 0;

        komutR = UI.R(birlikR, "ordukomut", SU, new Vector2(0, -ust), new Vector2(KOMUT_EN, 100));
        var z = UI.Resim(UI.Dolu(komutR, "zemin"), "ipucu", new Color(1, 1, 1, .90f), true);
        z.raycastTarget = false;
        float y = 8;
        UI.Y(komutR, "Ordu komutları", 17, KOMUT_PAY, y, KOMUT_EN - KOMUT_PAY * 2, 24, TextAlignmentOptions.Left, UI.Altin, true);
        y += 27;

        string sec = $"{Ts(Tus.Birlik1)}  {Ts(Tus.Birlik2)}  {Ts(Tus.Birlik3)}  {Ts(Tus.Birlik4)}  {Ts(Tus.Birlik5)}  birlik seç";
        y = Cift(y, sec, Ts(Tus.BirlikHepsi) + "  hepsi", .70f);
        y = Tek(y, $"{Ts(Tus.Yavas)} + birlik tuşu: ekle, çıkar");
        y = Cizgi(y);
        y = Cift(y, Ts(Tus.Takip) + "  Takip", Ts(Tus.Hucum) + "  Hücum");
        y = Cift(y, Ts(Tus.Koru) + "  Koru", Ts(Tus.Cekil) + "  Çekil");
        y = Tek(y, $"{Ts(Tus.Ilerle)}  İlerle: basılı tut, nişanla, bırak");
        if (komutOkcu) y = Tek(y, Ts(Tus.Ates) + "  Ateş serbest / kes");
        y = Cizgi(y);
        y = Cift(y, Ts(Tus.DuzenSaf) + "  Saf", Ts(Tus.DuzenKalkan) + "  Kalkan");
        y = Cift(y, Ts(Tus.DuzenKama) + "  Kama", Ts(Tus.DuzenGenis) + "  Geniş");
        y = Cizgi(y);
        y = Tek(y, Ts(Tus.Komuta) + "  basılı: komuta ekranı");
        y += 7;
        komutR.sizeDelta = new Vector2(KOMUT_EN, y);
        return y;
    }

    float Cizgi(float y)
    {
        UI.Resim(UI.K(komutR, "cizgi", KOMUT_PAY, y + 3, KOMUT_EN - KOMUT_PAY * 2, 1.2f), null, new Color(.72f, .56f, .30f, .38f));
        return y + 8;
    }

    /// <summary>Tek satirlik bilgi; sigmazsa (uzun tus adi) alt satira kayar.</summary>
    float Tek(float y, string m)
    {
        float w = KOMUT_EN - KOMUT_PAY * 2;
        var t = UI.Y(komutR, m, KOMUT_YAZI, KOMUT_PAY, y, w, KOMUT_SATIR, TextAlignmentOptions.TopLeft, UI.Krem);
        t.enableAutoSizing = false;
        t.fontSize = KOMUT_YAZI;
        t.textWrappingMode = TextWrappingModes.Normal;
        float h = Mathf.Max(KOMUT_SATIR, t.GetPreferredValues(m, w, 0).y + 2);
        t.rectTransform.sizeDelta = new Vector2(w, h);
        return y + h;
    }

    /// <summary>Yan yana iki bilgi; biri sigmazsa alt alta yazilir.</summary>
    float Cift(float y, string a, string b, float oran = .5f)
    {
        float w = KOMUT_EN - KOMUT_PAY * 2, wa = w * oran;
        var t = UI.Y(komutR, a, KOMUT_YAZI, KOMUT_PAY, y, wa, KOMUT_SATIR, TextAlignmentOptions.TopLeft, UI.Krem);
        var u = UI.Y(komutR, b, KOMUT_YAZI, KOMUT_PAY + wa, y, w - wa, KOMUT_SATIR, TextAlignmentOptions.TopLeft, UI.Krem);
        if (t.GetPreferredValues(a, 9999, 0).x <= wa - 6 && u.GetPreferredValues(b, 9999, 0).x <= w - wa)
        {
            t.enableAutoSizing = u.enableAutoSizing = false;
            t.fontSize = u.fontSize = KOMUT_YAZI;
            return y + KOMUT_SATIR;
        }
        Destroy(t.gameObject);
        Destroy(u.gameObject);
        t.gameObject.SetActive(false);
        u.gameObject.SetActive(false);
        return Tek(Tek(y, a), b);
    }

    /// <summary>Komuta ekrani butun tuslari zaten gosterir; o acikken gizlenir.</summary>
    void KomutTazele()
    {
        if (!komutR) return;
        bool v = !k.komutaEkrani && !sonucAcik && sv.asama != Savas.Asama.Bitti;
        if (komutR.gameObject.activeSelf != v) komutR.gameObject.SetActive(v);
    }

    /// <summary>Tus atamasi degisti: uzerinde tus yazan her parca yenilenir.</summary>
    void TuslarDegisti()
    {
        tusSurum = TusAyar.Surum;
        silahS = null;
        naraY.text = TusAyar.Yazi(Tus.Nara);
        etkT.text = TusAyar.Yazi(Tus.Etkilesim);
        if (kurulumR)
        {
            Destroy(kurulumR.gameObject);
            kurulumR = null;
            KurulumKur();
        }
        if (!birlikR) return;
        EmirKur();
        BirlikKur();
    }
}
