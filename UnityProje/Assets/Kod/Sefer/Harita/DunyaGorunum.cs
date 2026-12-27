using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Sefer haritasinin gorunumu (Dunya sahnesinde bir tane): zamani ilerletir, kamerayi ve tiklamayi yonetir, alt parcalari her kare surer.
/// Harita/* siniflari cizimi yapar; oyun kurallari yalnizca SeferMotoru'ndadir.
/// Tuslar: WASD/oklar/kenar kaydir, tekerlek yakinlas, orta tus surukle, Q/E ya da sag tus don, F oyuncuya odaklan, sol tik git.
/// </summary>
public class DunyaGorunum : MonoBehaviour
{
    public static DunyaGorunum I;
    public Camera kam;
    public DunyaVeri veri;
    public Light gunes;

    // ---- zaman (arayuz yazar, gorunum uygular: motor.Adim(dt * Hizlar[hiz] * SeferMotoru.SaatHizi))
    public static bool dur = true;
    public static int hiz = 0;
    public static readonly float[] Hizlar = { 1, 2, 4 };
    /// <summary>Tam ekran bir pencere (yerlesim, envanter...) acikken true: harita girdisi ve zaman durur.</summary>
    public static bool kilit;

    // ---- imlec altindaki (arayuz ipucu icin okur)
    public int ustYerlesim = -1, ustGrup = -1, ustKamp = -1;
    public Vector2 ustNokta;
    public bool ustKara;
    public bool takip = true;                                        // kamera oyuncuyu izler

    public SeferMotoru motor => SeferMotoru.I;
    public DunyaArazi arazi { get; private set; }
    public DunyaKamera kamera { get; private set; }
    public DunyaIsik isik { get; private set; }
    public DunyaEfekt efekt { get; private set; }
    public DunyaGruplar gruplar { get; private set; }
    public DunyaYerler yerler { get; private set; }
    public DunyaFigurler figurler { get; private set; }
    DunyaCizim cizim;
    DunyaSinir sinir;
    DunyaEtiketler etiket;
    DunyaIsaretler isaret;
    DunyaCanli canli;
    DunyaSes ses;
    DunyaYakin yakin;
    bool kuruldu;
    Vector2 solBas;
    static float sonUzak = 95, sonYon;                               // savastan donunce ayni bakis
    bool solBasili;

    /// <summary>Test: kendi yuruyusunu yapan sahte simulasyon varsa motor.Adim yerine cagrilir.</summary>
    public static Action<float> adim;
    /// <summary>Test: gercek zaman yerine verilen saat (0-24) ve hava.</summary>
    public static float zorlaSaat = -1;
    public static int zorlaHava = -1;

    /// <summary>Uzaklastikca figurler biraz buyur: genel gorunumde de secilir.</summary>
    public float FigurBuyut { get; private set; } = 1;

    void Awake() => I = this;

    void Start()
    {
        if (motor == null || !veri) { Debug.LogWarning("DUNYA: sefer ya da harita verisi yok, harita kurulmadi"); return; }
        KameraKur();
        arazi = new DunyaArazi(veri);
        kamera = new DunyaKamera(arazi, kam);
        isik = new DunyaIsik(gunes, veri.mYagis);
        cizim = new DunyaCizim(veri);
        figurler = new DunyaFigurler(veri);
        efekt = new DunyaEfekt(veri, transform);
        sinir = new DunyaSinir(veri);
        gruplar = new DunyaGruplar(this, veri, figurler);
        yerler = new DunyaYerler(this, veri, figurler);
        isaret = new DunyaIsaretler(this, veri.mIsaret);
        canli = new DunyaCanli(this, veri, figurler, yerler);
        etiket = new DunyaEtiketler(this);
        ses = new DunyaSes(this);
        yakin = new DunyaYakin(this);
        kuruldu = true;
        Tazele();
        kamera.yonH = sonYon;
        kamera.Git(motor.OyuncuGrup.konum, sonUzak, true);
        ArayuzKur();
        Yilbasi.HaritaSusle(this);
    }

    void KameraKur()
    {
        if (!kam)
        {
            var g = new GameObject("Kamera") { tag = "MainCamera" };
            kam = g.AddComponent<Camera>();
            g.AddComponent<AudioListener>();
        }
        kam.fieldOfView = 32;
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.allowHDR = true;
        if (!kam.TryGetComponent<UniversalAdditionalCameraData>(out var u)) u = kam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        u.renderPostProcessing = true;
        u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        u.renderShadows = true;
    }

    /// <summary>Arayuzu baska gorev yazar: sinif varsa eklenir ve kurulur.</summary>
    void ArayuzKur()
    {
        var t = Type.GetType("SeferArayuz, Assembly-CSharp");
        if (t == null || !typeof(Component).IsAssignableFrom(t) || Arayuzsuz) return;
        var a = gameObject.AddComponent(t);
        t.GetMethod("Kur", Type.EmptyTypes)?.Invoke(a, null);
    }
    /// <summary>Test: goruntuler arayuzsuz alinsin.</summary>
    public static bool Arayuzsuz, Faresiz;

    void OnDestroy()
    {
        if (I == this) I = null;
        if (!kuruldu) return;
        sonUzak = kamera.uzakH;
        sonYon = kamera.yonH;
        yakin.Birak();
        etiket.Birak();
        isaret.Birak();
        yerler.Birak();
        sinir.Dispose();
        figurler.Dispose();
        cizim.Dispose();
        isik.Birak();
        arazi.Dispose();
        kilit = false;
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        if (!kuruldu || motor == null) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        bool aksin = !dur && !kilit && motor.karsilasma == null;
        float oyunDt = aksin ? dt * Hizlar[Mathf.Clamp(hiz, 0, Hizlar.Length - 1)] * SeferMotoru.SaatHizi : 0;
        if (aksin)
        {
            if (adim != null) adim(oyunDt);
            else motor.Adim(oyunDt);
        }
        bool serbest = !kilit && !SavasArayuz.FareArayuzde;
        if (!Faresiz) Secim(serbest);
        kamera.Guncelle(dt, !kilit, serbest);
        if (kamera.elle) takip = false;
        if (!kilit && TusAyar.Basildi(Tus.HaritaOdak)) takip = true;
        if (takip && gruplar.Bul(motor.OyuncuGrup.id) is { } o) kamera.odakH = o.p;
        FigurBuyut = Mathf.Lerp(1, 2.15f, Mathf.InverseLerp(.42f, 1, kamera.Oran));
        float saat = zorlaSaat >= 0 ? zorlaSaat : motor.d.GunSaati;
        int hava = zorlaHava >= 0 ? zorlaHava : motor.d.hava;
        isik.Guncelle(dt, saat, hava, kamera, kam, yakin.Acik ? yakin.Uzak : kamera.uzak);
        gruplar.Guncelle(dt, Hizlar[hiz]);
        OyuncuyuAc();
        yerler.Guncelle(dt, oyunDt);
        canli.Guncelle(dt);
        efekt.Guncelle(dt);
        sinir.Guncelle(kamera.Oran, isik.gece);
        ses.Guncelle(dt);
        yakin.Guncelle(dt);
    }

    static readonly int OYUNCU_YER = Shader.PropertyToID("_DSD_Oyuncu");

    /// <summary>Oyuncu birliginin kameraya bakan yanindaki agaclar alcalir.</summary>
    void OyuncuyuAc()
    {
        var o = gruplar.Bul(motor.OyuncuGrup.id);
        float r = o == null || o.g.yerlesim >= 0 || kamera.uzak > 300 ? 0 : 3.4f * FigurBuyut;
        var y = o == null ? Vector2.zero : o.p - new Vector2(Mathf.Sin(kamera.yon * Mathf.Deg2Rad), Mathf.Cos(kamera.yon * Mathf.Deg2Rad)) * (r * .42f);
        Shader.SetGlobalVector(OYUNCU_YER, new Vector4(y.x, y.y, r, 0));
    }

    void LateUpdate()
    {
        if (!kuruldu || motor == null) return;
        etiket.Guncelle(Mathf.Min(Time.unscaledDeltaTime, .1f));
        isaret.Guncelle();
        float kalite = Mathf.Lerp(.75f, 1.35f, Ayarlar.grafik / 3f);
        arazi.Ele(yakin.Acik ? yakin.kam : kam, null);
        arazi.Ciz(kalite);
        cizim.Ciz(arazi, kalite);
        figurler.Ciz();
    }

    // ------------------------------------------------------------------ secim ve emir
    void Secim(bool serbest)
    {
        ustYerlesim = ustGrup = ustKamp = -1;
        ustKara = false;
        var f = Mouse.current;
        if (f == null || !serbest) { solBasili = false; return; }
        var m = f.position.ReadValue();
        if (m.x < 0 || m.y < 0 || m.x > kam.pixelWidth || m.y > kam.pixelHeight) return;
        Isaretle(kam.ScreenPointToRay(m));
        if (f.leftButton.wasPressedThisFrame) { solBasili = true; solBas = m; }
        if (!f.leftButton.wasReleasedThisFrame || !solBasili) return;
        solBasili = false;
        if ((m - solBas).magnitude < 9 * Screen.height / 1080f) Tikla();
    }

    /// <summary>Isinin altindakini bulur: once birlik, sonra kamp ve yerlesim, sonra yer.</summary>
    public void Isaretle(Ray r)
    {
        ustGrup = gruplar.Sec(r, kamera.uzak * .013f);
        if (arazi.Isin(r, out var p))
        {
            ustNokta = new Vector2(p.x, p.z);
            ustKara = DunyaUret.I.Gecilir(ustNokta);
        }
        if (ustGrup >= 0) return;
        ustKamp = yerler.KampSec(r);
        if (ustKamp < 0) ustYerlesim = yerler.Sec(r);
    }

    /// <summary>Imlec altindakine git / ac.</summary>
    public void Tikla()
    {
        if (motor.karsilasma != null) return;
        if (ustGrup >= 0) motor.GitGrup(ustGrup);
        else if (ustKamp >= 0) motor.GitKamp(ustKamp);
        else if (ustYerlesim >= 0) motor.GitYerlesim(ustYerlesim);
        else if (ustKara || ustNokta.x > 0 && ustNokta.y > 0 && ustNokta.x < DunyaUret.En && ustNokta.y < DunyaUret.Boy) motor.GitNokta(ustNokta);
        else return;
        Ses.Cal2("tik", .4f, 1.15f);
        takip = true;
        dur = false;                                                 // emir verilince zaman akar
    }

    // ------------------------------------------------------------------ sozlesme
    public virtual void Odakla(Vector2 p, float yakinlik = -1)
    {
        takip = false;
        kamera?.Git(p, yakinlik);
    }

    /// <summary>Harita noktasinin 3B yeri (kopru ustunde tabliye).</summary>
    public virtual Vector3 Konum3(Vector2 p)
    {
        if (arazi == null) return new Vector3(p.x, 0, p.y);
        float y = arazi.Yuk(p.x, p.y);
        foreach (var k in veri.kopruler)
        {
            var u = p - k.p;
            if (u.sqrMagnitude > k.yarim * k.yarim * 1.3f) continue;
            float a = k.yon * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), boy = (u.x * s + u.y * c) / k.yarim, en = Mathf.Abs(u.x * c - u.y * s);
            if (Mathf.Abs(boy) > 1 || en > 2.2f) continue;
            y = Mathf.Max(y, k.y + (k.kr < 2 ? .10f + .95f * (1 - boy * boy) : .12f + .55f * (1 - boy * boy)));
        }
        return new Vector3(p.x, Mathf.Max(y, 0), p.y);
    }

    /// <summary>Arazi yuksekligi (deniz yuzeyinin altina inmez).</summary>
    public float ZeminY(Vector2 p) => arazi == null ? 0 : Mathf.Max(0, arazi.Yuk(p.x, p.y));

    /// <summary>Yerlesim minyaturunun kok nesnesi: suslemeler buraya eklenir, yakin gorunumde de cikar.</summary>
    public Transform YerlesimKok(int id) => yerler?.Kok(id);

    /// <summary>Yerlesim ekrani icin 3B yakin goruntu (kendi kamerasi, canli). Kapat: eksi id verilir, null doner.</summary>
    public virtual RenderTexture YerlesimSahnesi(int yer) => kuruldu ? yakin.Ac(yer) : null;

    /// <summary>Sahiplik ya da sancak degisince sinir, bayrak ve renkleri tazeler.</summary>
    public virtual void Tazele()
    {
        if (!kuruldu) return;
        renkler.Clear();
        sinir.Tazele(i => motor.Yer(i).devlet, i => i == SeferMotoru.HAYDUT ? new Color(.26f, .21f, .19f) : SancakUret.Renk(SancakAl(i, false).renkA));
        yerler.Tazele(true);
        gruplar.Tazele();
    }

    // ------------------------------------------------------------------ ortak yardimcilar
    static readonly Sancak yedek = new Sancak(0, 3, "2A2522", "85382A");

    /// <summary>Devletin sancagi; oyuncu kralligi kurulana dek oyuncunun kendi sancagi.</summary>
    public Sancak SancakAl(int devlet, bool oyuncu)
    {
        var d = motor.d;
        if (oyuncu) return d.devletler[SeferMotoru.OYUNCU].kurulu && d.devletler[SeferMotoru.OYUNCU].sancak != null ? d.devletler[SeferMotoru.OYUNCU].sancak : d.oyuncu.sancak;
        if (devlet == SeferMotoru.OYUNCU && !d.devletler[SeferMotoru.OYUNCU].kurulu) return d.oyuncu.sancak;
        return devlet >= 0 && devlet < d.devletler.Count && d.devletler[devlet].sancak != null ? d.devletler[devlet].sancak : yedek;
    }

    readonly System.Collections.Generic.Dictionary<Sancak, (Color a, Color b)> renkler = new System.Collections.Generic.Dictionary<Sancak, (Color, Color)>();

    /// <summary>Sancagin iki rengi (dogrusal uzayda), saklanir: her kare metin cozulmez.</summary>
    public void Renkler(Sancak s, out Color a, out Color b)
    {
        if (!renkler.TryGetValue(s, out var r)) renkler[s] = r = (SancakUret.Renk(s.renkA).linear, SancakUret.Renk(s.renkB).linear);
        a = r.a;
        b = r.b;
    }

    public bool OyuncuyaDusman(int devlet) => devlet == SeferMotoru.HAYDUT || devlet >= 0 && devlet != SeferMotoru.OYUNCU && motor.Dusman(SeferMotoru.OYUNCU, devlet);

    public int YakinYer(Vector2 p, out float u)
    {
        int en = -1;
        u = 1e9f;
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            float q = (DunyaUret.Yerler[i].p - p).sqrMagnitude;
            if (q < u) { u = q; en = i; }
        }
        u = Mathf.Sqrt(u);
        return en;
    }

    /// <summary>Nokta oyuncunun gorus menzilinde mi.</summary>
    public bool Gorunur(Vector2 p) => (p - motor.OyuncuGrup.konum).magnitude < Mathf.Max(30, motor.GorusMenzili());
}
