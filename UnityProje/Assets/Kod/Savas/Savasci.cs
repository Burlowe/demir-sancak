using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Butun insanlar (oyuncu, dost, dusman) ayni sinifi kullanir ve ayni kurallarla dovusur.
/// Bu dosya: kimlik, durum alanlari ve ana adim. Parcalar: Kurulum, Eylem, Hareket, Binme, Tirman, Vurus, Hasar, Atis, Durus, KarTopu, Gorunum.
/// </summary>
public partial class Savasci : MonoBehaviour
{
    // ---------------------------------------------------------------- kimlik
    [System.NonSerialized] public int takim, tohum;
    [System.NonSerialized] public BirimT birim;
    [System.NonSerialized] public Birlik birlik;
    [System.NonSerialized] public AskerYZ yz;
    [System.NonSerialized] public bool oyuncu, kacti;
    [System.NonSerialized] public string ad;
    /// <summary>Sefer asker turu (Askerler kimligi). null: sefer kaydina girmez (oyuncu, komutan, kule nobetcisi, sancaktar).</summary>
    [System.NonSerialized] public string seferTip;
    [System.NonSerialized] public YetenekEtki etki = YetenekEtki.Yok;

    // ---------------------------------------------------------------- durum
    public float can, canMax, dayan = 100, moral = 70;
    /// <summary>Durus: 100 saglam, 0 savunma kirilir (sendeler).</summary>
    public float denge = 100;
    public float zKafa, zGovde, zKol, zBacak, yuk;
    public bool Canli => can > 0 && !kacti;
    public Girdi g;
    public Vector3 hiz;
    public float sapma;
    [System.NonSerialized] public Transform tr;
    Vector3 konum;
    Vector3 ileri = Vector3.forward;
    /// <summary>Kare basinda bir kez okunan konum (Unity cagrisi degildir).</summary>
    public Vector3 Konum => konum;
    public Vector3 Ileri => ileri;
    public Binek binek;
    [System.NonSerialized] public Binek kendiAti;
    /// <summary>Savas degeri: bedeli 60 altinlik er 1 sayilir; komutan, sancaktar ve oyuncu 2,5.</summary>
    public float Deger => birim.fiyat > 0 ? birim.fiyat / 60f : 2.5f;
    public bool Atli => binek != null && eylem != Eylem.Bin && eylem != Eylem.In;

    // ---------------------------------------------------------------- silahlar
    public SilahT[] silahlar;
    public int[] mermi;
    public int elde;
    public SilahT Sil => silahlar[elde];
    /// <summary>Eldeki silahin dovus karakteri.</summary>
    [System.NonSerialized] public SilahKimlik kim;
    public SilahT kalkan;
    public float kalkanCan, kalkanMax = 1;
    public bool KalkanElde => kalkan != null && kalkanCan > 0 && !Sil.IkiEl && Sil.tip != SilahTip.Sancak;

    // ---------------------------------------------------------------- istatistik
    public int oldurme, isabet, atis, saldiranSay;
    /// <summary>Istatistik: durusu kac kez kirildi, kac kez sarsildi.</summary>
    [System.NonSerialized] public int durusKirilan, sarsilan;
    /// <summary>Her yeni saldiri hazirliginda artar: yapay zeka savunma kararini saldiri basina bir kez verir.</summary>
    [System.NonSerialized] public int saldiriNo;
    public float verilenHasar, alinanHasar, engellenen;
    /// <summary>Yenen son darbenin bolge ve zirh hesabindan onceki gucu.</summary>
    [System.NonSerialized] public float sonDarbe;
    [System.NonSerialized] public Savasci sonVuran;

    // ---------------------------------------------------------------- eylem
    public Eylem eylem;
    public float et;
    public Yon saldiriYon, savunYon;
    public float ger;
    float hazirSure, vurSure, vurA0, vurA1, atkHiz = 1, savunBas;
    bool vurduCevre;
    int kesti;
    readonly List<Object> vurulan = new List<Object>(6);
    Vector3 oncDip, oncUc;
    bool izVar;
    public float karsiAtak;
    public float nisanTitreme, bekleSilah;
    public bool yuklu = true;
    public float naraEtki, bagisik;

    // ---------------------------------------------------------------- gorunum
    [System.NonSerialized] public Animator an;
    [System.NonSerialized] public Transform[] kem;
    SkinnedMeshRenderer smr;
    Mesh[] lod;
    int lodSimdi = -1;
    readonly Dictionary<string, Transform> kd = new Dictionary<string, Transform>();
    [System.NonSerialized] public Transform kKalca, kOmurga, kGogus, kBoyun, kBas, kElR, kElL, kEsyaR, kEsyaL, kUstR, kUstL, kOnR, kOnL, kButR, kButL, kBalR, kBalL, kAyR, kAyL;
    Transform govde;
    GameObject silahObj, kalkanObj;
    SkinnedMeshRenderer yayR;
    readonly List<GameObject> asili = new List<GameObject>();
    float faz, ustA, altA, tepkiA;
    int ustDurum, tabanDurum;
    public float uzaklik = 10;
    CharacterController cc;
    public float dusey;
    public bool yerde = true;
    float havaY, sesAdim;
    [System.NonSerialized] public Merdiven merdiven;
    Ragdoll ragdoll;

    static readonly int pVX = Animator.StringToHash("VX"), pVZ = Animator.StringToHash("VZ"), pFaz = Animator.StringToHash("Faz");
    static readonly int pHizO = Animator.StringToHash("HizO"), pAtk = Animator.StringToHash("AtkHiz"), pGer = Animator.StringToHash("Ger");
    static readonly Dictionary<string, int> hs = new Dictionary<string, int>();

    static int H(string s)
    {
        if (!hs.TryGetValue(s, out int h)) hs[s] = h = Animator.StringToHash(s);
        return h;
    }

    // ---------------------------------------------------------------- animasyon yardimcilari
    void Taban(string ad, float gec = .15f, float ofs = 0)
    {
        int h = H(ad);
        if (tabanDurum == h && ofs == 0) return;
        tabanDurum = h;
        an.CrossFadeInFixedTime(h, gec, 0, ofs);
    }

    void Ust(string ad, float gec = .12f, float ofs = 0) => UstH(H(ad), gec, ofs);

    void UstH(int h, float gec, float ofs = 0)
    {
        ustDurum = h;
        an.CrossFadeInFixedTime(h, gec, 1, ofs);
    }

    string DurusAd()
    {
        switch (Sil.tip)
        {
            case SilahTip.TekEl: return KalkanElde ? "D_kk" : "D_k1";
            case SilahTip.CiftEl: return "D_k2";
            case SilahTip.Mizrak: return "D_mz";
            case SilahTip.Kargi: return Atli ? "D_kar" : "D_mz";
            case SilahTip.Yay: return "D_yay";
            case SilahTip.Arbalet: return "D_arb";
            case SilahTip.Firlat: return KalkanElde ? "D_kk" : "D_k1";
            default: return "D_snc";
        }
    }

    /// <summary>Saldiri klibi oneki: k1 tek el, kk tek el + kalkan, k2 cift el, mz mizrak, mk atli kargi.</summary>
    public string Onek()
    {
        switch (Sil.tip)
        {
            case SilahTip.CiftEl: return "k2";
            case SilahTip.Mizrak: return "mz";
            case SilahTip.Kargi: return Atli ? "mk" : "mz";
            default: return KalkanElde ? "kk" : "k1";
        }
    }

    bool Saplayan => Sil.tip == SilahTip.Mizrak || Sil.tip == SilahTip.Kargi;

    void UstDurus(float gec = .2f) => Ust(DurusAd(), gec);

    public void Tepki(string ad, float guc = .8f)
    {
        an.Play(H(ad), 3, 0);
        tepkiA = guc;
    }

    public void Gosteri(string ad)
    {
        if (eylem != Eylem.Yok) return;
        EylemKoy(Eylem.Gosteri);
        Ust(ad);
    }

    void EylemKoy(Eylem e)
    {
        eylem = e;
        et = 0;
        izVar = false;
    }

    bool TamGovde => eylem == Eylem.Yerde || eylem == Eylem.Kalkis || eylem == Eylem.Sendele || eylem == Eylem.Bin || eylem == Eylem.In
        || eylem == Eylem.Tirman || eylem == Eylem.It || eylem == Eylem.Tekme || eylem == Eylem.Olu;
    public bool Mesgul => TamGovde;
    public bool Saldiriyor => eylem == Eylem.Hazirla || eylem == Eylem.Hazir || eylem == Eylem.Vur;
    /// <summary>Savunmasi acik: sendelemis, yerde ya da kalkiyor.</summary>
    public bool Acikta => eylem == Eylem.Sendele || eylem == Eylem.Yerde || eylem == Eylem.Kalkis;

    // ---------------------------------------------------------------- ana adim (Savas.Update cagirir)
    /// <summary>Kare basinda Unity'deki konumu ve yonu onbellege alir.</summary>
    public void KonumOku()
    {
        konum = tr.position;
    }

    void KonumYaz(Vector3 p)
    {
        konum = p;
        tr.position = p;
    }

    void KonumYaz(Vector3 p, Quaternion q)
    {
        konum = p;
        tr.SetPositionAndRotation(p, q);
    }

    /// <summary>Askeri aninda baska yere koyar (kurulum, takviye, kusatma yerlesimi).</summary>
    public void Isinla(Vector3 p, float yon)
    {
        sapma = g.sapma = yon;
        ileri = Geo.Yonden(yon);
        bool acik = cc && cc.enabled;
        if (acik) cc.enabled = false;
        KonumYaz(p, Quaternion.Euler(0, yon, 0));
        if (acik) cc.enabled = true;
        hiz = Vector3.zero;
        dusey = 0;
        dusBas = p.y;
    }

    public void Adim(float dt)
    {
        if (!Canli) return;
        bekleSilah -= dt;
        karsiAtak -= dt;
        naraEtki -= dt;
        bagisik -= dt;
        DurusAdim(dt);
        if (!VurusDurAdim(dt))
        {
            et += dt;
            EylemAdim(dt);
        }
        if (Atli) AtliHareket(dt);
        else if (eylem == Eylem.Tirman) TirmanAdim(dt);
        else if (eylem != Eylem.Bin && eylem != Eylem.In) YayaHareket(dt);
        g.tekme = g.zipla = g.siyril = g.karTopu = false;
        AnimSeyrek(dt);
    }

    float animDt;
    int animSira;

    /// <summary>Animator parametreleri uzakta her karede degil, iki ya da uc karede bir yazilir (Unity cagrilari pahali).</summary>
    void AnimSeyrek(float dt)
    {
        animDt += dt;
        if (--animSira > 0) return;
        animSira = uzaklik > 75 ? 3 : uzaklik > 34 ? 2 : 1;
        AnimAdim(animDt);
        animDt = 0;
    }
}
