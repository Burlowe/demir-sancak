using System.Collections.Generic;
using UnityEngine;

/// <summary>Sefer haritasinin yilbasi susleri: sehirlerde isikli buyuk cam, kapi yollarinda girlandli gecit ve fenerler, koylerde kucuk cam, yol kiyisinda kardan adamlar, Skarnheim yakininda buz pateni goleti.</summary>
public static class YilbasiHarita
{
    static DunyaGorunum G;
    static YilbasiSahne S;
    static System.Random rs;

    static float R(float a, float b) => a + (float)rs.NextDouble() * (b - a);
    static float Yon(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
    static Vector3 Yer(Vector2 p) => new Vector3(p.x, G.ZeminY(p), p.y);

    public static void Kur(DunyaGorunum g, YilbasiSahne s)
    {
        G = g;
        S = s;
        S.isikUzak = 170;
        rs = new System.Random(2027);
        DoluOku(g);
        for (int id = 0; id < DunyaUret.Yerler.Length; id++) Yerlesim(id);
        YolKiyisi();
        Golet();
        if (Ayarlar.testte) Debug.Log($"TEST yilbasi harita: {S.transform.childCount + S.disari.Count} parca, {S.kaynaklar.Count} isik kaynagi");
    }

    static GameObject Koy(string ad, Vector2 p, float yon, float ol, Transform kok, float guc = 0, float menzil = 8, float isikY = 1.5f, bool golge = true)
    {
        var y = Yer(p);
        int once = S.kaynaklar.Count;
        var o = YilbasiSus.Koy(ad, y, yon, ol, kok ? kok : S.transform, golge);
        if (!o) return null;
        if (kok && kok != S.transform) S.disari.Add(o);
        S.kaynaklar.RemoveRange(once, S.kaynaklar.Count - once);
        if (guc > 0) S.kaynaklar.Add(new YilbasiSahne.Kaynak { p = y + Vector3.up * isikY, guc = guc, menzil = menzil });
        return o;
    }

    static void Yerlesim(int id)
    {
        var y = DunyaUret.Yerler[id];
        var kok = G.YerlesimKok(id);
        float r = Yaricap(kok, y);
        var yollar = YolUclari(y.p, r + 1.5f);
        if (yollar.Count == 0) yollar.Add((y.p + Vector2.down * (r + 1.5f), Vector2.down));
        bool sehir = y.tur == YerTur.Sehir, kale = y.tur == YerTur.Kale;
        if (sehir)
        {
            if (!BosMeydan(kok, y.p, r, 2.0f, out var m)) { m = Yan(yollar[0], 4.2f, 3.6f); Bul(ref m, new Vector2(yollar[0].Item2.y, -yollar[0].Item2.x), 3.3f, 2.1f); }
            Koy("mini_cam_b", m, Yon(yollar[0].Item2), 1.12f, kok, 5.5f, 13, 4.2f);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f + .4f;
                var f = m + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 3.1f;
                if (YolUzak(f) > 1.4f && DoluSay(f, .4f) == 0) Koy("mini_fener", f, a * Mathf.Rad2Deg, .85f, kok);
            }
        }
        foreach (var u in yollar)
        {
            var (p, d) = u;
            if (sehir || kale)
            {
                Koy("mini_tak", p + d * .9f, Yon(d), sehir ? 1.15f : 1, kok, 5, 7, 2.2f);
                if (kale) for (int s = -1; s <= 1; s += 2) BulKoy("mini_cam_k", Yan((p, d), 1.2f, 2.9f * s), new Vector2(d.y, -d.x) * s, 1.9f, 1.0f, Yon(d), .9f, kok, s > 0 ? 5 : 0, 7, 1.8f);
            }
            for (int k = 0; k < (sehir ? 3 : kale ? 2 : 2); k++)
                for (int s = -1; s <= 1; s += 2)
                    if (y.tur != YerTur.Koy || (k + s) % 2 != 0) BulKoy("mini_fener", Yan((p, d), (y.tur == YerTur.Koy ? .5f : 4.5f) + k * 3.6f, 1.75f * s), new Vector2(d.y, -d.x) * s, 1.5f, .4f, Yon(-new Vector2(d.y, -d.x) * s), 1, kok, k == 0 && s > 0 ? 3.5f : 0, 6, 1.2f);
        }
        if (y.tur == YerTur.Koy)
        {
            if (!BosMeydan(kok, y.p, r, 1.5f, out var m)) { m = Yan(yollar[0], .6f, 3f); Bul(ref m, new Vector2(yollar[0].Item2.y, -yollar[0].Item2.x), 2.2f, 1.2f); }
            Koy("mini_cam_k", m, Yon(yollar[0].Item2), 1.15f, kok, 3.5f, 9, 2.6f);
            if (id % 2 == 0)
            {
                var u = yollar[yollar.Count - 1];
                var yn = new Vector2(-u.Item2.y, u.Item2.x);
                BulKoy("mini_tezgah", u.Item1 + u.Item2 * 2.5f + yn * 3.4f, yn, 3.3f, 1.4f, Yon(-yn), .95f, kok);      // tente yola bakar
            }
        }
    }

    /// <summary>En yakin yol cizgisine uzaklik.</summary>
    public static float YolUzak(Vector2 p)
    {
        float e = 1e9f;
        foreach (var yol in DunyaUret.I.yollar)
            for (int i = 1; i < yol.Count; i++)
            {
                var a = yol[i - 1];
                var d = yol[i] - a;
                if ((a - p).sqrMagnitude > 400) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                e = Mathf.Min(e, (a + d * t - p).magnitude);
            }
        return e;
    }

    // ---------------------------------------------------------------- haritanin kendi agac, kaya ve degirmenleri
    static readonly Dictionary<Vector2Int, List<Vector3>> dolu = new Dictionary<Vector2Int, List<Vector3>>();     // x, z, yaricap
    const float Hucre = 8;

    static Vector2Int H(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / Hucre), Mathf.FloorToInt(z / Hucre));

    static void Doldur(float x, float z, float r)
    {
        var k = H(x, z);
        if (!dolu.TryGetValue(k, out var l)) dolu[k] = l = new List<Vector3>();
        l.Add(new Vector3(x, z, r));
    }

    /// <summary>Haritanin serpinti dosyasindaki agac, cali ve kayalari okur (bicim: DunyaCizim). Dosya yoksa ya da bicim degismisse bos gecer.</summary>
    static void DoluOku(DunyaGorunum g)
    {
        dolu.Clear();
        for (int id = 0; id < DunyaUret.Yerler.Length; id++)
        {
            var kok = g.YerlesimKok(id);
            if (!kok) continue;
            foreach (Transform t in kok) if (t.name == "kanat") Doldur(t.position.x, t.position.z, 3.6f);       // donen degirmen kanatlari
        }
        if (!g.veri || !g.veri.serpinti) return;
        try
        {
            using var ms = new System.IO.MemoryStream(g.veri.serpinti.bytes);
            using var r = new System.IO.BinaryReader(ms);
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++)
            {
                string ad = r.ReadString();
                int m = r.ReadInt32();
                float yar = ad.StartsWith("ot") || ad.StartsWith("ekin") ? 0 : ad.StartsWith("cali") ? .6f : ad.StartsWith("agac") || ad.StartsWith("cam") ? 1.1f : .9f;
                for (int k = 0; k < m; k++)
                {
                    float x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), o = r.ReadSingle();
                    if (yar > 0) Doldur(x, z, yar * o);
                }
            }
        }
        catch (System.Exception e) { Debug.LogWarning("Yilbasi: serpinti okunamadi, agaclardan kacinilmayacak: " + e.Message); }
    }

    /// <summary>p cevresinde r icinde haritanin kac agaci/kayasi var.</summary>
    public static int DoluSay(Vector2 p, float r)
    {
        int say = 0;
        var a = H(p.x - r - 4, p.y - r - 4);
        var b = H(p.x + r + 4, p.y + r + 4);
        for (int x = a.x; x <= b.x; x++)
            for (int z = a.y; z <= b.y; z++)
                if (dolu.TryGetValue(new Vector2Int(x, z), out var l))
                    foreach (var q in l) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.y) * (q.y - p.y) < (q.z + r) * (q.z + r)) say++;
        return say;
    }

    /// <summary>p'yi yan yonunde iterek yoldan gerek kadar uzak ve r yaricapinda bos bir yer bulur; bulamazsa false (o sus konmaz).</summary>
    static bool Bul(ref Vector2 p, Vector2 yan, float gerek, float r)
    {
        for (int i = 0; i < 18; i++)
        {
            var q = p + yan * (i * .45f);
            if (YolUzak(q) < gerek || DoluSay(q, r) > 0 || !Karada(q, 1)) continue;
            p = q;
            return true;
        }
        return false;
    }

    /// <summary>Yer bulunursa koyar.</summary>
    static void BulKoy(string ad, Vector2 p, Vector2 yan, float gerek, float r, float yon, float ol, Transform kok, float guc = 0, float menzil = 8, float isikY = 1.5f)
    {
        if (Bul(ref p, yan, gerek, r)) Koy(ad, p, yon, ol, kok, guc, menzil, isikY);
    }

    static Vector2 Yan((Vector2 p, Vector2 d) u, float ileri, float yan) => u.p + u.d * ileri + new Vector2(u.d.y, -u.d.x) * yan;

    static float Yaricap(Transform kok, DunyaUret.YerT y)
    {
        float v = y.tur == YerTur.Sehir ? 14 : y.tur == YerTur.Kale ? 8.5f : 8;
        if (!kok) return v;
        float e = 0;
        foreach (var r in kok.GetComponentsInChildren<MeshRenderer>())
        {
            var b = r.bounds;
            float d = Mathf.Max(b.max.x - y.p.x, y.p.x - b.min.x, Mathf.Max(b.max.z - y.p.y, y.p.y - b.min.z));
            if (d < 30) e = Mathf.Max(e, d);
        }
        return e > 3 ? Mathf.Clamp(e, v * .6f, v * 1.5f) : v;
    }

    /// <summary>Yerlesime baglanan her yolun r uzakligindaki noktasi ve disa dogru yonu.</summary>
    static List<(Vector2, Vector2)> YolUclari(Vector2 c, float r)
    {
        var l = new List<(Vector2, Vector2)>();
        foreach (var yol in DunyaUret.I.yollar)
        {
            bool bas = (yol[0] - c).sqrMagnitude < 4, son = (yol[yol.Count - 1] - c).sqrMagnitude < 4;
            if (!bas && !son) continue;
            int n = yol.Count;
            for (int i = 1; i < n; i++)
            {
                var a = yol[bas ? i - 1 : n - i];
                var b = yol[bas ? i : n - 1 - i];
                float da = (a - c).magnitude, db = (b - c).magnitude;
                if (db < r || da > r) continue;
                var p = Vector2.Lerp(a, b, (r - da) / Mathf.Max(.01f, db - da));
                var d = (b - a).normalized;
                bool yakin = false;
                foreach (var q in l) if ((q.Item1 - p).magnitude < 5) yakin = true;
                if (!yakin) l.Add((p, d));
                break;
            }
        }
        return l;
    }

    /// <summary>Yerlesim orgusunun kose yogunlugundan bos bir meydan arar (orgu okunabilirse).</summary>
    static bool BosMeydan(Transform kok, Vector2 c, float r, float bos, out Vector2 m)
    {
        m = c;
        if (!kok) return false;
        const int N = 48;
        var dolu = new bool[N, N];
        float h = r * 2 / N, taban = G.ZeminY(c);
        bool okundu = false;
        var v = new List<Vector3>();
        foreach (var f in kok.GetComponentsInChildren<MeshFilter>())
        {
            var o = f.sharedMesh;
            if (!o || !o.isReadable || o.vertexCount < 3) continue;
            okundu = true;
            o.GetVertices(v);
            var M = f.transform.localToWorldMatrix;
            for (int i = 0; i < v.Count; i++)
            {
                var p = M.MultiplyPoint3x4(v[i]);
                if (p.y < taban + .35f) continue;
                int x = Mathf.FloorToInt((p.x - c.x + r) / h), z = Mathf.FloorToInt((p.z - c.y + r) / h);
                if (x >= 0 && z >= 0 && x < N && z < N) dolu[x, z] = true;
            }
        }
        if (!okundu) return false;
        int k = Mathf.CeilToInt(bos / h);
        float en = 1e9f;
        for (int x = k; x < N - k; x++)
            for (int z = k; z < N - k; z++)
            {
                var p = c + new Vector2((x + .5f) * h - r, (z + .5f) * h - r);
                float d = (p - c).magnitude;
                if (d > r * .8f || d > en || YolUzak(p) < bos + .9f || DoluSay(p, bos) > 0) continue;
                bool iyi = true;
                for (int i = -k; i <= k && iyi; i++) for (int j = -k; j <= k; j++) if (i * i + j * j <= k * k && dolu[x + i, z + j]) { iyi = false; break; }
                if (!iyi) continue;
                en = d;
                m = p;
            }
        return en < 1e8f;
    }

    static bool Karada(Vector2 p, float r)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = i * .785f;
            var t = DunyaUret.I.Tur(p + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r);
            if (t == Arazi.Deniz || t == Arazi.Nehir || t == Arazi.Dag) return false;
        }
        return true;
    }

    static bool YerlesimYakin(Vector2 p, float d)
    {
        foreach (var y in DunyaUret.Yerler) if ((y.p - p).sqrMagnitude < d * d) return true;
        return false;
    }

    static void YolKiyisi()
    {
        int n = 0;
        string[] k = { "kardan_sovalye", "kardan_kovali", "kardan_kucuk" };
        foreach (var yol in DunyaUret.I.yollar)
        {
            if (yol.Count < 8) continue;
            for (int dene = 0; dene < 24; dene++)                  // acik arazide, yerlesimlerden uzak, bos bir yol kenari
            {
                int i = Mathf.Clamp((int)(yol.Count * R(.15f, .85f)), 2, yol.Count - 3);
                var p = yol[i];
                if (YerlesimYakin(p, 24) || DunyaUret.Orman(p.x, p.y) > .22f) continue;
                var d = (yol[i + 1] - yol[i - 1]).normalized;
                var yan = new Vector2(d.y, -d.x) * (rs.Next(2) * 2 - 1);
                var q = p + yan * 2.6f;
                if (!Bul(ref q, yan, 2.2f, 1.1f) || (q - p).magnitude > 5.5f) continue;
                n++;
                Koy(k[n % 3], q, Yon(-yan) + R(-20, 20), 1.15f, null);
                if (n % 3 == 0)                                    // duello eden iki kardan adam
                {
                    BulKoy(k[0], q + d * 2.4f, yan, 2, .8f, Yon(-d), 1.1f, null);
                    BulKoy(k[2], q - d * 1.6f + yan * .5f, yan, 2, .6f, Yon(d), 1.1f, null);
                }
                else if (n % 3 == 1) BulKoy("saman_keci", p - yan * 3, -yan, 2.2f, 1, Yon(yan) + 30, 1.1f, null);
                BulKoy("mini_fener", p + yan * 1.7f + d * 2, yan, 1.5f, .4f, Yon(-yan), 1, null, 3, 6, 1.2f);
                break;
            }
        }
    }

    /// <summary>Skarnheim'in yakininda duz, agacsiz bir yere donmus golet; ustunde patenciler.</summary>
    static void Golet()
    {
        Vector2 sk = default;
        foreach (var y in DunyaUret.Yerler) if (y.ad == "Skarnheim") sk = y.p;
        float en = 1e9f;
        Vector2 c = sk + new Vector2(26, 6);
        for (int i = 0; i < 2400; i++)
        {
            float a = i * 2.39996f, d = 24.5f + 28 * (i / 2400f);
            var p = sk + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * d;
            if (!Karada(p, 8) || DunyaUret.Orman(p.x, p.y) > .2f) continue;
            float lo = 1e9f, hi = -1e9f;
            bool yol = false;
            for (int k = 0; k < 24; k++)
            {
                float b = k * .2618f, r = k % 2 == 0 ? 6.6f : 3.4f;
                var q = p + new Vector2(Mathf.Sin(b), Mathf.Cos(b)) * r;
                float h = G.ZeminY(q);
                lo = Mathf.Min(lo, h);
                hi = Mathf.Max(hi, h);
                yol |= DunyaUret.I.YolMu(q);
            }
            if (yol) continue;
            float puan = (hi - lo) * 10 + (d - 24) * .5f + DoluSay(p, 5.8f) * 60 + DoluSay(p, 7.6f) * 4 + DoluSay(p, 12) * .4f;                       // buzun ustunde agac, kaya olmasin
            if (puan < en) { en = puan; c = p; }
        }
        float tepe = -1e9f;
        for (int k = 0; k < 40; k++)
        {
            float b = k * 2.4f, r = Mathf.Sqrt(k / 40f) * 5.6f;
            tepe = Mathf.Max(tepe, G.ZeminY(c + new Vector2(Mathf.Sin(b) * r, Mathf.Cos(b) * r)));
        }
        var g = YilbasiSus.Koy("mini_pist", new Vector3(c.x, tepe + .02f, c.y), 25, 1, S.transform, false);
        if (!g) return;
        var bakis = (sk - c).normalized;
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40 * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            var p = c + new Vector2(d.x * 7.3f, d.y * 6.6f);
            if (i % 3 != 2) BulKoy("mini_fener", p, d, 1.5f, .4f, Yon(-d), 1.05f, null, i % 2 == 0 ? 4 : 0, 8, 1.2f);
            else BulKoy("bank", p, d, 1.5f, .8f, Yon(-d), .8f, null);
        }
        // sehre bakan yan bos kalir (sur ve etiketle cakismasin): cam, tezgah, kardan adamlar ve ates obur yanlarda
        Vector2 Y(float aci) { var v = Quaternion.Euler(0, aci, 0) * new Vector3(bakis.x, 0, bakis.y); return new Vector2(v.x, v.z); }
        void Cevre(string ad, float aci, float uz, float r, float ol, float guc = 0, float menzil = 8, float isikY = 1.5f) => BulKoy(ad, c + Y(aci) * uz, Y(aci), 2, r, Yon(-Y(aci)), ol, null, guc, menzil, isikY);
        Cevre("mini_cam_b", 130, 10.4f, 1.9f, .95f, 5, 13, 4);
        Cevre("mini_tezgah", 85, 9.8f, 1.4f, 1.1f);
        Cevre("kardan_kovali", -85, 9.2f, .9f, 1.1f);
        Cevre("kardan_kucuk", -98, 9.4f, .7f, 1.2f);
        Cevre("senlik_atesi", 180, 10.2f, 1.3f, .62f, 9, 12, 1.2f);
        var ses = new Vector3(c.x, tepe + 1, c.y);
        S.SesEkle("kahkaha", ses, .30f, 60, false);
        S.SesEkle("cingirak", ses, .24f, 60, false);
        g.AddComponent<YilbasiPatenci>().Kur(new Vector3(c.x, tepe + .085f, c.y), S.transform);
    }
}
