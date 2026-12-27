using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Bir asker ya da atin cizim durumu: ayrinti kademesi, hafif golge vekili, renk/kir/hiz verisi.
/// En ayrintili kademeyi ayni anda yalniz en yakin birkac kisi kullanir.
/// </summary>
public class KarakterGorunum : MonoBehaviour
{
    public const int YakinInsan = 8, YakinAt = 4;
    static readonly KarakterGorunum[] yakinInsan = new KarakterGorunum[YakinInsan], yakinAt = new KarakterGorunum[YakinAt];
    static readonly float[] esik = { 9f, 25f, 62f }, esikAt = { 12f, 32f, 75f };
    const float VekilUzak = 10;     // bu mesafeden sonra golgeyi hafif orgu dusurur

    [System.NonSerialized] public SkinnedMeshRenderer smr, golge;
    [System.NonSerialized] public int kademe = -1, palet;
    Mesh[] lod;
    bool at;
    float uzak;
    uint deger = uint.MaxValue, silahDeger;
    Renderer silahR, kalkanR;
    MeshFilter silahF, kalkanF;
    string silahAd, kalkanAd;
    string esyaDurum = "";
    KarakterKur.Esya silahE, kalkanE;
    float kir, hiz;

    public static void Temizle()
    {
        System.Array.Clear(yakinInsan, 0, YakinInsan);
        System.Array.Clear(yakinAt, 0, YakinAt);
        hepsi.RemoveAll(k => !k);
    }
    public void Kur(SkinnedMeshRenderer s, Mesh[] m, int palet_)
    {
        smr = s;
        lod = m;
        palet = palet_;
        hepsi.Add(this);
        KarakterKademe.Hazirla();
        at = s.localBounds.size.z > 4;
        s.rootBone = s.transform;       // nesne uzayi = askerin koku (golgelendirici yukseklik ve yon icin kullanir)
        if (!at) transform.localScale = Vector3.one * (.965f + .07f * ((palet_ * 37 % 23) / 22f));       // boy cesitliligi
        s.sharedMesh = m[0];
        s.quality = SkinQuality.Bone4;
        s.shadowCastingMode = ShadowCastingMode.On;
        s.lightProbeUsage = LightProbeUsage.Off;
        DegerYaz();
    }
    /// <summary>Kemiklere sonradan takilan esyalar (menu onizlemesi, seyirciler) askerin renklerini alir.</summary>
    void Start()
    {
        uint d = KarakterKur.Deger(palet, 0, 0, 0, false);
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == smr || r == golge || r == silahR || r == kalkanR || r.sharedMaterial != smr.sharedMaterial) continue;
            KarakterKur.Boya(r, d);
        }
    }
    SkinnedMeshRenderer VekilAl()
    {
        if (golge) return golge;
        var g = new GameObject("Golge");
        g.transform.SetParent(smr.transform.parent, false);
        g.transform.SetLocalPositionAndRotation(smr.transform.localPosition, smr.transform.localRotation);
        g.layer = smr.gameObject.layer;
        golge = g.AddComponent<SkinnedMeshRenderer>();
        golge.bones = smr.bones;
        golge.rootBone = smr.rootBone;
        golge.sharedMaterial = smr.sharedMaterial;
        golge.localBounds = smr.localBounds;
        golge.updateWhenOffscreen = false;
        golge.quality = SkinQuality.Bone2;
        golge.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        golge.sharedMesh = lod[3];
        return golge;
    }

    // ---------------------------------------------------------------- kademe
    /// <summary>Kameraya uzakliga gore kademe, golge ve kaplama kalitesini secer.</summary>
    public int Sec(float uz, float lk, bool canli = true)
    {
        if (OtoTest.Acik) Olc();
        uzak = uz;
        sonKare = Time.frameCount;
        var e = at ? esikAt : esik;
        int l = 3;
        for (int i = 0; i < 3; i++)
        {
            float sinir = e[i] * lk * (kademe >= 0 && kademe <= i ? 1.07f : 1);
            if (uz < sinir) { l = i; break; }
        }
        if (!canli && !olu) Oldu();
        if (l == 0 && (!canli || !YerAl(uz))) l = 1;
        if (l != 0 && kademe == 0) YerBirak();
        if (l != kademe) Koy(l);
        GolgeSec();
        return l;
    }
    bool olu;
    /// <summary>Ragdoll kokten uzaklasir: sinir kutusu kalcaya baglanir, camur yuksekligi devre disi kalir.</summary>
    void Oldu()
    {
        olu = true;
        if (at) return;
        var kalca = System.Array.Find(smr.bones, x => x.name == "hips");
        smr.rootBone = kalca;
        smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.8f);
        if (golge) { golge.rootBone = kalca; golge.localBounds = smr.localBounds; }
        DegerYaz();
    }
    bool YerAl(float uz)
    {
        var y = at ? yakinAt : yakinInsan;
        int bos = -1, uzakI = -1;
        float en = uz * 1.05f;
        for (int i = 0; i < y.Length; i++)
        {
            if (y[i] == this) return true;
            if (!y[i]) bos = i;
            else if (y[i].uzak > en) { en = y[i].uzak; uzakI = i; }
        }
        if (bos < 0 && uzakI < 0) return false;
        if (bos < 0)
        {
            bos = uzakI;
            var eski = y[bos];
            y[bos] = null;
            eski.Koy(1);
        }
        y[bos] = this;
        return true;
    }
    void YerBirak()
    {
        var y = at ? yakinAt : yakinInsan;
        for (int i = 0; i < y.Length; i++) if (y[i] == this) y[i] = null;
    }
    void OnDestroy()
    {
        YerBirak();
        hepsi.Remove(this);
    }

    /// <summary>Sahnedeki butun karakterler (KarakterKademe kullanir).</summary>
    public static readonly System.Collections.Generic.List<KarakterGorunum> hepsi = new System.Collections.Generic.List<KarakterGorunum>();
    [System.NonSerialized] public int sonKare;
    public bool Olu => olu;

    // ---------------------------------------------------------------- olcum (yalniz otomatik testte)
    static float olcumT;
    static long Ucgen(SkinnedMeshRenderer r) => r && r.enabled && r.isVisible ? r.sharedMesh.GetIndexCount(0) / 3 : 0;
    /// <summary>Gorunen askerlerin kademe dagilimi ve ucgen sayisi: "TEST karakter ...".</summary>
    static void Olc()
    {
        if (Time.time < olcumT) return;
        olcumT = Time.time + 6;
        var say = new int[KarakterKur.Kademe];
        long govde_ = 0, golge_ = 0, esya = 0;
        foreach (var k in hepsi)
        {
            if (!k) continue;
            long u = Ucgen(k.smr);
            if (u > 0) say[Mathf.Max(0, k.kademe)]++;
            govde_ += u;
            golge_ += Ucgen(k.golge);
            foreach (var f in new[] { k.silahF, k.kalkanF }) if (f && k.kademe < 2 && u > 0) esya += f.sharedMesh.GetIndexCount(0) / 3;
        }
        Debug.Log($"TEST karakter kademe {say[0]}/{say[1]}/{say[2]}/{say[3]} govde {govde_ / 1000}k golge vekili {golge_ / 1000}k ayri silah {esya / 1000}k ucgen");
    }

    readonly Mesh[] uzakOrgu = new Mesh[KarakterKur.Kademe];
    /// <summary>Kademenin orgusu; uzak kademelerde eldeki silah ve kalkan icindedir.</summary>
    Mesh Orgu(int l)
    {
        if (l < 2 || esyaDurum.Length == 0) return lod[l];
        if (!uzakOrgu[l]) uzakOrgu[l] = KarakterKur.Uzak(lod, l, silahE, kalkanE, esyaDurum);
        return uzakOrgu[l];
    }
    void Koy(int l)
    {
        kademe = l;
        smr.sharedMesh = Orgu(l);
        smr.quality = l >= 2 ? SkinQuality.Bone2 : SkinQuality.Bone4;
        if (golge) golge.sharedMesh = Orgu(3);
        EsyaKademe(silahF, silahAd);
        EsyaKademe(kalkanF, kalkanAd);
        EsyaCizimi();
    }
    /// <summary>Ayri cizilen silah ve kalkan yalniz en yakin kademede tam ayrintilidir (hasarli kalkan orgusune dokunmaz).</summary>
    void EsyaKademe(MeshFilter f, string ad)
    {
        if (!f || kademe > 1) return;
        Mesh tam = Varliklar.I.Silah(ad), sade = KarakterKur.SilahKademe(ad, 1);
        if (f.sharedMesh != tam && f.sharedMesh != sade) return;
        var h = kademe == 0 ? tam : sade;
        if (f.sharedMesh != h) f.sharedMesh = h;
    }
    void GolgeSec()
    {
        bool uzakta = uzak > (at ? 170 : 150);
        bool vekil = !uzakta && uzak > VekilUzak && kademe < 3;
        var m = uzakta || vekil ? ShadowCastingMode.Off : ShadowCastingMode.On;
        if (smr.shadowCastingMode != m) smr.shadowCastingMode = m;
        if (vekil && !golge)
        {
            VekilAl();
            golge.sharedMesh = Orgu(3);
            KarakterKur.Boya(golge, deger);
        }
        if (golge && golge.enabled != vekil) golge.enabled = vekil;
        EsyaCizimi();
    }

    // ---------------------------------------------------------------- elde tasinan esya
    /// <summary>Eldeki silah ve kalkan nesnelerini bildirir; uzakta govde orgusune katilir, ayrica cizilmez.</summary>
    public void Esya(GameObject silah, string silahMesh, GameObject kalkan, string kalkanMesh, bool sirtta)
    {
        // bileseni alinmis (dusurulmus) esya yeniden gorunur olur
        var yeniS = silah && silah.activeSelf ? silah.GetComponent<Renderer>() : null;
        var yeniK = kalkan && kalkan.activeSelf ? kalkan.GetComponent<Renderer>() : null;
        if (silahR && silahR != yeniS) Goster(silahR, true, true);
        if (kalkanR && kalkanR != yeniK) Goster(kalkanR, true, true);
        silahR = yeniS;
        kalkanR = yeniK;
        silahF = yeniS ? yeniS.GetComponent<MeshFilter>() : null;
        kalkanF = yeniK ? yeniK.GetComponent<MeshFilter>() : null;
        silahAd = silahMesh;
        kalkanAd = kalkanMesh;
        silahE = default;
        kalkanE = default;
        if (yeniS) silahE = Tarif(yeniS.transform, silahMesh);
        if (yeniK) kalkanE = Tarif(yeniK.transform, kalkanMesh);
        esyaDurum = (yeniS ? silahMesh : "") + (yeniK ? "/" + kalkanMesh + (sirtta ? "s" : "e") : "");
        silahDeger = uint.MaxValue;
        System.Array.Clear(uzakOrgu, 0, uzakOrgu.Length);
        if (kademe >= 0) Koy(kademe);
        SilahBoya(0, 0);
    }
    KarakterKur.Esya Tarif(Transform t, string mesh)
    {
        var k = smr.bones;
        for (int i = 0; i < k.Length; i++)
            if (k[i] == t.parent) return new KarakterKur.Esya { mesh = mesh, kemik = i, yer = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) };
        return default;
    }
    static void Goster(Renderer r, bool cizim, bool golgeli)
    {
        if (r.forceRenderingOff == cizim) r.forceRenderingOff = !cizim;
        var m = golgeli ? ShadowCastingMode.On : ShadowCastingMode.Off;
        if (r.shadowCastingMode != m) r.shadowCastingMode = m;
    }
    void EsyaCizimi()
    {
        bool ayri = kademe < 2, golgeli = uzak <= VekilUzak;
        if (silahR) Goster(silahR, ayri || silahE.mesh == null, golgeli);
        if (kalkanR) Goster(kalkanR, ayri || kalkanE.mesh == null, golgeli);
    }
    /// <summary>Silahtaki is/kir ve kalkan hasari (0-1).</summary>
    public void SilahBoya(float silahKir, float kalkanHasar)
    {
        uint d = KarakterKur.Deger(palet, silahKir, 0, kalkanHasar, false);
        if (d == silahDeger) return;
        silahDeger = d;
        if (silahR) KarakterKur.Boya(silahR, KarakterKur.Deger(palet, silahKir, 0, 0, false));
        if (kalkanR) KarakterKur.Boya(kalkanR, KarakterKur.Deger(palet, 0, 0, kalkanHasar, false));
    }

    // ---------------------------------------------------------------- savas kiri, hiz (pelerin ve yele savrulmasi)
    public void Durum(float kir_, float hiz_)
    {
        kir = kir_;
        hiz = hiz_;
        DegerYaz();
    }
    void DegerYaz()
    {
        uint d = KarakterKur.Deger(palet, kir, hiz, 0, !olu);
        if (d == deger) return;
        deger = d;
        KarakterKur.Boya(smr, d);
        if (golge && golge.enabled) KarakterKur.Boya(golge, d);
    }
}
