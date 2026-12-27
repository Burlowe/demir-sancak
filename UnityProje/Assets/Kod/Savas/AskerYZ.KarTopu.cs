using UnityEngine;

/// <summary>
/// Kar Topu Savasi: siperden cikip atar, atisini hedefin onune gonderir, kendisine kol kaldiran rakipten siyrilir,
/// cebi bosalinca siper arkasinda yeni kar topu yapar. Tema acikken savas oncesi sataşma atislari da buradadir.
/// </summary>
public partial class AskerYZ
{
    enum KarHal { Yaklas, Siper, Cik, Yap }

    KarHal karHal;
    float karT, siperT, kacT;
    Vector3 siper;
    bool siperVar;
    float kacYan = 1;

    const float KarMenzil = 21, KarIdeal = 13;

    public void KarYedi(Savasci v)
    {
        if (!Savas.I.KarTopuMu) return;
        if (v && Random.value < .6f) hedef = v;
        // isabet alan bir an siper arar
        if (siperVar && Random.value < .5f) KarHalKoy(KarHal.Siper);
    }

    void KarHalKoy(KarHal h)
    {
        karHal = h;
        karT = 0;
    }

    void KarTopuOyna(float dt)
    {
        karT += dt;
        siperT -= dt;
        kacT -= dt;
        if (hedef == null || !hedef.Canli || karT > 4 && Random.value < dt * .5f) hedef = KarHedefi();
        if (hedef == null) return;
        float d = Mes(hedef);
        if (siperT < 0) SiperAra();
        if (s.eylem == Eylem.KarYap)
        {
            Bak(hedef.Konum);
            if (d < 7) s.g.hareket = Geo.Duz(s.Konum - hedef.Konum).normalized;
            return;
        }
        if (KarSiyril(d)) return;
        if (s.mermi[s.elde] <= 0 && karHal != KarHal.Yap) KarHalKoy(KarHal.Yap);
        switch (karHal)
        {
            case KarHal.Yap: KarYapmayaGit(d); break;
            case KarHal.Siper: SiperdeBekle(d); break;
            case KarHal.Cik: CikVeAt(d); break;
            default: KarYaklas(d); break;
        }
    }

    Savasci KarHedefi()
    {
        var iz = Savas.I.izgara;
        int dt = 1 - s.takim;
        Savasci e = null;
        float en = 1e9f;
        for (int i = 0; i < iz.say[dt]; i++)
        {
            var h = iz.taraf[dt][i].s;
            float d = Mes(h) + h.saldiranSay * 1.5f + Random.value * 4 - (h.eylem == Eylem.KarYap ? 5 : 0);
            if (d >= en) continue;
            en = d;
            e = h;
        }
        return e;
    }

    /// <summary>Hedefle arama giren, cok uzak olmayan ve kimsenin tutmadigi bir engel arar.</summary>
    void SiperAra()
    {
        siperT = Random.Range(2.5f, 4.5f);
        siperVar = false;
        float en = 13;
        var l = SavasZemin.engeller;
        for (int i = 0; i < l.Count; i++)
        {
            var g = l[i];
            float d = Geo.DuzMesafe(g.merkez, s.Konum);
            if (d > en || g.boy < .9f || g.yaricap < .25f) continue;
            Vector3 y = Geo.Duz(g.merkez - hedef.Konum);
            float m = y.magnitude;
            if (m < 6 || m > KarMenzil) continue;
            Vector3 p = g.merkez + y / m * (g.yaricap + .7f);
            if (Savas.I.izgara.Say(p, 1.1f, s.takim) > 0 && Geo.DuzKare(p, s.Konum) > 2) continue;
            en = d;
            siper = p;
            siperVar = true;
        }
    }

    void KarYaklas(float d)
    {
        Bak(hedef.Konum);
        if (d > KarMenzil)
        {
            Yurut(hedef.Konum, 2, true);
            return;
        }
        if (siperVar && Random.value < .6f) KarHalKoy(KarHal.Siper);
        else KarHalKoy(KarHal.Cik);
    }

    void SiperdeBekle(float d)
    {
        if (!siperVar || d > KarMenzil + 6)
        {
            KarHalKoy(KarHal.Yaklas);
            return;
        }
        float m = Geo.DuzMesafe(siper, s.Konum);
        if (m > .5f) Yurut(siper, .3f, m > 2);
        Bak(hedef.Konum);
        if (m < 1 && s.mermi[s.elde] < 3 && s.KarYapBasla()) return;
        if (karT > 1.1f + Mathf.Abs(s.tohum) % 5 * .3f) KarHalKoy(KarHal.Cik);
    }

    /// <summary>Yana acilir, kolunu gerer, atar; atistan sonra sipere doner.</summary>
    void CikVeAt(float d)
    {
        if (d > KarMenzil + 3)
        {
            KarHalKoy(KarHal.Yaklas);
            return;
        }
        NisanAl(hedef, s.Sil);
        Vector3 y = Geo.Duz(hedef.Konum - s.Konum) / Mathf.Max(d, .1f);
        Vector3 yanY = Vector3.Cross(Vector3.up, y) * kacYan;
        s.g.hareket = yanY * .7f + y * Mathf.Clamp((d - KarIdeal) * .15f, -.6f, .5f);
        if (s.eylem == Eylem.Yok && nisT < 0 && gorus) s.g.saldir = true;
        else if (s.eylem == Eylem.FirlatHazir)
        {
            s.g.saldir = s.et < tutSure;
            if (s.g.saldir) return;
            nisT = Random.Range(1.3f, 2.8f) * (1.4f - Bec);
            tutSure = Random.Range(.30f, .75f);
            kacYan = Random.value < .5f ? 1 : -1;
            KarHalKoy(siperVar && Random.value < .7f ? KarHal.Siper : KarHal.Cik);
        }
        if (karT > 5) KarHalKoy(KarHal.Yaklas);
    }

    void KarYapmayaGit(float d)
    {
        if (siperVar && Geo.DuzKare(siper, s.Konum) > 1 && karT < 4) Yurut(siper, .3f, true);
        else if (!siperVar && d < 16 && karT < 2.5f)
        {
            s.g.hareket = Geo.Duz(s.Konum - hedef.Konum).normalized;
            s.g.kos = true;
            Bak(s.Konum + s.g.hareket);
        }
        else if (s.eylem == Eylem.Yok) s.KarYapBasla();
        if (s.mermi[s.elde] >= Savasci.KarTopuAzami - 1) KarHalKoy(KarHal.Yaklas);
    }

    /// <summary>Kol kaldirip bana bakan yakin rakip varsa becerisi kadar yana sicrar.</summary>
    bool KarSiyril(float d)
    {
        if (kacT > 0)
        {
            Vector3 y = Geo.Duz(hedef.Konum - s.Konum).normalized;
            s.g.hareket = Vector3.Cross(Vector3.up, y) * kacYan;
            s.g.kos = false;
            return s.eylem == Eylem.Yok;
        }
        if (d > 16 || hedef.eylem != Eylem.FirlatVur || hedef.et > .1f || Geo.DuzCos(hedef.Ileri, s.Konum - hedef.Konum) < .95f) return false;
        if (Random.value > .25f + .5f * Bec) return false;
        kacT = .45f;
        kacYan = Random.value < .5f ? 1 : -1;
        s.g.siyril = Random.value < Bec * .6f && s.dayan > 30;
        s.g.hareket = Vector3.Cross(Vector3.up, Geo.Duz(hedef.Konum - s.Konum).normalized) * kacYan;
        return true;
    }

    // ---------------------------------------------------------------- savas oncesi satasma (tema acikken)
    static float satasT;

    /// <summary>Iki ordu birbirini beklerken arada bir asker karsi tarafa, oyuncu yakindaysa ona kar topu atar.</summary>
    public static void Satas(float dt)
    {
        satasT -= dt;
        if (satasT > 0) return;
        satasT = Random.Range(.8f, 2.6f);
        var l = Savas.I.ordular[Random.value < .5f ? 0 : 1].hepsi;
        if (l.Count == 0) return;
        var a = l[Random.Range(0, l.Count)];
        if (!a.Canli || a.oyuncu || a.Atli || a.eylem != Eylem.Yok || !a.KarTopuAtabilir) return;
        var h = Savas.I.izgara.EnYakin(a.Konum, 34, a.takim);
        Vector3 hedefP = h ? h.Konum + Vector3.up * 1.2f : a.Konum + a.Ileri * 16 + Vector3.up;
        Geo.Balistik(a.Konum + Vector3.up * 1.6f, hedefP, 24, 9.81f, out var y, out _);
        a.atisYon = y;
        a.g.karTopu = true;
    }
}
