using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Agac, cali, cicek ve cakillari cizer. Ornekler hucrelere bolunur; her karede gorunenler ayrinti duzeyine (3 LOD + uzak kart) ayrilip tek tampona yazilir.
/// Golge: yakinda hafif orgu, uzakta gunese donen kart. Sahnedeki diger cevre cizicilerini de kurar.
/// </summary>
public class BitkiCizici : MonoBehaviour
{
    const float HUCRE = 24;
    const int AZAMI = 60000;

    struct Hucre { public Bounds b; public int tur, bas, say; }

    /// <summary>Bir karede cizilecek ornek listesi.</summary>
    class Liste
    {
        public Vector4[] v = new Vector4[64];
        public int n;
        public Vector3 min, max;
        public readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();

        public void Bosalt()
        {
            n = 0;
            min = Vector3.one * 1e9f;
            max = Vector3.one * -1e9f;
        }

        public void Ekle(in Vector4 p, float r)
        {
            if (n == v.Length) System.Array.Resize(ref v, n * 2);
            v[n++] = p;
            if (p.x - r < min.x) min.x = p.x - r;
            if (p.y - 1 < min.y) min.y = p.y - 1;
            if (p.z - r < min.z) min.z = p.z - r;
            if (p.x + r > max.x) max.x = p.x + r;
            if (p.y + r * 1.6f > max.y) max.y = p.y + r * 1.6f;
            if (p.z + r > max.z) max.z = p.z + r;
        }
    }

    /// <summary>Test icin: islemci suresi (ms, kayan ortalama).</summary>
    public static float sure;

    HaritaBilgi h;
    CevreSeti set;
    Vector4[] hepsi;
    Hucre[] hucreler;
    Liste[][] gorunen, golge;           // [tur][lod]
    Liste kartlar;                      // Kur icinde kurulur: MaterialPropertyBlock alan baslaticisinda yaratilamaz
    readonly Liste[] kartGolge = new Liste[9];
    Vector4[] kare = new Vector4[4096];
    GraphicsBuffer tampon;
    Material bitkiMat, kartMat;
    readonly Plane[] pl = new Plane[6];
    static readonly int pOrnek = Shader.PropertyToID("_Ornek"), pBas = Shader.PropertyToID("_OrnekBas"), pLod = Shader.PropertyToID("_Lod"), pTon = Shader.PropertyToID("_TurTon"), pAyar = Shader.PropertyToID("_TurAyar"), pKapla = Shader.PropertyToID("_Kapla");

    public void Kur(HaritaBilgi hb)
    {
        h = hb;
        kartlar = new Liste();
        set = hb.set;
        if (!set)
        {
            Debug.LogWarning("Haritada cevre seti yok: " + hb.ad);
            return;
        }
        GenelDoku();
        var a = MacAyar.I;
        bool sefer = a.sefer != null && gameObject.scene.name != "Menu";
        Ortam.Uygula(sefer ? a.sefer.hava : -1, sefer ? a.sefer.gunSaati : -1, 0);
        gameObject.AddComponent<CimCizici>().Kur(hb);
        gameObject.AddComponent<EzmeHaritasi>().Kur(hb);
        gameObject.AddComponent<NefesSurucu>();
        Ayarlar.KameraAyarla(KameraTakip.I ? KameraTakip.I.kam : Camera.main);
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        OrnekleriDiz();
        ListeleriKur();
    }

    void GenelDoku()
    {
        Shader.SetGlobalTexture("_DS_Gurultu", set.gurultu2);
        if (!h.arazi || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        var td = h.arazi.terrainData;
        var o = h.arazi.transform.position;
        int n = td.heightmapResolution;
        float b = td.size.x * n / (n - 1f), yarim = .5f * td.size.x / (n - 1);
        Shader.SetGlobalTexture("_DS_YerYuk", td.heightmapTexture);
        Shader.SetGlobalVector("_DS_YerKutu", new Vector4(o.x - yarim, o.z - yarim, 1 / b, 1));
        Shader.SetGlobalVector("_DS_YerKot", new Vector4(o.y, td.size.y * 65535f / 32766f, 0, 0));
        h.arazi.materialTemplate = new Material(h.arazi.materialTemplate);
        h.arazi.materialTemplate.SetFloat("_CimUzak", Mathf.Max(30, Ayarlar.OtUzak));
    }

    void OrnekleriDiz()
    {
        var kova = new SortedDictionary<long, List<Vector4>>();
        foreach (var g in h.bitkiler)
        {
            int t = set.Bul(g.ad);
            if (t < 0)
            {
                Debug.LogWarning("Bitki turu yok: " + g.ad);
                continue;
            }
            foreach (var y in g.yer)
            {
                long k = ((long)(Mathf.FloorToInt(y.x / HUCRE) + 4096) << 40) | ((long)(Mathf.FloorToInt(y.z / HUCRE) + 4096) << 20) | (uint)t;
                if (!kova.TryGetValue(k, out var l)) kova[k] = l = new List<Vector4>();
                l.Add(y);
            }
        }
        var hep = new List<Vector4>();
        var hc = new List<Hucre>();
        foreach (var e in kova)
        {
            int t = (int)(e.Key & 0xFFFFF);
            var tur = set.turler[t];
            var b = new Bounds((Vector3)e.Value[0], Vector3.zero);
            foreach (var y in e.Value)
            {
                b.Encapsulate((Vector3)y + new Vector3(tur.yaricap, tur.boy * 1.05f, tur.yaricap) * y.w);
                b.Encapsulate((Vector3)y - new Vector3(tur.yaricap * y.w, .5f, tur.yaricap * y.w));
            }
            hc.Add(new Hucre { b = b, tur = t, bas = hep.Count, say = e.Value.Count });
            hep.AddRange(e.Value);
        }
        hepsi = hep.ToArray();
        hucreler = hc.ToArray();
    }

    void ListeleriKur()
    {
        int n = set.turler.Count;
        gorunen = new Liste[n][];
        golge = new Liste[n][];
        for (int t = 0; t < n; t++)
        {
            gorunen[t] = new Liste[set.turler[t].lod.Length];
            golge[t] = new Liste[set.turler[t].lod.Length];
            for (int l = 0; l < gorunen[t].Length; l++)
            {
                gorunen[t][l] = new Liste();
                golge[t][l] = new Liste();
            }
        }
        for (int i = 0; i < 9; i++) kartGolge[i] = new Liste();
        tampon = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AZAMI, 16);
        bitkiMat = new Material(set.bitki);
        kartMat = new Material(set.kart);
        bitkiMat.SetBuffer(pOrnek, tampon);
        kartMat.SetBuffer(pOrnek, tampon);
        var bilgi = new Vector4[32];
        var ton = new Vector4[32];
        foreach (var t in set.turler)
        {
            if (t.kart < 0 || t.kart >= 32) continue;
            bilgi[t.kart] = new Vector4(t.kartBoy, t.ayar.x, t.ayar.z, t.ayar.w);
            ton[t.kart] = t.ton.linear;
        }
        kartMat.SetVectorArray("_KartBilgi", bilgi);
        kartMat.SetVectorArray("_KartTon", ton);
    }

    void OnDestroy()
    {
        tampon?.Release();
        Destroy(bitkiMat);
        Destroy(kartMat);
        Shader.SetGlobalVector("_DS_YerKutu", Vector4.zero);
    }

    void LateUpdate()
    {
        if (hucreler == null) return;
        var c = KameraTakip.I ? KameraTakip.I.kam : Camera.main;
        if (!c) return;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        GeometryUtility.CalculateFrustumPlanes(c, pl);
        Topla(c.transform.position);
        Yukle(c);
        sure = Mathf.Lerp(sure, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency, .05f);
    }

    // ------------------------------------------------------------------ secim
    float d0, d1, d2, golgeSon, golgeYakin;
    const float PAY = 3;                // LOD gecis payi (m)

    void Topla(Vector3 k)
    {
        for (int t = 0; t < gorunen.Length; t++)
            for (int l = 0; l < gorunen[t].Length; l++)
            {
                gorunen[t][l].Bosalt();
                golge[t][l].Bosalt();
            }
        kartlar.Bosalt();
        for (int i = 0; i < 9; i++) kartGolge[i].Bosalt();
        float lk = Ayarlar.LodK;
        d0 = 30 * lk;
        d1 = 62 * lk;
        d2 = 112 * lk;
        golgeSon = Ayarlar.GolgeUzak;
        golgeYakin = Mathf.Min(golgeSon, 30 * lk);
        var gun = Ortam.durum.isikYon;
        var kayma = -gun * (16 / Mathf.Max(.2f, gun.y));    // golgenin uzandigi yon: ekran disindaki agacin golgesi gorunur kalsin
        for (int i = 0; i < hucreler.Length; i++)
        {
            ref var x = ref hucreler[i];
            var tur = set.turler[x.tur];
            float en = Mathf.Sqrt(x.b.SqrDistance(k));
            if (tur.kart < 0 && en > tur.son * lk) continue;
            bool gor = GeometryUtility.TestPlanesAABB(pl, x.b);
            bool golgeli = tur.golge && en < golgeSon;
            if (golgeli && !gor)
            {
                var g = x.b;
                g.Encapsulate(new Bounds(x.b.center + kayma, x.b.size));
                golgeli = GeometryUtility.TestPlanesAABB(pl, g);
            }
            if (gor) Gorunenler(ref x, tur, k, en, lk);
            if (golgeli) Golgeler(ref x, tur, k);
        }
    }

    void Gorunenler(ref Hucre x, CevreSeti.Tur tur, Vector3 k, float en, float lk)
    {
        int son = x.bas + x.say;
        if (tur.kart >= 0 && en > d2)
        {
            for (int i = x.bas; i < son; i++) KartEkle(kartlar, hepsi[i], tur);
            return;
        }
        var l = gorunen[x.tur];
        float uzak = tur.son * lk;
        for (int i = x.bas; i < son; i++)
        {
            ref var p = ref hepsi[i];
            float dx = p.x - k.x, dy = p.y - k.y, dz = p.z - k.z, u = Mathf.Sqrt(dx * dx + dy * dy + dz * dz), r = tur.boy * p.w;
            if (tur.kart < 0)
            {
                if (u > uzak + PAY) continue;
                l[l.Length > 1 && u > uzak * .5f ? 1 : 0].Ekle(p, r);
                continue;
            }
            if (u < d0 + PAY) l[0].Ekle(p, r);
            if (u > d0 - PAY && u < d1 + PAY && l.Length > 1) l[1].Ekle(p, r);
            if (u > d1 - PAY && u < d2 + PAY && l.Length > 2) l[2].Ekle(p, r);
            if (u > d2 - PAY) KartEkle(kartlar, p, tur);
        }
    }

    void Golgeler(ref Hucre x, CevreSeti.Tur tur, Vector3 k)
    {
        int son = x.bas + x.say;
        var l = golge[x.tur];
        for (int i = x.bas; i < son; i++)
        {
            ref var p = ref hepsi[i];
            float dx = p.x - k.x, dz = p.z - k.z, u = Mathf.Sqrt(dx * dx + dz * dz);
            if (u > golgeSon + 4) continue;
            if (tur.kart < 0)
            {
                if (u < 24) l[l.Length - 1].Ekle(p, tur.boy * p.w);
                continue;
            }
            if (u < golgeYakin) l[Mathf.Min(u < 12 ? 1 : 2, l.Length - 1)].Ekle(p, tur.boy * p.w);
            else KartEkle(kartGolge[(dx > golgeYakin * .6f ? 2 : dx < -golgeYakin * .6f ? 0 : 1) + (dz > golgeYakin * .6f ? 6 : dz < -golgeYakin * .6f ? 0 : 3)], p, tur);
        }
    }

    static void KartEkle(Liste l, Vector4 p, CevreSeti.Tur t)
    {
        float r = t.kartBoy * p.w;
        p.w += t.kart * 16;
        l.Ekle(p, r);
    }

    // ------------------------------------------------------------------ cizim
    int yazilan;

    int Yaz(Liste l)
    {
        int n = Mathf.Min(l.n, AZAMI - yazilan);
        if (n <= 0) return -1;
        if (yazilan + n > kare.Length) System.Array.Resize(ref kare, Mathf.Min(AZAMI, Mathf.Max(kare.Length * 2, yazilan + n)));
        System.Array.Copy(l.v, 0, kare, yazilan, n);
        l.n = n;
        int bas = yazilan;
        yazilan += n;
        return bas;
    }

    void Yukle(Camera c)
    {
        yazilan = 0;
        float kap = Ayarlar.Msaa > 1 ? 1 : 0;
        bitkiMat.SetFloat(pKapla, kap);
        kartMat.SetFloat(pKapla, kap);
        float lk = Ayarlar.LodK;
        for (int t = 0; t < gorunen.Length; t++)
        {
            var tur = set.turler[t];
            for (int l = 0; l < gorunen[t].Length; l++)
            {
                var a = gorunen[t][l];
                if (a.n > 0)
                {
                    var ara = tur.kart < 0 ? new Vector4(-9, tur.son * lk, PAY, tur.boy) : new Vector4(l == 0 ? -9 : l == 1 ? d0 : d1, l == 0 ? d0 : l == 1 ? d1 : d2, PAY, tur.boy);
                    Ciz(a, tur.lod[l], bitkiMat, tur, ara, ShadowCastingMode.Off, l == 0 ? 6 : l == 1 ? d0 : d1, c);
                }
                var g = golge[t][l];
                if (g.n > 0) Ciz(g, tur.lod[l], bitkiMat, tur, new Vector4(-9, 9999, 1, tur.boy), ShadowCastingMode.ShadowsOnly, 0, c);
            }
        }
        if (kartlar.n > 0) Ciz(kartlar, set.kartMesh, kartMat, null, new Vector4(d2, 0, PAY, 0), ShadowCastingMode.Off, d2, c);
        for (int i = 0; i < 9; i++)
            if (kartGolge[i].n > 0) Ciz(kartGolge[i], set.kartMesh, kartMat, null, new Vector4(-9, 9999, 1, 0), ShadowCastingMode.ShadowsOnly, 0, c);
        if (yazilan > 0) tampon.SetData(kare, 0, 0, yazilan);
    }

    void Ciz(Liste l, Mesh m, Material mat, CevreSeti.Tur tur, Vector4 lod, ShadowCastingMode golgeKip, float sira, Camera c)
    {
        int bas = Yaz(l);
        if (bas < 0) return;
        l.mpb.SetInt(pBas, bas);
        l.mpb.SetVector(pLod, lod);
        if (tur != null)
        {
            l.mpb.SetColor(pTon, tur.ton);
            l.mpb.SetVector(pAyar, tur.ayar);
        }
        var b = new Bounds();
        b.SetMinMax(l.min, l.max);
        if (golgeKip == ShadowCastingMode.Off)
        {
            // yakindan uzaga siralansin: sinir kutusunun merkezi LOD uzakligina konur (elemeyi zaten biz yaptik)
            b.center = c.transform.position + c.transform.forward * Mathf.Max(1, sira);
            b.size = Vector3.one * 4000;
        }
        var r = new RenderParams(mat) { matProps = l.mpb, worldBounds = b, shadowCastingMode = golgeKip, receiveShadows = true, camera = c };
        Graphics.RenderMeshPrimitives(r, m, 0, l.n);
    }
}
