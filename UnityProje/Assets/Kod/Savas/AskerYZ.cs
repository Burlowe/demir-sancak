using System.Collections.Generic;
using UnityEngine;

public enum Gorev { Yok, Nokta, Merdiven, Koc }

/// <summary>
/// Tek askerin karari. Bu dosya: zamanlama, hedef secimi, kacis. Parcalar: Hareket, Piyade, Savunma, Okcu, Suvari, Gorev (kusatma), KarTopu.
/// Uzaktaki askerler seyrek dusunur; pahali kararlar (hedef, gorus, yol) kendi sayaclariyla kareye yayilir.
/// </summary>
public partial class AskerYZ
{
    public readonly Savasci s;
    public Birlik b;
    public Savasci hedef;
    public bool kaciyor, mizrakDik;
    public Gorev gorev;
    public Vector3 gorevNokta;
    public float gorevYon, gorevLeash = 5;
    public Merdiven gorevMer;
    public bool gorevKos;

    /// <summary>Formasyondaki yuva (x yana, y ileri) ve sira numarasi (0 on saf).</summary>
    [System.NonSerialized] public Vector2 yuva;
    [System.NonSerialized] public int yuvaSira;
    /// <summary>Hedefine en yakin saldiranlar arasindaki sirasi; Savas.HalkaKur yazar.</summary>
    [System.NonSerialized] public int halkaSira;
    [System.NonSerialized] public float halkaD;
    /// <summary>
    /// Saf dayanismasi: yerini koruyan ve omuz omuza duran asker daha az yara alir; kalkan duvarinda en cok.
    /// Hucumda saftan kopan bundan yararlanamaz: "Pozisyonu koru" ile "Hücum" arasindaki asil fark budur.
    /// </summary>
    public float SafKorumasi => !safta ? 1 : b.duzen == Duzen.Kalkan && s.KalkanElde ? .52f : b.duzen == Duzen.Genis ? .95f : .72f;
    bool safta;
    /// <summary>Iki yani dolu bir kalkan duvarinda: yalniz tam karsisindan vurulabilir. Duvarin uclari acik kalir.</summary>
    public bool DuvarIcinde => safta && komsu >= 5 && b.duzen == Duzen.Kalkan;
    int komsu;
    /// <summary>Beni hedefleyen yakin dusman sayisi.</summary>
    public int saldiran => s.saldiranSay;

    static readonly List<Savasci> yak = new List<Savasci>(32);

    float dusT, salT, tutT, tepT, yanT, yan, okT;
    float bec, birikim;
    int atla;

    public AskerYZ(Savasci s, Birlik b)
    {
        this.s = s;
        this.b = b;
        dusT = Random.value * .4f;
        atla = Random.Range(0, 3);
        yorY = Random.value < .5f ? 1 : -1;
        bec = Mathf.Clamp01(s.birim.beceri + Random.Range(-.08f, .08f));
        // piyade temastan once en cok iki kez firlatir, gerisi oyuncuya ozgu cephane
        for (int i = 0; i < s.silahlar.Length; i++)
        {
            if (s.silahlar[i].tip == SilahTip.Firlat && s.silahlar[i].id != "kar_topu") s.mermi[i] = Mathf.Min(s.mermi[i], 2);
        }
    }

    /// <summary>Beceri (0-1); dusmanin becerisi zorlukla degisir.</summary>
    float Bec => Mathf.Clamp01(bec + (s.takim == 1 ? (Savas.Zorluk - 1) * .16f : 0));

    /// <summary>Yuvasindan ne kadar ayrilabilir? On saf yerinde durur; dovus baslayinca arka siralar yanlara tasip acik kapatir.</summary>
    public float Leash
    {
        get
        {
            if (b.serbest) return 999;
            if (b.OkcuMu) return 5;
            bool tasar = b.temas && yuvaSira > 0;
            switch (b.duzen)
            {
                case Duzen.Kalkan: return tasar ? 3.8f : 1.7f;
                case Duzen.Genis: return 6;
                default: return tasar ? 6 : 3;
            }
        }
    }

    // ---------------------------------------------------------------- olaylar
    public void Vuruldu(Savasci v)
    {
        float d = Geo.DuzKare(v.Konum, s.Konum);
        if (d > 36) return;
        b.sonTemas = Time.time;
        if (hedef == null || Random.value < .5f) hedef = v;
    }

    public void OkYedi()
    {
        okT = 5;
        b.sonOk = Time.time;
    }

    public void KacmayaBasla()
    {
        // komutan ancak ordusu bir daha toplanmamak uzere dagilinca sahayi birakir
        if (kaciyor || s.birim.sinif == Sinif.Komutan && !b.dagildi) return;
        kaciyor = true;
        hedef = null;
        gorev = Gorev.Yok;
        if (s.eylem == Eylem.It) s.ItBit();
    }

    public void KacmayiBirak()
    {
        kaciyor = false;
        s.moral = Mathf.Max(s.moral, Birlik.SarsikCikis);
    }

    // ---------------------------------------------------------------- adim
    public void Adim(float dt)
    {
        birikim += dt;
        if (--atla > 0) return;
        atla = s.uzaklik > 90 ? 3 : s.uzaklik > 45 ? 2 : 1;
        dt = Mathf.Min(birikim, .12f);
        birikim = 0;
        Sayaclar(dt);
        if (dusT < 0)
        {
            dusT = Random.Range(.24f, .40f) * (s.uzaklik > 60 ? 1.5f : 1);
            Dusun();
        }
        bool tutS = s.g.saldir;
        s.g.hareket = Vector3.zero;
        s.g.kos = s.g.savun = s.g.nisan = s.g.nefes = false;
        if (!s.Atli) s.g.saldir = false;
        mizrakDik = false;
        if (s.Mesgul) return;
        Karar(dt, tutS);
        if (s.Atli) return;
        KalabalikAyar();
        TakilmaBak(dt);
    }

    /// <summary>Test: karari bir sonraki kareye erteler (asker elle verilen durumda kalir).</summary>
    public void KararDondur() => atla = 5;

    void Sayaclar(float dt)
    {
        dusT -= dt;
        salT -= dt;
        savT -= dt;
        savK -= dt;
        tepT -= dt;
        yanT -= dt;
        okT -= dt;
        yolT -= dt;
        gorusT -= dt;
        nisT -= dt;
        kararliT -= dt;
    }

    void Karar(float dt, bool tutS)
    {
        if (Savas.I.KarTopuMu)
        {
            KarTopuOyna(dt);
            return;
        }
        if (kaciyor)
        {
            Kac();
            return;
        }
        if (gorev != Gorev.Yok && Savas.I.KusatmaMi)
        {
            GorevAdim(dt, tutS);
            return;
        }
        if (s.Atli)
        {
            if (s.birim.sinif == Sinif.AtliOkcu && s.IlkMenzilli() >= 0) AtliOkcu(dt);
            else Suvari(dt);
            return;
        }
        if (MenzilliAsker) Okcu(dt, tutS);
        else Yaya(dt, tutS);
    }

    /// <summary>Asil silahi yay ya da arbalet olan ve oku kalan asker (cirit atanlar piyadedir).</summary>
    bool MenzilliAsker
    {
        get
        {
            int i = s.IlkMenzilli();
            return i >= 0 && s.silahlar[i].tip != SilahTip.Firlat;
        }
    }

    float Mes(Savasci h) => Geo.DuzMesafe(h.Konum, s.Konum);

    // ---------------------------------------------------------------- hedef secimi
    void Dusun()
    {
        safta = SaftaMi();
        MoralKarari();
        if (hedef != null && (!hedef.Canli || hedef.takim == s.takim)) hedef = null;
        if (kaciyor || Savas.I.KarTopuMu) return;
        hedef = HedefSec();
        if (hedef != null && Geo.DuzKare(hedef.Konum, s.Konum) < 36) b.sonTemas = Time.time;
        if (hedef == null && b.serbest && gorev == Gorev.Yok && !s.Atli) hedef = UzakHedef();
    }

    bool SaftaMi()
    {
        komsu = 0;
        if (b.serbest || b.bozgun || kaciyor || gorev != Gorev.Yok || b.Sayi < 4) return false;
        if (Geo.DuzKare(b.YuvaKonum(s), s.Konum) > 8) return false;
        komsu = Savas.I.izgara.Say(s.Konum, 2.1f, s.takim);
        return komsu >= 3;
    }

    /// <summary>Birlik ayaktayken bile yuregi yetmeyen tek tek kacar.</summary>
    void MoralKarari()
    {
        if (Savas.I.DuelloMu || Savas.I.KarTopuMu) return;
        var sn = s.birim.sinif;
        if (sn == Sinif.Komutan || sn == Sinif.Sancaktar) return;
        if (!kaciyor && s.moral < 9)
        {
            KacmayaBasla();
            Savas.I.Kacis(s, true);
        }
        else if (kaciyor && !b.bozgun && s.moral > 38) KacmayiBirak();
    }

    Savasci HedefSec()
    {
        var iz = Savas.I.izgara;
        int dt = 1 - s.takim;
        var l = iz.taraf[dt];
        int n = iz.say[dt];
        bool serbest = b.serbest && gorev == Gorev.Yok || s.Atli;
        bool menzilli = !s.Atli && MenzilliAsker;
        float r = s.Atli ? 60 : menzilli ? 12 : b.serbest || gorev != Gorev.Yok ? 26 : Mathf.Min(26, Leash + 7);
        float r2 = r * r;
        Vector3 k = s.Konum;
        Vector3 bag = gorev == Gorev.Nokta ? gorevNokta : b.YuvaKonum(s);
        // yuvasindan uzanip vurabilecegi kadar: pesine dusup sirtini donmesin
        float ip = gorev == Gorev.Nokta ? gorevLeash + 4.5f : Leash + Menzil(s) + .3f;
        bool mizrak = s.Sil.tip == SilahTip.Mizrak;
        Savasci e = null;
        float en = 1e9f;
        for (int i = 0; i < n; i++)
        {
            float dx = l[i].x - k.x;
            float dz = l[i].z - k.z;
            float d2 = dx * dx + dz * dz;
            if (d2 > r2) continue;
            var h = l[i].s;
            if (!h.Canli) continue;
            if (!serbest)
            {
                float bx = l[i].x - bag.x;
                float bz = l[i].z - bag.z;
                if (bx * bx + bz * bz > ip * ip) continue;
            }
            float d = Mathf.Sqrt(d2);
            if (d - 20 > en) continue;
            float q = d + HedefPuani(h, d, dx, dz, l[i].y - k.y, mizrak);
            if (q >= en) continue;
            en = q;
            e = h;
        }
        return e;
    }

    /// <summary>Uzakliga eklenen puan: kucuk olan secilir.</summary>
    float HedefPuani(Savasci h, float d, float dx, float dz, float dy, bool mizrak)
    {
        float q = 0;
        if (!s.Atli && Mathf.Abs(dy) > 2.4f) q += 14;
        int sa = h.saldiranSay;
        if (h == hedef)
        {
            q -= 1.8f;
            sa--;
        }
        q += sa * (h.oyuncu ? 2.0f : 1.5f);
        if (sa >= 3) q += 4;
        q -= (1 - h.can / h.canMax) * 2;          // yaraliyi bitir
        if (h.Atli) q += mizrak ? -3 : 1.5f;
        if (h.eylem == Eylem.Yerde) q += 3;
        else if (h.eylem == Eylem.Sendele) q -= 1.5f;
        var hy = h.yz;
        if (hy != null)
        {
            if (hy.kaciyor) q += 5;
            var hh = hy.hedef;
            if (hh == s) q -= 1.2f;
            else if (hh != null && hh.takim == s.takim && hh.can < hh.canMax * .45f) q -= 2.2f;   // yarali arkadasin imdadina
        }
        Vector3 ile = s.Ileri;
        float cos = d > .1f ? (dx * ile.x + dz * ile.z) / d : 1;
        q += (1 - cos) * (s.Atli ? 7 : 1.1f);
        if (s.Atli)
        {
            if (h.Sil.tip == SilahTip.Mizrak && !h.Atli) q += 18;
            if (h.birim.sinif == Sinif.Okcu) q -= 14;
        }
        return q;
    }

    /// <summary>Yakinda kimse yoksa en yakin dusman birliginden birine yonelir.</summary>
    Savasci UzakHedef()
    {
        var e = b.karsi;
        if (e != null && e.uye.Count > 0) return e.uye[Mathf.Abs(s.tohum) % e.uye.Count];
        return Savas.I.izgara.EnYakin(s.Konum, 400, s.takim);
    }

    // ---------------------------------------------------------------- kacis
    void Kac()
    {
        Vector3 yon = b.ordu.usYon;
        // yakindaki kovalayandan uzaga, genel olarak kendi ussune dogru
        var h = Savas.I.izgara.EnYakin(s.Konum, 7, s.takim);
        if (h) yon = (yon + Geo.Duz(s.Konum - h.Konum).normalized * .8f).normalized;
        if (s.Atli)
        {
            AtSur(yon, 13);
            if (Savas.SinirDisi(s.Konum)) Savas.I.Kacti(s);
            return;
        }
        Vector3 p = Savas.I.KacisNokta(s);
        if (Savas.I.KusatmaMi || !h) Yurut(p, .5f, true);
        else
        {
            s.g.hareket = yon;
            s.g.kos = true;
            Bak(s.Konum + yon);
        }
        if (Savas.SinirDisi(s.Konum) || Geo.DuzKare(p, s.Konum) < 9) Savas.I.Kacti(s);
    }
}
