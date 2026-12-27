using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>V1'den kalan temel mekanik testleri: hareket, dort yon saldiri, savunma, tekme, yay, at, formasyon, fizik iskeleti.</summary>
public partial class OtoTest
{
    /// <summary>Test edilen (oyuncu) ve karsisindaki hedef.</summary>
    Savasci o, h;
    string iz = "";

    void TekliKur(Savas s)
    {
        Time.captureFramerate = 50;
        s.asama = Savas.Asama.Savas;
        s.kontrol.otomatik = false;
        s.kontrol.enabled = false;
        s.kontrol.duraklat = true;          // klavye okunmasin; savasciyi test surer
        o = s.oyuncu;
        s.ordular[0].yz = s.ordular[1].yz = null;
        foreach (var b in s.ordular[1].birlikler) b.EmirVer(Emir.Koru);
        h = s.ordular[1].hepsi.First(q => q.Canli && !q.Atli && q.Sil.Yakin);
        foreach (var q in s.hepsi)
        {
            if (q != h && q != o) q.yz = null;
        }
        h.yz = null;
    }

    /// <summary>Hedefi oyuncunun d metre onune, ona bakar halde ve saglam koyar.</summary>
    void Koy(float d)
    {
        Vector3 y = o.Konum + o.Ileri * d;
        if (Savas.Zemin(y + Vector3.up * 3, 9, out var z)) y = z;
        h.Isinla(y, o.sapma + 180);
        h.can = h.canMax;
        h.dayan = h.denge = 100;
        h.bitkin = false;
        h.moral = 80;
        h.bagisik = 0;
        h.g = default;
        h.g.sapma = h.sapma;
        o.dayan = o.denge = 100;
        o.bitkin = false;
        o.akis = 0;
        o.g.egim = 0;
        o.g.savun = o.g.saldir = false;
        o.g.hareket = Vector3.zero;
    }

    /// <summary>Hazirla, bekle, vur; namlu ucunun izini kaydeder.</summary>
    IEnumerator Vur(Yon y)
    {
        iz = "";
        o.g.yon = y;
        o.g.saldir = true;
        yield return B(.6f);
        iz += o.eylem + " ";
        o.g.saldir = false;
        float en = 9;
        for (int k = 0; k < 50; k++)
        {
            yield return new WaitForEndOfFrame();
            if (o.eylem != Eylem.Vur) continue;
            Vector3 uc = o.kEsyaR.TransformPoint(0, o.Sil.uzun, 0);
            en = Mathf.Min(en, Geo.ParcaParca(o.kEsyaR.position, uc, h.kKalca.position, h.kBas.position, out _, out _, out _));
            if (k % 3 != 0) continue;
            Vector3 u = o.transform.InverseTransformPoint(uc);
            iz += $"[{o.et:F2} {u.x:F1},{u.y:F1},{u.z:F1}]";
        }
        iz += " en " + en.ToString("F2");
    }

    IEnumerator Kalksin()
    {
        for (float t = 0; t < 4 && h.Acikta; t += Time.deltaTime) yield return null;
    }

    IEnumerator Birim(Savas s)
    {
        TekliKur(s);
        yield return null;
        if (o.Atli)
        {
            o.In();
            yield return B(1.4f);
        }
        T("attan inme", !o.Atli && o.binek == null);
        yield return HareketTesti();
        yield return SaldiriTesti();
        yield return YayTesti();
        yield return AtTesti(s);
        yield return FormasyonTesti(s);
        Koy(1.4f);
        h.HasarAl(9999, o, Bolge.Govde, h.kGogus.position, o.Ileri, HasarTur.Kesici, 1);
        yield return B(.2f);
        T("ragdoll", h.GetComponent<Ragdoll>() && h.kKalca.GetComponent<Rigidbody>());
        yield return B(3);
        float y = h.kKalca.position.y - h.transform.position.y;
        T("ragdoll yerde", y < .7f && y > -1, y.ToString("F2"));
        Ozetle("BIRIM");
    }

    IEnumerator HareketTesti()
    {
        o.g = default;
        o.g.sapma = o.sapma;
        o.g.hareket = o.Ileri;
        yield return B(1f);
        float v1 = o.hiz.magnitude;
        T("yuruyerek hizlanma", v1 > 2 && v1 < 4.5f, v1.ToString("F2"));
        o.g.kos = true;
        yield return B(1.4f);
        T("kosma", o.hiz.magnitude > v1 + .8f, o.hiz.magnitude.ToString("F2"));
        o.g = default;
        o.g.sapma = o.sapma;
        yield return B(.8f);
        T("durma", o.hiz.magnitude < .2f);
        float y0 = o.Konum.y;
        o.g.zipla = true;
        yield return null;
        float mx = 0;
        for (int k = 0; k < 40; k++)
        {
            mx = Mathf.Max(mx, o.Konum.y - y0);
            yield return null;
        }
        yield return B(.5f);
        T("ziplama", mx > .5f && o.yerde, mx.ToString("F2"));
    }

    IEnumerator SaldiriTesti()
    {
        o.SilahDegistir(o.IlkYakin());
        yield return B(.6f);
        foreach (Yon y in Enum.GetValues(typeof(Yon)))
        {
            Koy(1.35f);
            if (h.KalkanElde) h.kalkanCan = 0;
            float c0 = h.can;
            yield return B(.3f);
            yield return Vur(y);
            T("saldiri " + y, h.can < c0, $"hasar {c0 - h.can:F0} mesafe {Vector3.Distance(o.Konum, h.Konum):F2} {(h.can < c0 ? "" : iz)}");
            yield return Kalksin();
        }
        Koy(5.5f);
        float c1 = h.can;
        yield return Vur(Yon.Sag);
        T("menzil disi vurmaz", h.can == c1);
        foreach (var (sy, bl, bekle) in new[] { (Yon.Sag, Yon.Sol, true), (Yon.Sag, Yon.Sag, false), (Yon.Ust, Yon.Ust, true) })
        {
            Koy(1.35f);
            h.g.savun = true;
            h.g.savunYon = bl;
            float c0 = h.can;
            yield return B(.3f);
            yield return Vur(sy);
            T($"silahla savunma saldiri {sy} blok {bl}", h.can == c0 == bekle, $"{c0 - h.can:F0}");
            h.g.savun = false;
            yield return Kalksin();
            yield return B(1);
        }
        Koy(1.2f);
        h.g.savun = true;
        h.g.savunYon = Yon.Dur;
        yield return B(.4f);
        o.g.tekme = true;
        yield return B(.5f);
        T("tekme savunmayi bozar", h.eylem == Eylem.Sendele, h.eylem.ToString());
        h.g.savun = false;
        yield return B(2);
    }

    IEnumerator YayTesti()
    {
        int mi = o.IlkMenzilli();
        if (mi < 0) yield break;
        o.SilahDegistir(mi);
        yield return B(.6f);
        Koy(18);
        int m0 = o.mermi[mi];
        float c0 = h.can;
        for (int k = 0; k < 4 && h.can == c0; k++)
        {
            Geo.Balistik(o.kGogus.position + Vector3.up * .18f, h.kGogus.position, o.Sil.mermiHiz, 9.81f, out var yn, out _);
            o.atisYon = yn;
            o.g.sapma = Birlik.Aci(yn);
            o.g.saldir = true;
            yield return B(1.8f);
            if (k == 0) T("yay gerilme", o.eylem == Eylem.YayGer && o.ger > .9f, $"{o.eylem} {o.ger:F2}");
            o.g.saldir = false;
            yield return B(1.4f);
        }
        T("ok isabeti 18 m", h.can < c0, $"{c0 - h.can:F0}");
        T("muhimmat azalir", o.mermi[mi] < m0);
    }

    IEnumerator AtTesti(Savas s)
    {
        var at = o.kendiAti;
        T("ata binme", at && o.Bin(at));
        yield return B(1.6f);
        T("at ustunde", o.Atli, o.eylem.ToString());
        if (!o.Atli) yield break;
        at.istHiz = 13;
        float mv = 0;
        bool y1 = false;
        bool y2 = false;
        bool y3 = false;
        for (int k = 0; k < 250; k++)
        {
            mv = Mathf.Max(mv, at.hizi);
            y1 |= at.yuruyus == 1;
            y2 |= at.yuruyus == 2;
            y3 |= at.yuruyus == 3;
            yield return null;
        }
        T("at yuruyus-tiris-dortnal", y1 && y2 && y3, $"{y1} {y2} {y3} hiz {mv:F1}");
        yield return new WaitForEndOfFrame();
        float eg = Vector3.Distance(o.kKalca.position, at.kEyer.position);
        T("binici eyerde", eg < .28f, eg.ToString("F2"));
        at.istHiz = 0;
        yield return B(3);
        T("at durur", at.hizi < .5f);
        yield return AttanSavurma(at);
        at.HasarAl(9999, h, at.Konum + Vector3.up, Vector3.forward);
        yield return null;
        T("at olunce dusme", !o.Atli && o.eylem == Eylem.Yerde, o.eylem.ToString());
        yield return B(4);
        T("ayaga kalkma", o.eylem == Eylem.Yok, o.eylem.ToString());
    }

    IEnumerator AttanSavurma(Binek at)
    {
        o.SilahDegistir(o.IlkYakin());
        yield return B(.7f);
        foreach (var (yan, uz) in new[] { (1f, 1.35f), (-1f, 1.35f), (1f, 1.2f) })
        {
            Vector3 p0 = at.Konum + at.tr.right * (yan * uz) + at.tr.forward * .4f;
            if (Savas.Zemin(p0 + Vector3.up * 3, 9, out var z)) p0 = z;
            Koy(1);
            h.Isinla(p0, o.sapma);
            if (h.KalkanElde) h.kalkanCan = 0;
            o.g.sapma = Birlik.Aci(h.Konum - o.Konum);
            o.g.egim = 24;
            float c0 = h.can;
            yield return B(.5f);
            yield return Vur(yan > 0 ? Yon.Sag : Yon.Sol);
            T($"atli savurma yan {yan} uzak {uz}", h.can < c0, $"hasar {c0 - h.can:F0} {(h.can < c0 ? "" : iz)}");
            yield return Kalksin();
        }
        yield return DortnaldaSavurma(at);
    }

    IEnumerator DortnaldaSavurma(Binek at)
    {
        Vector3 yo = at.tr.forward;
        Vector3 hd = at.Konum + yo * 26 + at.tr.right * 1.25f;
        if (Savas.Zemin(hd + Vector3.up * 6, 19, out var z)) hd = z;
        Koy(1);
        h.Isinla(hd, o.sapma + 180);
        float c0 = h.can;
        at.istSapma = at.sapma;
        at.istHiz = 11;
        o.g.yon = Yon.Sag;
        for (float t = 0; t < 6; t += Time.deltaTime)
        {
            Vector3 d = Geo.Duz(h.Konum - o.Konum);
            float ilr = Vector3.Dot(d, at.tr.forward);
            o.g.sapma = ilr > 1 ? Birlik.Aci(d) : o.sapma + 60;
            o.g.saldir = ilr > 2.6f && ilr < 14;
            yield return null;
            if (ilr < -4) break;
        }
        T("dortnalda savurma", h.can < c0, $"hasar {c0 - h.can:F0} hiz {at.hizi:F1}");
        at.istHiz = 0;
        yield return B(4);
    }

    IEnumerator FormasyonTesti(Savas s)
    {
        var bz = s.ordular[0].birlikler.FirstOrDefault(b => !b.atliBirlik && b.Sayi > 4);
        if (bz == null) yield break;
        foreach (var u in bz.uye) u.yz = new AskerYZ(u, bz);
        float Sapma() => bz.uye.Average(u => Geo.DuzMesafe(bz.YuvaKonum(u), u.Konum));
        foreach (Duzen d in Enum.GetValues(typeof(Duzen)))
        {
            bz.DuzenVer(d);
            Vector3 hd = Birlik.Sinirla(bz.Ort() + s.ordular[0].usYon * (14 * ((int)d % 2 == 0 ? 1 : -1)));
            bz.EmirVer(Emir.Ilerle, hd, bz.yon);
            float t = 0;
            while (t < 16 && !(bz.Vardi && Sapma() < .8f))
            {
                t += Time.deltaTime;
                yield return null;
            }
            T("formasyon " + d, Sapma() < .9f, $"ort sapma {Sapma():F2} m, {t:F1} sn");
        }
    }
}
