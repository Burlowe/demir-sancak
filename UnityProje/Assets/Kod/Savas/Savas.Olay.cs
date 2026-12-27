using System.Collections.Generic;
using UnityEngine;

/// <summary>Savas olaylari: olum, kacis, bozgun, bildirimler, oyuncunun vurus geri bildirimi, cevreye vurus, gulle.</summary>
public partial class Savas
{
    static readonly List<Savasci> yk = new List<Savasci>(64);
    static readonly Collider[] cl = new Collider[24];

    public int[] oyVurus = new int[3];
    public float enUzunAtis;
    public int seri;
    public int engelTam;
    /// <summary>Oyuncunun kirdigi durus ve karsi kesme sayilari (istatistik).</summary>
    [System.NonSerialized] public int durusKiran, karsiKesen, namluCarpan;

    float seriT, siddet, kacBil = -99;

    void OlayAdim(float dt)
    {
        seriT -= dt;
        if (seriT < 0) seri = 0;
        siddet = Mathf.MoveTowards(siddet, 0, dt * .5f);
        Ses.SavasSiddet(DuelloMu || KarTopuMu ? 0 : Mathf.Clamp01(siddet / 6));
    }

    // ---------------------------------------------------------------- dusenler, kacanlar
    public void Oldu(Savasci s, Savasci v, bool sancakli)
    {
        var o = ordular[s.takim];
        o.olen++;
        o.olenS[(int)s.birim.sinif]++;
        kayit?.Dustu(s, v);
        siddet += 1.2f;
        if (v)
        {
            v.oldurme++;
            ordular[v.takim].oldurenS[(int)v.birim.sinif]++;
            if (v.oyuncu) SeriArt();
        }
        arayuz?.OlumEkle(v, s);
        if (!KarTopuMu)
        {
            SavasMoral.Dustu(s, v);
            if (sancakli || o.sancaktar == s) o.SancakDustu(s.Konum);
            if (o.komutan == s) KomutanDustu(o, s);
        }
        if (s.oyuncu) kontrol.OyuncuOldu();
    }

    void SeriArt()
    {
        seri++;
        seriT = 6;
        if (seri == 3) Bildir("Üçlü vuruş!", 0);
        else if (seri == 5) Bildir("Durdurulamıyorsun!", 0);
    }

    void KomutanDustu(Ordu o, Savasci s)
    {
        SavasMoral.KomutanDustu(o, s.oyuncu);
        o.yz?.KomutanDustu();
        if (DuelloMu) return;
        if (s.oyuncu) Bildir("Yaralanıp düştün!", 1);
        else Bildir(s.takim == 1 ? $"{s.ad} düştü! Düşman komutansız kaldı." : "Komutanımız düştü!", s.takim == 1 ? 0 : 1);
    }

    public void AtOldu(Binek b, Savasci v)
    {
        if (v) v.moral = Mathf.Min(100, v.moral + 4);
    }

    public void Kacis(Savasci s, bool ac)
    {
        if (!ac || Time.time - kacBil < 14) return;
        kacBil = Time.time;
        Bildir(s.takim == 1 ? "Düşman askerleri kaçmaya başladı!" : "Bazı askerlerimiz kaçıyor!", s.takim == 1 ? 0 : 1);
    }

    public void BirlikBozuldu(Birlik b)
    {
        string ad = b.ad.Replace(" II", "");
        Bildir(b.ordu.takim == 1 ? $"Düşmanın {ad} birliği bozuldu!" : $"{ad} birliğimiz bozuldu!", b.ordu.takim == 1 ? 0 : 1);
        Ses.Cal("bozgun", b.merkez, .8f);
    }

    /// <summary>Bir birlik yandan ya da arkadan basildi (test sayaci: taraf basina).</summary>
    [System.NonSerialized] public int[] yanBaskin = new int[2];

    float baskinBil = -99;

    public void YanBaskini(Birlik b)
    {
        yanBaskin[1 - b.ordu.takim]++;
        if (Time.time - baskinBil < 12) return;
        baskinBil = Time.time;
        string ad = b.ad.Replace(" II", "");
        Bildir(b.ordu.takim == 1 ? $"Düşmanın {ad} birliğini yandan bastık!" : $"{ad} birliğimiz yandan basıldı!", b.ordu.takim == 1 ? 0 : 1);
    }

    public void BirlikToparlandi(Birlik b)
    {
        string ad = b.ad.Replace(" II", "");
        Bildir(b.ordu.takim == 1 ? $"Düşmanın {ad} birliği toparlandı." : $"{ad} birliğimiz toparlandı!", b.ordu.takim == 1 ? 2 : 0);
    }

    /// <summary>Asker savas alanini terk etti.</summary>
    public void Kacti(Savasci s)
    {
        if (s.kacti) return;
        kayit?.Kacti(s);
        s.kacti = true;
        ordular[s.takim].kacan++;
        if (s.binek)
        {
            atlar.Remove(s.binek);
            Destroy(s.binek.gameObject);
        }
        s.gameObject.SetActive(false);
    }

    public Vector3 KacisNokta(Savasci s)
    {
        if (KusatmaMi) return kusatma.KacisNokta(s);
        Vector3 y = ordular[s.takim].usYon;
        return SinirIci(s.Konum + y * 80, -4);
    }

    // ---------------------------------------------------------------- bildirim
    string sonB;
    float sonBT;

    /// <summary>renk: 0 iyi, 1 kotu, 2 bilgi, 3 emir.</summary>
    public void Bildir(string m, int renk)
    {
        if (m == sonB && Time.time - sonBT < 9) return;
        sonB = m;
        sonBT = Time.time;
        arayuz?.Bildir(m, renk);
        if (OtoTest.Acik && OtoTest.Ayrintili) Debug.Log($"TEST [{sure:F0}s] {m}");
    }

    // ---------------------------------------------------------------- oyuncu geri bildirimi
    public void OyuncuVurdu(float d, bool kafa, float mesafe = 0)
    {
        oyVurus[0]++;
        if (mesafe > enUzunAtis) enUzunAtis = mesafe;
        arayuz?.VurusIsareti(d, kafa, mesafe);
        KameraTakip.Sars(.14f);
    }

    public void OyuncuKarVurdu(Savasci h, bool kafa)
    {
        oyVurus[0]++;
        arayuz?.VurusIsareti(KarTopuMu ? 25 : 1, kafa, 0);
    }

    public void OyuncuEngellendi()
    {
        oyVurus[1]++;
        arayuz?.Engellendi();
        KameraTakip.Sars(.22f);
    }

    public void OyuncuEngelledi(bool tam, Vector3 yon = default)
    {
        oyVurus[2]++;
        if (tam) engelTam++;
        arayuz?.Engelledi(tam);
        KameraTakip.Sars(tam ? .18f : .28f);
        KameraTakip.Tekme(yon, tam ? .25f : .5f);
    }

    public void OyuncuYaralandi(float d, Vector3 p) => arayuz?.Yara(d, p);
    public void AtYaralandi() => arayuz?.AtYara();

    /// <summary>Durusu tukenen savasci sendeledi.</summary>
    public void DengeKirildi(Savasci s, Savasci v)
    {
        if (s.uzaklik < 40)
        {
            Ses.Cal("savun_kir", s.Konum + Vector3.up * 1.2f, 1);
            Efekt.Kivilcim(s.Konum + Vector3.up * 1.3f, Vector3.up, 10);
        }
        if (s.oyuncu)
        {
            Bildir("Savunman kırıldı!", 1);
            KameraTakip.Sars(.6f);
        }
        else if (v && v.oyuncu)
        {
            durusKiran++;
            Bildir("Rakibin duruşunu kırdın!", 0);
        }
    }

    public void KarsiKesme(Savasci s, Savasci v)
    {
        if (s.oyuncu)
        {
            karsiKesen++;
            Bildir("Karşı kesme!", 0);
            arayuz?.Engelledi(true);
        }
        if (s.oyuncu || v.oyuncu) KameraTakip.Sars(.3f);
    }

    public void NamluCarpti(Vector3 p) => KameraTakip.Sars(.3f);

    // ---------------------------------------------------------------- cevre
    public void CevreVur(RaycastHit h, Savasci s, float d)
    {
        var k = h.collider.GetComponentInParent<Kapi>();
        if (k && kusatma && kusatma.KapiDusman(s.takim)) k.Vur(d * (s.kim.kalkanK > 1.5f ? 1.6f : .8f), h.point);
        if (h.rigidbody) h.rigidbody.AddForceAtPosition((h.point - s.Konum).normalized * (d * .8f), h.point, ForceMode.Impulse);
    }

    public void EsyaIt(Vector3 p, Vector3 g, float r)
    {
        int n = Physics.OverlapSphereNonAlloc(p, r, cl, 1 << 11);
        for (int i = 0; i < n; i++)
        {
            if (cl[i].attachedRigidbody) cl[i].attachedRigidbody.AddForceAtPosition(g * 3, p, ForceMode.Impulse);
        }
    }

    public void GullePatla(Vector3 p, int takim, float d)
    {
        Efekt.Patlama(p);
        Ses.Cal("gulle", p, 1);
        if (KameraTakip.I && Vector3.Distance(p, KameraTakip.I.transform.position) < 30) KameraTakip.Sars(.8f);
        var l = new List<Savasci>();
        izgara.Ara(p, 4.2f, l);
        foreach (var s in l)
        {
            if (s.takim == takim) continue;
            float m = Vector3.Distance(s.Konum, p);
            Vector3 y = (s.Konum - p).normalized;
            s.HasarAl(d * Mathf.Clamp01(1.25f - m / 4.2f), null, Bolge.Govde, s.Konum + Vector3.up, y, HasarTur.Ezici, 0);
            if (s.Canli) s.Devril(y * 6 + Vector3.up);
        }
        EsyaIt(p, Vector3.up * 4, 4);
        if (kusatma) kusatma.GulleVurdu(p, takim);
    }
}
