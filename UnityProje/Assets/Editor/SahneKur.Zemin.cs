using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Zemin = HaritaBilgi.Zemin;

/// <summary>Arazi yuksekligi, zemin katmanlari, cimen rengi haritasi ve oyun alani disindaki ufuk (tepeler, siradaglar, uzak orman).</summary>
public static partial class SahneKur
{
    /// <summary>Bir noktanin zemin agirliklari. Indeksleyici Zemin turu alir.</summary>
    class Agirlik
    {
        public readonly float[] w = new float[12];
        public float this[Zemin k] { get => w[(int)k]; set => w[(int)k] = Mathf.Max(0, value); }

        /// <summary>k turunu verilen oranda ustune boyar, digerlerini kisar.</summary>
        public void Boya(Zemin k, float o)
        {
            o = Mathf.Clamp01(o);
            for (int i = 0; i < 12; i++) w[i] *= 1 - o;
            w[(int)k] += o;
        }

        public void Bitir()
        {
            float t = 1e-5f;
            foreach (float x in w) t += x;
            for (int i = 0; i < 12; i++) w[i] /= t;
        }
    }

    /// <summary>Bir haritanin zemin tarifi.</summary>
    class Harita
    {
        public string ad;
        public float boy = 470, taban = 14, tavan = 110;
        public int coz = 513;
        /// <summary>Oyun alani ve disi icin tek yukseklik islevi (ufuk orgusu da bunu kullanir).</summary>
        public Func<float, float, float> yukseklik;
        /// <summary>(x, z, yukseklik, egim derece, agirlik)</summary>
        public Action<float, float, float, float, Agirlik> boya;
        /// <summary>Cimen renkleri: iki yesil + kuru. kuruluk: 0-1 (x, z)</summary>
        public Color yesil1 = Rs(.312f, .402f, .185f), yesil2 = Rs(.392f, .442f, .226f), kuru = Rs(.575f, .535f, .350f);
        public Func<float, float, float> kuruluk = (x, z) => Y(-.05f, .50f, Fbm(x, z, .016f, 4, 21)) * .55f;
        /// <summary>Ot boyu carpani (.5 = tasarim boyu) ve uzun ot orani.</summary>
        public Func<float, float, float> otBoy = (x, z) => .5f, uzunOt = (x, z) => 0;
        public Color kayaTon = Color.white, toprakTon = Rs(.93f, .98f, 1.04f), ormanTon = new Color(.26f, .31f, .17f);
        public float dag = 300, karCizgi = 330, agacCizgi = 200, uzakOrman = .8f, tepelik = 34;
        /// <summary>Ufuktaki agac turleri ve sayisi.</summary>
        public string[] uzakAgac = { "ladin0", "ladin1", "mese0", "kayin0" };
        public int uzakSayi = 5200;
        public int toh = 1;
    }

    static Color Rs(float r, float g, float b) => new Color(r, g, b, 1);
    static Harita AKTIF;

    // ------------------------------------------------------------------ kurulum
    static void Basla(Harita h)
    {
        AKTIF = h;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SET = AssetDatabase.LoadAssetAtPath<CevreSeti>(CevreKur.SET);
        dolu.Clear();
        var td = AraziVerisi(h);
        var g = Terrain.CreateTerrainGameObject(td);
        g.name = "Arazi";
        g.layer = 8;
        g.transform.position = new Vector3(-h.boy / 2, -h.taban, -h.boy / 2);
        T = g.GetComponent<Terrain>();
        T.drawInstanced = true;
        T.heightmapPixelError = 5;
        T.basemapDistance = 20000;
        T.shadowCastingMode = ShadowCastingMode.On;
        T.drawTreesAndFoliage = false;
        H = new GameObject("Harita").AddComponent<HaritaBilgi>();
        H.arazi = T;
        H.set = SET;
        esya = new GameObject("Esyalar").transform;
        carpan = new GameObject("AgacCarpan").transform;
    }

    static TerrainData AraziVerisi(Harita h)
    {
        int n = h.coz;
        var td = new TerrainData { heightmapResolution = n, alphamapResolution = 256, baseMapResolution = 16 };
        td.SetDetailResolution(16, 8);
        td.size = new Vector3(h.boy, h.tavan, h.boy);
        var y = new float[n, n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = (i / (n - 1f) - .5f) * h.boy, z = (j / (n - 1f) - .5f) * h.boy;
                y[j, i] = Mathf.Clamp01((h.yukseklik(x, z) + h.taban) / h.tavan);
            }
        td.SetHeights(0, 0, y);
        string yol = $"{U}/{h.ad}Arazi.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(td, yol);
        return td;
    }

    /// <summary>Zemin katmanlarini, cimen haritalarini ve arazi malzemesini yazar. Yapilar yerlestikten sonra cagrilir ki ayak izleri islensin.</summary>
    static void ZeminYaz()
    {
        var h = AKTIF;
        const int n = 1024;
        var td = T.terrainData;
        var k = new[] { new Color32[n * n], new Color32[n * n], new Color32[n * n] };
        var renk = new Color32[n * n];
        var tur = new Color32[n * n];
        int zb = H.zeminBoy;
        var zemin = new byte[zb * zb];
        // arazi okumalari ana is parcaciginda, boyama paralel
        var yuk = new float[n * n];
        var egim = new float[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                yuk[j * n + i] = td.GetInterpolatedHeight((i + .5f) / n, (j + .5f) / n) - h.taban;
                egim[j * n + i] = td.GetSteepness((i + .5f) / n, (j + .5f) / n);
            }
        System.Threading.Tasks.Parallel.For(0, n, j =>
        {
            var w = new Agirlik();
            for (int i = 0; i < n; i++)
            {
                float u = (i + .5f) / n, v = (j + .5f) / n, x = (u - .5f) * h.boy, z = (v - .5f) * h.boy;
                Array.Clear(w.w, 0, 12);
                int q = j * n + i;
                h.boya(x, z, yuk[q], egim[q], w);
                foreach (var a in ayakIzi) a(x, z, w);
                w.Bitir();
                for (int s = 0; s < 3; s++) k[s][q] = new Color(w.w[s * 4], w.w[s * 4 + 1], w.w[s * 4 + 2], w.w[s * 4 + 3]);
                float ku = Mathf.Clamp01(h.kuruluk(x, z) + w[Zemin.KuruOt] * .8f);
                var c = CimRengi(h, x, z, ku);
                float yog = w[Zemin.Cimen] + w[Zemin.KuruOt] * .92f + w[Zemin.OrmanTabani] * .16f + w[Zemin.Bozkir] * .30f + w[Zemin.Toprak] * .05f + w[Zemin.Kar] * .34f;
                c.a = Mathf.Clamp01(yog * 1.10f - .06f) * (1 - Y(30, 40, egim[q]));
                renk[q] = c;
                tur[q] = new Color(h.otBoy(x, z), h.uzunOt(x, z), ku, 1);
                int o = n / zb;
                if (i % o != o / 2 || j % o != o / 2) continue;
                int en = 0;
                for (int s = 1; s < 12; s++) if (w.w[s] > w.w[en]) en = s;
                zemin[j / o * zb + i / o] = (byte)en;
            }
        });
        H.zemin = zemin;
        SesKatmani(td, zemin, zb);
        var m = new Material(SET.arazi) { name = h.ad + "Zemin" };
        for (int s = 0; s < 3; s++) m.SetTexture("_Kontrol" + s, Doku($"{h.ad}Kontrol{s}", k[s], n, false));
        H.renk = Doku(h.ad + "Renk", renk, n, true, true);
        H.cimTur = Doku(h.ad + "Tur", tur, n, false);
        m.SetTexture("_Renk", H.renk);
        m.SetVector("_Kutu", new Vector4(-h.boy / 2, -h.boy / 2, 1 / h.boy, 0));
        m.SetColor("_KayaTon", h.kayaTon);
        m.SetColor("_ToprakTon", h.toprakTon);
        string y = $"{U}/{h.ad}Zemin.mat";
        AssetDatabase.DeleteAsset(y);
        AssetDatabase.CreateAsset(m, y);
        T.materialTemplate = m;
        ayakIzi.Clear();
    }

    /// <summary>Goruntu kendi golgelendiricimizden gelir; Unity'nin arazi katmanlari yalniz adim sesi (SesYuzey) icin tutulur: ot, toprak, tas, kar.</summary>
    static void SesKatmani(TerrainData td, byte[] zemin, int zb)
    {
        td.terrainLayers = new[] { "ses_ot", "ses_toprak", "ses_tas", "ses_kar" }.Select(ad =>
        {
            string y = $"{U}/{ad}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(y);
            if (l) return l;
            l = new TerrainLayer { name = ad };
            AssetDatabase.CreateAsset(l, y);
            return l;
        }).ToArray();
        var a = new float[zb, zb, 4];
        for (int j = 0; j < zb; j++)
            for (int i = 0; i < zb; i++)
            {
                int k;
                switch ((Zemin)zemin[j * zb + i])
                {
                    case Zemin.Cimen: case Zemin.KuruOt: case Zemin.OrmanTabani: k = 0; break;
                    case Zemin.Kaya: case Zemin.Arnavut: case Zemin.Cakil: k = 2; break;
                    case Zemin.Kar: k = 3; break;
                    default: k = 1; break;
                }
                a[j, i, k] = 1;
            }
        td.SetAlphamaps(0, 0, a);
        EditorUtility.SetDirty(td);
    }

    /// <summary>Yapi ve yol cevresinde zemini degistiren ek boyalar (ZeminYaz sirasinda uygulanir).</summary>
    static readonly List<Action<float, float, Agirlik>> ayakIzi = new List<Action<float, float, Agirlik>>();

    /// <summary>Bir yapinin cevresini toprak/yol yapar.</summary>
    static void Iz(float x0, float z0, float r, Zemin k = Zemin.Toprak, float guc = .9f)
    {
        ayakIzi.Add((x, z, w) =>
        {
            float d = Uzaklik(x, z, x0, z0) + P(x, z, .35f, 7) * r * .18f;
            if (d < r * 1.3f) w.Boya(k, (1 - Y(r * .55f, r * 1.2f, d)) * guc);
        });
    }

    static void YolIz(float en, Zemin k, params float[] n)
    {
        ayakIzi.Add((x, z, w) =>
        {
            float d = Cizgi(x, z, n) + P(x, z, .22f, 3) * en * .22f;
            if (d < en * 1.4f) w.Boya(k, (1 - Y(en * .45f, en, d)) * .95f);
        });
    }

    static Color CimRengi(Harita h, float x, float z, float ku)
    {
        float t = Y(-.45f, .45f, Fbm(x, z, .011f, 4, 51)), ince = Fbm(x, z, .09f, 3, 57);
        var c = Color.Lerp(h.yesil1, h.yesil2, t);
        c = Color.Lerp(c, h.kuru, Mathf.Clamp01(ku + ince * .10f));
        float p = 1 + ince * .10f + Fbm(x, z, .03f, 2, 61) * .08f;
        return new Color(c.r * p, c.g * p, c.b * p, 1);
    }

    static Texture2D Doku(string ad, Color32[] c, int n, bool srgb, bool okunur = false)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false, !srgb) { name = ad, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        t.SetPixels32(c);
        t.Apply(false);
        if (!okunur) EditorUtility.CompressTexture(t, TextureFormat.BC7, UnityEditor.TextureCompressionQuality.Normal);
        string y = $"{U}/{ad}.asset";
        AssetDatabase.DeleteAsset(y);
        AssetDatabase.CreateAsset(t, y);
        return t;
    }

    // ------------------------------------------------------------------ ufuk
    const float UFUK = 5800;        // ufuk dokusunun kapladigi kare

    /// <summary>Siradag: yalniz uzakta yukselen, asinmis sirtli gurultu.</summary>
    static float Dag(Harita h, float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z), r0 = h.boy * .5f;
        float e = Y(r0 + 40, r0 + 340, d), t = h.tepelik * e * (Fbm(x, z, .0040f, 5, h.toh + 70) * 1.0f + .35f);
        float zarf = Y(640, 1750, d) * (1 - Y(2350, 2950, d) * .75f);
        if (zarf <= 0) return t;
        float bx = x + 260 * P(x, z, .0011f, 5) + 60 * P(x, z, .0045f, 6), bz = z + 260 * P(x, z, .0011f, 9) + 60 * P(x, z, .0045f, 10);
        float s = 0, a = 1, f = .00095f, top = 0, ust = 1;
        for (int i = 0; i < 7; i++)
        {
            float q = Mathf.Max(0, 1 - Mathf.Abs(P(bx, bz, f, h.toh + 80 + i)));     // Perlin 0-1 disina tasabilir
            q = Mathf.Pow(q, 1.7f);
            s += q * a * ust;
            ust = Mathf.Clamp01(.25f + q * .95f);
            top += a;
            a *= .47f;
            f *= 2.07f;
        }
        s /= top;
        float buyuk = .55f + .75f * Y(-.5f, .5f, P(x, z, .00062f, h.toh + 60));      // her yonde ayni yukseklikte duvar olmasin
        return t + h.dag * zarf * buyuk * Mathf.Max(0, s - .34f) * 2.0f;
    }

    static float UfukYuk(Harita h, float x, float z) => h.yukseklik(Mathf.Clamp(x, -h.boy, h.boy), Mathf.Clamp(z, -h.boy, h.boy)) + Dag(h, x, z);

    /// <summary>Ufkun normal + oyukluk + sirt haritasi: orgunun tasiyamadigi ayrintiyi golgelendiriciye verir.</summary>
    static Texture2D UfukDokusu(Harita h)
    {
        const int n = 1024;
        var y = new float[n * n];
        System.Threading.Tasks.Parallel.For(0, n, j =>
        {
            for (int i = 0; i < n; i++) y[j * n + i] = UfukYuk(h, ((i + .5f) / n - .5f) * UFUK, ((j + .5f) / n - .5f) * UFUK);
        });
        float adim = UFUK / n;
        float A(int i, int j) => y[Mathf.Clamp(j, 0, n - 1) * n + Mathf.Clamp(i, 0, n - 1)];
        var c = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                var k = new Vector3(A(i - 1, j) - A(i + 1, j), 2 * adim, A(i, j - 1) - A(i, j + 1)).normalized;
                float o = 0;
                foreach (int r in new[] { 2, 5, 11 }) o += (A(i - r, j) + A(i + r, j) + A(i, j - r) + A(i, j + r) - 4 * A(i, j)) / (4 * r * adim);
                c[j * n + i] = new Color(k.x * .5f + .5f, k.z * .5f + .5f, Mathf.Clamp01(.78f - o * .9f), Mathf.Clamp01(.5f - o * 1.2f));
            }
        return Doku(h.ad + "UfukN", c, n, false);
    }

    static void Ufuk()
    {
        var h = AKTIF;
        const int A = 640, R = 96;
        var v = new Vector3[A * R];
        var c = new Color[A * R];
        for (int j = 0; j < R; j++)
            for (int i = 0; i < A; i++)
            {
                float a = i * Mathf.PI * 2 / A, sx = Mathf.Sin(a), sz = Mathf.Cos(a), kare = h.boy / 2 / Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sz));
                float t = Mathf.Max(0, (j - 2) / (R - 3f)), r = j == 0 ? kare - 5 : j == 1 ? kare - .6f : Mathf.Lerp(kare + 1.5f, 2880, Mathf.Pow(t, 1.75f));
                float x = sx * r, z = sz * r;
                float y = UfukYuk(h, x, z) - (j == 0 ? 2.5f : j == 1 ? .25f : .06f);
                v[j * A + i] = new Vector3(x, y, z);
                var k = CimRengi(h, x, z, Mathf.Clamp01(h.kuruluk(x, z)));
                float orman = Y(-.25f, .35f, Fbm(x, z, .0050f, 4, 91) + (h.uzakOrman - .5f)) * Y(h.boy * .5f, h.boy * .5f + 120, r);
                c[j * A + i] = new Color(k.r, k.g, k.b, orman);
            }
        var ix = new List<int>();
        for (int j = 0; j < R - 1; j++)
            for (int i = 0; i < A; i++)
            {
                int a = j * A + i, b = j * A + (i + 1) % A, e = a + A, f = b + A;
                ix.AddRange(new[] { a, e, b, b, e, f });
            }
        var m = new Mesh { name = h.ad + "Ufuk", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetColors(c);
        m.SetTriangles(ix, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        string yol = $"{U}/{h.ad}Ufuk.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        var mt = new Material(SET.araziUzak);
        mt.SetColor("_KayaTon", h.kayaTon);
        mt.SetColor("_UzakTon", h.ormanTon);
        mt.SetFloat("_KarCizgi", h.karCizgi);
        mt.SetFloat("_Orman", h.uzakOrman);
        mt.SetTexture("_UfukNormal", UfukDokusu(h));
        mt.SetVector("_Kutu", new Vector4(-UFUK / 2, -UFUK / 2, 1 / UFUK, 0));
        AssetDatabase.AddObjectToAsset(mt, m);
        var g = new GameObject("Ufuk");
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var q = g.AddComponent<MeshRenderer>();
        q.sharedMaterial = mt;
        q.shadowCastingMode = ShadowCastingMode.Off;
        q.receiveShadows = false;
        UzakAgac(g, m);
    }

    /// <summary>Ufuk tepelerine kart agaclar serper (tek cizim, agac basina 2 ucgen).</summary>
    static void UzakAgac(GameObject g, Mesh m)
    {
        var h = AKTIF;
        var mc = g.AddComponent<MeshCollider>();
        mc.sharedMesh = m;
        Physics.SyncTransforms();
        var rs = new System.Random(h.toh * 91);
        float R() => (float)rs.NextDouble();
        var l = new List<Vector4>[h.uzakAgac.Length];
        for (int i = 0; i < l.Length; i++) l[i] = new List<Vector4>();
        int n = 0;
        for (int i = 0; i < h.uzakSayi * 14 && n < h.uzakSayi; i++)
        {
            float a = R() * Mathf.PI * 2, r = h.boy * .5f + 4 + 760 * R() * R(), x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < h.boy * .5f + 3) continue;
            float o = Y(-.25f, .35f, Fbm(x, z, .0050f, 4, 91) + (h.uzakOrman - .5f)) * h.uzakOrman;
            if (R() > Mathf.Max(o, .06f * h.uzakOrman)) continue;
            if (!mc.Raycast(new Ray(new Vector3(x, 900, z), Vector3.down), out var y, 2000) || y.normal.y < .76f || y.point.y > h.agacCizgi) continue;
            float t = Fbm(x, z, .012f, 2, 97) * .5f + .5f + (R() - .5f) * .5f;
            l[Mathf.Clamp((int)(t * l.Length), 0, l.Length - 1)].Add(new Vector4(x, y.point.y - .5f, z, Mathf.Lerp(.85f, 1.5f, R())));
            n++;
        }
        UnityEngine.Object.DestroyImmediate(mc);
        for (int i = 0; i < l.Length; i++) BitkiEkle(h.uzakAgac[i], l[i]);
    }

    // ------------------------------------------------------------------ su
    /// <summary>Dere seridi. merkez: cizgi noktasi (t: 0-1), en: yarim genislik. uv.x akis boyunca metre, uv.y kiyilar (-1..1)</summary>
    static GameObject Dere(string ad, Func<float, Vector2> merkez, float en, float derinlik, int bol, float buz)
    {
        var v = new List<Vector3>();
        var u = new List<Vector2>();
        var ix = new List<int>();
        var kot = new float[bol + 1];
        var p = new Vector2[bol + 1];
        for (int i = 0; i <= bol; i++)
        {
            p[i] = merkez(i / (float)bol);
            kot[i] = Yer(p[i].x, p[i].y) + derinlik;
        }
        for (int k = 0; k < 6; k++)
            for (int i = 1; i < bol; i++) kot[i] = (kot[i - 1] + kot[i] * 2 + kot[i + 1]) / 4;
        float yol = 0;
        const int S = 4;
        for (int i = 0; i <= bol; i++)
        {
            var y = (p[Mathf.Min(bol, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized;
            var n = new Vector2(-y.y, y.x);
            if (i > 0) yol += (p[i] - p[i - 1]).magnitude;
            for (int s = 0; s <= S; s++)
            {
                float t = s / (float)S * 2 - 1;
                var q = p[i] + n * t * en;
                v.Add(new Vector3(q.x, kot[i], q.y));
                u.Add(new Vector2(yol, t));
                if (i == 0 || s == S) continue;
                int b = i * (S + 1) + s, a = b - S - 1;
                ix.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        }
        var m = new Mesh { name = ad };
        m.SetVertices(v);
        m.SetUVs(0, u);
        m.SetTriangles(ix, 0);
        m.RecalculateNormals();
        if (m.normals[0].y < 0)
        {
            ix.Reverse();
            m.SetTriangles(ix, 0);
            m.RecalculateNormals();
        }
        m.RecalculateBounds();
        string yl = $"{U}/{ad}.asset";
        AssetDatabase.DeleteAsset(yl);
        AssetDatabase.CreateAsset(m, yl);
        var g = new GameObject(ad);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        if (buz > 0)
        {
            var mt = new Material(SET.su) { name = ad + "Buz" };
            mt.SetFloat("_Buz", buz);
            AssetDatabase.AddObjectToAsset(mt, m);
            r.sharedMaterial = mt;
            g.layer = 8;
            g.AddComponent<MeshCollider>().sharedMesh = m;      // buz ustunde yurunur
        }
        else r.sharedMaterial = SET.su;
        return g;
    }
}
