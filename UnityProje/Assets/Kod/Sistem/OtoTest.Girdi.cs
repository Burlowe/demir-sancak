using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Gercek girdi yolu: sanal klavye ve fare olaylari gonderilir; tuslar TusAyar'daki atamalardan okunur.</summary>
public partial class OtoTest
{
    Keyboard kb;
    Mouse fr;
    readonly HashSet<Key> bas = new HashSet<Key>();
    bool solTus, sagTus;

    void GirdiKur()
    {
        Time.captureFramerate = 50;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        kb = InputSystem.AddDevice<Keyboard>("TestKlavye");
        fr = InputSystem.AddDevice<Mouse>("TestFare");
    }

    void Yolla(Vector2 d)
    {
        kb.MakeCurrent();
        fr.MakeCurrent();
        InputSystem.QueueStateEvent(kb, new KeyboardState(bas.ToArray()));
        var m = new MouseState { delta = d, position = new Vector2(Screen.width / 2, Screen.height / 2) };
        m = m.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, solTus).WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, sagTus);
        InputSystem.QueueStateEvent(fr, m);
    }

    /// <summary>n kare boyunca basili tuslarla (ve fare hareketiyle) bekler.</summary>
    IEnumerator Bk(int n, Vector2 d = default)
    {
        for (int k = 0; k < n; k++)
        {
            Yolla(d);
            yield return null;
        }
    }

    IEnumerator Dokun(Key k, int n = 3)
    {
        bas.Add(k);
        yield return Bk(n);
        bas.Remove(k);
        yield return Bk(3);
    }

    IEnumerator Dokun(Tus t, int n = 3) => Dokun(TusAyar.Al(t), n);

    IEnumerator Girdi(Savas s)
    {
        GirdiKur();
        var K = s.kontrol;
        K.otomatik = false;
        yield return Bk(5);
        T("kurulum asamasi", s.asama == Savas.Asama.Kurulum);
        yield return Dokun(Key.Enter);
        T("Enter savasi baslatir", s.asama == Savas.Asama.Savas);
        foreach (var q in s.ordular[1].hepsi) q.yz = null;
        s.ordular[1].yz = null;
        var p1 = s.oyuncu;
        if (p1.Atli)
        {
            yield return Dokun(Tus.Etkilesim);
            yield return Bk(70);
            T("E attan iner", !p1.Atli);
        }
        yield return GirdiHareket(s, K, p1);
        if (s.KarTopuMu)
        {
            yield return GirdiKarTopuModu(s, K, p1);
            Ozetle("GIRDI");
            yield break;
        }
        yield return GirdiDovus(s, K, p1);
        yield return GirdiYeni(s, K, p1);
        yield return GirdiEmir(s, K);
        yield return GirdiEkran(s, K);
        yield return GirdiAt(K, p1);
        if (s.kusatma) yield return GirdiKusatma(s, K, p1);
        yield return GirdiDevralma(s, K);
        Ozetle("GIRDI");
    }

    IEnumerator GirdiHareket(Savas s, OyuncuKontrol K, Savasci p1)
    {
        float y0 = K.kSapma;
        yield return Bk(10, new Vector2(30, 0));
        T("fare kamerayi cevirir", Mathf.Abs(Mathf.DeltaAngle(y0, K.kSapma)) > 10, Mathf.DeltaAngle(y0, K.kSapma).ToString("F0"));
        yield return Bk(30);
        Vector3 q0 = p1.Konum;
        bas.Add(TusAyar.Al(Tus.Ileri));
        yield return Bk(50);
        float yr = Vector3.Dot(p1.Konum - q0, Quaternion.Euler(0, K.kSapma, 0) * Vector3.forward);
        T("W ileri", yr > 2, yr.ToString("F1"));
        bas.Add(TusAyar.Al(Tus.Kos));
        yield return Bk(70);
        T("Shift kosar", p1.hiz.magnitude > 4.4f, p1.hiz.magnitude.ToString("F1"));
        bas.Clear();
        yield return Bk(40);
        bas.Add(TusAyar.Al(Tus.Zipla));
        yield return Bk(12);
        bas.Clear();
        T("Space ziplar", !p1.yerde || p1.dusey > 0);
        yield return Bk(60);
    }

    IEnumerator GirdiDovus(Savas s, OyuncuKontrol K, Savasci p1)
    {
        yield return Dokun(Tus.Silah1);
        yield return Bk(25);
        foreach (var (d, y) in new[] { (new Vector2(26, 0), Yon.Sag), (new Vector2(-26, 0), Yon.Sol), (new Vector2(0, 26), Yon.Ust), (new Vector2(0, -26), Yon.Dur) })
        {
            yield return Bk(4, d);
            solTus = true;
            yield return Bk(28);
            var ye = p1.saldiriYon;
            var hz = p1.eylem;
            solTus = false;
            yield return Bk(8);
            T($"yonlu saldiri {y}", ye == y && hz == Eylem.Hazir && p1.eylem == Eylem.Vur, $"{ye} {hz} {p1.eylem}");
            yield return Bk(50);
        }
        foreach (var (d, y) in new[] { (new Vector2(26, 0), Yon.Sag), (new Vector2(-26, 0), Yon.Sol), (new Vector2(0, 26), Yon.Ust) })
        {
            yield return Bk(4, d);
            sagTus = true;
            yield return Bk(14);
            T($"yonlu savunma {y}", p1.eylem == Eylem.Savun && p1.savunYon == y, $"{p1.eylem} {p1.savunYon}");
            sagTus = false;
            yield return Bk(20);
        }
        yield return Dokun(Tus.Tekme);
        T("F tekme", p1.eylem == Eylem.Tekme);
        yield return Bk(50);
        yield return Dokun(Tus.Silah2);
        yield return Bk(20);
        T("2 silah degistirir", p1.elde == 1, p1.Sil.ad);
        sagTus = true;
        yield return Bk(10);
        T("yayda sag tik nisan", K.nisan);
        int m0 = p1.mermi[p1.elde];
        solTus = true;
        yield return Bk(80);
        solTus = false;
        yield return Bk(10);
        sagTus = false;
        T("ok atilir", p1.mermi[p1.elde] == m0 - 1);
        yield return Bk(30);
    }

    /// <summary>V2 ile gelen kontroller: zincir vurus, siyrilma, kalkan darbesi, nefes tutma, kar topu.</summary>
    IEnumerator GirdiYeni(Savas s, OyuncuKontrol K, Savasci p1)
    {
        yield return Dokun(Tus.Silah1);
        yield return Bk(25);
        p1.dayan = 100;
        yield return Bk(4, new Vector2(26, 0));
        solTus = true;
        yield return Bk(24);
        solTus = false;
        yield return Bk(3);
        int no = p1.saldiriNo;
        yield return Bk(4, new Vector2(-26, 0));
        solTus = true;
        int k = 0;
        for (; k < 60 && p1.saldiriNo == no; k++) yield return Bk(1);
        T("vurustan sonra sol tik zincirler", p1.saldiriNo == no + 1 && p1.saldiriYon == Yon.Sol && p1.eylem == Eylem.Hazirla, $"{k} kare {p1.saldiriYon}");
        solTus = false;
        yield return Bk(60);

        p1.dayan = 100;
        sagTus = true;
        yield return Bk(10);
        Vector3 q0 = p1.Konum;
        bas.Add(TusAyar.Al(Tus.Sag));
        yield return Bk(2);
        bas.Add(TusAyar.Al(Tus.Zipla));
        yield return Bk(14);
        bas.Clear();
        float yan = Geo.DuzMesafe(q0, p1.Konum);
        T("savunurken Space+D siyrilir, ziplamaz", yan > 1.1f && p1.yerde, $"{yan:F2} m dayan {p1.dayan:F0}");
        yield return Bk(20);
        if (p1.KalkanElde)
        {
            bas.Add(TusAyar.Al(Tus.Tekme));
            yield return Bk(3);
            bas.Clear();
            T("savunurken F kalkan darbesi", p1.eylem == Eylem.KalkanVur, p1.eylem.ToString());
            yield return Bk(40);
        }
        sagTus = false;
        yield return Bk(20);

        yield return Dokun(Tus.Silah2);
        yield return Bk(20);
        p1.dayan = 100;
        sagTus = solTus = true;
        yield return Bk(70);
        float s0 = p1.SacilmaDerece(p1.ger);
        float fov0 = KameraTakip.I.kam.fieldOfView;
        bas.Add(TusAyar.Al(Tus.Kos));
        yield return Bk(30);
        T("nisanda Shift nefes tutar", p1.nefesTutuyor && p1.SacilmaDerece(p1.ger) < s0 * .6f && KameraTakip.I.kam.fieldOfView < fov0 - 5, $"sapma {s0:F2} -> {p1.SacilmaDerece(p1.ger):F2} gorus {fov0:F0} -> {KameraTakip.I.kam.fieldOfView:F0}");
        bas.Clear();
        solTus = sagTus = false;
        yield return Bk(60);

        yield return Dokun(Tus.KarTopu);
        T("tema kapaliyken G bir sey yapmaz", Yilbasi.Acik || p1.eylem != Eylem.KarTopu && K.karTopuBekle <= 0, p1.eylem.ToString());
        K.kEgim = -10;
        Yilbasi.Acik = true;
        yield return Bk(3);
        yield return Dokun(Tus.KarTopu);
        var e0 = p1.eylem;
        int uc = 0;
        for (int q = 0; q < 16; q++)
        {
            yield return Bk(1);
            uc = Mathf.Max(uc, Mermiler.Ucan);
        }
        T("G kar topu firlatir", e0 == Eylem.KarTopu && uc > 0 && K.karTopuBekle > .5f, $"{e0} ucan {uc} bekleme {K.karTopuBekle:F2}");
        yield return Bk(20);
        yield return Dokun(Tus.KarTopu);
        T("kar topu beklemesi", p1.eylem != Eylem.KarTopu && K.karTopuBekle > 0, $"{K.karTopuBekle:F2}");
        yield return Bk(50);
        Yilbasi.Acik = false;
    }

    IEnumerator GirdiEmir(Savas s, OyuncuKontrol K)
    {
        var bl = s.ordular[0].birlikler;
        yield return Dokun(Tus.Birlik2);
        T("6 agir piyade secer", K.Secili.Any() && K.Secili.All(b => b.sinif == Sinif.AgirPiyade));
        yield return Dokun(Tus.DuzenKalkan);
        T("X kalkan duvari", bl.First(b => b.sinif == Sinif.AgirPiyade).duzen == Duzen.Kalkan && bl.First(b => b.sinif == Sinif.Mizrakli).duzen != Duzen.Kalkan);
        yield return Dokun(Tus.BirlikHepsi);
        foreach (var (k, e) in new[] { (Tus.Takip, Emir.Takip), (Tus.Hucum, Emir.Hucum), (Tus.Koru, Emir.Koru), (Tus.Cekil, Emir.Cekil) })
        {
            yield return Dokun(k);
            T($"{k} emri", bl.Where(b => b.Sayi > 0).All(b => b.emir == e), string.Join(",", bl.Select(b => b.emir)));
            yield return Bk(20);
        }
        K.kEgim = 14;
        bas.Add(TusAyar.Al(Tus.Ilerle));
        yield return Bk(12);
        T("F4 isaret gorunur", K.isaretKip && K.isaretGecerli);
        yield return Kare("girdi_isaret");
        bas.Clear();
        yield return Bk(4);
        T("F4 ilerle emri", bl.Where(b => b.Sayi > 0).All(b => b.emir == Emir.Ilerle));
        bool at = bl.First(b => b.sinif == Sinif.Okcu).ates;
        yield return Dokun(Tus.Ates);
        T("F6 ates kes/serbest", bl.First(b => b.sinif == Sinif.Okcu).ates != at);
    }

    IEnumerator GirdiEkran(Savas s, OyuncuKontrol K)
    {
        bas.Add(TusAyar.Al(Tus.Komuta));
        yield return Bk(12);
        T("Q komuta ekrani yavaslatir", K.komutaEkrani && Time.timeScale < .5f);
        yield return Kare("girdi_komuta");
        bas.Clear();
        yield return Bk(5);
        T("Q birakinca normale doner", Mathf.Approximately(Time.timeScale, 1));
        yield return Dokun(Tus.Nara);
        T("V nara", K.naraBekle > 40);
        bas.Add(TusAyar.Al(Tus.Istatistik));
        yield return Bk(5);
        T("Tab istatistik", K.istatistik);
        yield return Kare("girdi_tab");
        bas.Clear();
        yield return Bk(5);
        yield return Dokun(Key.Escape);
        T("Esc duraklatir", K.duraklat && Time.timeScale == 0);
        yield return Kare("girdi_duraklat");
        yield return Dokun(Key.Escape);
        T("Esc devam", !K.duraklat && Time.timeScale == 1);
    }

    IEnumerator GirdiAt(OyuncuKontrol K, Savasci p1)
    {
        var at = p1.kendiAti;
        if (!at || !at.Canli) yield break;
        yield return Bk(70);
        yield return Dokun(Tus.AtCagir);
        for (float t = 0; t < 14 && Vector3.Distance(at.Konum, p1.Konum) > 3; t += Time.deltaTime) yield return Bk(1);
        T("R at gelir", Vector3.Distance(at.Konum, p1.Konum) < 3.3f, Vector3.Distance(at.Konum, p1.Konum).ToString("F1"));
        yield return Bk(20);
        yield return Dokun(Tus.Etkilesim);
        yield return Bk(80);
        T("E ata biner", p1.Atli);
        if (!p1.Atli) yield break;
        bas.Add(TusAyar.Al(Tus.Ileri));
        bas.Add(TusAyar.Al(Tus.Kos));
        yield return Bk(260);
        T("atla dortnal", p1.binek.hizi > 9, p1.binek.hizi.ToString("F1"));
        yield return Kare("girdi_at");
        float s0 = p1.binek.sapma;
        bas.Add(TusAyar.Al(Tus.Sag));
        yield return Bk(40);
        T("D ati dondurur", Mathf.DeltaAngle(s0, p1.binek.sapma) > 15, Mathf.DeltaAngle(s0, p1.binek.sapma).ToString("F0"));
        bas.Clear();
        Yilbasi.Acik = true;
        K.karTopuBekle = 0;
        yield return Dokun(Tus.KarTopu);
        T("at ustunde kar topu", p1.eylem == Eylem.KarTopu, p1.eylem.ToString());
        yield return Bk(40);
        Yilbasi.Acik = false;
    }

    IEnumerator GirdiKusatma(Savas s, OyuncuKontrol K, Savasci p1)
    {
        p1.can = p1.canMax;
        var mr = s.kusatma.merdivenler[2];
        mr.kurulu = true;
        p1.Isinla(mr.alt - mr.Ileri * .9f + Vector3.up * .1f, mr.Sapma);
        K.kSapma = mr.Sapma;
        yield return Bk(8);
        T("merdiven etkilesimi", K.etkilesim.Contains("tırman"), K.etkilesim);
        yield return Dokun(Tus.Etkilesim);
        bas.Add(TusAyar.Al(Tus.Ileri));
        bool tirm = p1.eylem == Eylem.Tirman;
        float tt = 0;
        for (; tt < 9 && (p1.eylem == Eylem.Tirman || tt < .5f); tt += Time.deltaTime) yield return Bk(1);
        yield return Bk(15);
        bas.Clear();
        yield return Bk(10);
        T("surun ustune cikar", tirm && p1.Konum.y > 5.7f, $"{p1.Konum.y:F1} m {tt:F1} sn");
        yield return Kare("girdi_sur");
        var mn = s.kusatma.manciniklar[0];
        p1.Isinla(mn.transform.position + mn.transform.right * 2.6f + Vector3.up * .1f, 0);
        yield return Bk(10);
        T("mancinik etkilesimi", K.etkilesim.Contains("ancın"), K.etkilesim);
        for (float bk = 0; !mn.hazir && bk < 14; bk += Time.deltaTime) yield return Bk(1);
        K.kEgim = -2;
        K.kSapma = 0;
        yield return Dokun(Tus.Etkilesim);
        bool uc = false;
        for (int k = 0; k < 90; k++)
        {
            uc |= Mermiler.Ucan > 0 && !mn.hazir;
            yield return Bk(1);
        }
        T("mancinik atesler", uc);
        yield return GirdiKapi(s, K, p1);
    }

    IEnumerator GirdiKapi(Savas s, OyuncuKontrol K, Savasci p1)
    {
        float k0 = s.harita.kapi.can;
        p1.Isinla(s.harita.kapi.transform.position - Vector3.forward * 1.3f + Vector3.up * .1f, 0);
        K.kSapma = 0;
        K.kEgim = 5;
        p1.SilahDegistir(0);
        yield return Bk(25);
        for (int k = 0; k < 3; k++)
        {
            yield return Bk(3, new Vector2(26, 0));
            K.kSapma = 0;
            solTus = true;
            yield return Bk(28);
            solTus = false;
            yield return Bk(45);
        }
        T("kapiya vurulur", s.harita.kapi.can < k0, (k0 - s.harita.kapi.can).ToString("F0"));
        int ii = p1.IlkMenzilli();
        if (ii < 0) yield break;
        p1.mermi[ii] = 3;
        p1.Isinla(s.harita.cephane[0].position + Vector3.up * .1f, 0);
        yield return Bk(8);
        T("cephane etkilesimi", K.etkilesim.Contains("Mühimmat"), K.etkilesim);
        yield return Dokun(Tus.Etkilesim);
        T("muhimmat dolar", p1.mermi[ii] == p1.silahlar[ii].adet, p1.mermi[ii].ToString());
    }

    IEnumerator GirdiDevralma(Savas s, OyuncuKontrol K)
    {
        var eski = s.oyuncu;
        eski.HasarAl(99999, null, Bolge.Govde, eski.Konum, Vector3.forward, HasarTur.Ezici, 0);
        yield return Bk(120);
        T("olunce izleme", !eski.Canli && K.izlenen);
        yield return Kare("girdi_izle");
        yield return Dokun(Tus.Etkilesim);
        yield return Bk(10);
        var y = s.oyuncu;
        T("E ile devralma", y != eski && y.Canli && K.p == y, y.ad);
        Vector3 a0 = y.Konum;
        bas.Add(TusAyar.Al(Tus.Ileri));
        yield return Bk(50);
        bas.Clear();
        if (Vector3.Distance(a0, y.Konum) < 1.2f)
        {
            bas.Add(TusAyar.Al(Tus.Geri));
            yield return Bk(60);
            bas.Clear();
        }
        float m = Vector3.Distance(a0, y.Konum);
        T("devralinan asker kontrol edilir", m > 1.2f, $"{m:F1} m eylem {y.eylem} hiz {y.hiz.magnitude:F1} yerde {y.yerde} atli {y.Atli} sinif {y.birim.sinif} dayan {y.dayan:F0}");
    }

    IEnumerator GirdiKarTopuModu(Savas s, OyuncuKontrol K, Savasci p1)
    {
        T("yalniz kar topu var", p1.silahlar.Length == 1 && p1.Sil.id == "kar_topu" && p1.mermi[0] == Savasci.KarTopuAzami, $"{p1.Sil.ad} {p1.mermi[0]}");
        solTus = true;
        yield return Bk(30);
        solTus = false;
        yield return Bk(12);
        T("sol tik kar topu atar", p1.mermi[0] == Savasci.KarTopuAzami - 1, p1.mermi[0].ToString());
        yield return Bk(50);
        p1.mermi[0] = 0;
        yield return Dokun(Tus.AtCagir);
        T("R kar topu yapar", p1.eylem == Eylem.KarYap, p1.eylem.ToString());
        yield return Bk(100);
        T("kar topu birikir", p1.mermi[0] >= 2, p1.mermi[0].ToString());
    }
}
