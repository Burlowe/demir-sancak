using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Klavye ve fareyi savasci girdisine cevirir: hareket, yonlu saldiri ve savunma, nisan, at, etkilesim, nara, kar topu.
/// Ordu emirleri OyuncuKontrol.Emir'de, dusunce izleme ve devralma OyuncuKontrol.Izle'de.
/// </summary>
public partial class OyuncuKontrol : MonoBehaviour
{
    public const float KarTopuAra = 1.2f, NaraAra = 45;

    public static bool Kilit = true;

    public Savasci p;
    public float kSapma, kEgim = 8;
    public Yon yon = Yon.Sag, savYon = Yon.Sol;
    public float naraBekle;
    /// <summary>Kar topunun yeniden hazir olmasina kalan sure (saniye); 0 ve alti: hazir.</summary>
    [System.NonSerialized] public float karTopuBekle;
    public bool komutaEkrani, isaretKip, duraklat;
    public Savasci izlenen;
    public Vector3 nisanNokta;
    public string etkilesim = "";
    public bool omuzSol;
    public bool nisan;
    public bool otomatik;
    public bool istatistik;

    Savas sv;
    Vector2 fareBir;
    bool savElle;
    float direksiyon;
    NisanYayi yay;
    readonly List<Savasci> yk = new List<Savasci>(32);

    public void Kur(Savas s)
    {
        sv = s;
        p = s.oyuncu;
        p.OyuncuYap(true);
        kSapma = p.sapma;
        IsaretKur();
        yay = new GameObject("NisanYayi").AddComponent<NisanYayi>();
    }

    // ---------------------------------------------------------------- ana adim (Savas.Update cagirir)
    public void Adim(float dt)
    {
        naraBekle -= dt;
        karTopuBekle -= dt;
        var f = Mouse.current;
        if (otomatik || Keyboard.current == null || f == null)
        {
            if (p && p.Canli && otomatik) OtoOyna(dt);
            IsaretGuncelle();
            return;
        }
        if (sv.asama == Savas.Asama.Bitti && sv.bitisT > 2.5f)
        {
            if (p && p.Canli) p.g.hareket = Vector3.zero;
            if (p) p.g.saldir = p.g.savun = false;
            return;
        }
        FareOku(f, dt);
        if (duraklat) return;
        Emirler(f, dt);
        if (!p || !p.Canli)
        {
            Izle(f, dt);
            return;
        }
        Hareket(dt);
        Dovus(f);
        yay.Guncelle(p, nisan, dt);
        SilahSec(f);
        Etkilesim();
        Diger();
    }

    void FareOku(Mouse f, float dt)
    {
        Vector2 d = Kilit && !komutaEkrani && !duraklat ? f.delta.ReadValue() : Vector2.zero;
        float hassas = nisan ? p && p.nefesTutuyor ? .32f : .55f : 1;
        float hs = .072f * Ayarlar.fare * hassas;
        kSapma = Mathf.Repeat(kSapma + d.x * hs, 360);
        kEgim = Mathf.Clamp(kEgim + d.y * hs * (Ayarlar.tersY ? 1 : -1), -62, 72);
        fareBir = Vector2.Lerp(fareBir, Vector2.zero, dt * 9) + d;
    }

    // ---------------------------------------------------------------- hareket
    void Hareket(float dt)
    {
        Vector2 h = Vector2.zero;
        if (TusAyar.Basili(Tus.Ileri)) h.y++;
        if (TusAyar.Basili(Tus.Geri)) h.y--;
        if (TusAyar.Basili(Tus.Sag)) h.x++;
        if (TusAyar.Basili(Tus.Sol)) h.x--;
        bool kos = TusAyar.Basili(Tus.Kos);
        bool yavas = TusAyar.Basili(Tus.Yavas);
        bool zipla = TusAyar.Basildi(Tus.Zipla);
        p.g.sapma = kSapma;
        p.g.egim = kEgim;
        p.g.kos = kos;
        p.g.tekme = TusAyar.Basildi(Tus.Tekme);
        p.g.hareket = Quaternion.Euler(0, kSapma, 0) * new Vector3(h.x, 0, h.y).normalized * (yavas ? .4f : 1);
        // savunma tutulurken Bosluk + yon ziplamaz, siyrilir
        bool siyril = zipla && p.eylem == Eylem.Savun && h != Vector2.zero && !p.Atli;
        p.g.siyril = siyril;
        p.g.zipla = zipla && !siyril;
        if (p.Atli) AtSur(h, kos, yavas, zipla, dt);
    }

    /// <summary>Dizgin birden degil, dolarak doner: dortnalda ince ayar mumkun olur.</summary>
    void AtSur(Vector2 h, bool kos, bool yavas, bool zipla, float dt)
    {
        var b = p.binek;
        direksiyon = Mathf.MoveTowards(direksiyon, h.x, dt * (h.x == 0 || Mathf.Sign(h.x) != Mathf.Sign(direksiyon) ? 9 : 4.5f));
        if (h.y > 0) b.istHiz = kos ? b.AzamiHiz : yavas ? 2 : 6.8f;
        else if (h.y < 0) b.istHiz = b.hizi > .6f ? 0 : -1.4f;
        else b.istHiz = Mathf.Max(0, b.hizi - 2.2f);
        b.istSapma = b.sapma + direksiyon * 75;
        b.zipla = zipla;
    }

    // ---------------------------------------------------------------- dovus
    void Dovus(Mouse f)
    {
        bool ui = komutaEkrani;
        bool sol = f.leftButton.isPressed && !ui;
        bool sag = f.rightButton.isPressed && !ui;
        var t = p.Sil;
        bool atici = t.Menzilli && t.tip != SilahTip.Firlat;
        nisan = sag && atici;
        YonBul(f, sag);
        p.g.yon = yon;
        p.g.savunYon = savYon;
        p.g.saldir = sol;
        p.g.savun = sag && !atici && !sv.KarTopuMu;
        p.g.nisan = nisan;
        p.g.nefes = nisan && TusAyar.Basili(Tus.Kos);
        bool r = TusAyar.Basildi(Tus.AtCagir);
        if (atici && r && p.eylem == Eylem.YayGer) p.g.tekme = true;
        NisanBul();
        if (sv.KarTopuMu)
        {
            if (r || f.leftButton.wasPressedThisFrame && p.mermi[p.elde] <= 0) p.KarYapBasla();
        }
        else if (Yilbasi.Acik && TusAyar.Basildi(Tus.KarTopu)) KarTopuAt();
    }

    /// <summary>Yilbasi temasi: eldeki silah ne olursa olsun nisan alinan yere kar topu.</summary>
    public bool KarTopuAt()
    {
        if (karTopuBekle > 0 || !p || !p.KarTopuAtabilir) return false;
        karTopuBekle = KarTopuAra;
        p.g.karTopu = true;
        return true;
    }

    /// <summary>Fareyi oynattigin yon vurusun yonudur; savunurken elle verilmezse tehdidin yonu secilir.</summary>
    void YonBul(Mouse f, bool sag)
    {
        Yon y = yon;
        bool belirgin = fareBir.magnitude > 7;
        if (belirgin)
        {
            if (Mathf.Abs(fareBir.x) > Mathf.Abs(fareBir.y) * .9f) y = fareBir.x > 0 ? Yon.Sag : Yon.Sol;
            else y = fareBir.y > 0 ? Yon.Ust : Yon.Dur;
        }
        if (p.eylem == Eylem.Yok || p.eylem == Eylem.Savun || p.eylem == Eylem.Vur) yon = y;
        if (f.rightButton.wasPressedThisFrame) savElle = belirgin;
        if (!sag)
        {
            if (belirgin) savYon = y;
            return;
        }
        if (belirgin)
        {
            savElle = true;
            savYon = y;
            return;
        }
        if (savElle || !Ayarlar.savunYardim) return;
        var v = Tehdit();
        if (v) savYon = v.saldiriYon == Yon.Sag ? Yon.Sol : v.saldiriYon == Yon.Sol ? Yon.Sag : v.saldiriYon;
    }

    /// <summary>Su anda oyuncuya vurmaya hazirlanan en yakin dusman.</summary>
    public Savasci Tehdit()
    {
        if (!p) return null;
        sv.izgara.Ara(p.Konum, 5.2f, yk);
        Savasci e = null;
        float ed = 9;
        for (int i = 0; i < yk.Count; i++)
        {
            var s = yk[i];
            if (s.takim == p.takim || !s.Canli || !s.Saldiriyor) continue;
            float m = Geo.DuzMesafe(p.Konum, s.Konum);
            float d = m - (s.eylem == Eylem.Vur ? 1 : 0);
            if (d >= ed || d >= s.Sil.uzun + 1.8f || Geo.DuzCos(s.Ileri, p.Konum - s.Konum) < .57f) continue;
            ed = d;
            e = s;
        }
        return e;
    }

    /// <summary>Nisangahin degdigi nokta: once dunya, sonra onundeki dusman govdeleri.</summary>
    void NisanBul()
    {
        var c = KameraTakip.I.transform;
        Vector3 y = c.forward;
        Vector3 bas = c.position + y * (KameraTakip.I.uzak + .3f);
        nisanNokta = Physics.Raycast(bas, y, out var h, 260, Savas.DuvarMaske) ? h.point : bas + y * 220;
        float u = Vector3.Distance(bas, nisanNokta);
        sv.izgara.Ara(p.Konum + Geo.Duz(y).normalized * 20, 26, yk);
        Vector3 son = bas + y * Mathf.Min(u, 60);
        for (int i = 0; i < yk.Count; i++)
        {
            var s = yk[i];
            if (s.takim == p.takim || !s.GovdeKes(bas, son, .05f, out _, out _, out var np)) continue;
            float d = Vector3.Distance(bas, np);
            if (d >= u) continue;
            u = d;
            nisanNokta = np;
        }
        p.atisYon = (nisanNokta - (p.kGogus.position + Vector3.up * .18f)).normalized;
    }

    void SilahSec(Mouse f)
    {
        int sl = -1;
        if (TusAyar.Basildi(Tus.Silah1)) sl = 0;
        else if (TusAyar.Basildi(Tus.Silah2)) sl = 1;
        else if (TusAyar.Basildi(Tus.Silah3)) sl = 2;
        else if (TusAyar.Basildi(Tus.Silah4)) sl = 3;
        if (sl >= 0) p.SilahIste(sl);
        float tk = f.scroll.ReadValue().y;
        if (Mathf.Abs(tk) > .1f && !isaretKip && !komutaEkrani) p.SilahIste((p.elde + (tk > 0 ? p.silahlar.Length - 1 : 1)) % p.silahlar.Length);
    }

    void Diger()
    {
        bool atVar = !p.Atli && p.kendiAti && p.kendiAti.Canli && !p.kendiAti.binici;
        if (atVar && TusAyar.Basildi(Tus.AtCagir) && p.eylem != Eylem.YayGer)
        {
            p.kendiAti.Cagir();
            Ses.Cal("islik", p.Konum + Vector3.up, .8f);
            sv.Bildir("Atını çağırdın.", 2);
        }
        if (TusAyar.Basildi(Tus.Omuz)) omuzSol = !omuzSol;
        if (TusAyar.Basildi(Tus.Nara)) Nara();
    }

    // ---------------------------------------------------------------- etkilesim
    void Etkilesim()
    {
        etkilesim = "";
        bool e = TusAyar.Basildi(Tus.Etkilesim);
        if (p.Mesgul) return;
        if (p.Atli)
        {
            if (p.binek.hizi < 3.2f) etkilesim = "Attan in";
            if (e && !p.In()) sv.Bildir("Önce yavaşla.", 2);
            return;
        }
        if (sv.kusatma && KusatmaEtkilesim(e)) return;
        if (MuhimmatEtkilesim(e)) return;
        AtEtkilesim(e);
    }

    bool KusatmaEtkilesim(bool e)
    {
        Merdiven m = null;
        var l = sv.kusatma.merdivenler;
        for (int i = 0; i < l.Count; i++)
        {
            if (l[i].kurulu && Geo.DuzKare(l[i].alt, p.Konum) < 4 && Mathf.Abs(l[i].alt.y - p.Konum.y) < 2) m = l[i];
        }
        if (m)
        {
            etkilesim = "Merdivene tırman";
            if (!e) return true;
            if (p.Sil.IkiEl) p.SilahDegistir(p.IlkYakin());
            p.TirmanBasla(m);
            return true;
        }
        if (!sv.kusatma.MancinikYakin(p, out var mn)) return false;
        etkilesim = mn.hazir ? "Mancınığı ateşle (baktığın yere)" : "Mancınık dolduruluyor...";
        if (e && mn.hazir) mn.At(nisanNokta, 2);
        return true;
    }

    bool MuhimmatEtkilesim(bool e)
    {
        var l = sv.harita.cephane;
        for (int c = 0; c < l.Length; c++)
        {
            if (!l[c] || (l[c].position - p.Konum).sqrMagnitude >= 5.5f) continue;
            bool eksik = false;
            for (int i = 0; i < p.mermi.Length; i++) eksik |= p.mermi[i] < p.silahlar[i].adet;
            if (!eksik) return false;
            etkilesim = "Mühimmat al";
            if (!e) return true;
            p.MermiDoldur(99);
            Ses.Cal2("kusan");
            sv.Bildir("Mühimmatın doldu.", 0);
            return true;
        }
        return false;
    }

    void AtEtkilesim(bool e)
    {
        Binek a = null;
        float ed = 3.1f;
        for (int i = 0; i < sv.atlar.Count; i++)
        {
            var b = sv.atlar[i];
            if (!b.Canli || b.binici) continue;
            float d = Vector3.Distance(b.Konum, p.Konum);
            if (d >= ed || b.takim != p.takim && d >= 2.6f) continue;
            ed = d;
            a = b;
        }
        if (!a) return;
        etkilesim = "Ata bin";
        if (e) p.Bin(a);
    }

    // ---------------------------------------------------------------- nara
    public void Nara()
    {
        if (naraBekle > 0 || !p || !p.Canli) return;
        naraBekle = NaraAra;
        p.Gosteri("nara");
        Ses.Cal("nara", p.Konum + Vector3.up * 1.7f, 1);
        Ses.Cal2("nara_ordu", .55f);
        int n = SavasMoral.Nara(p);
        sv.Bildir(n > 0 ? $"Naran {n} askeri coşturdu!" : "Naran yankılandı, ama yakında dost yok.", n > 0 ? 0 : 2);
        KameraTakip.Sars(.4f);
    }

    public static void Imlec(bool kilit)
    {
        Kilit = kilit;
        if (Ayarlar.testte) return;
        Cursor.lockState = kilit ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !kilit;
    }
}
