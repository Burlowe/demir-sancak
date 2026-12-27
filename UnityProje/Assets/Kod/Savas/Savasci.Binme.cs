using UnityEngine;
using UnityEngine.AI;

/// <summary>Ata binme, inme, eyerde oturma ve attan dusme.</summary>
public partial class Savasci
{
    /// <summary>Binicinin kok noktasinin yerden yuksekligi (ayaklar ozengide).</summary>
    const float EyerBoy = .70f;
    Vector3 binOfs;

    void AtliHareket(float dt)
    {
        hiz = binek.HizVek;
        sapma = binek.sapma;
        ileri = Geo.Yonden(sapma);
        konum = binek.Konum + Vector3.up * EyerBoy;
        itme = Vector3.zero;
        depar = false;
    }

    /// <summary>Binici pozu animasyondan sonra eyere oturtulur (LateUpdate).</summary>
    public void EyereOtur(float dt)
    {
        var s = binek.kEyer;
        var q = Quaternion.Slerp(Quaternion.Euler(0, binek.sapma, 0), s.rotation * binek.eyerTers, .75f);
        KonumYaz(s.position + q * new Vector3(0, -.865f, 0) + binOfs, q);
    }

    public void HemenBin(Binek b)
    {
        binek = b;
        b.binici = this;
        eylem = Eylem.Yok;
        tabanDurum = 0;
        Taban("bin_dur", 0);
        an.Play(H("bin_dur"), 0, 0);
        if (cc)
        {
            Destroy(cc);
            cc = null;
        }
        binOfs = Vector3.zero;
        KonumYaz(b.tr.position);
    }

    public bool Bin(Binek b)
    {
        if (b == null || b.binici != null || !b.Canli || TamGovde || Atli || !yerde || Sil.tip == SilahTip.Sancak) return false;
        KarTopuGizle();
        binek = b;
        b.binici = this;
        b.Dur();
        EylemKoy(Eylem.Bin);
        ger = 0;
        if (cc)
        {
            Destroy(cc);
            cc = null;
        }
        hiz = Vector3.zero;
        Vector3 ilk = konum;
        sapma = b.sapma;
        binOfs = ilk - (b.tr.position + b.tr.right * -.78f);
        Taban("bin", .08f);
        an.Play(H("bin"), 0, 0);
        Ses.Cal("eyer", konum + Vector3.up, .6f);
        return true;
    }

    void BinAdim()
    {
        binOfs = Vector3.MoveTowards(binOfs, Vector3.zero, Time.deltaTime * 4.5f);
        if (!binek || !binek.Canli)
        {
            binOfs = Vector3.zero;
            AttanDus(Vector3.zero);
            return;
        }
        EyereOtur(0);
        if (et <= 1.30f) return;
        binOfs = Vector3.zero;
        EylemKoy(Eylem.Yok);
        Taban("bin_dur", .1f);
        UstDurus();
        binek.takim = takim;
        if (oyuncu) binek.OyuncuYap(true);
        if (Sil.tip == SilahTip.Sancak) SilahDegistir(IlkYakin());
    }

    public bool In()
    {
        if (!Atli || binek.hizi > 3.2f || eylem != Eylem.Yok && eylem != Eylem.Savun) return false;
        binek.Dur();
        EylemKoy(Eylem.In);
        Taban("in", .1f);
        an.Play(H("in"), 0, 0);
        Ses.Cal("eyer", konum + Vector3.up, .5f);
        return true;
    }

    void InAdim()
    {
        if (binek) EyereOtur(0);
        if (et <= .97f && binek) return;
        var b = binek;
        YereIndir(b ? b.tr.position - b.tr.right * .80f : konum);
        tabanDurum = 0;
        an.Play(H("Hareket"), 0, 0);
        UstDurus(.15f);
    }

    void YereIndir(Vector3 p)
    {
        var b = binek;
        if (b)
        {
            sapma = b.sapma;
            b.binici = null;
            b.OyuncuYap(false);
        }
        binek = null;
        EylemKoy(Eylem.Yok);
        if (NavMesh.SamplePosition(p, out var nh, 3, NavMesh.AllAreas)) p = nh.position;
        if (SavasZemin.Zemin(p + Vector3.up * 2, 6, out var z)) p = z;
        Isinla(p, sapma);
        yerde = true;
        if (oyuncu) CCAc();
    }

    public void AttanDus(Vector3 it)
    {
        if (!binek) return;
        var b = binek;
        float yan = Random.value < .5f ? -1 : 1;
        KarTopuGizle();
        YereIndir(b.tr.position + b.tr.right * yan * .95f - b.tr.forward * .3f);
        tabanDurum = 0;
        Devril(it + b.HizVek * .45f);
        HasarAl(9 + Mathf.Abs(b.hizi) * 1.1f, null, Bolge.Govde, konum, Vector3.down, HasarTur.Ezici, 0);
    }
}
