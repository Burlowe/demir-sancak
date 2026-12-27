using UnityEngine;

/// <summary>Isik, gok ve havanin sayisal durumu. Saat anahtar karelerinden hesaplanir, hava ustune islenir; iki durum arasinda gecilebilir.</summary>
public struct OrtamDurum
{
    public Vector3 isikYon, gunesYon, ayYon;       // isigin geldigi yonler
    public Color isik, tepe, ufuk, ufukGunes, gunesRenk, bulutIsik, bulutOrtam, ortamUst, ortamYan, ortamAlt;
    public float isikGuc, golgeGuc, gece, bulut, bulutYogun, tavan, ince, hale;
    public float sis, yerSisi, sisKot, azamiSis, islak, yagmur, karYagisi, kar, ruzgar, bulutGolge;
    public float pozlama, karsitlik, doygunluk, sicaklik, isilti;

    struct An { public float saat; public Color isik; public float guc; public Color tepe, ufuk, ufukG, ust, yan, alt; public float poz; }

    static Color R(float r, float g, float b) => new Color(r, g, b, 1);

    // Dogrusal renkler. Saatler: gece, tan, gun dogumu, sabah, ogle, ikindi, gun batimi, alacakaranlik, gece
    static readonly An[] anlar =
    {
        new An { saat = 0,     isik = R(.42f, .56f, .90f), guc = 1.05f, tepe = R(.006f, .011f, .032f), ufuk = R(.030f, .046f, .088f), ufukG = R(.040f, .058f, .105f), ust = R(.147f, .205f, .388f), yan = R(.101f, .133f, .226f), alt = R(.053f, .062f, .087f), poz = .85f },
        new An { saat = 4.6f,  isik = R(.42f, .56f, .90f), guc = .95f, tepe = R(.008f, .015f, .042f), ufuk = R(.040f, .058f, .105f), ufukG = R(.095f, .082f, .110f), ust = R(.152f, .213f, .395f), yan = R(.111f, .143f, .232f), alt = R(.055f, .065f, .088f), poz = .85f },
        new An { saat = 5.7f,  isik = R(1.0f, .50f, .27f), guc = 1.10f, tepe = R(.040f, .072f, .190f), ufuk = R(.260f, .260f, .340f), ufukG = R(.900f, .410f, .200f), ust = R(.402f, .485f, .791f), yan = R(.450f, .402f, .472f), alt = R(.163f, .153f, .158f), poz = .60f },
        new An { saat = 6.9f,  isik = R(1.0f, .66f, .38f), guc = 2.30f, tepe = R(.080f, .165f, .400f), ufuk = R(.430f, .470f, .540f), ufukG = R(1.05f, .640f, .350f), ust = R(.510f, .656f, .980f), yan = R(.568f, .539f, .549f), alt = R(.225f, .203f, .176f), poz = .40f },
        new An { saat = 9,     isik = R(1.0f, .85f, .66f), guc = 2.55f, tepe = R(.090f, .220f, .520f), ufuk = R(.440f, .560f, .700f), ufukG = R(.780f, .730f, .640f), ust = R(.525f, .700f, 1.032f), yan = R(.525f, .569f, .604f), alt = R(.231f, .221f, .171f), poz = .22f },
        new An { saat = 13,    isik = R(1.0f, .93f, .82f), guc = 2.90f, tepe = R(.085f, .220f, .560f), ufuk = R(.430f, .580f, .760f), ufukG = R(.600f, .680f, .760f), ust = R(.560f, .752f, 1.085f), yan = R(.542f, .604f, .647f), alt = R(.252f, .241f, .181f), poz = .18f },
        new An { saat = 16.6f, isik = R(1.0f, .82f, .58f), guc = 2.55f, tepe = R(.088f, .205f, .480f), ufuk = R(.450f, .540f, .650f), ufukG = R(.880f, .720f, .510f), ust = R(.525f, .674f, .980f), yan = R(.542f, .551f, .560f), alt = R(.241f, .217f, .169f), poz = .22f },
        new An { saat = 18.8f, isik = R(1.0f, .55f, .26f), guc = 2.40f, tepe = R(.075f, .120f, .320f), ufuk = R(.420f, .380f, .430f), ufukG = R(1.15f, .520f, .210f), ust = R(.517f, .568f, .867f), yan = R(.619f, .496f, .496f), alt = R(.249f, .199f, .171f), poz = .42f },
        new An { saat = 20,    isik = R(.95f, .40f, .22f), guc = 1.15f, tepe = R(.026f, .040f, .125f), ufuk = R(.175f, .155f, .225f), ufukG = R(.720f, .270f, .135f), ust = R(.331f, .368f, .660f), yan = R(.342f, .291f, .381f), alt = R(.135f, .123f, .141f), poz = .66f },
        new An { saat = 21.2f, isik = R(.42f, .56f, .90f), guc = .95f, tepe = R(.008f, .014f, .042f), ufuk = R(.040f, .056f, .102f), ufukG = R(.090f, .072f, .105f), ust = R(.150f, .207f, .386f), yan = R(.105f, .138f, .226f), alt = R(.054f, .063f, .086f), poz = .85f },
        new An { saat = 24,    isik = R(.42f, .56f, .90f), guc = 1.05f, tepe = R(.006f, .011f, .032f), ufuk = R(.030f, .046f, .088f), ufukG = R(.040f, .058f, .105f), ust = R(.147f, .205f, .388f), yan = R(.101f, .133f, .226f), alt = R(.053f, .062f, .087f), poz = .85f },
    };

    const float DOGUS = 5.1f, BATIS = 20.7f;

    /// <summary>tema: yilbasi temasi acik (acik/bulutlu havada hafif kar yagar, isik alcak ve sicaktir).</summary>
    public static OrtamDurum Hesapla(OrtamAyar a, int hava, float saat, bool tema)
    {
        var d = Saatten(a, saat);
        bool temaKar = tema && hava <= 1;
        d.kar = Mathf.Max(a.kar, tema ? Yilbasi.KarOrtu : 0);
        d.bulut = a.bulut;
        d.bulutYogun = 1;
        d.ince = .34f;
        d.hale = 1;
        d.golgeGuc = .94f;
        d.sis = a.sis;
        d.yerSisi = a.yerSisi;
        d.sisKot = a.yerSisiKotu;
        d.azamiSis = Mathf.Lerp(.76f, .88f, d.gece);
        d.ruzgar = a.iklim == OrtamAyar.Iklim.Bozkir ? 1.35f : a.iklim == OrtamAyar.Iklim.Dag ? 1.25f : .9f;
        d.bulutGolge = .42f * (1 - d.gece);
        d.sicaklik = a.renk.x;
        d.doygunluk = a.renk.y;
        d.karsitlik = a.renk.z;
        d.isilti = .30f;
        d.doygunluk -= 26 * d.gece;          // ay isiginda renkler soner
        if (temaKar) TemaIsle(ref d, hava);
        else if (hava == 1) Kapat(ref d, .55f, .20f);
        else if (hava == 2) Yagmur(ref d);
        else if (hava == 3) Sis(ref d);
        else if (hava == 4) Kar(ref d);
        if (d.kar > .3f)
        {
            // kar yerden isik yansitir; pozlamayi biraz kis ki savas okunsun
            d.ortamAlt = Color.Lerp(d.ortamAlt, d.ortamUst * .85f, .55f * d.kar);
            d.pozlama -= .52f * d.kar;
            d.bulutGolge *= .7f;
        }
        return d;
    }

    static OrtamDurum Saatten(OrtamAyar a, float saat)
    {
        int i = 0;
        while (i < anlar.Length - 2 && anlar[i + 1].saat <= saat) i++;
        An p = anlar[i], q = anlar[i + 1];
        float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(p.saat, q.saat, saat));
        var d = new OrtamDurum
        {
            isik = Color.Lerp(p.isik, q.isik, t),
            isikGuc = Mathf.Lerp(p.guc, q.guc, t),
            tepe = Color.Lerp(p.tepe, q.tepe, t),
            ufuk = Color.Lerp(p.ufuk, q.ufuk, t),
            ufukGunes = Color.Lerp(p.ufukG, q.ufukG, t),
            ortamUst = Color.Lerp(p.ust, q.ust, t),
            ortamYan = Color.Lerp(p.yan, q.yan, t),
            ortamAlt = Color.Lerp(p.alt, q.alt, t),
            pozlama = Mathf.Lerp(p.poz, q.poz, t),
        };
        float g = Mathf.InverseLerp(DOGUS, BATIS, saat);
        float yuk = Mathf.Sin(Mathf.Clamp01(g) * Mathf.PI) * 52, az = Mathf.Lerp(-100, 100, g) + a.yon;
        d.gunesYon = Yon(saat < DOGUS || saat > BATIS ? -12 : Mathf.Max(yuk, 1.5f), az);
        float gs = saat > 12 ? saat - 20.5f : saat + 3.5f;      // 0..8 gece ilerleyisi
        d.ayYon = Yon(38 + 10 * Mathf.Sin(Mathf.Clamp01(gs / 8) * Mathf.PI), a.yon - 62 + gs * 9);
        d.gece = Mathf.Max(Mathf.InverseLerp(6.0f, 4.9f, saat), Mathf.InverseLerp(20.0f, 21.1f, saat));
        bool ay = saat < DOGUS + .15f || saat > BATIS - .15f;
        d.isikYon = ay ? d.ayYon : Yon(Mathf.Max(yuk, 8.5f), az);
        d.gunesRenk = d.isik * Mathf.Lerp(1.15f, .75f, Mathf.Clamp01(yuk / 40));
        d.bulutIsik = d.isik * Mathf.Lerp(.35f, 1.0f, Mathf.Clamp01(d.isikGuc / 2.6f));
        if (d.gece > 0) d.bulutIsik = Color.Lerp(d.bulutIsik, R(.060f, .078f, .125f), d.gece);
        d.bulutOrtam = Color.Lerp(d.ufuk, d.tepe, .30f) * 1.05f;
        return d;
    }

    static Vector3 Yon(float yukseklik, float azimut) => Quaternion.Euler(-yukseklik, azimut, 0) * Vector3.forward;

    static Color Gri(Color c, float k)
    {
        float l = c.r * .3f + c.g * .59f + c.b * .11f;
        return Color.Lerp(c, new Color(l, l * 1.01f, l * 1.04f, 1), k);
    }

    /// <summary>Kapali gok: k orani kadar gunes keser, renkleri solgunlastirir.</summary>
    static void Kapat(ref OrtamDurum d, float k, float tavan)
    {
        d.isikGuc *= 1 - .52f * k;
        d.isik = Gri(d.isik, k * .55f);
        d.golgeGuc = Mathf.Lerp(d.golgeGuc, .62f, k);
        d.tepe = Color.Lerp(d.tepe, Gri(d.ufuk, .6f) * .62f, k * .75f);
        d.ufuk = Gri(d.ufuk, k * .7f) * (1 - .12f * k);
        d.ufukGunes = Color.Lerp(d.ufukGunes, d.ufuk * 1.12f, k * .75f);
        d.ortamUst = Gri(d.ortamUst, k * .5f) * (1 + .20f * k);
        d.ortamYan = Gri(d.ortamYan, k * .5f) * (1 + .22f * k);
        d.bulut = Mathf.Lerp(d.bulut, .80f, k);
        d.bulutIsik = Gri(d.bulutIsik, k * .5f) * (1 - .25f * k);
        d.bulutOrtam = Gri(Color.Lerp(d.bulutOrtam, d.ufuk * .72f, k), k * .5f);
        d.tavan = tavan;
        d.hale *= 1 - .6f * k;
        d.gunesRenk *= 1 - .4f * k;
        d.bulutGolge *= 1 - k * .5f;
        d.doygunluk -= 7 * k;
        d.pozlama += .55f * d.gece * k;          // ay bulutlarin ardinda: savas yine de okunsun
        d.azamiSis = Mathf.Lerp(d.azamiSis, .985f, k);
    }

    static void Yagmur(ref OrtamDurum d)
    {
        Kapat(ref d, 1, .92f);
        d.yagmur = 1;
        d.islak = 1;
        d.sis *= 1.8f;
        d.yerSisi += .0035f;
        d.ruzgar *= 1.45f;
        d.bulutGolge = 0;
        d.ortamUst *= .86f;
        d.ortamYan *= .86f;
        d.pozlama += .10f;
        d.sicaklik -= 8;
        d.karsitlik += 3;
    }

    static void Sis(ref OrtamDurum d)
    {
        Kapat(ref d, .82f, .72f);
        d.sis *= 4.6f;
        d.yerSisi += .020f;
        d.ufuk *= 1.12f;
        d.ruzgar *= .45f;
        d.bulutGolge = 0;
        d.islak = .25f;
        d.isilti = .42f;
        d.karsitlik -= 3;
    }

    static void Kar(ref OrtamDurum d)
    {
        Kapat(ref d, .80f, .74f);
        d.karYagisi = .9f;
        d.kar = Mathf.Max(d.kar, .82f);
        d.sis *= 2.7f;
        d.yerSisi += .0025f;
        d.bulutGolge = 0;
        d.sicaklik -= 7;
        d.ruzgar *= 1.1f;
    }

    /// <summary>Yilbasi: hafif, seyrek kar; gunes alcak ve sicak kalir, alan okunur.</summary>
    static void TemaIsle(ref OrtamDurum d, int hava)
    {
        Kapat(ref d, hava == 1 ? .50f : .26f, hava == 1 ? .30f : .06f);
        d.karYagisi = hava == 1 ? .42f : .26f;
        d.isik = Color.Lerp(d.isik, d.isik * R(1.06f, .92f, .76f), 1 - d.gece);
        d.ufukGunes = Color.Lerp(d.ufukGunes, d.ufukGunes * R(1.10f, .93f, .80f), 1 - d.gece);
        d.sis *= 1.35f;
        d.sicaklik += 1;
        d.doygunluk -= 5;
        d.ruzgar *= .7f;
        d.isilti = .40f;
    }

    public static OrtamDurum Karistir(in OrtamDurum a, in OrtamDurum b, float t)
    {
        float L(float x, float y) => Mathf.Lerp(x, y, t);
        Color C(Color x, Color y) => Color.Lerp(x, y, t);
        return new OrtamDurum
        {
            isikYon = Vector3.Slerp(a.isikYon, b.isikYon, t), gunesYon = Vector3.Slerp(a.gunesYon, b.gunesYon, t), ayYon = Vector3.Slerp(a.ayYon, b.ayYon, t),
            isik = C(a.isik, b.isik), tepe = C(a.tepe, b.tepe), ufuk = C(a.ufuk, b.ufuk), ufukGunes = C(a.ufukGunes, b.ufukGunes), gunesRenk = C(a.gunesRenk, b.gunesRenk),
            bulutIsik = C(a.bulutIsik, b.bulutIsik), bulutOrtam = C(a.bulutOrtam, b.bulutOrtam), ortamUst = C(a.ortamUst, b.ortamUst), ortamYan = C(a.ortamYan, b.ortamYan), ortamAlt = C(a.ortamAlt, b.ortamAlt),
            isikGuc = L(a.isikGuc, b.isikGuc), golgeGuc = L(a.golgeGuc, b.golgeGuc), gece = L(a.gece, b.gece), bulut = L(a.bulut, b.bulut), bulutYogun = L(a.bulutYogun, b.bulutYogun), tavan = L(a.tavan, b.tavan), ince = L(a.ince, b.ince), hale = L(a.hale, b.hale),
            sis = L(a.sis, b.sis), yerSisi = L(a.yerSisi, b.yerSisi), sisKot = L(a.sisKot, b.sisKot), azamiSis = L(a.azamiSis, b.azamiSis), islak = L(a.islak, b.islak), yagmur = L(a.yagmur, b.yagmur), karYagisi = L(a.karYagisi, b.karYagisi), kar = L(a.kar, b.kar), ruzgar = L(a.ruzgar, b.ruzgar), bulutGolge = L(a.bulutGolge, b.bulutGolge),
            pozlama = L(a.pozlama, b.pozlama), karsitlik = L(a.karsitlik, b.karsitlik), doygunluk = L(a.doygunluk, b.doygunluk), sicaklik = L(a.sicaklik, b.sicaklik), isilti = L(a.isilti, b.isilti),
        };
    }
}
