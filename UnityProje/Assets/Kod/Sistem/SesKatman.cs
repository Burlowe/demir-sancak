using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>2B katmanlar: caprazlama gecisli muzik (alt + yogun), dort katli ortam, savas yataklari, muzik kisma ve mekan yankisi.</summary>
public class SesKatman : MonoBehaviour
{
    /// <summary>Bir muzik parcasi: alt katman ve varsa ayni boydaki yogun katmani.</summary>
    class Deste
    {
        public AudioSource alt, ust;
        public SesTanim tanim;
        public float guc, hedef;
        public bool sirali;                                     // birden cok cesit: bitince digerine gecer
    }

    class Kat
    {
        public AudioSource kaynak;
        public string ad;
        public AudioClip istenen;
        public float hedef;
        public int kare;                                        // en son ayarlandigi kare
    }

    const float MuzikGecis = 1.8f, SiraliGecis = 3f;
    readonly Deste[] deste = { new Deste(), new Deste() };
    readonly Kat[] ortam = { new Kat(), new Kat(), new Kat(), new Kat() };
    AudioSource uzakYatak, yakinYatak, miriltiYatak;
    SesSinirlayici sinirlayici;
    int etkinDeste;
    string muzikAd, muzikGercek;
    float muzikGuc = 1, yogunluk, kisik = 1, kisikHedef = 1, kisikKalan, dinleyiciAra, karAra;
    bool yilbasi, carpisti;
    Vector3 savasYeri;
    float savasYeriGuc;

    /// <summary>Savas siddeti ve bekleyen ordu miriltisi (0-1).</summary>
    public float siddet, mirilti;
    /// <summary>Negatif degilse muzigin yogun katman payi elle verilir.</summary>
    public float elleYogunluk = -1;
    /// <summary>Test icin: calan destenin iki katmani.</summary>
    public AudioSource MuzikAlt => deste[etkinDeste].alt;
    public AudioSource MuzikUst => deste[etkinDeste].ust;

    // ================================================================ kurulum
    public void Kur()
    {
        foreach (var d in deste)
        {
            d.alt = Kaynak(true);
            d.ust = Kaynak(true);
            d.alt.ignoreListenerPause = d.ust.ignoreListenerPause = true;
        }
        foreach (var k in ortam) k.kaynak = Kaynak(true);
        uzakYatak = Kaynak(true);
        yakinYatak = Kaynak(true);
        miriltiYatak = Kaynak(true);
        yilbasi = Yilbasi.Acik;
    }

    AudioSource Kaynak(bool dongu)
    {
        var a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.loop = dongu;
        a.spatialBlend = 0;
        a.volume = 0;
        a.priority = 0;
        a.bypassReverbZones = true;
        return a;
    }

    static AudioClip Klip(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;
        var t = SesTablo.Bul(ad);
        if (t?.klipler != null) return t.Cek();
        Debug.LogWarning("Ses yok: " + ad);
        return null;
    }

    // ================================================================ muzik
    public void Muzik(string ad, float g)
    {
        muzikGuc = g;
        string gercek = Gercek(ad);
        if (gercek == muzikGercek)
        {
            muzikAd = ad;
            return;
        }
        muzikAd = ad;
        muzikGercek = gercek;
        MuzikBaslat(gercek, false);
    }

    /// <summary>Tema acikken varsa yilbasi cesidi.</summary>
    static string Gercek(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;
        if (!Yilbasi.Acik) return ad;
        string y = ad + "_yilbasi";
        return SesTablo.Bul(y)?.klipler != null ? y : ad;
    }

    static bool Tekrarsiz(string ad) => ad == "muzik_zafer" || ad == "muzik_yenilgi" || ad == "muzik_krallik" || ad == "zafer" || ad == "yenilgi";

    void MuzikBaslat(string ad, bool ayni)
    {
        deste[etkinDeste].hedef = 0;
        etkinDeste = 1 - etkinDeste;
        var d = deste[etkinDeste];
        d.alt.Stop();
        d.ust.Stop();
        d.guc = 0;
        d.hedef = 0;
        d.tanim = ad == null ? null : SesTablo.Bul(ad);
        if (d.tanim?.klipler == null)
        {
            if (ad != null) Debug.LogWarning("Ses yok: " + ad);
            d.tanim = null;
            return;
        }
        d.hedef = 1;
        d.alt.clip = d.tanim.Cek();
        d.ust.clip = SesTablo.Bul(ad + "_yogun")?.klipler?[0];
        d.sirali = d.tanim.klipler.Length > 1;
        d.alt.loop = d.ust.loop = !d.sirali && !Tekrarsiz(ad);
        if (d.ust.clip)
        {
            double t = AudioSettings.dspTime + .12;             // iki katman ayni ornekte baslar, vuruslar kaymaz
            d.alt.PlayScheduled(t);
            d.ust.PlayScheduled(t);
        }
        else d.alt.Play();
        if (!ayni) yogunluk = 0;
    }

    void MuzikAdim(float dt)
    {
        if (yilbasi != Yilbasi.Acik)
        {
            yilbasi = Yilbasi.Acik;
            string ad = muzikAd;
            if (ad != null) Muzik(ad, muzikGuc);
        }
        var e = deste[etkinDeste];
        if (e.tanim != null && e.sirali && e.alt.isPlaying && e.alt.clip.length - e.alt.time < SiraliGecis) MuzikBaslat(muzikGercek, true);
        float istenen = elleYogunluk >= 0 ? elleYogunluk : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .7f, siddet));
        yogunluk = Mathf.MoveTowards(yogunluk, istenen, dt * (istenen > yogunluk ? .35f : .10f));   // cabuk yukselir, agir iner
        float ana = muzikGuc * Ayarlar.sesMuzik * kisik * (AudioListener.pause ? .45f : 1);
        foreach (var d in deste)
        {
            float sure = d.sirali ? SiraliGecis : MuzikGecis;
            d.guc = Mathf.MoveTowards(d.guc, d.hedef, dt / sure);
            float v = ana * Mathf.Sin(d.guc * Mathf.PI * .5f);
            bool cift = d.ust.clip;
            d.alt.volume = cift ? v * Mathf.Cos(yogunluk * Mathf.PI * .5f) : v;
            d.ust.volume = cift ? v * Mathf.Sin(yogunluk * Mathf.PI * .5f) : 0;
            if (d.guc > 0 || d.hedef > 0 || !d.alt.isPlaying) continue;
            d.alt.Stop();
            d.ust.Stop();
            d.alt.clip = d.ust.clip = null;
        }
    }

    /// <summary>Boru, kukreme, zafer gibi one cikmasi gereken seslerde muzigi ve yataklari kisar.</summary>
    public void Kis(float derinlik, float sure)
    {
        if (derinlik <= .02f) return;
        kisikHedef = Mathf.Min(kisikHedef, 1 - derinlik);
        kisikKalan = Mathf.Max(kisikKalan, sure);
    }

    // ================================================================ ortam ve savas yataklari
    /// <summary>Ana ortam. Savas ortasinda hava degisince de cagrilabilir: savas durumunu bozmaz.</summary>
    public void Ortam(string ad, float g)
    {
        OrtamKat(0, ad, g);
        Mekan(VarsayilanYanki(ad));
    }

    static float VarsayilanYanki(string ad)
    {
        if (ad == "ortam_meyhane") return .6f;
        if (ad == "ortam_kale" || SceneManager.GetActiveScene().name.StartsWith("Kale")) return .45f;
        return ad == "ortam_pazar" || ad == "ortam_orman" ? .15f : 0;
    }

    public void OrtamKat(int kat, string ad, float g)
    {
        var k = ortam[kat];
        k.kare = Time.frameCount;
        if (k.ad != ad || !k.istenen)
        {
            k.ad = ad;
            k.istenen = Klip(ad);
        }
        k.hedef = k.istenen ? g : 0;
    }

    /// <summary>Yeni sahne: savas durumu ve onceki sahnenin ek ortam katlari sifirlanir (bu karede ayarlananlar kalir).</summary>
    public void SahneAcildi()
    {
        siddet = mirilti = savasYeriGuc = 0;
        carpisti = false;
        elleYogunluk = -1;
        for (int k = 1; k < ortam.Length; k++) if (ortam[k].kare != Time.frameCount) OrtamKat(k, null, 0);
        YatakHazirla(uzakYatak, "savas_ugultu");
        YatakHazirla(yakinYatak, "savas_yakin");
        YatakHazirla(miriltiYatak, "ordu_mirilti");
    }

    static void YatakHazirla(AudioSource a, string ad)
    {
        if (!a.clip) a.clip = SesTablo.Bul(ad)?.klipler?[0];
        a.volume = 0;
    }

    /// <summary>Yatak ancak duyulacagi zaman calar; susunca durur.</summary>
    static void YatakSur(AudioSource a, float hedef, float hiz)
    {
        if (!a.clip) return;
        if (hedef > .002f && !a.isPlaying)
        {
            a.time = Random.Range(0, a.clip.length * .9f);
            a.Play();
        }
        a.volume = Mathf.MoveTowards(a.volume, hedef, hiz);
        if (a.isPlaying && a.volume <= .001f && hedef <= .002f) a.Stop();
    }

    void OrtamAdim(float dt)
    {
        float ses = Ayarlar.sesEfekt;
        foreach (var k in ortam)
        {
            bool baska = k.kaynak.clip != k.istenen;
            k.kaynak.volume = Mathf.MoveTowards(k.kaynak.volume, baska ? 0 : k.hedef * ses, dt * .6f);
            if (!baska || k.kaynak.volume > .001f) continue;
            k.kaynak.Stop();
            k.kaynak.clip = k.istenen;
            if (!k.istenen) continue;
            k.kaynak.time = Random.Range(0, k.istenen.length * .9f);
            k.kaynak.Play();
        }
        float uzak = siddet > .01f ? .18f + .82f * Mathf.Sqrt(siddet) : 0;
        float yakin = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, 1, siddet));
        float alcal = Mathf.Lerp(1, kisik, .35f);
        YatakSur(uzakYatak, uzak * .62f * ses * alcal, dt * .30f);
        YatakSur(yakinYatak, yakin * .50f * ses * alcal, dt * .25f);
        YatakSur(miriltiYatak, Mathf.Max(mirilti, Bekleyis()) * .60f * ses, dt * .30f);
    }

    /// <summary>Iki ordu karsi karsiya beklerken mirilti kendiliginden duyulur; ilk carpismayla kalici olarak susar.</summary>
    float Bekleyis()
    {
        var s = Savas.I;
        if (!s || carpisti || s.ayar.mod != Mod.Meydan && s.ayar.mod != Mod.Kusatma) return 0;
        carpisti = siddet > .12f;
        return Mathf.InverseLerp(10, 80, s.hepsi.Count) * .9f;
    }

    /// <summary>Carpismalarin agirlik merkezi: yataklar oradan duyulur.</summary>
    public void SavasYeri(Vector3 p)
    {
        savasYeri = savasYeriGuc <= 0 ? p : Vector3.Lerp(savasYeri, p, .06f);
        savasYeriGuc = 1;
    }

    void YonAdim(float dt)
    {
        float yon = 0;
        if (savasYeriGuc > 0 && KameraTakip.I)
        {
            var t = KameraTakip.I.transform;
            var y = savasYeri - t.position;
            float u = y.magnitude;
            if (u > 1) yon = Vector3.Dot(y / u, t.right) * Mathf.Clamp01((u - 6) / 40) * .55f;
        }
        uzakYatak.panStereo = Mathf.MoveTowards(uzakYatak.panStereo, yon, dt * .8f);
        yakinYatak.panStereo = Mathf.MoveTowards(yakinYatak.panStereo, yon * .7f, dt * .8f);
    }

    // ================================================================ mekan yankisi ve son karisim
    public void Mekan(float y) => SesYanki.Kur(y);

    /// <summary>Son karisimdaki sinirlayici sahnenin dinleyicisine takilir (dinleyici her sahnede yenidir).</summary>
    void SinirlayiciTak(float dt)
    {
        if (sinirlayici) return;
        dinleyiciAra -= dt;
        if (dinleyiciAra > 0) return;
        dinleyiciAra = .5f;
        var d = FindAnyObjectByType<AudioListener>();
        if (d && !d.TryGetComponent(out sinirlayici)) sinirlayici = d.gameObject.AddComponent<SesSinirlayici>();
    }

    void Update()
    {
        float dt = Mathf.Min(.1f, Ses.KareSuresi);
        kisikKalan -= dt;
        if (kisikKalan <= 0) kisikHedef = 1;
        kisik = Mathf.MoveTowards(kisik, kisikHedef, dt * (kisikHedef < kisik ? 3.5f : .55f));
        MuzikAdim(dt);
        OrtamAdim(dt);
        YonAdim(dt);
        SinirlayiciTak(dt);
        karAra -= dt;
        if (karAra > 0) return;
        karAra = 1;
        SesYuzey.KarTazele();
    }
}
