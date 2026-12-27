using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>V2 dovus kurallarinin her birini ayri ayri olcer: durus, kusursuz savunma, karsi kesme, zincir, silah kimligi, okculuk, at, moral, kar topu.</summary>
public partial class OtoTest
{
    IEnumerator Mekanik(Savas s)
    {
        TekliKur(s);
        yield return null;
        ZeminTesti(s);
        if (o.Atli)
        {
            o.In();
            yield return B(1.4f);
        }
        o.SilahDegistir(o.IlkYakin());
        yield return B(.6f);
        yield return DurusTesti();
        yield return KusursuzTesti();
        yield return KarsiKesmeTesti();
        yield return NamluTesti(s);
        yield return ZincirTesti();
        yield return DayaniklilikTesti();
        yield return SilahTesti();
        yield return KalkanTesti();
        yield return ItisTesti();
        yield return HareketAtaletTesti();
        yield return OkculukTesti();
        yield return SuvariTesti(s);
        MoralTesti(s);
        yield return BozgunTesti(s);
        yield return KarTopuTesti(s);
        Ozetle("MEKANIK");
    }

    // ---------------------------------------------------------------- yardimcilar
    /// <summary>Savasciya dogrudan silah verir (tanim kimligiyle).</summary>
    static void SilahVer(Savasci s, string id, string kalkan = null)
    {
        s.kalkan = kalkan != null ? Tanimlar.Silah(kalkan) : null;
        s.kalkanCan = s.kalkanMax = s.kalkan != null ? s.kalkan.kalkanCan : 1;
        s.silahlar = new[] { Tanimlar.Silah("yumruk"), Tanimlar.Silah(id) };
        s.mermi = new[] { 0, s.silahlar[1].adet };
        s.elde = 0;
        s.SilahDegistir(1);
    }

    static void Zirhsiz(Savasci s) => s.zKafa = s.zGovde = s.zKol = s.zBacak = 0;

    IEnumerator Hedefle(float d)
    {
        yield return Kalksin();
        while (o.eylem != Eylem.Yok && o.eylem != Eylem.Savun) yield return null;
        Koy(d);
        yield return B(.3f);
    }

    /// <summary>Birkac kez vurup ortalama hasari olcer.</summary>
    float ortHasar;
    IEnumerator OrtHasar(Yon y, float mesafe, int n)
    {
        float t = 0;
        for (int k = 0; k < n; k++)
        {
            yield return Hedefle(mesafe);
            float c0 = h.can;
            yield return Vur(y);
            t += c0 - h.can;
        }
        ortHasar = t / n;
    }

    // ---------------------------------------------------------------- zemin onbellegi
    void ZeminTesti(Savas s)
    {
        float en = 0;
        int farkli = 0;
        int n = 0;
        for (int k = 0; k < 4000; k++)
        {
            Vector2 r = Random.insideUnitCircle * s.harita.yaricap;
            Vector3 q = s.harita.merkez + new Vector3(r.x, 80, r.y);
            if (!Physics.Raycast(q, Vector3.down, out var rh, 200, Savas.DuvarMaske)) continue;
            if (SavasZemin.YapiVar(q.x, q.z) || rh.collider is CapsuleCollider) continue;
            n++;
            float d = Mathf.Abs(rh.point.y - SavasZemin.Yukseklik(q.x, q.z));
            en = Mathf.Max(en, d);
            if (d > .05f) farkli++;
        }
        T("zemin dizisi fizikle ayni", farkli < n * .002f, $"{n} nokta, en buyuk fark {en:F3} m, farkli {farkli}");
    }

    // ---------------------------------------------------------------- durus
    IEnumerator DurusTesti()
    {
        SilahVer(h, "kilic_b", "kalkan_b");
        SilahVer(o, "kilic_a");
        yield return Hedefle(1.35f);
        h.g.savun = true;
        h.g.savunYon = Yon.Sol;
        yield return B(.5f);
        float d0 = h.denge;
        yield return Vur(Yon.Sag);
        T("savunulan vurus durusu yer", h.denge < d0 - 4 && h.eylem == Eylem.Savun, $"{d0:F0} -> {h.denge:F0}");
        float d1 = h.denge;
        h.g.savun = false;
        yield return B(3);
        T("durus yenilenir", h.denge > d1 + 8, $"{d1:F0} -> {h.denge:F0}");
        int vurus = 0;
        bool kirildi = false;
        Koy(1.35f);
        h.kalkanCan = 9999;
        h.g.savun = true;
        h.g.savunYon = Yon.Sol;
        yield return B(.4f);
        while (vurus < 14 && !kirildi)
        {
            o.dayan = 100;
            o.g.yon = Yon.Sag;
            o.g.saldir = true;
            yield return B(.45f);
            o.g.saldir = false;
            vurus++;
            for (int k = 0; k < 40 && !kirildi; k++)
            {
                yield return null;
                kirildi = h.eylem == Eylem.Sendele;
            }
        }
        T("durus tukenince savunma kirilir", kirildi && vurus > 3, $"{vurus} vurusta, sonra durus {h.denge:F0}");
        h.g.savun = false;
        yield return OrtHasar(Yon.Sag, 1.35f, 2);
    }

    // ---------------------------------------------------------------- kusursuz savunma
    IEnumerator KusursuzTesti()
    {
        SilahVer(h, "kilic_b", "kalkan_b");
        yield return Hedefle(1.35f);
        float k0 = h.kalkanCan;
        yield return ZamanliSavun(.02f);
        T("kusursuz savunma saldirani acar", h.karsiAtak > 0 && sarsildi, $"karsi {h.karsiAtak:F2} sarsildi {sarsildi}");
        T("kusursuz savunmada kalkan yipranmaz", h.kalkanCan == k0, $"{k0:F0} -> {h.kalkanCan:F0}");
        h.g.savun = false;
        yield return B(1);
        yield return Hedefle(1.35f);
        // tus tikirdatma: birak-bas-birak-bas
        h.g.savun = true;
        yield return B(.15f);
        h.g.savun = false;
        yield return B(.14f);
        h.karsiAtak = 0;
        yield return ZamanliSavun(.02f, true);
        T("savunmayi tikirdatmak kusursuz saymaz", h.karsiAtak <= 0, $"karsi {h.karsiAtak:F2}");
        h.g.savun = false;
        yield return B(1);
    }

    bool sarsildi;

    /// <summary>Oyuncu vurur; hedef, vurus baslayinca gecikme sonra savunmaya girer.</summary>
    IEnumerator ZamanliSavun(float gecikme, bool tikir = false)
    {
        sarsildi = false;
        o.g.yon = Yon.Sag;
        o.g.saldir = true;
        yield return B(.5f);
        if (tikir)
        {
            h.g.savun = true;
            yield return B(.16f);
            h.g.savun = false;
            yield return B(.12f);
        }
        o.g.saldir = false;
        while (o.eylem != Eylem.Vur) yield return null;
        yield return B(gecikme);
        h.g.savun = true;
        h.g.savunYon = Yon.Sol;
        for (int k = 0; k < 40; k++)
        {
            yield return null;
            sarsildi |= o.eylem == Eylem.Sars || o.eylem == Eylem.Sendele;
        }
    }

    // ---------------------------------------------------------------- karsi kesme
    IEnumerator KarsiKesmeTesti()
    {
        SilahVer(h, "kilic_b");
        SilahVer(o, "kilic_a");
        foreach (var (yon, olmali) in new[] { (Yon.Sag, true), (Yon.Sol, false) })
        {
            yield return Hedefle(1.35f);
            float c0 = o.can;
            h.g.yon = Yon.Sag;
            h.g.saldir = true;
            yield return B(.6f);
            h.g.saldir = false;
            while (h.eylem != Eylem.Vur) yield return null;
            o.g.yon = yon;
            o.g.saldir = true;
            bool kesti = false;
            for (int k = 0; k < 30; k++)
            {
                yield return null;
                kesti |= h.eylem == Eylem.Sars || h.eylem == Eylem.Sendele;
                if (kesti) break;
            }
            o.g.saldir = false;
            yield return B(.05f);
            if (olmali) T("ayni yonden tam zamaninda vurus darbeyi keser", kesti && o.can == c0, $"kesti {kesti} hasar {c0 - o.can:F0}");
            else T("baska yonden vurus kesmez", o.can < c0, $"hasar {c0 - o.can:F0}");
            o.can = o.canMax;
            yield return B(1);
        }
    }

    /// <summary>Iki kilic ayni anda savrulunca havada carpisabilmeli; carpisan vurus yaralamaz.</summary>
    IEnumerator NamluTesti(Savas s)
    {
        SilahVer(o, "cift_kilic");
        SilahVer(h, "cift_kilic");
        yield return B(.5f);
        int n0 = s.namluCarpan;
        int deneme = 0;
        foreach (var (a, b) in new[] { (Yon.Sag, Yon.Sol), (Yon.Ust, Yon.Sag), (Yon.Sol, Yon.Ust), (Yon.Ust, Yon.Ust), (Yon.Sag, Yon.Sag) })
        {
            for (int k = 0; k < 3; k++)
            {
                yield return Hedefle(1.7f + k * .15f);
                h.can = h.canMax = 500;
                o.can = o.canMax;
                deneme++;
                o.g.yon = a;
                h.g.yon = b;
                o.g.saldir = h.g.saldir = true;
                yield return B(.7f);
                o.g.saldir = h.g.saldir = false;
                yield return B(1.2f);
            }
        }
        h.canMax = 100;
        o.can = o.canMax;
        T("namlular havada carpisir", s.namluCarpan > n0, $"{deneme} denemede {s.namluCarpan - n0}");
    }

    // ---------------------------------------------------------------- zincir, aldatma, iska, yuklenme
    IEnumerator ZincirTesti()
    {
        SilahVer(o, "kilic_a");
        SilahVer(h, "kilic_b");
        yield return Hedefle(1.35f);
        h.can = h.canMax = 900;
        float ilk = 0;
        o.g.yon = Yon.Sag;
        o.g.saldir = true;
        while (o.eylem != Eylem.Hazir)
        {
            ilk += Time.deltaTime;
            yield return null;
        }
        o.g.saldir = false;
        while (o.eylem != Eylem.Vur) yield return null;
        int no = o.saldiriNo;
        yield return B(.1f);
        o.g.yon = Yon.Sol;
        o.g.saldir = true;
        while (o.saldiriNo == no) yield return null;
        float ikinci = 0;
        while (o.eylem == Eylem.Hazirla)
        {
            ikinci += Time.deltaTime;
            yield return null;
        }
        T("zincir ikinci hazirligi kisaltir", ikinci < ilk * .85f, $"{ilk:F2} -> {ikinci:F2} sn");
        T("yon degistirmek akis kazandirir", o.akis == 1, o.akis.ToString());
        o.g.saldir = false;
        yield return B(1.2f);
        h.canMax = 100;

        yield return Hedefle(4);
        float d0 = o.dayan;
        o.g.yon = Yon.Sag;
        o.g.saldir = true;
        yield return B(.6f);
        o.g.savun = true;
        yield return null;
        yield return null;
        T("aldatma savunmaya gecer ve bedeli vardir", o.eylem == Eylem.Savun && o.dayan < d0 - 6, $"{o.eylem} dayan {d0:F0} -> {o.dayan:F0}");
        o.g.savun = o.g.saldir = false;
        yield return B(.5f);

        yield return Hedefle(1.35f);
        yield return Vur(Yon.Sag);
        float isabetli = 100 - o.dayan;
        yield return Hedefle(5);
        yield return Vur(Yon.Sag);
        T("iska daha cok yorar", 100 - o.dayan > isabetli, $"isabet {isabetli:F1} iska {100 - o.dayan:F1}");
        yield return YuklenmeTesti();
    }

    IEnumerator YuklenmeTesti()
    {
        Zirhsiz(h);
        yield return OrtHasar(Yon.Sag, 1.35f, 4);
        float duran = ortHasar;
        float t = 0;
        for (int k = 0; k < 4; k++)
        {
            yield return Hedefle(4.4f);
            float c0 = h.can;
            o.g.yon = Yon.Sag;
            o.g.saldir = true;
            o.g.hareket = o.Ileri;
            o.g.kos = true;
            float sn = 0;
            while (Geo.DuzMesafe(o.Konum, h.Konum) > 1.75f && sn < 3)
            {
                sn += Time.deltaTime;
                yield return null;
            }
            o.g.saldir = false;
            yield return B(.5f);
            o.g.hareket = Vector3.zero;
            o.g.kos = false;
            t += c0 - h.can;
            yield return B(.4f);
        }
        T("kosarak vurus daha agir", t / 4 > duran * 1.05f, $"duran {duran:F1} kosan {t / 4:F1}");
    }

    // ---------------------------------------------------------------- dayaniklilik
    IEnumerator DayaniklilikTesti()
    {
        yield return Hedefle(8);
        float Olc(float bas0) => o.dayan - bas0;
        o.dayan = 40;
        o.g.hareket = o.Ileri * .4f;
        yield return B(2);
        float yuru = Olc(40);
        o.dayan = 40;
        o.g.hareket = o.Ileri;
        yield return B(2);
        float kosu = Olc(40);
        o.dayan = 40;
        o.g.kos = true;
        yield return B(2);
        float dep = Olc(40);
        o.g.kos = false;
        o.g.hareket = Vector3.zero;
        T("yurumek dinlendirir, depar yorar", yuru > kosu + 3 && kosu > 5 && dep < -5, $"yuru +{yuru:F0} kosu +{kosu:F0} depar {dep:F0}");
        yield return Hedefle(8);
        o.dayan = 1;
        yield return Vur(Yon.Sag);
        T("bitkin asker hala vurabilir", o.bitkin && iz.Contains("["), $"bitkin {o.bitkin} dayan {o.dayan:F0}");
        yield return B(4);
        T("bitkinlik gecer", !o.bitkin, $"dayan {o.dayan:F0}");
    }

    // ---------------------------------------------------------------- silah kimlikleri
    IEnumerator SilahTesti()
    {
        SilahVer(h, "kilic_b");
        Zirhsiz(h);
        SilahVer(o, "mizrak_a");
        yield return B(.5f);
        yield return OrtHasar(Yon.Dur, 1.95f, 4);
        float uzak = ortHasar;
        yield return OrtHasar(Yon.Dur, .85f, 4);
        T("mizrak dipte zayif", ortHasar < uzak * .62f && uzak > 10, $"uzak {uzak:F1} dip {ortHasar:F1}");

        SilahVer(o, "cekic");
        yield return B(.5f);
        yield return OrtHasar(Yon.Sag, 1.15f, 4);
        float topuz0 = ortHasar;
        SilahVer(o, "kilic_a");
        yield return B(.5f);
        yield return OrtHasar(Yon.Sag, 1.35f, 4);
        float kilic0 = ortHasar;
        h.zKafa = h.zGovde = h.zKol = h.zBacak = 45;
        yield return OrtHasar(Yon.Sag, 1.35f, 4);
        float kilic1 = ortHasar;
        SilahVer(o, "cekic");
        yield return B(.5f);
        yield return OrtHasar(Yon.Sag, 1.15f, 4);
        T("topuz zirhi umursamaz", ortHasar / topuz0 > kilic1 / kilic0 * 1.2f, $"kilic {kilic0:F0}->{kilic1:F0} topuz {topuz0:F0}->{ortHasar:F0}");
        Zirhsiz(h);

        SilahVer(o, "kama");
        yield return B(.5f);
        yield return OrtHasar(Yon.Sag, .95f, 4);
        float on = ortHasar;
        float t = 0;
        for (int k = 0; k < 4; k++)
        {
            yield return Hedefle(.95f);
            h.Isinla(h.Konum, o.sapma);
            float c0 = h.can;
            yield return Vur(Yon.Sag);
            t += c0 - h.can;
        }
        T("kama arkadan oldurucu", t / 4 > on * 1.35f, $"on {on:F1} arka {t / 4:F1}");
        SilahVer(o, "kilic_a");
        yield return B(.5f);
        float kafa = 0;
        float govde = 0;
        h.can = 200;
        h.HasarAl(20, o, Bolge.Kafa, h.kBas.position, o.Ileri, HasarTur.Kesici, 0);
        kafa = 200 - h.can;
        h.can = 200;
        h.HasarAl(20, o, Bolge.Govde, h.kGogus.position, o.Ileri, HasarTur.Kesici, 0);
        govde = 200 - h.can;
        T("kafa vurusu daha agir", kafa > govde * 1.5f, $"kafa {kafa:F1} govde {govde:F1}");
        yield return B(1);
    }

    // ---------------------------------------------------------------- kalkan
    float kalkanHasar;
    IEnumerator KalkanaVur(string silah, float mesafe, Yon yon, Yon blok)
    {
        SilahVer(o, silah);
        SilahVer(h, "kilic_b", "kalkan_b");
        yield return B(.5f);
        yield return Hedefle(mesafe);
        h.g.savun = true;
        h.g.savunYon = blok;
        yield return B(.5f);
        float k0 = h.kalkanCan;
        yield return Vur(yon);
        kalkanHasar = k0 - h.kalkanCan;
        h.g.savun = false;
    }

    IEnumerator KalkanTesti()
    {
        yield return KalkanaVur("kilic_a", 1.35f, Yon.Sag, Yon.Sol);
        float kilic = kalkanHasar;
        yield return KalkanaVur("balta_a", 1.15f, Yon.Sag, Yon.Sol);
        T("balta kalkani cok daha hizli yer", kalkanHasar > kilic * 1.5f && kilic > 0, $"kilic {kilic:F0} balta {kalkanHasar:F0}");
        yield return KalkanaVur("kilic_a", 1.35f, Yon.Ust, Yon.Ust);
        float dogru = 100 - h.denge;
        yield return KalkanaVur("kilic_a", 1.35f, Yon.Ust, Yon.Dur);
        T("tepeden vurus yanlis kalkani ezer", 100 - h.denge > dogru * 1.25f, $"dogru {dogru:F0} yanlis {100 - h.denge:F0}, kalkan {kalkanHasar:F1}, can {h.can:F0}/{h.canMax:F0}, boy {h.GetComponentInChildren<KarakterGorunum>().transform.lossyScale.y:F3}/{o.GetComponentInChildren<KarakterGorunum>().transform.lossyScale.y:F3}, eylem {h.eylem}");
        SilahVer(h, "kilic_b", "kalkan_b");
        yield return B(.4f);
        var saglam = h.KalkanT.GetComponent<MeshFilter>().sharedMesh;
        h.KalkanYe(h.kalkanMax * .5f);
        var yarik = h.KalkanT.GetComponent<MeshFilter>().sharedMesh;
        int u0 = saglam.triangles.Length / 3;
        int u1 = yarik.triangles.Length / 3;
        T("yipranan kalkan yarik gorunur", h.KalkanKademe == 1 && u1 < u0, $"kademe {h.KalkanKademe} ucgen {u0} -> {u1}");
        h.KalkanYe(h.kalkanMax);
        yield return null;
        T("kalkan kirilir", !h.KalkanElde && h.KalkanT == null);
    }

    // ---------------------------------------------------------------- itis ve siyrilma
    IEnumerator ItisTesti()
    {
        SilahVer(o, "kilic_a", "kalkan_a");
        SilahVer(h, "kilic_b");
        yield return B(.5f);
        yield return Hedefle(1.15f);
        h.g.yon = Yon.Ust;
        h.g.saldir = true;
        o.g.savun = true;
        o.g.savunYon = Yon.Dur;
        yield return B(.3f);
        o.g.tekme = true;
        bool kesildi = false;
        for (int k = 0; k < 25; k++)
        {
            yield return null;
            kesildi |= h.eylem == Eylem.Sars || h.eylem == Eylem.Sendele;
        }
        T("kalkan darbesi hazirligi keser", kesildi, $"{h.eylem} durus {h.denge:F0}");
        h.g.saldir = o.g.savun = false;
        yield return B(1);
        yield return Hedefle(6);
        o.g.savun = true;
        yield return B(.3f);
        Vector3 q0 = o.Konum;
        float d0 = o.dayan;
        o.g.hareket = Quaternion.Euler(0, o.sapma, 0) * Vector3.right;
        o.g.siyril = true;
        yield return B(.35f);
        float m = Geo.DuzMesafe(q0, o.Konum);
        T("siyrilma adimi", m > 1.1f && m < 3 && o.dayan < d0 - 8, $"{m:F2} m dayan {d0:F0} -> {o.dayan:F0}");
        o.g.hareket = Vector3.zero;
        o.g.savun = false;
        yield return B(.5f);
    }

    // ---------------------------------------------------------------- hareket ataleti ve egim
    IEnumerator HareketAtaletTesti()
    {
        yield return Hedefle(9);
        o.g.hareket = o.Ileri;
        o.g.kos = true;
        yield return B(.35f);
        float v1 = o.hiz.magnitude;
        yield return B(1.4f);
        float v2 = o.hiz.magnitude;
        T("depar kademeli hizlanir", v1 < v2 * .85f, $"{v1:F1} -> {v2:F1}");
        o.g.hareket = Vector3.zero;
        o.g.kos = false;
        float yol = 0;
        Vector3 q0 = o.Konum;
        yield return B(.8f);
        yol = Geo.DuzMesafe(q0, o.Konum);
        T("depardan durmak mesafe alir", yol > .7f && yol < 3.2f, $"{yol:F2} m");
        // egim: yukselen ve alcalan yone kisa kosu
        Vector3 en = o.Konum;
        float eg = 0;
        for (int k = 0; k < 600; k++)
        {
            Vector2 r = Random.insideUnitCircle * 90;
            Vector3 q = Savas.I.harita.merkez + new Vector3(r.x, 0, r.y);
            q.y = SavasZemin.Yukseklik(q.x, q.z);
            if (!SavasZemin.Serbest(q)) continue;
            float e = SavasZemin.Egim(q, Vector3.forward);
            if (e <= eg || e > .5f || SavasZemin.Egim(q + Vector3.forward * 3, Vector3.forward) < e * .6f) continue;
            eg = e;
            en = q;
        }
        float vy = 0;
        float vi = 0;
        o.Isinla(en, 0);
        yield return B(.3f);
        o.g.sapma = 0;
        o.g.hareket = Vector3.forward;
        yield return B(.7f);
        vy = o.hiz.magnitude;
        o.Isinla(en + Vector3.forward * 3, 180);
        o.g.sapma = 180;
        o.g.hareket = Vector3.back;
        yield return B(.7f);
        vi = o.hiz.magnitude;
        o.g.hareket = Vector3.zero;
        T("yokus yavaslatir, inis hizlandirir", vi > vy * 1.08f, $"egim {eg:F2} yukari {vy:F2} asagi {vi:F2}");
    }

    // ---------------------------------------------------------------- okculuk
    IEnumerator OkculukTesti()
    {
        SilahVer(o, "yay_a");
        yield return B(.5f);
        yield return Hedefle(20);
        o.atisYon = o.Ileri;
        o.g.saldir = true;
        yield return B(1.9f);
        float s0 = o.SacilmaDerece(o.ger);
        o.g.nefes = true;
        float d0 = o.dayan;
        yield return B(.8f);
        T("nefes tutmak sapmayi azaltir, yorar", o.SacilmaDerece(o.ger) < s0 * .6f && o.dayan < d0 - 6, $"{s0:F2} -> {o.SacilmaDerece(o.ger):F2} derece, dayan {d0:F0} -> {o.dayan:F0}");
        o.g.nefes = false;
        o.g.hareket = o.Ileri;
        yield return B(.6f);
        T("yurumek nisani bozar", o.SacilmaDerece(o.ger) > s0 + .2f, $"{o.SacilmaDerece(o.ger):F2}");
        o.g.hareket = Vector3.zero;
        yield return B(4.5f);
        T("uzun germe kolu titretir", o.nisanTitreme > .3f, $"{o.nisanTitreme:F2}");
        o.g.tekme = true;
        yield return null;
        o.g.saldir = false;
        yield return B(.4f);
        T("gerili yay birakilabilir", o.ger == 0 && o.eylem != Eylem.YayGer);
        float hava = Savas.HavaSapma;
        Savas.HavaSapma = 1.25f;
        float yagmur = o.SacilmaDerece(1);
        Savas.HavaSapma = 1;
        T("yagmur okculugu zorlastirir", yagmur > o.SacilmaDerece(1) * 1.1f, $"{o.SacilmaDerece(1):F2} -> {yagmur:F2}");
        Savas.HavaSapma = hava;
    }

    // ---------------------------------------------------------------- suvari
    IEnumerator SuvariTesti(Savas s)
    {
        var at = o.kendiAti;
        if (!at || !at.Canli) yield break;
        at.canMax = at.can = 900;
        if (!o.Atli) o.HemenBin(at);
        SilahVer(o, "yay_b");
        yield return B(.5f);
        o.g.sapma = at.sapma + 140;
        T("atta saga geriye yay cevrilmez", !o.AtisAcisiUygun);
        o.g.sapma = at.sapma - 140;
        T("atta sola geriye atilir", o.AtisAcisiUygun);
        SilahVer(o, "kargi_a");
        yield return B(.5f);
        float yavas = 0;
        foreach (float v in new[] { 7.5f, 12f })
        {
            yield return KargiKos(at, v);
            if (v < 10) yavas = ortHasar;
            else T("kargi hasari hizla artar", ortHasar > yavas * 1.4f && yavas > 0, $"7,5 m/s: {yavas:F0}, 12 m/s: {ortHasar:F0}");
        }
        yield return EzmeTesti(s, at);
        yield return MizrakTesti(at);
        if (o.Atli)
        {
            at.istHiz = 0;
            while (at.hizi > .5f) yield return null;
            o.In();
            yield return B(1.4f);
        }
    }

    /// <summary>Ati duz bir hatta hizlandirip hedefe surer.</summary>
    IEnumerator Kos(Binek at, float mesafe, float hizi, float yanal, bool saldir)
    {
        Vector3 m = Savas.I.harita.merkez;
        Vector3 bas0 = new Vector3(m.x - 6, 0, m.z - 30);
        bas0.y = SavasZemin.Yukseklik(bas0.x, bas0.z);
        at.OyuncuYap(false);
        at.sapma = at.istSapma = 0;
        at.itme = Vector3.zero;
        AtKoy(at, bas0);
        at.hizi = hizi;
        at.dayan = 100;
        Vector3 p0 = bas0 + Vector3.forward * mesafe + Vector3.right * yanal;
        p0.y = SavasZemin.Yukseklik(p0.x, p0.z);
        h.Isinla(p0, 180);
        o.g.sapma = 0;
        o.g.egim = 12;
        for (float t = 0; t < 5 && at.Konum.z < p0.z + 5; t += Time.deltaTime)
        {
            at.istSapma = 0;
            at.istHiz = hizi;
            float d = h.Konum.z - at.Konum.z;
            o.g.saldir = saldir && d < 26 && d > -1;
            if (d > 2) at.hizi = Mathf.Min(at.hizi, hizi);
            yield return null;
        }
        o.g.saldir = false;
    }

    static void AtKoy(Binek at, Vector3 p0)
    {
        at.tr.position = p0;
        at.KonumOku();
    }

    IEnumerator KargiKos(Binek at, float v)
    {
        SilahVer(h, "kilic_b");
        Zirhsiz(h);
        float t = 0;
        int isabet = 0;
        for (int k = 0; k < 5; k++)
        {
            yield return Kalksin();
            Koy(3);
            h.can = h.canMax = 1500;
            int i0 = o.isabet;
            yield return Kos(at, 34, v, -.45f + k * .2f, true);
            if (o.isabet > i0)
            {
                isabet++;
                t += h.sonDarbe;      // bolge farki olmadan darbenin kendi gucu
            }
        }
        h.canMax = 100;
        ortHasar = isabet > 0 ? t / isabet : 0;
    }

    IEnumerator EzmeTesti(Savas s, Binek at)
    {
        SilahVer(o, "kilic_a");
        var l = s.ordular[1].hepsi.Where(q => q.Canli && !q.Atli && q != h && q.Sil.tip != SilahTip.Mizrak).Take(6).ToList();
        Vector3 m = s.harita.merkez;
        for (int k = 0; k < l.Count; k++)
        {
            Vector3 p0 = new Vector3(m.x - 6, 0, m.z - 2 + k * 2.2f);
            p0.y = SavasZemin.Yukseklik(p0.x, p0.z);
            l[k].Isinla(p0, 180);
            l[k].can = l[k].canMax;
        }
        yield return Kalksin();
        h.can = h.canMax;
        yield return Kos(at, 60, 12.5f, 14, false);
        int devrilen = l.Count(q => q.eylem == Eylem.Yerde || q.eylem == Eylem.Kalkis || q.eylem == Eylem.Sendele || !q.Canli);
        T("dortnal birden cok yayayi devirir ve yavaslar", devrilen >= 2 && at.hizi < 11.5f, $"{devrilen} kisi, son hiz {at.hizi:F1}");
        foreach (var q in l) q.Isinla(s.ordular[1].us, 180);
        yield return B(1);
    }

    IEnumerator MizrakTesti(Binek at)
    {
        SilahVer(h, "mizrak_b");
        yield return Kalksin();
        h.can = h.canMax = 300;
        h.yz = new AskerYZ(h, h.birlik) { mizrakDik = true };
        var yz = h.yz;
        h.yz = null;
        float a0 = at.can;
        bool sahlandi = false;
        // hedefin yapay zekasi kapali: dikili mizrak durumunu elle tut
        h.yz = yz;
        StartCoroutine(MizragiTut(yz));
        StartCoroutine(SahlanmaBak(at, () => sahlandi = true));
        yield return Kos(at, 34, 11.5f, 0, false);
        T("dikili mizrak ati sahlandirir", sahlandi && at.can < a0 - 60, $"at hasari {a0 - at.can:F0} sahlandi {sahlandi}");
        h.yz = null;
        h.canMax = 100;
        yield return B(3);
    }

    IEnumerator MizragiTut(AskerYZ yz)
    {
        yz.s.g.sapma = 180;
        for (float t = 0; t < 5; t += Time.deltaTime)
        {
            yz.KararDondur();
            yz.mizrakDik = true;
            yield return null;
        }
    }

    static IEnumerator SahlanmaBak(Binek at, System.Action a)
    {
        for (float t = 0; t < 5; t += Time.deltaTime)
        {
            if (at.Sahlaniyor)
            {
                a();
                yield break;
            }
            yield return null;
        }
    }

    // ---------------------------------------------------------------- moral
    void MoralTesti(Savas s)
    {
        var a = s.ordular[0];
        var b = s.ordular[1];
        foreach (var q in s.hepsi) q.moral = 60;
        float Ort(Ordu x) => x.hepsi.Where(q => q.Canli).Average(q => q.moral);
        SavasMoral.SancakDustu(b);
        T("sancak dusunce moral dagilir, karsi taraf coskar", Ort(b) < 52 && Ort(a) > 64, $"onlar {Ort(b):F0} biz {Ort(a):F0}");
        foreach (var q in s.hepsi) q.moral = 60;
        SavasMoral.KomutanDustu(b, false);
        T("komutan dusunce moral dagilir", Ort(b) < 49, $"{Ort(b):F0}");
        float m0 = h.birlik.moralHedef;
        h.moral = m0;
        h.HasarAl(10, o, Bolge.Govde, h.Konum, h.Ileri, HasarTur.Kesici, 0);
        float arka = m0 - h.moral;
        h.moral = m0;
        h.HasarAl(10, o, Bolge.Govde, h.Konum, -h.Ileri, HasarTur.Kesici, 0);
        T("arkadan darbe daha cok korkutur", arka > (m0 - h.moral) * 1.3f && arka > .5f, $"arka {arka:F2} on {m0 - h.moral:F2}");
    }

    IEnumerator BozgunTesti(Savas s)
    {
        var b = s.ordular[1].birlikler.First(x => x.Sayi > 6 && !x.atliBirlik);
        foreach (var u in b.uye) u.yz = new AskerYZ(u, b);
        b.Diz(true);
        foreach (var u in b.uye) u.moral = 12;
        yield return B(1.2f);
        T("dusuk moral birligi bozar", b.bozgun && b.uye.Count(u => u.yz.kaciyor) > b.Sayi * .8f, $"moral {b.moralOrt:F0} kacan {b.uye.Count(u => u.yz.kaciyor)}/{b.Sayi}");
        Vector3 m0 = b.merkez;
        yield return B(3);
        T("bozulan birlik ussune kacar", Vector3.Dot(b.merkez - m0, b.ordu.usYon) > 4, $"{Vector3.Dot(b.merkez - m0, b.ordu.usYon):F1} m");
        foreach (var u in b.uye) u.moral = 80;
        yield return B(5);
        T("moral toparlaninca birlik doner", !b.bozgun && b.uye.All(u => !u.yz.kaciyor), $"moral {b.moralOrt:F0}");
        foreach (var u in b.uye) u.yz = null;
        // nara
        var biz = s.ordular[0].hepsi.Where(q => q.Canli && q != o).Take(8).ToList();
        for (int k = 0; k < biz.Count; k++)
        {
            Vector3 p0 = o.Konum + Geo.Yonden(k * 45) * 5;
            if (Savas.Zemin(p0 + Vector3.up * 3, 9, out var z)) p0 = z;
            if (!biz[k].Atli) biz[k].Isinla(p0, 0);
            biz[k].moral = 40;
        }
        int n = SavasMoral.Nara(o);
        T("nara yakindakileri coşturur", n > 0 && biz.Where(q => !q.Atli).All(q => q.moral > 60 && q.naraEtki > 0), $"{n} asker");
    }

    // ---------------------------------------------------------------- kar topu
    IEnumerator KarTopuTesti(Savas s)
    {
        SilahVer(h, "yay_b");
        yield return B(.6f);
        yield return Kalksin();
        o.SilahDegistir(o.IlkYakin());
        yield return B(.5f);
        while (o.eylem != Eylem.Yok) yield return null;
        Koy(7);
        h.g.saldir = true;
        h.yuklu = true;
        yield return B(1);
        bool geriyor = h.eylem == Eylem.YayGer;
        float c0 = h.can;
        bool bozuldu = false;
        for (int d = 0; d < 6 && h.can == c0; d++)
        {
            o.atisYon = (h.kGogus.position - (o.kGogus.position + Vector3.up * .3f)).normalized;
            o.g.karTopu = true;
            for (int k = 0; k < 45; k++)
            {
                yield return null;
                bozuldu |= geriyor && h.eylem == Eylem.Sars;
            }
        }
        T("kar topu az hasar verir", h.can < c0 && c0 - h.can <= 3.01f, $"{c0 - h.can:F1}");
        T("kar topu gerili yayi bozar", bozuldu, $"geriyordu {geriyor}");
        h.g.saldir = false;
        h.can = 1.5f;
        h.KarYedi(o, Bolge.Kafa, o.Ileri);
        T("tema kar topu oldurmez", h.Canli && h.can >= 1, h.can.ToString("F1"));
        h.can = h.canMax;
    }
}
