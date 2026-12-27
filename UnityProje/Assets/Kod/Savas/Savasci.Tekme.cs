using UnityEngine;

/// <summary>Silahsiz itisler: tekme ve kalkan darbesi. Savunmada bekleyen rakibi acar.</summary>
public partial class Savasci
{
    void TekmeBasla()
    {
        EylemKoy(Eylem.Tekme);
        vurulan.Clear();
        Harca(12);
        Taban("tekme", .08f);
        an.Play(H("tekme"), 0, 0);
    }

    void TekmeAdim()
    {
        if (et > .2f && et < .40f) TekmeVur();
        if (et > .74f) TabanaDon(.15f);
    }

    void TekmeVur()
    {
        Savas.I.izgara.Ara(konum, 1.7f, aday);
        for (int i = 0; i < aday.Count; i++)
        {
            var h = aday[i];
            if (!ItilebilirMi(h, 1.45f, 48)) continue;
            vurulan.Add(h);
            var d = Geo.Duz(h.konum - konum).normalized;
            if (h.eylem == Eylem.Savun || h.bitkin) h.Sendele(d * 3.6f);
            else
            {
                h.itme += d * .35f;
                if (!h.DengeDus(30, d, this)) h.Sarsil(.4f);
            }
            h.HasarAl(6, this, Bolge.Govde, h.kGogus.position, d, HasarTur.Ezici, 0);
            Ses.Cal("tekme", h.konum + Vector3.up, .8f);
            Efekt.Toz(h.konum + Vector3.up * .9f, 2, .4f);
            if (oyuncu) Savas.I.OyuncuVurdu(6, false);
        }
        EsyaIt();
    }

    bool ItilebilirMi(Savasci h, float uzak, float aci)
    {
        if (h.takim == takim || !h.Canli || vurulan.Contains(h) || h.Atli || h.eylem == Eylem.Yerde) return false;
        var d = Geo.Duz(h.konum - konum);
        return d.sqrMagnitude < uzak * uzak && Vector3.Angle(ileri, d) < aci && Mathf.Abs(h.konum.y - konum.y) < 1.2f;
    }

    /// <summary>Yerdeki fici, sandik gibi esyalari bir kez iter.</summary>
    void EsyaIt()
    {
        if (vurulan.Contains(this)) return;
        vurulan.Add(this);
        if (uzaklik < 40) Savas.I.EsyaIt(konum + ileri * .9f + Vector3.up * .6f, ileri * 5, 1.1f);
    }

    // ---------------------------------------------------------------- kalkan darbesi
    void KalkanVurBasla()
    {
        EylemKoy(Eylem.KalkanVur);
        vurulan.Clear();
        Harca(14);
        UstH(savunKlip[5 * 4 + (int)Yon.Dur], .05f);
        hiz += ileri * 2.2f;
        if (uzaklik < 30) Ses.Cal("efor", kBas.position, .5f, SesTon);
    }

    void KalkanVurAdim()
    {
        if (et > .10f && et < .28f) KalkanVurDeg();
        if (et > .58f) Bitir(.14f);
    }

    /// <summary>Az hasar, cok sarsinti: hazirlanan vurusu keser, durusu goturur.</summary>
    void KalkanVurDeg()
    {
        Savas.I.izgara.Ara(konum, 1.8f, aday);
        for (int i = 0; i < aday.Count; i++)
        {
            var h = aday[i];
            if (!ItilebilirMi(h, 1.5f, 42)) continue;
            vurulan.Add(h);
            var d = Geo.Duz(h.konum - konum).normalized;
            h.itme += d * .45f;
            if (!h.DengeDus(26, d, this) && !h.Mesgul) h.Sarsil(.55f);
            h.HasarAl(4, this, Bolge.Govde, h.kGogus.position, d, HasarTur.Ezici, 0);
            Ses.Cal("savun_kir", h.konum + Vector3.up * 1.2f, .8f, 1.15f);
            Efekt.Kivilcim(h.kGogus.position, -d, 4);
            if (oyuncu) Savas.I.OyuncuVurdu(4, false);
        }
        EsyaIt();
    }
}
