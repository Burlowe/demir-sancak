using UnityEngine;

/// <summary>Piyade: cirit atma, saf disiplini, saldiri mesafesi, halka duzeni, vurus ve zincir secimi, atliya karsi mizrak dikme.</summary>
public partial class AskerYZ
{
    bool zincirNiyet;
    int zincirNo = -1;

    void Yaya(float dt, bool tutS)
    {
        int fi = s.IlkMenzilli();
        if (s.Sil.tip == SilahTip.Firlat && fi < 0) s.SilahDegistir(s.IlkYakin());
        if (s.Sil.tip == SilahTip.Kargi && s.eylem == Eylem.Yok) s.SilahDegistir(s.IlkYakin());
        if (hedef == null)
        {
            if (s.Sil.tip == SilahTip.Firlat && s.eylem == Eylem.Yok && b.dusmanYakin > 40) s.SilahDegistir(s.IlkYakin());
            YuvayaGit();
            MizrakDik();
            return;
        }
        float d = Mes(hedef);
        if (fi >= 0 && b.ates && d > 6.5f && d < 24 && s.eylem != Eylem.Vur)
        {
            CiritAt(fi);
            return;
        }
        if (s.Sil.tip == SilahTip.Firlat && (d < 6.5f || !b.ates)) s.SilahDegistir(s.IlkYakin());
        Yakin(dt, tutS);
    }

    void CiritAt(int fi)
    {
        if (s.elde != fi) s.SilahDegistir(fi);
        NisanAl(hedef, s.silahlar[fi]);
        if (s.eylem == Eylem.Yok && nisT < 0) s.g.saldir = true;
        else if (s.eylem == Eylem.FirlatHazir)
        {
            s.g.saldir = s.et < .55f;
            if (!s.g.saldir) nisT = Random.Range(.6f, 1.8f);
        }
        if (b.serbest) s.g.hareket = Geo.Duz(hedef.Konum - s.Konum).normalized * .9f;
    }

    // ---------------------------------------------------------------- atliya karsi mizrak
    void MizrakDik()
    {
        if (s.Sil.tip != SilahTip.Mizrak || s.eylem != Eylem.Yok && s.eylem != Eylem.Hazir && s.eylem != Eylem.Hazirla) return;
        var a = Savas.I.EnYakinAtli(s.Konum, 24, s.takim);
        if (a == null || a.binek.hizi < 5) return;
        if (Geo.DuzCos(a.binek.Ileri, s.Konum - a.Konum) < .8f) return;
        mizrakDik = true;
        Bak(a.Konum);
        s.g.hareket = Vector3.zero;
        s.g.saldir = false;
    }

    // ---------------------------------------------------------------- yakin dovus
    static float Menzil(Savasci q) => q.Sil.uzun + (q.Sil.tip == SilahTip.Mizrak ? .55f : .62f) + (q.Atli ? -.06f : 0);

    void Yakin(float dt, bool tutS)
    {
        var h = hedef;
        float d = Mes(h);
        float menz = Menzil(s) + (h.Atli ? .45f : 0);
        bool hur = b.serbest || gorev != Gorev.Yok;
        if (d > 9 && !hur)
        {
            YuvayaGit();
            MizrakDik();
            return;
        }
        MizrakDik();
        if (mizrakDik) return;
        HedefeBak(h, d);
        Tehdit(d);
        if (s.eylem == Eylem.Savun && savK > 0) s.g.savun = true;
        if (Bekleyen(h, d, menz)) return;
        YerTut(h, d, menz, hur);
        if (s.g.savun)
        {
            KalkanDarbesi(h, d);
            return;
        }
        Saldir(h, d, menz);
        if (s.eylem == Eylem.Yok && d < 1.25f && h.eylem == Eylem.Savun && s.dayan > 35 && Random.value < dt * .55f * Bec) s.g.tekme = true;
    }

    void HedefeBak(Savasci h, float d)
    {
        Bak(h.Konum + (h.Atli ? h.binek.HizVek : h.hiz) * .12f);
        float y = h.Konum.y + (h.Atli ? 1.9f : 1.3f) - (s.Konum.y + 1.35f);
        s.g.egim = -Mathf.Atan2(y, Mathf.Max(.8f, d)) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Bir hedefe ayni anda kac kisi vurabilir? Kalkan duvarinin icindekine yalniz karsisindaki, safta durana iki, acik verene ve oyuncuya (zorluga gore) daha cok.
    /// Mizrak ikinci siradan uzandigi icin fazladan bir yer bulur.
    /// </summary>
    int SaldiranSiniri(Savasci h)
    {
        int yer = h.Atli ? 4 : h.oyuncu ? 2 + Savas.Zorluk : h.Acikta ? 3 : h.yz != null && h.yz.DuvarIcinde ? 1 : 2;
        return s.Sil.tip == SilahTip.Mizrak ? yer + 1 : yer;
    }

    /// <summary>Hedefin cevresi doluysa ikinci sirada bekler: mizrakli omuz ustunden saplar, digerleri acik kollar.</summary>
    bool Bekleyen(Savasci h, float d, float menz)
    {
        int yer = SaldiranSiniri(h);
        if (halkaSira < yer || d < menz - .25f || d > 7) return false;
        Vector3 y = Geo.Duz(h.Konum - s.Konum) / Mathf.Max(d, .01f);
        if (yanT < 0)
        {
            yanT = Random.Range(1f, 2.4f);
            yan = Random.value < .5f ? -1 : 1;
        }
        if (s.g.savun) return true;
        float uzak = menz + 1.3f;
        s.g.hareket = Vector3.Cross(Vector3.up, y) * (yan * .55f) + y * Mathf.Clamp((d - uzak) * .6f, -.7f, .7f);
        return true;
    }

    /// <summary>Silahin istedigi mesafede kalir: mizrak uzakta, kama dipte. Saf bagini koparmaz.</summary>
    void YerTut(Savasci h, float d, float menz, bool hur)
    {
        if (!(hur && gorev == Gorev.Yok) && SafaDon()) return;
        Vector3 y = Geo.Duz(h.Konum - s.Konum) / Mathf.Max(d, .01f);
        Vector3 yanY = Vector3.Cross(Vector3.up, y);
        float ideal = menz * .80f + .1f;
        if (h.Sil.tip == SilahTip.Mizrak && s.Sil.tip != SilahTip.Mizrak && bec > .52f) ideal *= .72f;   // usta asker mizragin icine girer
        float yakin = Mathf.Max(ideal * .55f, s.kim.yakinSinir * .95f);
        if (yanT < 0)
        {
            yanT = Random.Range(.6f, 1.8f);
            yan = Random.value < .5f ? 0 : Random.Range(-1f, 1f);
        }
        if (d > ideal + .25f)
        {
            if (d > 4.5f || zorT > 0) Yurut(h.Konum, .3f, hur && d > 5 && !b.sarsik);
            else s.g.hareket = y + yanY * (yan * .3f);
        }
        else if (d < yakin) s.g.hareket = -y * .8f;
        else s.g.hareket = yanY * (yan * .45f) + y * ((d - ideal) * .5f);
        if (s.dayan < 14 || b.sarsik && Random.value < .3f) s.g.hareket = -y * .7f;
        if (!hur && b.duzen == Duzen.Kalkan && yuvaSira == 0)
        {
            // duvarin on safi yerine yapisiktir ama vurus mesafesini tutmak icin yarim adim oynar
            Vector3 g = Geo.Duz(b.YuvaKonum(s) - s.Konum);
            s.g.hareket = Vector3.ClampMagnitude(s.g.hareket * .6f + g * .45f, 1);
        }
    }

    /// <summary>Yerinden cok uzaklastiysa dovusu birakip (yolu bularak) geri doner.</summary>
    bool SafaDon()
    {
        Vector3 yv = gorev == Gorev.Nokta ? gorevNokta : b.YuvaKonum(s);
        float ip = gorev == Gorev.Nokta ? gorevLeash : Leash;
        if (Geo.DuzKare(yv, s.Konum) <= ip * ip) return false;
        Yurut(yv, .3f, false);
        return true;
    }

    // ---------------------------------------------------------------- saldiri
    void Saldir(Savasci h, float d, float menz)
    {
        switch (s.eylem)
        {
            case Eylem.Yok:
                bool firsat = s.karsiAtak > 0 || h.Acikta;
                if ((salT < 0 || firsat) && d < menz + .55f && s.dayan > (firsat ? 6 : 16))
                {
                    s.g.yon = YonSec(h);
                    s.g.saldir = true;
                    tutT = firsat ? .02f : Random.Range(.02f, .42f) * (1.2f - Bec * .6f);
                }
                break;
            case Eylem.Hazirla:
                s.g.saldir = true;
                Aldatma(h);
                break;
            case Eylem.Hazir:
                VurmaAni(h, d, menz);
                break;
            case Eylem.Vur:
                ZincirKur(h, d, menz);
                break;
        }
    }

    void VurmaAni(Savasci h, float d, float menz)
    {
        bool karsida = Geo.DuzCos(s.Ileri, h.Konum - s.Konum) > .85f;
        bool vur = s.et > tutT && d < menz + .12f && karsida || s.et > 2.2f;
        s.g.saldir = !vur;
        if (!vur) return;
        float k = 2.0f - Bec * 1.5f;
        if (b.duzen == Duzen.Kalkan) k *= 1.15f;
        if (s.naraEtki > 0) k *= .7f;
        if (s.Sil.tip == SilahTip.Mizrak) k *= 1.3f;     // uzun silah agir toparlanir
        if (b.sarsik) k *= 1.4f;
        salT = Random.Range(.7f, 1.9f) * k;
    }

    /// <summary>Usta asker isabetten sonra baska yonden ikinci vurusu akitir.</summary>
    void ZincirKur(Savasci h, float d, float menz)
    {
        if (zincirNo != s.atis)
        {
            zincirNo = s.atis;
            zincirNiyet = s.dayan > 38 && s.saldiranSay < 3 && Random.value < .10f + .42f * Bec;
        }
        if (!zincirNiyet || d > menz + .2f || s.et < .12f) return;
        s.g.yon = FarkliYon(s.saldiriYon, h);
        s.g.saldir = true;
        tutT = 0;
    }

    Yon FarkliYon(Yon son, Savasci h)
    {
        for (int i = 0; i < 3; i++)
        {
            var y = YonSec(h);
            if (y != son) return y;
        }
        return (Yon)(((int)son + 1) % 3);
    }

    /// <summary>Rakip dogru yonu kapattiysa vurustan vazgecip yon degistirir (yalniz usta askerler).</summary>
    void Aldatma(Savasci h)
    {
        if (Bec < .6f || tepT > 0 || h.eylem != Eylem.Savun || s.dayan < 40 || s.et < .1f) return;
        tepT = Random.Range(2f, 5f);
        if (h.savunYon != KarsiYon(s.saldiriYon) || Random.value > .45f) return;
        s.g.savun = true;
        s.g.savunYon = Yon.Dur;
        savK = 0;
        salT = 0;
    }

    static Yon KarsiYon(Yon y) => y == Yon.Sag ? Yon.Sol : y == Yon.Sol ? Yon.Sag : y;

    Yon YonSec(Savasci h)
    {
        var t = s.Sil;
        if (t.tip == SilahTip.Mizrak) return Random.value < .72f ? Yon.Dur : Yon.Ust;
        var y = (Yon)Random.Range(0, t.saplama > 0 ? 4 : 3);
        if (h.Atli && y == Yon.Ust) y = Yon.Sag;
        if (h.eylem != Eylem.Savun || h.KalkanElde || Random.value >= Bec) return y;
        return y == KarsiYon(h.savunYon) ? (Yon)(((int)y + 1) % 3) : y;
    }
}
