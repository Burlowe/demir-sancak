using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Krallik kurulus sinematigi: safakta kale, burca cekilen sancak, kutlayan ordu, tac giyen hukumdar; ardindan haritada dogan krallik.</summary>
public class KrallikSinematik : MonoBehaviour
{
    /// <summary>true iken acilan kale sahnesi savas yerine sinematik kurar (Oyun.Yuklendi okur).</summary>
    public static bool bekliyor;
    /// <summary>Sinematikten sonra harita acilinca tanitilacak baskent (-1: yok).</summary>
    public static int haritaYer = -1;

    class Figur
    {
        public Animator an;
        public Transform kok;
        public float faz, bekle;
        public bool kutluyor;
    }

    readonly List<Figur> figurler = new List<Figur>();
    HaritaBilgi harita;
    Sancak sancak;
    Transform bez, kahraman;
    Vector3 direkAlt, direkUst;
    Camera kam;
    TextMeshProUGUI baslik, altYazi;
    CanvasGroup yaziG;
    Image perde, serit1, serit2, armaI;
    bool atla, bitti;
    static readonly int pFaz = Animator.StringToHash("Faz");
    static readonly string[] Kutlama = { "sevinc", "nara", "emir" };

    /// <summary>Krallik kurulduktan sonra arayuz cagirir.</summary>
    public static void Oynat()
    {
        var m = SeferMotoru.I;
        int b = m.DevletAl(SeferMotoru.OYUNCU).baskent;
        haritaYer = b;
        bekliyor = true;
        m.d.sinematikGoruldu = true;
        Oyun.SahneAc(KaleSahnesi(m.Yer(b).kultur), "");
    }

    public static string KaleSahnesi(int kultur)
    {
        string s = kultur == 1 ? "KaleBozkir" : kultur == 2 ? "KaleKuzey" : "Kale";
        return Application.CanStreamedLevelBeLoaded(s) ? s : "Kale";
    }

    public void Kur(HaritaBilgi h)
    {
        bekliyor = false;
        harita = h;
        kam = KameraTakip.I.kam;
        var m = SeferMotoru.I;
        sancak = m != null ? m.DevletAl(SeferMotoru.OYUNCU).sancak : new Sancak(1, 0, "7A1F2B", "E3C071");
        KrallikEsya.zorla = sancak;
        KrallikEsya.zorlaKultur = m != null ? m.d.oyuncu.kultur : 0;
        Ortam.Uygula(0, 6.9f, m != null ? m.Yer(haritaYer).kultur : 0);
        Efekt.Kur();
        DirekKur();
        OrduKur(m);
        ArayuzKur();
        Ses.Muzik("muzik_krallik", 1);
        StartCoroutine(Akis(m));
    }

    // ------------------------------------------------------------------ sahne kurulumu
    void DirekKur()
    {
        var p = new Vector3(-12, 60, 47);
        float cati = Physics.Raycast(p, Vector3.down, out var h, 80, Savas.DuvarMaske) ? h.point.y : 18;
        foreach (var e in FindObjectsByType<KrallikEsya>(FindObjectsInactive.Exclude))
            if (e.bayrak && Geo.Duz(e.transform.position - p).magnitude < 5) e.gameObject.SetActive(false);
        var d = new GameObject("direk");
        d.transform.position = new Vector3(p.x, cati, p.z);
        d.transform.localScale = new Vector3(1.4f, 1.5f, 1.4f);
        d.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya("bayrak_direk");
        d.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
        direkAlt = d.transform.position + Vector3.up * 2.2f;
        direkUst = d.transform.position + Vector3.up * 9.5f;
        bez = SancakUret.Bez(sancak, 3.4f, 2.6f, d.transform.parent).transform;
        bez.SetPositionAndRotation(direkAlt, Quaternion.Euler(0, -41, 0));       // bezin yuzu cekim kamerasina bakar
    }

    void OrduKur(SeferMotoru m)
    {
        var l = new List<BirimT>();
        if (m != null)
            foreach (var a in m.OyuncuGrup.askerler)
                for (int i = 0; i < Mathf.Min(a.saglam, 14); i++) l.Add(Askerler.Bul(a.tip).b);
        while (l.Count < 24) l.Add(Tanimlar.Birim(0, (Sinif)(l.Count % 4)));
        var c = harita.avlu.position;
        int n = Mathf.Min(l.Count, 56);
        for (int i = 0; i < n; i++)
        {
            int yan = i % 2 == 0 ? -1 : 1, sira = i / 2;
            var p = c + new Vector3(yan * (3.4f + sira % 4 * 1.25f), 0, -11 + sira / 4 * 1.7f + (sira % 4) * .2f);
            FigurEkle(l[(i * 7) % l.Count], i * 13 + 5, p, yan < 0 ? 78 : 282);
        }
        KahramanKur(m, c + Vector3.forward * 7.5f);
        for (int s = -1; s <= 1; s += 2)
        {
            var p = c + new Vector3(s * 2.3f, 0, 8.4f);
            FigurEkle(Tanimlar.Birim(0, Sinif.Sancaktar), 91 + s, p, 180);
        }
    }

    void FigurEkle(BirimT b, int tohum, Vector3 p, float yon)
    {
        if (Savas.Zemin(p + Vector3.up * 3, 8, out var z)) p = z;
        var v = Varliklar.I;
        var o = new GameObject("fig");
        o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yon + Random.Range(-7f, 7f), 0));
        var pal = KarakterKur.BirimPalet(b.kr, tohum);
        pal.a = SancakUret.Renk(sancak.renkA);
        pal.b = SancakUret.Renk(sancak.renkB);
        var mesh = KarakterKur.Al(v.insan, KarakterKur.BirimParcalari(b, tohum), pal);
        KarakterKur.Kur(v.insanIskelet, mesh, o.transform, out var an, out var kem);
        SilahTak(b.silah[tohum % b.silah.Length], kem, o.transform, an);
        figurler.Add(new Figur { an = an, kok = o.transform, faz = Random.value, bekle = Random.Range(0f, 1.6f) });
    }

    void SilahTak(string[] silah, Transform[] kem, Transform govde, Animator an)
    {
        SilahT elde = null, kalkan = null;
        foreach (var id in silah)
        {
            var t = Tanimlar.Silah(id);
            if (t == null) continue;
            if (t.tip == SilahTip.Kalkan) kalkan ??= t;
            else if (elde == null && t.tip != SilahTip.Kargi) elde = t;
        }
        elde ??= Tanimlar.Silah("yumruk");
        bool kt = kalkan != null && !elde.IkiEl && elde.tip != SilahTip.Sancak;
        if (elde.tip == SilahTip.Sancak)
        {
            Onizleme.Tak(kem, elde, "item.R", govde);
            var el = System.Array.Find(kem, k => k.name == "item.R");
            SancakUret.Bez(sancak, 1.25f, 1.0f, el).transform.localPosition = new Vector3(0, 2.22f, 0);
        }
        else Onizleme.Tak(kem, elde, elde.tip == SilahTip.Yay ? "item.L" : "item.R", govde);
        if (kt) Onizleme.Tak(kem, kalkan, "item.L", govde);
        string durus = elde.tip switch { SilahTip.CiftEl => "D_k2", SilahTip.Mizrak => "D_mz", SilahTip.Yay => "D_yay", SilahTip.Arbalet => "D_arb", SilahTip.Sancak => "D_snc", _ => kt ? "D_kk" : "D_k1" };
        an.Play(durus, 1, 0);
        an.SetLayerWeight(1, 1);
        an.SetLayerWeight(2, 1);
    }

    void KahramanKur(SeferMotoru m, Vector3 p)
    {
        if (Savas.Zemin(p + Vector3.up * 3, 8, out var z)) p = z;
        var d = m != null ? Esyalar.Donanim(m.d.oyuncu) : DonanimSecimi.Varsayilan(0);
        d.migfer = "tac";
        d.pelerin = "ek_pelerin";
        d.silahlar = new[] { "kilic_sancak", "", "", "" };
        var v = Varliklar.I;
        var o = new GameObject("Hukumdar");
        o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 180, 0));
        var pal = KarakterKur.BirimPalet(m != null ? m.d.oyuncu.kultur : 0, 4);
        pal.a = SancakUret.Renk(sancak.renkA);
        pal.b = SancakUret.Renk(sancak.renkB);
        var mesh = KarakterKur.Al(v.insan, d.Parcalar(Tanimlar.Birim(0, Sinif.Komutan)), pal);
        KarakterKur.Kur(v.insanIskelet, mesh, o.transform, out var an, out var kem);
        SilahTak(new[] { "kilic_sancak" }, kem, o.transform, an);
        figurler.Add(new Figur { an = an, kok = o.transform, faz = .2f, bekle = 99 });
        kahraman = o.transform;
    }

    void ArayuzKur()
    {
        var c = UI.Tuval("SinematikTuval", 60);
        c.transform.SetParent(transform);
        var k = (RectTransform)c.transform;
        serit1 = Serit(k, 1);
        serit2 = Serit(k, 0);
        var y = UI.Dolu(k, "yazi");
        yaziG = y.gameObject.AddComponent<CanvasGroup>();
        yaziG.alpha = 0;
        armaI = UI.Resim(UI.R(y, "arma", new Vector2(.5f, .5f), new Vector2(0, 190), new Vector2(190, 190)), "arma_a");
        armaI.sprite = SancakUret.Arma(sancak);
        armaI.enabled = false;
        baslik = UI.Yazi(y, "", 84, new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(1700, 120), TextAlignmentOptions.Center, UI.Altin, true);
        altYazi = UI.Yazi(y, "", 32, new Vector2(.5f, .5f), new Vector2(0, -62), new Vector2(1500, 60), TextAlignmentOptions.Center, UI.Krem);
        UI.Golge(baslik, .7f);
        UI.Golge(altYazi);
        var g = UI.Yazi(k, "Esc: geç", 18, new Vector2(1, 0), new Vector2(-30, 24), new Vector2(200, 26), TextAlignmentOptions.Right, UI.Soluk);
        UI.Golge(g);
        perde = UI.Resim(UI.Dolu(k, "perde"), null, Color.black);
    }

    static Image Serit(RectTransform k, float y)
    {
        var r = UI.R(k, "serit", new Vector2(.5f, y), Vector2.zero, new Vector2(0, 118));
        r.anchorMin = new Vector2(0, y);
        r.anchorMax = new Vector2(1, y);
        return UI.Resim(r, null, Color.black);
    }

    // ------------------------------------------------------------------ akis
    IEnumerator Akis(SeferMotoru m)
    {
        string yer = m != null ? m.Yer(haritaYer).ad : "Kargayuva", kad = m != null ? m.DevletAl(SeferMotoru.OYUNCU).ad : "Demir Sancak Krallığı", ad = m != null ? m.d.oyuncu.ad : "Alp";
        var avlu = harita.avlu.position;
        StartCoroutine(Perde(1, 0, 1.6f));
        Yazi(yer, m != null ? $"{m.d.Gun}. günün şafağı" : "Şafak", 4.4f);
        yield return Cekim(new Vector3(26, 5, -58), new Vector3(15, 11, -40), new Vector3(0, 7, 0), new Vector3(-6, 13, 30), 6.2f, 44, 40);

        // sancak yukselir
        Ses.Cal2("boru_hucum", .9f);
        StartCoroutine(SancakCek(6.4f));
        // damda duran birinin gozunden: sancak onumuzden gokyuzune yukselir
        yield return Cekim(direkAlt + new Vector3(5.0f, -.4f, -5.7f), direkAlt + new Vector3(4.3f, 2.9f, -4.9f), direkAlt, direkUst, 6.8f, 46, 42, () => bez.position + bez.right * 1.25f - Vector3.up * .9f);

        // ordu kutlar
        Kutla();
        Ses.Cal2("nara_ordu", 1);
        yield return Cekim(avlu + new Vector3(-1.5f, 1.5f, -15), avlu + new Vector3(1.2f, 2.3f, -5), avlu + new Vector3(0, 2.6f, 8), avlu + new Vector3(0, 1.7f, 9), 6.4f, 52, 46);

        // hukumdar
        Hukumdar();
        armaI.enabled = true;
        YaziYeri(armaI.rectTransform, -112, 128);                        // yuz acikta kalsin: yazi alt uctebirde
        YaziYeri(baslik.rectTransform, -232, 0);
        YaziYeri(altYazi.rectTransform, -304, 0);
        Yazi(kad.ToUpper(new System.Globalization.CultureInfo("tr-TR")), $"Hükümdar {ad}. \"Sancak düşmedikçe savaş bitmez.\"", 7.4f);
        Ses.Cal2("zafer", .8f);
        var h = kahraman.position;
        yield return Cekim(h + new Vector3(1.9f, .9f, -3.4f), h + new Vector3(-1.2f, 1.1f, -4.6f), h + Vector3.up * 1.30f, h + Vector3.up * 1.05f, 7.6f, 38, 42);
        yield return Perde(0, 1, 1.1f);
        Bitir();
    }

    static void YaziYeri(RectTransform r, float y, float boy)
    {
        r.anchoredPosition = new Vector2(0, y);
        if (boy > 0) r.sizeDelta = new Vector2(boy, boy);
    }

    IEnumerator Cekim(Vector3 a, Vector3 b, Vector3 ba, Vector3 bb, float sure, float fa, float fb, System.Func<Vector3> hedef = null)
    {
        for (float t = 0; t < sure && !atla; t += Time.deltaTime)
        {
            float u = Mathf.SmoothStep(0, 1, t / sure);
            var p = Vector3.Lerp(a, b, u);
            if (Physics.Raycast(p + Vector3.up * 40, Vector3.down, out var z, 80, 1 << 8)) p.y = Mathf.Max(p.y, z.point.y + .5f);
            var bak = hedef != null ? hedef() : Vector3.Lerp(ba, bb, u);
            p += new Vector3(Mathf.PerlinNoise(Time.time * .7f, 0) - .5f, Mathf.PerlinNoise(0, Time.time * .8f) - .5f, 0) * .05f;
            kam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(bak - p));
            kam.fieldOfView = Mathf.Lerp(fa, fb, u);
            yield return null;
        }
    }

    IEnumerator SancakCek(float sure)
    {
        for (float t = 0; t < sure; t += Time.deltaTime)
        {
            float u = Mathf.Clamp01(t / (sure * .86f));
            bez.position = Vector3.Lerp(direkAlt, direkUst, u * u * (3 - 2 * u)) + Vector3.up * Mathf.Sin(t * 5) * .03f * (1 - u);
            yield return null;
        }
        bez.position = direkUst;
    }

    void Kutla() { foreach (var f in figurler) if (f.bekle < 50) f.kutluyor = true; }

    void Hukumdar()
    {
        var f = figurler[figurler.Count - 1];
        foreach (var x in figurler) if (x.kok == kahraman) f = x;
        f.an.CrossFadeInFixedTime("nara", .25f, 1);
    }

    void Yazi(string a, string b, float sure) => StartCoroutine(YaziAkis(a, b, sure));

    IEnumerator YaziAkis(string a, string b, float sure)
    {
        baslik.text = a;
        altYazi.text = b;
        for (float t = 0; t < sure; t += Time.deltaTime)
        {
            yaziG.alpha = Mathf.Clamp01(Mathf.Min(t / .8f, (sure - t) / .8f));
            yield return null;
        }
        yaziG.alpha = 0;
    }

    IEnumerator Perde(float a, float b, float sure)
    {
        for (float t = 0; t < sure; t += Time.unscaledDeltaTime)
        {
            perde.color = new Color(0, 0, 0, Mathf.Lerp(a, b, t / sure));
            yield return null;
        }
        perde.color = new Color(0, 0, 0, b);
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && !atla && Time.timeSinceLevelLoad > .8f && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
        {
            atla = true;
            StopAllCoroutines();
            StartCoroutine(Atla());
        }
        float dt = Time.deltaTime;
        foreach (var f in figurler)
        {
            f.faz = Mathf.Repeat(f.faz + dt * .28f, 1);
            f.an.SetFloat(pFaz, f.faz);
            if (!f.kutluyor) continue;
            f.bekle -= dt;
            if (f.bekle > 0) continue;
            f.bekle = Random.Range(1.5f, 2.6f);
            f.an.CrossFadeInFixedTime(Kutlama[Random.Range(0, 2)], .18f, 1, 0);
        }
    }

    IEnumerator Atla()
    {
        yield return Perde(perde.color.a, 1, .35f);
        Bitir();
    }

    void OnDestroy() => KrallikEsya.zorla = null;

    void Bitir()
    {
        if (bitti) return;
        bitti = true;
        Oyun.Dunya();
    }
}
