using System.Collections.Generic;
using UnityEngine;

/// <summary>Sahne tarifleri: kamp, ev, kale kapisi, avlu, sur, cit, meydan, talim halkasi ve ana menu kadraji. Yerlesim sahne adindan turetilen tohumla hep aynidir.</summary>
public static class YilbasiSahneKur
{
    class Esya
    {
        public string tur;
        public Transform t;
        public Bounds b;                                          // yerel sinir
        public bool sivri;                                        // haydut cadiri: onu acik, sirik catkili koni
    }

    static HaritaBilgi h;
    static YilbasiSahne S;
    static YilbasiYer Y;
    static Transform kok;
    static readonly List<Esya> esya = new List<Esya>();
    static int kardanSira;

    static float Yon(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    static Vector3 Duz(Vector3 v) { v.y = 0; return v.normalized; }
    static IEnumerable<Esya> Tur(params string[] adlar)
    {
        foreach (var e in esya) foreach (var a in adlar) if (e.tur == a) { yield return e; break; }
    }

    /// <summary>Verilen turdeki esyalar, iki ordu arasindaki ana yola yakinlik sirasiyla.</summary>
    static List<Esya> YolaGore(params string[] adlar)
    {
        var l = new List<Esya>(Tur(adlar));
        l.Sort((a, b) =>
        {
            int k = Y.YolUzak(a.t.position).CompareTo(Y.YolUzak(b.t.position));
            return k != 0 ? k : a.t.position.x.CompareTo(b.t.position.x);
        });
        return l;
    }

    public static void Kur(HaritaBilgi harita, YilbasiSahne s)
    {
        h = harita;
        S = s;
        kok = s.transform;
        YilbasiSus.OrtakSil();
        string ad = h.gameObject.scene.name;
        int tohum = 17;
        foreach (char c in ad) tohum = tohum * 31 + c;
        kardanSira = tohum & 3;
        Physics.SyncTransforms();
        var kr = System.Diagnostics.Stopwatch.StartNew();
        Topla();
        long k0 = kr.ElapsedMilliseconds;
        Y = new YilbasiYer(h, tohum);
        foreach (var e in esya)                                    // carpistiricisi olmayan esyalar (direk, mesale, kazik...) da dolu sayilir
        {
            float r = Mathf.Max(e.b.extents.x, e.b.extents.z) * Mathf.Abs(e.t.lossyScale.x);
            if (e.t.GetComponent<Collider>() || r > 4 || e.tur.StartsWith("LOD") || e.tur.StartsWith("ates")) continue;
            Y.Yasakla(e.t.TransformPoint(new Vector3(e.b.center.x, 0, e.b.center.z)), Mathf.Clamp(r * .8f, .3f, 3));
        }
        foreach (var a in h.atesler) if (a) S.AtesEkle(a.position);
        if (ad == "Menu") Menu();
        else
        {
            if (h.kapi) Kapi();
            if (h.avlu) Avlu();
            foreach (var e in Tur("cadir_buyuk")) Kamp(e);
            if (h.yaricap < 30) Talim();
            else if (!h.avlu) Meydan();
        }
        foreach (var e in Tur("cadir")) KucukCadir(e);
        // kalabalik koylerde parca sayisi sinirli: ana yola en yakin evler tam, otekiler sade suslenir; citlerin yakin olanlari
        int sira = 0;
        long k1 = kr.ElapsedMilliseconds;
        foreach (var e in YolaGore("ev0", "ev1", "ev2", "ev3", "ev4", "ev5")) Ev(e, sira++ < 9);
        long k2 = kr.ElapsedMilliseconds;
        sira = 0;
        if (h.yaricap >= 30) foreach (var e in YolaGore("cit")) { if (sira++ >= 34) break; Cit(e, true); }
        foreach (var e in Tur("kuyu")) Kuyu(e);
        foreach (var e in Tur("tezgah")) Tezgah(e);
        long k3 = kr.ElapsedMilliseconds;
        Surlar();
        long k4 = kr.ElapsedMilliseconds;
        Savruklar();
        esya.Clear();
        foreach (var c in kalip.Keys) if (c) Object.DestroyImmediate(c.gameObject);
        kalip.Clear();
        if (Ayarlar.testte) Debug.Log($"TEST yilbasi {ad}: {kok.childCount} parca, {S.kaynaklar.Count} isik kaynagi, {S.bacalar.Count} baca; ms: topla {k0}, alan {k1 - k0}, ev {k2 - k1}, cit {k3 - k2}, sur {k4 - k3}, kar {kr.ElapsedMilliseconds - k4}");
    }

    static readonly Dictionary<Collider, Transform> kalip = new Dictionary<Collider, Transform>();
    static readonly string[] yapilar = { "ev", "sur8", "burc", "kule", "kapi_", "ickale", "cadir", "tezgah", "kuyu", "can_kulesi", "degirmen", "gozetleme", "tas_duvar" };

    static bool Ayni(RaycastHit v, Transform t) => kalip.TryGetValue(v.collider, out var a) && a == t;

    /// <summary>Yapinin gorunen orgusunden gecici carpistirici: celenk ve girland tam yuzeye oturur.</summary>
    static void KalipKoy(Transform t, Mesh m)
    {
        var g = new GameObject("yb_kalip") { layer = YilbasiYer.Kalip };
        g.transform.SetPositionAndRotation(t.position, t.rotation);
        g.transform.localScale = t.lossyScale;
        var c = g.AddComponent<MeshCollider>();
        c.sharedMesh = m;
        kalip[c] = t;
    }

    /// <summary>Cadirlar Start'ta ordunun kulturune gore bicim degistirir (yurt, direkli cadir, haydut cadiri): sus o bicime gore asilir.</summary>
    static Mesh KulturOrgu(KrallikEsya e)
    {
        if (e.mesh == null || !e.mesh.StartsWith("cadir")) return null;
        var a = MacAyar.I;
        int t = e.taraf, k;
        if (KrallikEsya.zorla != null) k = KrallikEsya.zorlaKultur;
        else if (KrallikSinematik.bekliyor) k = SeferMotoru.I != null ? SeferMotoru.I.d.oyuncu.kultur : 0;
        else if (h.gameObject.scene.name == "Menu") k = a.kr[0];
        else
        {
            if (a.mod == Mod.Kusatma && !a.oyuncuSaldiran) t = 1 - t;
            k = a.sefer != null ? a.sefer.taraf[t].kultur : a.kr[t];
        }
        if (k <= 0) return null;
        string ad = (k == 1 ? "yurt" : k == 2 ? "direk_cadir" : "haydut_cadir") + (e.mesh.EndsWith("_buyuk") ? "_buyuk" : "");
        return Varliklar.I.Esya(ad + "_A") ?? Varliklar.I.Esya(ad);
    }

    /// <summary>Cadir girisinin ustune celenk: sacaktan (dike yakin en yuksek yuzey) sarkar; her yani egik cadirda yuzeye yatar.</summary>
    static void CadirCelenk(Esya e, Vector3 on, float uz, float y0, float y1, float ol)
    {
        var t = e.t;
        var p = t.position;
        if (e.sivri)                                               // agzi acik koni: siriklarin catildigi yerin onunde asili
        {
            float k = e.tur.EndsWith("buyuk") ? 1.6f : 1, y = 1.62f * k;
            YilbasiSus.Celenk(p + on * (1.55f * k * (1 - y / (2.24f * k)) + .10f) + Vector3.up * y, on, ol * .8f, kok);
            return;
        }
        float ust = -1, onde = -99, egY = -1;
        RaycastHit eg = default;
        for (int tur = 0; tur < 2; tur++)
            for (float y = y1; y >= y0; y -= .07f)
            {
                if (!YilbasiYer.Duvar(p + on * uz + Vector3.up * y, -on, uz, out var v) || !Ayni(v, t)) continue;
                float d = Vector3.Dot(v.point - p, on);
                bool dik = Mathf.Abs(v.normal.y) < .42f;
                if (tur == 0) { if (dik) onde = Mathf.Max(onde, d); if (egY < 0 && !dik && v.normal.y < .85f && y < y1 - .25f) { egY = y; eg = v; } }
                else if (dik && d > onde - .25f && ust < 0) ust = y;
            }
        if (ust > 0) YilbasiSus.Celenk(p + on * (onde + .04f) + Vector3.up * (ust - .30f * ol), on, ol, kok);
        else if (egY > 0) YilbasiSus.Koy("celenk", eg.point + eg.normal * .06f, Quaternion.LookRotation(eg.normal, Vector3.up), ol, kok);
    }

    static void Topla()
    {
        esya.Clear();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string ad = r.name;
            var kaynak = Varliklar.I.Esya(ad);
            if (r.TryGetComponent<KrallikEsya>(out var ke) && !ke.bayrak) { var km = KulturOrgu(ke); if (km) kaynak = km; }
            foreach (string ek in new[] { "_A", "_B", "_b", "_k" }) if (ad.EndsWith(ek)) { ad = ad.Substring(0, ad.Length - 2); break; }
            var mc = r.GetComponent<MeshCollider>();
            var bc = r.GetComponent<BoxCollider>();
            Bounds b;
            if (kaynak) b = kaynak.bounds;
            else if (mc && mc.sharedMesh) b = mc.sharedMesh.bounds;
            else if (bc) b = new Bounds(bc.center, bc.size);
            else
            {
                var w = r.bounds;                                 // carpistiricisi yok: dunya sinirindan yaklasik
                b = new Bounds(r.transform.InverseTransformPoint(w.center), w.size);
            }
            esya.Add(new Esya { tur = ad, t = r.transform, b = b, sivri = kaynak && kaynak.name.StartsWith("haydut") });
            if (kaynak && kaynak.isReadable) foreach (string y in yapilar) if (ad.StartsWith(y)) { KalipKoy(r.transform, kaynak); break; }
        }
        esya.Sort((x, y) =>
        {
            int k = string.CompareOrdinal(x.tur, y.tur);
            if (k == 0) k = x.t.position.x.CompareTo(y.t.position.x);
            return k != 0 ? k : x.t.position.z.CompareTo(y.t.position.z);
        });
        Physics.SyncTransforms();
    }

    // ------------------------------------------------------------------------------------------ kucuk koyucular
    static GameObject Kardan(Vector3 p, Vector3 bak, float ol = 1, int tip = -1)
    {
        if (tip < 0) tip = kardanSira++ % 3;
        Y.Yasakla(p, 1.1f);
        return YilbasiSus.Kardan(tip, p, Yon(bak - p) + Y.R(-14, 14), ol, kok);
    }

    static GameObject Fener(Vector3 p, Vector3 bak)
    {
        Y.Yasakla(p, .7f);
        return YilbasiSus.Koy("fener_direk", p, Yon(bak - p), Y.R(.96f, 1.08f), kok);
    }

    static GameObject Esyalik(string ad, Vector3 p, float yon, float r, float ol = 1)
    {
        Y.Yasakla(p, r);
        if (ad == "kizak" || ad == "saman_keci") S.SesEkle("cingirak", p + Vector3.up * .5f, .26f, 24, true);   // kizak ve keci canlari
        return YilbasiSus.Koy(ad, p, yon, ol, kok);
    }

    static GameObject BuyukCam(Vector3 p, Vector3 bak, float ol)
    {
        Y.Yasakla(p, 2.2f * ol);
        var g = YilbasiSus.Cam(true, p, Yon(bak - p), ol, kok);
        // dibine hediyeler: seyirciye bakan yarim dairede
        string[] hd = { "hediye_a", "hediye_b", "hediye_c" };
        var on = Duz(bak - p);
        for (int i = 0; i < 3; i++)
        {
            var d = Quaternion.Euler(0, (i - 1) * 58 + Y.R(-8, 8), 0) * on;
            var y = YilbasiYer.Yere(p + d * (2.15f * ol + .55f));
            if (Mathf.Abs(y.y - p.y) < .5f) YilbasiSus.Koy(hd[(i + kardanSira) % 3], y, Yon(d) + Y.R(-15, 15), 1, kok);
        }
        return g;
    }

    // ------------------------------------------------------------------------------------------ kamp
    static void Kamp(Esya e)
    {
        var p = e.t.position;
        var on = -e.t.forward;                                     // cadir agzi
        var merkez = h.merkez;
        var bak = p + on * 9;
        // girisin ustune celenk, iki yanina fener
        CadirCelenk(e, on, 8, 1.5f, 3.8f, .85f);
        var sag = Vector3.Cross(Vector3.up, on);
        foreach (int s in new[] { -1, 1 })
            if (Y.Uygun(p + on * 4.6f + sag * s * 1.9f, .3f, 2.2f, out var fy)) Fener(fy, fy + on);
        // buyuk cam: ates ve giris tarafinda
        Vector3 ates = bak;
        float ed = 1e9f;
        foreach (var a in h.atesler) if (a && YilbasiYer.Yatay(a.position, p) < Mathf.Min(ed, 16)) { ed = YilbasiYer.Yatay(a.position, p); ates = a.position; }
        Vector3 agac = p;
        bool var_ = false;
        if (Y.Ara(p, 5.6f, 13, 2.1f, 5, out var cy, q => Vector3.Dot(Duz(q - p), Duz(merkez - p)) * 2.2f - Mathf.Abs(YilbasiYer.Yatay(q, p) - 8) * .3f + Vector3.Dot(Duz(q - p), on), 160) ||
            Y.Ara(p, 5.6f, 16, 1.5f, 4, out cy, null, 160))
        {
            BuyukCam(cy, Vector3.Lerp(bak, merkez, .3f), .86f);
            agac = cy;
            var_ = true;
        }
        // ates basi: bank, kardan adam, kar topu yigini
        if (ed < 1e8f)
        {
            if (Y.Ara(ates, 1.9f, 2.9f, .75f, 1.6f, out var by, null, 60)) Esyalik("bank", by, Yon(ates - by), 1.2f);
            if (Y.Ara(ates, 2.2f, 4, .6f, 1.9f, out var ky, null, 60)) Kardan(ky, ates);
            if (Y.Ara(ates, 2.4f, 5, .6f, .8f, out var ty, null, 60)) Esyalik("kar_topu_yigin", ty, Y.R(0, 360), .8f, 1.1f);
        }
        if (Y.Ara(p, 6, 15, .7f, 2, out var k2, q => Vector3.Dot(Duz(q - p), Duz(merkez - p)) + Y.R(0, .6f))) Kardan(k2, merkez);
        if (Y.Ara(p, 5, 14, 1.0f, 1.8f, out var gy, q => Vector3.Dot(Duz(q - p), Duz(merkez - p)) + Y.R(0, .7f))) Esyalik("saman_keci", gy, Yon(merkez - gy) + Y.R(-35, 35), 1.3f);
        foreach (var a in Tur("araba"))
            if (YilbasiYer.Yatay(a.t.position, p) < 20 && Y.Ara(a.t.position, 2.4f, 5, 1.1f, 1, out var zy)) { Esyalik("kizak", zy, Y.R(0, 360), 1.3f); break; }
        // cadir tepesinden camlara ve sancak diregine fener dizisi
        var tepe = p + Vector3.up * (e.b.max.y - .25f);
        int dizi = 0;
        foreach (var d in Tur("bayrak_direk"))
        {
            float u = YilbasiYer.Yatay(d.t.position, p);
            if (u < 3.2f || u > 15 || dizi >= 2) continue;
            YilbasiSus.FenerDizisi(tepe, d.t.position + Vector3.up * 4.7f, u * .06f + .15f, kok, 1.5f);
            dizi++;
        }
        if (var_) YilbasiSus.FenerDizisi(tepe, agac + Vector3.up * 4.1f, .55f, kok, 1.5f);
    }

    static void KucukCadir(Esya e)
    {
        var on = -e.t.forward;
        float z = e.b.extents.z;
        CadirCelenk(e, on, z + 2, 1.1f, 1.95f, .55f);
        var sag = e.t.right;
        foreach (int s in new[] { -1, 1 })
        {
            if (Y.rs.NextDouble() < .35) continue;
            var p = YilbasiYer.Yere(e.t.position + sag * s * 1.25f + on * Y.R(-.8f, .8f));
            YilbasiSus.Koy("kar_savruk_b", p, Yon(sag * s), Y.R(.8f, 1.15f), kok, false);
        }
        if (Y.rs.NextDouble() < .5 && Y.Uygun(e.t.position + on * (z + 1.1f) + sag * 1.1f, .35f, 1.2f, out var y)) Esyalik(Y.rs.Next(2) == 0 ? "hediye_c" : "hediye_b", y, Yon(on), .8f, .9f);
    }

    // ------------------------------------------------------------------------------------------ ev
    static bool SacakBul(Transform t, float x, float z, float y0, out float y)
    {
        y = 0;
        if (!Physics.Raycast(t.TransformPoint(new Vector3(x, y0, z)), Vector3.up, out var v, 7, 1 << YilbasiYer.Kalip, QueryTriggerInteraction.Ignore)) return false;
        y = t.InverseTransformPoint(v.point).y;
        return v.normal.y < -.2f;
    }

    /// <summary>tam: buz, fener, cam ve hediye de konur; degilse yalniz celenk, girland, baca dumani ve biraz kar.</summary>
    static void Ev(Esya e, bool tam)
    {
        var t = e.t;
        var b = e.b;
        var on = -t.forward;
        float ex = b.extents.x, ez = b.extents.z, hx = ex - .55f;
        // kapi celengi
        float kx = -.4f * hx;
        bool kapi = YilbasiYer.Duvar(t.TransformPoint(new Vector3(kx, 1.75f, -ez - 1.5f)), t.forward, 3, out var v);
        if (kapi) YilbasiSus.Celenk(v.point, on, .82f, kok);
        // on ve arka sacak: buz; on sacak alti: girland + fener
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * (ez - .09f);
            if (!SacakBul(t, 0, z, .6f, out float ys)) continue;
            if (tam) YilbasiSus.Sarkit(t.TransformPoint(new Vector3(-ex + .15f, ys + .01f, z)), t.TransformPoint(new Vector3(ex - .15f, ys + .01f, z)), kok, Y.rs);
            if (s > 0) continue;
            float yg = ys - .10f;
            if (YilbasiYer.Duvar(t.TransformPoint(new Vector3(0, yg, -ez - 1)), t.forward, 3, out var w))
            {
                float zd = t.InverseTransformPoint(w.point).z - .13f;
                int n = hx > 3.2f ? 3 : 2;
                for (int i = 0; i < n; i++)
                {
                    float x0 = -hx + .1f + (2 * hx - .2f) * i / n, x1 = -hx + .1f + (2 * hx - .2f) * (i + 1) / n;
                    YilbasiSus.Girland(t.TransformPoint(new Vector3(x0, yg, zd)), t.TransformPoint(new Vector3(x1, yg, zd)), .30f, on, kok, .85f, i == 0, true, .55f, i + kardanSira);
                }
            }
            // sacaktan sarkan fenerler
            if (tam) foreach (float fx in new[] { kx + 1.0f, hx * .92f }) YilbasiSus.Koy("fener", t.TransformPoint(new Vector3(fx, ys - .02f, z + .08f)), t.eulerAngles.y + 12, 1, kok);
        }
        // kapi yani: kucuk cam + hediye
        if (tam && Y.Uygun(t.TransformPoint(new Vector3(kx - 1.65f, 0, -ez - .15f)), .45f, 1.5f, out var cy)) { Y.Yasakla(cy, .8f); YilbasiSus.Cam(false, cy, Yon(on), 1, kok); }
        if (tam && Y.Uygun(t.TransformPoint(new Vector3(kx + 1.9f, 0, -ez - .35f)), .5f, 1, out var hy)) Esyalik(Y.rs.Next(2) == 0 ? "hediye_a" : "hediye_c", hy, Yon(on), .9f, .95f);
        BacaBul(e);
        // duvar dibi kari
        foreach (var (x, z, d) in new[] { (-hx * .1f + 1.6f, -1, 0f), (hx * .35f, 1, 0), (-hx * .5f, 1, 0), (0f, 0, 1f), (0, 0, -1) })
        {
            if (Y.rs.NextDouble() < (tam ? .22 : .6)) continue;
            var dis = z != 0 ? t.forward * z : t.right * d;
            var bas = t.TransformPoint(new Vector3(z != 0 ? x : 0, .55f, 0)) + dis * 8;
            if (YilbasiYer.Duvar(bas, -dis, 9, out var w) && Ayni(w, t)) SavrukKoy(w.point, w.normal, Y.R(.75f, 1.1f), z != 0);
        }
    }

    /// <summary>Catinin en yuksek kucuk cikintisi = baca.</summary>
    static void BacaBul(Esya e)
    {
        Collider c = null;
        foreach (var k in kalip) if (k.Value == e.t) c = k.Key;
        if (!c) return;
        Vector3 top = Vector3.zero;
        int n = 0;
        float ust = e.b.max.y - .2f;
        for (int i = 0; i < 26; i++)
            for (int j = 0; j < 20; j++)
            {
                var q = new Vector3(Mathf.Lerp(e.b.min.x, e.b.max.x, (i + .5f) / 26), e.b.max.y + 1, Mathf.Lerp(e.b.min.z, e.b.max.z, (j + .5f) / 20));
                if (!c.Raycast(new Ray(e.t.TransformPoint(q), Vector3.down), out var v, 3)) continue;
                if (e.t.InverseTransformPoint(v.point).y < ust) continue;
                top += v.point;
                n++;
            }
        if (n > 0 && n < 30) S.bacalar.Add(top / n + Vector3.up * .1f);
    }

    // ------------------------------------------------------------------------------------------ kale
    static void Kapi()
    {
        var k = h.kapi.transform;
        var dis = -k.forward;
        var sag = k.right;
        // kanatlara celenk (kanat kirilinca birlikte duser)
        foreach (var kn in h.kapi.kanat)
        {
            var r = kn.GetComponent<Renderer>();
            if (!r) continue;
            var c = r.bounds.center;
            var bas = new Vector3(c.x, k.position.y + 2.55f, c.z) + dis * 1.2f;
            if (!YilbasiYer.Duvar(bas, -dis, 2, out var v)) continue;
            var g = YilbasiSus.Celenk(v.point, dis, 1.15f, kok);
            if (!g) continue;
            g.transform.SetParent(kn, true);
            S.disari.Add(g);
        }
        foreach (int yuz in new[] { 1, -1 })                       // dis ve ic cephe
        {
            var d = dis * yuz;
            // kemer ustu buyuk celenk
            float z = -9;
            foreach (float yy in new[] { 4.9f, 5.3f, 5.7f, 6.3f }) if (YilbasiYer.Duvar(k.position + d * 14 + Vector3.up * yy, -d, 16, out var v)) z = Mathf.Max(z, Vector3.Dot(v.point - k.position, d));
            if (z < -8) z = 2;
            YilbasiSus.Celenk(k.position + d * (z + .05f) + Vector3.up * 5.35f, d, 2.1f, kok);
            // on kulelerin ic yuzleri arasinda (ya da duvar boyunca) girland
            var orta = k.position + d * (z + (yuz > 0 ? 1.7f : .22f));
            if (yuz > 0)
            {
                foreach (var (y, sark) in new[] { (6.6f, .75f), (8.6f, .55f) })
                    if (YilbasiYer.Duvar(orta + Vector3.up * y, sag, 7, out var a) && YilbasiYer.Duvar(orta + Vector3.up * y, -sag, 7, out var b))
                        YilbasiSus.Girland(a.point - sag * .05f, b.point + sag * .05f, sark, d, kok, 1.9f, true, true, .75f, (int)y);
                if (YilbasiYer.Duvar(orta + Vector3.up * 5.3f, sag, 7, out var a2) && YilbasiYer.Duvar(orta + Vector3.up * 5.3f, -sag, 7, out var b2)) YilbasiSus.FenerDizisi(a2.point, b2.point, .45f, kok, 1.35f, .95f);
                // kulelerin on yuzu
                foreach (int s in new[] { -1, 1 })
                {
                    var c = k.position + sag * s * 6 + Vector3.up * 5.6f;
                    if (!YilbasiYer.Duvar(c + d * 14, -d, 16, out var w)) continue;
                    YilbasiSus.Girland(w.point - sag * 2.3f + d * .16f, w.point + sag * 2.3f + d * .16f, .6f, d, kok, 1.7f, true, true, .7f, s + 2);
                    var ay = YilbasiYer.Yere(w.point + d * 1.5f);
                    YilbasiSus.Cam(false, ay, Yon(d), 1.25f, kok, false);
                    var fy = YilbasiYer.Yere(w.point + d * 1.9f - sag * s * 2.1f);
                    YilbasiSus.Koy("fener_direk", fy, Yon(-sag * s), 1.1f, kok);
                }
            }
            else
                for (int i = -1; i <= 1; i += 2)
                    YilbasiSus.Girland(k.position + d * (z + .2f) + Vector3.up * 5.5f + sag * i * .9f, k.position + d * (z + .2f) + Vector3.up * 5.5f + sag * i * 6.6f, .7f, d, kok, 1.7f, i < 0, true, .7f, i + 5);
        }
    }

    static void Avlu()
    {
        var a = h.avlu.position;
        var giris = h.kapi ? h.kapi.transform.position : a - Vector3.forward * 20;
        var ileri = Duz(a - giris);
        // avlunun buyuk cami: kapidan girince karsida
        Vector3 cam = a + ileri * 14;
        bool var_ = false;
        foreach (var (r, boy) in new[] { (3.1f, 7f), (2.4f, 6f), (1.7f, 5f) })
        {
            if (!Y.Ara(a, 11.5f, 25, r, boy, out cam, q => Vector3.Dot(Duz(q - giris), ileri) * 7 - Mathf.Abs(YilbasiYer.Yatay(q, a) - 14.5f) * .35f, 260)) continue;
            BuyukCam(cam, a, r > 3 ? 1.12f : r > 2 ? 1 : .8f);
            var_ = true;
            break;
        }
        // camdan cevredeki duvarlara fener dizileri
        if (var_)
        {
            var bas = cam + Vector3.up * 5.3f;
            var secili = new List<float>();
            for (int tur = 0; tur < 2 && secili.Count < 6; tur++)
                for (int i = 0; i < 48 && secili.Count < 6; i++)
                {
                    float ac = i * 137.5f % 360;
                    var d = Quaternion.Euler(0, ac, 0) * Vector3.forward;
                    if (!YilbasiYer.Duvar(cam + Vector3.up * (tur == 0 ? 5.6f : 4.6f), d, 30, out var v) || v.distance < 7 || Mathf.Abs(v.normal.y) > .4f) continue;
                    bool yk = false;
                    foreach (float q in secili) if (Mathf.Abs(Mathf.DeltaAngle(q, ac)) < 38) yk = true;
                    if (yk) continue;
                    secili.Add(ac);
                    YilbasiSus.FenerDizisi(bas, v.point - d * .05f, v.distance * .045f + .1f, kok, 2.3f, .95f);
                }
        }
        // sancak direklerinden kapi duvarina, cama ve birbirine fener dizileri: avlunun ustunde isikli ag
        var dr = new List<Vector3>();
        foreach (var e in Tur("bayrak_direk")) if (YilbasiYer.Yatay(e.t.position, a) < 14 && Mathf.Abs(e.t.position.y - a.y) < 3) dr.Add(e.t.position + Vector3.up * 5.6f);
        for (int i = 0; i < dr.Count; i++)
        {
            if (i > 0) YilbasiSus.FenerDizisi(dr[i - 1], dr[i], .9f, kok, 2, 1);
            if (var_) YilbasiSus.FenerDizisi(dr[i], cam + Vector3.up * 5.6f, 1.1f, kok, 2.2f, 1);
            var yan = Vector3.Cross(Vector3.up, ileri) * Mathf.Sign(Vector3.Dot(dr[i] - a, Vector3.Cross(Vector3.up, ileri)));
            foreach (var d in new[] { Duz(-ileri + yan * .25f), Duz(yan - ileri * .15f) })
                if (YilbasiYer.Duvar(dr[i] + Vector3.down * .3f, d, 34, out var v) && v.distance > 6) YilbasiSus.FenerDizisi(dr[i], v.point - d * .05f, v.distance * .05f, kok, 2.3f, 1);
        }
        // kardan adamlar, keci, bank, kar topu yigini: avlunun kenarlarinda
        for (int i = 0; i < 4; i++)
            if (Y.Ara(a, 10.5f, 24, .7f, 1.9f, out var y, q => -Mathf.Abs(YilbasiYer.Yatay(q, a) - 12) * .2f + Y.R(0, 2.5f))) Kardan(y, a, 1, i % 3);
        if (Y.Ara(a, 10.5f, 22, 1.1f, 1.8f, out var gy, q => -Mathf.Abs(YilbasiYer.Yatay(q, a) - 12.5f) * .2f + Y.R(0, 2))) Esyalik("saman_keci", gy, Yon(a - gy), 1.4f, 1.1f);
        foreach (var at in h.atesler)
            if (at && YilbasiYer.Yatay(at.position, a) < 25 && Y.Ara(at.position, 1.9f, 3, .7f, 1.4f, out var by)) Esyalik("bank", by, Yon(at.position - by), 1.2f);
        for (int i = 0; i < 6; i++)
            if (Y.Ara(a, 10.5f, 26, .4f, 2.2f, out var y, q => Mathf.Min(6, EnYakinFener(q)) + Y.R(0, 1))) Fener(y, a);
        if (Y.Ara(a, 11, 24, .8f, 1, out var ty)) Esyalik("kar_topu_yigin", ty, 0, .9f, 1.2f);
        if (Y.Ara(a, 11, 24, 1.1f, 1, out var zy)) Esyalik("kizak", zy, Y.R(0, 360), 1.3f);
    }

    static float EnYakinFener(Vector3 p)
    {
        float e = 99;
        foreach (var k in S.kaynaklar) if (k.p.y < p.y + 3) e = Mathf.Min(e, YilbasiYer.Yatay(k.p, p));
        return e;
    }

    static void Surlar()
    {
        int n = 0;
        foreach (var e in Tur("sur8", "sur8k", "sur8h", "burc", "ickale"))
        {
            var t = e.t;
            bool ick = e.tur == "ickale";
            float w = ick ? 6.2f : 3.7f * Mathf.Abs(t.lossyScale.x);
            foreach (int s in new[] { -1, 1 })
            {
                if (s > 0 && e.tur == "burc") continue;
                var d = t.forward * s;
                float yk = ick ? 7.2f : 4.95f;
                if (!YilbasiYer.Duvar(t.position + d * 14 + Vector3.up * yk, -d, 16, out var v) || !Ayni(v, t)) continue;
                if (n++ > 44) return;
                var sag = Vector3.Cross(Vector3.up, d).normalized;
                var p = t.position + Vector3.up * yk + d * (Vector3.Dot(v.point - t.position, d) + .17f);
                YilbasiSus.Girland(p - sag * w, p + sag * w, ick ? 1.2f : .75f, d, kok, ick ? 2.1f : 1.7f, true, true, .9f, n & 3);
                if (ick)                                          // ic kale kapisi
                {
                    if (YilbasiYer.Duvar(t.position + d * 14 + Vector3.up * 2.4f, -d, 16, out var q)) YilbasiSus.Celenk(q.point, d, 1.4f, kok);
                    if (YilbasiYer.Duvar(t.position + d * 14 + Vector3.up * 5.6f, -d, 16, out q)) YilbasiSus.Celenk(q.point + d * .1f, d, 2.1f, kok);
                }
                // sacak silmesi altina buz
                if (Y.rs.NextDouble() < .7)
                {
                    var alt = p + d * .02f;
                    if (Physics.Raycast(alt - Vector3.up * .3f, Vector3.up, out var u, 2.5f, 1 << YilbasiYer.Kalip) && u.normal.y < -.5f)
                        YilbasiSus.Sarkit(new Vector3(alt.x, u.point.y + .01f, alt.z) - sag * w * .9f, new Vector3(alt.x, u.point.y + .01f, alt.z) + sag * w * .9f, kok, Y.rs, .9f);
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------ cit, kuyu, tezgah
    static void Cit(Esya e, bool seyrek, float yuz = -1)
    {
        var t = e.t;
        float sx = t.lossyScale.x;
        var d = t.forward * yuz;
        for (int i = 0; i < 2; i++)
        {
            var a = t.position + t.right * (-1.5f + 1.5f * i) * sx + Vector3.up * 1.02f + d * .10f;
            YilbasiSus.Girland(a, a + t.right * 1.5f * sx, .20f, d, kok, .72f, true, false, .5f, i * 3 + 1, Quaternion.LookRotation(d, t.up));
        }
        if (seyrek && Y.rs.NextDouble() < .3) YilbasiSus.Koy("fener", t.position + Vector3.up * (1.15f + .345f), t.eulerAngles.y + 20, 1, kok);
    }

    static void Kuyu(Esya e)
    {
        var t = e.t;
        var d = -t.forward;
        var a = t.position + Vector3.up * 2.28f + d * .16f;
        YilbasiSus.Girland(a - t.right * .92f, a + t.right * .92f, .28f, d, kok, .75f, true, true, .42f, 3);
        YilbasiSus.Koy("fener", t.position + Vector3.up * 2.18f - t.right * .45f, 20, .85f, kok);
    }

    static void Tezgah(Esya e)
    {
        var t = e.t;
        var d = -t.forward;
        var a = t.position + Vector3.up * 2.12f + d * 1.0f;
        YilbasiSus.Girland(a - t.right * 1.42f, a + t.right * 1.42f, .22f, d, kok, .8f, true, true, .48f, 1);
        YilbasiSus.Koy("fener", t.position + Vector3.up * 2.1f + d * .55f + t.right * .6f, t.eulerAngles.y, .9f, kok);
        YilbasiSus.Koy("hediye_c", t.position + Vector3.up * .87f + d * .28f - t.right * .35f, t.eulerAngles.y + 180, .62f, kok);
    }

    // ------------------------------------------------------------------------------------------ acik alan
    static void Meydan()
    {
        // iki ordunun onunden baslayan fenerli yol
        var yol = Y.AnaYol;
        float L = 0;
        for (int i = 1; i < yol.Count; i++) L += YilbasiYer.Yatay(yol[i - 1], yol[i]);
        for (float u = 18; u < L - 17; u += 13)
        {
            if (!YoldaNokta(u, out var p, out var d)) continue;
            var sag = Vector3.Cross(Vector3.up, d);
            foreach (int s in new[] { -1, 1 })
                for (float g = 4.2f; g < 8; g += 1.3f)
                    if (Y.Uygun(p + sag * s * g, .35f, 2.2f, out var y, .86f, false)) { Fener(y, p); break; }
        }
        // sahaya serpilmis kardan adamlar ve kucuk camlar
        for (int i = 0; i < 9; i++)
            if (Y.Ara(h.merkez, 8, 72, .7f, 2, out var y, q => -Mathf.Abs(Y.YolUzak(q) - 9) * .10f + Y.R(0, 2))) Kardan(y, i % 2 == 0 ? h.us0.position : h.us1.position, Y.R(.95f, 1.12f));
        for (int i = 0; i < 6; i++)
            if (Y.Ara(h.merkez, 14, 85, 1.2f, 3, out var y, q => -Mathf.Abs(Y.YolUzak(q) - 12) * .08f + Y.R(0, 2)))
            {
                Y.Yasakla(y, 2.5f);
                bool b = i % 3 == 0;
                YilbasiSus.Cam(b, y, Yon(h.merkez - y), b ? .78f : 1.25f, kok);
            }
        for (int i = 0; i < 3; i++) if (Y.Ara(h.merkez, 8, 60, 1.2f, 2, out var y)) Esyalik(i == 0 ? "saman_keci" : i == 1 ? "kar_topu_yigin" : "kizak", y, Yon(h.us0.position - y), 1.4f, 1.1f);
        for (int i = 0; i < 26; i++) if (Y.Ara(h.merkez, 5, 100, .3f, .8f, out var y, null, 6)) YilbasiSus.Koy(i % 3 == 0 ? "kar_yigin_a" : "kar_yigin_b", y + Vector3.down * .04f, Y.R(0, 360), Y.R(.7f, 1.5f), kok, false);
    }

    static bool YoldaNokta(float u, out Vector3 p, out Vector3 d)
    {
        var yol = Y.AnaYol;
        p = d = default;
        for (int i = 1; i < yol.Count; i++)
        {
            float l = YilbasiYer.Yatay(yol[i - 1], yol[i]);
            if (u > l) { u -= l; continue; }
            p = Vector3.Lerp(yol[i - 1], yol[i], u / Mathf.Max(l, .01f));
            d = Duz(yol[i] - yol[i - 1]);
            return true;
        }
        return false;
    }

    // ------------------------------------------------------------------------------------------ talim halkasi
    static void Talim()
    {
        int i = 0;
        var m = h.merkez;
        foreach (var e in Tur("cit"))
        {
            float yuz = Vector3.Dot(e.t.forward, m - e.t.position) > 0 ? 1 : -1;
            Cit(e, false, yuz);
            if (i++ % 3 == 0) YilbasiSus.Koy("fener", e.t.position + Vector3.up * (1.15f + .345f), e.t.eulerAngles.y + 20, 1.05f, kok);
        }
        // halkanin hemen disinda: buyuk cam, kardan adamlar, keci
        float R = h.yaricap;
        var on = h.us1.position - h.us0.position;
        if (Y.Ara(m, R + 4.5f, R + 12, 2.1f, 6, out var c, q => Vector3.Dot(Duz(q - m), Quaternion.Euler(0, 26, 0) * Duz(on)) * 5, 260)) BuyukCam(c, m, 1);
        if (Y.Ara(m, R + 4.5f, R + 12, 1.9f, 5, out c, q => Vector3.Dot(Duz(q - m), Quaternion.Euler(0, 200, 0) * Duz(on)) * 5, 260)) BuyukCam(c, m, .85f);
        for (int k = 0; k < 6; k++)
            if (Y.Ara(m, R + 3.0f, R + 7, .7f, 1.9f, out var y, q => Mathf.Min(7, EnYakinKardan(q)) + Y.R(0, 1))) { kardanYer.Add(y); Kardan(y, m, 1.05f); }
        kardanYer.Clear();
        for (int k = 0; k < 2; k++) if (Y.Ara(m, R + 3.2f, R + 8, 1.1f, 1.8f, out var y)) Esyalik(k == 0 ? "saman_keci" : "kar_topu_yigin", y, Yon(m - y), 1.4f, 1.15f);
        // bayrak direkleri arasinda, seyircilerin basinin ustunde fener dizisi
        var dr = new List<Vector3>();
        foreach (var e in Tur("bayrak_direk")) if (YilbasiYer.Yatay(e.t.position, m) < R + 6) dr.Add(e.t.position);
        dr.Sort((a, b) => Yon(a - m).CompareTo(Yon(b - m)));
        for (int k = 0; k < dr.Count; k++) if (!KameraOnunde(dr[k] + Vector3.up * 4, dr[(k + 1) % dr.Count] + Vector3.up * 4)) YilbasiSus.FenerDizisi(dr[k] + Vector3.up * 4.4f, dr[(k + 1) % dr.Count] + Vector3.up * 4.4f, .8f, kok, 1.9f, .95f);
    }

    /// <summary>Fener dizisi savas oncesi tanitim kamerasinin burnundan gecmesin.</summary>
    static bool KameraOnunde(Vector3 a, Vector3 b)
    {
        if (!h.tanitimKamera) return false;
        var k = h.tanitimKamera.position;
        var d = b - a;
        return Vector3.Distance(k, a + d * Mathf.Clamp01(Vector3.Dot(k - a, d) / d.sqrMagnitude)) < 5;
    }

    static readonly List<Vector3> kardanYer = new List<Vector3>();
    static float EnYakinKardan(Vector3 p) { float e = 99; foreach (var k in kardanYer) e = Mathf.Min(e, YilbasiYer.Yatay(k, p)); return e; }

    // ------------------------------------------------------------------------------------------ savrulmus kar
    static void SavrukKoy(Vector3 p, Vector3 n, float ol, bool uzun)
    {
        n.y = 0;
        n.Normalize();
        if (Y.KritikYakin(p, uzun ? 2.4f : 1.6f) || !YilbasiYer.Zemin(p + n * .4f, out var z) || z.normal.y < .9f || Mathf.Abs(z.point.y - p.y) > 2.5f) return;
        YilbasiSus.Koy(uzun ? "kar_savruk" : "kar_savruk_b", new Vector3(p.x, z.point.y - .02f, p.z), Yon(n), ol, kok, false);
    }

    static void Savruklar()
    {
        int n = 0;
        foreach (var e in Tur("sur8", "sur8k", "sur8h", "burc", "kule", "ickale", "kapi_binasi"))
        {
            var t = e.t;
            foreach (var d in new[] { t.forward, -t.forward, t.right, -t.right })
                for (float x = -.6f; x <= .61f; x += .6f)
                {
                    if (n > 90) return;
                    if (Y.rs.NextDouble() < .38) continue;
                    var yan = Vector3.Cross(Vector3.up, d);
                    float w = Mathf.Abs(Vector3.Dot(t.right, yan)) > .5f ? e.b.extents.x * t.lossyScale.x : e.b.extents.z;
                    var bas = t.TransformPoint(new Vector3(e.b.center.x, 0, e.b.center.z)) + yan * x * w + d * 14;
                    bas.y = t.position.y + .7f;
                    if (!YilbasiYer.Duvar(bas, -d, 15, out var v) || !Ayni(v, t) || Mathf.Abs(v.normal.y) > .75f) continue;
                    SavrukKoy(v.point - v.normal * .12f, v.normal, Y.R(.8f, 1.35f), Y.rs.Next(3) > 0);
                    n++;
                }
        }
        foreach (var e in Tur("kaya0", "kaya1", "kaya2", "kaya3", "kaya4", "araba", "saman", "sandik", "fici", "kutuk", "silahlik"))
        {
            if (n > 130) return;
            if (Y.rs.NextDouble() < .5 || YilbasiYer.Yatay(e.t.position, h.merkez) > h.yaricap + 10) continue;
            var p = YilbasiYer.Yere(e.t.position + Quaternion.Euler(0, Y.R(0, 360), 0) * Vector3.forward * e.b.extents.x * e.t.lossyScale.x * .8f);
            YilbasiSus.Koy("kar_yigin_b", p + Vector3.down * .05f, Y.R(0, 360), Mathf.Clamp(e.b.extents.x * e.t.lossyScale.x, .5f, 1.6f), kok, false);
            n++;
        }
    }

    // ------------------------------------------------------------------------------------------ ana menu
    /// <summary>Tanitim kamerasinin kadrajinda yatay vx (0 sol, 1 sag), uzaklik d'deki zemin noktasi.</summary>
    static Vector3 Kadraj(float vx, float d)
    {
        var k = h.tanitimKamera;
        float yar = Mathf.Tan(21 * Mathf.Deg2Rad) * 16f / 9;
        var y = Duz(k.forward) + Vector3.Cross(Vector3.up, Duz(k.forward)) * ((vx * 2 - 1) * yar);
        return YilbasiYer.Yere(k.position + y * d);
    }

    static bool KadrajYer(float vx, float d, float r, float boy, out Vector3 p)
    {
        for (int i = 0; i < 40; i++)
        {
            float a = i * 2.4f, q = i * .06f;
            if (Y.Uygun(Kadraj(vx, d) + new Vector3(Mathf.Sin(a) * q, 0, Mathf.Cos(a) * q), r, boy, out p, .85f)) return true;
        }
        p = Kadraj(vx, d);
        return false;
    }

    static void Menu()
    {
        var kam = h.tanitimKamera.position;
        if (KadrajYer(.665f, 15.5f, 1.6f, 5, out var c)) BuyukCam(c, kam, .92f);
        if (KadrajYer(.575f, 9.6f, .45f, 1.9f, out var p)) Kardan(p, kam, 1, 1);
        if (KadrajYer(.505f, 10.4f, .3f, 1.2f, out p)) Kardan(p, kam, 1, 2);
        if (KadrajYer(.955f, 10.2f, .5f, 1.9f, out p)) Kardan(p, kam, 1.05f, 0);
        if (KadrajYer(.50f, 14.5f, .3f, 2.2f, out p)) Fener(p, kam);
        if (KadrajYer(.84f, 13.5f, .3f, 2.2f, out p)) Fener(p, kam);
        if (KadrajYer(.985f, 13, .6f, 2, out p)) YilbasiSus.Cam(false, p, Yon(kam - p), 1.2f, kok);
        if (KadrajYer(.78f, 16, .9f, 1.8f, out p)) Esyalik("saman_keci", p, Yon(kam - p) - 40, 1.2f);
        if (KadrajYer(.62f, 6.4f, .5f, .8f, out p)) Esyalik("kar_topu_yigin", p, 20, .7f, .9f);
        if (KadrajYer(.36f, 11.5f, .7f, 1, out p)) Esyalik("bank", p, Yon(h.atesler.Length > 0 ? h.atesler[0].position - p : kam - p), 1);
        // direkler ve cadirlar arasi fener dizileri
        var dr = new List<Vector3>();
        foreach (var e in Tur("bayrak_direk")) dr.Add(e.t.position + Vector3.up * 5.0f);
        for (int i = 1; i < dr.Count; i++) YilbasiSus.FenerDizisi(dr[i - 1], dr[i], .75f, kok, 1.25f, .95f);
        foreach (var e in Tur("cadir_buyuk"))
        {
            var on = -e.t.forward;
            if (YilbasiYer.Duvar(e.t.position + on * 7 + Vector3.up * 2.25f, -on, 8, out var v)) YilbasiSus.Celenk(v.point + on * .05f, on, .95f, kok);
            foreach (var d in dr) if (YilbasiYer.Yatay(d, e.t.position) < 9) YilbasiSus.FenerDizisi(e.t.position + Vector3.up * (e.b.max.y - .25f), d, .6f, kok, 1.3f, .95f);
        }
        for (int i = 0; i < 12; i++) if (KadrajYer(Y.R(.42f, 1), Y.R(9, 22), .3f, .6f, out p)) YilbasiSus.Koy(i % 3 == 0 ? "kar_yigin_a" : "kar_yigin_b", p + Vector3.down * .05f, Y.R(0, 360), Y.R(.6f, 1.1f), kok, false);
    }
}
