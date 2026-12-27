using UnityEngine;

/// <summary>Hasar, zirh, tepki, dusme ve olum.</summary>
public partial class Savasci
{
    static readonly float[] bolgeK = { 1.7f, 1, .75f, .70f };

    public float ZirhAl(Bolge b) => b == Bolge.Kafa ? zKafa : b == Bolge.Govde ? zGovde : b == Bolge.Kol ? zKol : zBacak;

    static float TurZirh(HasarTur t) => t == HasarTur.Kesici ? 1.25f : t == HasarTur.Delici ? .85f : .55f;

    /// <summary>Hasar uygular, tepki ve olumu isler; verilen net hasari dondurur. denge: itis gucu (2,5 ve ustu yere serer).</summary>
    public float HasarAl(float d, Savasci vuran, Bolge b, Vector3 p, Vector3 yon, HasarTur tur, float denge)
    {
        if (!Canli) return 0;
        sonDarbe = d;
        d *= bolgeK[(int)b];
        if (vuran != null || tur != HasarTur.Ezici)
        {
            float z = ZirhAl(b) * TurZirh(tur) * 1.7f;
            d *= 100 / (100 + z);
        }
        d *= Savas.HasarCarpan(vuran, this);
        float net = Mathf.Min(can, d);
        can -= d;
        alinanHasar += net;
        if (vuran)
        {
            vuran.verilenHasar += net;
            sonVuran = vuran;
        }
        SavasMoral.Yaralandi(this, d, yon);
        if (yz != null && vuran) yz.Vuruldu(vuran);
        if (oyuncu)
        {
            Savas.I.OyuncuYaralandi(net, vuran ? vuran.konum : p);
            KameraTakip.Sars(Mathf.Clamp(d / 40, .2f, .9f));
            KameraTakip.Tekme(yon, Mathf.Clamp(d / 30, .3f, 1.2f));
        }
        if (can <= 0)
        {
            Vector3 savrul = yon * (denge * 3 + 2.5f);
            if (vuran && vuran.Atli) savrul += vuran.binek.HizVek * .5f;
            Ol(savrul, p);
            return net;
        }
        if (uzaklik < 40 && Random.value < .6f) Ses.Cal("aci", kBas.position, .7f, SesTon);
        if (!TamGovde) HasarTepki(d, yon, denge);
        return net;
    }

    void HasarTepki(float d, Vector3 yon, float denge)
    {
        var y = tr.InverseTransformDirection(yon);
        string klip = Mathf.Abs(y.x) > Mathf.Abs(y.z) ? (y.x > 0 ? "vur_sol" : "vur_sag") : y.z > 0 ? "vur_arka" : "vur_on";
        Tepki(klip, Mathf.Clamp(d / 22, .4f, 1.15f));
        if (Atli)
        {
            bool dus = denge >= 2.5f && d > 14 || d > 42 && Random.value < .6f;
            if (dus) AttanDus(yon * 3);
            return;
        }
        itme += Geo.Duz(yon) * Mathf.Min(.25f, d * .006f * denge);
        if (denge >= 2.5f)
        {
            Devril(yon * 5 + Vector3.up);
            return;
        }
        if (bagisik > 0) return;
        if (d * denge > 42)
        {
            bagisik = 1.6f;
            Sendele(yon * 2.4f);
        }
        else if (d > 9 && eylem != Eylem.Vur)
        {
            bagisik = .85f;
            bool kesilir = eylem == Eylem.Hazirla || eylem == Eylem.Hazir || eylem == Eylem.YayGer || eylem == Eylem.ArbNisan
                || eylem == Eylem.FirlatHazir || eylem == Eylem.ArbKur || eylem == Eylem.KarTopu;
            if (kesilir) Sarsil(.38f);
        }
    }

    // ---------------------------------------------------------------- olum
    public void Ol(Vector3 kuvvet, Vector3 p)
    {
        if (eylem == Eylem.Olu) return;
        can = 0;
        VurusDurBitir();
        KarTopuGizle();
        MerdivendenAyril();
        AttanAyril();
        if (cc)
        {
            Destroy(cc);
            cc = null;
        }
        eylem = Eylem.Olu;
        if (Savas.I.KarTopuMu)
        {
            gameObject.AddComponent<SafDisi>().Kur(this);
            Savas.I.Oldu(this, sonVuran, false);
            return;
        }
        if (uzaklik < 60) Ses.Cal("olum", kBas.position, .85f, SesTon);
        bool sancakli = Sil.tip == SilahTip.Sancak;
        SilahDusur(hiz + kuvvet * .3f);
        Devrilis(hiz + kuvvet, p);
        Savas.I.Oldu(this, sonVuran, sancakli);
    }

    void VurusDurBitir()
    {
        if (!donuk) return;
        donuk = false;
        an.speed = 1;
    }

    void MerdivendenAyril()
    {
        if (!merdiven) return;
        merdiven.tirmanan.Remove(this);
        merdiven = null;
    }

    void AttanAyril()
    {
        if (!binek) return;
        var b = binek;
        b.binici = null;
        b.OyuncuYap(false);
        binek = null;
    }

    void SilahDusur(Vector3 v)
    {
        if (!silahObj || Sil.tip == SilahTip.Yay) return;
        silahObj.SetActive(true);
        Efekt.EsyaDusur(silahObj, v, Sil.uzun);
        silahObj = null;
    }

    /// <summary>Yakinda fizik iskeleti, uzakta dusme klibi: uzaktaki yuzlerce olum fizigi bogmaz.</summary>
    void Devrilis(Vector3 v, Vector3 p)
    {
        if (uzaklik > Ceset.FizikUzak && !oyuncu)
        {
            tabanDurum = 0;
            an.SetLayerWeight(1, 0);
            an.SetLayerWeight(2, 0);
            an.SetLayerWeight(3, 0);
            an.Play(H("dus"), 0, 0);
            Ceset.Ekle(this, true);
            return;
        }
        an.enabled = false;
        lodSimdi = Mathf.Clamp(Mathf.Max(1, lodSimdi), 0, lod.Length - 1);
        smr.sharedMesh = lod[lodSimdi];
        ragdoll = gameObject.AddComponent<Ragdoll>();
        ragdoll.Kur(this, v, p);
        Ceset.Ekle(this, false);
    }

    public void OkSapla(Transform ok, Bolge b)
    {
        var k = b == Bolge.Kafa ? kBas : b == Bolge.Govde ? kGogus : b == Bolge.Kol ? kUstL : kButR;
        ok.SetParent(k, true);
        asili.Add(ok.gameObject);
        if (asili.Count <= 5) return;
        Mermiler.Birak(asili[0]);
        asili.RemoveAt(0);
    }

    public Transform KalkanT => kalkanObj ? kalkanObj.transform : null;

    public void Sil_()
    {
        for (int i = 0; i < asili.Count; i++)
        {
            if (asili[i]) Mermiler.Birak(asili[i]);
        }
        asili.Clear();
        Destroy(gameObject);
    }
}
