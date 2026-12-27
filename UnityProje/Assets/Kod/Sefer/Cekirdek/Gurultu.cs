using UnityEngine;

/// <summary>Unity'den bagimsiz, tohumlu Perlin gurultusu ve rastgele sayi.</summary>
public static class Gurultu
{
    static readonly int[] p = Kur();
    static int[] Kur() { var a = new int[512]; var s = new int[256]; for (int i = 0; i < 256; i++) s[i] = i; uint r = 2463534242; for (int i = 255; i > 0; i--) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; int j = (int)(r % (uint)(i + 1)); (s[i], s[j]) = (s[j], s[i]); } for (int i = 0; i < 512; i++) a[i] = s[i & 255]; return a; }
    static float G(int h, float x, float y) { switch (h & 7) { case 0: return x + y; case 1: return x - y; case 2: return -x + y; case 3: return -x - y; case 4: return x * 1.414f; case 5: return -x * 1.414f; case 6: return y * 1.414f; default: return -y * 1.414f; } }
    static float F(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    /// <summary>-1..1</summary>
    public static float P(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float xf = x - xi, yf = y - yi; xi &= 255; yi &= 255; float u = F(xf), v = F(yf);
        int aa = p[p[xi] + yi], ab = p[p[xi] + yi + 1], ba = p[p[xi + 1] + yi], bb = p[p[xi + 1] + yi + 1];
        return Mathf.Clamp(Mathf.Lerp(Mathf.Lerp(G(aa, xf, yf), G(ba, xf - 1, yf), u), Mathf.Lerp(G(ab, xf, yf - 1), G(bb, xf - 1, yf - 1), u), v) * .9f, -1, 1);
    }
    public static float Fbm(float x, float y, float f, int o, int s = 0) { float r = 0, a = 1, t = 0; for (int i = 0; i < o; i++) { r += a * P(x * f + s * 31.7f + i * 17.3f + 100, y * f + s * 17.9f + i * 9.1f + 100); t += a; a *= .5f; f *= 2.03f; } return r / t; }
    /// <summary>0..1, sirt (ridged) gurultusu: dag sirtlari icin</summary>
    public static float Sirt(float x, float y, float f, int o, int s = 0) { float r = 0, a = 1, t = 0; for (int i = 0; i < o; i++) { float n = 1 - Mathf.Abs(P(x * f + s * 31.7f + i * 17.3f + 100, y * f + s * 17.9f + i * 9.1f + 100)) * 1.4f; r += a * Mathf.Clamp01(n * n); t += a; a *= .5f; f *= 2.07f; } return r / t; }
}
/// <summary>Kaydedilebilir rastgele uretec (durumu SeferDurum.rastgele icinde).</summary>
public class Zar
{
    public ulong s; public Zar(ulong t) { s = t == 0 ? 0x9E3779B97F4A7C15UL : t; }
    public ulong U() { s ^= s >> 12; s ^= s << 25; s ^= s >> 27; return s * 2685821657736338717UL; }
    public float F() => (U() >> 40) / 16777216f; public float A(float a, float b) => a + (b - a) * F(); public int I(int a, int b) => b <= a ? a : a + (int)(U() % (ulong)(b - a)); public bool O(float p) => F() < p; public T Sec<T>(System.Collections.Generic.IList<T> l) => l[I(0, l.Count)];
}
