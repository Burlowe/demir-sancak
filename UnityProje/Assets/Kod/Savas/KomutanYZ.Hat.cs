using System.Collections.Generic;
using UnityEngine;

/// <summary>Savas hatti: agir piyade ortada, mizraklar suvari tehlikesi olan yanda, okcular arkada, atlilar kanatlarda.</summary>
public partial class KomutanYZ
{
    /// <summary>Egik hatta guclu kanadin tarafi (+1 sag, -1 sol).</summary>
    int gucluKanat = 1;

    readonly List<Birlik> hatta = new List<Birlik>();

    /// <summary>
    /// Piyade birlikleri aralarinda bosluk birakmadan yan yana dizilir; bosluklu hatta dusman birlikleri tek tek ezer.
    /// </summary>
    void Hat(Vector3 c, Vector3 y, Duzen agirDuzen)
    {
        Vector3 yan = Vector3.Cross(Vector3.up, y);
        float aci = Birlik.Aci(y);
        int suvariYan = SuvariYani(c, yan);
        float yari = PiyadeHatti(c, y, yan, aci, suvariYan, agirDuzen) * .5f;
        int ok = 0;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0) continue;
            switch (b.sinif)
            {
                case Sinif.Okcu:
                    Ver(b, Emir.Ilerle, c - y * (plan == Plan.OkDuellosu ? -7 : 8 + ok * 5) + yan * (ok * 5), aci, Duzen.Genis);
                    ok++;
                    break;
                case Sinif.Suvari:
                    Ver(b, Emir.Ilerle, c + yan * (Kanat(b) * (yari + 16)) - y * 9, aci, Duzen.Saf);
                    break;
                case Sinif.AtliOkcu:
                    if (b.emir != Emir.Hucum) Ver(b, Emir.Ilerle, c + yan * (Kanat(b) * (yari + 22)) + y * 6, aci, Duzen.Genis);
                    break;
            }
        }
    }

    /// <summary>Hattin toplam genisligini dondurur.</summary>
    float PiyadeHatti(Vector3 c, Vector3 y, Vector3 yan, float aci, int suvariYan, Duzen agirDuzen)
    {
        const float bosluk = 1.6f;
        hatta.Clear();
        float top = -bosluk;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.bozgun || b.atliBirlik || b.OkcuMu) continue;
            int k = 0;
            while (k < hatta.Count && HatSirasi(hatta[k], suvariYan) <= HatSirasi(b, suvariYan)) k++;
            hatta.Insert(k, b);
            top += b.Genislik + bosluk;
        }
        float x = -top * .5f;
        for (int i = 0; i < hatta.Count; i++)
        {
            var b = hatta[i];
            float g = b.Genislik;
            Vector3 p = c + yan * (x + g * .5f);
            if (doktrin == Doktrin.EgikHat) p += Egim(p - c, y, yan);
            Ver(b, Emir.Ilerle, p, aci, b.sinif == Sinif.AgirPiyade || agirDuzen == Duzen.Kalkan && b.KalkanliMi ? agirDuzen : Duzen.Saf);
            x += g + bosluk;
        }
        return Mathf.Max(4, top);
    }

    /// <summary>Soldan saga sira: hafif piyade kanatlarda, agir piyade ortada, mizraklar suvari tehlikesi olan yanda.</summary>
    float HatSirasi(Birlik b, int suvariYan)
    {
        switch (b.sinif)
        {
            case Sinif.AgirPiyade: return 0;
            case Sinif.Mizrakli: return suvariYan * 3;
            case Sinif.HafifPiyade: return kanat.ContainsKey(b) ? Kanat(b) * 2 : -suvariYan * 2;
            default: return .5f;
        }
    }

    /// <summary>Guclu kanattan uzaklastikca geride kalma payi.</summary>
    Vector3 Egim(Vector3 yer, Vector3 y, Vector3 yan)
    {
        float x = Vector3.Dot(yer, yan) * gucluKanat;
        return -y * Mathf.Clamp(14 - x * .7f, 0, 28);
    }

    int SuvariYani(Vector3 c, Vector3 yan)
    {
        var s = D.Bul(Sinif.Suvari) ?? D.Bul(Sinif.AtliOkcu);
        return s != null && Vector3.Dot(s.Ort() - c, yan) < 0 ? -1 : 1;
    }
}
