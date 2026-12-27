using System.Collections.Generic;
using UnityEngine;

/// <summary>Savascinin kurulmasi: govde, zirh, silah ve kalkan modelleri, sancak bezi.</summary>
public partial class Savasci
{
    /// <summary>Ayni turden askerler icin en cok bu kadar farkli gorunum uretilir (bellek ve yukleme suresi).</summary>
    const int GorunumCesidi = 14;
    static readonly List<SilahT> silahL = new List<SilahT>();

    /// <summary>ozel: oyuncu ve komutan donanimi. sancak: kumas renkleri taraftan gelir (null: kultur rengi).</summary>
    public static Savasci Yarat(BirimT b, int takim, int tohum, Vector3 p, float sapma, DonanimSecimi ozel = null, Sancak sancak = null, YetenekEtki etki = null)
    {
        var go = new GameObject(b.ad);
        var s = go.AddComponent<Savasci>();
        s.tr = go.transform;
        s.birim = b;
        s.takim = takim;
        s.tohum = tohum;
        s.ad = b.ad;
        s.etki = etki ?? YetenekEtki.Yok;
        s.moral = Mathf.Min(100, b.cesaret + 15);
        s.canMax = s.can = b.can + s.etki.canEk;
        s.Isinla(p, sapma);
        s.faz = Mathf.Abs(tohum * .37f) % 1;
        var parcalar = s.ZirhKur(ozel);
        s.GovdeKur(parcalar, ozel, sancak);
        s.SilahKur(ozel);
        s.AtKur(ozel != null ? ozel.binek : b.binek, sancak);
        return s;
    }

    List<string> ZirhKur(DonanimSecimi ozel)
    {
        if (ozel != null)
        {
            zKafa = ozel.Kafa;
            zGovde = ozel.Govde;
            zKol = ozel.Kol;
            zBacak = ozel.Bacak;
            yuk = ozel.Agirlik;
            return ozel.Parcalar(birim);
        }
        zKafa = birim.zirh[0];
        zGovde = birim.zirh[1];
        zKol = birim.zirh[2];
        zBacak = birim.zirh[3];
        yuk = zGovde * .35f + zBacak * .15f;
        return KarakterKur.BirimParcalari(birim, GorunumTohumu);
    }

    int GorunumTohumu => Mathf.Abs(tohum) % GorunumCesidi * 131 + birim.kr * 7 + 3;

    void GovdeKur(List<string> parcalar, DonanimSecimi ozel, Sancak sancak)
    {
        var v = Varliklar.I;
        Palet pal = KarakterKur.BirimPalet(birim.kr, tohum);
        if (ozel != null) pal = KarakterKur.OyuncuPalet(pal, ozel);
        if (sancak != null) SancakRengi(ref pal, sancak);
        lod = KarakterKur.Al(v.insan, parcalar, pal);
        smr = KarakterKur.Kur(v.insanIskelet, lod, tr, out an, out kem);
        foreach (var k in kem) kd[k.name] = k;
        govde = an.transform.parent;
        KemikBagla();
    }

    /// <summary>Sancagin canli rengi, boyanmis yun gibi biraz solar ve koyulasir.</summary>
    static Color Kumas(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(h, s * .86f, v * Mathf.Lerp(1, .84f, s));
    }

    /// <summary>Kumas renkleri sancaktan gelir; ton oynamasi kultur paletinden korunur.</summary>
    static void SancakRengi(ref Palet pal, Sancak s)
    {
        float ton = Mathf.Clamp((pal.a.r + pal.a.g + pal.a.b) / .94f, .90f, 1.10f);
        Color a = Kumas(SancakUret.Renk(s.renkA));
        Color b = SancakUret.Renk(s.renkB);
        pal.a = new Color(a.r * ton, a.g * ton, a.b * ton);
        pal.b = b;
    }

    void KemikBagla()
    {
        kKalca = kd["hips"];
        kOmurga = kd["spine"];
        kGogus = kd["chest"];
        kBoyun = kd["neck"];
        kBas = kd["head"];
        kElR = kd["hand.R"];
        kElL = kd["hand.L"];
        kEsyaR = kd["item.R"];
        kEsyaL = kd["item.L"];
        kUstR = kd["uparm.R"];
        kUstL = kd["uparm.L"];
        kOnR = kd["forearm.R"];
        kOnL = kd["forearm.L"];
        kButR = kd["thigh.R"];
        kButL = kd["thigh.L"];
        kBalR = kd["shin.R"];
        kBalL = kd["shin.L"];
        kAyR = kd["foot.R"];
        kAyL = kd["foot.L"];
    }

    void SilahKur(DonanimSecimi ozel)
    {
        string[] sl = ozel != null ? ozel.silahlar : birim.silah[Mathf.Abs(tohum) % birim.silah.Length];
        silahL.Clear();
        for (int i = 0; i < sl.Length; i++)
        {
            int kalite = ozel != null && ozel.kalite != null && i < ozel.kalite.Length ? ozel.kalite[i] : 1;
            var t = Tanimlar.SilahK(sl[i], kalite);
            if (t == null) continue;
            yuk += t.agirlik;
            if (t.tip == SilahTip.Kalkan)
            {
                kalkan = t;
                kalkanCan = kalkanMax = t.kalkanCan * Tanimlar.KalkanK[Mathf.Clamp(birim.kr, 0, Tanimlar.KalkanK.Length - 1)];
            }
            else silahL.Add(t);
        }
        if (silahL.Count == 0) silahL.Add(Tanimlar.Silah("yumruk"));
        silahlar = silahL.ToArray();
        mermi = new int[silahlar.Length];
        for (int i = 0; i < mermi.Length; i++) mermi[i] = silahlar[i].id == "kar_topu" ? KarTopuAzami : silahlar[i].adet;
        SilahTak();
    }

    void AtKur(string id, Sancak sancak)
    {
        var bt = Tanimlar.Binek(id);
        if (bt == null) return;
        var at = Binek.Yarat(bt, birim.kr, tohum, konum, sapma, sancak, etki);
        kendiAti = at;
        at.sahip = this;
        at.takim = takim;
        HemenBin(at);
    }

    // ---------------------------------------------------------------- eldeki esyalar
    void SilahTak()
    {
        if (silahObj) Destroy(silahObj);
        yayR = null;
        var t = Sil;
        kim = SilahKimlik.Al(t);
        var m = Varliklar.I.Silah(t.mesh);
        bool bitti = t.adet > 0 && mermi[elde] <= 0 && t.tip == SilahTip.Firlat;
        if (m && !bitti) SilahModeli(t, m);
        KalkanTak();
        silahGolge = true;
        UstDurus(.18f);
    }

    void SilahModeli(SilahT t, Mesh m)
    {
        silahObj = new GameObject(t.id);
        silahObj.transform.SetParent(t.tip == SilahTip.Yay ? kEsyaL : kEsyaR, false);
        var mat = Varliklar.I.karakterMat;
        if (m.blendShapeCount > 0)
        {
            yayR = silahObj.AddComponent<SkinnedMeshRenderer>();
            yayR.sharedMesh = m;
            yayR.sharedMaterial = mat;
            yayR.localBounds = m.bounds;
            if (t.tip == SilahTip.Arbalet) yayR.SetBlendShapeWeight(0, yuklu ? 100 : 0);
        }
        else
        {
            silahObj.AddComponent<MeshFilter>().sharedMesh = m;
            silahObj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        if (t.tip == SilahTip.Sancak) SancakBez();
    }

    void KalkanTak()
    {
        if (kalkanObj) Destroy(kalkanObj);
        if (kalkan == null || kalkanCan <= 0) return;
        kalkanObj = new GameObject("kalkan");
        bool el = KalkanElde;
        kalkanObj.transform.SetParent(el ? kEsyaL : kGogus, false);
        if (!el)
        {
            kalkanObj.transform.position = kGogus.position - tr.forward * .20f + Vector3.up * .06f;
            kalkanObj.transform.rotation = Quaternion.LookRotation(tr.forward, Vector3.up);
        }
        kalkanObj.AddComponent<MeshFilter>().sharedMesh = KalkanHasar.Al(kalkan.mesh, KalkanKademe);
        kalkanObj.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.karakterMat;
    }

    void SancakBez()
    {
        var s = Savas.I ? Savas.I.ordular[takim].sancak : null;
        if (s == null) s = Ordu.KulturSancagi(birim.kr);
        var b = SancakUret.Bez(s, 1.35f, 1.05f, silahObj.transform);
        b.transform.localPosition = new Vector3(0, 2.22f, 0);
        b.transform.localRotation = Quaternion.identity;
    }

    /// <summary>Yere dusen sancagi kaldirir: sancak ilk yuvaya girer.</summary>
    public bool SancakAl()
    {
        if (TamGovde || Atli) return false;
        var yeni = new SilahT[silahlar.Length + 1];
        var ym = new int[yeni.Length];
        yeni[0] = Tanimlar.Silah("sancak");
        for (int i = 0; i < silahlar.Length; i++)
        {
            yeni[i + 1] = silahlar[i];
            ym[i + 1] = mermi[i];
        }
        silahlar = yeni;
        mermi = ym;
        elde++;
        return SilahDegistir(0);
    }

    int silahIstek = -1;
    float silahIstekT;

    bool SilahDegisebilir => eylem == Eylem.Yok || eylem == Eylem.Savun || eylem == Eylem.Hazir || eylem == Eylem.Hazirla || eylem == Eylem.YayGer
        || eylem == Eylem.YayAl || eylem == Eylem.ArbNisan || eylem == Eylem.ArbKur || eylem == Eylem.KargiHucum || eylem == Eylem.FirlatHazir || eylem == Eylem.Gosteri;

    /// <summary>Oyuncunun istegi: su an olmazsa bir saniye icinde ilk firsatta yapilir (vurusun ortasinda basilan tus kaybolmaz).</summary>
    public void SilahIste(int i)
    {
        if (SilahDegistir(i) || i == elde) return;
        silahIstek = i;
        silahIstekT = Time.time + 1;
    }

    void SilahIstegiBak()
    {
        if (silahIstek < 0) return;
        if (Time.time > silahIstekT || SilahDegistir(silahIstek)) silahIstek = -1;
    }

    public bool SilahDegistir(int i)
    {
        if (i < 0 || i >= silahlar.Length || i == elde || !SilahDegisebilir) return false;
        if (silahlar[i].tip == SilahTip.Sancak && Atli) return false;
        elde = i;
        bekleSilah = .35f;
        EylemKoy(Eylem.Yok);
        ger = 0;
        SilahTak();
        if (oyuncu || uzaklik < 20) Ses.Cal("kusan", konum + Vector3.up, .5f);
        return true;
    }

    public int IlkYakin()
    {
        for (int i = 0; i < silahlar.Length; i++)
        {
            if (silahlar[i].Yakin && silahlar[i].tip != SilahTip.Kargi) return i;
        }
        for (int i = 0; i < silahlar.Length; i++)
        {
            if (silahlar[i].Yakin) return i;
        }
        return 0;
    }

    public int IlkMenzilli()
    {
        for (int i = 0; i < silahlar.Length; i++)
        {
            if (silahlar[i].Menzilli && mermi[i] > 0) return i;
        }
        return -1;
    }

    public void MermiDoldur(int n)
    {
        for (int i = 0; i < mermi.Length; i++)
        {
            if (silahlar[i].adet > 0) mermi[i] = Mathf.Min(silahlar[i].adet, mermi[i] + n);
        }
    }
}
