using UnityEngine;
using UnityEngine.AI;

/// <summary>Atlilar: birligin dalgasina uyan kargi hucumu, at ustunde kilic, dusmani cember icine alan atli okcu.</summary>
public partial class AskerYZ
{
    float yorY = 1;

    void AtSur(Vector3 yon, float hiz)
    {
        // meydanin sinirina kosan at dayanip kalmasin: iceri kivrilir
        if (hiz > .5f && !Savas.I.DuelloMu && Savas.SinirDisi(s.Konum + yon.normalized * 7))
        {
            Vector3 ice = Geo.Duz(Savas.I.harita.merkez - s.Konum).normalized;
            if (Vector3.Dot(yon, ice) < .3f)
            {
                yon = ice + Vector3.Cross(Vector3.up, ice) * (yorY * .5f);
                hiz = Mathf.Min(hiz, 7);
            }
        }
        s.binek.istSapma = Birlik.Aci(yon);
        s.binek.istHiz = hiz;
    }

    void AtGit(Vector3 p, float hiz)
    {
        Vector3 d = Geo.Duz(p - s.Konum);
        if (yolT < 0) YolSor(p);
        if (koseN > 0)
        {
            KoseIlerle(3);
            d = Geo.Duz(kose[ki] - s.Konum);
        }
        float ac = Mathf.Abs(Mathf.DeltaAngle(s.sapma, Birlik.Aci(d)));
        AtSur(d, hiz * (ac > 60 ? .45f : 1));
    }

    int KargiYeri()
    {
        for (int i = 0; i < s.silahlar.Length; i++)
        {
            if (s.silahlar[i].tip == SilahTip.Kargi) return i;
        }
        return -1;
    }

    void Suvari(float dt)
    {
        int kl = s.IlkYakin();
        if (Savas.I.DuelloMu && hedef != null)
        {
            if (!hedef.Atli && AcilipSoluklan(dt)) return;
            AtliYakin(kl);
            return;
        }
        s.g.saldir = false;
        int ka = KargiYeri();
        if (b.emir != Emir.Hucum)
        {
            SaftaBekle(ka, kl);
            return;
        }
        switch (b.dalga)
        {
            case Birlik.Dalga.Hucum: DalgaylaHucum(ka, kl); break;
            case Birlik.Dalga.Gec:
                AtSur(b.hucumYon, 13);
                s.g.sapma = s.sapma;
                if (hedef != null && Mes(hedef) < 5) AtliVur(kl);
                break;
            case Birlik.Dalga.Meydan:
                if (hedef != null) AtliYakin(kl);
                else AtSur(b.hucumYon, 6);
                break;
            default: SaftaBekle(ka, kl); break;
        }
    }

    float solukT;

    /// <summary>Duelloda yorulan atli yayanin dibinde durmaz: atin hiziyla acilir, soluklanir, sonra yeniden yuklenir.</summary>
    bool AcilipSoluklan(float dt)
    {
        solukT -= dt;
        if (solukT <= 0 && s.dayan < 14) solukT = 4.5f;
        if (solukT <= 0) return false;
        Vector3 m = Savas.I.harita.merkez;
        Vector3 u = Geo.Duz(s.Konum - m).normalized;
        Vector3 yon = Vector3.Cross(Vector3.up, u) * yorY + Geo.Duz(s.Konum - hedef.Konum).normalized * .7f;
        if (Savas.SinirDisi(s.Konum + yon.normalized * 7)) yon = Vector3.Cross(Vector3.up, u) * yorY - u * .8f;
        s.g.saldir = false;
        s.g.sapma = s.sapma;
        AtSur(yon, 8.5f);
        return true;
    }

    void SaftaBekle(int ka, int kl)
    {
        if (hedef != null && Mes(hedef) < 6 && b.dalga != Birlik.Dalga.Toplan)
        {
            AtliYakin(kl);
            return;
        }
        Vector3 y = b.YuvaKonum(s);
        float m = Geo.DuzMesafe(y, s.Konum);
        if (m > 2.2f) AtGit(y, Mathf.Clamp(m * .9f, 1.6f, 12));
        else AtSur(b.Ileri, 0);
        s.g.sapma = s.sapma;
        if (ka >= 0 && s.elde != ka && s.eylem == Eylem.Yok) s.SilahDegistir(ka);
        else if (hedef != null && Mes(hedef) < 4.5f) AtliVur(kl);
    }

    /// <summary>Saf halinde dortnal: ortak yon korunur, son metrelerde herkes onundekine yonelir.</summary>
    void DalgaylaHucum(int ka, int kl)
    {
        if (ka >= 0 && s.elde != ka && s.eylem == Eylem.Yok) s.SilahDegistir(ka);
        Vector3 yon = b.hucumYon;
        float hizi = 14;
        // saf kalsin: one firlayan biraz dizginler
        float onde = Vector3.Dot(s.Konum - b.merkez, b.hucumYon);
        if (onde > 7 && s.binek.hizi > 8) hizi = 9.5f;
        if (hedef != null)
        {
            float d = Mes(hedef);
            Vector3 hv = hedef.Atli ? hedef.binek.HizVek : hedef.hiz;
            Vector3 y = Geo.Duz(hedef.Konum + hv * Mathf.Clamp(d / 14, 0, 1.2f) - s.Konum);
            if (d < 26 && Geo.DuzCos(y, b.hucumYon) > .82f) yon = y;
            s.g.sapma = Birlik.Aci(y);
            s.g.egim = 12;
            if (s.Sil.tip == SilahTip.Kargi) s.g.saldir = d < 30 && d > 1.5f && s.binek.hizi > 6;
            else if (d < 5) AtliVur(kl);
        }
        else s.g.sapma = s.sapma;
        AtSur(yon, hizi);
    }

    void AtliYakin(int kl)
    {
        if (hedef == null) return;
        if (s.elde != kl && s.eylem == Eylem.Yok) s.SilahDegistir(kl);
        float d = Mes(hedef);
        Vector3 y = Geo.Duz(hedef.Konum - s.Konum);
        if (hedef.Atli) AtaYanas(hedef.binek);
        else
        {
            Vector3 yanY = Vector3.Cross(Vector3.up, y.normalized) * yorY;
            AtSur(d > 2.0f ? y : yanY + y.normalized * .12f, d > 6 ? 7.5f : d > 3 ? 4.6f : 2.4f);
        }
        s.g.sapma = Birlik.Aci(y);
        AtliVur(kl);
    }

    /// <summary>Atliya karsi yan yana gelir.</summary>
    void AtaYanas(Binek hb)
    {
        Vector3 sag = new Vector3(hb.Ileri.z, 0, -hb.Ileri.x);
        float taraf = Vector3.Dot(s.Konum - hb.Konum, sag) >= 0 ? 1 : -1;
        Vector3 p = Savas.SinirIci(hb.Konum + sag * (taraf * 1.14f) + hb.HizVek * .3f, 2);
        Vector3 y = Geo.Duz(p - s.Konum);
        float m = y.magnitude;
        // cite dayanan iki atli birbirini sonsuza dek kovalamasin: iceri don
        if (Savas.SinirDisi(s.Konum + s.Ileri * 3.5f))
        {
            AtSur(Geo.Duz(Savas.I.harita.merkez - s.Konum) + sag * taraf * 3, 4.5f);
            return;
        }
        if (m > .55f)
        {
            AtSur(y, Mathf.Clamp(m * 1.6f + hb.hizi * .75f, 2.5f, m > 8 ? 9 : 6));
            return;
        }
        s.binek.istSapma = hb.sapma;
        s.binek.istHiz = Mathf.Max(1.2f, hb.hizi);
    }

    void AtliVur(int kl)
    {
        if (s.elde != kl)
        {
            if (s.eylem == Eylem.Yok || s.eylem == Eylem.KargiHucum) s.SilahDegistir(kl);
            return;
        }
        if (hedef == null) return;
        float d = Mes(hedef);
        Vector3 y = Geo.Duz(hedef.Konum - s.Konum);
        s.g.sapma = Birlik.Aci(y);
        float yanA = Mathf.DeltaAngle(s.sapma, s.g.sapma);
        s.g.egim = hedef.Atli ? -2 : 24;
        Tehdit(d);
        if (s.g.savun) return;
        float mz = Menzil(s);
        if (s.eylem == Eylem.Yok && salT < 0 && d < mz + s.binek.hizi * .35f + .7f)
        {
            s.g.yon = yanA < 0 ? Yon.Sol : Yon.Sag;
            s.g.saldir = true;
        }
        else if (s.eylem == Eylem.Hazirla || s.eylem == Eylem.Hazir)
        {
            float bagil = Mathf.Abs(s.binek.hizi - (hedef.Atli ? hedef.binek.hizi : 0));
            bool v = s.eylem == Eylem.Hazir && d < mz + bagil * .10f || s.et > 3.2f;
            s.g.saldir = !v;
            if (v) salT = Random.Range(.3f, .9f);
        }
    }

    // ---------------------------------------------------------------- atli okcu
    void AtliOkcu(float dt)
    {
        int mi = s.IlkMenzilli();
        if (s.elde != mi && s.eylem == Eylem.Yok) s.SilahDegistir(mi);
        s.g.saldir = false;
        if (b.emir != Emir.Hucum)
        {
            Vector3 y = b.YuvaKonum(s);
            float m = Geo.DuzMesafe(y, s.Konum);
            if (m > 2.2f) AtGit(y, Mathf.Clamp(m * .9f, 1.6f, 12));
            else AtSur(b.Ileri, 0);
        }
        else if (b.karsi != null) CemberCiz(b.karsi.merkez, dt);
        var t = s.silahlar[mi];
        var h = b.ates ? OkHedefi(72 * Savas.HavaMenzil) : null;
        if (h == null)
        {
            s.g.sapma = s.sapma;
            return;
        }
        NisanAl(h, t);
        if (!s.AtisAcisiUygun || !gorus)
        {
            if (s.eylem == Eylem.YayGer) s.g.saldir = true;   // gerili bekle
            return;
        }
        if (s.eylem == Eylem.Yok || s.eylem == Eylem.YayAl) s.g.saldir = nisT < 0;
        else if (s.eylem == Eylem.YayGer)
        {
            s.g.saldir = s.ger < .92f || s.et < .8f;
            if (s.g.saldir) return;
            ayniHedef++;
            nisT = Random.Range(.2f, .7f);
        }
    }

    /// <summary>Hedefin cevresinde menzil kadar uzaktan doner; yaklasan olursa kacar, sinirda ve engelde yon degistirir.</summary>
    void CemberCiz(Vector3 c, float dt)
    {
        float R = 34 + Mathf.Abs(s.tohum) % 5 * 2;
        Vector3 u = Geo.Duz(s.Konum - c);
        float r = u.magnitude;
        u /= Mathf.Max(r, .1f);
        Vector3 te = Vector3.Cross(Vector3.up, u) * yorY;
        Vector3 yon = te + u * Mathf.Clamp((R - r) * .07f, -1.2f, 1.2f);
        var yakin = b.dusmanYakin < 18 ? Savas.I.izgara.EnYakin(s.Konum, 13, s.takim) : null;
        if (yakin != null) yon = Geo.Duz(s.Konum - yakin.Konum).normalized * 1.4f + te * .5f;
        if (Savas.SinirDisi(s.Konum + yon.normalized * 14))
        {
            yorY = -yorY;
            yon = -u * .6f + Vector3.Cross(Vector3.up, u) * yorY;
        }
        Vector3 on = s.Konum + yon.normalized * 7;
        if (!SavasZemin.AcikHat(s.Konum, on) && Savas.IsinButce > 0)
        {
            Savas.IsinButce--;
            if (NavMesh.Raycast(s.Konum, on, out var nh, NavMesh.AllAreas))
            {
                yon += nh.normal * 1.2f;
                if (Random.value < dt * .4f) yorY = -yorY;
            }
        }
        AtSur(yon, yakin != null ? 13 : r > R + 25 ? 12 : 8.5f);
    }
}
