using UnityEngine;

/// <summary>Kusatma gorevleri: merdivene tirmanma, kocbasi, sur ve avlu noktasi tutma. Gorevleri Kusatma dagitir.</summary>
public partial class AskerYZ
{
    void GorevAdim(float dt, bool tutS)
    {
        switch (gorev)
        {
            case Gorev.Merdiven: MerdivenGorevi(dt, tutS); return;
            case Gorev.Koc: KocGorevi(); return;
        }
        if (MenzilliAsker)
        {
            OkcuNoktasi(dt, tutS);
            return;
        }
        bool yakinHedef = hedef != null && Mathf.Abs(hedef.Konum.y - s.Konum.y) < 1.8f
            && (Mes(hedef) < gorevLeash + 3 || Geo.DuzMesafe(hedef.Konum, gorevNokta) < gorevLeash);
        if (yakinHedef)
        {
            Yaya(dt, tutS);
            return;
        }
        float m = Geo.DuzMesafe(gorevNokta, s.Konum) + Mathf.Abs(gorevNokta.y - s.Konum.y) * .5f;
        if (m > .8f && !(m < 3 && OnumDolu(gorevNokta))) Yurut(gorevNokta, .4f, gorevKos && m > 4);
        else s.g.sapma = gorevYon;
        if (okT > 0 && s.KalkanElde && (s.eylem == Eylem.Yok || s.eylem == Eylem.Savun)) KalkanKaldir(Yon.Dur);
    }

    void KalkanKaldir(Yon y)
    {
        s.g.savun = true;
        s.g.savunYon = y;
    }

    void MerdivenGorevi(float dt, bool tutS)
    {
        if (gorevMer == null || !gorevMer.gameObject.activeInHierarchy)
        {
            gorev = Gorev.Yok;
            return;
        }
        if (hedef != null && Mes(hedef) < 3 && Mathf.Abs(hedef.Konum.y - s.Konum.y) < 1.5f)
        {
            if (s.Sil.Menzilli) s.SilahDegistir(s.IlkYakin());
            Yakin(dt, tutS);
            return;
        }
        Vector3 dip = gorevMer.alt - gorevMer.Ileri * .5f;
        float m = Geo.DuzMesafe(dip, s.Konum);
        bool bos = gorevMer.DibiBos;
        if (gorevMer.kurulu && m < 1.3f && bos)
        {
            if (s.Sil.IkiEl) s.SilahDegistir(s.IlkYakin());
            s.TirmanBasla(gorevMer);
            gorev = Gorev.Yok;
            return;
        }
        // sira: merdivenin iki yaninda, dibi tikamadan
        Vector3 yanY = Vector3.Cross(Vector3.up, gorevMer.Ileri);
        bool bekle = m < 4.5f && !(gorevMer.kurulu && bos && halkaSira == 0);
        Vector3 p = bekle && !bos ? dip - gorevMer.Ileri * (1.6f + (s.tohum & 1) * .8f) + yanY * ((s.tohum & 2) - 1) * .9f : dip;
        Yurut(p, .5f, m > 5);
        if (s.KalkanElde && m < 45) KalkanKaldir(Yon.Ust);
    }

    void KocGorevi()
    {
        Yurut(gorevNokta, .3f, true);
        if (s.KalkanElde && Geo.DuzKare(gorevNokta, s.Konum) > 4) KalkanKaldir(Yon.Ust);
    }

    void OkcuNoktasi(float dt, bool tutS)
    {
        int mi = s.IlkMenzilli();
        if (hedef != null && Mes(hedef) < 3.5f && Mathf.Abs(hedef.Konum.y - s.Konum.y) < 1.6f)
        {
            if (s.elde == mi) s.SilahDegistir(s.IlkYakin());
            Yakin(dt, tutS);
            return;
        }
        if (s.elde != mi) s.SilahDegistir(mi);
        float m = Geo.DuzMesafe(gorevNokta, s.Konum);
        if (m > .7f)
        {
            Yurut(gorevNokta, .3f, m > 4 || gorevKos);
            if (s.eylem == Eylem.YayGer) s.g.tekme = true;
            return;
        }
        var t = s.silahlar[mi];
        var h = b.ates ? OkHedefi(100 * Savas.HavaMenzil) : null;
        if (h == null)
        {
            s.g.sapma = gorevYon;
            return;
        }
        NisanAl(h, t);
        if (!gorus)
        {
            okHT = Mathf.Min(okHT, Time.time + .3f);
            return;
        }
        Atis(t, 1);
    }
}
