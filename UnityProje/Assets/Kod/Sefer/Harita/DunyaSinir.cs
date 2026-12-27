using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Devlet topraklari: her hucre yol uzakligina gore en yakin yerlesime aittir (dag ve nehirler dogal sinir olur).
/// Sahiplik degisince yalniz renk ve sinir uzakligi yeniden hesaplanir; arazi golgelendiricisi siniri yere boyar.
/// </summary>
public sealed class DunyaSinir : IDisposable
{
    const int GX = DunyaUret.GX, GY = DunyaUret.GY, K = 2, W = GX * K, H = GY * K;      // 2 birimlik doku
    readonly byte[] bolge;                                                            // en yakin yerlesim
    readonly Texture2D doku;
    readonly Color32[] c = new Color32[W * H];
    readonly byte[] sahip = new byte[W * H];
    readonly float[] uz = new float[W * H], ara = new float[W * H];

    /// <summary>Bolge haritasini hesaplar (Editor pisirir; yaklasik yarim saniye surer).</summary>
    public static byte[] BolgeHesapla() => new DunyaSinir().bolge;

    DunyaSinir()
    {
        bolge = new byte[W * H];
        Bolgele();
    }

    public DunyaSinir(DunyaVeri v)
    {
        doku = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Sinir" };
        bolge = v.bolge;
        if (bolge == null || bolge.Length != W * H) { bolge = new byte[W * H]; Bolgele(); }
        Shader.SetGlobalTexture("_DSD_SinirDoku", doku);
    }

    public void Dispose() => UnityEngine.Object.Destroy(doku);

    /// <summary>Cok kaynakli en kisa yol yayilimi; sehirler biraz daha genis yayilir.</summary>
    void Bolgele()
    {
        var d = DunyaUret.I;
        var m = new float[GX * GY];
        var kim = new byte[GX * GY];
        for (int k = 0; k < m.Length; k++) { m[k] = 1e9f; kim[k] = 255; }
        var y = new List<(float f, int k)>(8192);
        void It(float f, int k)
        {
            y.Add((f, k));
            int i = y.Count - 1;
            while (i > 0) { int p = (i - 1) / 2; if (y[p].f <= y[i].f) break; (y[p], y[i]) = (y[i], y[p]); i = p; }
        }
        (float f, int k) Al()
        {
            var r = y[0];
            y[0] = y[y.Count - 1];
            y.RemoveAt(y.Count - 1);
            for (int i = 0; ;)
            {
                int s = i * 2 + 1;
                if (s >= y.Count) break;
                if (s + 1 < y.Count && y[s + 1].f < y[s].f) s++;
                if (y[i].f <= y[s].f) break;
                (y[i], y[s]) = (y[s], y[i]);
                i = s;
            }
            return r;
        }
        for (int s = 0; s < DunyaUret.Yerler.Length; s++)
        {
            int k = DunyaUret.Hucre(DunyaUret.Yerler[s].p);
            m[k] = DunyaUret.Yerler[s].tur == YerTur.Sehir ? 0 : DunyaUret.Yerler[s].tur == YerTur.Kale ? 5 : 11;
            kim[k] = (byte)s;
            It(m[k], k);
        }
        while (y.Count > 0)
        {
            var (f, k) = Al();
            if (f > m[k]) continue;
            int x = k % GX, z = k / GX;
            for (int q = 0; q < 8; q++)
            {
                int u = x + (q == 0 || q > 5 ? 1 : q == 1 || q == 4 || q == 5 ? -1 : 0), v = z + (q == 2 || q == 4 || q == 6 ? 1 : q == 3 || q == 5 || q == 7 ? -1 : 0);
                if (u < 0 || v < 0 || u >= GX || v >= GY) continue;
                int n = v * GX + u;
                var t = (Arazi)d.tur[n];
                float g = (t == Arazi.Dag ? 3.4f : t == Arazi.Deniz ? 2.2f : t == Arazi.Nehir ? 3.5f : t == Arazi.Tepe ? 1.4f : 1) * (q > 3 ? 1.414f : 1) + f;
                if (g < m[n]) { m[n] = g; kim[n] = kim[k]; It(g, n); }
            }
        }
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++) bolge[j * W + i] = kim[(j / K) * GX + i / K];
        Yumusat();
    }

    /// <summary>Izgara basamaklarini siler: her bolgenin bulanik maskesinden en guclu olani secilir.</summary>
    void Yumusat()
    {
        var en = new float[W * H];
        var kim = new byte[W * H];
        var a = new float[W * H];
        var t = new float[W * H];
        const int R = 7;
        for (int s = 0; s < DunyaUret.Yerler.Length; s++)
        {
            for (int k = 0; k < a.Length; k++) a[k] = bolge[k] == s ? 1 : 0;
            for (int g = 0; g < 3; g++)
            {
                for (int j = 0; j < H; j++)
                {
                    float q = 0;
                    for (int i = -R; i <= R; i++) q += a[j * W + Mathf.Clamp(i, 0, W - 1)];
                    for (int i = 0; i < W; i++) { t[j * W + i] = q; q += a[j * W + Mathf.Min(W - 1, i + R + 1)] - a[j * W + Mathf.Max(0, i - R)]; }
                }
                for (int i = 0; i < W; i++)
                {
                    float q = 0;
                    for (int j = -R; j <= R; j++) q += t[Mathf.Clamp(j, 0, H - 1) * W + i];
                    for (int j = 0; j < H; j++) { a[j * W + i] = q / ((2 * R + 1) * (2 * R + 1)); q += t[Mathf.Min(H - 1, j + R + 1) * W + i] - t[Mathf.Max(0, j - R) * W + i]; }
                }
            }
            for (int k = 0; k < a.Length; k++) if (a[k] > en[k]) { en[k] = a[k]; kim[k] = (byte)s; }
        }
        Array.Copy(kim, bolge, kim.Length);
    }

    public int Bolge(Vector2 p) => bolge[Mathf.Clamp((int)(p.y / 2), 0, H - 1) * W + Mathf.Clamp((int)(p.x / 2), 0, W - 1)];

    /// <param name="yerSahip">yerlesim -> devlet</param>
    /// <param name="renk">devlet -> renk</param>
    public void Tazele(Func<int, int> yerSahip, Func<int, Color> renk)
    {
        for (int k = 0; k < bolge.Length; k++) sahip[k] = (byte)yerSahip(bolge[k]);
        // baska devlete uzaklik: iki gecisli zincir uzakligi
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i, s = sahip[k];
                bool e = i > 0 && sahip[k - 1] != s || i < W - 1 && sahip[k + 1] != s || j > 0 && sahip[k - W] != s || j < H - 1 && sahip[k + W] != s;
                uz[k] = e ? .5f : 99;
            }
        for (int j = 0; j < H; j++)
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                float m = uz[k];
                if (i > 0) m = Mathf.Min(m, uz[k - 1] + 1);
                if (j > 0) m = Mathf.Min(m, uz[k - W] + 1);
                if (i > 0 && j > 0) m = Mathf.Min(m, uz[k - W - 1] + 1.414f);
                if (i < W - 1 && j > 0) m = Mathf.Min(m, uz[k - W + 1] + 1.414f);
                uz[k] = m;
            }
        for (int j = H - 1; j >= 0; j--)
            for (int i = W - 1; i >= 0; i--)
            {
                int k = j * W + i;
                float m = uz[k];
                if (i < W - 1) m = Mathf.Min(m, uz[k + 1] + 1);
                if (j < H - 1) m = Mathf.Min(m, uz[k + W] + 1);
                if (i < W - 1 && j < H - 1) m = Mathf.Min(m, uz[k + W + 1] + 1.414f);
                if (i > 0 && j < H - 1) m = Mathf.Min(m, uz[k + W - 1] + 1.414f);
                uz[k] = m;
            }
        for (int j = 1; j < H - 1; j++)                                     // uzakligi yumusat
            for (int i = 1; i < W - 1; i++)
            {
                int k = j * W + i;
                ara[k] = (uz[k] * 4 + (uz[k - 1] + uz[k + 1] + uz[k - W] + uz[k + W]) * 2 + uz[k - W - 1] + uz[k - W + 1] + uz[k + W - 1] + uz[k + W + 1]) / 16;
            }
        for (int k = 0; k < c.Length; k++)
        {
            Color r = renk(sahip[k]);
            c[k] = new Color(r.r, r.g, r.b, Mathf.Clamp01((ara[k] > 0 ? ara[k] : uz[k]) * 2 / 16));
        }
        doku.SetPixels32(c);
        doku.Apply(false);
    }

    /// <summary>Yakinda ince ve sakin, genel gorunumde kalin ve belirgin.</summary>
    public void Guncelle(float oran, float gece)
    {
        Shader.SetGlobalVector("_DSD_SinirAyar", new Vector4(Mathf.Lerp(.40f, .95f, Mathf.InverseLerp(.15f, .75f, oran)), Mathf.Lerp(.60f, 2.3f, oran * oran), .5f + gece, 0));
    }
}
