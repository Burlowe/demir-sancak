using System.Collections.Generic;
using UnityEngine;

/// <summary>Yilbasi temasi: kar ortusu, suslemeler, kardan adamlar, kar topu. Ayarlardan acilip kapanir. Yerlestirme: YilbasiSus (savas/menu), YilbasiHarita (sefer haritasi).</summary>
public static class Yilbasi
{
    static int acik = -1;
    static YilbasiSahne sahne;
    static HaritaBilgi sonHarita;
    static DunyaGorunum sonDunya;

    /// <summary>Tema acik mi (varsayilan acik). Test calismasinda -yilbasi 0|1 bayragi gecerlidir.</summary>
    public static bool Acik
    {
        get { if (acik < 0) acik = Ayarlar.testte ? Bayrak() : PlayerPrefs.GetInt("yilbasi", 1); return acik == 1; }
        set
        {
            bool once = Acik;
            acik = value ? 1 : 0;
            if (!Ayarlar.testte) { PlayerPrefs.SetInt("yilbasi", acik); PlayerPrefs.Save(); }
            Shader.SetGlobalFloat("_DS_Kar", KarOrtu);
            if (once != value) Yenile();
        }
    }

    static int Bayrak()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < a.Length; i++) if (a[i] == "-yilbasi") return a[i + 1] == "1" ? 1 : 0;
        return 0;
    }

    /// <summary>Temanin istedigi kar ortusu (0-1): butun yuzey golgelendiricileri _DS_Kar'i okur.</summary>
    public static float KarOrtu => Acik ? .8f : 0;

    /// <summary>Suslerin kok nesnesi (tema kapaliysa null).</summary>
    public static YilbasiSahne Sahne => sahne;

    /// <summary>Savas, menu ya da talim sahnesi acilinca suslemeleri yerlestirir.</summary>
    public static void SahneSusle(HaritaBilgi h)
    {
        Kaldir();
        sonHarita = h;
        sonDunya = null;
        if (!Acik || !h || !YilbasiVarlik.I) return;
        sahne = new GameObject("Yilbasi").AddComponent<YilbasiSahne>();
        sahne.harita = h;
        YilbasiEfekt.Kur(sahne.transform);
        YilbasiSus.gecissiz = false;
        var kr = System.Diagnostics.Stopwatch.StartNew();
        try { YilbasiSahneKur.Kur(h, sahne); }
        catch (System.Exception e) { Debug.LogException(e); }          // susleme hatasi savasi engellemesin
        if (Ayarlar.testte) Debug.Log($"TEST yilbasi kurulum {kr.ElapsedMilliseconds} ms");
    }

    /// <summary>Sefer haritasi acilinca sehir ve koyleri susler.</summary>
    public static void HaritaSusle(DunyaGorunum g)
    {
        Kaldir();
        sonDunya = g;
        sonHarita = null;
        if (!Acik || !g || !YilbasiVarlik.I) return;
        sahne = new GameObject("Yilbasi").AddComponent<YilbasiSahne>();
        YilbasiEfekt.Kur(sahne.transform);
        YilbasiSus.gecissiz = true;
        try { YilbasiHarita.Kur(g, sahne); }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    /// <summary>Butun susleri kaldirir (tema kapaninca).</summary>
    public static void Kaldir()
    {
        if (sahne)
        {
            foreach (var g in sahne.disari) if (g) Object.Destroy(g);
            Object.Destroy(sahne.gameObject);
        }
        sahne = null;
    }

    static void Yenile()
    {
        if (!Acik) { Kaldir(); return; }
        if (sonDunya) HaritaSusle(sonDunya);
        else if (sonHarita) SahneSusle(sonHarita);
    }

    /// <summary>Ok, kar topu ya da kilic bir carpistiriciya degince cagrilir. Kardan adam ya da agacsa kar sacar ve true doner.</summary>
    public static bool Isabet(Collider c, Vector3 p, Vector3 yon, float siddet = 1)
    {
        if (!c || !sahne) return false;
        var n = c.GetComponentInParent<YilbasiNesne>();
        if (!n) return false;
        n.Vuruldu(p, yon, siddet);
        return true;
    }

    /// <summary>Mermi yolunun (a-b) degdigi kardan adam ya da cam. Bulursa oran (0-1) ve nesneyi verir; darbe icin nesne.Vuruldu cagrilir.</summary>
    public static bool MermiKes(Vector3 a, Vector3 b, float azami, out float oran, out YilbasiNesne nesne)
    {
        if (sahne) return YilbasiNesne.Kes(a, b, azami, out oran, out nesne);
        oran = azami;
        nesne = null;
        return false;
    }

    /// <summary>Kar topu patlamasi (goruntu): kar tozu + topaklar.</summary>
    public static void KarPatlat(Vector3 p, Vector3 yon, float g = 1) => YilbasiEfekt.Patlat(p, yon, g);

    /// <summary>Kar siperi kurar (Kar Topu Savasi modu). tip: "a" duz 2.4 m, "b" ceyrek daire, "c" mazgalli + flama. Carpistiricisi ve NavMesh engeli vardir.</summary>
    public static GameObject KarSiperi(string tip, Vector3 p, float yon, Transform kok = null)
    {
        var g = YilbasiSus.Koy("kar_siper_" + tip, YilbasiYer.Yere(p), yon, 1, kok ? kok : sahne ? sahne.transform : null);
        if (!g) return null;
        g.layer = 9;
        g.AddComponent<MeshCollider>().sharedMesh = YilbasiVarlik.I.Al("kar_siper_" + tip).lod[^1];
        var o = g.AddComponent<UnityEngine.AI.NavMeshObstacle>();
        o.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
        var b = YilbasiVarlik.I.Al("kar_siper_" + tip).lod[0].bounds;
        o.center = b.center;
        o.size = b.size * .92f;
        o.carving = true;
        return g;
    }

    /// <summary>Tema aciksa askerlerin ucte birine atki verir (karakter gorevi "ek_atki" parcasini urettiyse).</summary>
    public static void AtkiEkle(List<string> parcalar, int tohum)
    {
        if (!Acik || Mathf.Abs(tohum) % 3 != 0 || parcalar.Contains("ek_pelerin") || Varliklar.I.insan.Bul("ek_atki") == null) return;
        parcalar.Add("ek_atki");
    }

    static readonly HashSet<string> sesVar = new HashSet<string>(), sesYok = new HashSet<string>();

    /// <summary>Ses varsa calar (yoksa sessizce gecer).</summary>
    public static void SesCal(string ad, Vector3 p, float g, float ton = 1)
    {
        if (SesVar(ad)) Ses.Cal(ad, p, g, ton);
    }

    /// <summary>Ses kutukte var mi (sonuc saklanir; olmayan ses gunlugu doldurmasin).</summary>
    public static bool SesVar(string ad)
    {
        if (sesVar.Contains(ad)) return true;
        if (sesYok.Contains(ad)) return false;
        bool v = Varliklar.I.Ses(ad);
        (v ? sesVar : sesYok).Add(ad);
        return v;
    }
}
