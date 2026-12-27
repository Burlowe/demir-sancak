using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Savasin merkezi: her kareyi sirayla isletir. Parcalar: Kurulum (ordular), Sefer (haritadan gelen girdi), Kalabalik (itme, halka),
/// Olay (olum, bildirim, oyuncu geri bildirimi), Sonuc (bitis kosullari).
/// </summary>
public partial class Savas : MonoBehaviour
{
    public static Savas I;
    public enum Asama { Kurulum, Savas, Bitti }

    public Asama asama = Asama.Kurulum;
    public MacAyar ayar;
    public readonly Ordu[] ordular = new Ordu[2];
    public readonly List<Savasci> hepsi = new List<Savasci>(256);
    public readonly List<Binek> atlar = new List<Binek>(64);
    public readonly Izgara izgara = new Izgara();
    public Savasci oyuncu;
    /// <summary>Savasa giren asil karakter; dusup komuta devralinsa da degismez.</summary>
    [System.NonSerialized] public Savasci ilkOyuncu;
    public HaritaBilgi harita;
    public Kusatma kusatma;
    public OyuncuKontrol kontrol;
    public SavasArayuz arayuz;
    public float sure, bitisT;
    public bool kazandi;
    public string bitisNeden = "";

    // ---------------------------------------------------------------- kare butceleri
    /// <summary>Bu karede sorulabilecek NavMesh yolu ve gorus isini sayisi.</summary>
    public static int YolButce, IsinButce;
    public static int DuvarMaske => 1 << 8 | 1 << 9;

    public bool KusatmaMi => ayar.mod == Mod.Kusatma;
    public bool DuelloMu => ayar.mod == Mod.Duello;
    public bool KarTopuMu => ayar.mod == Mod.KarTopu;
    public static int Zorluk => MacAyar.I.zorluk;
    public Vector3 OyuncuSag => oyuncu ? Quaternion.Euler(0, oyuncu.g.sapma, 0) * Vector3.right : Vector3.right;

    public float msOrt = 16;
    float gecisT;
    int gorI, atI;

    // ---------------------------------------------------------------- hava
    /// <summary>Havanin etkisi: ok sapmasi, gorus/menzil ve yuruyus hizi carpanlari.</summary>
    public static float HavaSapma = 1, HavaMenzil = 1, HavaHiz = 1;

    void HavaKur(int hava)
    {
        HavaSapma = hava == 2 ? 1.25f : hava == 4 ? 1.12f : 1;
        HavaMenzil = hava == 3 ? .60f : hava == 2 ? .88f : 1;
        HavaHiz = hava == 4 ? .95f : hava == 2 ? .98f : 1;
    }

    // ---------------------------------------------------------------- yasam
    void Awake() => I = this;

    void OnDestroy()
    {
        if (I == this) I = null;
        Mermiler.Temizle();
        Ragdoll.Temizle();
        Ceset.Temizle();
        SavasZemin.Temizle();
    }

    public void Basla()
    {
        if (asama != Asama.Kurulum) return;
        asama = Asama.Savas;
        Ses.Cal2("boru_hucum", .9f);
        Bildir(BaslangicSozu(), 0);
    }

    string BaslangicSozu()
    {
        if (KarTopuMu) return "Kar topu savaşı başladı!";
        if (DuelloMu) return ayar.sefer != null ? TurnuvaSozu() : "Düello başladı!";
        if (KusatmaMi) return ayar.oyuncuSaldiran ? "Kaleyi al! Kapıyı kır, surları aş." : "Kaleyi savun!";
        return hedef != null ? hedef.Soz : "Savaş başladı!";
    }

    // ---------------------------------------------------------------- dongu
    void Update()
    {
        if (harita == null) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (dt <= 0) return;
        SavasOlcum.Basla();
        msOrt = Mathf.Lerp(msOrt, Time.unscaledDeltaTime * 1000, .05f);
        YolButce = 3;
        IsinButce = 8;
        if (asama == Asama.Savas) sure += dt;
        KonumlariOku();
        izgara.Kur(hepsi);
        kontrol.Adim(dt);
        SavasOlcum.Yaz("izgara+oyuncu");
        if (asama == Asama.Kurulum) KurulumAdim(dt);
        else KararAdim(dt);
        SavasOlcum.Yaz("yapay zeka");
        for (int i = 0; i < atlar.Count; i++) atlar[i].Adim(dt);
        SavasOlcum.Yaz("atlar");
        for (int i = 0; i < hepsi.Count; i++) hepsi[i].Adim(dt);
        SavasOlcum.Yaz("asker adim");
        Itis();
        SavasOlcum.Yaz("itme");
        Savasci.pozNo++;
        Mermiler.Adim(dt);
        SavasOlcum.Yaz("mermi");
        Ceset.Adim(dt);
        GorunumAdim();
        if (asama == Asama.Savas) SonucBak();
        else if (asama == Asama.Bitti) bitisT += Time.unscaledDeltaTime;
        OlayAdim(dt);
        SavasOlcum.Yaz("gorunum+sonuc");
    }

    void LateUpdate()
    {
        if (harita == null) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        SavasOlcum.Devam();
        Savasci.pozNo++;
        if (dt > 0)
        {
            if (SavasOlcum.Iz) SavasOlcum.IzBasla();
            for (int i = 0; i < hepsi.Count; i++)
            {
                hepsi[i].GecAdim(dt);
                if (SavasOlcum.Iz) SavasOlcum.IzBirak(hepsi[i].eylem, hepsi[i].uzaklik < 26);
            }
        }
        SavasOlcum.Yaz("gec adim+isabet");
        if (KameraTakip.I) KameraTakip.I.Guncelle(dt);
        SavasOlcum.Bitir();
    }

    void KonumlariOku()
    {
        for (int i = 0; i < hepsi.Count; i++)
        {
            if (hepsi[i].Canli) hepsi[i].KonumOku();
        }
    }

    void KararAdim(float dt)
    {
        for (int t = 0; t < 2; t++)
        {
            ordular[t].yz?.Adim(dt);
            ordular[t].Adim(dt);
        }
        if (kusatma) kusatma.Adim(dt);
        hedef?.Adim(dt);
        halkaT -= dt;
        if (halkaT < 0) HalkaKur();
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (s.Canli && s.yz != null && !s.oyuncu) s.yz.Adim(dt);
        }
    }

    /// <summary>Savas baslamadan once ordular yerinde bekler (tema acikken kar topuyla satasirlar).</summary>
    void KurulumAdim(float dt)
    {
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (s.oyuncu) continue;
            s.g.hareket = Vector3.zero;
            if (s.birlik != null) s.g.sapma = s.birlik.yon;
            if (s.Atli) s.binek.istHiz = 0;
        }
        if (Yilbasi.Acik && !DuelloMu && !KusatmaMi) AskerYZ.Satas(dt);
    }

    /// <summary>Ayrinti kademeleri kareye yayilarak secilir.</summary>
    void GorunumAdim()
    {
        Vector3 k = KameraTakip.I ? KameraTakip.I.transform.position : Vector3.zero;
        float lk = Ayarlar.LodK;
        int n = hepsi.Count;
        int adim = Mathf.Max(1, n / 8);
        for (int i = 0; i < adim && n > 0; i++)
        {
            gorI = (gorI + 1) % n;
            var s = hepsi[gorI];
            s.Gorunum(Vector3.Distance(s.kKalca.position, k), true, lk);
        }
        for (int i = 0; i < Mathf.Max(1, atlar.Count / 8) && atlar.Count > 0; i++)
        {
            atI = (atI + 1) % atlar.Count;
            atlar[atI].Gorunum(Vector3.Distance(atlar[atI].Konum, k), lk);
        }
    }

    // ---------------------------------------------------------------- yardimcilar
    public static bool Zemin(Vector3 p, float m, out Vector3 z) => SavasZemin.Zemin(p, m, out z);

    public static Vector3 SinirIci(Vector3 p, float pay)
    {
        var h = I.harita;
        float r = h.yaricap - pay;
        Vector3 m = h.merkez;
        p.x = Mathf.Clamp(p.x, m.x - r, m.x + r);
        p.z = Mathf.Clamp(p.z, m.z - r, m.z + r);
        return p;
    }

    public static bool SinirDisi(Vector3 p)
    {
        var h = I.harita;
        Vector3 m = h.merkez;
        return Mathf.Abs(p.x - m.x) > h.yaricap - 1 || Mathf.Abs(p.z - m.z) > h.yaricap - 1;
    }

    static readonly float[] hataK = { 1.9f, 1.15f, .75f };
    static readonly float[] oyuncuHasarK = { .42f, .70f, 1f };
    static readonly float[] dusmanHasarK = { .88f, 1f, 1.1f };

    /// <summary>Askerler arasi hasar carpani: savas uzunlugunu belirleyen ana ayar.</summary>
    public const float SavasHasar = .43f, KusatmaHasar = .21f, ZirhEki = 1.0f, OkHasar = .72f, AtliOkHasar = 1.0f;

    public static float YZHata(int takim) => takim == 1 ? hataK[Zorluk] : 1.1f;

    public static float HasarCarpan(Savasci v, Savasci h)
    {
        float k = 1;
        if (h.oyuncu) k *= oyuncuHasarK[Zorluk];
        if (v && !v.oyuncu && !h.oyuncu)
        {
            k *= I.DuelloMu ? .62f : I.KusatmaMi ? KusatmaHasar : SavasHasar;
            // usta daha iyi vurur, darbeyi daha iyi sondurur; agir zirh kalabaliga karsi degerini gosterir
            k *= (.50f + .95f * v.birim.beceri) * (1.30f - .64f * h.birim.beceri);
            k *= 100 / (100 + h.zGovde * ZirhEki);
            if (v.Sil.Menzilli) k *= v.Atli ? AtliOkHasar : OkHasar;
            if (v.birlik != null) k *= 1 + v.birlik.yukseltiK;
        }
        if (v && v.takim == 1 && !h.oyuncu) k *= dusmanHasarK[Zorluk];
        if (!h.oyuncu && h.yz != null) k *= v && ArkadanMi(v, h) ? ArkadanEk : h.yz.SafKorumasi;
        return k;
    }

    /// <summary>Saf onden ve yandan gelen darbeyi karsilar; arkaya sarkan dusman cok daha agir vurur.</summary>
    const float ArkadanEk = 1.35f;

    static bool ArkadanMi(Savasci v, Savasci h) => !v.Sil.Menzilli && Geo.DuzCos(h.Ileri, v.Konum - h.Konum) < -.35f;

    public float EnYakinDusmanMesafe(Birlik b) => b.dusmanYakin;
    public Savasci EnYakinDusman(Vector3 p, float r, int t) => izgara.EnYakin(p, r, t);

    public Savasci EnYakinAtli(Vector3 p, float r, int t)
    {
        Savasci e = null;
        float d = r * r;
        for (int i = 0; i < atlar.Count; i++)
        {
            var a = atlar[i];
            if (!a.Canli || !a.binici || a.binici.takim == t) continue;
            float q = Geo.DuzKare(a.Konum, p);
            if (q >= d) continue;
            d = q;
            e = a.binici;
        }
        return e;
    }
}
