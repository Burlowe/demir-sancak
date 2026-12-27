using UnityEngine;

/// <summary>Eylem durum makinesi: hazirlik, vurus, zincir, aldatma, savunma, sarsilma, yay, arbalet, firlatma, kargi.</summary>
public partial class Savasci
{
    static readonly string[] onekAd = { "k1", "kk", "k2", "mz", "mk", "ks" };
    static readonly string[] yonAd = { "R", "L", "U", "T" };
    static readonly int[] hazirKlip = KlipDizi("_h", "_"), vurKlip = KlipDizi("_v", "_"), savunKlip = KlipDizi("", "_sav_");
    // hazirlik, etkin bas, etkin son, toplam (saniye): tek el, cift el, saplayan
    static readonly float[][] sure = { new[] { .34f, .05f, .31f, .64f }, new[] { .46f, .06f, .38f, .72f }, new[] { .38f, .05f, .27f, .60f } };

    /// <summary>Kusursuz savunma penceresi (saniye).</summary>
    public const float KusursuzSure = .22f;
    /// <summary>Ayni yone tam zamaninda baslatilan vurusun karsi kesme penceresi (saniye).</summary>
    public const float KarsiKesmeSure = .24f;

    float bekle2, sendeSure = .85f, savunSon = -9, dolum;
    bool arbBirak = true, saldirBirakti, iskaBakildi;

    static int[] KlipDizi(string son, string ara)
    {
        var r = new int[onekAd.Length * 4];
        for (int o = 0; o < onekAd.Length; o++)
        {
            for (int y = 0; y < 4; y++) r[o * 4 + y] = Animator.StringToHash(onekAd[o] + ara + yonAd[y] + son);
        }
        return r;
    }

    int OnekNo
    {
        get
        {
            switch (Sil.tip)
            {
                case SilahTip.CiftEl: return 2;
                case SilahTip.Mizrak: return 3;
                case SilahTip.Kargi: return Atli ? 4 : 3;
                default: return KalkanElde ? 1 : 0;
            }
        }
    }

    float[] Sureler => sure[Sil.tip == SilahTip.CiftEl ? 1 : Saplayan ? 2 : 0];

    void EylemAdim(float dt)
    {
        AtakHiziHesapla();
        SilahIstegiBak();
        if (g.karTopu && KarTopuBasla()) return;
        switch (eylem)
        {
            case Eylem.Yok: YokAdim(); break;
            case Eylem.Hazirla: HazirlaAdim(); break;
            case Eylem.Hazir: HazirAdim(dt); break;
            case Eylem.Vur: VurAdim(); break;
            case Eylem.Savun: SavunAdim(dt); break;
            case Eylem.Sars: if (et > bekle2) Bitir(.2f); break;
            case Eylem.Sendele: if (et > sendeSure) TabanaDon(.2f); break;
            case Eylem.Yerde: YerdeAdim(); break;
            case Eylem.Kalkis: if (et > 1.35f) TabanaDon(.2f); break;
            case Eylem.Tekme: TekmeAdim(); break;
            case Eylem.KalkanVur: KalkanVurAdim(); break;
            case Eylem.YayGer: YayGerAdim(dt); break;
            case Eylem.YayBirak: YayBirakAdim(); break;
            case Eylem.YayAl: YayAlAdim(); break;
            case Eylem.ArbNisan: ArbNisanAdim(dt); break;
            case Eylem.ArbAt: arbBirak = false; if (et > .30f) Bitir(.2f); break;
            case Eylem.ArbKur: ArbKurAdim(dt); break;
            case Eylem.FirlatHazir: FirlatHazirAdim(); break;
            case Eylem.FirlatVur: FirlatVurAdim(); break;
            case Eylem.KargiHucum: KargiAdim(); break;
            case Eylem.Gosteri: if (et > 1.45f || g.saldir || g.savun) Bitir(.2f); break;
            case Eylem.KarTopu: KarTopuAdim(); break;
            case Eylem.KarYap: KarYapAdim(); break;
            case Eylem.Bin: BinAdim(); break;
            case Eylem.In: InAdim(); break;
        }
    }

    void AtakHiziHesapla()
    {
        float k = Sil.hiz * (.90f + .16f * birim.beceri) * etki.yakinHiz;
        if (bitkin) k *= .80f;
        else if (dayan < 20) k *= .93f;
        if (karsiAtak > 0) k *= 1.28f;
        if (naraEtki > 0) k *= 1.10f;
        k *= 1 - Mathf.Clamp01((yuk - 14) / 60) * .22f;
        k *= 1 + akis * .04f;
        atkHiz = k;
    }

    void Bitir(float gec)
    {
        EylemKoy(Eylem.Yok);
        UstDurus(gec);
    }

    void TabanaDon(float gec)
    {
        EylemKoy(Eylem.Yok);
        Taban("Hareket", gec);
        UstDurus(gec);
    }

    // ---------------------------------------------------------------- bosta: istege gore eylem sec
    void YokAdim()
    {
        if (bekleSilah > 0) return;
        if (g.tekme && !Atli && dayan > 6)
        {
            TekmeBasla();
            return;
        }
        switch (Sil.tip)
        {
            case SilahTip.Yay: YayBasla(); return;
            case SilahTip.Arbalet: ArbaletBasla(); return;
            case SilahTip.Firlat: FirlatBasla(); return;
            case SilahTip.Kargi:
                if (Atli && binek.hizi > 6.5f && g.saldir)
                {
                    KargiBasla();
                    return;
                }
                break;
        }
        if (g.savun) SavunBasla();
        else if (g.saldir) SaldiriBasla(g.yon, false);
    }

    // ---------------------------------------------------------------- yakin dovus saldirisi
    void SaldiriBasla(Yon y, bool zincir)
    {
        if (Sil.saplama <= 0 && y == Yon.Dur) y = Yon.Ust;
        if (Sil.tip == SilahTip.Kargi && Atli && y != Yon.Dur) y = Yon.Ust;
        AkisIsle(y, zincir);
        AtakHiziHesapla();
        saldiriYon = y;
        saldiriNo++;
        EylemKoy(Eylem.Hazirla);
        hazirSure = Sureler[0] / atkHiz * (y == Yon.Ust ? 1.06f : 1);
        if (zincir) hazirSure *= akis > 0 ? kim.zincirK : .92f;
        an.SetFloat(pAtk, atkHiz * (Sureler[0] / atkHiz / hazirSure));
        UstH(hazirKlip[OnekNo * 4 + (int)y], .09f);
    }

    /// <summary>Farkli yonlerden pes pese vurus akis kazandirir; ayni yon ya da ara verme sifirlar.</summary>
    void AkisIsle(Yon y, bool zincir)
    {
        if (zincir && y != saldiriYon) akis = Mathf.Min(3, akis + 1);
        else akis = 0;
        akisT = 2.2f;
    }

    void HazirlaAdim()
    {
        if (g.savun)
        {
            Aldat();
            return;
        }
        if (et < hazirSure) return;
        EylemKoy(Eylem.Hazir);
        if (!g.saldir) Vurus();
    }

    void HazirAdim(float dt)
    {
        dayan = Mathf.Max(0, dayan - dt * 4);
        if (g.savun)
        {
            Aldat();
            return;
        }
        if (!g.saldir || et > 4) Vurus();
    }

    /// <summary>Saldiridan vazgecip savunmaya gecme: gec kalindikca pahali.</summary>
    void Aldat()
    {
        Harca(eylem == Eylem.Hazir ? 9 : et < .15f ? 2 : 6);
        akis = 0;
        SavunBasla();
    }

    void Vurus()
    {
        dolum = eylem == Eylem.Hazir ? Mathf.Clamp01(et / .6f) : 0;
        var s = Sureler;
        float k = saldiriYon == Yon.Dur || Saplayan ? .92f : 1;
        EylemKoy(Eylem.Vur);
        vurSure = s[3] * k / atkHiz;
        vurA0 = s[1] / atkHiz;
        vurA1 = s[2] / atkHiz;
        vurulan.Clear();
        vurduCevre = iskaBakildi = saldirBirakti = false;
        kesti = 0;
        Harca(6 + Sil.agirlik * 2.1f);
        an.SetFloat(pAtk, atkHiz);
        UstH(vurKlip[OnekNo * 4 + (int)saldiriYon], .04f);
        atis++;
        VurusSesi();
    }

    void VurusSesi()
    {
        if (uzaklik > 45) return;
        Ses.Cal(Sil.agirlik > 2.4f ? "savur_agir" : "savur", konum + Vector3.up * 1.3f, .55f, Random.Range(.92f, 1.1f));
        if (Random.value < (oyuncu ? .55f : .22f)) Ses.Cal("efor", kBas.position, .5f, SesTon);
    }

    public float SesTon => .88f + (Mathf.Abs(tohum) % 7) * .045f;

    void VurAdim()
    {
        if (!g.saldir) saldirBirakti = true;
        if (!iskaBakildi && et > vurA1) IskaBak();
        if (g.saldir && saldirBirakti && et >= ZincirAni && dayan > 3)
        {
            SaldiriBasla(g.yon, true);
            return;
        }
        if (g.savun && et > vurA1 + .10f / atkHiz && iskaBakildi && kesti > 0)
        {
            SavunBasla();
            return;
        }
        if (et >= vurSure) Bitir(.16f);
    }

    /// <summary>Isabet eden vurustan sonra yeni saldiri erken baslayabilir; iskada beklenir.</summary>
    float ZincirAni => kesti > 0 ? vurA1 + .04f / atkHiz : vurSure * .92f;

    void IskaBak()
    {
        iskaBakildi = true;
        if (kesti > 0 || vurduCevre) return;
        Harca(3);
        akis = 0;
        vurSure *= 1.10f;
    }

    // ---------------------------------------------------------------- savunma
    void SavunBasla()
    {
        bool silahOlmaz = Sil.tip == SilahTip.Sancak || Sil.Menzilli && !KalkanElde;
        if (silahOlmaz)
        {
            if (eylem != Eylem.Yok) Bitir(.14f);
            return;
        }
        // tusu tikirdatmak kusursuz savunma vermez
        savunBas = Time.time - savunSon < .32f ? Time.time - 1 : Time.time;
        EylemKoy(Eylem.Savun);
        savunYon = g.savunYon;
        SavunKlip(.09f);
    }

    void SavunKlip(float gec)
    {
        int o = OnekNo;
        int no = KalkanElde ? 5 : o == 4 ? 3 : o;
        UstH(savunKlip[no * 4 + (int)savunYon], gec);
    }

    void SavunAdim(float dt)
    {
        if (g.savun && savunYon != g.savunYon && et > .14f)
        {
            savunYon = g.savunYon;
            et = 0;
            SavunKlip(.10f);
        }
        if (g.tekme && !Atli && dayan > 6)
        {
            savunSon = Time.time;
            if (KalkanElde) KalkanVurBasla();
            else TekmeBasla();
            return;
        }
        if (g.savun || et <= .1f) return;
        savunSon = Time.time;
        Bitir(.14f);
    }

    // ---------------------------------------------------------------- sarsilma, sendeleme, dusme
    public void Sarsil(float sr, bool agir = false)
    {
        if (TamGovde) return;
        sarsilan++;
        EylemKoy(Eylem.Sars);
        bekle2 = sr;
        ger = 0;
        akis = 0;
        if (yayR && Sil.tip == SilahTip.Yay) yayR.SetBlendShapeWeight(0, 0);
        KarTopuGizle();
        Ust("sarsil", .05f);
    }

    public void Sendele(Vector3 it, float sr = .85f)
    {
        if (TamGovde || Atli || !Canli) return;
        KarTopuGizle();
        EylemKoy(Eylem.Sendele);
        sendeSure = sr;
        ger = 0;
        akis = 0;
        hiz += it;
        Taban("sendele", .06f);
        an.Play(H("sendele"), 0, 0);
    }

    public void Devril(Vector3 it)
    {
        if (eylem == Eylem.Yerde || Atli || !Canli || eylem == Eylem.Tirman) return;
        KarTopuGizle();
        EylemKoy(Eylem.Yerde);
        bekle2 = Random.Range(1.3f, 2.1f);
        ger = 0;
        akis = 0;
        hiz = it;
        bagisik = 1f;
        Taban("dus", .06f);
        an.Play(H("dus"), 0, 0);
        if (uzaklik < 40) Ses.Dusus(konum, zGovde, .8f);
        Efekt.Toz(konum, 5, 1);
    }

    void YerdeAdim()
    {
        if (et <= bekle2) return;
        EylemKoy(Eylem.Kalkis);
        Taban("kalk", .15f);
    }

    // ---------------------------------------------------------------- atli kargi hucumu
    void KargiBasla()
    {
        EylemKoy(Eylem.KargiHucum);
        vurulan.Clear();
        kesti = 0;
        saldiriNo++;
        Ust("kargi_hucum", .2f);
    }

    void KargiAdim()
    {
        // isabetten sonra kargi kalkar, yeniden indirilmesi zaman alir
        if (kesti > 0 && et > .3f)
        {
            bekleSilah = .9f;
            Bitir(.3f);
            return;
        }
        if (!g.saldir || !Atli || binek.hizi < 4.5f) Bitir(.3f);
    }
}
