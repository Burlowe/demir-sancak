using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum Emir { Koru, Takip, Hucum, Ilerle, Cekil }
public enum Duzen { Saf, Kalkan, Kama, Genis }

/// <summary>Ayni sinifin birligi: emirler ve formasyon capasinin yuruyusu. Parcalar: Duzen (yuvalar), Moral, Suvari (hucum dalgalari).</summary>
public partial class Birlik
{
    public static readonly string[] EmirAd = { "Pozisyonu koru", "Beni takip et", "Hücum", "Konuma ilerle", "Geri çekil" };
    public static readonly string[] DuzenAd = { "Saf düzeni", "Kalkan duvarı", "Kama", "Geniş aralık" };

    public Ordu ordu;
    public Sinif sinif;
    public string ad;
    public readonly List<Savasci> uye = new List<Savasci>(48);
    public Emir emir = Emir.Koru;
    public Duzen duzen = Duzen.Saf;
    public bool ates = true, atliBirlik;
    public Vector3 capa, hedef, merkez;
    public float yon, hedefYon;
    public int bas;
    public float gucOran = 1;
    /// <summary>Son birkac saniyede yakin dovus temasi var.</summary>
    public bool temas;
    public Savasci lider;
    public bool ozelYol;
    public bool secili = true;
    public float sonTemas = -99, sonOk = -99;

    /// <summary>Hucumda dusmana yetisti: askerler saftan ayrilip dovusebilir. Uzakta duzen korunur.</summary>
    [System.NonSerialized] public bool serbest;
    /// <summary>En yakin dusman birligi (birkac kez/sn tazelenir) ve ona uzaklik.</summary>
    [System.NonSerialized] public Birlik karsi;
    [System.NonSerialized] public float karsiMesafe = 999;
    /// <summary>Birlige en yakin dusman askerinin uzakligi.</summary>
    [System.NonSerialized] public float dusmanYakin = 999;
    /// <summary>Yuksekte dovusmenin hasara etkisi (-0,14 .. +0,16).</summary>
    [System.NonSerialized] public float yukseltiK;

    float yolT, bakT, gerilme;
    readonly Vector3[] kose = new Vector3[24];
    int koseN, ki;
    static NavMeshPath np;

    public int Sayi => uye.Count;
    public Vector3 Ileri => Geo.Yonden(yon);
    public bool OkcuMu => sinif == Sinif.Okcu;

    public static float Aci(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

    public static Vector3 Sinirla(Vector3 p)
    {
        p = Savas.SinirIci(p, 12);
        if (NavMesh.SamplePosition(p, out var h, 25, NavMesh.AllAreas)) p = h.position;
        return p;
    }

    public void EmirVer(Emir e, Vector3? p = null, float? y = null)
    {
        bool degisti = emir != e;
        emir = e;
        switch (e)
        {
            case Emir.Koru:
                hedef = capa = Ort();
                hedefYon = y ?? yon;
                break;
            case Emir.Ilerle:
                hedef = p ?? capa;
                hedefYon = y ?? (Geo.DuzKare(hedef, Ort()) > 4 ? Aci(hedef - Ort()) : yon);
                if (Geo.DuzKare(capa, Ort()) > 400) capa = Ort();
                break;
            case Emir.Cekil:
                capa = Ort();
                hedef = p ?? Sinirla(capa + ordu.usYon * 65);
                hedefYon = Aci(-ordu.usYon);
                break;
            case Emir.Hucum:
                if (degisti) capa = Ort();
                DalgaBasla();
                break;
        }
        if (y.HasValue) hedefYon = y.Value;
        serbest = false;
        koseN = 0;
        yolT = 0;
        bakT = 0;
        Diz(true);
    }

    public void DuzenVer(Duzen d)
    {
        duzen = d;
        Diz(true);
    }

    public Vector3 Ort()
    {
        if (uye.Count == 0) return capa;
        Vector3 s = Vector3.zero;
        for (int i = 0; i < uye.Count; i++) s += uye[i].Konum;
        return s / uye.Count;
    }

    // ---------------------------------------------------------------- ana adim
    public void Adim(float dt)
    {
        Ayikla();
        if (uye.Count == 0) return;
        DizAdim(dt);
        temas = Time.time - sonTemas < 3;
        bakT -= dt;
        if (bakT < 0)
        {
            bakT = .35f + Random.value * .1f;
            CevreyeBak();
        }
        MoralAdim(dt);
        if (bozgun) return;
        if (emir == Emir.Takip) TakipAdim();
        if (emir == Emir.Hucum && !Savas.I.KusatmaMi) HucumAdim(dt);
        else CapaYuru(dt, DuzHiz);
    }

    /// <summary>Dusenleri listeden cikarir, agirlik merkezini hesaplar.</summary>
    void Ayikla()
    {
        Vector3 t = Vector3.zero;
        int k = 0;
        for (int i = 0; i < uye.Count; i++)
        {
            var u = uye[i];
            if (!u || !u.Canli) continue;
            uye[k++] = u;
            t += u.Konum;
        }
        if (k < uye.Count) uye.RemoveRange(k, uye.Count - k);
        if (k > 0) merkez = t / k;
    }

    void CevreyeBak()
    {
        karsi = ordu.dusman.EnYakinBirlik(merkez, this);
        karsiMesafe = karsi != null ? Geo.DuzMesafe(karsi.merkez, merkez) : 999;
        dusmanYakin = EnYakinDusman();
        yukseltiK = karsiMesafe < 34 ? Mathf.Clamp((merkez.y - karsi.merkez.y) * .07f, -.14f, .16f) : 0;
        gerilme = 0;
        for (int i = 0; i < uye.Count; i++) gerilme += Mathf.Min(12, Geo.DuzMesafe(YuvaKonum(uye[i]), uye[i].Konum));
        gerilme /= uye.Count;
    }

    /// <summary>Birligin herhangi bir askerine en yakin dusman (ucuz: merkezden olcup yayilimi cikarir).</summary>
    float EnYakinDusman()
    {
        var iz = Savas.I.izgara;
        int d = 1 - ordu.takim;
        var l = iz.taraf[d];
        float en = 1e9f;
        for (int i = 0; i < iz.say[d]; i++)
        {
            float x = l[i].x - merkez.x;
            float z = l[i].z - merkez.z;
            float m = x * x + z * z;
            if (m < en) en = m;
        }
        return Mathf.Max(0, Mathf.Sqrt(en) - uye.Count * .12f);
    }

    void TakipAdim()
    {
        var o = ordu.komutan;
        if (!o || !o.Canli)
        {
            emir = Emir.Koru;
            return;
        }
        float vz = o.Atli ? o.binek.hizi : o.hiz.magnitude;
        Vector3 ili = vz > 1 ? Geo.Duz(o.Atli ? o.binek.HizVek : o.hiz).normalized : Ileri;
        Vector3 h = o.Konum + Quaternion.LookRotation(ili) * ordu.TakipOfs(this);
        if ((h - hedef).sqrMagnitude <= 6) return;
        hedef = h;
        if (vz > 1) hedefYon = Aci(ili);
        yolT = Mathf.Min(yolT, .1f);
    }

    // ---------------------------------------------------------------- hucum
    const float SaldiriMesafe = 17, KopmaMesafe = 27;

    void HucumAdim(float dt)
    {
        if (karsi == null)
        {
            CapaYuru(dt, DuzHiz);
            return;
        }
        if (atliBirlik && sinif != Sinif.AtliOkcu)
        {
            DalgaAdim(dt);
            return;
        }
        if (OkcuMu)
        {
            OkcuHucum(dt);
            return;
        }
        if (duzen == Duzen.Kalkan && !sarsik && Sayi > 5 && !karsi.bozgun)
        {
            DuvarYuru(dt);
            return;
        }
        if (!serbest && (dusmanYakin < SaldiriMesafe || temas))
        {
            serbest = true;
            if (Sayi > 5) Ses.Cal("hucum_kukre", merkez, .8f);
        }
        else if (serbest && dusmanYakin > KopmaMesafe && !temas) serbest = false;
        hedef = karsi.merkez;
        hedefYon = Aci(karsi.merkez - merkez);
        if (serbest)
        {
            // dovusurken capa birligin onunde kalir; bosalan yerler ona gore dolar
            capa = Vector3.MoveTowards(capa, merkez + (hedef - merkez).normalized * 3, dt * 8);
            yon = Mathf.MoveTowardsAngle(yon, hedefYon, 60 * dt);
            return;
        }
        CapaYuru(dt, karsiMesafe < 45 ? 4.3f : 3.6f);
    }

    /// <summary>Kalkan duvari hucumda dagilmaz: temasa dek yurur, sonra karis karis iter.</summary>
    void DuvarYuru(float dt)
    {
        serbest = false;
        hedef = karsi.merkez;
        hedefYon = Aci(karsi.merkez - merkez);
        if (dusmanYakin > 2.2f && !temas)
        {
            CapaYuru(dt, 2.2f);
            return;
        }
        yon = Mathf.MoveTowardsAngle(yon, hedefYon, 35 * dt);
        capa += Geo.Duz(hedef - capa).normalized * (dt * (dusmanYakin > 1.5f ? 1.1f : .38f));
        if (SavasZemin.Zemin(capa + Vector3.up * 4, 30, out var z)) capa.y = z.y;
    }

    /// <summary>Okcular hucumda bile mesafelerini korur: menzile girer, sikistirilinca dost piyadenin ardina kacar.</summary>
    void OkcuHucum(float dt)
    {
        const float uygun = 52;
        serbest = false;
        Vector3 y = Geo.Duz(karsi.merkez - merkez);
        float m = Mathf.Max(.1f, y.magnitude);
        hedefYon = Aci(y);
        // siginacak dost piyade varsa arkasina cekilir; yoksa durur, atar, yetisene kiliciyla karsi koyar
        if (dusmanYakin < 20 && OkcuSiginak(y / m, out var siginak))
        {
            hedef = siginak;
            CapaYuru(dt, 4.3f);
            return;
        }
        if (m > uygun + 8) hedef = karsi.merkez - y / m * uygun;
        else if (m > uygun - 14) hedef = capa;
        CapaYuru(dt, 3.6f);
    }

    /// <summary>En yakin dost yakin dovus birliginin tehdide gore arkasi.</summary>
    bool OkcuSiginak(Vector3 tehditYon, out Vector3 p)
    {
        Birlik e = null;
        float ed = 45;
        for (int i = 0; i < ordu.birlikler.Count; i++)
        {
            var b = ordu.birlikler[i];
            if (b == this || b.Sayi < 4 || b.OkcuMu || b.atliBirlik || b.bozgun) continue;
            float d = Geo.DuzMesafe(b.merkez, merkez);
            if (d >= ed) continue;
            ed = d;
            e = b;
        }
        p = e != null ? Sinirla(e.merkez - tehditYon * 13) : merkez;
        return e != null;
    }

    // ---------------------------------------------------------------- capa yuruyusu
    float DuzHiz
    {
        get
        {
            if (atliBirlik) return emir == Emir.Takip ? 11 : 8;
            if (duzen == Duzen.Kalkan) return 1.9f;
            return emir == Emir.Takip || emir == Emir.Cekil ? 4.6f : 3.3f;
        }
    }

    /// <summary>Capa yola gore ilerler; geride kalanlar varsa yavaslar ki saf dagilmasin.</summary>
    void CapaYuru(float dt, float v)
    {
        float m = Geo.DuzMesafe(hedef, capa);
        if (m <= .3f)
        {
            yon = Mathf.MoveTowardsAngle(yon, hedefYon, 80 * dt);
            return;
        }
        yolT -= dt;
        if (yolT <= 0) YolBul();
        Vector3 ht = ki < koseN ? kose[ki] : hedef;
        Vector3 d = Geo.Duz(ht - capa);
        if (ki < koseN - 1 && d.sqrMagnitude < 2.3f) ki++;
        v *= Mathf.Clamp(1.35f - gerilme / (atliBirlik ? 9f : 4.5f), .12f, 1);
        capa += d.normalized * Mathf.Min(v * dt, m);
        bool donerek = m > 5 && emir != Emir.Cekil && !(OkcuMu && dusmanYakin < 24);
        yon = donerek ? Mathf.MoveTowardsAngle(yon, Aci(d), 60 * dt) : Mathf.MoveTowardsAngle(yon, hedefYon, 90 * dt);
        if (SavasZemin.Zemin(capa + Vector3.up * 4, 30, out var z)) capa.y = z.y;
    }

    void YolBul()
    {
        yolT = 1.2f + Random.value * .3f;
        koseN = 0;
        ki = 0;
        if (SavasZemin.AcikHat(capa, hedef, 200)) return;
        if (!NavMesh.Raycast(capa, hedef, out _, NavMesh.AllAreas)) return;
        if (np == null) np = new NavMeshPath();
        if (!NavMesh.CalculatePath(capa, hedef, NavMesh.AllAreas, np)) return;
        koseN = np.GetCornersNonAlloc(kose);
        ki = koseN > 1 ? 1 : 0;
    }

    // ---------------------------------------------------------------- ozet
    public bool Vardi => Geo.DuzMesafe(hedef, merkez) < 7 + uye.Count * .1f;

    public float Can()
    {
        float a = 0;
        float b = 0;
        for (int i = 0; i < uye.Count; i++)
        {
            a += uye[i].can;
            b += uye[i].canMax;
        }
        return b > 0 ? a / b : 0;
    }

    public float Guc()
    {
        float g = 0;
        for (int i = 0; i < uye.Count; i++) g += Mathf.Max(30, uye[i].birim.fiyat) * (.4f + .6f * uye[i].can / uye[i].canMax);
        return g;
    }
}
