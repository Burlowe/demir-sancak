using System.Linq;
using UnityEngine;
using Zemin = HaritaBilgi.Zemin;

/// <summary>Yerlesimli haritalar: Koy, Kamp (haydut), Talim, Menu.</summary>
public static partial class SahneKur
{
    // ================================================================== KOY
    public static void Koy()
    {
        float YolX(float z) => 7 * Mathf.Sin(z * .030f) * Y(14, 40, Mathf.Abs(z));
        float YolZ(float x) => 6 * Mathf.Sin(x * .028f + 1) * Y(14, 40, Mathf.Abs(x));
        (float x, float z, float en, float boy, bool basak)[] tarla = { (-86, -58, 26, 22, true), (84, 60, 26, 22, true), (88, -52, 24, 20, false), (-88, 54, 24, 21, false) };
        float Tarla(float x, float z)
        {
            foreach (var t in tarla) if (Mathf.Abs(x - t.x) < t.en && Mathf.Abs(z - t.z) < t.boy) return 1;
            return 0;
        }
        float Yuk(float x, float z)
        {
            float d = Uzaklik(x, z, 0, 0), y = Fbm(x, z, .0075f, 4, 7) * 5.5f + Fbm(x, z, .035f, 3, 9) * .5f;
            y += Tepe(x, z, -118, 4, 30, 9) + Tepe(x, z, 60, 100, 30, 5) + Tepe(x, z, -52, -104, 30, 5);
            y *= Y(34, 78, d);
            foreach (var t in tarla) y = Mathf.Lerp(y, y * .4f, 1 - Y(0, 14, Mathf.Max(Mathf.Abs(x - t.x) - t.en, Mathf.Abs(z - t.z) - t.boy)));
            return y + Y(150, 228, Kose(x, z) + Fbm(x, z, .02f, 3, 5) * 14) * 17;
        }
        Basla(new Harita
        {
            ad = "Koy", boy = 460, yukseklik = Yuk, toh = 7, dag = 280, uzakOrman = .7f,
            boya = (x, z, y, eg, w) =>
            {
                float kuru = Y(-.05f, .5f, Fbm(x, z, .018f, 4, 21)) * .4f;
                w[Zemin.Cimen] = 1 - kuru;
                w[Zemin.KuruOt] = kuru;
                w.Boya(Zemin.Toprak, Y(.38f, .6f, Fbm(x, z, .06f, 3, 33)) * .6f);
                w.Boya(Zemin.Kaya, Y(28, 38, eg));
                float a = Mathf.Min(Mathf.Abs(x - YolX(z)), Mathf.Abs(z - YolZ(x))) + Fbm(x, z, .2f, 2, 3) * 1.1f;
                w.Boya(Zemin.Toprak, (1 - Y(3.0f, 6, a)) * .75f);
                w.Boya(Zemin.Yol, 1 - Y(1.8f, 3.6f, a));
                w.Boya(Zemin.Toprak, (1 - Y(24, 44, Uzaklik(x, z, 0, 0) + Fbm(x, z, .07f, 3, 5) * 9)) * .72f);
                w.Boya(Zemin.Arnavut, 1 - Y(12, 16.5f, Uzaklik(x, z, 0, 0) + Fbm(x, z, .16f, 2, 4) * 2.4f));
                w.Boya(Zemin.Tarla, Tarla(x, z));
            },
        });
        Kimlik("Değirmenli Köyü", 160, 0, "ortam_ova", new Color(.56f, .47f, .34f, .5f));
        Uslar(YolX(-88), -88, YolX(88), 88);
        H.avlu = N("avlu", Yk(0, 0));
        H.otYogun = 1;

        // meydan: kuyu, pazar, can kulesi
        Ek("kuyu", 5, 3, 20);
        Dolu(5, 3, 2.4f);
        Ek("can_kulesi", -14, 15, 160);
        Dolu(-14, 15, 4);
        foreach (var (x, z, y) in new[] { (12f, -9f, 30f), (16f, -4f, 60f), (-12f, -11f, -40f), (-16f, -5f, -75f) })
        {
            Kr("tezgah", Yk(x, z), y, 1);
            Dolu(x, z, 2.2f);
        }
        Ek("araba", 9, 13, 70, 1, Carp.Kutu);
        Ek("cuval", 11, -12.5f, 20, 1, Carp.Kutu);
        Ek("testi", -13.5f, -8, 0, 1.2f, Carp.Kutu);
        Ek("ocak", 23, 14, 200);
        Dolu(23, 14, 4);
        // evler: yol boylari, meydana donuk; aralarinda gecit birakilir
        var ev = new[]
        {
            (22f, -21f, 210f, "ev0"), (-23f, -20f, 145f, "ev2"), (-27f, 5f, 95f, "ev1"), (30f, 1f, 265f, "ev2"), (4f, 29f, 185f, "ev1"),
            (19f, 34f, 250f, "ev0"), (-22f, 37f, 110f, "ev0"), (-9f, -34f, 80f, "ev0"), (13f, -42f, 275f, "ev1"), (44f, -13f, 185f, "ev0"),
            (46f, 17f, 10f, "ev1"), (-44f, 17f, 170f, "ev2"), (-46f, -12f, 5f, "ev0"), (-15f, 56f, 95f, "ev2"), (14f, 60f, 260f, "ev0"),
            (-16f, -58f, 85f, "ev2"), (62f, -14f, 200f, "ev2"), (-64f, 15f, 165f, "ev0"),
        };
        var rs = new System.Random(7);
        float R() => (float)rs.NextDouble();
        foreach (var (x, z, y, ad) in ev)
        {
            Ek(ad, x, z, y, 1, Carp.Orgu, -.12f);
            Dolu(x, z, 6);
            Iz(x, z, 6.5f, Zemin.Toprak, .75f);
            float a = (y + 90) * Mathf.Deg2Rad;
            string[] yan = { "odun", "fici", "saman", "cuval", "sandik" };
            Ek(yan[rs.Next(5)], x + Mathf.Sin(a) * 5.4f, z + Mathf.Cos(a) * 5.4f, R() * 360, 1, Carp.Kutu);
        }
        Ek("degirmen", -118, 4, 95);
        Dolu(-118, 4, 6);
        // bahce ve tarla sinirlari: kosede ve kapida bosluk
        foreach (var t in tarla)
        {
            bool tas = t.basak;
            string c = tas ? "tas_duvar" : "cit";
            float s = 3.05f;
            for (float x = -t.en; x <= t.en; x += s)
                foreach (int k in new[] { -1, 1 })
                    if (Mathf.Abs(x) > 5) Ek(c, t.x + x, t.z + k * (t.boy + 1), 0);
            for (float z = -t.boy + 1; z <= t.boy; z += s)
                foreach (int k in new[] { -1, 1 })
                    if (Mathf.Abs(z) > 4) Ek(c, t.x + k * (t.en + 1), t.z + z, 90);
        }
        Bitki("basak", 150000, 0, (x, z) => { foreach (var t in tarla) if (t.basak && Mathf.Abs(x - t.x) < t.en - 1 && Mathf.Abs(z - t.z) < t.boy - 1) return .55f; return 0; }, .85f, 1.15f);
        for (int i = 0; i < 14; i++) Ek("cit_dal", 34 + i % 7 * 3.0f, i < 7 ? 26 : -26, 0);
        for (int i = 0; i < 10; i++) Ek("cit_dal", -36 - i % 5 * 3.0f, i < 5 ? 27 : -25, 0);
        for (int i = 0; i < 8; i++) Fizik(i % 3 == 0 ? "saman" : i % 3 == 1 ? "fici" : "sandik", Yk(-7 + i * 2.1f, i % 2 == 0 ? -17 : 19, .1f), i * 40);
        OrduKampi(YolX(-118), -118, 0, 6, 54);
        OrduKampi(YolX(118), 118, 1, 186, 59);
        H.cephane = Cephane(Yk(YolX(-98) + 9, -99), Yk(YolX(98) - 9, 99));
        foreach (var (x, z) in new[] { (7f, -7f), (-8f, 6f), (-4f, -22f), (4f, 21f), (24f, -4f), (-21f, 8f), (4f, -48f), (-4f, 46f) }) Mesale(x, z);

        float acik(float x, float z) => Uzaklik(x, z, 0, 0) > 66 && Kose(x, z) > 74 ? 1 : 0;
        float serbest(float x, float z) => (1 - Tarla(x, z)) * Y(4, 7, Mathf.Min(Mathf.Abs(x - YolX(z)), Mathf.Abs(z - YolZ(x)))) * Y(17, 24, Uzaklik(x, z, 0, 0));
        foreach (var (x, z, o) in new[] { (-8f, 22f, 1.1f), (33f, 13f, .9f), (-33f, -7f, .95f), (28f, -31f, 1f), (-31f, 28f, .9f), (38f, 38f, 1.05f), (-38f, -34f, 1f), (52f, 5f, .9f) }) TekAgac(o > 1 ? "mese0" : "mese1", x, z, o, .33f);
        Bitki("mese0", 2200, 4.4f, (x, z) => acik(x, z) * Kume(x, z, 4) * serbest(x, z) * (Kose(x, z) > 118 ? 1 : .35f), .85f, 1.25f, 3, .34f);
        Bitki("kayin0", 1800, 4, (x, z) => (Kose(x, z) > 116 ? .7f * Kume(x, z, 5) : 0) * serbest(x, z), .8f, 1.2f, 2.7f, .30f);
        Bitki("hus1", 900, 3, (x, z) => acik(x, z) * .4f * Kume(x, z, 6) * serbest(x, z), .8f, 1.15f, 1.8f, .17f);
        Bitki("ladin0", 1500, 3.4f, (x, z) => Y(160, 205, Kose(x, z)) * .7f, .8f, 1.25f, 2.2f, .22f);
        Bitki("cali0", 6800, .8f, (x, z) => (.24f * Kume(x, z, 11) + .02f) * serbest(x, z), .7f, 1.3f, .5f);
        Kaya(26, (x, z) => .3f * Kume(x, z, 15) * serbest(x, z), .3f, 1.1f, 5);
        Cayir(serbest);
        YerDokusu((x, z) => 1 - Tarla(x, z), .6f, .2f);

        Isik(new OrtamAyar { saat = 17.4f, yon = 64, sis = .0016f, bulut = .44f, renk = new Vector3(7, 4, 6) });
        Tanitim(-19, -46, 8, 4, 6, 3);
        ZeminYaz();
        Ufuk();
        Bitir("Koy");
    }

    // ================================================================== KAMP (haydut)
    public static void Kamp()
    {
        const float KZ0 = 44;      // kampin merkezi (kuzey)
        float YolX(float z) => 15 * Mathf.Sin(z * .03f + 2.4f) * Y(-6, -40, z - 14) + 3;
        float Kampta(float x, float z) => 1 - Y(30, 40, Uzaklik(x, z, 2, KZ0) + Fbm(x, z, .05f, 2, 3) * 4);
        float Yuk(float x, float z)
        {
            float y = Fbm(x, z, .011f, 4, 8) * 7.5f + Fbm(x, z, .045f, 3, 9) * 1.1f;
            y += Tepe(x, z, -48, 6, 26, 8) + Tepe(x, z, 50, 12, 28, 9) + Tepe(x, z, 2, KZ0 + 62, 46, 15);
            y = Mathf.Lerp(y, 3.2f + Fbm(x, z, .03f, 2, 4) * .5f, Kampta(x, z));
            y -= (1 - Y(4, 16, Mathf.Abs(x - YolX(z)))) * 1.1f * (1 - Kampta(x, z));
            return y + Y(135, 210, Kose(x, z) + Fbm(x, z, .02f, 3, 5) * 14) * 24;
        }
        Basla(new Harita
        {
            ad = "Kamp", boy = 430, yukseklik = Yuk, toh = 8, dag = 360, karCizgi = 340, uzakOrman = .95f, uzakSayi = 6000, tepelik = 52,
            uzakAgac = new[] { "ladin0", "ladin1", "cam0", "mese0" }, ormanTon = Rs(.21f, .26f, .16f), kayaTon = Rs(.94f, .92f, .88f),
            yesil1 = Rs(.300f, .360f, .165f), yesil2 = Rs(.390f, .415f, .200f),
            boya = (x, z, y, eg, w) =>
            {
                float or = Y(-.30f, .20f, Fbm(x, z, .028f, 3, 13));
                w[Zemin.Cimen] = 1 - or;
                w[Zemin.OrmanTabani] = or;
                w.Boya(Zemin.Cakil, Y(.26f, .55f, Fbm(x, z, .05f, 3, 37)) * .55f);
                w.Boya(Zemin.Kaya, Y(29, 39, eg));
                w.Boya(Zemin.Toprak, Kampta(x, z) * .88f);
                w.Boya(Zemin.Camur, Kampta(x, z) * Y(.0f, .35f, Fbm(x, z, .09f, 3, 45)) * .7f);
                w.Boya(Zemin.Yol, (1 - Y(1.2f, 3.2f, Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3))) * .85f * (z < KZ0 ? 1 : 0));
            },
            kuruluk = (x, z) => .1f + .35f * Y(0, .5f, Fbm(x, z, .02f, 4, 23)),
        });
        Kimlik("Kargayuva Ormanı", 140, 0, "ortam_orman", new Color(.42f, .35f, .26f, .46f));
        Uslar(YolX(-86), -86, 2, KZ0 + 10);
        H.avlu = N("avlu", Yk(2, KZ0));
        H.otYogun = .95f;
        // palisat: guneyde kapi, iki yanda gedik
        for (int i = 0; i < 64; i++)
        {
            float a = i * Mathf.PI * 2 / 64, d = 33.5f, x = 2 + Mathf.Sin(a) * d, z = KZ0 + Mathf.Cos(a) * d;
            float der = a * Mathf.Rad2Deg;
            bool kapi = Mathf.Abs(Mathf.DeltaAngle(der, 180)) < 13, gedik = Mathf.Abs(Mathf.DeltaAngle(der, 262)) < 9 || Mathf.Abs(Mathf.DeltaAngle(der, 82)) < 9 || Mathf.Abs(Mathf.DeltaAngle(der, 350)) < 8;
            if (kapi || gedik) continue;
            Ek("kaziklik", x, z, der, 1.04f, Carp.Orgu, -.05f);
            Dolu(x, z, 1.6f);
        }
        Ek("gozetleme", -8, KZ0 - 29, 180);
        Ek("gozetleme", 27, KZ0 + 14, 250);
        Dolu(-8, KZ0 - 29, 3);
        Dolu(27, KZ0 + 14, 3);
        for (int i = 0; i < 5; i++) Ek("kazik", -11 + i * 6.4f, KZ0 - 41, 180, 1, Carp.Yok);
        Kr("cadir_buyuk", Yk(3, KZ0 + 21, -.05f), 180, 1);
        Bayrak(Yk(8, KZ0 + 19), 90, 1, 7);
        Dolu(3, KZ0 + 21, 5);
        foreach (var (x, z) in new[] { (-13f, 15f), (-20f, 6f), (-22f, -5f), (-17f, -15f), (17f, 17f), (23f, 3f), (22f, -8f), (15f, -17f) })
        {
            Kr("cadir", Yk(2 + x, KZ0 + z, -.03f), Mathf.Atan2(-x, -z) * Mathf.Rad2Deg + 180 + z * 3, 1);
            Dolu(2 + x, KZ0 + z, 2.6f);
        }
        AtesYak(Yk(2, KZ0 + 2));
        AtesYak(Yk(-11, KZ0 - 8));
        AtesYak(Yk(14, KZ0 + 5));
        foreach (var (x, z) in new[] { (-5f, -32f), (9f, -32f), (-8f, 14f), (13f, 14f), (-16f, 0f), (19f, -3f) }) Mesale(x + 1, KZ0 + z);
        Ek("silahlik", 8, KZ0 - 6, 40, 1, Carp.Kutu);
        Ek("silahlik", -6, KZ0 + 10, 200, 1, Carp.Kutu);
        Ek("araba", 12, KZ0 - 12, 120, 1, Carp.Kutu);
        Ek("araba", -14, KZ0 + 9, 30, 1, Carp.Kutu);
        Ek("odun", 7, KZ0 + 11, 80, 1, Carp.Kutu);
        Ek("nisangah", -21, KZ0 - 11, 60, 1, Carp.Kutu);
        Ek("kukla", -18.5f, KZ0 - 8, 60, 1, Carp.Kutu);
        for (int i = 0; i < 7; i++) Fizik(i % 2 == 0 ? "fici" : "sandik", Yk(10 + i % 3 * 1.1f, KZ0 + 15 + i / 3 * 1.2f, .05f), i * 30);
        H.cephane = Cephane(Yk(YolX(-96) + 9, -97), Yk(-4, KZ0 + 18));
        OrduKampi(YolX(-112), -112, 0, 10, 64);

        float ic(float x, float z) => Uzaklik(x, z, 2, KZ0) - 37;
        float yolsuz(float x, float z) => Y(4, 9, Mathf.Abs(x - YolX(z)));
        float us(float x, float z) => Y(24, 38, Uzaklik(x, z, H.us0.position.x, H.us0.position.z));
        float disi(float x, float z) => Y(0, 4, ic(x, z));
        var rs = new System.Random(8);
        float R() => (float)rs.NextDouble();
        for (int i = 0; i < 12; i++)
        {
            float a = (-70 + i * 12.7f) * Mathf.Deg2Rad, d = 47 + 7 * R();
            Ucurum("ucurum" + rs.Next(3), 2 + Mathf.Sin(a) * d, KZ0 + Mathf.Cos(a) * d, a * Mathf.Rad2Deg + 180 + rs.Next(-20, 20), 1f + .7f * R());
        }
        KayaObek(-40, 2, 2.4f, 61);
        KayaObek(44, 6, 2.5f, 62);
        KayaObek(-22, -30, 2.0f, 63);
        KayaObek(26, -34, 2.1f, 64);
        KayaObek(-12, -56, 1.6f, 65);
        KayaObek(30, -62, 1.7f, 66);
        Kaya(80, (x, z) => .22f * yolsuz(x, z) * disi(x, z), .3f, 1.6f, 8);
        for (int i = 0; i < 10; i++)
        {
            float x = Mathf.Sin(i * 2.4f) * (24 + i * 7), z = -34 + Mathf.Cos(i * 2.4f) * (18 + i * 5);
            if (ic(x, z) < 4 || Mathf.Abs(x - YolX(z)) < 5) continue;
            Ek("kutuk", x, z, i * 47, 1.1f, Carp.Orgu, -.05f);
        }
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.399f, d = 39 + i % 5 * 2.2f;
            Ek("govde_dip", 2 + Mathf.Sin(a) * d, KZ0 + Mathf.Cos(a) * d, i * 31, 1.1f, Carp.Yok);
        }
        float orman(float x, float z) => yolsuz(x, z) * us(x, z) * Y(4, 12, ic(x, z));
        Bitki("ladin0", 6000, 2.7f, (x, z) => orman(x, z) * (Kose(x, z) > 100 ? .6f : .12f + .34f * Kume(x, z, 41, .022f, -.05f, .35f)), .8f, 1.3f, 1.8f, .24f);
        Bitki("cam0", 4200, 3, (x, z) => orman(x, z) * (Kose(x, z) > 100 ? .4f : .10f + .24f * Kume(x, z, 42, .022f)), .8f, 1.2f, 1.9f, .22f);
        Bitki("mese0", 2000, 3.4f, (x, z) => orman(x, z) * .22f, .8f, 1.15f, 2.3f, .32f);
        Bitki("guz0", 900, 3.4f, (x, z) => orman(x, z) * .16f, .75f, 1.1f, 2.1f, .28f);
        Bitki("kuru0", 520, 3, (x, z) => yolsuz(x, z) * us(x, z) * disi(x, z) * .14f, .7f, 1.1f, 1.5f, .20f);
        Bitki("egrelti0", 70000, 0, (x, z) => orman(x, z) * .5f * Kume(x, z, 44, .04f, -.1f, .3f), .7f, 1.3f);
        Bitki("cali0", 8000, .6f, (x, z) => .18f * yolsuz(x, z) * disi(x, z), .6f, 1.2f, .4f);
        Cayir((x, z) => .5f * yolsuz(x, z) * disi(x, z), .5f);
        YerDokusu((x, z) => 1, 1.1f, .9f);
        Huzme(80, (x, z) => orman(x, z) * .7f, 5);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Orman, saat = 17.0f, yon = 134, sis = .0030f, yerSisi = .0040f, yerSisiKotu = 2, bulut = .52f, renk = new Vector3(2, -6, 8) });
        Tanitim(YolX(-14) - 6, -16, 7, 2, KZ0, 4);
        ZeminYaz();
        Ufuk();
        Bitir("Kamp");
    }

    // ================================================================== TALIM
    public static void Talim()
    {
        float Yuk(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            return Y(24, 60, r) * (Fbm(x, z, .02f, 4) * 3 + 1.5f) + Y(80, 138, r) * 14;
        }
        Basla(new Harita
        {
            ad = "Talim", boy = 280, coz = 257, taban = 10, tavan = 70, yukseklik = Yuk, toh = 9, dag = 300, uzakOrman = .8f, uzakSayi = 4200,
            boya = (x, z, y, eg, w) =>
            {
                float r = Mathf.Sqrt(x * x + z * z) + Fbm(x, z, .15f, 2) * 2.5f, kuru = Y(-.1f, .45f, Fbm(x, z, .03f, 4, 21)) * .45f;
                w[Zemin.Cimen] = 1 - kuru;
                w[Zemin.KuruOt] = kuru;
                w.Boya(Zemin.Toprak, (1 - Y(16.5f, 23, r)) * .9f);
                w.Boya(Zemin.Yol, (1 - Y(9, 15, r)) * .6f);
                w.Boya(Zemin.Yol, (1 - Y(1.4f, 3, Mathf.Abs(z + 2 * Mathf.Sin(x * .06f)))) * Y(17, 20, Mathf.Abs(x)) * .85f);
            },
        });
        H.ad = "Talim Meydanı";
        H.yaricap = 15.5f;
        H.merkezT = N("merkez", Vector3.zero);
        Uslar(0, -7, 0, 7);
        H.ortamSes = "ortam_ova";
        const int n = 34;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            Ek("cit", Mathf.Sin(a) * 17.6f, Mathf.Cos(a) * 17.6f, a * Mathf.Rad2Deg, 1.02f, Carp.Kutu);
        }
        H.icYuva = Enumerable.Range(0, 26).Select(i =>
        {
            float a = i * Mathf.PI * 2 / 26 + .06f, d = 19.2f + i % 2;
            return N("seyirci", Yk(Mathf.Sin(a) * d, Mathf.Cos(a) * d), a * Mathf.Rad2Deg + 180);
        }).ToArray();
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4 + .39f;
            Bayrak(Yk(Mathf.Sin(a) * 18.4f, Mathf.Cos(a) * 18.4f), a * Mathf.Rad2Deg, i < 2 || i > 5 ? 1 : 0, 5.5f, 1.4f);
        }
        OrduKampi(-38, 10, 0, 20, 4);
        OrduKampi(38, 14, 1, -40, 7);
        Ek("silahlik", -12, -10.5f, 40, 1, Carp.Kutu);
        Ek("silahlik", 12, 10.5f, 220, 1, Carp.Kutu);
        Ek("nisangah", -4, -24.5f, 180, 1.1f, Carp.Kutu);
        Ek("nisangah", 0, -25, 180, 1.1f, Carp.Kutu);
        Ek("nisangah", 4, -24.5f, 180, 1.1f, Carp.Kutu);
        Ek("kukla", 24, -14, 230, 1, Carp.Kutu);
        Ek("kukla", 26, -11, 240, 1, Carp.Kutu);
        Ek("ocak", -26, -20, 40);
        Ek("ev0", -36, -32, 50);
        Ek("ev1", 34, -36, 320);
        Ek("tezgah_A", 25, 24, 215);
        Dolu(-26, -20, 4);
        Dolu(-36, -32, 7);
        Dolu(34, -36, 7);
        Iz(-36, -32, 8);
        Iz(34, -36, 8);
        H.cephane = Cephane(Yk(11.5f, -11));
        Dolu(0, 0, 24);
        Fizik("fici", Yk(-12.5f, 9), 0);
        Fizik("sandik", Yk(-11.5f, 10), 20);
        Fizik("saman", Yk(12.8f, -7.8f), 40);
        AtesYak(Yk(-13.4f, 0));
        AtesYak(Yk(13.4f, 0));
        for (int i = 0; i < 6; i++) Mesale(Mathf.Sin(i * 1.047f + .5f) * 18.9f, Mathf.Cos(i * 1.047f + .5f) * 18.9f);
        Bitki("mese0", 700, 4.4f, (x, z) => .8f * Kume(x, z, 4, .03f, 0, .35f), .85f, 1.25f, 3, .34f);
        Bitki("guz0", 380, 4.2f, (x, z) => .6f * Kume(x, z, 5, .03f, 0, .35f), .8f, 1.1f, 2.6f, .28f);
        Bitki("hus0", 420, 3.2f, (x, z) => .6f * Kume(x, z, 6, .03f, 0, .35f), .8f, 1.15f, 1.8f, .17f);
        Bitki("ladin0", 900, 3.2f, (x, z) => .75f * Y(76, 112, Mathf.Sqrt(x * x + z * z)), .85f, 1.3f, 2, .24f);
        Bitki("cali0", 2800, .8f, (x, z) => .3f * Kume(x, z, 11, .03f, 0, .35f), .6f, 1.3f, .5f);
        Kaya(14, (x, z) => .3f, .3f, 1.2f, 6);
        Cayir((x, z) => Uzaklik(x, z, 0, 0) > 24 ? 1 : 0, .6f);
        YerDokusu((x, z) => 1, .5f, .1f);
        Isik(new OrtamAyar { saat = 10.4f, yon = 178, sis = .0019f, bulut = .44f, renk = new Vector3(5, 3, 6) });
        Tanitim(-14, -16, 4, 0, 0, 1);
        ZeminYaz();
        Ufuk();
        Bitir("Talim");
    }

    // ================================================================== MENU
    public static void Menu()
    {
        float Yuk(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            return Fbm(x, z, .02f, 4) * 1.6f * Y(8, 30, r) + Y(60, 135, r) * 8 - Y(12, 64, z) * 11 * (1 - Y(80, 136, r));
        }
        Basla(new Harita
        {
            ad = "Menu", boy = 280, coz = 257, taban = 16, tavan = 70, yukseklik = Yuk, toh = 10, dag = 360, karCizgi = 330, uzakOrman = .8f, uzakSayi = 5000, tepelik = 26,
            uzakAgac = new[] { "ladin0", "ladin1", "mese0" },
            boya = (x, z, y, eg, w) =>
            {
                float r = Mathf.Sqrt(x * x + z * z) + Fbm(x, z, .15f, 2) * 3, kuru = Y(-.1f, .45f, Fbm(x, z, .03f, 4, 21)) * .5f;
                w[Zemin.Cimen] = 1 - kuru;
                w[Zemin.KuruOt] = kuru;
                w.Boya(Zemin.Toprak, (1 - Y(5, 11, r)) * .85f);
                w.Boya(Zemin.Yol, (1 - Y(2, 6, r)) * .5f);
            },
        });
        H.ad = "Menu";
        H.yaricap = 60;
        H.merkezT = N("merkez", Vector3.zero);
        H.us0 = N("us0", Yk(3.0f, -1.6f), 205);
        H.us1 = N("us1", Yk(0, 14), 180);
        Kr("cadir_buyuk", Yk(-6.5f, 8), 160, 0);
        Kr("cadir", Yk(9.5f, 7), 200, 0);
        Kr("cadir", Yk(13, 2.5f), 250, 0);
        Kr("cadir", Yk(-13, 3), 110, 0);
        Bayrak(Yk(5.4f, 4.6f), 70, 0, 7.5f, 1.9f);
        Bayrak(Yk(-1.6f, 6.6f), 70, 0, 6.5f, 1.6f);
        Ek("silahlik", 6.8f, 1.2f, -25);
        Ek("fici", 8.3f, -.6f);
        Ek("sandik", 8.9f, .4f, 30);
        Ek("cuval", 9.9f, -.9f, 60);
        Ek("odun", -5.6f, 1.6f, 70);
        Ek("araba", 14.5f, 9.5f, 30);
        var p = Yk(-1.6f, 1.6f);
        E("ates", p, 0, 1, Carp.Yok);
        H.atesler = new[] { N("ates", p) };
        Mesale(3.6f, 8.4f);
        Mesale(-9.6f, 4.8f);
        H.icYuva = new[] { (-3.6f, 3.0f, 130f), (-.2f, 3.9f, 200f), (-4.2f, .6f, 80f), (1.4f, 6.0f, 190f), (3.6f, 5.6f, 185f), (-7.6f, 2.4f, 120f), (10.4f, 4.0f, 215f) }.Select(q => N("fig", Yk(q.Item1, q.Item2), q.Item3)).ToArray();
        Dolu(0, 0, 16);
        Dolu(0, 30, 14);
        Dolu(4, 62, 22);
        Bitki("ladin0", 1300, 3, (x, z) => .8f * Kume(x, z, 4, .03f, 0, .35f), .85f, 1.3f, 2);
        Bitki("mese0", 460, 4.4f, (x, z) => .5f * Kume(x, z, 5, .03f, 0, .35f), .8f, 1.2f, 2.8f);
        Bitki("cam0", 380, 3.6f, (x, z) => .4f * Kume(x, z, 6, .03f, 0, .35f), .8f, 1.2f, 2.2f);
        Bitki("cali0", 2400, .8f, (x, z) => .3f * Kume(x, z, 11, .03f, 0, .35f), .6f, 1.3f, .5f);
        Kaya(14, (x, z) => .3f, .3f, 1.1f, 6);
        Cayir((x, z) => Uzaklik(x, z, 0, 0) > 11 ? 1 : 0, .7f);
        YerDokusu((x, z) => 1, .6f, .2f);
        H.otYogun = 1;
        Isik(new OrtamAyar { saat = 19.35f, yon = -66, sis = .0028f, yerSisi = .0060f, yerSisiKotu = -7, bulut = .50f, renk = new Vector3(2, -4, 6) });
        Tanitim(.6f, -8.6f, 1.7f, -1.6f, 6, 1.9f);
        ZeminYaz();
        Ufuk();
        Bitir("Menu");
    }
}
