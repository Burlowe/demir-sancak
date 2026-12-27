using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

/// <summary>
/// Dunya arazisini pisirir: DunyaUret yuksekligi + asinma, yollarin araziye oturmasi, kumsallar; normal/ortme, iklim, uzaklik ve tarla dokulari.
/// Yerlesim, nehir, yol ve gecit yerleri simulasyon izgarasiyla ayni kalir.
/// </summary>
public static partial class DunyaKur
{
    const int W = 2800, B = 2320;                                        // .5 birim/doku noktasi
    const float ADIM = .5f;
    static float[] yuk;                                                  // son yukseklik
    static float[] yolU, nehU, kiyiU, dagM;                              // uzaklik alanlari (birim) ve dag maskesi
    static readonly List<(List<Vector2> n, float gen)> yollar = new List<(List<Vector2>, float)>();

    static float PX(int i) => DunyaVeri.X0 + (i + .5f) * ADIM;
    static float PZ(int j) => DunyaVeri.Z0 + (j + .5f) * ADIM;
    static float Yum(float a, float b, float x) => DunyaUret.Yum(a, b, x);

    static float Al(float[] a, float x, float z)
    {
        float fx = (x - DunyaVeri.X0) / ADIM - .5f, fz = (z - DunyaVeri.Z0) / ADIM - .5f;
        int i = Mathf.Clamp((int)fx, 0, W - 2), j = Mathf.Clamp((int)fz, 0, B - 2);
        fx = Mathf.Clamp01(fx - i);
        fz = Mathf.Clamp01(fz - j);
        int k = j * W + i;
        return Mathf.Lerp(Mathf.Lerp(a[k], a[k + 1], fx), Mathf.Lerp(a[k + W], a[k + W + 1], fx), fz);
    }

    static void Satir(Action<int> f) => Parallel.For(0, B, f);

    static void AraziPisir()
    {
        var d = DunyaUret.I;
        var t0 = DateTime.Now;
        yuk = new float[W * B];
        yolU = new float[W * B];
        nehU = new float[W * B];
        kiyiU = new float[W * B];
        dagM = new float[W * B];
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                float x = PX(i), z = PZ(j);
                int k = j * W + i;
                yuk[k] = d.Yukseklik(x, z);
                kiyiU[k] = DunyaUret.Kara(x, z);
                yolU[k] = nehU[k] = 99;
            }
        });
        Debug.Log($"DUNYA ham yukseklik {(DateTime.Now - t0).TotalSeconds:F1} s");
        NehirUzaklik(d);
        Kumsal();
        NehirYatagi(d);
        DagIsle();
        YollariKur(d);
        YollariOturt();
        YastikDuzle();
        Debug.Log($"DUNYA arazi {(DateTime.Now - t0).TotalSeconds:F1} s");
        DokulariYaz(d);
        Debug.Log($"DUNYA dokular {(DateTime.Now - t0).TotalSeconds:F1} s");
    }

    /// <summary>Nokta zinciri boyunca, r uzakligina kadar her noktada en kucuk (uzaklik, zincir boyu 0-1) degerini isler.</summary>
    static void Zincir(IList<Vector2> n, float r, Action<int, float, float> f)
    {
        for (int s = 1; s < n.Count; s++)
        {
            Vector2 a = n[s - 1], b = n[s], q = b - a;
            float L = Mathf.Max(1e-4f, q.sqrMagnitude);
            int i0 = Mathf.Max(0, (int)((Mathf.Min(a.x, b.x) - r - DunyaVeri.X0) / ADIM)), i1 = Mathf.Min(W - 1, (int)((Mathf.Max(a.x, b.x) + r - DunyaVeri.X0) / ADIM));
            int j0 = Mathf.Max(0, (int)((Mathf.Min(a.y, b.y) - r - DunyaVeri.Z0) / ADIM)), j1 = Mathf.Min(B - 1, (int)((Mathf.Max(a.y, b.y) + r - DunyaVeri.Z0) / ADIM));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new Vector2(PX(i), PZ(j));
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, q) / L), u = (p - a - q * t).magnitude;
                    if (u < r) f(j * W + i, u, (s - 1 + t) / (n.Count - 1));
                }
        }
    }

    public static float NehirGen(float t) => Mathf.Lerp(1.8f, 5.2f, t);

    /// <summary>Nehrin son noktasindan denize kadar uzatilmis cizgisi (yalniz gorsel).</summary>
    static List<Vector2> DenizeUzat(List<Vector2> r)
    {
        var o = new List<Vector2>(r);
        var p = r[r.Count - 1];
        var y = (p - r[r.Count - 3]).normalized;
        for (int k = 0; k < 14 && DunyaUret.Kara(p.x, p.y) > -8; k++)
        {
            // akis yonunu denize inen egime dogru cevir
            var e = new Vector2(DunyaUret.Kara(p.x - 3, p.y) - DunyaUret.Kara(p.x + 3, p.y), DunyaUret.Kara(p.x, p.y - 3) - DunyaUret.Kara(p.x, p.y + 3)).normalized;
            y = (y * .7f + e * .3f).normalized;
            p += y * 5;
            o.Add(p);
        }
        return o;
    }

    static void NehirUzaklik(DunyaUret d)
    {
        foreach (var n in d.nehirler)
        {
            var r = DenizeUzat(n);
            Zincir(r, 24, (k, u, t) => nehU[k] = Mathf.Min(nehU[k], u - NehirGen(t) * .80f));
        }
    }

    /// <summary>Belirgin nehir kiyisi: su genisligi simulasyondaki nehir kadar, yatak derin, kenar hafif yukselir; agizda denize kadar acik kalir.</summary>
    static void NehirYatagi(DunyaUret d)
    {
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                float u = nehU[k] + Gurultu.Fbm(PX(i), PZ(j), .13f, 3, 55) * .8f;
                if (u > 9 || kiyiU[k] < -9) continue;
                float su = d.NehirSu(new Vector2(PX(i), PZ(j))), g = u > 0 ? Yum(2, 9, kiyiU[k]) : 1;
                float h = u > 0 ? Mathf.Lerp(Mathf.Max(yuk[k], su + .10f + .34f * u), yuk[k], Yum(1.6f, 8.5f, u)) : Mathf.Min(yuk[k], su - .12f - 1.25f * Yum(0, 1.9f, -u));
                yuk[k] = Mathf.Lerp(yuk[k], h, g);
            }
        });
    }

    /// <summary>Kiyi cizgisindeki basamagi kumsal egimine, yer yer kayalik yarlara cevirir.</summary>
    static void Kumsal()
    {
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                float u = kiyiU[k];
                if (u < -14 || u > 20) continue;
                float x = PX(i), z = PZ(j), yar = Yum(.12f, .34f, Gurultu.Fbm(x, z, .013f, 3, 77));
                foreach (var s in DunyaUret.Yerler) yar *= Yum(24, 60, (s.p - new Vector2(x, z)).magnitude);
                float kum = u < 0 ? u * .20f : u * .075f + u * u * .006f;
                float h = Mathf.Lerp(kum, yuk[k], Yum(3, 15, u));
                float kaya = u < -1.5f ? kum : Mathf.Lerp(kum, yuk[k] + 2.6f + Gurultu.Fbm(x, z, .16f, 3, 9) * 1.6f, Yum(-1.2f, 3.4f, u + Gurultu.Fbm(x, z, .11f, 3, 78) * 3)) * (1 - Yum(9, 19, u)) + yuk[k] * Yum(9, 19, u);
                yuk[k] = Mathf.Lerp(h, kaya, yar * Yum(-1, 4, nehU[k]));
            }
        });
    }

    /// <summary>Daglara sirt ayrintisi ekler ve damlacik asinmasiyla vadiler oyar (1 birimlik izgarada).</summary>
    static void DagIsle()
    {
        int w = W / 2, b = B / 2;
        var h = new float[w * b];
        var m = new float[w * b];
        Parallel.For(0, b, j =>
        {
            for (int i = 0; i < w; i++)
            {
                int k = j * 2 * W + i * 2;
                h[j * w + i] = (yuk[k] + yuk[k + 1] + yuk[k + W] + yuk[k + W + 1]) * .25f;
            }
        });
        var bl = Bulanik(h, w, b, 5);
        Parallel.For(0, b, j =>
        {
            for (int i = 0; i < w; i++)
            {
                int q = j * w + i;
                float x = DunyaVeri.X0 + i + 1, z = DunyaVeri.Z0 + j + 1;
                float a = Yum(8.5f, 17, bl[q]) * Yum(2, 9, nehU[j * 2 * W + i * 2]);
                foreach (var s in DunyaUret.Yerler) a *= Yum(17, 30, (s.p - new Vector2(x, z)).magnitude);
                foreach (var c in DunyaUret.Kamplar) a *= Yum(10, 20, (c.p - new Vector2(x, z)).magnitude);
                m[q] = a;
                h[q] += a * ((Gurultu.Sirt(x, z, .045f, 5, 31) - .42f) * 15 + Gurultu.Fbm(x, z, .14f, 3, 32) * 2.4f) * Mathf.Clamp01(bl[q] / 30);
            }
        });
        var once = (float[])h.Clone();
        Asindir(h, m, w, b, 520000);
        Parallel.For(0, b, j => { for (int i = 0; i < w; i++) once[j * w + i] = h[j * w + i] - bl[j * w + i]; });
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                float fx = Mathf.Clamp(i * .5f - .25f, 0, w - 1.001f), fy = Mathf.Clamp(j * .5f - .25f, 0, b - 1.001f);
                int x = (int)fx, y = (int)fy, q = y * w + x, r = Mathf.Min(w - 1, x + 1) - x, s = (Mathf.Min(b - 1, y + 1) - y) * w;
                fx -= x;
                fy -= y;
                float I(float[] a) => Mathf.Lerp(Mathf.Lerp(a[q], a[q + r], fx), Mathf.Lerp(a[q + s], a[q + s + r], fx), fy);
                float mm = I(m);
                int k = j * W + i;
                dagM[k] = mm;
                if (mm < .001f) continue;
                float px = PX(i), pz = PZ(j);
                float son = I(bl) + I(once) + (Gurultu.Sirt(px, pz, .19f, 3, 33) - .4f) * 1.5f * mm;
                yuk[k] = Mathf.Lerp(yuk[k], Mathf.Max(son, .4f), mm);
            }
        });
    }

    /// <summary>Su damlaciklari yamactan akarken toprak soker ve birakir. m: nerede ne kadar.</summary>
    static void Asindir(float[] h, float[] m, int w, int b, int damla)
    {
        var r = new System.Random(17);
        var aday = new List<int>();
        for (int q = 0; q < h.Length; q++)
            if (m[q] > .15f) aday.Add(q);
        for (int n = 0; n < damla; n++)
        {
            int q0 = aday[r.Next(aday.Count)];
            float x = q0 % w + (float)r.NextDouble(), y = q0 / w + (float)r.NextDouble(), dx = 0, dy = 0, hiz = 1, su = 1, tor = 0;
            for (int s = 0; s < 46; s++)
            {
                int i = (int)x, j = (int)y;
                if (i < 1 || j < 1 || i > w - 3 || j > b - 3) break;
                int q = j * w + i;
                float u = x - i, v = y - j, a = h[q], c = h[q + 1], e = h[q + w], f = h[q + w + 1];
                float gx = (c - a) * (1 - v) + (f - e) * v, gy = (e - a) * (1 - u) + (f - c) * u, hh = a * (1 - u) * (1 - v) + c * u * (1 - v) + e * (1 - u) * v + f * u * v;
                dx = dx * .12f - gx * .88f;
                dy = dy * .12f - gy * .88f;
                float L = Mathf.Sqrt(dx * dx + dy * dy);
                if (L < 1e-5f) break;
                dx /= L;
                dy /= L;
                float nx = x + dx, ny = y + dy;
                int i2 = (int)nx, j2 = (int)ny;
                if (i2 < 1 || j2 < 1 || i2 > w - 3 || j2 > b - 3) break;
                int q2 = j2 * w + i2;
                float u2 = nx - i2, v2 = ny - j2, yeni = h[q2] * (1 - u2) * (1 - v2) + h[q2 + 1] * u2 * (1 - v2) + h[q2 + w] * (1 - u2) * v2 + h[q2 + w + 1] * u2 * v2, fark = yeni - hh;
                float kap = Mathf.Max(-fark, .012f) * hiz * su * 5.5f;
                if (tor > kap || fark > 0)
                {
                    float k = fark > 0 ? Mathf.Min(fark, tor) : (tor - kap) * .22f;
                    tor -= k;
                    k *= m[q];
                    h[q] += k * (1 - u) * (1 - v);
                    h[q + 1] += k * u * (1 - v);
                    h[q + w] += k * (1 - u) * v;
                    h[q + w + 1] += k * u * v;
                }
                else
                {
                    float k = Mathf.Min((kap - tor) * .26f, -fark);
                    tor += k;
                    k *= m[q];
                    for (int o = -1; o <= 2; o++)
                        for (int p = -1; p <= 2; p++)
                        {
                            float g = Mathf.Max(0, 1.7f - Mathf.Sqrt((p - u) * (p - u) + (o - v) * (o - v)));
                            h[q + o * w + p] -= k * g * .16f;
                        }
                }
                hiz = Mathf.Sqrt(Mathf.Max(0, hiz * hiz - fark * 3.2f));
                su *= .976f;
                x = nx;
                y = ny;
            }
        }
    }

    static float[] Bulanik(float[] a, int w, int b, int r)
    {
        var o = new float[a.Length];
        var t = new float[a.Length];
        for (int g = 0; g < 2; g++)
        {
            var k = g == 0 ? a : o;
            Parallel.For(0, b, j =>
            {
                float s = 0;
                for (int i = -r; i <= r; i++) s += k[j * w + Mathf.Clamp(i, 0, w - 1)];
                for (int i = 0; i < w; i++)
                {
                    t[j * w + i] = s / (2 * r + 1);
                    s += k[j * w + Mathf.Min(w - 1, i + r + 1)] - k[j * w + Mathf.Max(0, i - r)];
                }
            });
            Parallel.For(0, w, i =>
            {
                float s = 0;
                for (int j = -r; j <= r; j++) s += t[Mathf.Clamp(j, 0, b - 1) * w + i];
                for (int j = 0; j < b; j++)
                {
                    o[j * w + i] = s / (2 * r + 1);
                    s += t[Mathf.Min(b - 1, j + r + 1) * w + i] - t[Mathf.Max(0, j - r) * w + i];
                }
            });
        }
        return o;
    }

    // ------------------------------------------------------------------ yollar
    /// <summary>Izgara yolunu yumusatir ve konuma bagli hafif kivrim verir (ayni yolu paylasan guzergahlar ust uste kalir).</summary>
    static List<Vector2> YolYumusat(List<Vector2> l, float kiv)
    {
        var d = DunyaUret.I;
        var r = new List<Vector2>(l);
        for (int t = 0; t < 26; t++)
            for (int k = 1; k < r.Count - 1; k++)
            {
                var q = r[k] * .5f + (r[k - 1] + r[k + 1]) * .25f;
                var fark = q - l[k];
                r[k] = l[k] + Vector2.ClampMagnitude(fark, 3.1f);
            }
        var o = new List<Vector2>();
        for (int k = 0; k < r.Count - 1; k++)
        {
            var a = r[Mathf.Max(0, k - 1)];
            var b = r[k];
            var c = r[k + 1];
            var e = r[Mathf.Min(r.Count - 1, k + 2)];
            int n = Mathf.Max(1, Mathf.RoundToInt((c - b).magnitude / 1.4f));
            for (int j = 0; j < n; j++)
            {
                float t = j / (float)n, t2 = t * t, t3 = t2 * t;
                var p = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * t2 + (3 * b - a - 3 * c + e) * t3);
                float g = kiv;
                foreach (var q in d.kopruler) g *= Yum(8, 22, (q.p - p).magnitude);
                foreach (var s in DunyaUret.Yerler) g *= Yum(s.tur == YerTur.Sehir ? 14 : 9, 26, (s.p - p).magnitude);
                p += new Vector2(Gurultu.Fbm(p.x, p.y, .045f, 2, 61), Gurultu.Fbm(p.x, p.y, .045f, 2, 62)) * 4.2f * g;
                o.Add(p);
            }
        }
        o.Add(r[r.Count - 1]);
        return o;
    }

    static void YollariKur(DunyaUret d)
    {
        yollar.Clear();
        foreach (var y in d.yollar) yollar.Add((YolYumusat(y, 1), 1));
        // kamplara, kiyi iskelelerine ve kesif noktalarina patika
        foreach (var c in DunyaUret.Kamplar) Patika(d, c.p, .52f);
        foreach (var p in patikaHedef) Patika(d, p, .5f);
        foreach (var (n, gen) in yollar)
            Zincir(n, 9 * gen, (k, u, _) => yolU[k] = Mathf.Min(yolU[k], u / gen));
    }

    static readonly List<Vector2> patikaHedef = new List<Vector2>();

    static void Patika(DunyaUret d, Vector2 p, float gen)
    {
        // en yakin yol noktasi
        float e = 1e9f;
        Vector2 h = p;
        foreach (var (n, g) in yollar)
            foreach (var q in n)
                if (g > .9f && (q - p).sqrMagnitude < e) { e = (q - p).sqrMagnitude; h = q; }
        var l = d.YolBul(p, h);
        if (l.Count < 2) return;
        // seyrek kose noktalarini esit araliga bol
        var r = new List<Vector2>();
        for (int k = 1; k < l.Count; k++)
        {
            int n = Mathf.Max(1, (int)((l[k] - l[k - 1]).magnitude / 4));
            for (int j = 0; j < n; j++) r.Add(Vector2.Lerp(l[k - 1], l[k], j / (float)n));
        }
        r[0] = p;
        r.Add(h);
        if (r.Count > 3) yollar.Add((YolYumusat(r, 1.3f), gen));
    }

    /// <summary>Yol boyunca yuksekligi yumusatir, araziyi yola dogru yatirir.</summary>
    static void YollariOturt()
    {
        var hedef = new float[W * B];
        var uz = new float[W * B];
        for (int k = 0; k < uz.Length; k++) uz[k] = 99;
        foreach (var (n, gen) in yollar)
        {
            int m = n.Count;
            var y = new float[m];
            for (int k = 0; k < m; k++)
            {
                y[k] = Mathf.Max(.7f, Al(yuk, n[k].x, n[k].y));
                if (Al(nehU, n[k].x, n[k].y) < 2.5f) y[k] = -1;          // su ustu: iki kiyidan ara deger
            }
            for (int k = 0; k < m; k++)
            {
                if (y[k] >= 0) continue;
                int a = k, b = k;
                while (a > 0 && y[a] < 0) a--;
                while (b < m - 1 && y[b] < 0) b++;
                float ya = y[a] < 0 ? 2 : y[a], yb = y[b] < 0 ? 2 : y[b];
                for (int q = a + 1; q < b; q++) y[q] = Mathf.Lerp(ya, yb, (q - a) / (float)(b - a));
            }
            for (int t = 0; t < 14; t++)
                for (int k = 1; k < m - 1; k++) y[k] = y[k] * .5f + (y[k - 1] + y[k + 1]) * .25f;
            Zincir(n, 6.5f, (k, u, t) =>
            {
                if (u >= uz[k]) return;
                float f = t * (m - 1);
                int i = Mathf.Min(m - 2, (int)f);
                uz[k] = u;
                hedef[k] = Mathf.Lerp(y[i], y[i + 1], f - i);
            });
        }
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                if (uz[k] > 6.4f) continue;
                float g = (1 - Yum(1.4f, 6.2f, uz[k])) * Yum(.6f, 3.2f, nehU[k]);
                yuk[k] = Mathf.Lerp(yuk[k], hedef[k] - .05f * (1 - Yum(.5f, 1.3f, uz[k])), g);
            }
        });
    }

    /// <summary>Yerlesimlerin oturdugu yastik tam duz olsun: minyatur havada kalmasin.</summary>
    static void YastikDuzle()
    {
        for (int s = 0; s < DunyaUret.Yerler.Length; s++) Yastik(DunyaUret.Yerler[s].p, Yaricap(s));
        foreach (var c in DunyaUret.Kamplar) Yastik(c.p, 6.6f);
    }

    static float Yaricap(int yer) => veri != null && yer < veri.yaricap.Length ? veri.yaricap[yer] : 12;

    static void Yastik(Vector2 p, float r)
    {
        float y = Al(yuk, p.x, p.y);
        int i0 = (int)((p.x - r * 1.8f - 3 - DunyaVeri.X0) / ADIM), i1 = (int)((p.x + r * 1.8f + 3 - DunyaVeri.X0) / ADIM), j0 = (int)((p.y - r * 1.8f - 3 - DunyaVeri.Z0) / ADIM), j1 = (int)((p.y + r * 1.8f + 3 - DunyaVeri.Z0) / ADIM);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float u = (new Vector2(PX(i), PZ(j)) - p).magnitude;
                int k = j * W + i;
                yuk[k] = Mathf.Lerp(y, yuk[k], Yum(r + .5f, r * 1.7f + 3, u) * 1f);
            }
    }

    // ------------------------------------------------------------------ dokular
    static void DokulariYaz(DunyaUret d)
    {
        // yukseklik: 16 bit
        var u16 = new ushort[W * B];
        Satir(j => { for (int i = 0; i < W; i++) u16[j * W + i] = (ushort)Mathf.Clamp((yuk[j * W + i] + 10) / 100 * 65535 + .5f, 0, 65535); });
        File.WriteAllBytes(D + "Yukseklik.png", ImageConversion.EncodeArrayToPNG(u16, GraphicsFormat.R16_UNorm, W, B));

        // normal xz, ortme, egrilik
        var b1 = Bulanik(yuk, W, B, 3);
        var b2 = Bulanik(yuk, W, B, 12);
        var b3 = Bulanik(yuk, W, B, 44);
        var c = new Color32[W * B];
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                float x0 = yuk[j * W + Mathf.Max(0, i - 1)], x1 = yuk[j * W + Mathf.Min(W - 1, i + 1)], z0 = yuk[Mathf.Max(0, j - 1) * W + i], z1 = yuk[Mathf.Min(B - 1, j + 1) * W + i];
                var n = new Vector3(x0 - x1, 2 * ADIM, z0 - z1).normalized;
                float h = yuk[k], ao = 1 - Mathf.Clamp01((b1[k] - h) * .30f) * .35f - Mathf.Clamp01((b2[k] - h) * .085f) * .45f - Mathf.Clamp01((b3[k] - h) * .030f) * .40f;
                float eg = Mathf.Clamp01(.5f + (h - b1[k]) * .55f + (h - b2[k]) * .09f);
                c[k] = new Color(n.x * .5f + .5f, n.z * .5f + .5f, Mathf.Clamp(ao, .15f, 1), eg);
            }
        });
        Yaz("Normal", c, W, B);

        // iklim (1 birim)
        int w = W / 2, b = B / 2;
        var bi = new Color32[w * b];
        Parallel.For(0, b, j =>
        {
            for (int i = 0; i < w; i++)
            {
                float x = DunyaVeri.X0 + i + .5f, z = DunyaVeri.Z0 + j + .5f, isik = 0;
                var p = new Vector2(x, z);
                for (int s = 0; s < DunyaUret.Yerler.Length; s++)
                {
                    float r = Yaricap(s);
                    isik = Mathf.Max(isik, (1 - Yum(r * .55f, r * 1.75f, (DunyaUret.Yerler[s].p - p).magnitude)) * (DunyaUret.Yerler[s].tur == YerTur.Koy ? .8f : 1));
                }
                foreach (var q in DunyaUret.Kamplar) isik = Mathf.Max(isik, (1 - Yum(.5f, 9, (q.p - p).magnitude)) * .85f);
                bi[j * w + i] = new Color(DunyaUret.Bozkirlik(x, z), DunyaUret.Kuzey(x, z), DunyaUret.Orman(x, z) * Yum(2, 7, DunyaUret.Kara(x, z)), isik);
            }
        });
        Yaz("Iklim", bi, w, b);

        // uzakliklar: yol, nehir, kiyi, yerlesim zemini
        Satir(j =>
        {
            for (int i = 0; i < W; i++)
            {
                int k = j * W + i;
                var p = new Vector2(PX(i), PZ(j));
                float yer = 0;
                for (int s = 0; s < DunyaUret.Yerler.Length; s++)
                {
                    float r = Yaricap(s), u = (DunyaUret.Yerler[s].p - p).magnitude;
                    if (u > r * 1.3f) continue;
                    bool koy = DunyaUret.Yerler[s].tur == YerTur.Koy;
                    float f = koy ? .72f * (1 - Yum(r * .30f, r * 1.02f, u)) + .16f * (Gurultu.Fbm(p.x, p.y, .16f, 3, 51) + .3f) * (1 - Yum(r * .8f, r * 1.2f, u)) : .30f + .66f * (1 - Yum(r * .74f, r * .98f, u)) - .3f * Yum(r * .95f, r * 1.12f, u);
                    yer = Mathf.Max(yer, f);
                }
                foreach (var q in DunyaUret.Kamplar) yer = Mathf.Max(yer, .78f * (1 - Yum(2.4f, 7.5f, (q.p - p).magnitude)));
                c[k] = new Color(Mathf.Clamp01(yolU[k] / 8), Mathf.Clamp01(nehU[k] / 16), Mathf.Clamp01((kiyiU[k] + 32) / 64), Mathf.Clamp01(yer));
            }
        });
        Yaz("Uzaklik", c, W, B);
        TarlaKur(d);
        Yaz("Tarla", tarla, W, B);
    }

    static void Yaz(string ad, Color32[] c, int w, int b) => File.WriteAllBytes(D + ad + ".png", ImageConversion.EncodeArrayToPNG(c, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)b));

    // ------------------------------------------------------------------ tarlalar
    static Color32[] tarla;
    /// <summary>r: tur/8 (1 bugday, 2 sebze, 3 surulmus, 4 bicilmis, 5 cayir), g: karik yonu, b: kenara uzaklik (0-2 birim).</summary>
    static readonly List<(Vector2 a, Vector2 b)> citler = new List<(Vector2, Vector2)>();
    static readonly List<(Vector2 p, int tur, float yon, float w, float d)> parseller = new List<(Vector2, int, float, float, float)>();

    static void TarlaKur(DunyaUret d)
    {
        tarla = new Color32[W * B];
        citler.Clear();
        parseller.Clear();
        var r = new System.Random(77);
        float R() => (float)r.NextDouble();
        for (int s = 0; s < DunyaUret.Yerler.Length; s++)
        {
            var y = DunyaUret.Yerler[s];
            if (y.tur == YerTur.Kale) continue;
            float yr = Yaricap(s), dis = yr + (y.tur == YerTur.Sehir ? (y.kultur == 0 ? 34 : 17) : y.uretim == "bugday" ? 34 : y.kultur == 0 ? 25 : y.kultur == 1 ? 12 : 11);
            float aci = R() * Mathf.PI;
            Vector2 ex = new Vector2(Mathf.Cos(aci), Mathf.Sin(aci)), ey = new Vector2(-ex.y, ex.x);
            for (float v = -dis; v < dis;)
            {
                float d2 = 4.2f + R() * 2.6f;
                for (float u = -dis + R() * 3; u < dis;)
                {
                    float w2 = 5.5f + R() * 5.5f;
                    var m = y.p + ex * (u + w2 / 2) + ey * (v + d2 / 2);
                    float uz = (m - y.p).magnitude, sinir = dis * (.80f + .30f * Gurultu.Fbm(m.x, m.y, .04f, 2, 71));
                    if (uz < sinir && R() < .92f && TarlaUygun(m, ex, ey, w2, d2, yr))
                    {
                        float z = R();
                        int tur = y.kultur == 1 ? (z < .35f ? 1 : z < .6f ? 4 : z < .8f ? 3 : 5) : y.kultur == 2 ? (z < .3f ? 3 : z < .55f ? 4 : z < .8f ? 5 : 2) : (z < .38f ? 1 : z < .58f ? 2 : z < .76f ? 3 : z < .88f ? 4 : 5);
                        float yon = R() < .75f ? aci : aci + Mathf.PI / 2;
                        parseller.Add((m, tur, yon, w2, d2));
                        ParselBoya(m, ex, ey, w2 / 2 - .22f, d2 / 2 - .22f, tur, Mathf.Repeat(yon, Mathf.PI));
                        if (R() < .55f) citler.Add((m - ex * w2 / 2 - ey * d2 / 2, m + ex * w2 / 2 - ey * d2 / 2));
                        if (R() < .40f) citler.Add((m - ex * w2 / 2 - ey * d2 / 2, m - ex * w2 / 2 + ey * d2 / 2));
                    }
                    u += w2;
                }
                v += d2;
            }
        }
        Debug.Log($"DUNYA {parseller.Count} parsel, {citler.Count} cit");
    }

    static bool TarlaUygun(Vector2 m, Vector2 ex, Vector2 ey, float w, float d, float yr)
    {
        float e0 = 1e9f, e1 = -1e9f;
        for (int a = -2; a <= 2; a++)
            for (int b = -2; b <= 2; b++)
            {
                var p = m + ex * (a * w / 4) + ey * (b * d / 4);
                if (Al(yolU, p.x, p.y) < 1.7f || Al(nehU, p.x, p.y) < 2.4f || Al(kiyiU, p.x, p.y) < 9) return false;
                if (p.x < 8 || p.y < 8 || p.x > 992 || p.y > 752) return false;
                if (DunyaUret.Orman(p.x, p.y) > .55f) return false;
                foreach (var s in DunyaUret.Yerler) if ((s.p - p).magnitude < (s.tur == YerTur.Koy ? 9.2f : s.tur == YerTur.Sehir ? 15.5f : 11)) return false;
                float h = Al(yuk, p.x, p.y);
                e0 = Mathf.Min(e0, h);
                e1 = Mathf.Max(e1, h);
            }
        return e1 - e0 < 3.6f;
    }

    static void ParselBoya(Vector2 m, Vector2 ex, Vector2 ey, float w, float d, int tur, float yon)
    {
        float r = Mathf.Sqrt(w * w + d * d) + 2;
        int i0 = (int)((m.x - r - DunyaVeri.X0) / ADIM), i1 = (int)((m.x + r - DunyaVeri.X0) / ADIM), j0 = (int)((m.y - r - DunyaVeri.Z0) / ADIM), j1 = (int)((m.y + r - DunyaVeri.Z0) / ADIM);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                var p = new Vector2(PX(i), PZ(j)) - m;
                float u = Mathf.Min(w - Mathf.Abs(Vector2.Dot(p, ex)), d - Mathf.Abs(Vector2.Dot(p, ey)));
                if (u < -.8f) continue;
                int k = j * W + i;
                byte b = (byte)(Mathf.Clamp01(u / 2) * 255);
                if (tarla[k].r > 0 && tarla[k].b >= b) continue;
                tarla[k] = new Color32((byte)Mathf.RoundToInt(tur / 8f * 255), (byte)Mathf.RoundToInt(yon / Mathf.PI * 255), b, 255);
            }
    }

    static int TarlaTur(float x, float z)
    {
        int i = (int)((x - DunyaVeri.X0) / ADIM), j = (int)((z - DunyaVeri.Z0) / ADIM);
        if (i < 0 || j < 0 || i >= W || j >= B) return 0;
        var c = tarla[j * W + i];
        return c.b < 30 ? 0 : Mathf.RoundToInt(c.r / 255f * 8);
    }
}
