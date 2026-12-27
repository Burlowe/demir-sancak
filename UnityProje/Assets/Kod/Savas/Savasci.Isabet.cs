using System.Collections.Generic;
using UnityEngine;

/// <summary>Namlunun izi: silahin iki kare arasinda taradigi yuzey govdeye, kalkana, ata, baska bir namluya ya da duvara degiyor mu?</summary>
public partial class Savasci
{
    struct GovdeKapsulu
    {
        public Vector3 a, b;
        public float r;
    }

    static readonly List<Savasci> aday = new List<Savasci>(64);
    static readonly Bolge[] kapsulBolge = { Bolge.Kafa, Bolge.Govde, Bolge.Kol, Bolge.Kol, Bolge.Bacak, Bolge.Bacak, Bolge.Bacak, Bolge.Bacak };

    /// <summary>Her poz degisiminde (animasyon sonrasi) artar; kapsuller o poz icin bir kez okunur.</summary>
    public static int pozNo;
    readonly GovdeKapsulu[] kapsul = new GovdeKapsulu[8];
    int kapsulPoz = -1;

    void KapsulOku()
    {
        if (kapsulPoz == pozNo) return;
        kapsulPoz = pozNo;
        Vector3 bas = kBas.position;
        Vector3 basUst = kBas.up;
        Vector3 butR = kButR.position;
        Vector3 butL = kButL.position;
        Vector3 balR = kBalR.position;
        Vector3 balL = kBalL.position;
        kapsul[0] = new GovdeKapsulu { a = bas + basUst * .06f, b = bas + basUst * .15f, r = .125f };
        kapsul[1] = new GovdeKapsulu { a = kKalca.position, b = kBoyun.position - kBoyun.up * .06f, r = .185f };
        kapsul[2] = new GovdeKapsulu { a = kUstR.position, b = kElR.position, r = .06f };
        kapsul[3] = new GovdeKapsulu { a = kUstL.position, b = kElL.position, r = .06f };
        kapsul[4] = new GovdeKapsulu { a = butR, b = balR, r = .095f };
        kapsul[5] = new GovdeKapsulu { a = balR, b = kAyR.position, r = .07f };
        kapsul[6] = new GovdeKapsulu { a = butL, b = balL, r = .095f };
        kapsul[7] = new GovdeKapsulu { a = balL, b = kAyL.position, r = .07f };
    }

    public bool KalkanKes(Vector3 a, Vector3 b, float buyut, out float t)
    {
        t = 0;
        if (!KalkanElde || !kalkanObj) return false;
        Vector3 yari = kalkan.kalkanYari * buyut;
        if (buyut > 1.2f && savunYon == Yon.Dur) yari.y *= 1.3f;         // yonsuz savunma basi da orter: tepeden vurus kalkana iner, ama savunani ezer
        return Geo.ParcaKutu(kEsyaL.InverseTransformPoint(a), kEsyaL.InverseTransformPoint(b), kalkan.kalkanMerkez, yari, out t);
    }

    /// <summary>Parca govdeye degiyor mu? bol: vurulan bolge, s: parcadaki oran.</summary>
    public bool GovdeKes(Vector3 a, Vector3 b, float kal, out Bolge bol, out float s, out Vector3 nokta)
    {
        bol = Bolge.Govde;
        s = 0;
        nokta = default;
        if (!KabaKes(a, b)) return false;
        KapsulOku();
        float en = 1e9f;
        bool v = false;
        for (int i = 0; i < 8; i++)
        {
            float m = Geo.ParcaParca(a, b, kapsul[i].a, kapsul[i].b, out float u, out var p1, out var p2) - kapsul[i].r - kal;
            float puan = m - (i == 0 ? .05f : 0);   // esit yakinlikta kafa oncelikli
            if (m >= 0 || puan >= en) continue;
            en = puan;
            bol = kapsulBolge[i];
            s = u;
            nokta = p2 + (p1 - p2).normalized * kapsul[i].r;
            v = true;
        }
        return v;
    }

    /// <summary>Kemiklere bakmadan once ucuz eleme: parca, govdeyi saran kureye giriyor mu?</summary>
    bool KabaKes(Vector3 a, Vector3 b)
    {
        Vector3 c = konum;
        c.y += Atli ? 1.1f : .95f;
        Vector3 d = b - a;
        float k = d.sqrMagnitude;
        float t = k < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(c - a, d) / k);
        return (a + d * t - c).sqrMagnitude < 1.96f;
    }

    // ---------------------------------------------------------------- iz
    void SilahIzi()
    {
        var t = Sil;
        Vector3 dip = kEsyaR.TransformPoint(0, t.taban, 0);
        Vector3 uc = kEsyaR.TransformPoint(0, t.uzun, 0);
        Vector3 sap = kEsyaR.TransformPoint(0, Mathf.Min(.12f, t.taban), 0);
        if (!izVar)
        {
            oncDip = dip;
            oncUc = uc;
            izVar = true;
            return;
        }
        if (donuk) return;
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        int n = Mathf.Clamp(Mathf.CeilToInt((uc - oncUc).magnitude / .13f), 1, 9);
        int cok = kim.yarma;
        AdaylariTopla(t);
        for (int k = 1; k <= n && kesti < cok; k++)
        {
            Vector3 a = Vector3.Lerp(oncDip, dip, k / (float)n);
            Vector3 b = Vector3.Lerp(oncUc, uc, k / (float)n);
            Vector3 a0 = Vector3.Lerp(oncDip, dip, (k - 1) / (float)n);
            Vector3 b0 = Vector3.Lerp(oncUc, uc, (k - 1) / (float)n);
            Vector3 va = (a - a0) * n / dt;
            Vector3 vb = (b - b0) * n / dt;
            if (!KisileriTara(a, b, sap, va, vb, cok)) break;
            AtlariTara(a, b, vb, cok);
        }
        if (!vurduCevre && uzaklik < 30 && eylem == Eylem.Vur && kesti == 0) CevreTara(sap, uc, t);
        oncDip = dip;
        oncUc = uc;
    }

    /// <summary>Menzildeki dusmanlar; kemik okumadan once uzaktakiler elenir.</summary>
    void AdaylariTopla(SilahT t)
    {
        Savas.I.izgara.Ara(konum, t.uzun + (Atli ? 3.4f : 2.6f), aday);
        int k = 0;
        for (int i = 0; i < aday.Count; i++)
        {
            var h = aday[i];
            if (h.takim == takim || !h.Canli || h == this) continue;
            if (h.eylem == Eylem.Yerde && h.bagisik > .6f) continue;
            if (vurulan.Contains(h)) continue;
            aday[k++] = h;
        }
        aday.RemoveRange(k, aday.Count - k);
    }

    /// <summary>false: vurus kesildi (savunuldu, carpisti), taramayi birak.</summary>
    bool KisileriTara(Vector3 a, Vector3 b, Vector3 sap, Vector3 va, Vector3 vb, int cok)
    {
        for (int i = 0; i < aday.Count && kesti < cok; i++)
        {
            var h = aday[i];
            if (!h.Canli || vurulan.Contains(h) || !h.KabaKes(sap, b)) continue;
            if (NamluCarpisti(h, a, b)) return false;
            float buyut = h.eylem == Eylem.Savun ? 1.28f : 1.02f;
            if (h.KalkanKes(a, b, buyut, out float ks) && Vector3.Dot(h.kEsyaL.position - h.konum, konum - h.konum) > -.2f)
            {
                Degdi(h);
                if (h.KarsiKesti(this, Vector3.Lerp(a, b, ks))) return false;
                Kalkana(h, Vector3.Lerp(a, b, ks));
                return false;
            }
            if (h.GovdeKes(a, b, .025f, out var bol, out float s, out var np))
            {
                Degdi(h);
                if (h.KarsiKesti(this, np)) return false;
                Bedene(h, bol, s, np, Vector3.Lerp(va, vb, s), false);
            }
            else if (Sil.taban > .3f && h.GovdeKes(sap, a, .02f, out bol, out s, out np))
            {
                Degdi(h);
                if (h.KarsiKesti(this, np)) return false;
                Bedene(h, bol, 0, np, (va + vb) * .2f, true);
            }
            if (eylem != Eylem.Vur && eylem != Eylem.KargiHucum) return false;
        }
        return true;
    }

    void Degdi(Object o)
    {
        vurulan.Add(o);
        kesti++;
    }

    void AtlariTara(Vector3 a, Vector3 b, Vector3 vb, int cok)
    {
        var atlar = Savas.I.atlar;
        for (int i = 0; i < atlar.Count && kesti < cok; i++)
        {
            var at = atlar[i];
            if (at.takim == takim || !at.Canli || Geo.DuzKare(at.Konum, konum) > 30 || vurulan.Contains(at)) continue;
            if (!at.Kes(a, b, .03f, out var np)) continue;
            Degdi(at);
            float d = Temel() * Mathf.Clamp(vb.magnitude / 10, .4f, 1.6f) * kim.atliK * etki.yakinHasar;
            at.HasarAl(d, this, np, vb.normalized);
            Ses.Cal("et", np, .6f);
            Efekt.Darbe(np, vb.normalized, false);
            if (oyuncu) Savas.I.OyuncuVurdu(d, false);
        }
    }

    // ---------------------------------------------------------------- namlu namluya, namlu duvara
    /// <summary>Ayni anda savrulan iki silah birbirine carparsa ikisi de sekiyor; hafif olan daha cok sarsilir.</summary>
    bool NamluCarpisti(Savasci h, Vector3 a, Vector3 b)
    {
        if (eylem != Eylem.Vur || h.eylem != Eylem.Vur || h.et < h.vurA0 * .5f || h.et > h.vurA1) return false;
        if (Vector3.Dot(h.ileri, ileri) > -.4f || h.Atli != Atli) return false;
        Vector3 ha = h.kEsyaR.TransformPoint(0, h.Sil.taban, 0);
        Vector3 hb = h.kEsyaR.TransformPoint(0, h.Sil.uzun, 0);
        if (Geo.ParcaParca(a, b, ha, hb, out _, out var p1, out var p2) > .06f) return false;
        Vector3 p = (p1 + p2) * .5f;
        float ben = Sil.agirlik + .8f;
        float o = h.Sil.agirlik + .8f;
        float pay = o / (ben + o);
        Efekt.Kivilcim(p, Vector3.up, 16);
        Ses.Cal("kilic", p, 1, Random.Range(.88f, 1.0f));
        Vector3 y = Geo.Duz(h.konum - konum).normalized;
        h.vurulan.Add(this);
        vurulan.Add(h);
        kesti++;
        if (!DengeDus(24 * pay, -y, h)) Sarsil(.26f + .3f * pay);
        if (!h.DengeDus(24 * (1 - pay), y, this)) h.Sarsil(.26f + .3f * (1 - pay));
        Savas.I.namluCarpan++;
        if (oyuncu || h.oyuncu) Savas.I.NamluCarpti(p);
        return true;
    }

    /// <summary>Savrulan silah duvara, agaca ya da kapiya carparsa seker; sivri uclu saplama sekmez.</summary>
    void CevreTara(Vector3 sap, Vector3 uc, SilahT t)
    {
        if (SavasZemin.Serbest(konum) && !SavasZemin.CarpabilirMi(sap, uc)) return;
        if (!Physics.Linecast(sap, uc, out var rh, Savas.DuvarMaske) || rh.normal.y >= .6f) return;
        vurduCevre = true;
        bool ahsap = rh.collider is CapsuleCollider || rh.collider is BoxCollider;
        if (ahsap) Efekt.Tahta(rh.point, 5);
        else Efekt.Kivilcim(rh.point, rh.normal, 10);
        Ses.Cal(ahsap ? "kalkan" : "metal", rh.point, .6f, ahsap ? .85f : 1);
        Savas.I.CevreVur(rh, this, Temel());
        if (saldiriYon != Yon.Dur && rh.distance < t.uzun * .62f)
        {
            Harca(4);
            Sarsil(.4f);
        }
        if (oyuncu) KameraTakip.Tekme(rh.normal, .5f);
    }
}
