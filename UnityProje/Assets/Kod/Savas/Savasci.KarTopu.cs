using UnityEngine;

/// <summary>
/// Yilbasi temasi: eldeki silah ne olursa olsun hizli kar topu atisi. Kar Topu Savasi modunda ise kar topu silahin kendisidir
/// ve bitince yerden yenisi yapilir.
/// </summary>
public partial class Savasci
{
    public const float KarTopuSure = .62f;
    const float KarBirak = .27f;
    public const int KarTopuAzami = 5;

    GameObject karObj;
    bool karAtildi;
    static SilahT karT;
    static SilahT KarT => karT ??= Tanimlar.Silah("kar_topu");

    /// <summary>Gerilen yay, hazirlanan vurus ve savunma birakilir; tam govde eylemleri ve inen vurus kesilmez.</summary>
    public bool KarTopuAtabilir => Canli && !TamGovde && eylem != Eylem.Vur && eylem != Eylem.Sars && eylem != Eylem.KarTopu && eylem != Eylem.KarYap
        && eylem != Eylem.FirlatVur && KarT != null;

    bool KarTopuBasla()
    {
        if (!KarTopuAtabilir) return false;
        if (eylem == Eylem.YayGer) YayBosalt();
        EylemKoy(Eylem.KarTopu);
        karAtildi = false;
        ger = 0;
        KarTopuGoster();
        Ust("firlat_h", .06f);
        return true;
    }

    void KarTopuGoster()
    {
        if (silahObj && Sil.tip != SilahTip.Yay) silahObj.SetActive(false);
        var m = Varliklar.I.Silah("kar_topu");
        if (!karObj)
        {
            karObj = new GameObject("kar_topu");
            karObj.transform.SetParent(kEsyaR, false);
            karObj.AddComponent<MeshFilter>().sharedMesh = m ? m : Mermiler.KarOrgu;
            karObj.AddComponent<MeshRenderer>().sharedMaterial = m ? Varliklar.I.karakterMat : Mermiler.KarMat;
        }
        karObj.SetActive(true);
    }

    void KarTopuGizle()
    {
        if (!karObj || !karObj.activeSelf) return;
        karObj.SetActive(false);
        if (silahObj) silahObj.SetActive(true);
    }

    void KarTopuAdim()
    {
        if (!karAtildi && et > KarBirak * .5f && ustDurum != H("firlat_v")) Ust("firlat_v", .04f);
        if (!karAtildi && et > KarBirak)
        {
            karAtildi = true;
            karObj.SetActive(false);
            KarTopuBirak();
        }
        if (et <= KarTopuSure) return;
        if (silahObj) silahObj.SetActive(true);
        Bitir(.16f);
    }

    void KarTopuBirak()
    {
        Vector3 y = atisYon.sqrMagnitude > .1f ? atisYon.normalized : Quaternion.Euler(g.egim - 6, g.sapma, 0) * Vector3.forward;
        Vector3 p = kGogus.position + y * .55f + Vector3.up * .3f;
        Vector2 r = Random.insideUnitCircle * (oyuncu ? .5f : 2.2f);
        y = Quaternion.AngleAxis(r.x, Vector3.up) * Quaternion.AngleAxis(r.y, Vector3.Cross(Vector3.up, y).normalized) * y;
        Vector3 tasi = Atli ? binek.HizVek * .8f : hiz * .5f;
        Mermiler.At(this, KarT, p, y * KarT.mermiHiz + Vector3.up * 1.2f + tasi, Random.Range(1f, 3f));
        if (uzaklik < 60) Ses.Cal("kar_topu", p, .8f, Random.Range(.92f, 1.1f));
    }

    /// <summary>Kar topu isabeti: temada gulunc bir sarsinti, Kar Topu Savasi'nda saglik goturur.</summary>
    public void KarYedi(Savasci vuran, Bolge b, Vector3 yon)
    {
        if (!Canli) return;
        bool mod = Savas.I.KarTopuMu;
        float d = mod ? (b == Bolge.Kafa ? 26 : b == Bolge.Govde ? 16 : 11) * Random.Range(.9f, 1.1f) : Random.Range(1f, 3f);
        float net = Mathf.Min(can, d);
        if (!mod && can - d < 1) net = Mathf.Max(0, can - 1);   // tema kar topu kimseyi oldurmez
        can -= net;
        alinanHasar += net;
        if (vuran)
        {
            vuran.verilenHasar += net;
            vuran.isabet++;
            sonVuran = vuran;
        }
        if (yz != null) yz.KarYedi(vuran);
        if (oyuncu)
        {
            Savas.I.OyuncuYaralandi(net * .3f, vuran ? vuran.konum : konum);
            KameraTakip.Tekme(yon, .5f);
        }
        if (can <= 0)
        {
            Ol(yon, konum + Vector3.up);
            return;
        }
        Tepki(b == Bolge.Kafa ? "vur_on" : "sarsil", .7f);
        if (eylem == Eylem.YayGer) YayBosalt();
        if (!TamGovde && eylem != Eylem.Vur && eylem != Eylem.Savun) Sarsil(b == Bolge.Kafa ? .42f : .28f);
    }

    // ---------------------------------------------------------------- yerden kar topu yapma
    /// <summary>Cebindeki kar toplari azaldiysa egilip yenilerini yapar.</summary>
    public bool KarYapBasla()
    {
        if (TamGovde || Atli || eylem != Eylem.Yok || Sil != KarT && Sil.id != "kar_topu" || mermi[elde] >= KarTopuAzami) return false;
        EylemKoy(Eylem.KarYap);
        Ust("arb_kur", .15f);
        return true;
    }

    void KarYapAdim()
    {
        if (et < .55f) return;
        et = 0;
        mermi[elde] = Mathf.Min(KarTopuAzami, mermi[elde] + 1);
        Mermiler.KarPatla(konum + ileri * .5f + Vector3.up * .15f, Vector3.up, .4f);
        bool dolu = mermi[elde] >= KarTopuAzami;
        if (dolu || g.saldir || g.savun || g.hareket.sqrMagnitude > .3f)
        {
            Bitir(.18f);
            if (silahObj) silahObj.SetActive(true);
            else SilahTak();
        }
    }
}
