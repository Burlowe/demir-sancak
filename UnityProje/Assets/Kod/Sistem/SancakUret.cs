using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sancaklarin tek kaynagi: desen + arma + iki renkten bayrak dokusu, kalkan bicimli arma resmi ve ruzgarda dalgalanan bez uretir.
/// Ayni tasarim bir kez uretilir ve saklanir.
/// </summary>
public static class SancakUret
{
    public const int EN = 512, BOY = 768, ARMA = 256;
    public static readonly string[] DesenAd = { "Düz", "Dikey ikiye", "Yatay ikiye", "Dörde bölünmüş", "Çapraz ikiye", "Dikey şeritli", "Yatay şeritli", "Çatı", "Çapraz haç", "Haç", "Damalı", "Kenar şeritli" };
    public static readonly string[] ArmaAd = { "Kule", "Kurt", "Kuzgun", "Çapraz kama", "Aslan", "Geyik", "Kartal", "Meşe", "Güneş", "Hilal", "Kılıç", "Balta", "At", "Gemi", "Gül", "Dağ" };
    /// <summary>Sancak tasariminda secilebilen boyalar.</summary>
    public static readonly string[] Boya = { "7A1F2B", "8C241F", "C4562E", "DEA645", "E3C071", "DBDED1", "D6D8DC", "7F8A8C", "2A2522", "4A2F1C", "2B4580", "4F86B8", "1F5C63", "21543D", "5E7A34", "5B2F63" };

    static readonly Dictionary<string, Texture2D> doku = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Sprite> arma = new Dictionary<string, Sprite>();
    static readonly Dictionary<string, Material> mat = new Dictionary<string, Material>();
    static readonly Dictionary<Vector2Int, Mesh> orgu = new Dictionary<Vector2Int, Mesh>();
    static readonly byte[][] maske = new byte[16][];
    static int maskeN = 512;

    public static Color Renk(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.gray;
    static string Anahtar(Sancak s) => s.desen + "_" + s.arma + "_" + s.renkA + "_" + s.renkB;

    // ---------------------------------------------------------------- desen
    /// <summary>u,v (0-1, v yukari) noktasinda ikinci rengin payi. k: bir pikselin buyuklugu (yumusak kenar), oran: en/boy.</summary>
    static float Desen(int d, float u, float v, float k, float oran)
    {
        float E(float x) => Mathf.Clamp01(x / k + .5f);
        float y = v / oran;                               // karesel olcek (yukseklik birimi genislik)
        float h = 1 / oran;
        switch (d)
        {
            case 1: return E(u - .5f);
            case 2: return E(h * .5f - y);
            case 3: { float a = E(u - .5f), b = E(h * .5f - y); return a * (1 - b) + b * (1 - a); }
            case 4: return E((h - y) / h - (1 - u)) ;
            case 5: return E(.25f - Mathf.Abs(Mathf.Repeat(u * 3, 1) - .5f)) ;
            case 6: return E(.25f - Mathf.Abs(Mathf.Repeat(v * 4, 1) - .5f));
            case 7: { float c = h * .60f - Mathf.Abs(u - .5f) * .86f * Mathf.Min(1, h); return E(.115f * Mathf.Min(1, h) - Mathf.Abs(y - c)); }
            case 8: { float t = v; return Mathf.Max(E(.085f - Mathf.Abs(u - t) * .74f), E(.085f - Mathf.Abs(u - 1 + t) * .74f)); }
            case 9: return Mathf.Max(E(.095f - Mathf.Abs(u - .5f)), E(.095f - Mathf.Abs(y - h * .58f)));
            case 10: { int q = Mathf.FloorToInt(u * 4) + Mathf.FloorToInt(v * (oran < .8f ? 6 : 4)); return (q & 1) == 0 ? 1 : 0; }
            case 11: return E(.105f - Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(y, h - y)));
            default: return 0;
        }
    }

    /// <summary>Desen armanin okunmasini bozuyorsa arma, zemin renginde bir madalyonun icine alinir.</summary>
    static bool Madalyon(int d) => d >= 5 && d <= 10;

    static byte[] Maske(int no)
    {
        no = Mathf.Clamp(no, 0, 15);
        if (maske[no] != null) return maske[no];
        var s = Varliklar.I.S("sancak_arma_" + no);
        if (!s || !s.texture.isReadable) return maske[no] = new byte[maskeN * maskeN];
        maskeN = s.texture.width;
        var p = s.texture.GetPixels32();
        var r = new byte[p.Length];
        for (int i = 0; i < p.Length; i++) r[i] = p[i].a;
        return maske[no] = r;
    }

    static float Ornek(byte[] m, float u, float v)
    {
        if (u <= 0 || v <= 0 || u >= 1 || v >= 1) return 0;
        float x = u * maskeN - .5f, y = v * maskeN - .5f;
        int x0 = Mathf.Clamp((int)x, 0, maskeN - 2), y0 = Mathf.Clamp((int)y, 0, maskeN - 2);
        float fx = Mathf.Clamp01(x - x0), fy = Mathf.Clamp01(y - y0);
        float a = m[y0 * maskeN + x0], b = m[y0 * maskeN + x0 + 1], c = m[(y0 + 1) * maskeN + x0], d = m[(y0 + 1) * maskeN + x0 + 1];
        return (a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy) / 255f;
    }

    /// <summary>Zemin, madalyon ve armayi birlestirip rengi verir (golge/dikis disinda).</summary>
    static Color Piksel(Sancak s, byte[] m, Color a, Color b, float u, float v, float k, float oran, float ax, float ay, float ab)
    {
        float d = Desen(s.desen, u, v, k, oran);
        float y = v / oran;
        float mu = (u - ax) / ab + .5f, mv = (y - ay) / ab + .5f;
        float e = Ornek(m, mu, mv);
        float g = Ornek(m, mu - .012f, mv + .016f);          // armanin dikis golgesi
        Color z = Color.LerpUnclamped(a, b, d);
        if (Madalyon(s.desen))
        {
            float r = Mathf.Sqrt((u - ax) * (u - ax) + (y - ay) * (y - ay)) - ab * .60f;
            float ic = Mathf.Clamp01(-r / k + .5f), hal = Mathf.Clamp01((.013f - Mathf.Abs(r)) / k + .5f);
            z = Color.LerpUnclamped(z, a, ic);
            z = Color.LerpUnclamped(z, b, hal);
            z = Color.LerpUnclamped(z, a * .45f, g * (1 - e) * .5f);
            return Color.LerpUnclamped(z, b, e);
        }
        // bolunmus zeminde arma karsi renge doner (hanedan gelenegi)
        z = Color.LerpUnclamped(z, z * .42f, g * (1 - e) * .5f);
        return Color.LerpUnclamped(z, Color.LerpUnclamped(b, a, d), e);
    }

    // ---------------------------------------------------------------- doku
    /// <summary>Dikey bayrak dokusu (512x768).</summary>
    public static Texture2D Doku(Sancak s) => Uret(s, EN, BOY, Anahtar(s));
    /// <summary>Eni boyundan genis bezler icin yatay duzen (768x512): arma ezilmez.</summary>
    static Texture2D DokuYatay(Sancak s) => Uret(s, BOY, EN, Anahtar(s) + "_y");

    static Texture2D Uret(Sancak s, int EN, int BOY, string an)
    {
        if (doku.TryGetValue(an, out var t) && t) return t;
        Color a = Renk(s.renkA), b = Renk(s.renkB), iplik = Color.Lerp(b, new Color(.86f, .68f, .36f), .55f);
        var m = Maske(s.arma);
        var p = new Color32[EN * BOY];
        float oran = EN / (float)BOY, k = 1.3f / EN, h = 1 / oran;
        float ay = h > 1 ? h * .565f : h * .5f, ab = Mathf.Min(.74f, h * .76f), kk = Mathf.Min(1, h);
        for (int y = 0; y < BOY; y++)
        {
            float v = (y + .5f) / BOY, yy = v / oran;
            for (int x = 0; x < EN; x++)
            {
                float u = (x + .5f) / EN;
                var c = Piksel(s, m, a, b, u, v, k, oran, .5f, ay, ab);
                // kenar seridi: iki ince cizgi
                float kn = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(yy, h - yy));
                float dis = Mathf.Clamp01((.030f * kk - kn) / k + .5f), cz = Mathf.Clamp01((.0042f * kk - Mathf.Abs(kn - .052f * kk)) / k + .5f);
                c = Color.LerpUnclamped(c, iplik * (.80f + .20f * Mathf.Sin((x + y) * .55f)), dis);
                c = Color.LerpUnclamped(c, iplik, cz * .85f);
                // dokuma ve hafif solma
                float d = 1 + (((x >> 1) + (y >> 1) & 1) == 0 ? .028f : -.028f) + Mathf.PerlinNoise(x * .013f + 7, y * .011f + 3) * .16f - .08f;
                c.r *= d; c.g *= d; c.b *= d; c.a = 1;
                p[y * EN + x] = c;
            }
        }
        t = new Texture2D(EN, BOY, TextureFormat.RGBA32, true) { name = "Sancak " + an, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        t.SetPixels32(p);
        t.Apply(true, false);
        doku[an] = t;
        return t;
    }

    /// <summary>Kare resim icinde kalkan bicimli arma: listeler, harita ve gostergeler icin.</summary>
    public static Sprite Arma(Sancak s)
    {
        string an = Anahtar(s);
        if (arma.TryGetValue(an, out var r) && r) return r;
        Color a = Renk(s.renkA), b = Renk(s.renkB), al0 = new Color(.36f, .25f, .11f), al1 = new Color(.96f, .82f, .52f);
        var m = Maske(s.arma);
        var p = new Color32[ARMA * ARMA];
        float k = 1.4f / ARMA;
        for (int y = 0; y < ARMA; y++)
            for (int x = 0; x < ARMA; x++)
            {
                float u = (x + .5f) / ARMA, v = (y + .5f) / ARMA;
                float d = Kalkan(u, v);
                float dolu = Mathf.Clamp01(-d / k + .5f);
                if (dolu <= 0) { p[y * ARMA + x] = new Color32(20, 14, 9, 0); continue; }
                float su = (u - .08f) / .84f, sv = (v - .03f) / .94f;
                var c = Piksel(s, m, a, b, su, sv, k * 1.2f, .894f, .5f, .625f, .70f);
                c *= 1.10f - .30f * (1 - v) + .10f * (.5f - Mathf.Abs(u - .36f));
                float ks = Mathf.Clamp01((d + .048f) / k + .5f);
                var alt = Color.LerpUnclamped(al0, al1, Mathf.Clamp01(.50f + (v - .5f) * .55f + (.5f - u) * .45f));
                c = Color.LerpUnclamped(c, alt, ks);
                float cizgi = Mathf.Clamp01((.009f - Mathf.Abs(d + .050f)) / k + .5f) + Mathf.Clamp01((d + .012f) / k + .5f);
                c = Color.LerpUnclamped(c, new Color(.07f, .045f, .025f), Mathf.Clamp01(cizgi) * .85f);
                c.a = dolu;
                p[y * ARMA + x] = c;
            }
        var t = new Texture2D(ARMA, ARMA, TextureFormat.RGBA32, true) { name = "Arma " + an, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels32(p);
        t.Apply(true, true);
        r = Sprite.Create(t, new Rect(0, 0, ARMA, ARMA), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        r.name = "arma " + an;
        arma[an] = r;
        return r;
    }

    /// <summary>Tasarim ekrani icin armasiz kucuk desen ornegi (64x64).</summary>
    public static Sprite DesenOrnek(int desen, string renkA, string renkB)
    {
        string an = "d" + desen + renkA + renkB;
        if (arma.TryGetValue(an, out var r) && r) return r;
        const int N = 64;
        Color a = Renk(renkA), b = Renk(renkB);
        var p = new Color32[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = Color.LerpUnclamped(a, b, Desen(desen, (x + .5f) / N, (y + .5f) / N, 1.4f / N, 1));
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels32(p);
        t.Apply(true, true);
        return arma[an] = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
    }

    /// <summary>Kalkanin isaretli yaklasik uzakligi (eksi: ic).</summary>
    static float Kalkan(float u, float v)
    {
        float x = Mathf.Abs(u - .5f), y = v;
        float ust = y - (.965f - .035f * Mathf.Cos(x * 7.4f));
        float w;
        if (y > .52f) w = .42f;
        else { float t = Mathf.Clamp01((y - .02f) / .50f); w = .42f * Mathf.Pow(Mathf.Sin(t * Mathf.PI * .5f), .74f); }
        float yan = (x - w) * (y > .52f ? 1 : .80f);
        return Mathf.Max(Mathf.Max(ust, yan), .02f - y);
    }

    // ---------------------------------------------------------------- bez
    public static Material BezMat(Sancak s) => Malzeme(s, false);

    static Material Malzeme(Sancak s, bool yatay)
    {
        string an = Anahtar(s) + (yatay ? "_y" : "");
        if (mat.TryGetValue(an, out var m) && m) return m;
        var pf = Varliklar.I.Prefab("sancak_bez");
        var kay = pf ? pf.GetComponent<MeshRenderer>().sharedMaterial : null;
        if (!kay) return Varliklar.I.bayrakMat;
        m = new Material(kay) { name = "Bez " + an, enableInstancing = true };
        m.SetTexture("_BaseMap", yatay ? DokuYatay(s) : Doku(s));
        mat[an] = m;
        return m;
    }

    /// <summary>Dalgasiz, isik alan sade malzeme: ortasi a, kenari b renginde (onizleme sahnesinin dekoru icin).</summary>
    public static Material DuzMat(Color a, Color b)
    {
        var pf = Varliklar.I.Prefab("sancak_bez");
        var m = new Material(pf ? pf.GetComponent<MeshRenderer>().sharedMaterial : Varliklar.I.bayrakMat);
        const int N = 64;
        var p = new Color32[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = Color.Lerp(a, b, Mathf.Clamp01(new Vector2(x - N / 2f, y - N / 2f).magnitude / (N * .5f)));
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(p);
        t.Apply(false, true);
        m.SetTexture("_BaseMap", t);
        m.SetFloat("_Dalga", 0);
        m.SetFloat("_Gecirgen", 0);
        return m;
    }

    /// <summary>Direge solundan bagli bez: yerel +x disari, +y yukari, ust kenar y = 0.</summary>
    public static GameObject Bez(Sancak s, float en, float boy, Transform ebeveyn)
    {
        var g = new GameObject("bez");
        g.transform.SetParent(ebeveyn, false);
        g.AddComponent<MeshFilter>().sharedMesh = Orgu(en, boy);
        g.AddComponent<MeshRenderer>().sharedMaterial = Malzeme(s, en > boy * .95f);
        return g;
    }

    /// <summary>Var olan bir bezin tasarimini degistirir (sahiplik degisince).</summary>
    public static void BezDegistir(GameObject bez, Sancak s) { if (bez && bez.TryGetComponent<MeshRenderer>(out var r)) { var b = bez.GetComponent<MeshFilter>().sharedMesh.bounds.size; r.sharedMaterial = Malzeme(s, b.x / 1.1f > b.y / 1.15f * .95f); } }

    static Mesh Orgu(float en, float boy)
    {
        var an = new Vector2Int(Mathf.RoundToInt(en * 100), Mathf.RoundToInt(boy * 100));
        if (orgu.TryGetValue(an, out var m) && m) return m;
        const int X = 14, Y = 12;
        var v = new Vector3[(X + 1) * (Y + 1)];
        var n = new Vector3[v.Length];
        var t = new Vector4[v.Length];
        var u = new Vector2[v.Length];
        var ix = new int[X * Y * 6];
        for (int y = 0; y <= Y; y++)
            for (int x = 0; x <= X; x++)
            {
                int i = y * (X + 1) + x;
                float fx = x / (float)X, fy = y / (float)Y;
                v[i] = new Vector3(fx * en, (fy - 1) * boy, 0);
                n[i] = Vector3.back;
                t[i] = new Vector4(1, 0, 0, -1);
                u[i] = new Vector2(fx, fy);
            }
        int k = 0;
        for (int y = 0; y < Y; y++)
            for (int x = 0; x < X; x++)
            {
                int i = y * (X + 1) + x;
                ix[k++] = i; ix[k++] = i + X + 1; ix[k++] = i + 1;
                ix[k++] = i + 1; ix[k++] = i + X + 1; ix[k++] = i + X + 2;
            }
        m = new Mesh { name = $"SancakBez {en:0.0}x{boy:0.0}", vertices = v, normals = n, tangents = t, uv = u, triangles = ix };
        // dalgalanma payi
        m.bounds = new Bounds(new Vector3(en * .5f, -boy * .5f, 0), new Vector3(en * 1.1f, boy * 1.15f, en * .8f));
        orgu[an] = m;
        return m;
    }

    /// <summary>Tasarim ekraninda biriken denemeleri birakir (kullanilanlar kalir).</summary>
    public static void Sadelestir(ICollection<Sancak> kalan)
    {
        var k = new HashSet<string>();
        foreach (var s in kalan) if (s != null) { k.Add(Anahtar(s)); k.Add(Anahtar(s) + "_y"); }
        foreach (var a in new List<string>(doku.Keys)) if (!k.Contains(a)) { if (mat.TryGetValue(a, out var m) && m) Object.Destroy(m); mat.Remove(a); Object.Destroy(doku[a]); doku.Remove(a); }
        foreach (var a in new List<string>(arma.Keys)) if (!k.Contains(a)) { var s = arma[a]; if (s) { Object.Destroy(s.texture); Object.Destroy(s); } arma.Remove(a); }
    }
}
