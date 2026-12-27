using System;
using System.Collections.Generic;
using UnityEngine;

public enum Arazi : byte { Deniz, Nehir, Dag, Ova, Bozkir, Orman, Kar, KarOrman, Tepe, Kiyi }

/// <summary>
/// Sefer dunyasinin tek kaynagi: yukseklik, iklim, nehir, yol, kopru ve yol bulma izgarasi. Elle tasarlanmis cografya + tohumsuz gurultu:
/// her acilista ayni harita cikar. Harita sahnesi (Editor/DunyaKur) ve simulasyon ayni fonksiyonlari kullanir.
/// Dunya: x 0-1000 (bati-dogu), y (Vector2.y = Unity z) 0-760 (guney-kuzey). Deniz seviyesi 0.
/// </summary>
public class DunyaUret
{
    public const float En = 1000, Boy = 760, H = 4; public const int GX = 250, GY = 190; static DunyaUret i; public static DunyaUret I => i ??= new DunyaUret();
    public readonly byte[] tur = new byte[GX * GY]; public readonly bool[] yol = new bool[GX * GY], kopru = new bool[GX * GY]; public readonly float[] nehirD = new float[GX * GY];
    public readonly List<List<Vector2>> nehirler = new List<List<Vector2>>(), yollar = new List<List<Vector2>>(); public readonly List<(Vector2 p, float yon)> kopruler = new List<(Vector2, float)>();
    // ---------------------------------------------------------------------------------- yerlesimler (id = sira)
    public class YerT { public string ad; public YerTur tur; public int devlet, kultur, bagli; public Vector2 p; public string uretim; public string bilgi; }
    public static readonly YerT[] Yerler = {
        Y("Aldenhal", YerTur.Sehir, 0, 205, 222, -1, "kumas", "Aldermark'ın başkenti. Liman, dokuma tezgâhları ve beyaz kuleler."),
        Y("Boranbalık", YerTur.Sehir, 1, 822, 262, -1, "at", "Bozkırın tek taş şehri. Yılkı pazarı günlerce sürer."),
        Y("Skarnheim", YerTur.Sehir, 2, 288, 676, -1, "balik", "Fiyordun dibinde, kütük damlı kuzey limanı."),
        Y("Demirkapı", YerTur.Kale, 0, 404, 432, -1, "", "Kuzey geçidini tutan eski kapı kalesi."),
        Y("Grauwacht", YerTur.Kale, 0, 352, 172, -1, "", "Güney yolunun gri bekçisi."),
        Y("Kurtkaya", YerTur.Kale, 1, 652, 232, -1, "", "Irmak geçidini gözleyen kaya kalesi."),
        Y("Akkuyu", YerTur.Kale, 1, 752, 424, -1, "", "Kuzey bozkırının kuyubaşı kalesi."),
        Y("Hrafnborg", YerTur.Kale, 2, 452, 584, -1, "", "Kuzgunların yuva yaptığı geçit kalesi."),
        Y("Isvard", YerTur.Kale, 2, 716, 588, -1, "", "Buzulun eteğinde, rüzgârın dinmediği kale."),
        Y("Kargayuva", YerTur.Kale, 4, 458, 322, -1, "", "Sahipsiz kalınca haydut beyi Kara Rüstem'in çöktüğü yıkık kale."),
        Y("Rosenbach", YerTur.Koy, 0, 262, 270, 0, "bugday", "Dere boyunda değirmenci köyü."),
        Y("Ulmendorf", YerTur.Koy, 0, 158, 352, 0, "odun", "Karaağaçların altında oduncu köyü."),
        Y("Weizenfeld", YerTur.Koy, 0, 316, 236, 4, "bugday", "Göz alabildiğine buğday."),
        Y("Althafen", YerTur.Koy, 0, 214, 134, 4, "tuz", "Tuzlaları ve eski iskelesiyle balıkçı köyü."),
        Y("Yılkıova", YerTur.Koy, 1, 742, 176, 5, "at", "At sürülerinin kışladığı düzlük."),
        Y("Tuğtepe", YerTur.Koy, 1, 890, 352, 1, "deri", "Tepesinde dokuz tuğ dikili."),
        Y("Sarıyayla", YerTur.Koy, 1, 890, 158, 1, "yun", "Koyun sürüleri ve keçe ustaları."),
        Y("Kımızlı", YerTur.Koy, 1, 716, 330, 6, "deri", "Yolcuya kımız ikram etmeden bırakmazlar."),
        Y("Fiskvik", YerTur.Koy, 2, 172, 588, 2, "balik", "Kurutulmuş morina kokan kıyı köyü."),
        Y("Elgdal", YerTur.Koy, 2, 378, 648, 7, "kurk", "Geyik vadisinin avcıları."),
        Y("Tindby", YerTur.Koy, 2, 572, 642, 7, "demir", "Maden ocaklarının köyü."),
        Y("Ulfgard", YerTur.Koy, 2, 842, 652, 8, "kurk", "Kurt postu tüccarlarının son durağı.") };
    static YerT Y(string ad, YerTur t, int dv, float x, float y, int bg, string ur, string bl) => new YerT { ad = ad, tur = t, devlet = dv, kultur = dv == 4 ? 0 : dv, p = new Vector2(x, y), bagli = bg, uretim = ur, bilgi = bl };
    public static readonly (string ad, Vector2 p)[] Kamplar = { ("Karaçalı Kampı", new Vector2(566, 246)), ("Sisli Koru Kampı", new Vector2(118, 428)), ("Çığ Dibi Kampı", new Vector2(612, 566)), ("Kızılkum Kampı", new Vector2(930, 456)), ("Batık İskele Kampı", new Vector2(520, 124)) };
    public static readonly Vector2 Baslangic = new Vector2(246, 252);
    static readonly (int a, int b)[] Baglar = { (0, 10), (10, 12), (12, 4), (0, 11), (0, 13), (13, 4), (4, 5), (5, 14), (14, 1), (10, 9), (9, 3), (3, 7), (7, 19), (19, 2), (2, 18), (7, 20), (20, 8), (8, 21), (8, 6), (6, 17), (17, 5), (6, 15), (15, 1), (1, 16), (16, 14) };
    // ---------------------------------------------------------------------------------- dag sirtlari: nokta zinciri, genislik, yukseklik
    static readonly (Vector2[] n, float g, float h)[] Sirtlar = {
        (new[] { V(84, 470), V(150, 512), V(214, 528), V(268, 500), V(326, 524), V(372, 506) }, 38, 52), (new[] { V(268, 500), V(258, 452), V(236, 420) }, 20, 28), (new[] { V(476, 524), V(524, 482), V(590, 512), V(652, 496) }, 36, 56),
        (new[] { V(790, 500), V(846, 540), V(918, 498), V(1010, 524) }, 38, 48), (new[] { V(918, 498), V(950, 440) }, 20, 26), (new[] { V(512, 430), V(530, 372), V(504, 316), V(512, 268) }, 25, 38), (new[] { V(806, 396), V(836, 372) }, 17, 22),
        (new[] { V(-10, 770), V(180, 752), V(330, 778), V(520, 746), V(690, 770), V(850, 744), V(1010, 772) }, 42, 58), (new[] { V(1012, 60), V(990, 150), V(1006, 250), V(984, 330), V(1008, 420), V(1012, 620) }, 32, 34), (new[] { V(648, 682), V(706, 706), V(770, 690) }, 23, 34), (new[] { V(410, 690), V(440, 724) }, 18, 26) };
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static float Seg(Vector2 p, Vector2 a, Vector2 b, out float t) { var d = b - a; t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); return (p - (a + d * t)).magnitude; }
    static float Zincir(Vector2 p, IList<Vector2> l) { float e = 1e9f; for (int k = 1; k < l.Count; k++) e = Mathf.Min(e, Seg(p, l[k - 1], l[k], out _)); return e; }
    public static float Yum(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    /// <summary>Kiyiya isaretli yaklasik uzaklik: arti = kara.</summary>
    public static float Kara(float x, float y)
    {
        float n = Gurultu.Fbm(x, y, .011f, 4, 3) * 30, bati = x - 78 - 26 * Mathf.Sin(y * .012f + 1) - n, guney = y - 62 - 18 * Mathf.Sin(x * .013f) - n; float d = Mathf.Min(bati, guney);
        d = Mathf.Min(d, (new Vector2((x - 432) * .9f, y - 40)).magnitude - 62 - n * .6f);                                  // guney korfezi
        d = Mathf.Min(d, Mathf.Max(Seg(new Vector2(x, y), V(60, 636), V(252, 652), out float t) - Mathf.Lerp(34, 9, t) - n * .25f, -30));   // Skarnheim fiyordu
        return d;
    }
    float NehirUz(Vector2 p, out float gen) { float e = 1e9f; gen = 3; foreach (var r in nehirler) for (int k = 1; k < r.Count; k++) { float d = Seg(p, r[k - 1], r[k], out float t); if (d < e) { e = d; gen = Mathf.Lerp(1.8f, 5.2f, (k + t) / r.Count); } } return e; }
    float DagHam(Vector2 p) { float m = 0; foreach (var (n, g, h) in Sirtlar) { float d = Zincir(p, n) + Gurultu.Fbm(p.x, p.y, .02f, 3, 8) * 13; float k = Mathf.Clamp01(1 - d / (g * 1.35f)); m = Mathf.Max(m, h * k * k * (3 - 2 * k)); } return m; }
    /// <summary>Arazi yuksekligi (metre yerine harita birimi). Deniz tabani negatiftir.</summary>
    public float Yukseklik(float x, float y)
    {
        var p = new Vector2(x, y); float k = Kara(x, y); if (k < 0) return Mathf.Max(-9, k * .28f); float kiyi = Yum(0, 26, k), dag = DagHam(p); float h = .55f + kiyi * (2.1f + Gurultu.Fbm(x, y, .012f, 4, 1) * 2.4f + Mathf.Max(0, Gurultu.Fbm(x, y, .026f, 3, 5)) * 5.5f);
        h += dag * (.52f + .62f * Gurultu.Sirt(x, y, .022f, 4, 2)) * Yum(0, 40, k); h += Kuzey(x, y) * 1.4f; foreach (var s in Yerler) { float d = (s.p - p).magnitude, r = s.tur == YerTur.Sehir ? 26 : s.tur == YerTur.Kale ? 17 : 15; if (d < r * 1.9f) h = Mathf.Lerp(h, YerYuk(s), 1 - Yum(r * .8f, r * 1.9f, d)); } foreach (var c in Kamplar) { float d = (c.p - p).magnitude; if (d < 18) h = Mathf.Lerp(h, 3.2f, 1 - Yum(7, 18, d)); }
        if (nehirler.Count > 0) { float nd = NehirUz(p, out float g); float yat = Mathf.Min(h, NehirSu(p) - 1.1f); h = Mathf.Lerp(yat, h, Yum(g * .75f, g + 7 + dag * .25f, nd)); }
        return Mathf.Max(h, .35f - (nehirler.Count > 0 ? 3 : 0));
    }
    static float YerYuk(YerT s) => s.tur == YerTur.Kale ? 7.5f : s.tur == YerTur.Sehir ? 3.6f : 3.0f;
    /// <summary>Nehir su yuzeyi: kaynaktan denize yumusak inis.</summary>
    public float NehirSu(Vector2 p) { float e = 1e9f, o = 0; foreach (var r in nehirler) for (int k = 1; k < r.Count; k++) { float d = Seg(p, r[k - 1], r[k], out float t); if (d < e) { e = d; o = (k - 1 + t) / (r.Count - 1); } } return Mathf.Lerp(6.5f, .12f, Mathf.Pow(Mathf.Clamp01(o * 1.12f), .7f)); }
    public static float Kuzey(float x, float y) => Yum(500, 552, y + Gurultu.Fbm(x, y, .015f, 3, 11) * 22);           // 0 iliman, 1 karli kuzey
    public static float Bozkirlik(float x, float y) => Yum(545, 640, x + Gurultu.Fbm(x, y, .012f, 3, 12) * 46) * (1 - Kuzey(x, y));   // 0 yesil, 1 kuru bozkir
    public static float Orman(float x, float y)
    {
        float n = Gurultu.Fbm(x, y, .021f, 4, 21); float baz = Mathf.Lerp(.06f, -.22f, Bozkirlik(x, y)) + Kuzey(x, y) * .10f; var p = new Vector2(x, y); baz += .55f * (1 - Yum(26, 74, (p - V(562, 262)).magnitude)) + .50f * (1 - Yum(24, 66, (p - V(120, 424)).magnitude)) + .34f * (1 - Yum(20, 60, (p - V(420, 372)).magnitude)) + .4f * (1 - Yum(18, 50, (p - V(612, 580)).magnitude));
        float o = Yum(.0f, .22f, n + baz - .10f); foreach (var s in Yerler) o *= Yum(s.tur == YerTur.Sehir ? 26 : 15, s.tur == YerTur.Sehir ? 42 : 27, (s.p - p).magnitude); return o;
    }
    // ---------------------------------------------------------------------------------- kurulum
    static List<Vector2> Yumusat(Vector2[] n, float sal, int toh) { var l = new List<Vector2>(); for (int k = 0; k < n.Length - 1; k++) { var a = n[Mathf.Max(0, k - 1)]; var b = n[k]; var c = n[k + 1]; var d = n[Mathf.Min(n.Length - 1, k + 2)]; int s = Mathf.Max(3, Mathf.RoundToInt((c - b).magnitude / 7)); for (int j = 0; j < s; j++) { float t = j / (float)s, t2 = t * t, t3 = t2 * t; var q = .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3); var yn = new Vector2(-(c - b).y, (c - b).x).normalized; l.Add(q + yn * Gurultu.Fbm(q.x, q.y, .03f, 2, toh) * sal); } } l.Add(n[n.Length - 1]); return l; }
    DunyaUret()
    {
        nehirler.Add(Yumusat(new[] { V(322, 500), V(318, 446), V(346, 392), V(330, 330), V(290, 306), V(232, 300), V(176, 288), V(120, 276), V(62, 268) }, 9, 41)); nehirler.Add(Yumusat(new[] { V(618, 498), V(610, 440), V(588, 384), V(600, 318), V(606, 262), V(596, 200), V(626, 136), V(640, 84), V(636, 22) }, 10, 42)); nehirler.Add(Yumusat(new[] { V(520, 530), V(506, 566), V(516, 604), V(478, 640), V(420, 620), V(352, 610), V(306, 634), V(258, 652) }, 7, 43));
        for (int y = 0; y < GY; y++) for (int x = 0; x < GX; x++) { var p = Merkez(x, y); int a = y * GX + x; nehirD[a] = NehirUz(p, out float g); float h = Yukseklik(p.x, p.y), k = Kara(p.x, p.y), dg = DagHam(p) * (.52f + .62f * Gurultu.Sirt(p.x, p.y, .022f, 4, 2)); Arazi t; if (k < 1.5f) t = Arazi.Deniz; else if (nehirD[a] < g * .8f + 1.6f) t = Arazi.Nehir; else if (dg > 13.5f) t = Arazi.Dag; else { bool kz = Kuzey(p.x, p.y) > .5f; float o = Orman(p.x, p.y); if (o > .5f) t = kz ? Arazi.KarOrman : Arazi.Orman; else if (dg > 5.5f) t = Arazi.Tepe; else if (kz) t = Arazi.Kar; else if (k < 9) t = Arazi.Kiyi; else t = Bozkirlik(p.x, p.y) > .5f ? Arazi.Bozkir : Arazi.Ova; } if (x < 2 || y < 2 || x > GX - 3 || y > GY - 3) t = t == Arazi.Deniz ? t : Arazi.Dag; tur[a] = (byte)t; }
        foreach (var s in Yerler) Ac(s.p, s.tur == YerTur.Sehir ? 14 : 9); foreach (var c in Kamplar) Ac(c.p, 7); foreach (var (a, b) in Baglar) YolKur(Yerler[a].p, Yerler[b].p); foreach (var c in Kamplar) { /* kamplara yol yok, patika haritada cizilir */ }
        UlasilirKur();
    }
    /// <summary>Ana karadan yuruyerek ulasilabilen hucreler. Daglarin arasinda kalan cepler gecilmez sayilir (ordu orada hapis kalmasin).</summary>
    bool[] ulasilir;
    void UlasilirKur()
    {
        var g = new bool[GX * GY];
        var sira = new Queue<int>();
        int s = Hucre(Baslangic);
        g[s] = true;
        sira.Enqueue(s);
        while (sira.Count > 0)
        {
            int k = sira.Dequeue(), x = k % GX, y = k / GX;
            for (int q = 0; q < 4; q++)
            {
                int u = x + dx[q], v = y + dy[q];
                if (u < 1 || v < 1 || u >= GX - 1 || v >= GY - 1) continue;              // kenar hucreleri kapali
                int m = v * GX + u;
                if (g[m] || HizK(m) <= 0) continue;
                g[m] = true;
                sira.Enqueue(m);
            }
        }
        ulasilir = g;
    }
    void Ac(Vector2 p, float r) { for (int y = 0; y < GY; y++) for (int x = 0; x < GX; x++) if ((Merkez(x, y) - p).magnitude < r) { int a = y * GX + x; var t = (Arazi)tur[a]; if (t == Arazi.Dag || t == Arazi.Orman || t == Arazi.KarOrman || t == Arazi.Deniz || t == Arazi.Nehir) tur[a] = (byte)(Kuzey(p.x, p.y) > .5f ? Arazi.Kar : Bozkirlik(p.x, p.y) > .5f ? Arazi.Bozkir : Arazi.Ova); } }
    void YolKur(Vector2 a, Vector2 b)
    {
        var l = Ara(a, b, k => { var t = (Arazi)tur[k]; if (yol[k]) return .55f; switch (t) { case Arazi.Deniz: return -1; case Arazi.Nehir: return 9; case Arazi.Dag: return 16; case Arazi.Orman: case Arazi.KarOrman: return 1.7f; case Arazi.Tepe: return 2.4f; default: return 1; } }, 0); if (l == null) throw new Exception("yol kurulamadi " + a + " " + b); void Isle(int k) { yol[k] = true; if ((Arazi)tur[k] == Arazi.Nehir) kopru[k] = true; } for (int q = 0; q < l.Count; q++) { int k = Hucre(l[q]); Isle(k); if (q == 0) continue; int o = Hucre(l[q - 1]); int x0 = o % GX, y0 = o / GX, x1 = k % GX, y1 = k / GX; if (x0 != x1 && y0 != y1) { int c1 = y0 * GX + x1, c2 = y1 * GX + x0; if (HizK(c1) <= 0) Isle(c1); if (HizK(c2) <= 0) Isle(c2); } }
        var pts = Sadelestir(l); pts[0] = a; pts[pts.Count - 1] = b; yollar.Add(pts); for (int k = 0; k < l.Count; k++) if (kopru[Hucre(l[k])]) { int s = k; while (k + 1 < l.Count && kopru[Hucre(l[k + 1])]) k++; var o = (l[s] + l[k]) * .5f; var yn = l[Mathf.Min(l.Count - 1, k + 2)] - l[Mathf.Max(0, s - 2)]; bool var_ = false; foreach (var q in kopruler) if ((q.p - o).magnitude < 9) var_ = true; if (!var_) kopruler.Add((o, Mathf.Atan2(yn.x, yn.y) * Mathf.Rad2Deg)); }
    }
    static List<Vector2> Sadelestir(List<Vector2> l) { var r = new List<Vector2>(l); for (int t = 0; t < 4; t++) for (int k = 1; k < r.Count - 1; k++) r[k] = r[k] * .5f + (r[k - 1] + r[k + 1]) * .25f; return r; }
    // ---------------------------------------------------------------------------------- sorgular
    public static Vector2 Merkez(int x, int y) => new Vector2((x + .5f) * H, (y + .5f) * H); public static int Hucre(Vector2 p) => Mathf.Clamp((int)(p.y / H), 0, GY - 1) * GX + Mathf.Clamp((int)(p.x / H), 0, GX - 1);
    public Arazi Tur(Vector2 p) => (Arazi)tur[Hucre(p)]; public bool YolMu(Vector2 p) => yol[Hucre(p)]; public bool Gecilir(Vector2 p) => p.x > 0 && p.y > 0 && p.x < En && p.y < Boy && HizK(Hucre(p)) > 0;
    /// <summary>Arazi hiz carpani; 0 = gecilmez.</summary>
    public float HizK(int k) { if (ulasilir != null && !ulasilir[k]) return 0; if (kopru[k]) return 1.05f; if (yol[k]) return 1.30f; switch ((Arazi)tur[k]) { case Arazi.Deniz: case Arazi.Nehir: case Arazi.Dag: return 0; case Arazi.Orman: return .66f; case Arazi.KarOrman: return .56f; case Arazi.Kar: return .78f; case Arazi.Tepe: return .72f; case Arazi.Bozkir: return 1.04f; case Arazi.Kiyi: return .92f; default: return 1; } }
    public float HizK(Vector2 p) => HizK(Hucre(p));
    /// <summary>Hiza gore en kisa sureli yol. Ulasilamazsa en yakin noktaya gider. Bos donmez (en az hedef).</summary>
    public List<Vector2> YolBul(Vector2 a, Vector2 b)
    {
        if (!Gecilir(b)) b = YakinGecilir(b);
        if (Duz(a, b)) return new List<Vector2> { a, b };
        var l = AraHizli(a, b);
        if (l == null) return new List<Vector2> { a };
        l[0] = a;
        l[l.Count - 1] = b;
        return Cek(l);
    }
    public Vector2 YakinGecilir(Vector2 p) { p.x = Mathf.Clamp(p.x, H, En - H); p.y = Mathf.Clamp(p.y, H, Boy - H); int x = (int)(p.x / H), y = (int)(p.y / H); for (int r = 0; r < 60; r++) { float e = 1e9f; Vector2 s = p; for (int j = -r; j <= r; j++) for (int q = -r; q <= r; q++) { if (Mathf.Max(Mathf.Abs(j), Mathf.Abs(q)) != r) continue; int u = x + q, v = y + j; if (u < 0 || v < 0 || u >= GX || v >= GY || HizK(v * GX + u) <= 0) continue; float d = (Merkez(u, v) - p).sqrMagnitude; if (d < e) { e = d; s = Merkez(u, v); } } if (e < 1e8f) return s; } return p; }
    /// <summary>Duz cizgi boyunca ayni hizda ve engelsiz mi (yol kisaltma icin).</summary>
    bool Duz(Vector2 a, Vector2 b) { float m = (b - a).magnitude; if (m < 1) return true; float ilk = HizK(Hucre(a)); int n = Mathf.CeilToInt(m / 1.6f); for (int k = 0; k <= n; k++) { float h = HizK(Hucre(Vector2.Lerp(a, b, k / (float)n))); if (h <= 0 || Mathf.Abs(h - ilk) > .13f) return false; } return true; }
    List<Vector2> Cek(List<Vector2> l) { var r = new List<Vector2> { l[0] }; int k = 0; while (k < l.Count - 1) { int j = Mathf.Min(l.Count - 1, k + 14); while (j > k + 1 && !Duz(l[k], l[j])) j--; r.Add(l[j]); k = j; } return r; }
    // A*: tek yuva (paylasilan diziler); simulasyon tek is parcaciginda calisir
    readonly float[] g_ = new float[GX * GY]; readonly int[] once = new int[GX * GY], damga = new int[GX * GY]; int dm; readonly List<(float f, int k)> yg = new List<(float, int)>(4096);
    void It(float f, int k) { yg.Add((f, k)); int c = yg.Count - 1; while (c > 0) { int p = (c - 1) >> 1; if (yg[p].f <= yg[c].f) break; (yg[p], yg[c]) = (yg[c], yg[p]); c = p; } }
    int Al() { int r = yg[0].k; int n = yg.Count - 1; yg[0] = yg[n]; yg.RemoveAt(n); int c = 0; while (true) { int s = c * 2 + 1; if (s >= n) break; if (s + 1 < n && yg[s + 1].f < yg[s].f) s++; if (yg[c].f <= yg[s].f) break; (yg[c], yg[s]) = (yg[s], yg[c]); c = s; } return r; }
    // hizli A*: maliyet onceden hesaplanir (1/hiz), temsilci ve demet yok; harita simulasyonu bunu kullanir
    float[] mal_; int[] adim_; readonly float[] yf = new float[GX * GY * 2]; readonly int[] yk = new int[GX * GY * 2];
    const float SEZGI = .80f;                                                          // yol hizina (1/1.3) yakin: hafifce ustunde, cok daha az hucre acilir
    List<Vector2> AraHizli(Vector2 a, Vector2 b)
    {
        if (mal_ == null)
        {
            mal_ = new float[GX * GY];
            for (int i = 0; i < mal_.Length; i++) { float v = HizK(i); mal_[i] = v <= 0 ? -1 : 1 / v; }
            for (int x = 0; x < GX; x++) mal_[x] = mal_[(GY - 1) * GX + x] = -1;         // kenar kapali: komsu denetimi gerekmez
            for (int y = 0; y < GY; y++) mal_[y * GX] = mal_[y * GX + GX - 1] = -1;
            adim_ = new[] { 1, -1, GX, -GX, GX + 1, -GX + 1, GX - 1, -GX - 1 };
        }
        int s = Hucre(a), h = Hucre(b), hx = h % GX, hy = h / GX, n = 0;
        dm++;
        g_[s] = 0;
        once[s] = -1;
        damga[s] = dm;
        yf[0] = 0;
        yk[0] = s;
        n = 1;
        while (n > 0)
        {
            int k = yk[0];
            float f0 = yf[0];
            n--;
            if (n > 0)                                                                   // son elemani koke koy, asagi indir
            {
                float vf = yf[n];
                int vk = yk[n], c = 0;
                while (true)
                {
                    int q = c * 2 + 1;
                    if (q >= n) break;
                    if (q + 1 < n && yf[q + 1] < yf[q]) q++;
                    if (vf <= yf[q]) break;
                    yf[c] = yf[q];
                    yk[c] = yk[q];
                    c = q;
                }
                yf[c] = vf;
                yk[c] = vk;
            }
            if (k == h)
            {
                var l = new List<Vector2>();
                while (k >= 0) { l.Add(Merkez(k % GX, k / GX)); k = once[k]; }
                l.Reverse();
                if (l.Count == 1) l.Add(b);
                return l;
            }
            int kx = k % GX, ky = k / GX;
            float ex = Mathf.Abs(kx - hx), ey = Mathf.Abs(ky - hy), gk = g_[k];
            if (k != s && f0 > gk + (ex > ey ? ex + .414f * ey : ey + .414f * ex) * SEZGI + .001f) continue;
            for (int q = 0; q < 8; q++)
            {
                int m = k + adim_[q];
                if (m < 0 || m >= mal_.Length) continue;
                float c = mal_[m];
                if (c < 0) continue;
                if (q > 3)
                {
                    if (mal_[k + (q == 4 || q == 5 ? 1 : -1)] < 0 || mal_[k + (q == 4 || q == 6 ? GX : -GX)] < 0) continue;
                    c *= 1.414f;
                }
                float yg2 = gk + c;
                if (damga[m] == dm && yg2 >= g_[m] - 1e-4f) continue;
                damga[m] = dm;
                g_[m] = yg2;
                once[m] = k;
                float mx = Mathf.Abs(m % GX - hx), my = Mathf.Abs(m / GX - hy), f = yg2 + (mx > my ? mx + .414f * my : my + .414f * mx) * SEZGI;
                if (n >= yf.Length) return null;
                int c2 = n++;
                while (c2 > 0)
                {
                    int p = (c2 - 1) >> 1;
                    if (yf[p] <= f) break;
                    yf[c2] = yf[p];
                    yk[c2] = yk[p];
                    c2 = p;
                }
                yf[c2] = f;
                yk[c2] = m;
            }
        }
        return null;
    }
    static readonly int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, dy = { 0, 0, 1, -1, 1, -1, 1, -1 };
    List<Vector2> Ara(Vector2 a, Vector2 b, Func<int, float> mal, float hk)
    {
        int s = Hucre(a), h = Hucre(b); if (hk == 0) hk = .5f; dm++; yg.Clear(); int hx = h % GX, hy = h / GX; float S(int k) { float x = Mathf.Abs(k % GX - hx), y = Mathf.Abs(k / GX - hy); return (Mathf.Max(x, y) + .414f * Mathf.Min(x, y)) * hk; } g_[s] = 0; once[s] = -1; damga[s] = dm; It(S(s), s); int say = 0;
        while (yg.Count > 0) { float f0 = yg[0].f; int k = Al(); if (k == h) { var l = new List<Vector2>(); while (k >= 0) { l.Add(Merkez(k % GX, k / GX)); k = once[k]; } l.Reverse(); if (l.Count == 1) l.Add(b); return l; } if (f0 > g_[k] + S(k) + .001f) continue; if (++say > GX * GY) break; int x = k % GX, y = k / GX; for (int q = 0; q < 8; q++) { int u = x + dx[q], v = y + dy[q]; if (u < 0 || v < 0 || u >= GX || v >= GY) continue; int n = v * GX + u; float m = mal(n); if (m < 0) continue; if (q > 3 && (mal(y * GX + u) < 0 || mal(v * GX + x) < 0)) continue; float gg = g_[k] + m * (q > 3 ? 1.414f : 1); if (damga[n] != dm || gg < g_[n] - 1e-4f) { damga[n] = dm; g_[n] = gg; once[n] = k; It(gg + S(n), n); } } } return null;
    }
}
