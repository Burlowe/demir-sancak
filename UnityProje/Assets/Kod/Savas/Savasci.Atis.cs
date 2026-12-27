using UnityEngine;

/// <summary>Yay, arbalet ve firlatma silahlari: gerilme, nefes tutma, sapma, at ustunde atis acisi.</summary>
public partial class Savasci
{
    /// <summary>Nisan yonu (birim vektor). Oyuncuda nisangah, yapay zekada balistik cozum.</summary>
    public Vector3 atisYon;
    /// <summary>Nefesini tutuyor (sapma azalir, dayaniklilik gider).</summary>
    [System.NonSerialized] public bool nefesTutuyor;

    /// <summary>At ustunde yay sola rahat, saga kisitli doner (yay sol elde).</summary>
    public bool AtisAcisiUygun
    {
        get
        {
            if (!Atli) return true;
            float a = Mathf.DeltaAngle(sapma, g.sapma);
            return Sil.tip == SilahTip.Arbalet ? a > -120 && a < 105 : a > -155 && a < 108;
        }
    }

    // ---------------------------------------------------------------- yay
    void YayBasla()
    {
        if (!g.saldir || mermi[elde] <= 0 || !AtisAcisiUygun) return;
        if (!yuklu)
        {
            EylemKoy(Eylem.YayAl);
            Ust("yay_al", .1f);
            return;
        }
        EylemKoy(Eylem.YayGer);
        ger = 0;
        nisanTitreme = bitkin ? .5f : 0;
        Ust("yay_ger", .14f);
        if (uzaklik < 25) Ses.Cal("yay_ger", konum + Vector3.up * 1.4f, .45f);
    }

    void YayGerAdim(float dt)
    {
        var t = Sil;
        float hizi = (.8f + .3f * birim.beceri) * (birim.kr == 1 ? 1.18f : 1) * etki.okGerilme * (bitkin ? .75f : 1) / t.gerSure;
        // son ceyrek agir gelir
        ger = Mathf.Min(1, ger + dt * hizi * (ger < .75f ? 1.18f : .68f));
        NefesAdim(dt);
        if (yayR) yayR.SetBlendShapeWeight(0, ger * 100);
        if (g.tekme)
        {
            YayBosalt();
            Bitir(.2f);
            return;
        }
        if (g.saldir) return;
        if (!AtisAcisiUygun)
        {
            YayBosalt();
            Bitir(.2f);
            if (oyuncu) Savas.I.Bildir("Bu açıya yay çeviremezsin.", 2);
            return;
        }
        if (ger > .25f)
        {
            OkAt(ger);
            EylemKoy(Eylem.YayBirak);
            Ust("yay_birak", .03f);
            yuklu = false;
        }
        else Bitir(.2f);
        YayBosalt();
    }

    void YayBosalt()
    {
        ger = 0;
        if (yayR) yayR.SetBlendShapeWeight(0, 0);
    }

    /// <summary>Tam gerili beklemek kolu titretir; nefes tutmak titremeyi keser ama dayaniklilik harcar.</summary>
    void NefesAdim(float dt)
    {
        nefesTutuyor = g.nefes && dayan > 1 && !bitkin && ger > .5f;
        if (nefesTutuyor)
        {
            dayan = Mathf.Max(0, dayan - dt * 17);
            dayanBekle = .5f;
            nisanTitreme = Mathf.Max(0, nisanTitreme - dt * 2.5f);
            return;
        }
        float sinir = 2.4f + birim.beceri;
        if (et > sinir) nisanTitreme = Mathf.Min(1.5f, nisanTitreme + dt * .6f);
        else nisanTitreme = Mathf.Max(bitkin ? .5f : 0, nisanTitreme - dt);
    }

    void YayBirakAdim()
    {
        if (et <= .30f) return;
        if (mermi[elde] > 0)
        {
            EylemKoy(Eylem.YayAl);
            Ust("yay_al", .1f);
        }
        else Bitir(.2f);
    }

    void YayAlAdim()
    {
        if (et <= .62f / ((.85f + .25f * birim.beceri) * etki.okGerilme)) return;
        yuklu = true;
        EylemKoy(Eylem.Yok);
        if (!g.saldir) UstDurus(.2f);
    }

    // ---------------------------------------------------------------- arbalet
    void ArbaletBasla()
    {
        if (!yuklu && mermi[elde] > 0)
        {
            EylemKoy(Eylem.ArbKur);
            Ust("arb_kur", .15f);
            if (uzaklik < 25) Ses.Cal("arb_kur", konum + Vector3.up, .5f);
            return;
        }
        if (!yuklu || !(g.saldir || g.savun || g.nisan)) return;
        EylemKoy(Eylem.ArbNisan);
        Ust("arb_nisan", .12f);
    }

    void ArbNisanAdim(float dt)
    {
        nisanTitreme = Mathf.Max(0, nisanTitreme - dt * 1.5f);
        nefesTutuyor = g.nefes && dayan > 1 && !bitkin;
        if (nefesTutuyor)
        {
            dayan = Mathf.Max(0, dayan - dt * 14);
            dayanBekle = .5f;
        }
        if (et > .28f && g.saldir && arbBirak && AtisAcisiUygun)
        {
            OkAt(1);
            yuklu = false;
            if (yayR) yayR.SetBlendShapeWeight(0, 0);
            EylemKoy(Eylem.ArbAt);
            Ust("arb_at", .03f);
            return;
        }
        if (!g.saldir && !g.savun && !g.nisan && et > .5f) Bitir(.2f);
        if (!g.saldir) arbBirak = true;
    }

    void ArbKurAdim(float dt)
    {
        // kosan atin ustunde arbalet kurulmaz
        if (Atli && binek.hizi > 4) et -= dt;
        if (yayR) yayR.SetBlendShapeWeight(0, Mathf.Clamp01((et - .35f) / .6f) * 100);
        if (et <= 2.1f / ((.8f + .3f * birim.beceri) * etki.okGerilme)) return;
        yuklu = true;
        if (yayR) yayR.SetBlendShapeWeight(0, 100);
        Bitir(.2f);
    }

    // ---------------------------------------------------------------- cirit, balta, kar topu silahi
    void FirlatBasla()
    {
        if (g.savun)
        {
            SavunBasla();
            return;
        }
        if (!g.saldir || mermi[elde] <= 0) return;
        EylemKoy(Eylem.FirlatHazir);
        Ust("firlat_h", .12f);
    }

    void FirlatHazirAdim()
    {
        if (g.savun)
        {
            SavunBasla();
            return;
        }
        if (et <= Sil.gerSure * .9f || g.saldir) return;
        EylemKoy(Eylem.FirlatVur);
        Ust("firlat_v", .04f);
        vurduCevre = false;
    }

    void FirlatVurAdim()
    {
        if (et > .13f && !vurduCevre)
        {
            vurduCevre = true;
            OkAt(1);
            if (silahObj) silahObj.SetActive(false);
        }
        if (et <= .75f) return;
        EylemKoy(Eylem.Yok);
        if (mermi[elde] <= 0 && !oyuncu && !Savas.I.KarTopuMu) SilahDegistir(IlkYakin());
        else if (mermi[elde] > 0 && silahObj) silahObj.SetActive(true);
        UstDurus();
    }

    // ---------------------------------------------------------------- birakis
    void OkAt(float guc)
    {
        var t = Sil;
        mermi[elde]--;
        atis++;
        Vector3 y = atisYon.sqrMagnitude > .1f ? atisYon.normalized : Quaternion.Euler(g.egim, g.sapma, 0) * Vector3.forward;
        Vector3 p = t.tip == SilahTip.Firlat ? kEsyaR.position + y * .3f : kGogus.position + y * .75f + Vector3.up * .18f;
        Vector2 r = Random.insideUnitCircle * SacilmaDerece(guc);
        Vector3 yan = Vector3.Cross(Vector3.up, y).normalized;
        y = Quaternion.AngleAxis(r.x, Vector3.up) * Quaternion.AngleAxis(r.y, yan) * y;
        float v = t.mermiHiz * (t.tip == SilahTip.Yay ? Mathf.Lerp(.35f, 1, guc) : 1);
        Vector3 tasi = Atli ? binek.HizVek * .8f : hiz * .5f;
        float d = t.saplama * Mathf.Lerp(.3f, 1, guc) * etki.okHasar * (naraEtki > 0 ? 1.05f : 1);
        Mermiler.At(this, t, p, y * v + tasi, d);
        if (uzaklik < 70) Ses.Cal(t.tip == SilahTip.Yay ? "yay" : t.tip == SilahTip.Arbalet ? "arbalet" : "firlat", p, .8f, Random.Range(.94f, 1.06f));
        if (oyuncu)
        {
            KameraTakip.Sars(t.tip == SilahTip.Arbalet ? .35f : .12f);
            KameraTakip.Tekme(-y, t.tip == SilahTip.Arbalet ? .8f : .25f);
        }
        dayan = Mathf.Max(0, dayan - 3);
    }

    /// <summary>Merminin nisandan sapabilecegi en buyuk aci (derece). Nisangah da bunu gosterir.</summary>
    public float SacilmaDerece(float guc)
    {
        var t = Sil;
        float b = t.tip == SilahTip.Yay ? .28f : t.tip == SilahTip.Arbalet ? .18f : .7f;
        b += (1 - guc) * 1.8f + nisanTitreme * .7f;
        if (Atli) b += binek.hizi * .085f * (birim.kr == 1 ? .75f : 1);
        else b += Mathf.Sqrt(hiz.x * hiz.x + hiz.z * hiz.z) * .30f;
        if (!yerde) b += 1.5f;
        if (nefesTutuyor) b *= .42f;
        b *= etki.okSapma * Savas.HavaSapma;
        if (!oyuncu) b += YZSapma();
        return b;
    }

    /// <summary>Yapay zeka okcusunun el hatasi; oyuncuya karsi ilk atislar daha sapkindir.</summary>
    float YZSapma()
    {
        float b = (1.05f - birim.beceri) * 1.25f * Savas.YZHata(takim);
        if (yz != null) b += yz.IlkAtisHatasi;
        if (Sil.id == "kar_topu") b += 1.6f;
        return b;
    }
}
