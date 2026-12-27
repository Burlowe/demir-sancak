using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Zemin = HaritaBilgi.Zemin;

/// <summary>
/// Uc kale: Kale (Aldermark, gri tas), KaleBozkir (Boran, kumtasi ve cini), KaleKuzey (Skarnvik, koyu tas ve ahsap).
/// Yerlesim ve HaritaBilgi noktalari ucunde de aynidir (kusatma mantigi V1 olculerine bagli); gorunus ve cevre degisir.
/// </summary>
public static partial class SahneKur
{
    /// <summary>Kaleler arasindaki gorunus farklari.</summary>
    class KaleTarz
    {
        public string sahne, ad, ek, ses;
        public Zemin avlu = Zemin.Arnavut, cevre = Zemin.Toprak;
        public Color toz;
        public OrtamAyar ortam;
        public Action<Harita> arazi;
        public Action cevreBitki;
        public Action<float, float, float, float, Agirlik> disBoya;
    }

    public static void Kale() => KaleKur(new KaleTarz
    {
        sahne = "Kale", ad = "Demirkapı Kalesi", ek = "", ses = "ortam_kale", toz = new Color(.58f, .50f, .38f, .5f),
        ortam = new OrtamAyar { saat = 16.8f, yon = 168, sis = .0016f, yerSisi = .0010f, bulut = .50f, renk = new Vector3(6, 1, 7) },
        arazi = h => { h.uzakOrman = .9f; h.dag = 330; },
        disBoya = (x, z, y, eg, w) =>
        {
            float kr = Y(-.1f, .45f, Fbm(x, z, .02f, 4, 21)) * .6f;
            w[Zemin.Cimen] = 1 - kr;
            w[Zemin.KuruOt] = kr;
        },
        cevreBitki = () =>
        {
            Bitki("mese0", 2400, 4.2f, (x, z) => KaleDisi(x, z) * Kume(x, z, 4, .018f, .08f, .4f), .85f, 1.3f, 3, .34f);
            Bitki("kayin0", 1300, 4, (x, z) => KaleDisi(x, z) * .7f * Kume(x, z, 5, .018f, .08f, .4f), .85f, 1.2f, 2.8f, .30f);
            Bitki("ladin0", 3200, 3, (x, z) => KaleDisi(x, z) * (.5f * Kume(x, z, 6, .018f) + .5f * Y(140, 200, Kose(x, z))), .85f, 1.35f, 1.9f, .24f);
            Bitki("ladin1", 1500, 3.2f, (x, z) => KaleDisi(x, z) * .6f * Y(130, 200, Kose(x, z)), .8f, 1.2f, 2, .24f);
            Bitki("cali0", 7500, .8f, (x, z) => Avluda(x, z) ? 0 : .22f * Kume(x, z, 11, .018f) + .012f, .6f, 1.3f, .5f);
            Cayir((x, z) => Avluda(x, z) || Mathf.Abs(x) < 50 && z > -44 && z < 0 ? 0 : 1, .8f);
            Kaya(34, (x, z) => Mathf.Abs(x) < 50 && z > -100 && z < 75 ? 0 : .25f, .35f, 1.5f, 6);
            YerDokusu((x, z) => Avluda(x, z) ? .4f : 1, .7f, .2f);
        },
    });

    public static void KaleBozkir() => KaleKur(new KaleTarz
    {
        sahne = "KaleBozkir", ad = "Altınkurt Kalesi", ek = "_b", ses = "ortam_bozkir", avlu = Zemin.Arnavut, cevre = Zemin.Bozkir, toz = new Color(.70f, .58f, .42f, .62f),
        ortam = new OrtamAyar { iklim = OrtamAyar.Iklim.Bozkir, saat = 17.2f, yon = 166, sis = .00125f, bulut = .32f, renk = new Vector3(3, -3, 6) },
        arazi = h =>
        {
            h.uzakOrman = .08f;
            h.uzakSayi = 200;
            h.uzakAgac = new[] { "mese1" };
            h.dag = 230;
            h.karCizgi = 520;
            h.tepelik = 26;
            h.kayaTon = Rs(1.08f, .95f, .80f);
            h.toprakTon = Rs(1.02f, 1.02f, .98f);
            h.ormanTon = Rs(.36f, .33f, .20f);
            h.yesil1 = Rs(.480f, .475f, .280f);
            h.yesil2 = Rs(.565f, .530f, .330f);
            h.kuru = Rs(.640f, .585f, .400f);
            h.kuruluk = (x, z) => .3f + .45f * Y(-.1f, .5f, Fbm(x, z, .016f, 4, 23));
        },
        disBoya = (x, z, y, eg, w) =>
        {
            float b = Y(-.2f, .35f, Fbm(x, z, .022f, 4, 21));
            w[Zemin.KuruOt] = 1 - b * .75f;
            w[Zemin.Bozkir] = b * .75f;
            w.Boya(Zemin.Cakil, Y(.34f, .58f, Fbm(x, z, .045f, 3, 37)) * .55f);
        },
        cevreBitki = () =>
        {
            H.otYogun = .7f;
            Bitki("mese1", 500, 7, (x, z) => KaleDisi(x, z) * (.06f + .3f * Kume(x, z, 4)), .7f, 1.0f, 4, .32f);
            Bitki("kuru0", 260, 5, (x, z) => KaleDisi(x, z) * .10f, .7f, 1.0f, 2, .20f);
            Bitki("kizil0", 20000, .5f, (x, z) => Avluda(x, z) ? 0 : .04f + .28f * Kume(x, z, 11, .02f), .6f, 1.3f, .4f);
            Bitki("diken0", 6000, .6f, (x, z) => Avluda(x, z) ? 0 : .10f, .5f, 1.1f, .4f);
            Bitki("sorguc", 90000, 0, (x, z) => Avluda(x, z) || Mathf.Abs(x) < 9 && z < 0 ? 0 : .05f + .4f * Kume(x, z, 83, .018f, -.05f, .35f), .7f, 1.3f);
            KayaObek(-70, -52, 2.6f, 71);
            KayaObek(76, -44, 2.8f, 72);
            KayaObek(-94, 20, 2.4f, 73);
            Ucurum("ucurum1", 104, 34, 250, 1.4f);
            Ucurum("ucurum0", 98, 46, 270, 1.2f);
            foreach (var (x, z, y) in new[] { (-60f, -70f, 20f), (58f, -78f, 300f), (-78f, -8f, 90f) }) Ek("balbal0", x, z, y, 1.1f, Carp.Kutu, -.1f);
            Kaya(60, (x, z) => Mathf.Abs(x) < 50 && z > -100 && z < 75 ? 0 : .3f, .3f, 1.6f, 6);
            YerDokusu((x, z) => Avluda(x, z) ? .4f : 1, 1.2f, 0);
        },
    });

    public static void KaleKuzey() => KaleKur(new KaleTarz
    {
        sahne = "KaleKuzey", ad = "Kuzgunburnu Kalesi", ek = "_k", ses = "ortam_kar", avlu = Zemin.Arnavut, cevre = Zemin.Toprak, toz = new Color(.92f, .95f, 1, .6f),
        ortam = new OrtamAyar { iklim = OrtamAyar.Iklim.Kar, saat = 16.9f, yon = 158, kar = .80f, sis = .0023f, yerSisi = .0014f, bulut = .52f, renk = new Vector3(-3, -3, 8) },
        arazi = h =>
        {
            h.uzakOrman = .85f;
            h.uzakSayi = 5600;
            h.uzakAgac = new[] { "ladin0", "ladin1", "ladin2" };
            h.dag = 420;
            h.karCizgi = -200;
            h.tepelik = 44;
            h.kayaTon = Rs(.80f, .84f, .90f);
            h.ormanTon = Rs(.24f, .29f, .24f);
            h.yesil1 = Rs(.460f, .440f, .300f);
            h.yesil2 = Rs(.530f, .490f, .330f);
            h.kuruluk = (x, z) => .7f;
        },
        disBoya = (x, z, y, eg, w) =>
        {
            w[Zemin.Kar] = 1;
            w.Boya(Zemin.KuruOt, Y(.10f, .45f, Fbm(x, z, .05f, 3, 33)) * .7f);
        },
        cevreBitki = () =>
        {
            H.otYogun = .5f;
            H.cimBoy = .24f;
            Bitki("ladin0", 4400, 3, (x, z) => KaleDisi(x, z) * (.35f * Kume(x, z, 6, .02f, -.05f, .35f) + .6f * Y(120, 170, Kose(x, z))), .8f, 1.3f, 1.9f, .24f);
            Bitki("ladin1", 2400, 3.2f, (x, z) => KaleDisi(x, z) * .55f * Y(110, 180, Kose(x, z)), .8f, 1.2f, 2, .26f);
            Bitki("ladin2", 1800, 1.8f, (x, z) => KaleDisi(x, z) * .3f, .5f, 1.0f, 1.1f, .16f);
            Bitki("kuru0", 420, 4, (x, z) => KaleDisi(x, z) * .16f, .7f, 1.1f, 1.6f, .20f);
            Bitki("diken0", 6000, .6f, (x, z) => Avluda(x, z) ? 0 : .2f * Kume(x, z, 11, .02f), .5f, 1.1f, .4f);
            KayaObek(-72, -50, 2.7f, 81);
            KayaObek(74, -42, 2.8f, 82);
            Ucurum("ucurum0", -98, 26, 80, 1.4f);
            Ucurum("ucurum2", -92, 38, 60, 1.2f);
            Kaya(50, (x, z) => Mathf.Abs(x) < 50 && z > -100 && z < 75 ? 0 : .28f, .35f, 1.6f, 6);
            YerDokusu((x, z) => Avluda(x, z) ? .3f : .5f, .5f, .3f);
        },
    });

    static bool Avluda(float x, float z) => Mathf.Abs(x) < 48 && z > -12 && z < 72;
    static float KaleDisi(float x, float z) => Mathf.Abs(x) < 72 && z < 92 && z > -150 ? 0 : 1;

    static void KaleKur(KaleTarz s)
    {
        float YolU(float x, float z) => z < 0 ? Mathf.Abs(x - 6 * Mathf.Sin(z * .03f) * (1 - Y(-45, -12, z))) : Mathf.Abs(x);
        float Yuk(float x, float z)
        {
            float r = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z - 10));
            float kx = Mathf.Max(0, Mathf.Abs(x) - 52), kz = Mathf.Max(0, Mathf.Max(-14 - z, z - 76)), dis = Mathf.Sqrt(kx * kx + kz * kz);
            float y = Y(0, 40, dis) * (Fbm(x, z, .012f, 4) * 5.5f + Fbm(x, z, .05f, 3, 7) * .6f - 3.2f * Y(0, 60, dis) * (z < 30 ? 1 : .2f));
            y += Y(145, 225, r + Fbm(x, z, .02f, 3, 5) * 12) * 22;
            return y + Tepe(x, z, -92, -58, 32, 8) + Tepe(x, z, 96, -50, 30, 7);
        }
        var h = new Harita
        {
            ad = s.sahne, boy = 460, yukseklik = Yuk, toh = 11,
            boya = (x, z, y, eg, w) =>
            {
                float yo = 1 - Y(2.2f, 4.4f, YolU(x, z) + Fbm(x, z, .2f, 2, 3) * 1.2f);
                if (Mathf.Abs(x) < 40 && z > 0 && z < 60)
                {
                    AvluBoya(s, x, z, yo, w);
                    return;
                }
                s.disBoya(x, z, y, eg, w);
                float ez = (1 - Y(14, 44, -z)) * (1 - Y(40, 70, Mathf.Abs(x))) * (z < 2 ? 1 : 0);
                w.Boya(s.cevre, ez * (.55f + .3f * Y(-.2f, .3f, Fbm(x, z, .07f, 3, 8))));
                w.Boya(Zemin.Camur, ez * Y(.15f, .45f, Fbm(x, z, .09f, 3, 45)) * .6f);
                w.Boya(Zemin.Kaya, Y(28, 38, eg));
                w.Boya(Zemin.Yol, yo);
            },
        };
        s.arazi(h);
        Basla(h);
        H.ad = s.ad;
        H.yaricap = 135;
        H.merkezT = N("merkez", new Vector3(0, 0, -20));
        H.us0 = N("us0", Yk(0, -112));
        H.us1 = N("us1", new Vector3(0, 0, 26), 180);
        H.ortamSes = s.ses;
        H.tozRenk = s.toz;
        H.otYogun = .9f;
        Surlar(s.ek);
        var kapi = KapiKur(s.ek);
        IcYapilar(s.ek);
        KaleBayrak();
        KusatmaNoktalari();
        // dis kamplar ve siperler
        OrduKampi(-24, -128, 0, 0, 12);
        OrduKampi(26, -126, 0, 40, 15, false);
        for (int i = 0; i < 6; i++) Ek("kazik", -26 + i * 10, -76, 0, 1, Carp.Yok);
        foreach (var (x, z) in new[] { (-34f, -13f), (22f, -11.5f), (33f, -14f), (-19f, -12f) }) Ek("moloz", x, z, x * 13, 1, Carp.Yok);
        Dolu(0, 30, 62);
        s.cevreBitki();
        Isik(s.ortam);
        Tanitim(-40, -62, 12, 4, 10, 7);
        ZeminYaz();
        Ufuk();
        KaleNav(s.sahne, kapi);
        Bitir(s.sahne);
        KaleDenetle(s.sahne);
    }

    static void AvluBoya(KaleTarz s, float x, float z, float yo, Agirlik w)
    {
        float d = Uzaklik(x, z, 0, 24), av = 1 - Y(13, 18, d + Fbm(x, z, .15f, 2) * 3);
        w[s.cevre] = 1;
        w.Boya(Zemin.Yol, .35f);
        w.Boya(s.sahne == "Kale" ? Zemin.Cimen : s.sahne == "KaleKuzey" ? Zemin.Kar : Zemin.KuruOt, Y(.05f, .5f, Fbm(x, z, .07f, 3, 8)) * .75f * Y(15, 24, d));
        w.Boya(Zemin.Camur, Y(.25f, .5f, Fbm(x, z, .11f, 3, 47)) * .5f);
        w.Boya(s.avlu, Mathf.Max(av, yo) * .96f);
        // duvar dipleri: cakil
        float du = Mathf.Min(38.5f - Mathf.Abs(x), Mathf.Min(z - 1.8f, 58 - z));
        w.Boya(Zemin.Cakil, (1 - Y(.4f, 2.2f, du)) * .6f);
    }

    static void Surlar(string ek)
    {
        void Dv(float x, float z, float yon, string m = "sur8", float sx = 1)
        {
            var g = E(m + ek, new Vector3(x, 0, z), yon);
            if (sx != 1) g.transform.localScale = new Vector3(sx, 1, 1);
        }
        E("kapi_binasi" + ek, Vector3.zero);
        foreach (int s in new[] { -1, 1 })
        {
            Dv(s * 13, 0, 0, "sur8k");
            Dv(s * 21, 0, 0, "burc");
            Dv(s * 29, 0, 0, "sur8");
            Dv(s * 37, 0, 0, "burc");
            for (int i = 0; i < 7; i++) Dv(s * 39.3f, 5.7f + i * 8, s > 0 ? -90 : 90, i == 3 ? "sur8k" : (i + s) % 3 == 0 ? "sur8h" : "sur8");
            Dv(s * 37, 59.4f, 180, "burc");
            E("kule" + ek, new Vector3(s * 41.5f, 0, -6.6f), s * 40);
            E("kule" + ek, new Vector3(s * 41.5f, 0, 66), 180 + s * 40);
        }
        for (int i = 0; i < 8; i++) Dv(-28.9f + i * 8.25f, 59.4f, 180, i == 4 ? "sur8k" : i == 1 || i == 6 ? "sur8h" : "sur8", 66 / 64f);
        void Md(float x, float z, float yon) => E("merdiven_tas" + ek, new Vector3(x, 0, z), yon);
        Md(13, 10.7f, 180);
        Md(-13, 10.7f, 180);
        Md(28.6f, 29.7f, 90);
        Md(-28.6f, 29.7f, -90);
        Md(4.1f, 48.7f, 0);
    }

    static Kapi KapiKur(string ek)
    {
        var g = new GameObject("Kapi");
        g.transform.position = new Vector3(0, 0, -3.6f);
        var k = g.AddComponent<Kapi>();
        k.can = k.canMax = 6000;
        k.kanat = new[] { ("kapi_sol", -2.17f), ("kapi_sag", 2.17f) }.Select(a =>
        {
            var o = E(a.Item1 + ek, new Vector3(a.Item2, 0, -3.6f), 0, 1, Carp.Kutu, g.transform);
            o.isStatic = false;
            return o.transform;
        }).ToArray();
        H.kapi = k;
        return k;
    }

    static void IcYapilar(string ek)
    {
        E("ickale" + ek, new Vector3(-12, 0, 47));
        foreach (var (e, x, z, y) in new[] { ("ev0", 27f, 14f, -100f), ("ev1", -27f, 13f, 92f), ("ev2", 27f, 42f, -80f), ("ev0", 19f, 50f, 170f), ("ev2", -31f, 50f, 100f) }) E(e + ek, new Vector3(x, 0, z), y);
        E("kuyu", new Vector3(9, 0, 33));
        Kr("tezgah", new Vector3(17, 0, 24), -70, 1);
        Kr("tezgah", new Vector3(-18, 0, 26), 80, 1);
        E("silahlik", new Vector3(6, 0, 12.5f), 10, 1, Carp.Kutu);
        E("silahlik", new Vector3(-6.5f, 0, 12.8f), -12, 1, Carp.Kutu);
        E("araba", new Vector3(20, 0, 32), 60, 1, Carp.Kutu);
        E("ocak", new Vector3(32.5f, 0, 24), -90);
        E("nisangah", new Vector3(-34.5f, 0, 21), 90, 1, Carp.Kutu);
        E("kukla", new Vector3(-33.5f, 0, 24), 90, 1, Carp.Kutu);
        E("odun", new Vector3(34.6f, 0, 33.5f), 90, 1, Carp.Kutu);
        E("odun", new Vector3(-22.2f, 0, 43), 90, 1, Carp.Kutu);
        E("cuval", new Vector3(18.6f, 0, 27.2f), 40, 1, Carp.Kutu);
        E("testi", new Vector3(-19.2f, 0, 29.3f), 10, 1.1f, Carp.Kutu);
        E("fici", new Vector3(22.6f, 0, 18.4f), 10, 1, Carp.Kutu);
        E("fici", new Vector3(23.3f, 0, 17.8f), 80, 1, Carp.Kutu);
        for (int i = 0; i < 5; i++) Fizik(i % 2 == 0 ? "fici" : "sandik", new Vector3(14 + i % 3 * 1.1f, .05f, 17 + i / 3 * 1.2f), i * 30);
        for (int i = 0; i < 4; i++) E("saman", new Vector3(-23 + i % 2 * 1.5f, 0, 21 + i / 2 * 1.1f), 8 * i, 1, Carp.Kutu);
        foreach (var x in new[] { -10f, 11f }) AtesYak(new Vector3(x, 0, 29));
        foreach (var (x, z) in new[] { (3.4f, 9.5f), (-3.4f, 9.5f), (15.5f, 38f), (-3.6f, 38.6f), (-20.4f, 38.6f), (34f, 8f), (-34f, 8f), (4.5f, -11f), (-4.5f, -11f) }) MesaleKoy(new Vector3(x, 0, z));
    }

    static void KaleBayrak()
    {
        Bayrak(new Vector3(-12, 15, 47), 60, 1, 9, 2.6f, false);
        foreach (int s in new[] { -1, 1 })
        {
            Bayrak(new Vector3(s * 41.5f, 19.4f, -6.6f), 60, 1, 3.4f, 1.6f, false);
            Bayrak(new Vector3(s * 6, 10.1f, -5.8f), 60, 1, 4.6f, 1.5f);
            Bayrak(new Vector3(s * 7, 0, 22), 90, 1, 6);
            // kapi kulelerinden sarkan sancak
            BayrakBez(new Vector3(s * 6 - 1.0f, 8.9f, -8.50f), Quaternion.identity, 1, 2.0f, 3.2f);
        }
    }

    static void KusatmaNoktalari()
    {
        H.avlu = N("avlu", new Vector3(0, 0, 24));
        H.kocBas = N("kocBas", Yk(1.5f, -84));
        H.kocSon = N("kocSon", new Vector3(0, 0, -7.6f));
        var alt = new List<Transform>();
        var ust = new List<Transform>();
        foreach (var x in new[] { -30.6f, -27.4f, -14.6f, 14.6f, 27.4f, 30.6f })
        {
            alt.Add(N("mAlt", new Vector3(x, Yer(x, -4.7f), -4.7f)));
            ust.Add(N("mUst", new Vector3(x, 7.05f, -1.95f)));
        }
        H.merdivenAlt = alt.ToArray();
        H.merdivenUst = ust.ToArray();
        var sur = new List<Transform>();
        foreach (var x in new[] { -.9f, .9f, -2.4f, 2.4f }) sur.Add(N("yuva", new Vector3(x, 6, -4.2f), 180));
        foreach (int s in new[] { -1, 1 })
        {
            foreach (var b in new[] { 21f, 37f })
                foreach (var x in new[] { -2.4f, -.8f, .8f, 2.4f })
                    if (!(b > 30 && x > -.5f)) sur.Add(N("yuva", new Vector3(s * (b + x), 6, -5.6f), 180));
            foreach (var b in new[] { 13f, 29f })
                foreach (var x in new[] { -2.4f, -.8f, .8f, 2.4f }) sur.Add(N("yuva", new Vector3(s * (b + x), 6, -.72f), 180));
        }
        H.surYuva = sur.ToArray();
        var ic = new List<Transform>();
        for (int i = 0; i < 10; i++) ic.Add(N("ic", new Vector3(-4.5f + i % 5 * 2.25f, 0, 11 + i / 5 * 2.4f), 180));
        foreach (int s in new[] { -1, 1 })
            for (int i = 0; i < 3; i++) ic.Add(N("ic", new Vector3(s * (12 + i * 8), 6, .5f), 180));
        H.icYuva = ic.ToArray();
        H.mancinik = new[] { N("mancinik", Yk(-30, -88)), N("mancinik", Yk(32, -90)) };
        H.cephane = Cephane(Yk(10, -96), new Vector3(-9, 0, 15), new Vector3(18, 6, -.4f));
    }

    static void KaleNav(string ad, Kapi k)
    {
        H.nav = Nav(ad + "Nav", .17f);
        foreach (var c in k.kanat) c.GetComponent<Collider>().enabled = false;
        H.navAcik = Nav(ad + "NavAcik", .17f);
        foreach (var c in k.kanat) c.GetComponent<Collider>().enabled = true;
    }

    /// <summary>Butun savunma yuvalarina avludan yurunebildigini, kapi kapaliyken iceri girilemedigini dogrular.</summary>
    static void KaleDenetle(string ad)
    {
        int n = 0;
        NavMesh.RemoveAllNavMeshData();
        var i = NavMesh.AddNavMeshData(H.nav);
        foreach (var s in H.surYuva.Concat(H.icYuva))
        {
            var yol = new NavMeshPath();
            if (NavMesh.SamplePosition(s.position, out var p, 1.2f, NavMesh.AllAreas) && NavMesh.CalculatePath(H.avlu.position, p.position, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete) n++;
            else Debug.LogError($"SAHNE {ad} yuva erisilemez {s.position}");
        }
        var y = new NavMeshPath();
        NavMesh.CalculatePath(H.us0.position, H.avlu.position, NavMesh.AllAreas, y);
        Debug.Log($"SAHNE {ad} yuva {n}/{H.surYuva.Length + H.icYuva.Length}, kapali kapi yolu {y.status}");
        i.Remove();
        i = NavMesh.AddNavMeshData(H.navAcik);
        NavMesh.CalculatePath(H.us0.position, H.avlu.position, NavMesh.AllAreas, y);
        Debug.Log($"SAHNE {ad} acik kapi yolu {y.status}");
        i.Remove();
    }
}
