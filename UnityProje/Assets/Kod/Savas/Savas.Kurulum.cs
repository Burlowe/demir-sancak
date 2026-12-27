using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Ordularin kurulmasi: hizli savas ayarindan ya da seferden gelen yiginlardan birlikler, sancaktar, komutan, takviye.</summary>
public partial class Savas
{
    /// <summary>Kurulacak tek asker: savas tanimi ve (varsa) sefer turu.</summary>
    struct AskerKaydi
    {
        public BirimT b;
        public string tip;
    }

    /// <summary>Birliklerin us noktasina gore yeri: yana sira ve geri uzaklik.</summary>
    static readonly (Sinif s, float x, float z)[] Dizilis = {
        (Sinif.AgirPiyade, 0, 0), (Sinif.Mizrakli, 1, -1), (Sinif.HafifPiyade, -1, -1),
        (Sinif.Okcu, 0, -11), (Sinif.Suvari, 2, -5), (Sinif.AtliOkcu, -2, -5) };

    const int BirlikBol = 42, AzamiKart = 8;

    int tohumNo;

    public void Kur(HaritaBilgi h, MacAyar a)
    {
        harita = h;
        ayar = a;
        HavaKur(a.sefer != null ? a.sefer.hava : 0);
        SavasZemin.Kur(h);
        izgara.Alan(h.merkez, h.yaricap);
        Efekt.Kur();
        Efekt.tozRenk = h.tozRenk;
        OrdulariHazirla(h, a);
        if (a.sefer != null) SeferHazirla(a.sefer);
        if (KusatmaMi)
        {
            kusatma = gameObject.AddComponent<Kusatma>();
            kusatma.Hazirla(this);
        }
        if (KarTopuMu) KarTopuKur();
        else if (DuelloMu) DuelloKur();
        else
        {
            OrduKur(0);
            OrduKur(1);
        }
        ilkOyuncu = oyuncu;
        for (int t = 0; t < 2; t++)
        {
            ordular[t].sancakIlk = ordular[t].sancaktar;
            ordular[t].komutanIlk = ordular[t].komutan;
        }
        HedefKur();
        if (!DuelloMu && !KusatmaMi && !KarTopuMu) ordular[1].yz = new KomutanYZ(ordular[1]);
        if (KusatmaMi) kusatma.Yerlestir();
        kontrol = gameObject.AddComponent<OyuncuKontrol>();
        kontrol.Kur(this);
        izgara.Kur(hepsi);
        foreach (var o in ordular)
        {
            foreach (var b in o.birlikler) b.Diz(true);
        }
    }

    void OrdulariHazirla(HaritaBilgi h, MacAyar a)
    {
        for (int t = 0; t < 2; t++)
        {
            int kr = a.kr[t];
            ordular[t] = new Ordu { takim = t, kr = kr, sancak = Ordu.KulturSancagi(kr), ad = Tanimlar.KrallikAd[kr] };
        }
        ordular[0].dusman = ordular[1];
        ordular[1].dusman = ordular[0];
        bool ters = KusatmaMi && !a.oyuncuSaldiran;
        Transform u0 = ters ? h.us1 : h.us0;
        Transform u1 = ters ? h.us0 : h.us1;
        ordular[0].us = u0.position;
        ordular[1].us = u1.position;
        Vector3 y = Geo.Duz(u1.position - u0.position).normalized;
        ordular[0].usYon = -y;
        ordular[1].usYon = y;
    }

    // ---------------------------------------------------------------- tek asker
    /// <summary>En yakin yurunebilir toprak. Cati ve cadir tepesi de yurunebilir sayildigindan nokta arazi yuksekligiyle karsilastirilir.</summary>
    static Vector3 YereIndir(Vector3 p)
    {
        if (SavasZemin.Hazir)
        {
            for (int halka = 0; halka <= 14; halka++)
            {
                int n = halka == 0 ? 1 : 8 + halka;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n + halka * .7f;
                    float x = p.x + Mathf.Sin(a) * halka;
                    float z = p.z + Mathf.Cos(a) * halka;
                    float y = SavasZemin.Yukseklik(x, z);
                    if (!NavMesh.SamplePosition(new Vector3(x, y, z), out var h, .7f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - y) > .6f) continue;
                    var q = h.position;
                    return SavasZemin.Zemin(q + Vector3.up * .9f, 2, out var yer) ? yer : q;
                }
            }
        }
        if (NavMesh.SamplePosition(p, out var nh, 12, NavMesh.AllAreas)) p = nh.position;
        return SavasZemin.Zemin(p + Vector3.up * 1.2f, 12, out var z2) ? z2 : p;
    }

    public Savasci Ekle(BirimT b, int t, Vector3 p, float y, Birlik bl, DonanimSecimi d = null, string tip = null, YetenekEtki etki = null)
    {
        p = YereIndir(p);
        var o = ordular[t];
        var s = Savasci.Yarat(b, t, tohumNo++ * 7 + t * 1000 + 3, p, y, d, o.sancak, etki);
        s.seferTip = tip;
        hepsi.Add(s);
        o.hepsi.Add(s);
        o.bas++;
        o.basS[(int)b.sinif]++;
        if (tip != null) kayit?.Girdi(s);
        s.birlik = bl;
        if (bl == null) return s;
        bl.uye.Add(s);
        s.yz = new AskerYZ(s, bl);
        return s;
    }

    // ---------------------------------------------------------------- ordu
    void OrduKur(int t)
    {
        var o = ordular[t];
        Vector3 ile = -o.usYon;
        float yon = Birlik.Aci(ile);
        Vector3 sag = Vector3.Cross(Vector3.up, ile);
        bool ata = !KusatmaMi;
        var siniflar = ayar.sefer != null ? SeferAskerleri(t) : MenuAskerleri(t);
        int kart = siniflar.Count(l => l.Count > 0);
        foreach (var (s, x, z) in Dizilis)
        {
            var l = siniflar[(int)s];
            if (l.Count == 0) continue;
            bool bol = l.Count > BirlikBol && kart < AzamiKart;
            if (bol) kart++;
            int yari = bol ? (l.Count + 1) / 2 : l.Count;
            for (int k = 0; k * yari < l.Count; k++)
            {
                int n = Mathf.Min(yari, l.Count - k * yari);
                Vector3 c = o.us + sag * YanYer(x, n) + ile * (z - k * 7);
                BirlikKur(o, s, l, k * yari, n, c, yon, ata, k);
            }
        }
        SancaktarKur(o, yon, ile);
        KomutanKur(o, yon, ile, ata);
        foreach (var b in o.birlikler) b.bas = b.Sayi;
    }

    static float YanYer(float x, int n)
    {
        float a = Mathf.Abs(x);
        float u = a > 1.5f ? 32 + n * .3f : a > .5f ? 12 + n * .22f : 0;
        return u * Mathf.Sign(x);
    }

    List<AskerKaydi>[] MenuAskerleri(int t)
    {
        var r = BosSiniflar();
        for (int i = 0; i < 6; i++)
        {
            var b = Tanimlar.Birim(ayar.kr[t], (Sinif)i);
            for (int k = 0; k < ayar.ordu[t][i]; k++) r[i].Add(new AskerKaydi { b = b });
        }
        return r;
    }

    static List<AskerKaydi>[] BosSiniflar()
    {
        var r = new List<AskerKaydi>[8];
        for (int i = 0; i < 8; i++) r[i] = new List<AskerKaydi>();
        return r;
    }

    void BirlikKur(Ordu o, Sinif s, List<AskerKaydi> l, int bas, int n, Vector3 c, float yon, bool ata, int no)
    {
        if (SavasZemin.Zemin(c + Vector3.up * 40, 100, out var zc)) c = zc;
        var bl = YeniBirlik(o, s, ata && (s == Sinif.Suvari || s == Sinif.AtliOkcu), no);
        bl.capa = bl.hedef = c;
        bl.yon = bl.hedefYon = yon;
        var yuvalar = Birlik.Yuvalar(n, bl.duzen, bl.Aralik, bl.atliBirlik);
        Quaternion q = Quaternion.Euler(0, yon, 0);
        for (int i = 0; i < n; i++)
        {
            var k = l[bas + i];
            var b = !ata && k.b.binek != null ? Yayala(k.b) : k.b;
            Ekle(b, o.takim, c + q * new Vector3(yuvalar[i].x, 0, yuvalar[i].y), yon, bl, null, k.tip);
        }
        bl.bas = n;
        bl.Diz();
    }

    static Birlik YeniBirlik(Ordu o, Sinif s, bool atli, int no = 0)
    {
        var bl = new Birlik { ordu = o, sinif = s, ad = Tanimlar.SinifAd[(int)s] + (no > 0 ? " II" : ""), atliBirlik = atli, duzen = Duzen.Saf };
        o.birlikler.Add(bl);
        return bl;
    }

    /// <summary>Sancak, onu tasiyacak kadar buyuk ordularda vardir.</summary>
    void SancaktarKur(Ordu o, float yon, Vector3 ile)
    {
        if (ayar.sefer != null && o.hepsi.Count < (o.kr == 3 ? 20 : 8)) return;
        var ab = o.birlikler.Find(b => !b.atliBirlik && b.sinif != Sinif.Okcu) ?? o.birlikler.Find(b => !b.atliBirlik);
        if (ab == null) return;
        o.sancaktar = Ekle(Tanimlar.Birim(o.kr, Sinif.Sancaktar), o.takim, ab.capa - ile * 3, yon, ab);
    }

    void KomutanKur(Ordu o, float yon, Vector3 ile, bool ata)
    {
        if (o.takim == 0)
        {
            OyuncuKur(o, o.us + ile * 5, yon, ata);
            if (ayar.sefer != null) LordKur(o, ayar.sefer.taraf[0].komutan, yon, ile, ata);
            return;
        }
        if (ayar.sefer != null)
        {
            LordKur(o, ayar.sefer.taraf[1].komutan, yon, ile, ata);
            return;
        }
        var b = Tanimlar.Birim(o.kr, Sinif.Komutan);
        var bl = KomutanBirligi(o, ata);
        o.komutan = Ekle(ata && bl != null && bl.atliBirlik ? b : Yayala(b), o.takim, o.us - ile * 2, yon, bl);
    }

    static Birlik KomutanBirligi(Ordu o, bool ata)
    {
        var bl = ata ? o.birlikler.Find(b => b.sinif == Sinif.Suvari) : null;
        return bl ?? o.birlikler.Find(b => b.sinif == Sinif.AgirPiyade) ?? o.birlikler.FirstOrDefault();
    }

    void OyuncuKur(Ordu o, Vector3 p, float yon, bool ata)
    {
        var d = ayar.donanim.Kopya();
        if (!ata) d.binek = "yok";
        var b = Kopya(Tanimlar.Birim(o.kr, Sinif.Komutan));
        b.can = 170;
        var k = ayar.sefer?.oyuncu;
        b.ad = k != null ? k.ad : "Sen";
        oyuncu = Ekle(b, 0, p, yon, null, d, null, k != null ? YetenekEtki.Kur(k.yetenek) : null);
        oyuncu.ad = b.ad;
        if (k != null) oyuncu.can = oyuncu.canMax * Mathf.Clamp(k.can, .15f, 1);
        o.komutan = oyuncu;
    }

    public static BirimT Kopya(BirimT b) => new BirimT
    {
        sinif = b.sinif, kr = b.kr, ad = b.ad, aciklama = b.aciklama, fiyat = b.fiyat, can = b.can, beceri = b.beceri, hiz = b.hiz, cesaret = b.cesaret,
        kafa = b.kafa, sac = b.sac, sakal = b.sakal, mig = b.mig, gov = b.gov, bac = b.bac, el = b.el, ek = b.ek, silah = b.silah, binek = b.binek, zirh = b.zirh
    };

    static readonly Dictionary<BirimT, BirimT> yayaOnb = new Dictionary<BirimT, BirimT>();

    /// <summary>Kusatmada atlilar yaya dovusur: at ve kargi geride kalir.</summary>
    static BirimT Yayala(BirimT b)
    {
        if (yayaOnb.TryGetValue(b, out var k)) return k;
        k = Kopya(b);
        k.binek = null;
        k.silah = b.silah.Select(s => s.Where(x => !x.StartsWith("kargi")).ToArray()).ToArray();
        yayaOnb[b] = k;
        return k;
    }

    // ---------------------------------------------------------------- duello
    void DuelloKur()
    {
        var o = ordular[0];
        var r = ordular[1];
        var bl = new Birlik { ordu = r, sinif = Sinif.AgirPiyade, ad = "Rakip", bas = 1, emir = Emir.Hucum, serbest = true };
        r.birlikler.Add(bl);
        bl.capa = bl.hedef = r.us;
        if (ayar.sefer != null) TurnuvaKur(ayar.sefer, o, r, bl);
        else
        {
            var b0 = DuelloBirimi(Tanimlar.Birim(o.kr, Sinif.Komutan), "Sen", .8f, 150);
            oyuncu = Ekle(b0, 0, o.us, Birlik.Aci(-o.usYon), null, ayar.donanim.Kopya());
            var asil = Tanimlar.Birim(r.kr, Sinif.Komutan);
            var b1 = DuelloBirimi(asil, asil.ad, .45f + ayar.zorluk * .22f, 150);
            bool ikiEl = Tanimlar.Silah(ayar.rakipSilah).IkiEl;
            string yedek = r.kr == 0 ? "kilic_a" : r.kr == 2 ? "kilic_c" : "kilic_b";
            b1.silah = new[] { new[] { ayar.rakipSilah, ikiEl ? yedek : ayar.rakipKalkan } };
            if (ayar.donanim.binek == "yok") b1.binek = null;
            r.komutan = Ekle(b1, 1, r.us, Birlik.Aci(-r.usYon), bl);
        }
        o.komutan = oyuncu;
        if (harita.icYuva.Length > 0) new GameObject("Seyirci").AddComponent<Onizleme>().Arka(o.kr, harita);
    }

    static BirimT DuelloBirimi(BirimT b, string ad, float beceri, float can)
    {
        var k = Kopya(b);
        k.ad = ad;
        k.beceri = beceri;
        k.can = can;
        return k;
    }
}
