using UnityEngine;

/// <summary>
/// Suvari hucum dalgalari: toplan, saf halinde dortnala kalk, dusmanin icinden gec, uzakta yeniden toplan.
/// Dikili mizrak hattina onden girilmez; yandan ya da baska bir birlige hucum edilir.
/// </summary>
public partial class Birlik
{
    public enum Dalga { Toplan, Hucum, Gec, Meydan }

    [System.NonSerialized] public Dalga dalga;
    [System.NonSerialized] public int dalgaNo;
    /// <summary>Bu dalganin hucum yonu (birim) ve baslangic noktasi.</summary>
    [System.NonSerialized] public Vector3 hucumYon = Vector3.forward, hucumBas;
    [System.NonSerialized] public Birlik hucumHedef;
    float dalgaT, takilT;

    const float KalkisMesafe = 46;

    void DalgaBasla()
    {
        dalga = Dalga.Toplan;
        dalgaT = 0;
        takilT = 0;
        hucumHedef = null;
    }

    void DalgaAdim(float dt)
    {
        dalgaT += dt;
        if (hucumHedef == null || hucumHedef.Sayi == 0 || hucumHedef.dagildi) hucumHedef = SuvariHedefi();
        if (hucumHedef == null) return;
        switch (dalga)
        {
            case Dalga.Toplan: ToplanAdim(dt); break;
            case Dalga.Hucum: DalgaHucum(dt); break;
            case Dalga.Gec: GecAdim(dt); break;
            default: MeydanAdim(); break;
        }
    }

    /// <summary>Okcu ve bozulmus birlikler en iyi av; mizrak hatti en kotusu.</summary>
    Birlik SuvariHedefi()
    {
        Birlik e = null;
        float en = 1e9f;
        var l = ordu.dusman.birlikler;
        for (int i = 0; i < l.Count; i++)
        {
            var b = l[i];
            if (b.Sayi == 0 || b.dagildi && l.Count > 1) continue;
            float p = Geo.DuzMesafe(b.merkez, merkez);
            if (b.sinif == Sinif.Okcu) p -= 40;
            if (b.sinif == Sinif.AtliOkcu) p += 40;
            if (b.sinif == Sinif.Mizrakli) p += OndenMi(b, merkez) ? 75 : 12;
            if (b.duzen == Duzen.Kalkan && OndenMi(b, merkez)) p += 25;
            if (b.temas) p -= 14;                       // baskasiyla mesgul: arkasindan vur
            if (b.sarsik || b.bozgun) p -= 12;
            if (p >= en) continue;
            en = p;
            e = b;
        }
        return e;
    }

    static bool OndenMi(Birlik b, Vector3 p) => Geo.DuzCos(b.Ileri, p - b.merkez) > .35f;

    void ToplanAdim(float dt)
    {
        Vector3 y = Geo.Duz(hucumHedef.merkez - merkez);
        float m = Mathf.Max(.1f, y.magnitude);
        y /= m;
        if (m < KalkisMesafe * .8f && dalgaT < 6)
        {
            // hizlanacak yer yok: geri acil; mizraga onden bakiyorsak yana kay
            Vector3 kac = -y;
            if (hucumHedef.sinif == Sinif.Mizrakli && OndenMi(hucumHedef, merkez)) kac = (Vector3.Cross(Vector3.up, y) * YanSec(y) - y * .4f).normalized;
            hedef = Savas.SinirIci(hucumHedef.merkez + kac * (KalkisMesafe + 10), 10);
            capa = Vector3.MoveTowards(capa, hedef, 9 * dt);
            yon = Mathf.MoveTowardsAngle(yon, Aci(hedef - merkez), 120 * dt);
            if (SavasZemin.Zemin(capa + Vector3.up * 5, 30, out var z)) capa.y = z.y;
            return;
        }
        if (m > KalkisMesafe + 34)
        {
            hedef = hucumHedef.merkez;
            hedefYon = Aci(y);
            CapaYuru(dt, 8.5f);
            dalgaT = Mathf.Min(dalgaT, 3);
            return;
        }
        yon = Mathf.MoveTowardsAngle(yon, Aci(y), 90 * dt);
        bool duzenli = gerilme < 3.4f && dalgaT > 1.2f;
        if (duzenli || dalgaT > 7) Kalk(y);
    }

    float YanSec(Vector3 y)
    {
        Vector3 sag = Vector3.Cross(Vector3.up, y);
        return Vector3.Dot(merkez - Savas.I.harita.merkez, sag) > 0 ? -1 : 1;
    }

    void Kalk(Vector3 y)
    {
        dalga = Dalga.Hucum;
        dalgaT = 0;
        takilT = 0;
        dalgaNo++;
        hucumYon = y;
        hucumBas = merkez;
        Ses.Cal(ordu.takim == 0 ? "boru_hucum" : "boru_dusman", merkez, .5f, 1.2f);
    }

    void DalgaHucum(float dt)
    {
        Vector3 y = Geo.Duz(hucumHedef.merkez - merkez);
        float m = y.magnitude;
        if (m > 9) hucumYon = Vector3.RotateTowards(hucumYon, y / m, .5f * dt, 0);
        capa = merkez + hucumYon * 6;
        yon = Aci(hucumYon);
        TakilBak(dt);
        bool gecti = Vector3.Dot(y, hucumYon) < -4;
        if (takilT > 1.1f) DalgaKoy(Dalga.Meydan);
        else if (gecti || dalgaT > 11) DalgaKoy(Dalga.Gec);
        else if (m > 60 && Savas.SinirDisi(merkez + hucumYon * 12)) DalgaBasla();     // hedef cok uzaklasti, yon bayatladi
    }

    void GecAdim(float dt)
    {
        capa = merkez + hucumYon * 8;
        yon = Aci(hucumYon);
        TakilBak(dt);
        if (takilT > 1.3f && dusmanYakin < 5)
        {
            DalgaKoy(Dalga.Meydan);
            return;
        }
        bool acildi = Geo.DuzMesafe(merkez, hucumHedef.merkez) > 32 || Savas.SinirDisi(merkez + hucumYon * 14);
        if (acildi || dalgaT > 5)
        {
            capa = merkez;
            Diz(true);
            DalgaKoy(Dalga.Toplan);
        }
    }

    /// <summary>Kalabaliga saplanan suvari kisa sure dovusur, sonra yarip cikar; durup kalmak olumdur.</summary>
    void MeydanAdim()
    {
        capa = merkez;
        bool azDusman = karsi != null && karsi.Sayi < Sayi && karsi.sinif != Sinif.Mizrakli;
        if (dalgaT < (azDusman ? 12 : 5.5f)) return;
        hucumYon = CikisYonu();
        DalgaKoy(Dalga.Gec);
    }

    /// <summary>En az dusmanin durdugu yon.</summary>
    Vector3 CikisYonu()
    {
        Vector3 e = hucumYon;
        float en = 1e9f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 y = Geo.Yonden(i * 45);
            Vector3 p = merkez + y * 13;
            float q = Savas.I.izgara.Say(p, 9, 1 - ordu.takim) * 2 - Vector3.Dot(y, hucumYon) * 2.5f;
            if (Savas.SinirDisi(merkez + y * 34)) q += 14;
            if (!SavasZemin.AcikHat(merkez, p)) q += 5;
            if (q >= en) continue;
            en = q;
            e = y;
        }
        return e;
    }

    void TakilBak(float dt)
    {
        float v = 0;
        int n = 0;
        for (int i = 0; i < uye.Count; i++)
        {
            if (!uye[i].Atli) continue;
            v += uye[i].binek.hizi;
            n++;
        }
        bool yavas = n == 0 || v / n < 3.2f;
        takilT = yavas && dalgaT > 2.2f ? takilT + dt : 0;
    }

    void DalgaKoy(Dalga d)
    {
        dalga = d;
        dalgaT = 0;
        takilT = 0;
    }
}
