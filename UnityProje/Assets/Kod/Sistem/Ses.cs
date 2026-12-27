using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Oyunun butun sesleri icin tek giris: 3B kanal havuzu, oncelik, uzaklik suzgeci, zemin ve silah yardimcilari.
/// Muzik, ortam ve savas yataklari SesKatman'dadir; anahtar kurallari SesTablo'dadir.</summary>
public partial class Ses : MonoBehaviour
{
    /// <summary>Tek 3B hoparlor.</summary>
    struct Kanal
    {
        public AudioSource kaynak;
        public AudioLowPassFilter suzgec;
        public SesGonder gonder;
        public Transform yer;
        public SesTanim tanim;
        public float bitis, onem;
        public int egri;
    }

    const int KanalSayisi = 40, DuzSayisi = 8;
    static Ses i;
    static readonly HashSet<string> yok = new HashSet<string>();
    readonly Kanal[] kanallar = new Kanal[KanalSayisi];
    readonly AudioSource[] duz = new AudioSource[DuzSayisi];
    readonly int[] grupEtkin = new int[SesTablo.GrupSinir.Length];
    SesKatman katman;
    /// <summary>Oyun duraklayinca duran ses saati: kanal bitisleri buna gore izlenir.</summary>
    float saat;
    /// <summary>Hic durmayan saat (arayuz sesleri).</summary>
    float duzSaat;
    /// <summary>Gercek kare suresi; sabit kare hizli kayitta (Time.captureFramerate) o sabit sure.</summary>
    public static float KareSuresi => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;

    // ================================================================ kurulum
    public static void Kur()
    {
        if (i) return;
        var g = new GameObject("Ses");
        DontDestroyOnLoad(g);
        i = g.AddComponent<Ses>();
        i.HavuzKur();
        i.katman = g.AddComponent<SesKatman>();
        i.katman.Kur();
        SceneManager.sceneUnloaded += s => i.HepsiniSustur();
        SceneManager.sceneLoaded += (s, m) => i.SahneAcildi();
        i.SahneAcildi();
    }

    void HavuzKur()
    {
        for (int k = 0; k < egriler.Length; k++) egriler[k] = UzaklikEgrisi(EgriYakin[k]);
        var yayilma = new AnimationCurve(new Keyframe(0, .42f), new Keyframe(.06f, .20f), new Keyframe(.3f, .05f), new Keyframe(1, 0));
        for (int k = 0; k < KanalSayisi; k++)
        {
            var o = new GameObject("s" + k);
            o.SetActive(false);                                 // ayarlar bitmeden kendiliginden calmaya kalkmasin
            o.transform.SetParent(transform);
            var a = o.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1;
            a.dopplerLevel = 0;
            a.rolloffMode = AudioRolloffMode.Custom;
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, egriler[1]);
            a.SetCustomCurve(AudioSourceCurveType.Spread, yayilma);
            var f = o.AddComponent<AudioLowPassFilter>();
            f.lowpassResonanceQ = 1;
            a.bypassReverbZones = true;                         // mekan yankisi SesYanki'dedir
            var gonder = o.AddComponent<SesGonder>();
            o.SetActive(true);
            kanallar[k] = new Kanal { kaynak = a, suzgec = f, gonder = gonder, yer = o.transform, egri = 1 };
        }
        for (int k = 0; k < DuzSayisi; k++)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0;
            a.bypassReverbZones = true;
            a.ignoreListenerPause = true;
            a.priority = 10;
            duz[k] = a;
        }
    }

    /// <summary>Tam gucle duyulan yakin bolge, azami uzakligin orani: kisa (adim), orta (carpma), uzun (boru) menzilli sesler.
    /// Kamera oyuncunun ~3 m arkasindadir; bu yuzden kisa menzilde de ilk 3 m kisilmaz.</summary>
    static readonly float[] EgriYakin = { .11f, .038f, .03f };
    readonly AnimationCurve[] egriler = new AnimationCurve[3];
    static int EgriSec(float azami) => azami <= 50 ? 0 : azami <= 140 ? 1 : 2;

    /// <summary>Uzaklik (0-1, azaminin orani) -> guc. Yakinda tam, sonra yaklasik 1/uzaklik, son ucte birde sifira iner.</summary>
    static AnimationCurve UzaklikEgrisi(float yakin)
    {
        var c = new AnimationCurve();
        c.AddKey(new Keyframe(0, 1, 0, 0));
        for (int k = 0; k <= 10; k++)
        {
            float x = Mathf.Pow(yakin, 1 - k / 10f);            // yakindan azamiye logaritmik adimlar
            c.AddKey(x, Mathf.Pow(yakin / x, .85f) * Mathf.Clamp01((1 - x) / .35f));
        }
        for (int k = 1; k < c.length; k++) c.SmoothTangents(k, 0);
        return c;
    }

    void SahneAcildi()
    {
        SesYuzey.Hazirla();
        katman.SahneAcildi();
    }

    /// <summary>Sahne kapanirken 3B sesleri keser; muzik ve ortam kendi gecisiyle surer.</summary>
    void HepsiniSustur()
    {
        for (int k = 0; k < KanalSayisi; k++)
        {
            if (kanallar[k].kaynak) kanallar[k].kaynak.Stop();
            Birak(k);
        }
    }

    // ================================================================ genel arayuz: 3B
    /// <summary>Sesi dunyadaki yerinde calar. Duyulmayacak kadar uzaktaysa ya da yer yoksa sessizce vazgecer.</summary>
    public static void Cal(string ad, Vector3 p, float g = 1, float ton = 1)
    {
        if (!i) return;
        var t = SesTablo.Bul(ad);
        if (t == null || !t.yuzeyli && t.klipler == null)
        {
            Eksik(ad);
            return;
        }
        if (t.yuzeyli) i.YuzeyeGore(t, p, g, ton);
        else i.Oynat(t, p, g, ton);
    }

    /// <summary>Adim sesi. yuzey: ot, toprak, tas, kar, ahsap, su (null: zemini kendisi bulur). zirh: zirh sikirtisi katmani.</summary>
    public static void Adim(Vector3 p, string yuzey, float g = 1, bool zirh = false)
    {
        if (i) i.AdimCal(p, yuzey == null ? -1 : SesYuzey.AdIle(yuzey), g, 1, zirh);
    }

    /// <summary>Nal sesi. yuzey null ise zemini kendisi bulur; uzakta suvari ugultusuna doner.</summary>
    public static void Nal(Vector3 p, string yuzey, float g = 1, float ton = 1)
    {
        if (i) i.NalCal(p, yuzey == null ? -1 : SesYuzey.AdIle(yuzey), g, ton);
    }

    static readonly string[] adimAd = { "adim_ot", "adim_toprak", "adim_tas", "adim_kar", "adim_ahsap", "adim_su" };
    static readonly string[] nalAd = { "nal_ot", "nal_toprak", "nal_tas", "nal_kar", "nal_ahsap", "nal_su" };

    void YuzeyeGore(SesTanim t, Vector3 p, float g, float ton)
    {
        if (t.grup == SesGrup.Nal) NalCal(p, -1, g, ton);
        else AdimCal(p, -1, g, ton, t.ad == "adim_zirh");
    }

    void AdimCal(Vector3 p, int yuzey, float g, float ton, bool zirh)
    {
        if (!KameraTakip.Dinleyici(out var k) || (k - p).sqrMagnitude > 34 * 34) return;
        var t = SesTablo.Bul(adimAd[yuzey < 0 ? SesYuzey.Bul(p) : yuzey]);
        if (t?.klipler != null) Oynat(t, p, g, ton);
        if (!zirh) return;
        t = SesTablo.Bul("zirh_adim");
        if (t?.klipler != null) Oynat(t, p, g, ton);
    }

    void NalCal(Vector3 p, int yuzey, float g, float ton)
    {
        if (!KameraTakip.Dinleyici(out var k)) return;
        float d2 = (k - p).sqrMagnitude;
        if (d2 > 170 * 170) return;
        var t = SesTablo.Bul(nalAd[yuzey >= 0 ? yuzey : d2 > 45 * 45 ? SesYuzey.Toprak : SesYuzey.Bul(p)]);
        if (t?.klipler != null) Oynat(t, p, g, ton);
    }

    void Oynat(SesTanim t, Vector3 p, float g, float ton)
    {
        if (!KameraTakip.Dinleyici(out var kulak)) return;
        float d = Vector3.Distance(kulak, p);
        if (t.uzak != null && d > t.uzakEsik) t = t.uzak;
        if (d > t.azami) return;
        float ara = t.ara * (1 + Mathf.Clamp01(d / 45) * 2);
        if (saat - t.son < ara) return;
        float ses = g * t.kazanc;
        float onem = ses * SesTablo.GrupOnem[(int)t.grup] / (1 + d * .12f);
        int kanal = KanalSec(t, onem);
        if (kanal < 0) return;
        t.son = saat;
        if (t.grup == SesGrup.Carpma || t.grup == SesGrup.Insan) katman.SavasYeri(p);
        Baslat(kanal, t, p, d, ses, ton, onem);
        if (t.kis > 0) katman.Kis(t.kis * Mathf.Clamp01(1.3f - d / t.azami), kanallar[kanal].kaynak.clip.length * .85f);
    }

    void Baslat(int k, SesTanim t, Vector3 p, float d, float ses, float ton, float onem)
    {
        ref var h = ref kanallar[k];
        var a = h.kaynak;
        h.yer.position = p;
        a.clip = t.Cek();
        a.volume = Mathf.Clamp01(ses * (1 - Random.value * t.guc)) * Ayarlar.sesEfekt;
        a.pitch = ton * (1 + Random.Range(-t.perde, t.perde)) * Mathf.Lerp(.55f, 1, Time.timeScale);
        a.maxDistance = t.azami;
        int egri = EgriSec(t.azami);
        if (h.egri != egri)
        {
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, egriler[egri]);
            h.egri = egri;
        }
        a.priority = d < 15 ? 60 : d < 45 ? 110 : 160;
        bool yanki = SesYanki.Acik;
        if (yanki) h.gonder.pay = a.volume * SesTablo.GrupYanki[(int)t.grup] * Mathf.Sqrt(egriler[egri].Evaluate(d / t.azami));   // yanki uzaklikla daha az azalir
        a.bypassEffects = d < 9 && !yanki;                      // yakinda ve acik alanda suzgecler islemciye yuk olmasin
        h.suzgec.cutoffFrequency = d < 9 ? 22000 : Mathf.Max(900, 22000 / (1 + Mathf.Pow(d / 24, 1.25f)));
        a.Play();
        h.tanim = t;
        h.onem = onem;
        h.bitis = saat + a.clip.length / Mathf.Max(.1f, a.pitch) + .03f;
        t.etkin++;
        grupEtkin[(int)t.grup]++;
    }

    /// <summary>Bos kanal; anahtar ya da kume siniri doluysa oradaki en onemsiz ses, havuz doluysa hepsinin en onemsizi feda edilir.</summary>
    int KanalSec(SesTanim t, float onem)
    {
        bool adDolu = t.etkin >= t.sinir, grupDolu = grupEtkin[(int)t.grup] >= SesTablo.GrupSinir[(int)t.grup];
        int secilen = -1;
        float dusuk = 1e9f;
        for (int k = 0; k < KanalSayisi; k++)
        {
            var q = kanallar[k].tanim;
            if (q == null)
            {
                if (!adDolu && !grupDolu) return k;
                continue;
            }
            if (adDolu ? q != t : grupDolu && q.grup != t.grup) continue;
            float kalan = Mathf.Clamp01((kanallar[k].bitis - saat) * 3);     // bitmek uzere olan ses daha kolay feda edilir
            float o = kanallar[k].onem * (.35f + .65f * kalan);
            if (o < dusuk)
            {
                dusuk = o;
                secilen = k;
            }
        }
        if (secilen < 0 || dusuk > onem * .9f) return -1;
        kanallar[secilen].kaynak.Stop();
        Birak(secilen);
        return secilen;
    }

    void Birak(int k)
    {
        var t = kanallar[k].tanim;
        if (t == null) return;
        t.etkin--;
        grupEtkin[(int)t.grup]--;
        kanallar[k].tanim = null;
    }

    static void Eksik(string ad)
    {
        if (!string.IsNullOrEmpty(ad) && yok.Add(ad)) Debug.LogWarning("Ses yok: " + ad);
    }

    // ================================================================ genel arayuz: 2B, muzik, ortam
    /// <summary>Konumsuz ses: arayuz, oyuncunun kendi borulari.</summary>
    public static void Cal2(string ad, float g = 1, float ton = 1)
    {
        if (!i) return;
        var t = SesTablo.Bul(ad);
        if (t?.klipler == null)
        {
            Eksik(ad);
            return;
        }
        if (i.duzSaat - t.son2 < t.ara) return;
        t.son2 = i.duzSaat;
        AudioSource a = null;
        foreach (var q in i.duz) if (!q.isPlaying) { a = q; break; }
        if (!a) a = i.duz[0];
        a.clip = t.Cek();
        a.pitch = ton * (1 + Random.Range(-t.perde, t.perde));
        a.volume = Mathf.Clamp01(g * t.kazanc) * Ayarlar.sesEfekt;
        a.Play();
        if (t.kis > 0) i.katman.Kis(t.kis, a.clip.length * .85f);
    }

    /// <summary>Muzigi yumusak gecisle degistirir. Yilbasi temasi acikken varsa "ad_yilbasi" calar.</summary>
    public static void Muzik(string ad, float g = 1) { if (i) i.katman.Muzik(ad, g); }
    /// <summary>Savas muziginde yogun katmanin payi (0-1). Negatif: savas siddetini kendisi izler (varsayilan).</summary>
    public static void MuzikYogunluk(float y) { if (i) i.katman.elleYogunluk = y; }
    /// <summary>Ana ortam dongusu (yumusak gecisli); mekan yankisini da sahneye gore ayarlar. Savas ortasinda cagrilabilir.</summary>
    public static void Ortam(string ad, float g = .5f) { if (i) i.katman.Ortam(ad, g); }
    /// <summary>Ana ortamin ustune ek dongu (1-3): yagmur, deniz, sehir, ates. ad null: susar.</summary>
    public static void OrtamEk(int kat, string ad, float g = .5f) { if (i) i.katman.OrtamKat(Mathf.Clamp(kat, 1, 3), ad, g); }
    /// <summary>Savas siddeti (0-1): uzak ugultu, yakin carpisma katmani ve muzik yogunlugu bundan surulur.</summary>
    public static void SavasSiddet(float g) { if (i) i.katman.siddet = Mathf.Clamp01(g); }
    /// <summary>Savas oncesi bekleyen ordunun miriltisi (0-1).</summary>
    public static void OrduMirilti(float g) { if (i) i.katman.mirilti = Mathf.Clamp01(g); }
    /// <summary>Kapali / surla cevrili mekan yankisi (0 acik alan, 1 buyuk salon).</summary>
    public static void Mekan(float yanki) { if (i) i.katman.Mekan(yanki); }

    void Update()
    {
        float dt = KareSuresi;
        duzSaat += dt;
        if (!AudioListener.pause) saat += dt;
        for (int k = 0; k < KanalSayisi; k++) if (kanallar[k].tanim != null && saat > kanallar[k].bitis) Birak(k);
    }
}
