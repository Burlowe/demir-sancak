using System;
using UnityEngine;
using Zemin = HaritaBilgi.Zemin;

/// <summary>Acik arazi haritalari: Ova, Gecit, Orman, Bozkir, Kar, Dag.</summary>
public static partial class SahneKur
{
    static void Kimlik(string ad, float yaricap, float bz, string ses, Color toz)
    {
        H.ad = ad;
        H.yaricap = yaricap;
        H.merkezT = N("merkez", Vector3.zero);
        H.ortamSes = ses;
        H.tozRenk = toz;
    }

    static void Uslar(float x0, float z0, float x1, float z1)
    {
        var a = Yk(x0, z0);
        var b = Yk(x1, z1);
        float y = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
        H.us0 = N("us0", a, y);
        H.us1 = N("us1", b, y + 180);
    }

    /// <summary>Kume maskesi: bitkiler obek obek dursun.</summary>
    static float Kume(float x, float z, int s, float f = .017f, float a = .10f, float b = .42f) => Y(a, b, Fbm(x, z, f, 3, s));

    static float Kose(float x, float z) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));

    /// <summary>Cayir cicekleri ve uzun ot obekleri.</summary>
    static void Cayir(Func<float, float, float> maske, float k = 1)
    {
        string[] c = { "papatya", "gelincik", "peygamber", "dugun" };
        for (int i = 0; i < 4; i++)
        {
            int s = 60 + i * 5;
            Bitki(c[i], (int)(60000 * k), 0, (x, z) => maske(x, z) * Kume(x, z, s, .030f, .22f, .5f) * .55f, .75f, 1.25f, toh: i);
        }
        Bitki("uzunot", (int)(52000 * k), 0, (x, z) => maske(x, z) * Kume(x, z, 83, .024f, .05f, .45f) * .42f, .7f, 1.25f);
    }

    static void YerDokusu(Func<float, float, float> maske, float cakil, float dal)
    {
        if (cakil > 0)
        {
            Bitki("cakil0", (int)(24000 * cakil), 0, (x, z) => maske(x, z) * (.12f + .5f * Kume(x, z, 71, .03f)), .7f, 1.4f, egimSon: 50);
            Bitki("cakil1", (int)(12000 * cakil), 0, (x, z) => maske(x, z) * (.06f + .4f * Kume(x, z, 74, .03f)), .6f, 1.3f, egimSon: 50);
        }
        if (dal > 0) Bitki("dalcik", (int)(4200 * dal), 0, maske, .7f, 1.5f);
    }

    // ================================================================== OVA
    public static void Ova()
    {
        float Yol(float x, float z) => Mathf.Abs(x - 14 * Mathf.Sin(z * .022f) - 6 * Mathf.Sin(z * .051f));
        float Ciftlik(float x, float z) => 1 - Y(20, 44, Uzaklik(x, z, -120, 16));
        float Tarla(float x, float z) => (Mathf.Abs(x + 128) < 27 && Mathf.Abs(z - 74) < 24 ? 1 : 0) + (Mathf.Abs(x + 136) < 22 && Mathf.Abs(z + 44) < 24 ? 1 : 0);
        float Yuk(float x, float z)
        {
            float r = Kose(x, z);
            float y = Fbm(x, z, .0065f, 4) * 6.5f + Fbm(x, z, .035f, 3, 9) * .7f;
            y += Tepe(x, z, -46, 62, 46, 12) + Tepe(x, z, 54, -58, 44, 11) + Tepe(x, z, 78, 40, 34, 6) + Tepe(x, z, -88, -36, 36, 6.5f);
            y = Mathf.Lerp(y, y * .25f + 1.0f, Mathf.Max(Ciftlik(x, z), Y(34, 22, Mathf.Max(Mathf.Abs(x + 128) - 5, Mathf.Abs(z - 74))) * .7f));
            y += Y(158, 232, r + Fbm(x, z, .02f, 3, 5) * 14) * 20;
            return y - (1 - Y(2.2f, 6.5f, Yol(x, z))) * .28f;
        }
        Basla(new Harita
        {
            ad = "Ova", yukseklik = Yuk, toh = 1, dag = 330, tepelik = 30, uzakOrman = .72f,
            boya = (x, z, y, eg, w) =>
            {
                float kuru = Y(-.10f, .45f, Fbm(x, z, .018f, 4, 21));
                w[Zemin.Cimen] = 1 - kuru * .55f;
                w[Zemin.KuruOt] = kuru * .55f;
                w.Boya(Zemin.Toprak, Y(.36f, .58f, Fbm(x, z, .06f, 3, 33)) * .75f);
                w.Boya(Zemin.Cakil, Y(20, 30, eg) * .7f);
                w.Boya(Zemin.Kaya, Y(27, 37, eg));
                float yo = Yol(x, z) + Fbm(x, z, .2f, 2, 3) * 1.1f;
                w.Boya(Zemin.Toprak, (1 - Y(2.6f, 5.0f, yo)) * .7f);
                w.Boya(Zemin.Yol, 1 - Y(1.5f, 3.2f, yo));
                w.Boya(Zemin.Tarla, Tarla(x, z));
            },
            uzunOt = (x, z) => Kume(x, z, 83, .02f) * .8f,
            otBoy = (x, z) => .5f + .16f * Fbm(x, z, .025f, 2, 88),
        });
        Kimlik("Yelkıran Ovası", 165, 0, "ortam_ova", new Color(.58f, .50f, .38f, .5f));
        Uslar(0, -84, 0, 84);
        H.otYogun = 1;
        float acik(float x, float z) => Mathf.Abs(x) < 105 && Mathf.Abs(z) < 118 ? 0 : 1;
        float serbest(float x, float z) => Y(2.8f, 4.5f, Yol(x, z)) * (1 - Tarla(x, z));

        OrduKampi(-2, -114, 0, 10, 3);
        OrduKampi(3, 114, 1, 190, 8);
        H.cephane = Cephane(Yk(9, -96), Yk(-8, 96));
        // batidaki ciftlik: iki ev, degirmen, orme cit, tarla duvarlari
        Ek("ev1", -122, 8, 70);
        Ek("ev0", -110, 27, 150);
        Ek("degirmen", -142, 36, 125);
        Ek("kuyu", -113, 14);
        Ek("odun", -117.5f, 1.5f, 160, 1, Carp.Kutu);
        Ek("araba", -108, 14, 200, 1, Carp.Kutu);
        Dolu(-118, 16, 20);
        Dolu(-142, 36, 7);
        Iz(-117, 16, 11);
        for (int i = 0; i < 9; i++) Ek("cit_dal", -101.5f, -6 + i * 3.05f, 90 + Mathf.Sin(i) * 3);
        for (int i = 0; i < 14; i++) Ek("tas_duvar", -100.5f, 50 + i * 3.0f, 90, 1);
        for (int i = 0; i < 10; i++) Ek("tas_duvar", -112.5f, -66 + i * 3.0f, 90, 1);
        for (int i = 0; i < 7; i++) Ek("saman", -106 + i % 3 * 1.5f, 38 + i / 3 * 1.2f, 10 * i, 1, Carp.Kutu);
        Bitki("basak", 110000, 0, (x, z) => Mathf.Abs(x + 128) < 26 && Mathf.Abs(z - 74) < 23 ? .55f : 0, .85f, 1.15f);
        for (int i = 0; i < 8; i++) Fizik(i % 2 == 0 ? "saman" : "fici", Yk(-70 + i * 21, Mathf.Sin(i * 2.3f) * 26, .1f), i * 40);
        for (int i = 0; i < 4; i++)
        {
            Ek("kazik", -9 + i * 6, -58, 180, 1, Carp.Yok);
            Ek("kazik", -9 + i * 6, 58, 0, 1, Carp.Yok);
        }
        KayaObek(60, 6, 1.9f, 3);
        KayaObek(-62, -12, 1.6f, 4);
        KayaObek(34, 44, 1.3f, 5);
        KayaObek(-30, -46, 1.2f, 6);

        // siluet: tepelerde tek tek meseler, kenarda koruluk
        foreach (var (x, z, o) in new[] { (-50f, 66f, 1.25f), (-41f, 58f, 1.0f), (58f, -62f, 1.2f), (49f, -52f, .95f), (82f, 44f, 1.1f), (-90f, -34f, 1.05f) }) TekAgac("mese0", x, z, o, .34f);
        Bitki("mese0", 2600, 4.2f, (x, z) => acik(x, z) * Kume(x, z, 4) * serbest(x, z), .85f, 1.3f, 3, .34f);
        Bitki("kayin0", 1700, 4, (x, z) => acik(x, z) * Kume(x, z, 5) * .8f * serbest(x, z), .8f, 1.2f, 2.7f, .30f);
        Bitki("hus0", 1500, 3, (x, z) => acik(x, z) * Kume(x, z, 6) * .6f * serbest(x, z), .8f, 1.15f, 1.8f, .18f);
        Bitki("ladin0", 1800, 3.4f, (x, z) => acik(x, z) * Y(166, 212, Kose(x, z)) * .75f, .8f, 1.25f, 2.2f, .22f);
        Bitki("cali0", 8500, .9f, (x, z) => (.30f * Kume(x, z, 11) + .012f) * serbest(x, z), .7f, 1.35f, .5f);
        Bitki("cali1", 3500, 1.3f, (x, z) => .24f * Kume(x, z, 12) * acik(x, z) * serbest(x, z), .7f, 1.2f, .8f);
        Kaya(40, (x, z) => (.04f + .5f * Kume(x, z, 15)) * serbest(x, z), .35f, 1.5f, 5);
        Cayir(serbest);
        YerDokusu((x, z) => 1 - Tarla(x, z), .8f, .15f);

        Isik(new OrtamAyar { saat = 10.2f, yon = 164, sis = .00145f, bulut = .47f, renk = new Vector3(5, 3, 6) });
        Tanitim(-34, -40, 9, 10, 20, 2);
        ZeminYaz();
        Ufuk();
        Bitir("Ova");
    }

    static void TekAgac(string ad, float x, float z, float o, float gov)
    {
        BitkiEkle(ad, new System.Collections.Generic.List<Vector4> { new Vector4(x, Yer(x, z) - .05f, z, o) });
        Govde(x, z, gov * o);
        Dolu(x, z, 3);
    }

    // ================================================================== GECIT
    public static void Gecit()
    {
        float Dar(float z) => 60 - 27 * Mathf.Exp(-Mathf.Pow((z - 34) / 17, 2)) - 25 * Mathf.Exp(-Mathf.Pow((z + 38) / 17, 2));
        float Eks(float z) => 15 * Mathf.Sin(z * .021f);
        float Der(float x) => 11 * Mathf.Sin(x * .034f) + 4 * Mathf.Sin(x * .09f);
        float YolX(float z) => Eks(z) * .8f + 5 * Mathf.Sin(z * .06f);
        float Ic(float x, float z) => Mathf.Abs(x - Eks(z)) - Dar(z);
        float Yuk(float x, float z)
        {
            float u = Mathf.Abs(x - Eks(z)) + Fbm(x, z, .03f, 3, 2) * 9, ya = Mathf.Max(0, u - Dar(z));
            float y = Mathf.Pow(ya, 1.16f) * .62f;
            y = y < 46 ? y : 46 + (y - 46) * .3f;
            // kaya basamaklari
            float bs = 9 + 3 * P(x, z, .012f, 31), ba = (y + 4 * P(x, z, .02f, 33)) / bs, kes = Mathf.Floor(ba) + Y(.25f, .95f, ba - Mathf.Floor(ba));
            y = Mathf.Lerp(y, kes * bs, Y(4, 12, y) * (.34f + .25f * P(x, z, .015f, 35)));
            y += Y(5, 18, y) * Fbm(x, z, .05f, 4, 37) * 4.5f;
            y += Fbm(x, z, .014f, 4, 4) * 4.4f + Fbm(x, z, .05f, 3, 6) * .9f + Mathf.Abs(z) * .035f;
            float d = Mathf.Abs(z - Der(x));
            y -= (1 - Y(2.5f, 10.5f, d)) * 2.5f * (1 - Y(10, 40, ya));
            return y + Tepe(x, z, -8, 70, 20, 4) + Tepe(x, z, 10, -72, 20, 4);
        }
        float yo(float x, float z) => Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3);
        Basla(new Harita
        {
            ad = "Gecit", boy = 440, taban = 14, tavan = 130, yukseklik = Yuk, toh = 2, dag = 460, karCizgi = 330, tepelik = 52, uzakOrman = .95f,
            uzakAgac = new[] { "ladin0", "ladin1", "cam0" }, uzakSayi = 6500, ormanTon = Rs(.20f, .26f, .16f),
            yesil1 = Rs(.300f, .375f, .165f), yesil2 = Rs(.375f, .425f, .195f),
            boya = (x, z, y, eg, w) =>
            {
                float ya = Ic(x, z), or = Y(-.25f, .25f, Fbm(x, z, .03f, 3, 13) + Mathf.Clamp(ya * .02f, -.2f, .5f));
                w[Zemin.Cimen] = 1 - or;
                w[Zemin.OrmanTabani] = or;
                w.Boya(Zemin.Toprak, Y(.30f, .6f, Fbm(x, z, .05f, 3, 35)) * .5f);
                w.Boya(Zemin.Cakil, Y(24, 34, eg) * .8f);
                w.Boya(Zemin.Kaya, Y(31, 41, eg));
                w.Boya(Zemin.Yol, (1 - Y(1.4f, 3.4f, yo(x, z))) * .92f);
                float d = Mathf.Abs(z - Der(x));
                w.Boya(Zemin.Cakil, (1 - Y(4, 9, d)) * (1 - Y(4, 20, ya)) * .85f);
                w.Boya(Zemin.Camur, (1 - Y(2.5f, 5.5f, d)) * (1 - Y(4, 20, ya)));
            },
            kuruluk = (x, z) => Y(.05f, .55f, Fbm(x, z, .02f, 4, 21)) * .35f,
        });
        Kimlik("Karaçam Geçidi", 142, 0, "ortam_orman", new Color(.42f, .36f, .28f, .45f));
        Uslar(Eks(-92), -92, Eks(92), 92);
        H.otYogun = .95f;
        OrduKampi(Eks(-118), -118, 0, 5, 4);
        OrduKampi(Eks(118), 118, 1, 185, 9);
        H.cephane = Cephane(Yk(Eks(-100) + 9, -101), Yk(Eks(100) - 9, 101));
        float yolsuz(float x, float z) => Y(3.5f, 8, Mathf.Abs(x - YolX(z)));
        float dereli(float x, float z) => Y(5, 8, Mathf.Abs(z - Der(x)));
        float us(float x, float z) => Y(20, 34, Mathf.Abs(Mathf.Abs(z) - 92));
        float ko(float x, float z, int s) => Y(.05f, .3f, Fbm(x, z, .045f, 2, s));

        // kopru: yolun dereyi gectigi yer
        var kop = E("kopru", new Vector3(YolX(0), Mathf.Min(Yer(YolX(0), -6.5f), Yer(YolX(0), 6.5f)) - .15f, Der(YolX(0))), 90, 1.25f);
        Dolu(kop.transform.position.x, kop.transform.position.z, 6);
        // vadi duvarina yaslanan kayaliklar
        var rs = new System.Random(5);
        for (int i = 0; i < 40; i++)
        {
            float z = -128 + i / 2 * 13.2f + (float)rs.NextDouble() * 5, s = i % 2 == 0 ? 1 : -1, x = Eks(z) + s * (Dar(z) + 6 + 9 * (float)rs.NextDouble());
            Ucurum("ucurum" + rs.Next(3), x, z, (s > 0 ? -90 : 90) + rs.Next(-25, 25), .9f + .7f * (float)rs.NextDouble());
        }
        KayaObek(Eks(12) - 20, 14, 2.0f, 11);
        KayaObek(Eks(-14) + 19, -16, 1.8f, 12);
        KayaObek(Eks(62) + 24, 60, 1.7f, 13);
        KayaObek(Eks(-64) - 25, -62, 1.7f, 14);
        Kaya(56, (x, z) => Ic(x, z) < 20 ? .20f * yolsuz(x, z) : .05f, .4f, 1.6f, 8);
        for (int i = 0; i < 9; i++)
        {
            float z = -60 + i * 15;
            Ek("kutuk", Eks(z) + (i % 2 == 0 ? 17 : -19), z, i * 53, 1.1f, Carp.Orgu, -.05f);
            Ek("govde_dip", Eks(z) + (i % 2 == 0 ? -23 : 24), z + 5, i * 31, 1.2f, Carp.Yok);
        }
        Bitki("ladin0", 9000, 2.6f, (x, z) => (Ic(x, z) > 0 ? .70f : .14f * ko(x, z, 41)) * yolsuz(x, z) * us(x, z) * dereli(x, z), .85f, 1.35f, 1.7f, .24f);
        Bitki("ladin1", 6000, 2.9f, (x, z) => (Ic(x, z) > 2 ? .62f : .05f * ko(x, z, 42)) * yolsuz(x, z) * us(x, z) * dereli(x, z), .8f, 1.2f, 1.9f, .26f);
        Bitki("cam0", 5000, 2.8f, (x, z) => (Ic(x, z) > -3 ? .42f : .11f * ko(x, z, 43)) * yolsuz(x, z) * us(x, z) * dereli(x, z), .8f, 1.25f, 1.9f, .22f);
        Bitki("ladin2", 3000, 1.8f, (x, z) => (Ic(x, z) > -5 ? .40f : .08f) * yolsuz(x, z) * us(x, z) * dereli(x, z), .6f, 1.1f, 1.1f, .16f);
        Bitki("guz0", 700, 3.6f, (x, z) => Ic(x, z) < 8 ? .22f * yolsuz(x, z) * us(x, z) * dereli(x, z) : .02f, .7f, 1.05f, 2.2f, .28f);
        Bitki("hus1", 900, 3, (x, z) => Ic(x, z) < 6 ? .20f * yolsuz(x, z) * us(x, z) * dereli(x, z) : 0, .75f, 1.1f, 1.8f, .16f);
        Bitki("kuru0", 420, 3, (x, z) => Ic(x, z) < 14 ? .12f * yolsuz(x, z) * us(x, z) * dereli(x, z) : .03f, .8f, 1.15f, 1.4f, .20f);
        Bitki("egrelti0", 60000, 0, (x, z) => (Ic(x, z) < 18 ? .55f * ko(x, z, 44) * yolsuz(x, z) : .14f) * dereli(x, z), .7f, 1.3f);
        Bitki("cali0", 8000, .6f, (x, z) => .20f * yolsuz(x, z) * dereli(x, z), .6f, 1.2f, .4f);
        Bitki("saz", 160000, 0, (x, z) => { float d = Mathf.Abs(z - Der(x)); return Ic(x, z) < 6 && d > 3.4f && d < 6.4f && Mathf.Abs(x - YolX(0)) > 6 ? .55f * Kume(x, z, 77, .05f, -.1f, .3f) : 0; }, .75f, 1.15f);
        Cayir((x, z) => (Ic(x, z) < 0 ? .7f : 0) * yolsuz(x, z) * dereli(x, z), .7f);
        YerDokusu((x, z) => Ic(x, z) < 25 ? 1 : .3f, 1, .8f);
        Huzme(70, (x, z) => Ic(x, z) < 6 && Ic(x, z) > -26 ? .6f : 0, 3);
        Dere("GecitDere", t => { float x = Mathf.Lerp(Eks(0) - 72, Eks(0) + 72, t); return new Vector2(x, Der(x)); }, 7.2f, .62f, 90, 0);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Orman, saat = 8.9f, yon = 287, sis = .0029f, yerSisi = .0036f, yerSisiKotu = 2, bulut = .55f, renk = new Vector3(2, -2, 7) });
        Tanitim(Eks(-24) + 3, -26, 9, Eks(40), 34, 4);
        ZeminYaz();
        Ufuk();
        Bitir("Gecit");
    }

    // ================================================================== ORMAN
    public static void Orman()
    {
        float YolX(float z) => 16 * Mathf.Sin(z * .026f + .6f) + 6 * Mathf.Sin(z * .07f);
        // acikliklar: usler, merkez meydani, iki kanat aciklik + aralarindaki patikalar
        float Aciklik(float x, float z)
        {
            float d = Uzaklik(x, z, 0, 0) - 36;
            d = Mathf.Min(d, Uzaklik(x, z, YolX(-84), -84) - 31);
            d = Mathf.Min(d, Uzaklik(x, z, YolX(84), 84) - 31);
            d = Mathf.Min(d, Uzaklik(x, z, -70, 24) - 21);
            d = Mathf.Min(d, Uzaklik(x, z, 72, -20) - 21);
            d = Mathf.Min(d, Mathf.Abs(x - YolX(z)) - 7);
            d = Mathf.Min(d, Cizgi(x, z, -20, -70, -70, 24, -26, 74) - 5);
            d = Mathf.Min(d, Cizgi(x, z, 22, -74, 72, -20, 24, 72) - 5);
            return d + Fbm(x, z, .06f, 3, 14) * 6;
        }
        float Yuk(float x, float z)
        {
            float a = Aciklik(x, z), y = Fbm(x, z, .010f, 4, 3) * 7 + Fbm(x, z, .045f, 3, 8) * 1.1f;
            y = Mathf.Lerp(y * .45f, y + 1.6f, Y(-6, 14, a));
            y += Tepe(x, z, -36, -30, 26, 6) + Tepe(x, z, 40, 36, 28, 6.5f) + Tepe(x, z, 4, 8, 20, 2.4f);
            return y + Y(140, 215, Kose(x, z) + Fbm(x, z, .02f, 3, 5) * 14) * 18;
        }
        Basla(new Harita
        {
            ad = "Orman", boy = 440, yukseklik = Yuk, toh = 3, dag = 250, uzakOrman = 1, uzakSayi = 6500, tepelik = 44,
            uzakAgac = new[] { "kayin0", "mese0", "ladin0", "ladin1" },
            yesil1 = Rs(.285f, .370f, .150f), yesil2 = Rs(.360f, .425f, .180f),
            boya = (x, z, y, eg, w) =>
            {
                float a = Aciklik(x, z), or = Y(-7, 5, a + Fbm(x, z, .08f, 2, 9) * 5);
                w[Zemin.Cimen] = 1 - or;
                w[Zemin.OrmanTabani] = or;
                w.Boya(Zemin.Toprak, Y(.28f, .6f, Fbm(x, z, .055f, 3, 35)) * .45f);
                w.Boya(Zemin.Kaya, Y(30, 40, eg));
                w.Boya(Zemin.Yol, (1 - Y(1.2f, 3.0f, Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3))) * .85f);
            },
            kuruluk = (x, z) => Y(.1f, .6f, Fbm(x, z, .02f, 4, 21)) * .25f,
            uzunOt = (x, z) => Y(-8, 0, Aciklik(x, z)) * .8f,
        });
        Kimlik("Gölgeli Orman", 140, 0, "ortam_orman", new Color(.40f, .33f, .24f, .42f));
        Uslar(YolX(-84), -84, YolX(84), 84);
        H.otYogun = 1;
        OrduKampi(YolX(-112), -112, 0, 10, 14);
        OrduKampi(YolX(112), 112, 1, 190, 19);
        H.cephane = Cephane(Yk(YolX(-96) + 9, -97), Yk(YolX(96) - 9, 97));
        float sik(float x, float z) => Y(-1.5f, 5, Aciklik(x, z));

        // merkez meydaninda yikik gozetleme ve kayalar: ortada tutulacak bir yer
        Ek("gozetleme", 13, 6, 20);
        Dolu(13, 6, 4);
        KayaObek(-13, -9, 2.0f, 21);
        KayaObek(-70, 30, 1.8f, 22);
        KayaObek(70, -27, 1.9f, 23);
        KayaObek(-31, -33, 1.5f, 24);
        KayaObek(36, 34, 1.6f, 25);
        for (int i = 0; i < 16; i++)
        {
            float a = i * 2.399f, d = 24 + i * 6.2f, x = Mathf.Sin(a) * d, z = Mathf.Cos(a) * d;
            Ek("kutuk", x, z, i * 47, 1.15f, Carp.Orgu, -.05f);
            Dolu(x, z, 2);
            Ek("govde_dip", x + 5, z - 3, i * 31, 1.25f, Carp.Yok);
        }
        Bitki("kayin0", 7000, 2.7f, (x, z) => sik(x, z) * (.35f + .5f * Kume(x, z, 31, .012f, -.2f, .3f)), .8f, 1.25f, 1.7f, .30f);
        Bitki("mese0", 4200, 2.9f, (x, z) => sik(x, z) * (.20f + .5f * Kume(x, z, 32, .012f, -.1f, .3f)), .85f, 1.25f, 2.0f, .34f);
        Bitki("ladin0", 4200, 2.5f, (x, z) => sik(x, z) * .75f * Kume(x, z, 33, .013f, .0f, .35f), .8f, 1.3f, 1.6f, .24f);
        Bitki("hus0", 2400, 2.4f, (x, z) => sik(x, z) * .5f * Kume(x, z, 34, .02f, .0f, .35f), .8f, 1.15f, 1.3f, .17f);
        Bitki("guz0", 900, 3, (x, z) => sik(x, z) * .22f, .75f, 1.1f, 1.8f, .28f);
        Bitki("ladin2", 1600, 1.7f, (x, z) => sik(x, z) * .26f, .5f, 1.0f, 1.0f, .15f);
        Bitki("mese1", 260, 5, (x, z) => (1 - sik(x, z)) * .10f * Y(9, 13, Mathf.Abs(x - YolX(z))) * Y(16, 26, Uzaklik(x, z, H.us0.position.x, H.us0.position.z)) * Y(16, 26, Uzaklik(x, z, H.us1.position.x, H.us1.position.z)), .8f, 1.1f, 2.4f, .32f);
        Bitki("egrelti0", 90000, 0, (x, z) => sik(x, z) * .55f * Kume(x, z, 44, .04f, -.15f, .25f), .7f, 1.35f);
        Bitki("egrelti1", 40000, 0, (x, z) => sik(x, z) * .4f, .7f, 1.2f);
        Bitki("cali0", 13000, .6f, (x, z) => .10f + .28f * Y(-6, 0, Aciklik(x, z)) * (1 - sik(x, z)), .6f, 1.25f, .4f);
        Kaya(44, (x, z) => .12f * Y(4, 9, Mathf.Abs(x - YolX(z))), .35f, 1.3f, 8);
        Cayir((x, z) => 1 - sik(x, z), .9f);
        YerDokusu((x, z) => .7f, .4f, 1.4f);
        Huzme(130, (x, z) => { float a = Aciklik(x, z); return a > -7 && a < 12 ? .8f : 0; }, 4);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Orman, saat = 9.6f, yon = 120, sis = .0026f, yerSisi = .0045f, yerSisiKotu = 1, bulut = .40f, renk = new Vector3(5, 2, 8) });
        Tanitim(YolX(-46), -46, 5, 6, 4, 4);
        ZeminYaz();
        Ufuk();
        Bitir("Orman");
    }

    // ================================================================== BOZKIR
    public static void Bozkir()
    {
        (float x, float z, float r, float h)[] kurgan = { (-44, 26, 19, 7.5f), (50, -22, 21, 8.5f), (6, 2, 13, 4.2f), (-74, -52, 16, 6), (82, 58, 18, 6.5f) };
        // kuru dere yatagi: capraz, siper verir
        float Yatak(float x, float z) => Mathf.Abs(z - (.42f * x + 34 + 12 * Mathf.Sin(x * .035f)));
        float Yatak2(float x, float z) => Mathf.Abs(z - (.42f * x - 38 + 10 * Mathf.Sin(x * .04f + 2)));
        float YolX(float z) => 10 * Mathf.Sin(z * .018f + 1) - 12;
        float Yuk(float x, float z)
        {
            float y = Fbm(x, z, .0055f, 4, 2) * 5.5f + Fbm(x, z, .03f, 3, 9) * .5f;
            foreach (var k in kurgan)
            {
                float d = Uzaklik(x, z, k.x, k.z) / k.r;
                y += k.h * (1 - Y(.12f, 1.05f, d));
            }
            y -= (1 - Y(1.5f, 7.5f, Yatak(x, z))) * 2.0f + (1 - Y(1.5f, 7, Yatak2(x, z))) * 1.7f;
            return y + Y(170, 235, Kose(x, z) + Fbm(x, z, .015f, 3, 5) * 18) * 7;
        }
        Basla(new Harita
        {
            ad = "Bozkir", yukseklik = Yuk, toh = 4, dag = 200, karCizgi = 520, uzakOrman = .10f, uzakSayi = 260, tepelik = 24,
            uzakAgac = new[] { "mese1" }, kayaTon = Rs(1.08f, .95f, .80f), toprakTon = Rs(1.02f, 1.02f, .98f), ormanTon = Rs(.36f, .33f, .20f),
            yesil1 = Rs(.480f, .475f, .280f), yesil2 = Rs(.565f, .530f, .330f), kuru = Rs(.640f, .585f, .400f),
            boya = (x, z, y, eg, w) =>
            {
                float b = Y(-.20f, .35f, Fbm(x, z, .022f, 4, 21));
                w[Zemin.KuruOt] = 1 - b * .75f;
                w[Zemin.Bozkir] = b * .75f;
                w.Boya(Zemin.Cakil, Y(.34f, .58f, Fbm(x, z, .045f, 3, 37)) * .6f);
                w.Boya(Zemin.Kaya, Y(31, 41, eg));
                w.Boya(Zemin.Cakil, (1 - Y(1.2f, 4.2f, Mathf.Min(Yatak(x, z), Yatak2(x, z)))) * .85f);
                w.Boya(Zemin.Yol, (1 - Y(1.4f, 3.4f, Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3))) * .85f);
            },
            kuruluk = (x, z) => .30f + .45f * Y(-.1f, .5f, Fbm(x, z, .016f, 4, 23)),
            otBoy = (x, z) => .52f + .2f * Fbm(x, z, .02f, 2, 88),
            uzunOt = (x, z) => Kume(x, z, 83, .018f, -.1f, .35f),
        });
        Kimlik("Sarıyel Bozkırı", 165, 0, "ortam_bozkir", new Color(.70f, .58f, .42f, .62f));
        Uslar(0, -86, 0, 86);
        H.otYogun = .82f;
        H.cimBoy = .36f;
        OrduKampi(-3, -116, 0, 8, 24);
        OrduKampi(4, 116, 1, 188, 29);
        H.cephane = Cephane(Yk(10, -98), Yk(-9, 98));
        // kurganlar: tepede balballar, etekte tas halka
        int n = 0;
        foreach (var k in kurgan)
        {
            Ek("balbal" + n % 2, k.x, k.z, 160 + n * 40, 1.15f, Carp.Kutu, -.1f);
            Dolu(k.x, k.z, 3);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2 / 14 + n, d = k.r * 1.02f;
                if ((i * 7 + n) % 5 == 0) continue;
                KayaKoy("kaya" + (i + n) % 4, k.x + Mathf.Sin(a) * d, k.z + Mathf.Cos(a) * d, i * 57, .42f + .25f * ((i * 13 + n) % 4) / 4f);
            }
            n++;
        }
        KayaObek(-26, -34, 2.2f, 31);
        KayaObek(30, 40, 2.4f, 32);
        KayaObek(-92, 10, 2.6f, 33);
        KayaObek(98, 12, 2.5f, 34);
        Ucurum("ucurum1", -128, 60, 70, 1.3f);
        Ucurum("ucurum0", -122, 72, 40, 1.1f);
        Ucurum("ucurum1", 126, -66, 250, 1.4f);
        Ucurum("ucurum2", 119, -76, 280, 1.0f);
        Ek("yurt_A", -118, -20, 80);
        Ek("yurt_A", -124, -11, 110);
        Ek("araba", -112, -14, 40, 1, Carp.Kutu);
        Dolu(-119, -15, 11);
        float yolsuz(float x, float z) => Y(2.8f, 5, Mathf.Abs(x - YolX(z)));
        Kaya(70, (x, z) => (.05f + .5f * Kume(x, z, 15, .02f)) * yolsuz(x, z), .3f, 1.5f, 8);
        Bitki("mese1", 700, 7, (x, z) => Kose(x, z) > 112 ? .10f + .3f * Kume(x, z, 4) : 0, .7f, 1.05f, 4, .32f);
        Bitki("kuru0", 300, 6, (x, z) => Kose(x, z) > 70 ? .08f : .012f, .7f, 1.0f, 2, .20f);
        Bitki("kizil0", 24000, .5f, (x, z) => (.04f + .30f * Kume(x, z, 11, .02f)) * yolsuz(x, z), .6f, 1.35f, .4f);
        Bitki("diken0", 9000, .6f, (x, z) => .10f * yolsuz(x, z) + .3f * (1 - Y(3, 8, Yatak(x, z))) * yolsuz(x, z), .5f, 1.1f, .4f);
        Bitki("sorguc", 110000, 0, (x, z) => (.05f + .42f * Kume(x, z, 83, .018f, -.05f, .35f)) * yolsuz(x, z), .7f, 1.3f);
        Bitki("gelincik", 60000, 0, (x, z) => .5f * Kume(x, z, 65, .03f, .25f, .5f) * yolsuz(x, z), .7f, 1.1f);
        YerDokusu((x, z) => 1, 1.3f, 0);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Bozkir, saat = 16.9f, yon = 74, sis = .00125f, bulut = .34f, renk = new Vector3(2, -4, 6) });
        Tanitim(-30, -46, 6, 10, 10, 3);
        ZeminYaz();
        Ufuk();
        Bitir("Bozkir");
    }

    // ================================================================== KAR
    public static void Kar()
    {
        float DereZ(float x) => -.30f * x + 9 * Mathf.Sin(x * .045f);
        float YolX(float z) => 9 * Mathf.Sin(z * .024f + .4f) + 4;
        float Ham(float x, float z) => Fbm(x, z, .0075f, 4, 6) * 7 + Fbm(x, z, .04f, 3, 9) * .6f
            + Tepe(x, z, -56, -34, 34, 9) + Tepe(x, z, 58, 34, 36, 10) + Tepe(x, z, 40, -66, 26, 5) + Tepe(x, z, -44, 66, 28, 5.5f);
        float Yuk(float x, float z)
        {
            float y = Ham(x, z);
            // dere yatagi enine dumduz: buz iki kiyiya da basamaksiz oturur. kiyilar buzdan yukarida, sonra yamaca karisir
            float eg = -.30f + .405f * Mathf.Cos(x * .045f), f = z - DereZ(x), u = Mathf.Abs(f) / Mathf.Sqrt(1 + eg * eg);
            if (u < 26)
            {
                float xm = x + f * eg / (1 + eg * eg), dip = 0;
                for (int i = -2; i <= 2; i++) dip += Ham(xm + i * 5, DereZ(xm + i * 5)) / 5;
                float kiyi = Mathf.Lerp(dip - 2.3f, dip - 1.0f, Y(4.2f, 8.4f, u));
                y = Mathf.Lerp(kiyi, y, Y(7.6f, 25, u));
            }
            return y + Y(150, 225, Kose(x, z) + Fbm(x, z, .02f, 3, 5) * 14) * 24;
        }
        Basla(new Harita
        {
            ad = "Kar", boy = 450, yukseklik = Yuk, toh = 5, dag = 430, karCizgi = -200, uzakOrman = .75f, uzakSayi = 5200, tepelik = 40,
            uzakAgac = new[] { "ladin0", "ladin1", "ladin2" }, ormanTon = Rs(.24f, .29f, .24f), kayaTon = Rs(.82f, .86f, .92f),
            yesil1 = Rs(.470f, .450f, .300f), yesil2 = Rs(.540f, .500f, .340f),
            boya = (x, z, y, eg, w) =>
            {
                w[Zemin.Kar] = 1;
                w.Boya(Zemin.KuruOt, Y(.12f, .45f, Fbm(x, z, .05f, 3, 33)) * .75f);
                w.Boya(Zemin.Cakil, Y(.30f, .55f, Fbm(x, z, .045f, 3, 39)) * .5f);
                w.Boya(Zemin.Kaya, Y(26, 36, eg) * .95f);
                w.Boya(Zemin.Toprak, (1 - Y(1.2f, 4.0f, Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3))) * .85f);
                w.Boya(Zemin.Cakil, (1 - Y(6, 9, Mathf.Abs(z - DereZ(x)))) * Y(3.5f, 6, Mathf.Abs(z - DereZ(x))) * .45f);
            },
            kuruluk = (x, z) => .75f,
        });
        Kimlik("Akkuzgun Karı", 155, 0, "ortam_kar", new Color(.92f, .95f, 1, .6f));
        Uslar(YolX(-86), -86, YolX(86), 86);
        H.otYogun = .8f;
        H.cimBoy = .30f;
        OrduKampi(YolX(-114), -114, 0, 6, 34);
        OrduKampi(YolX(114), 114, 1, 186, 39);
        H.cephane = Cephane(Yk(YolX(-97) + 9, -98), Yk(YolX(97) - 9, 98));
        float dx = YolX(DereZ(4)), dz = DereZ(dx);
        Dere("KarDere", t => { float x = Mathf.Lerp(-170, 170, t); return new Vector2(x, DereZ(x)); }, 8.2f, .75f, 110, 1);
        var kop = E("kopru", new Vector3(dx, Mathf.Min(Yer(dx - 2, dz - 8), Yer(dx + 2, dz + 8)) - .2f, dz), 90 + 17, 1.55f);
        Dolu(kop.transform.position.x, kop.transform.position.z, 8);
        float yolsuz(float x, float z) => Y(3, 7, Mathf.Abs(x - YolX(z)));
        float buzsuz(float x, float z) => Y(8, 10, Mathf.Abs(z - DereZ(x)));
        float us(float x, float z) => Y(24, 38, Mathf.Abs(Mathf.Abs(z) - 86));
        KayaObek(-52, -28, 2.3f, 41);
        KayaObek(55, 28, 2.4f, 42);
        KayaObek(-22, 30, 1.7f, 43);
        KayaObek(28, -34, 1.7f, 44);
        Ucurum("ucurum0", -66, -44, 60, 1.2f);
        Ucurum("ucurum2", 68, 46, 240, 1.2f);
        for (int i = 0; i < 10; i++) Ek("kutuk", Mathf.Sin(i * 2.4f) * (30 + i * 8), Mathf.Cos(i * 2.4f) * (30 + i * 8), i * 47, 1.1f, Carp.Orgu, -.08f);
        Bitki("ladin0", 9000, 2.8f, (x, z) => (Kose(x, z) > 100 ? .60f : .42f * Kume(x, z, 41, .025f, -.1f, .3f)) * yolsuz(x, z) * buzsuz(x, z) * us(x, z), .8f, 1.3f, 1.9f, .24f);
        Bitki("ladin1", 2600, 3.2f, (x, z) => (Kose(x, z) > 104 ? .5f : .07f * Kume(x, z, 42, .025f)) * yolsuz(x, z) * buzsuz(x, z) * us(x, z), .75f, 1.15f, 2.1f, .26f);
        Bitki("ladin2", 5200, 1.8f, (x, z) => (Kose(x, z) > 90 ? .4f : .22f * Kume(x, z, 43, .03f)) * yolsuz(x, z) * buzsuz(x, z) * us(x, z), .5f, 1.0f, 1.1f, .16f);
        Bitki("kuru0", 500, 4, (x, z) => .14f * yolsuz(x, z) * buzsuz(x, z) * us(x, z), .7f, 1.1f, 1.6f, .20f);
        Bitki("diken0", 14000, .6f, (x, z) => .30f * Kume(x, z, 11, .02f, -.1f, .35f) * yolsuz(x, z) * buzsuz(x, z), .5f, 1.1f, .4f);
        Kaya(95, (x, z) => .16f * yolsuz(x, z) * buzsuz(x, z), .35f, 1.7f, 8);
        Bitki("saz", 90000, 0, (x, z) => { float d = Mathf.Abs(z - DereZ(x)); return d > 7.5f && d < 10f ? .35f * Kume(x, z, 77, .05f, -.1f, .3f) : 0; }, .6f, .95f);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Kar, saat = 8.4f, yon = 150, kar = .80f, sis = .0023f, yerSisi = .0016f, bulut = .46f, renk = new Vector3(-3, -2, 7) });
        Tanitim(YolX(-40) - 8, -44, 6, 4, 10, 2);
        ZeminYaz();
        Ufuk();
        Bitir("Kar");
    }

    // ================================================================== DAG
    public static void Dag()
    {
        // doguya yukselen yamac, batiya inen ucurum; arada 60-90 m genislikte egimli sirt
        float Sirt(float z) => 9 * Mathf.Sin(z * .028f) + 5 * Mathf.Sin(z * .061f + 1);
        float Dogu(float z) => 40 + 11 * Mathf.Sin(z * .033f + 2);
        float Bati(float z) => 42 + 9 * Mathf.Sin(z * .040f + .7f);
        float YolX(float z) => Sirt(z) + 8 * Mathf.Sin(z * .045f);
        float Yuk(float x, float z)
        {
            float q = x - Sirt(z), b = Fbm(x, z, .035f, 3, 2) * 7;
            float y = z * .072f + Fbm(x, z, .012f, 4, 4) * 4 + Fbm(x, z, .05f, 3, 6) * .8f;
            float d = Mathf.Max(0, q + b - Dogu(z)), t = Mathf.Max(0, -q + b - Bati(z));
            float yu = Mathf.Pow(d, 1.12f) * .85f;
            float bs = 8f + 3 * P(x, z, .012f, 31), ba = (yu + 4 * P(x, z, .02f, 33)) / bs, kes = Mathf.Floor(ba) + Y(.2f, .95f, ba - Mathf.Floor(ba));
            yu = Mathf.Lerp(yu, kes * bs, Y(3, 9, yu) * (.30f + .25f * P(x, z, .015f, 35)));
            yu += Y(4, 16, yu) * Fbm(x, z, .05f, 4, 37) * 5;
            y += Mathf.Min(yu, 62 + yu * .12f);
            y -= Mathf.Min(Mathf.Pow(t, 1.1f) * .72f, 34 + t * .05f);
            // cepheler: iki alcak set ve ortada tumsek
            y += Tepe(x, z, Sirt(24) - 16, 24, 15, 3.6f) + Tepe(x, z, Sirt(-22) + 17, -22, 15, 3.4f) + Tepe(x, z, Sirt(4), 4, 13, 2.2f);
            return y;
        }
        Basla(new Harita
        {
            ad = "Dag", boy = 440, taban = 64, tavan = 190, yukseklik = Yuk, toh = 6, dag = 430, karCizgi = 210, uzakOrman = .55f, uzakSayi = 3800, tepelik = 90,
            uzakAgac = new[] { "ladin0", "cam0", "ladin1" }, ormanTon = Rs(.20f, .25f, .17f), kayaTon = Rs(.92f, .94f, .98f),
            yesil1 = Rs(.305f, .405f, .205f), yesil2 = Rs(.375f, .445f, .255f), kuru = Rs(.540f, .525f, .360f),
            boya = (x, z, y, eg, w) =>
            {
                float k = Y(-.05f, .45f, Fbm(x, z, .025f, 4, 21));
                w[Zemin.Cimen] = 1 - k * .55f;
                w[Zemin.KuruOt] = k * .55f;
                w.Boya(Zemin.Cakil, Mathf.Max(Y(.18f, .5f, Fbm(x, z, .04f, 3, 37)) * .75f, Y(19, 29, eg) * .85f));
                w.Boya(Zemin.Kaya, Y(28, 38, eg));
                w.Boya(Zemin.Yol, (1 - Y(1.1f, 2.9f, Mathf.Abs(x - YolX(z)) + Fbm(x, z, .2f, 2, 3))) * .8f);
                w.Boya(Zemin.Kar, Y(34, 60, y + Fbm(x, z, .03f, 4, 41) * 26) * (1 - Y(30, 42, eg) * .85f));
            },
            kuruluk = (x, z) => .05f + .3f * Y(-.05f, .5f, Fbm(x, z, .02f, 4, 23)),
            otBoy = (x, z) => .42f + .12f * Fbm(x, z, .03f, 2, 88),
        });
        Kimlik("Kartalkaya Sırtı", 140, 0, "ortam_ova", new Color(.58f, .56f, .52f, .42f));
        Uslar(Sirt(-88), -88, Sirt(88), 88);
        H.otYogun = .8f;
        H.cimBoy = .24f;
        OrduKampi(Sirt(-114), -114, 0, 6, 44);
        OrduKampi(Sirt(114), 114, 1, 186, 49);
        H.cephane = Cephane(Yk(Sirt(-98) + 10, -99), Yk(Sirt(98) - 10, 99));
        float ic(float x, float z) => Mathf.Max(x - Sirt(z) - Dogu(z), -(x - Sirt(z)) - Bati(z));
        float yolsuz(float x, float z) => Y(3, 7, Mathf.Abs(x - YolX(z)));
        float us(float x, float z) => Y(22, 36, Mathf.Abs(Mathf.Abs(z) - 88));
        var rs = new System.Random(6);
        float R() => (float)rs.NextDouble();
        for (int i = 0; i < 22; i++)
        {
            float z = -132 + i * 12.6f + R() * 5;
            Ucurum("ucurum" + rs.Next(3), Sirt(z) + Dogu(z) + 5 + 7 * R(), z, -90 + rs.Next(-28, 28), 1.0f + .9f * R());
            if (i % 2 == 0) Ucurum("ucurum" + rs.Next(3), Sirt(z) - Bati(z) - 5 - 5 * R(), z, 90 + rs.Next(-28, 28), .8f + .6f * R(), -2);
        }
        KayaObek(Sirt(14) + 20, 14, 2.4f, 51);
        KayaObek(Sirt(-12) - 19, -12, 2.3f, 52);
        KayaObek(Sirt(44) + 8, 44, 1.9f, 53);
        KayaObek(Sirt(-46) - 7, -46, 1.9f, 54);
        KayaObek(Sirt(2) - 30, 4, 1.7f, 55);
        KayaObek(Sirt(-2) + 31, -4, 1.7f, 56);
        Kaya(120, (x, z) => (ic(x, z) < 8 ? .22f : .10f) * yolsuz(x, z), .3f, 1.7f, 8);
        Bitki("cam0", 4200, 3, (x, z) => (ic(x, z) > -4 ? .34f : .09f * Kume(x, z, 41, .03f)) * yolsuz(x, z) * us(x, z) * (1 - Y(34, 48, Yer(x, z))), .65f, 1.1f, 1.8f, .22f);
        Bitki("cam1", 2600, 2.6f, (x, z) => (ic(x, z) > -8 ? .24f : .08f * Kume(x, z, 42, .03f)) * yolsuz(x, z) * us(x, z) * (1 - Y(40, 56, Yer(x, z))), .6f, 1.05f, 1.6f, .20f);
        Bitki("ladin2", 3400, 2, (x, z) => (ic(x, z) > -2 ? .30f : .04f) * yolsuz(x, z) * us(x, z), .5f, 1.05f, 1.2f, .16f);
        Bitki("kuru0", 420, 3, (x, z) => .10f * yolsuz(x, z) * us(x, z), .6f, 1.0f, 1.4f, .20f);
        Bitki("kizil0", 14000, .5f, (x, z) => .16f * yolsuz(x, z), .5f, 1.1f, .4f);
        Cayir((x, z) => ic(x, z) < 0 ? .5f * yolsuz(x, z) : 0, .5f);
        YerDokusu((x, z) => 1, 1.6f, .1f);

        Isik(new OrtamAyar { iklim = OrtamAyar.Iklim.Dag, saat = 8.2f, yon = 196, sis = .0017f, yerSisi = .0040f, yerSisiKotu = -30, bulut = .50f, kar = .10f, renk = new Vector3(-2, 0, 9) });
        Tanitim(Sirt(-44) + 12, -46, 6, Sirt(20), 20, 3);
        ZeminYaz();
        Ufuk();
        Bitir("Dag");
    }
}
