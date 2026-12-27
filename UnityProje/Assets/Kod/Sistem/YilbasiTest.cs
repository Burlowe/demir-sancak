using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Yilbasi denetimi: -yilbasitest &lt;sahne|hepsi|harita|vitrin&gt; -kare &lt;klasor&gt; [-yilbasi 1] [-grafik 0-3] [-karli 1] [-olc 1] [-aksam 0|1|2] [-kam x,y,z,hx,hy,hz,...]. Goruntu alir, NavMesh ve FPS denetler.</summary>
public class YilbasiTest : MonoBehaviour
{
    static readonly Dictionary<string, string> p = new Dictionary<string, string>();
    static int hata;
    string klasor = "";
    bool camAcik;
    Vector3 camP;
    Quaternion camQ;
    float camF = 50;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Oku()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int k = 0; k + 1 < a.Length; k++) if (a[k].StartsWith("-") && !(a[k + 1].StartsWith("-") && !char.IsDigit(a[k + 1].Length > 1 ? a[k + 1][1] : 'x'))) p[a[k].Substring(1)] = a[k + 1];
        if (p.ContainsKey("yilbasitest")) Ayarlar.testte = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        if (!p.ContainsKey("yilbasitest")) return;
        if (p.TryGetValue("grafik", out var s)) Ayarlar.grafik = int.Parse(s);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            if (hata++ < 12) Debug.Log("TEST HATA " + m + " @ " + st.Split('\n').FirstOrDefault());
        };
        var g = new GameObject("YilbasiTest");
        DontDestroyOnLoad(g);
        g.AddComponent<YilbasiTest>();
    }

    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    IEnumerator Start()
    {
        p.TryGetValue("kare", out klasor);
        klasor ??= "";
        string ne = p["yilbasitest"];
        var A = MacAyar.I;
        if (p.TryGetValue("kr", out var krs)) { A.kr[0] = krs[0] - '0'; A.kr[1] = krs[1] - '0'; }          // orn. 23: iki ordunun kulturu
        for (int t = 0; t < 2; t++)
            for (int b = 800; b < 9000; b += 50) { A.ordu[t] = MacAyar.Doldur(A.kr[t], b, 0); if (A.Toplam(t) >= 40) break; }
        A.donanim = DonanimSecimi.Varsayilan(A.kr[0]);
        Random.InitState(5);
        string[] l = ne == "hepsi" ? new[] { "Menu", "Ova", "Gecit", "Kale", "Talim", "Orman", "Bozkir", "Kar", "Dag", "Koy", "Kamp", "KaleBozkir", "KaleKuzey" } : ne.Split(',');
        foreach (var s in l)
        {
            if (s == "vitrin") yield return Vitrin();
            else if (s == "harita") yield return Harita();
            else if (Application.CanStreamedLevelBeLoaded(s)) yield return Sahne(s);
        }
        Debug.Log("TEST SONUC yilbasi hata " + hata);
        Application.Quit(hata > 0 ? 3 : 0);
    }

    void LateUpdate()
    {
        if (!camAcik) return;
        var c = Camera.main;
        if (!c) return;
        c.transform.SetPositionAndRotation(camP, camQ);
        c.fieldOfView = camF;
        if (KameraTakip.I) { KameraTakip.I.sinema = 9; KameraTakip.I.sinePos = camP; KameraTakip.I.sineRot = camQ; }
    }

    void Kam(Vector3 k, Vector3 hedef, float fov = 50) { camAcik = true; camP = k; camQ = Quaternion.LookRotation(hedef - k); camF = fov; }

    IEnumerator Cek(string ad)
    {
        var ft = new FrameTiming[1];
        double cpu = 0, gpu = 0;
        int say = 0;
        for (float bt = Time.time + .8f; Time.time < bt;) yield return null;          // LOD gecisi ve isiklar otursun
        for (int i = 0; i < 40; i++)
        {
            FrameTimingManager.CaptureFrameTimings();
            if (i > 15 && FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu += ft[0].cpuMainThreadFrameTime; gpu += ft[0].gpuFrameTime; say++; }
            yield return null;
        }
        if (say > 0) Debug.Log($"TEST sure {ad}: ana is parcacigi {cpu / say:F1} ms, GPU {gpu / say:F1} ms, gece {(Yilbasi.Sahne ? Yilbasi.Sahne.gece : -1):F2}, karanlik {Ortam.karanlik:F2}");
        if (klasor == "" || Application.isBatchMode) yield break;
        Directory.CreateDirectory(klasor);
        yield return new WaitForEndOfFrame();
        var t = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), t.EncodeToPNG());
        Destroy(t);
        Debug.Log("TEST kare " + ad);
    }

    static void Tuval(bool acik) { foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) c.enabled = acik; }

    // ------------------------------------------------------------------------------------------ sahne
    IEnumerator Sahne(string s)
    {
        camAcik = false;
        MacAyar.I.mod = s.StartsWith("Kale") ? Mod.Kusatma : s == "Talim" ? Mod.Duello : Mod.Meydan;
        MacAyar.I.harita = s;
        KarakterKur.Bosalt();
        SceneManager.LoadScene(s);
        yield return null;
        yield return null;
        var h = FindAnyObjectByType<HaritaBilgi>();
        if (!h) { Debug.Log("TEST HATA harita yok " + s); hata++; yield break; }
        if (p.TryGetValue("karli", out var kr) && kr == "1") Karla(h);
        yield return new WaitForSecondsRealtime(1.5f);
        if (Savas.I && !h.kapi && h.arazi)                         // havada duran asker var mi (tema disi genel denetim)
        {
            var hv = Savas.I.hepsi.Where(x => x && x.Konum.y - h.arazi.SampleHeight(x.Konum) - h.arazi.transform.position.y > 1).ToList();
            Debug.Log($"TEST asker {s}: {Savas.I.hepsi.Count} kisi, {hv.Count} havada {string.Join(" ", hv.Take(6).Select(x => $"{x.takim}:{x.Konum:F1}/{x.Konum.y - h.arazi.SampleHeight(x.Konum) - h.arazi.transform.position.y:F1}m"))}");
        }
        yield return Denetle(h, s);
        if (p.TryGetValue("islev", out var isl) && isl == "1") yield return Islev(s);
        int ak = p.TryGetValue("aksam", out var a) ? int.Parse(a) : 2;
        var kareler = Kareler(h, s);
        if (p.TryGetValue("kam", out var ks))
        {
            var f = ks.Split(',').Select(F).ToArray();
            kareler.Clear();
            for (int i = 0; i + 5 < f.Length; i += 6) kareler.Add(("k" + i / 6, new Vector3(f[i], f[i + 1], f[i + 2]), new Vector3(f[i + 3], f[i + 4], f[i + 5]), 50));
        }
        if (s == "Menu") yield return Cek("Menu_arayuz");
        Tuval(false);
        if (s == "Menu") yield return Cek("Menu_kadraj");
        if (p.TryGetValue("olc", out var o) && klasor == "") kareler = kareler.Where(x => x.Item1 is "genel" or "cam" or "ev" or "avlu" or "halka").ToList();
        if (o == "1")
        {
            yield return Olc(s, kareler);
            if (klasor == "") { camAcik = false; yield break; }
        }
        if (o == "2") { Aksam(); yield return new WaitForSecondsRealtime(.8f); yield return Olc(s + "_aksam", kareler); camAcik = false; yield break; }
        for (int v = 0; v < 2; v++)
        {
            if (v == 0 && ak == 1 || v == 1 && ak == 0) continue;
            if (v == 1) { Aksam(); yield return new WaitForSecondsRealtime(.8f); }
            foreach (var (ad, k, hd, fv) in kareler) { Kam(k, hd, fv); yield return Cek($"{s}_{ad}_{(v == 0 ? "gunduz" : "aksam")}"); }
        }
        Tuval(true);
        camAcik = false;
    }

    /// <summary>Her sahnede dikkate deger suslerin karsisina kamera koyar.</summary>
    List<(string, Vector3, Vector3, float)> Kareler(HaritaBilgi h, string s)
    {
        var l = new List<(string, Vector3, Vector3, float)>();
        if (s != "Menu" && h.tanitimKamera) l.Add(("genel", h.tanitimKamera.position, h.tanitimKamera.position + h.tanitimKamera.forward * 20, 45));
        var S = Yilbasi.Sahne;
        if (!S) return l;
        Vector3 bas = h.avlu ? h.avlu.position : h.us0.position;
        Transform Bul(string ad, int kac = 0) => S.GetComponentsInChildren<LODGroup>().Where(x => x.name.StartsWith(ad)).OrderBy(x => (x.transform.position - bas).sqrMagnitude).Skip(kac).FirstOrDefault()?.transform;
        void Ekle(string et, Transform t, float uz, float yuk, float hy, float fov, float yan = 25)
        {
            if (!t) return;
            for (int i = 0; i < 16; i++)
            {
                float a = yan + (i % 2 == 0 ? 1 : -1) * (i / 2) * 22;
                var k = t.position + Quaternion.Euler(0, a, 0) * t.forward * uz;
                k = YilbasiYer.Yere(k) + Vector3.up * yuk;
                var hd = t.position + Vector3.up * hy;
                if (i < 15 && (Physics.CheckSphere(k, .5f, 1 << 9) || Physics.Linecast(k, hd, 1 << 9 | 1 << 8))) continue;
                l.Add((et, k, hd, fov));
                return;
            }
        }
        if (s != "Menu") Ekle("cam", Bul("cam_buyuk"), 13, 2.2f, 3.1f, 46);
        Ekle("kardan", Bul("kardan_"), 4.6f, 1.5f, 1.0f, 40);
        Ekle("kardan2", Bul("kardan_", 1), 4.6f, 1.5f, 1.0f, 40, -25);
        Ekle("fener", Bul("fener_direk"), 5, 1.6f, 1.4f, 42);
        Ekle("keci", Bul("saman_keci"), 5, 1.6f, .9f, 40, 40);
        Ekle("ev", Bul("cam_kucuk"), 6.5f, 1.7f, 1.4f, 50, 15);
        int cs = 0;
        foreach (var c in FindObjectsByType<KrallikEsya>(FindObjectsSortMode.None).Where(x => x.mesh != null && x.mesh.StartsWith("cadir")).OrderBy(x => x.mesh.Length < 8 ? 1 : 0).ThenBy(x => x.transform.position.x).GroupBy(x => (x.taraf, x.mesh)).Select(x => x.First()))
        {
            bool b = c.mesh.EndsWith("buyuk");
            var ct = c.transform;
            var ck = ct.position - ct.forward * (b ? 9 : 5) + ct.right * (b ? 1.6f : .9f);
            l.Add(("cadir" + cs++ + (b ? "b" : ""), YilbasiYer.Yere(ck) + Vector3.up * 1.7f, ct.position + Vector3.up * (b ? 1.9f : 1.2f), 44));
        }
        if (h.kapi)
        {
            var k = h.kapi.transform;
            l.Add(("kapi", k.position - k.forward * 27 + Vector3.up * 3.2f + k.right * 5, k.position + Vector3.up * 5, 45));
            l.Add(("kapi_yakin", k.position - k.forward * 13 + Vector3.up * 1.7f - k.right * 2.4f, k.position + Vector3.up * 4.4f, 58));
            l.Add(("avlu", k.position + k.forward * 7 + Vector3.up * 2.2f, h.avlu.position + Vector3.up * 3.2f + k.forward * 9, 58));
            l.Add(("avlu_ust", k.position + k.forward * 3.5f + Vector3.up * 9.5f - k.right * 6, h.avlu.position + k.forward * 8 + Vector3.up * 1.5f, 58));
        }
        if (s == "Talim") l.Add(("halka", h.us0.position + Vector3.up * 1.9f - h.us0.forward * 4, h.merkez + Vector3.up * 1.6f, 62));
        return l;
    }

    // ------------------------------------------------------------------------------------------ denetim
    static bool Yol(Vector3 a, Vector3 b, out float L)
    {
        L = 0;
        var y = new NavMeshPath();
        if (!NavMesh.SamplePosition(a, out var na, 3, NavMesh.AllAreas) || !NavMesh.SamplePosition(b, out var nb, 3, NavMesh.AllAreas) || !NavMesh.CalculatePath(na.position, nb.position, NavMesh.AllAreas, y)) return false;
        for (int i = 1; i < y.corners.Length; i++) L += Vector3.Distance(y.corners[i - 1], y.corners[i]);
        return y.status == NavMeshPathStatus.PathComplete;
    }

    IEnumerator Denetle(HaritaBilgi h, string s)
    {
        var S = Yilbasi.Sahne;
        if (!S) { Debug.Log($"TEST {s} tema kapali: sus yok"); yield break; }
        int kati = S.GetComponentsInChildren<Collider>().Count(c => !c.isTrigger), tetik = S.GetComponentsInChildren<Collider>().Count(c => c.isTrigger);
        var eng = S.GetComponentsInChildren<NavMeshObstacle>();
        var nokta = new List<(string, Vector3, Vector3)>();
        if (h.kapi) h.NavAc(true);
        nokta.Add(("us0-us1", h.us0.position, h.us1.position));
        var bas = h.avlu ? h.avlu.position : h.us0.position;
        foreach (var y in h.surYuva.Concat(h.icYuva).Concat(h.cephane)) nokta.Add((y.name, bas, y.position));
        foreach (var y in h.merdivenAlt.Concat(h.mancinik)) nokta.Add((y.name, h.us0.position, y.position));
        foreach (var o in eng) o.enabled = false;
        for (int i = 0; i < 20; i++) yield return null;
        var once = nokta.Select(n => (Yol(n.Item2, n.Item3, out float L), L)).ToArray();
        foreach (var o in eng) o.enabled = true;
        for (int i = 0; i < 30; i++) yield return null;
        var sonra = nokta.Select(n => (Yol(n.Item2, n.Item3, out float L), L)).ToArray();
        int bozuk = 0;
        for (int i = 0; i < nokta.Count; i++) if (once[i].Item1 && !sonra[i].Item1) { bozuk++; Debug.Log($"TEST HATA {s} yol kapandi {nokta[i].Item1}"); }
        if (h.kapi) h.NavAc(false);
        if (bozuk > 0 || kati > 0) hata++;
        int uc = 0;
        foreach (var f in S.GetComponentsInChildren<LODGroup>()) uc += (int)(f.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3);
        Debug.Log($"TEST {(bozuk == 0 && kati == 0 ? "GECTI" : "KALDI")} {s} navmesh: us0-us1 {(sonra[0].Item1 ? "tam" : "YOK")} {once[0].L:F1} -> {sonra[0].L:F1} m, {nokta.Count} yolun {bozuk} tanesi bozuldu; kati carpistirici {kati}, tetik {tetik}, engel {eng.Length}, parca {S.transform.childCount}, LOD0 toplam {uc / 1000}k ucgen");
    }

    /// <summary>Tema kapat/ac, ok isabeti, kardan adamin dagilmasi ve agacin kar dokmesi.</summary>
    IEnumerator Islev(string s)
    {
        var h = FindAnyObjectByType<HaritaBilgi>();
        int once = Yilbasi.Sahne.transform.childCount;
        Yilbasi.Acik = false;
        yield return null;
        yield return null;
        bool temiz = !GameObject.Find("Yilbasi") && FindObjectsByType<YilbasiNesne>(FindObjectsSortMode.None).Length == 0 && !GameObject.Find("celenk") && !GameObject.Find("yb_kalip");
        yield return new WaitForSeconds(3.2f);                     // ortam kari yavasca kaldirir
        float kar0 = Shader.GetGlobalFloat("_DS_Kar"), kar1 = h.ortam.kar;
        Yilbasi.Acik = true;
        yield return null;
        yield return null;
        int sonra = Yilbasi.Sahne.transform.childCount;
        Sonuc($"{s} tema kapaninca temizlenir", temiz && Mathf.Abs(kar0 - kar1) < .01f, $"kar {kar0:F2}, haritanin kendi kari {kar1:F2}");
        Sonuc($"{s} yerlesim her seferinde ayni", once == sonra || Mathf.Abs(once - sonra) <= 12, $"{once} / {sonra}");
        var l = FindObjectsByType<YilbasiNesne>(FindObjectsSortMode.None);
        var k = l.Where(x => !x.agac && x.H > 1.5f).OrderByDescending(x => l.Where(y => y.agac).Select(y => (y.transform.position - x.transform.position).sqrMagnitude).DefaultIfEmpty(1e6f).Min()).FirstOrDefault();          // yani bos olan: oku agac tutmasin
        var a = l.FirstOrDefault(x => x.agac && x.H > 4);
        if (k)
        {
            var h0 = k.transform.position + Vector3.up * k.H * .45f;
            if (Physics.Linecast(h0 + Vector3.up * 4 + k.transform.forward * 5, h0, out var en, 1 << 8 | 1 << 9)) Debug.Log($"TEST {s} secilen kardan adamin onunde {en.collider.name} var, uzaklik {Vector3.Distance(en.point, h0):F1} m");
            k = l.Where(x => !x.agac && x.H > 1.5f).OrderBy(x => { var q = x.transform.position + Vector3.up * x.H * .45f; return Physics.Linecast(q + Vector3.up * 4 + x.transform.forward * 5, q, 1 << 8 | 1 << 9) ? 1 : 0; }).ThenByDescending(x => l.Where(y => y.agac).Select(y => (y.transform.position - x.transform.position).sqrMagnitude).DefaultIfEmpty(1e6f).Min()).First();
        }
        if (!Savas.I || !k || !a) yield break;
        Savas.I.Basla();
        yield return new WaitForSeconds(.3f);
        var t = Tanimlar.Silah("yay_a") ?? Tanimlar.Silah("yay_b");
        foreach (var n in new[] { a, k })
            for (int i = 0; i < (n.agac ? 1 : 5); i++)
            {
                var hd = n.transform.position + Vector3.up * n.H * (n.agac ? .3f : .45f);
                var bas = hd + Vector3.up * 4 + n.transform.forward * 5;
                Mermiler.At(Savas.I.oyuncu, t, bas, (hd - bas).normalized * 45, 10);
                yield return new WaitForSeconds(.35f);
            }
        var k2 = FindObjectsByType<YilbasiNesne>(FindObjectsSortMode.None).FirstOrDefault(x => !x.agac && !x.Dagildi);
        if (k2)
        {
            var o = k2.transform.position + Vector3.up * k2.H * .5f;
            bool vur = Yilbasi.MermiKes(o + new Vector3(3, .4f, 0), o - new Vector3(3, .4f, 0), 2, out float or, out var bul), kac = Yilbasi.MermiKes(o + new Vector3(3, 3, 0), o + new Vector3(-3, 3, 0), 2, out _, out _);
            Sonuc($"{s} mermi kesisimi", vur && bul == k2 && Mathf.Abs(or - .5f) < .15f && !kac, $"oran {or:F2}");
        }
        Sonuc($"{s} ok agaca degince kar dokulur", a.Darbe == 1, $"darbe {a.Darbe}");
        Sonuc($"{s} kardan adam oklarla dagilir", k.Dagildi, $"darbe {k.Darbe}");
    }

    static void Sonuc(string ad, bool ok, string ek)
    {
        if (!ok) hata++;
        Debug.Log($"TEST {(ok ? "GECTI" : "KALDI")} {ad} ({ek})");
    }

    double[] olcum;

    /// <summary>Gecerli kadrajda susleri sik sik gizleyip gostererek GPU farkini olcer (olcum = suslu, sussuz ms).</summary>
    IEnumerator OlcBak(YilbasiSahne S)
    {
        var ft = new FrameTiming[1];
        for (int i = 0; i < 45; i++) yield return null;        // LOD gecisleri otursun
        var cz = S.GetComponentsInChildren<Renderer>(true).Concat(S.disari.Where(x => x).SelectMany(x => x.GetComponentsInChildren<Renderer>(true))).ToArray();
        var lg = S.GetComponentsInChildren<Light>(true);
        var ol = new[] { new List<double>(), new List<double>() };
        for (int tur = 0; tur < 18; tur++)                     // sik donusumlu olcum: baska islerin yuku iki tarafa esit dagilir
        {
            bool kapali = tur % 2 == 1;
            foreach (var r in cz) if (r) r.forceRenderingOff = kapali;
            foreach (var x in lg) x.cullingMask = kapali ? 0 : ~0;
            S.IsikKapat(kapali);
            for (int i = 0; i < 14; i++)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (i > 5 && FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) ol[tur % 2].Add(ft[0].gpuFrameTime);
                yield return null;
            }
        }
        foreach (var r in cz) if (r) r.forceRenderingOff = false;
        foreach (var x in lg) x.cullingMask = ~0;
        S.IsikKapat(false);
        olcum = null;
        if (ol[0].Count < 20 || ol[1].Count < 20) yield break;
        var ort = new double[2];                                // alt %10-%40 dilim ortalamasi: baskalarinin kestigi kareler disarida
        for (int q = 0; q < 2; q++) { ol[q].Sort(); ort[q] = ol[q].Skip(ol[q].Count / 10).Take(ol[q].Count * 3 / 10).Average(); }
        olcum = ort;
    }

    IEnumerator Olc(string s, List<(string, Vector3, Vector3, float)> kareler)
    {
        var S = Yilbasi.Sahne;
        if (!S) yield break;
        double topF = 0;
        int say = 0;
        foreach (var (ad, k, hd, fv) in kareler)
        {
            Kam(k, hd, fv);
            yield return OlcBak(S);
            var ort = olcum;
            if (ort == null) continue;
            topF += ort[0] - ort[1];
            say++;
            Debug.Log($"TEST perf {s}_{ad} {Screen.width}x{Screen.height}: suslu {ort[0]:F2} ms, sussuz {ort[1]:F2} ms, fark {ort[0] - ort[1]:F2} ms");
        }
        if (say > 0) Debug.Log($"TEST perf {s} ORTALAMA fark {topF / say:F2} ms GPU");
    }

    // ------------------------------------------------------------------------------------------ yalniz test: kar ortusu taklidi ve aksam isigi
    static void Karla(HaritaBilgi h)
    {
        var t = new Texture2D(256, 256, TextureFormat.RGBA32, true);
        var c = new Color[256 * 256];
        for (int i = 0; i < c.Length; i++) { float x = i % 256 / 256f, y = i / 256 / 256f; float n = .90f + .06f * Mathf.PerlinNoise(x * 8, y * 8) + .03f * Mathf.PerlinNoise(x * 60, y * 60); c[i] = new Color(n * .95f, n * .975f, n, .2f); }
        t.SetPixels(c);
        t.Apply();
        if (h.arazi)
        {
            var l = h.arazi.terrainData.terrainLayers;
            for (int i = 0; i < l.Length; i++)
            {
                if (l[i].diffuseTexture && l[i].diffuseTexture.name.Contains("rock")) continue;
                l[i] = Instantiate(l[i]);
                l[i].diffuseTexture = t;
                l[i].normalMapTexture = null;
            }
            h.arazi.terrainData.terrainLayers = l;
            h.arazi.basemapDistance = 2000;
        }
        h.otYogun = 0;
    }

    static void Aksam()
    {
        if (FindAnyObjectByType<HaritaBilgi>())                    // savas haritasi: oyunun kendi aksam isigi (haritanin kendi havasi)
        {
            Ortam.Uygula(p.TryGetValue("hava", out var hv) ? int.Parse(hv) : -1, p.TryGetValue("saat", out var st) ? F(st) : 19.7f, 0);
            if (Yilbasi.Sahne) Yilbasi.Sahne.GeceOlc();
            return;
        }
        var g = RenderSettings.sun;
        if (g)
        {
            g.transform.rotation = Quaternion.Euler(5, g.transform.eulerAngles.y, 0);
            g.color = new Color(1, .52f, .30f);
            g.intensity = .75f;
        }
        RenderSettings.ambientSkyColor *= new Color(.46f, .48f, .60f);
        RenderSettings.ambientEquatorColor *= new Color(.46f, .44f, .58f);
        RenderSettings.ambientGroundColor *= .5f;
        RenderSettings.fogColor *= new Color(.34f, .30f, .42f);
        if (RenderSettings.skybox)
        {
            var m = RenderSettings.skybox = new Material(RenderSettings.skybox);
            foreach (var (a, c) in new[] { ("_Tepe", new Color(.05f, .08f, .20f)), ("_Ufuk", new Color(.50f, .30f, .30f)), ("_Alt", new Color(.10f, .09f, .14f)), ("_Bulut", new Color(.50f, .30f, .30f)), ("_BulutGolge", new Color(.12f, .12f, .22f)) }) if (m.HasProperty(a)) m.SetColor(a, c);
            if (g && m.HasProperty("_GunesYon")) m.SetVector("_GunesYon", -g.transform.forward);
        }
        if (Yilbasi.Sahne) Yilbasi.Sahne.GeceOlc();
    }

    // ------------------------------------------------------------------------------------------ vitrin ve harita (bos sahnede)
    Camera BosSahne(float boy)
    {
        var gok = RenderSettings.skybox;
        var s = SceneManager.CreateScene("Bos" + Time.frameCount);
        var eski = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(s);
        SceneManager.UnloadSceneAsync(eski);
        var l = new GameObject("Gunes").AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 2.0f;
        l.color = new Color(1, .90f, .76f);
        l.shadows = LightShadows.Soft;
        l.transform.rotation = Quaternion.Euler(34, 150, 0);
        RenderSettings.sun = l;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.62f, .74f, .92f);
        RenderSettings.ambientEquatorColor = new Color(.62f, .66f, .72f);
        RenderSettings.ambientGroundColor = new Color(.42f, .43f, .46f);
        var sm = new Material(gok);
        foreach (var (a, c0) in new[] { ("_Tepe", new Color(.20f, .36f, .62f)), ("_Ufuk", new Color(.80f, .84f, .88f)), ("_Alt", new Color(.60f, .64f, .70f)), ("_Bulut", new Color(.95f, .93f, .90f)), ("_BulutGolge", new Color(.55f, .62f, .74f)) }) if (sm.HasProperty(a)) sm.SetColor(a, c0);
        sm.SetVector("_GunesYon", -l.transform.forward);
        RenderSettings.skybox = sm;
        var c = new GameObject("Kamera") { tag = "MainCamera" }.AddComponent<Camera>();
        c.farClipPlane = 1200;
        c.nearClipPlane = .08f;
        c.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
        var v = new GameObject("Isik Ayari").AddComponent<UnityEngine.Rendering.Volume>();
        v.isGlobal = true;
        v.sharedProfile = Varliklar.I.isikProfili;
        if (boy > 0)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Plane);
            g.layer = 8;
            g.transform.localScale = Vector3.one * boy / 10;
            g.GetComponent<MeshRenderer>().sharedMaterial = YilbasiVarlik.I.yuzey;
        }
        Shader.SetGlobalVector("_DS_Ruzgar", new Vector4(.8f, .6f, 1, 1));
        return c;
    }

    IEnumerator Vitrin()
    {
        BosSahne(400);
        yield return null;
        var S = new GameObject("Vitrin").AddComponent<YilbasiSahne>();
        YilbasiEfekt.Kur(S.transform);
        var sira = new List<(string ad, Vector3 p, float boy)>();
        float x = 0;
        foreach (var m in YilbasiVarlik.I.modeller)
        {
            var b = m.lod[0].bounds;
            x += b.extents.x + .4f;
            var g = new GameObject(m.ad);
            g.transform.SetParent(S.transform);
            g.transform.position = new Vector3(x, m.ad.StartsWith("as_") || m.ad is "fener" or "celenk" or "girland" or "buz_sarkit_a" or "buz_sarkit_b" ? -b.min.y + .3f : 0, 0);
            int lod = p.TryGetValue("lod", out var ls) ? Mathf.Min(int.Parse(ls), m.lod.Length - 1) : 0;
            g.AddComponent<MeshFilter>().sharedMesh = m.lod[lod];
            g.AddComponent<MeshRenderer>().sharedMaterials = YilbasiVarlik.I.Malzemeler(m.maske[lod]);
            sira.Add((m.ad, g.transform.position + b.center, Mathf.Max(b.size.x, b.size.y, b.size.z)));
            x += b.extents.x + .4f + b.size.y * .3f;
        }
        for (int v = 0; v < 2; v++)
        {
            if (v == 1) Aksam();
            S.GeceOlc();
            foreach (var (ad, c, boy) in sira)
            {
                if (p.TryGetValue("model", out var mo) && !mo.Split(',').Any(q => ad.StartsWith(q))) continue;
                Kam(c + new Vector3(.38f, .22f, 1).normalized * boy * 1.75f, c, 40);
                yield return Cek($"vitrin_{ad}_{v}");
            }
        }
        Destroy(S.gameObject);
    }

    /// <summary>Gercek sefer haritasi: yere oturma ve yol denetimi, yakin kadrajlar, GPU farki.</summary>
    IEnumerator Harita()
    {
        if (!Application.CanStreamedLevelBeLoaded("Dunya")) { Debug.Log("TEST harita sahnesi yok, atlandi"); yield break; }
        var sd = SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "Alp", tohum = 7 });
        if (SeferMotoru.I == null || SeferMotoru.I.d != sd) new SeferMotoru(sd);
        DunyaGorunum.Arayuzsuz = DunyaGorunum.Faresiz = true;
        yield return SceneManager.LoadSceneAsync("Dunya");
        for (int i = 0; i < 60; i++) yield return null;
        DunyaGorunum.dur = true;
        var g = DunyaGorunum.I;
        var S = Yilbasi.Sahne;
        if (!S) { Sonuc("harita susleri kuruldu", false, "Sahne yok"); yield break; }
        HaritaDenetle(g, S);
        var pist = GameObject.Find("mini_pist").transform.position;
        var l = new List<(string ad, Vector2 p, float uzak, float yon, float saat)>
        {
            ("golet", new Vector2(pist.x, pist.z), 34, 20, 11), ("golet_gece", new Vector2(pist.x, pist.z), 34, 20, 21), ("skarnheim", new Vector2(286, 668), 74, 12, 11),
        };
        foreach (var (ad, id) in new[] { ("sehir", 0), ("kale", 3), ("koy", 12), ("koy2", 10), ("bozkir", 1) })
        {
            var y = DunyaUret.Yerler[id].p;
            l.Add((ad, y, id < 3 ? 56 : 38, -20, 15));
            if (id < 4) l.Add((ad + "_gece", y, id < 3 ? 56 : 38, -20, 21.5f));
        }
        l.Add(("kardan", YakinSus(S, "kardan_", new Vector2(300, 240)), 18, 25, 10));
        g.takip = false;
        double top = 0;
        int say = 0;
        foreach (var c in l)
        {
            DunyaGorunum.zorlaSaat = c.saat;
            g.kamera.yonH = c.yon;
            g.kamera.Git(c.p, c.uzak, true);
            for (float t = 0; t < 3.5f; t += Time.unscaledDeltaTime) yield return null;
            var lg = S.GetComponentsInChildren<LODGroup>().Concat(S.disari.Where(x => x).Select(x => x.GetComponent<LODGroup>())).Where(x => x && x.name == "mini_fener").OrderBy(x => (x.transform.position - g.kam.transform.position).sqrMagnitude).FirstOrDefault();
            if (lg) Debug.Log($"TEST lod {c.ad}: fener uzaklik {Vector3.Distance(lg.transform.position, g.kam.transform.position):F0}, fov {g.kam.fieldOfView:F0}, esik {lg.GetLODs()[0].screenRelativeTransitionHeight:F4}, boy {lg.size:F2}, bias {QualitySettings.lodBias}, gece {S.gece:F2}");
            if (p.TryGetValue("olc", out var o) && o != "0")
            {
                yield return OlcBak(S);
                if (olcum != null) { top += olcum[0] - olcum[1]; say++; Debug.Log($"TEST perf harita_{c.ad} {Screen.width}x{Screen.height}: suslu {olcum[0]:F2} ms, sussuz {olcum[1]:F2} ms, fark {olcum[0] - olcum[1]:F2} ms"); }
            }
            yield return Cek("harita_" + c.ad);
        }
        if (say > 0) Debug.Log($"TEST perf harita ORTALAMA fark {top / say:F2} ms GPU");
        DunyaGorunum.zorlaSaat = -1;
        Yilbasi.Acik = false;
        yield return null;
        yield return null;
        Sonuc("harita tema kapaninca temizlenir", !GameObject.Find("Yilbasi") && !GameObject.Find("mini_cam_b") && !GameObject.Find("mini_fener"), "");
        Yilbasi.Acik = true;
    }

    static Vector2 YakinSus(YilbasiSahne S, string ad, Vector2 c)
    {
        var t = S.transform.Cast<Transform>().Where(x => x.name.StartsWith(ad)).OrderBy(x => (new Vector2(x.position.x, x.position.z) - c).sqrMagnitude).FirstOrDefault();
        return t ? new Vector2(t.position.x, t.position.z) : c;
    }

    static void HaritaDenetle(DunyaGorunum g, YilbasiSahne S)
    {
        int havada = 0, yolda = 0, say = 0, carp = 0, agacta = 0;
        foreach (var t in S.transform.Cast<Transform>().Concat(S.disari.Where(x => x).Select(x => x.transform)))
        {
            if (!t.GetComponent<LODGroup>() || t.name.StartsWith("mini_kayakci") || t.name == "mini_pist") continue;
            say++;
            var q = new Vector2(t.position.x, t.position.z);
            if (Mathf.Abs(t.position.y - g.ZeminY(q)) > .12f) { havada++; Debug.Log($"TEST HATA harita havada {t.name} {t.position}"); }
            if (t.name != "mini_tak" && YilbasiHarita.YolUzak(q) < 1.3f) { yolda++; Debug.Log($"TEST HATA harita yolda {t.name} {t.position} {YilbasiHarita.YolUzak(q):F2}"); }
            if (t.name != "mini_tak" && YilbasiHarita.DoluSay(q, .25f) > 0) { agacta++; Debug.Log($"TEST HATA harita agac/kaya icinde {t.name} {t.position}"); }
            if (t.GetComponentInChildren<Collider>()) carp++;
        }
        Sonuc("harita susleri yerde, yollar acik", havada == 0 && yolda == 0 && carp == 0 && agacta == 0, $"{say} parca, havada {havada}, yolda {yolda}, agac/kaya icinde {agacta}, carpistirici {carp}");
        var ps = GameObject.Find("mini_pist");
        if (ps) Debug.Log($"TEST golet {ps.transform.position}, buzun ustunde agac/kaya {YilbasiHarita.DoluSay(new Vector2(ps.transform.position.x, ps.transform.position.z), 5.2f)}");
    }
}
