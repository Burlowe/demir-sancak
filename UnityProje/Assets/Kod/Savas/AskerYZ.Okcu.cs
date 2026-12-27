using UnityEngine;

/// <summary>Okcular: hedef secimi, balistik nisan ve hata payi, gorus hatti, yay ve arbalet kullanimi, sikisinca yakin dovus.</summary>
public partial class AskerYZ
{
    float nisT, uzakT, gorusT, okHT, tutSure = 1;
    bool gorus = true;
    Savasci okH;
    int ayniHedef;
    float onculuk = 1;

    const int GorusMaske = 1 << 8 | 1 << 9;

    /// <summary>Yeni hedefe ilk oklar kaba atilir; her atista menzil bulunur. Oyuncuya karsi pay daha buyuktur.</summary>
    public float IlkAtisHatasi
    {
        get
        {
            if (okH == null) return 0;
            float k = okH.oyuncu ? 1.9f : 1.0f;
            return k / (1 + ayniHedef * .9f) * (1.2f - Bec * .6f);
        }
    }

    Savasci OkHedefi(float menz)
    {
        if (okH != null && okH.Canli && okHT > Time.time && Mes(okH) < menz) return okH;
        okHT = Time.time + Random.Range(2.5f, 4.5f);
        var eski = okH;
        okH = null;
        var iz = Savas.I.izgara;
        int dt = 1 - s.takim;
        var l = iz.taraf[dt];
        int n = iz.say[dt];
        int k = Mathf.Min(16, n);
        int of = n > 0 ? Random.Range(0, n) : 0;
        float en = 1e9f;
        for (int i = 0; i < k; i++)
        {
            var h = l[(of + i * 7) % n].s;
            if (!h.Canli) continue;
            float d = Mes(h);
            if (d > menz) continue;
            float q = d + OkPuani(h, d);
            if (q >= en) continue;
            en = q;
            okH = h;
        }
        if (okH == null) okH = iz.EnYakin(s.Konum, Mathf.Min(menz, 60), s.takim);
        if (okH != eski)
        {
            ayniHedef = 0;
            onculuk = Mathf.Lerp(Random.Range(.55f, 1.25f), 1, Bec);
        }
        gorusT = 0;
        return okH;
    }

    float OkPuani(Savasci h, float d)
    {
        float q = 0;
        if (h.KalkanElde && Geo.DuzCos(h.Ileri, s.Konum - h.Konum) > .64f) q += 22;
        if (h.yz != null && h.yz.kaciyor) q += 25;
        if (h.Atli && d < 40) q -= 18;
        if (h.oyuncu) q += 10;
        if (h.saldiranSay > 0) q += 8;            // dostla ic ice: vurma tehlikesi
        return q;
    }

    void NisanAl(Savasci h, SilahT t)
    {
        Vector3 p = s.Konum + Vector3.up * (s.Atli ? 2.2f : 1.5f);
        Vector3 hd = h.Konum + Vector3.up * (h.Atli ? 1.75f : 1.2f);
        Vector3 hv = h.Atli ? h.binek.HizVek : h.hiz;
        Geo.Balistik(p, hd, t.mermiHiz, 9.81f, out var y, out float su);
        if (hv.sqrMagnitude > .5f) Geo.Balistik(p, hd + hv * (su * onculuk), t.mermiHiz, 9.81f, out y, out su);
        s.atisYon = y;
        s.g.sapma = Mathf.Atan2(y.x, y.z) * Mathf.Rad2Deg;
        s.g.egim = -Mathf.Asin(Mathf.Clamp(y.y, -1, 1)) * Mathf.Rad2Deg;
        if (gorusT < 0) GorusBak(p, hd, y);
    }

    /// <summary>Okun yolu arazi ya da duvarla kesiliyor mu? Seyrek sorulur; acik arazide yalniz yukseklik dizisine bakilir.</summary>
    void GorusBak(Vector3 p, Vector3 hd, Vector3 y)
    {
        gorusT = .8f + Random.value * .6f;
        float m = Vector3.Distance(p, hd);
        if (m < 60 && DuzGorus(p, hd, m))
        {
            gorus = true;
            return;
        }
        if (Savas.IsinButce <= 0)
        {
            gorusT = .1f;
            return;
        }
        Savas.IsinButce--;
        gorus = !Physics.Linecast(p + y * .5f, p + y * Mathf.Min(22, m * .5f), GorusMaske);
        if (gorus && m <= 45) gorus = !Physics.Linecast(hd - (hd - p).normalized * .3f + Vector3.up * .1f, p, GorusMaske);
    }

    static bool DuzGorus(Vector3 p, Vector3 h, float m)
    {
        int n = Mathf.CeilToInt(m / 3);
        for (int i = 0; i < n; i++)
        {
            if (SavasZemin.CarpabilirMi(Vector3.Lerp(p, h, i / (float)n) + Vector3.up * 1.3f, Vector3.Lerp(p, h, (i + 1f) / n) + Vector3.up * 1.3f)) return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- yaya okcu
    void Okcu(float dt, bool tutS)
    {
        int mi = s.IlkMenzilli();
        if (hedef != null && Mes(hedef) < 4.2f && Mathf.Abs(hedef.Konum.y - s.Konum.y) < 2 && s.eylem != Eylem.YayBirak)
        {
            if (s.elde == mi) s.SilahDegistir(s.IlkYakin());
            Yakin(dt, tutS);
            uzakT = 0;
            return;
        }
        uzakT += dt;
        if (s.elde != mi && (uzakT > 1.2f || hedef == null)) s.SilahDegistir(mi);
        float yuvaM = Geo.DuzMesafe(b.YuvaKonum(s), s.Konum);
        bool hareketli = yuvaM > 1.6f;
        var t = s.silahlar[mi];
        var h = b.ates ? OkHedefi(t.tip == SilahTip.Arbalet ? 95 : 105 * Savas.HavaMenzil) : null;
        if (hareketli)
        {
            YuvayaGit();
            if (s.eylem == Eylem.YayGer) s.g.tekme = true;   // kosarken gerili yay indirilir
            return;
        }
        if (h == null || s.elde != mi)
        {
            YuvayaGit();
            return;
        }
        if (yuvaM > .5f && s.eylem == Eylem.Yok) s.g.hareket = Geo.Duz(b.YuvaKonum(s) - s.Konum).normalized * .5f;
        NisanAl(h, t);
        if (!gorus)
        {
            okHT = 0;
            s.g.saldir = false;
            return;
        }
        Atis(t, 1);
    }

    /// <summary>Yay: ger, tut, birak. Arbalet: nisan al, bekle, birak.</summary>
    void Atis(SilahT t, float acele)
    {
        if (t.tip == SilahTip.Yay)
        {
            if (s.eylem == Eylem.Yok || s.eylem == Eylem.YayAl) s.g.saldir = nisT < 0;
            else if (s.eylem == Eylem.YayGer)
            {
                s.g.saldir = s.ger < .97f || s.et < tutSure;
                if (s.g.saldir) return;
                ayniHedef++;
                nisT = Random.Range(.15f, .8f) * (1.4f - Bec) * acele;
                tutSure = Random.Range(.9f, 1.8f) * (1.3f - Bec * .5f) * acele;
            }
            return;
        }
        if (s.eylem == Eylem.ArbNisan)
        {
            s.g.nisan = true;
            s.g.saldir = s.et > tutSure;
            if (!s.g.saldir) return;
            ayniHedef++;
            tutSure = Random.Range(.5f, 1.4f);
        }
        else if (s.eylem == Eylem.Yok) s.g.nisan = true;
    }
}
