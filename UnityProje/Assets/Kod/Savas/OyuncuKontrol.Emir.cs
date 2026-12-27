using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Ordu emirleri: birlik secimi, takip/hucum/koru/cekil, yere isaretleme, duzenler, komuta ekrani ve yuva halkalari.</summary>
public partial class OyuncuKontrol
{
    public static readonly Sinif[] SecSira = { Sinif.HafifPiyade, Sinif.AgirPiyade, Sinif.Mizrakli, Sinif.Okcu, Sinif.Suvari };
    static readonly Tus[] SecTus = { Tus.Birlik1, Tus.Birlik2, Tus.Birlik3, Tus.Birlik4, Tus.Birlik5 };
    static readonly Sinif[] HatSira = { Sinif.AtliOkcu, Sinif.HafifPiyade, Sinif.AgirPiyade, Sinif.Mizrakli, Sinif.Suvari };
    const int HalkaAzami = 220;

    public Vector3 isaretNokta;
    public float isaretYon;
    public bool isaretGecerli;
    public readonly List<GameObject> halkalar = new List<GameObject>();

    GameObject isaret;
    Vector3 surukBas;
    bool suruk;
    float gosterT, isaretT;
    readonly List<Vector2> yuvaL = new List<Vector2>(64);

    public IEnumerable<Birlik> Secili => sv.ordular[0].birlikler.Where(b => b.Sayi > 0 && b.secili);

    // ---------------------------------------------------------------- isaret modeli
    void IsaretKur()
    {
        isaret = new GameObject("Isaret");
        var q = HalkaYarat(2.6f);
        q.transform.SetParent(isaret.transform, false);
        q.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var b = new GameObject("direk");
        b.transform.SetParent(isaret.transform, false);
        b.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya("bayrak_direk");
        b.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
        b.transform.localScale = new Vector3(1, .6f, 1);
        var f = SancakUret.Bez(sv.ordular[0].sancak, 1.3f, 1, isaret.transform);
        f.transform.localPosition = new Vector3(0, 3.8f, 0);
        isaret.SetActive(false);
    }

    static GameObject HalkaYarat(float boy)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.GetComponent<MeshRenderer>().sharedMaterial = Varliklar.I.halkaMat;
        q.transform.localScale = Vector3.one * boy;
        return q;
    }

    // ---------------------------------------------------------------- tuslar
    void Emirler(Mouse f, float dt)
    {
        bool ordusuz = sv.DuelloMu || sv.KarTopuMu;
        bool q = TusAyar.Basili(Tus.Komuta) && sv.asama == Savas.Asama.Savas && !ordusuz;
        if (q != komutaEkrani)
        {
            komutaEkrani = q;
            Time.timeScale = q ? .22f : 1;
            Imlec(!q);
            suruk = false;
        }
        istatistik = TusAyar.Basili(Tus.Istatistik);
        if (ordusuz) return;
        SecimTuslari();
        if (sv.asama == Savas.Asama.Bitti) return;
        EmirTuslari();
        Isaretle(f);
        gosterT -= dt;
        IsaretGuncelle();
    }

    void SecimTuslari()
    {
        for (int i = 0; i < SecTus.Length; i++)
        {
            if (TusAyar.Basildi(SecTus[i])) Sec(i, TusAyar.Basili(Tus.Kos) && komutaEkrani || TusAyar.Basili(Tus.Yavas));
        }
        if (!TusAyar.Basildi(Tus.BirlikHepsi)) return;
        foreach (var b in sv.ordular[0].birlikler) b.secili = true;
        gosterT = 3;
        Ses.Cal2("tik", .5f);
    }

    void EmirTuslari()
    {
        if (TusAyar.Basildi(Tus.Takip)) Ver(Emir.Takip);
        if (TusAyar.Basildi(Tus.Hucum)) Ver(Emir.Hucum);
        if (TusAyar.Basildi(Tus.Koru)) Ver(Emir.Koru);
        if (TusAyar.Basildi(Tus.Cekil)) Ver(Emir.Cekil);
        if (TusAyar.Basildi(Tus.Ates)) AtesDegistir();
        if (TusAyar.Basildi(Tus.DuzenSaf)) DuzenVer(Duzen.Saf);
        if (TusAyar.Basildi(Tus.DuzenKalkan)) DuzenVer(Duzen.Kalkan);
        if (TusAyar.Basildi(Tus.DuzenKama)) DuzenVer(Duzen.Kama);
        if (TusAyar.Basildi(Tus.DuzenGenis)) DuzenVer(Duzen.Genis);
    }

    /// <summary>F4 basiliyken nisangahin, komuta ekraninda farenin gosterdigi yer; surukleyerek yon verilir.</summary>
    void Isaretle(Mouse f)
    {
        isaretKip = TusAyar.Basili(Tus.Ilerle) || komutaEkrani;
        if (isaretKip)
        {
            var kt = KameraTakip.I;
            Ray r = komutaEkrani ? kt.kam.ScreenPointToRay(f.position.ReadValue()) : new Ray(kt.transform.position, kt.transform.forward);
            isaretGecerli = Physics.Raycast(r, out var h, 400, Savas.DuvarMaske) && h.normal.y > .5f;
            if (isaretGecerli)
            {
                if (!suruk)
                {
                    isaretNokta = h.point;
                    isaretYon = kSapma;
                }
                else if (Geo.DuzKare(h.point, surukBas) > 4) isaretYon = Birlik.Aci(h.point - surukBas);
            }
            if (komutaEkrani && isaretGecerli && !SavasArayuz.FareArayuzde) Surukle(f);
            if (!f.leftButton.isPressed) suruk = false;
        }
        if (TusAyar.Birakildi(Tus.Ilerle) && isaretGecerli) Ver(Emir.Ilerle, isaretNokta, isaretYon);
    }

    void Surukle(Mouse f)
    {
        if (f.leftButton.wasPressedThisFrame)
        {
            suruk = true;
            surukBas = isaretNokta;
        }
        if (!f.leftButton.wasReleasedThisFrame || !suruk) return;
        Ver(Emir.Ilerle, isaretNokta, isaretYon);
        suruk = false;
    }

    // ---------------------------------------------------------------- secim
    static bool SiraUyar(Birlik b, int i) => i == 4 ? b.atliBirlik || b.sinif == Sinif.Suvari || b.sinif == Sinif.AtliOkcu : b.sinif == SecSira[i];

    public void Sec(int i, bool ekle)
    {
        var bl = sv.ordular[0].birlikler;
        if (!bl.Any(b => b.Sayi > 0 && SiraUyar(b, i))) return;
        foreach (var b in bl)
        {
            bool u = SiraUyar(b, i);
            if (!ekle) b.secili = u;
            else if (u) b.secili = !b.secili;
        }
        gosterT = 3;
        Ses.Cal2("tik", .5f);
    }

    public void SecBirlik(Birlik b, bool ekle)
    {
        if (ekle) b.secili = !b.secili;
        else
        {
            bool tek = Secili.Count() == 1 && b.secili;
            foreach (var x in sv.ordular[0].birlikler) x.secili = tek || x == b;
        }
        gosterT = 3;
        Ses.Cal2("tik", .5f);
    }

    static string AdSec(List<Birlik> l, Savas sv)
    {
        int tum = sv.ordular[0].birlikler.Count(b => b.Sayi > 0);
        return l.Count == tum ? "Bütün ordu" : string.Join(", ", l.Select(b => b.ad));
    }

    // ---------------------------------------------------------------- emir verme
    public void Ver(Emir e, Vector3? n = null, float? y = null)
    {
        var s = Secili.ToList();
        if (s.Count == 0)
        {
            sv.Bildir("Önce bir birlik seç (5-9, 0: hepsi).", 2);
            return;
        }
        if (sv.asama == Savas.Asama.Kurulum) sv.Basla();
        if (e == Emir.Ilerle && n.HasValue && s.Count > 1) HatKur(s, n.Value, y);
        else
        {
            foreach (var b in s)
            {
                bool gorevde = e == Emir.Hucum || e == Emir.Koru && sv.KusatmaMi && !sv.ayar.oyuncuSaldiran;
                b.ozelYol = !gorevde;
                b.EmirVer(e, n.HasValue ? Birlik.Sinirla(n.Value) : (Vector3?)null, y);
            }
        }
        if (p && p.Canli) p.Gosteri("emir");
        Ses.Cal2(EmirSesi(e), .75f);
        StartCoroutine(Yanit(s));
        sv.Bildir($"{AdSec(s, sv)}: {Birlik.EmirAd[(int)e]}!", 3);
        gosterT = 4;
    }

    static string EmirSesi(Emir e)
    {
        switch (e)
        {
            case Emir.Hucum: return "boru_hucum";
            case Emir.Takip: return "boru_takip";
            case Emir.Cekil: return "boru_cekil";
            case Emir.Koru: return "boru_dur";
            default: return "boru_ilerle";
        }
    }

    /// <summary>Birden cok birlik isaretlenen yerde yan yana hat kurar; okcular arkaya gecer.</summary>
    void HatKur(List<Birlik> s, Vector3 n, float? y)
    {
        Quaternion q = Quaternion.Euler(0, y ?? 0, 0);
        var hat = s.Where(b => b.sinif != Sinif.Okcu).ToList();
        float top = hat.Sum(b => b.Genislik) + 3 * Mathf.Max(0, hat.Count - 1);
        float x = -top / 2;
        foreach (var c in HatSira)
        {
            foreach (var b in hat)
            {
                if (b.sinif != c) continue;
                float g = b.Genislik;
                b.ozelYol = true;
                b.EmirVer(Emir.Ilerle, Birlik.Sinirla(n + q * new Vector3(x + g / 2, 0, b.atliBirlik ? -4 : 0)), y);
                x += g + 3;
            }
        }
        int ok = 0;
        foreach (var b in s)
        {
            if (b.sinif != Sinif.Okcu) continue;
            b.ozelYol = true;
            b.EmirVer(Emir.Ilerle, Birlik.Sinirla(n + q * new Vector3(0, 0, -9 - ok++ * 5)), y);
        }
    }

    /// <summary>Emri alan birliklerden birkac asker sesle karsilik verir.</summary>
    static IEnumerator Yanit(List<Birlik> s)
    {
        yield return new WaitForSeconds(.55f);
        for (int i = 0; i < Mathf.Min(3, s.Count); i++)
        {
            for (int k = 0; k < 3 && s[i].Sayi > 0; k++)
            {
                var u = s[i].uye[Random.Range(0, s[i].uye.Count)];
                Ses.Cal("yanit", u.Konum + Vector3.up * 1.6f, .8f, Random.Range(.88f, 1.12f));
                yield return new WaitForSeconds(.10f);
            }
        }
    }

    public void DuzenVer(Duzen d)
    {
        var s = Secili.ToList();
        foreach (var b in s) b.DuzenVer(d);
        if (s.Count == 0) return;
        Ses.Cal2("boru_duzen", .6f);
        sv.Bildir($"{AdSec(s, sv)}: {Birlik.DuzenAd[(int)d]}", 3);
        gosterT = 4;
    }

    public void AtesDegistir()
    {
        var s = Secili.Where(b => b.uye.Any(u => u.silahlar.Any(x => x.Menzilli))).ToList();
        if (s.Count == 0) s = sv.ordular[0].birlikler.Where(b => b.sinif == Sinif.Okcu || b.sinif == Sinif.AtliOkcu).ToList();
        bool ac = s.Any(b => !b.ates);
        foreach (var b in s) b.ates = ac;
        Ses.Cal2(ac ? "boru_ates" : "boru_ateskes", .7f);
        sv.Bildir(ac ? "Ateş serbest!" : "Ateşi kes!", 3);
    }

    // ---------------------------------------------------------------- yer isareti ve yuva halkalari
    void IsaretGuncelle()
    {
        if (!isaret) return;
        bool g = isaretKip && isaretGecerli;
        if (isaret.activeSelf != g) isaret.SetActive(g);
        if (g) IsaretiKoy();
        bool goster = g || gosterT > 0 && !otomatik;
        isaretT -= Time.unscaledDeltaTime;
        if (goster && isaretT > 0 && !g) return;
        isaretT = .1f;
        int n = 0;
        if (goster) n = HalkalariDiz(g);
        for (int i = n; i < halkalar.Count; i++)
        {
            if (halkalar[i].activeSelf) halkalar[i].SetActive(false);
        }
    }

    void IsaretiKoy()
    {
        isaret.transform.SetPositionAndRotation(isaretNokta + Vector3.up * .08f, Quaternion.Euler(0, isaretYon, 0));
        if (Physics.Raycast(isaretNokta + Vector3.up * 2, Vector3.down, out var ih, 5, Savas.DuvarMaske))
            isaret.transform.GetChild(0).rotation = Quaternion.LookRotation(-ih.normal, isaret.transform.forward);
    }

    int HalkalariDiz(bool isaretli)
    {
        int secili = 0;
        var bl = sv.ordular[0].birlikler;
        for (int i = 0; i < bl.Count; i++)
        {
            if (bl[i].Sayi > 0 && bl[i].secili) secili++;
        }
        if (isaretli && secili > 1) return 0;
        int n = 0;
        for (int i = 0; i < bl.Count; i++)
        {
            var b = bl[i];
            if (b.Sayi == 0 || !b.secili) continue;
            Birlik.YuvaYaz(b.Sayi, b.duzen, b.Aralik, b.atliBirlik, yuvaL);
            n = HalkaKoy(n, isaretli ? isaretNokta : b.capa, isaretli ? isaretYon : b.yon);
        }
        return n;
    }

    int HalkaKoy(int n, Vector3 c, float yn)
    {
        Quaternion q = Quaternion.Euler(0, yn, 0);
        for (int i = 0; i < yuvaL.Count && n < HalkaAzami; i++)
        {
            if (n >= halkalar.Count) halkalar.Add(HalkaYarat(.6f));
            Vector3 p0 = c + q * new Vector3(yuvaL[i].x, 0, yuvaL[i].y);
            if (!SavasZemin.Zemin(p0 + Vector3.up * 5, 14, out var z)) continue;
            var h = halkalar[n++];
            if (!h.activeSelf) h.SetActive(true);
            h.transform.SetPositionAndRotation(z + Vector3.up * .10f, Quaternion.Euler(90, yn, 0));
        }
        return n;
    }
}
