using UnityEngine;

/// <summary>Degen vurusun sonucu: kalkana, silahla savunmaya, bedene; kusursuz savunma ve karsi kesme.</summary>
public partial class Savasci
{
    /// <summary>Vurusun ham gucu: savurma, saplama ya da kosan atin kargisi.</summary>
    float Temel()
    {
        if (eylem == Eylem.KargiHucum) return Sil.saplama * 1.5f * etki.hucumHasar;
        if (saldiriYon == Yon.Dur || Saplayan) return Mathf.Max(Sil.saplama, Sil.savurma * .4f);
        return Sil.savurma;
    }

    HasarTur Tur() => eylem == Eylem.KargiHucum || saldiriYon == Yon.Dur || Saplayan ? HasarTur.Delici : Sil.tur;

    static Yon Karsi(Yon y) => y == Yon.Sag ? Yon.Sol : y == Yon.Sol ? Yon.Sag : y;

    /// <summary>Kargi hucumunda carpma hizina bagli carpan: iki tarafin bagil hizi.</summary>
    float KargiCarpan(Savasci h)
    {
        Vector3 y = Geo.Duz(h.konum - konum).normalized;
        Vector3 hh = h.Atli ? h.binek.HizVek : h.hiz;
        float v = Mathf.Max(0, Vector3.Dot(binek.HizVek - hh, y));
        return Mathf.Clamp(Mathf.Pow(v / 7.5f, 1.5f), .15f, 4.2f);
    }

    /// <summary>Savunanin durusuna binen yuk: silahin agirligi, dolum, tepeden inis, atin hizi.</summary>
    float DurusYuku(Savasci h, bool tam)
    {
        float d = 10 + Temel() * Sil.denge * kim.durusK * .25f;
        d *= 1 + dolum * .25f + akis * .05f;
        if (saldiriYon == Yon.Ust && !tam) d *= 1.35f;
        if (eylem == Eylem.KargiHucum) d *= 1 + KargiCarpan(h);
        if (bitkin) d *= .8f;
        return d;
    }

    bool KusursuzMu => Time.time - savunBas < KusursuzSure;

    // ---------------------------------------------------------------- kalkan
    void Kalkana(Savasci h, Vector3 p)
    {
        bool etkin = h.eylem == Eylem.Savun;
        bool tam = etkin && h.savunYon == Karsi(saldiriYon);
        bool kusursuz = etkin && h.KusursuzMu && eylem != Eylem.KargiHucum;
        float guc = Temel() * Sil.denge * etki.yakinHasar;
        if (eylem == Eylem.KargiHucum) guc *= KargiCarpan(h);
        Vector3 y = Geo.Duz(h.konum - konum).normalized;
        if (!kusursuz) h.KalkanYe(guc * kim.kalkanK * (tam ? .55f : etkin ? .9f : 1.15f));
        h.engellenen += guc;
        if (kusursuz) Ses.Cal("parry", p, 1);
        else Ses.KalkanVurus(p, Sil.id, .9f, Random.value < .15f);
        if (eylem == Eylem.KargiHucum) Ses.Cal("kargi_vur", p, 1);
        Efekt.Kivilcim(p, -y, 5);
        if (!kusursuz) Efekt.Tahta(p, kim.kalkanK > 1.5f ? 7 : 3);
        h.Tepki("sarsil", .8f);
        h.itme += y * Mathf.Min(.8f, .015f * guc);
        if (oyuncu) Savas.I.OyuncuEngellendi();
        if (h.oyuncu) Savas.I.OyuncuEngelledi(kusursuz, y);
        if (eylem == Eylem.KargiHucum)
        {
            if (!h.Atli) h.Devril(y * 5);
            return;
        }
        if (kusursuz)
        {
            Kusursuz(h, y);
            return;
        }
        bool kirildi = h.DengeDus(DurusYuku(h, tam) * (tam ? .75f : etkin ? 1f : 1.15f), y, this);
        h.Harca(guc * (etkin ? .10f : .16f));
        // savunmasi kirilan rakibe karsi vurus akmaya devam eder
        if (!kirildi) Sarsil(Sil.tip == SilahTip.CiftEl ? .50f : .40f);
    }

    /// <summary>Tam zamaninda savunma: saldiran acilir, savunan guclu ve hizli bir karsi vurus hakki kazanir.</summary>
    void Kusursuz(Savasci h, Vector3 y)
    {
        h.karsiAtak = .95f;
        h.denge = Mathf.Min(100, h.denge + 12);
        h.dayan = Mathf.Min(100, h.dayan + 8);
        VurusDur(.05f);
        h.VurusDur(.05f);
        if (!DengeDus(22, -y, h)) Sarsil(.72f);
    }

    public int KalkanKademe
    {
        get
        {
            float o = kalkanCan / Mathf.Max(1, kalkanMax);
            return o > .62f ? 0 : o > .30f ? 1 : 2;
        }
    }

    public void KalkanYe(float d)
    {
        int once = KalkanKademe;
        kalkanCan -= d;
        if (kalkanCan <= 0)
        {
            KalkanKir();
            return;
        }
        if (KalkanKademe == once || !kalkanObj) return;
        kalkanObj.GetComponent<MeshFilter>().sharedMesh = KalkanHasar.Al(kalkan.mesh, KalkanKademe);
        Ses.Cal("kalkan_catla", kalkanObj.transform.position, .9f);
        Efekt.Tahta(kalkanObj.transform.position, 12);
        if (oyuncu) Savas.I.Bildir(KalkanKademe == 1 ? "Kalkanın yarıldı!" : "Kalkanın parçalanıyor!", 1);
    }

    void KalkanKir()
    {
        if (!kalkanObj) return;
        kalkanCan = 0;
        Ses.Cal("kirilma", kalkanObj.transform.position, 1);
        Efekt.Tahta(kalkanObj.transform.position, 26);
        bool savunuyor = eylem == Eylem.Savun;
        SilahTak();
        if (savunuyor) Bitir(.14f);
        if (oyuncu) Savas.I.Bildir("Kalkanın kırıldı!", 1);
    }

    // ---------------------------------------------------------------- karsi kesme
    /// <summary>
    /// Vurus degdigi anda savunan ayni yonden kendi vurusunu yeni baslatmissa darbeyi keser ve vurusu aninda cikar.
    /// Kargi hucumu kesilemez.
    /// </summary>
    bool KarsiKesti(Savasci v, Vector3 p)
    {
        if (eylem != Eylem.Hazirla || et > KarsiKesmeSure || v.eylem != Eylem.Vur || v.saldiriYon != saldiriYon) return false;
        if (Geo.DuzCos(ileri, v.konum - konum) < .5f || Atli || v.Atli) return false;
        Vector3 y = Geo.Duz(v.konum - konum).normalized;
        Efekt.Kivilcim(p, y, 18);
        Ses.Cal("parry", p, .8f);
        Harca(6);
        karsiAtak = .95f;
        AtakHiziHesapla();
        Vurus();
        if (!v.DengeDus(16, y, this)) v.Sarsil(.55f);
        VurusDur(.05f);
        v.VurusDur(.05f);
        Savas.I.KarsiKesme(this, v);
        return true;
    }

    // ---------------------------------------------------------------- beden
    void Bedene(Savasci h, Bolge b, float yer, Vector3 p, Vector3 vz, bool sap)
    {
        Vector3 y = Geo.Duz(h.konum - konum);
        float uzak = y.magnitude;
        y = uzak > .01f ? y / uzak : ileri;
        if (SilahlaSavundu(h, p, y)) return;
        float d = Temel() * HizCarpani(h, vz, y) * YerCarpani(yer, uzak, sap) * DurumCarpani(h, y) * Random.Range(.94f, 1.06f);
        var tur = sap ? HasarTur.Ezici : Tur();
        float itis = Sil.denge * (sap ? .3f : 1) * (eylem == Eylem.KargiHucum ? 3 : 1);
        float ver = h.HasarAl(d, this, b, p, vz.normalized, tur, itis);
        isabet++;
        bool zirhli = h.ZirhAl(b) > 21;
        Ses.Vurus(p, Sil.id, h.ZirhAl(b), .85f, sap);
        if (eylem == Eylem.KargiHucum) Ses.Cal("kargi_vur", p, 1);
        Efekt.Darbe(p, vz.normalized, zirhli);
        if (h.Canli && !sap) h.DengeDus(2 + Temel() * Sil.denge * kim.durusK * .10f, y, this);
        if (oyuncu)
        {
            Savas.I.OyuncuVurdu(ver, b == Bolge.Kafa);
            KameraTakip.Tekme(vz.normalized, .35f + .25f * Sil.denge);
        }
        if (oyuncu || h.oyuncu)
        {
            float sr = .035f + .025f * Sil.denge;
            VurusDur(sr);
            h.VurusDur(sr);
        }
        if (Sil.tip != SilahTip.CiftEl && eylem == Eylem.Vur && et < vurA1 && saldiriYon != Yon.Dur) an.SetFloat(pAtk, atkHiz * .82f);
    }

    /// <summary>Kalkansiz savunma: yalniz dogru yon tutar.</summary>
    bool SilahlaSavundu(Savasci h, Vector3 p, Vector3 y)
    {
        if (h.eylem != Eylem.Savun || h.KalkanElde || eylem == Eylem.KargiHucum || h.savunYon != Karsi(saldiriYon)) return false;
        if (Vector3.Angle(Geo.Yonden(h.g.sapma), -y) >= 82) return false;
        float guc = Temel() * Sil.denge;
        bool kusursuz = h.KusursuzMu;
        h.engellenen += guc;
        Ses.Cal(kusursuz ? "parry" : "kilic", p, kusursuz ? 1 : .9f);
        Efekt.Kivilcim(p, -y, kusursuz ? 20 : 14);
        h.Tepki("sarsil", 1);
        if (oyuncu) Savas.I.OyuncuEngellendi();
        if (h.oyuncu) Savas.I.OyuncuEngelledi(kusursuz, y);
        if (kusursuz)
        {
            Kusursuz(h, y);
            return true;
        }
        h.Harca(guc * .14f);
        if (!h.DengeDus(DurusYuku(h, true) * .85f, y, this)) Sarsil(Sil.tip == SilahTip.CiftEl ? .55f : .46f);
        return true;
    }

    /// <summary>Namlunun hizi, kosarak gelis ve atin hizi vurusa biner.</summary>
    float HizCarpani(Savasci h, Vector3 vz, Vector3 y)
    {
        if (eylem == Eylem.KargiHucum) return KargiCarpan(h);
        bool saplama = saldiriYon == Yon.Dur || Saplayan;
        float k = Mathf.Clamp(Mathf.Pow(vz.magnitude / (Saplayan ? 7.5f : saplama ? 5.5f : 10.5f), .8f), .35f, 1.75f);
        Vector3 hv = (Atli ? binek.HizVek : hiz) - (h.Atli ? h.binek.HizVek : h.hiz);
        float bagil = Vector3.Dot(hv, y);
        return k * (1 + Mathf.Clamp(bagil * .05f, -.12f, Atli ? .55f : .28f));
    }

    /// <summary>Namlunun tatli yeri ve silahin yakin mesafe zayifligi.</summary>
    float YerCarpani(float yer, float uzak, bool sap)
    {
        if (sap) return .28f;
        float k = yer >= kim.tatliA ? 1 : Mathf.Lerp(.55f, 1, yer / kim.tatliA);
        if (uzak < kim.yakinSinir) k *= Mathf.Lerp(kim.yakinK, 1, Mathf.Clamp01((uzak - kim.yakinSinir + .35f) / .35f));
        return k;
    }

    float DurumCarpani(Savasci h, Vector3 y)
    {
        float k = etki.yakinHasar * (1 + dolum * .16f) * (1 + akis * .05f);
        if (naraEtki > 0) k *= 1.10f;
        if (bitkin) k *= .82f;
        if (saldiriYon == Yon.Ust) k *= 1.08f;
        if (karsiAtak > 0) k *= kim.karsiK;
        if (h.Acikta) k *= kim.acikK;
        else if (Vector3.Dot(h.ileri, y) > .45f) k *= kim.arkaK;
        if (h.Atli) k *= kim.atliK;
        if (konum.y - h.konum.y > .4f && !Atli) k *= 1.06f;
        return k;
    }
}
