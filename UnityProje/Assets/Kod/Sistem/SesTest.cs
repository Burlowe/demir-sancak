using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>-sestest: ses sistemini oyun icinde sinar (anahtarlar, torba, sinirlar, bellek, muzik gecisi). Sonuclar gunluge "TEST SES" ile yazilir.</summary>
public class SesTest : MonoBehaviour
{
    int gecen, kalan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Baslat()
    {
        if (!Environment.GetCommandLineArgs().Contains("-sestest")) return;
        Ayarlar.testte = true;
        var g = new GameObject("SesTest");
        DontDestroyOnLoad(g);
        g.AddComponent<SesTest>();
    }

    void Bak(string ad, bool tamam, string ek = "")
    {
        if (tamam) gecen++;
        else kalan++;
        Debug.Log($"TEST SES {(tamam ? "GECTI" : "KALDI")} {ad} {ek}");
    }

    static IEnumerator Bekle(float s)
    {
        for (float t = 0; t < s; t += Ses.KareSuresi) yield return null;
    }

    IEnumerator Start()
    {
        yield return Bekle(1);
        Ses.Kur();
        (Ayarlar.sesGenel, Ayarlar.sesMuzik, Ayarlar.sesEfekt) = (.8f, .5f, .9f);   // olcum varsayilan ayarlarla yapilir
        AudioListener.volume = Ayarlar.sesGenel;
        yield return Bekle(1);
        Anahtarlar();
        Torba();
        yield return Sinirlar();
        yield return Bellek();
        yield return MuzikGecisi();
        yield return Kademeler();
        Debug.Log($"TEST SES SONUC {gecen} gecti, {kalan} kaldi");
        Application.Quit(kalan > 0 ? 3 : 0);
    }

    void Anahtarlar()
    {
        var bos = SesTablo.Hepsi.Where(t => t.klipler == null && !t.yuzeyli).Select(t => t.ad).ToArray();
        Bak("tablodaki her anahtarin klibi var", bos.Length == 0, string.Join(" ", bos));
        var yuklenmeyen = SesTablo.Hepsi.Where(t => t.klipler != null).SelectMany(t => t.klipler).Where(k => k.loadState == AudioDataLoadState.Failed || k.length <= 0).Select(k => k.name).ToArray();
        Bak("klipler yuklenebiliyor", yuklenmeyen.Length == 0, string.Join(" ", yuklenmeyen));
        double tepe = 0;
        var k0 = SesTablo.Bul("kilic").klipler[0];
        var v = new float[k0.samples * k0.channels];
        if (k0.GetData(v, 0)) foreach (float x in v) tepe = Math.Max(tepe, Math.Abs(x));
        Bak("aktarma tepe degerini bozmuyor", tepe > .5 && tepe < .92, $"kilic_0 tepe {tepe:F3}, {k0.frequency} Hz, {k0.channels} kanal");
    }

    void Torba()
    {
        bool tekrar = false, eksik = false;
        foreach (var t in SesTablo.Hepsi)
        {
            if (t.klipler == null || t.klipler.Length < 2) continue;
            AudioClip once = null;
            var goren = new System.Collections.Generic.HashSet<AudioClip>();
            for (int k = 0; k < t.klipler.Length * 6; k++)
            {
                var c = t.Cek();
                tekrar |= c == once;
                once = c;
                if (k < t.klipler.Length * 2) goren.Add(c);
            }
            eksik |= goren.Count < t.klipler.Length;
        }
        Bak("ayni klip art arda calmiyor", !tekrar);
        Bak("her cesit siraya giriyor", !eksik);
    }

    static Vector3 Yer(float enUzak)
    {
        KameraTakip.Dinleyici(out var k);
        return k + UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(1f, enUzak);
    }

    IEnumerator Sinirlar()
    {
        string[] ad = { "kilic", "vur_kilic_plaka", "kalkan_balta", "aci", "olum", "nal_ot", "ok_et", "yay", "efor", "savur" };
        for (int kare = 0; kare < 60; kare++)
        {
            for (int k = 0; k < 60; k++) Ses.Cal(ad[k % ad.Length], Yer(50));
            yield return null;
        }
        int[] grup = new int[SesTablo.GrupSinir.Length];
        bool adTamam = true;
        foreach (var t in SesTablo.Hepsi)
        {
            adTamam &= t.etkin <= t.sinir && t.etkin >= 0;
            grup[(int)t.grup] += t.etkin;
        }
        bool grupTamam = true;
        for (int k = 0; k < grup.Length; k++) grupTamam &= grup[k] <= SesTablo.GrupSinir[k];
        Bak("anahtar basina ses siniri", adTamam);
        Bak("kume basina ses siniri", grupTamam, string.Join(" ", grup.Select((n, k) => $"{(SesGrup)k}:{n}")));
        KameraTakip.Dinleyici(out var kulak);
        int once = SesTablo.Bul("ok_gecis").etkin;
        for (float t = 1; t > -.5f; t -= .02f) Ses.OkYolu(kulak - new Vector3(0, 0, 50 * t) + Vector3.right, new Vector3(0, 0, 50), .02f);
        Bak("yakin gecen ok bir kez vinliyor", SesTablo.Bul("ok_gecis").etkin == once + 1, (SesTablo.Bul("ok_gecis").etkin - once).ToString());
        yield return Bekle(6);
        Bak("biten sesler kanali birakiyor", SesTablo.Hepsi.Sum(t => t.etkin) == 0, SesTablo.Hepsi.Sum(t => t.etkin).ToString());
    }

    IEnumerator Bellek()
    {
        for (int tur = 0; tur < 2; tur++)                       // ilk tur isinma: sozlukler ve torbalar kurulur
        {
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            var s = System.Diagnostics.Stopwatch.StartNew();
            for (int k = 0; k < 2000; k++)
            {
                Ses.Cal("kilic", Yer(60));
                Ses.Vurus(Yer(40), "balta_a", k % 50);
                Ses.KalkanVurus(Yer(40), "topuz_b");
                Ses.Adim(Yer(20), null, .3f, k % 2 == 0);
                Ses.Nal(Yer(70), "kar", .5f);
                Ses.Cal("adim_zirh", Yer(20), .3f);
            }
            s.Stop();
            long b = GC.GetAllocatedBytesForCurrentThread() - b0;
            if (tur == 1)
            {
                Bak("cagri basina bellek ayrilmiyor", b < 2000, $"{b} bayt / 12000 cagri");
                Bak("cagri suresi", s.Elapsed.TotalMilliseconds / 12000 < .01, $"{s.Elapsed.TotalMilliseconds / 12:F2} us / cagri");
            }
            yield return Bekle(2);
        }
    }

    IEnumerator MuzikGecisi()
    {
        var kat = FindAnyObjectByType<SesKatman>();
        Ses.Muzik("muzik_savas", 1);
        yield return Bekle(2.5f);
        Bak("savas muzigi alt katmanla baslar", kat.MuzikAlt.volume > .3f && kat.MuzikUst.volume < .02f, $"{kat.MuzikAlt.volume:F2} / {kat.MuzikUst.volume:F2}");
        Ses.SavasSiddet(1);
        yield return Bekle(5);
        Bak("siddet artinca yogun katman one cikar", kat.MuzikUst.volume > .3f && kat.MuzikAlt.volume < .05f, $"{kat.MuzikAlt.volume:F2} / {kat.MuzikUst.volume:F2}");
        int fark = Mathf.Abs(kat.MuzikAlt.timeSamples - kat.MuzikUst.timeSamples);
        Bak("iki katman ayni ornekte", fark < 64, fark + " ornek");
        float once = kat.MuzikUst.volume;
        Ses.Cal2("boru_hucum", .9f);
        yield return Bekle(.6f);
        Bak("boru muzigi kisar", kat.MuzikUst.volume < once * .65f, $"{once:F2} -> {kat.MuzikUst.volume:F2}");
        yield return Bekle(6);
        Bak("muzik geri gelir", kat.MuzikUst.volume > once * .95f, $"{kat.MuzikUst.volume:F2}");
        Ses.Muzik("muzik_dunya", .8f);
        yield return Bekle(3);
        Bak("muzik degisince eskisi susar", kat.MuzikAlt.clip && kat.MuzikAlt.clip.name.StartsWith("muzik_dunya") && kat.MuzikAlt.isPlaying, kat.MuzikAlt.clip ? kat.MuzikAlt.clip.name : "yok");
        bool eski = Yilbasi.Acik;
        Yilbasi.Acik = !eski;
        yield return Bekle(3);
        Bak("yilbasi acilinca kis cesidi calar", kat.MuzikAlt.clip && kat.MuzikAlt.clip.name.Contains("yilbasi") == !eski, kat.MuzikAlt.clip ? kat.MuzikAlt.clip.name : "yok");
        Yilbasi.Acik = eski;
        Ses.SavasSiddet(0);
        Ses.Muzik(null);
        Ses.Ortam(null);
        yield return Bekle(7);
    }

    /// <summary>Kayitla (-seskayit) birlikte: ayni sesi artan uzakliklarda calar; olcum betigi seviyeleri dosyadan okur.</summary>
    IEnumerator Kademeler()
    {
        if (!KameraTakip.Dinleyici(out var k)) yield break;
        var ileri = KameraTakip.I ? KameraTakip.I.transform.forward : Vector3.forward;
        foreach (string ad in new[] { "kilic", "olum", "nal_ot", "adim_tas", "boru_dusman" })
            foreach (float d in new[] { 3f, 10f, 25f, 40f, 70f })
            {
                Debug.Log($"TEST SES KADEME {ad} {d} {SesKayit.Sure.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");
                Ses.Cal(ad, k + ileri * d);
                yield return Bekle(1.6f);
            }
        yield return Bekle(5);
        foreach (float y in new[] { 0f, .45f, 1f })
        {
            Ses.Mekan(y);
            yield return Bekle(.5f);
            for (int n = 0; n < 2; n++)
            {
                Debug.Log($"TEST SES KADEME yanki_{y * 100:F0} 6 {SesKayit.Sure.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)}");
                Ses.Cal("kilic", k + ileri * 6);
                yield return Bekle(3);
            }
        }
        Ses.Mekan(0);
    }
}
