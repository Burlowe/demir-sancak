using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Tam savas kosusu: iki tarafi da yapay zeka oynar; sure, kayip, moral, performans, bellek ve sikisan asker olculur. -tekrar ile ust uste kosar.</summary>
public partial class OtoTest
{
    struct Iz
    {
        public Vector3 p;
        public float t;
        public bool sayildi;
    }

    static int kosuNo;
    static readonly List<int> kazananlar = new List<int>();
    static readonly List<float> sureler = new List<float>();
    static readonly List<float> kalanlar = new List<float>();

    readonly List<float> ms = new List<float>(40000);
    readonly Dictionary<Savasci, Iz> izler = new Dictionary<Savasci, Iz>();
    int sikisan, sikisanEn;
    float sikT;

    IEnumerator Kosu(Savas s)
    {
        int tekrar = Tam("tekrar", 1);
        Ayrintili = tekrar == 1;
        s.kontrol.otomatik = !ad.Contains("izle");
        yield return null;
        if (Ayrintili) Debug.Log($"TEST basladi {ad} {s.ordular[0].bas}+{s.ordular[0].yedek} vs {s.ordular[1].bas}+{s.ordular[1].yedek} atlar {s.atlar.Count} sahne {s.gameObject.scene.name}");
        if (Yilbasi.Acik) yield return SatasmaTesti(s);
        s.Basla();
        KomutaKur(s);
        if (!Var_("sabit")) Time.timeScale = hiz;
        bool olc = !Application.isBatchMode;
        if (Application.isBatchMode && !Var_("gercek")) Time.captureFramerate = 50;
        var olcer = olc ? Olcer.Baslat() : null;
        if (Var_("navtest")) NavTesti(s);
        yield return SavasiIzle(s);
        if (s.asama != Savas.Asama.Bitti && sure > 300) BitmeyenYaz(s);
        KosuYaz(s);
        if (olcer) olcer.Yaz();
        if (Gercek)
        {
            if (GercekBitir(s)) yield break;
        }
        else if (s.ozetTur.HasValue) SonucDenetle(s);
        if (klasor != "")
        {
            s.arayuz.SonucGoster();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Kare($"{ad}_sonuc");
        }
        kosuNo++;
        if (kosuNo < tekrar)
        {
            if (Gercek) MacAyar.I.sefer = GercekGirdi();
            Oyun.SavasAc();
            yield break;
        }
        if (tekrar > 1) TekrarOzeti();
        if (Gercek) GercekOzet();
        if (s.ozetTur.HasValue) Ozetle("SEFER");
        else Bitir(hata > 0 ? 3 : 0);
    }

    /// <summary>Savas suresinde bitmediyse kalanlarin ne yaptigi yazilir.</summary>
    void BitmeyenYaz(Savas s)
    {
        Ozet(s);
        for (int t = 0; t < 2; t++)
        {
            foreach (var b in s.ordular[t].birlikler.Where(b => b.Sayi > 0))
                Debug.Log($"TEST kalan {t} {b.ad} {b.Sayi} emir {b.emir} duzen {b.duzen} yer {b.merkez} capa {b.capa} hedef {b.hedef} karsi {b.karsi?.ad} yakin {b.dusmanYakin:F0} moral {b.moralOrt:F0} serbest {b.serbest} bozgun {b.bozgun} dagildi {b.dagildi} mermi {b.uye.Sum(u => u.mermi.Sum())}");
            foreach (var q in s.ordular[t].hepsi.Where(q => q.Canli && (q.birlik == null || s.ordular[t].Kalan < 8)))
                Debug.Log($"TEST kalan {t} kisi {q.ad} {q.birim.sinif} yer {q.Konum} eylem {q.eylem} kacan {q.yz?.kaciyor} moral {q.moral:F0} birlik {q.birlik?.ad} hedef {(q.yz?.hedef ? q.yz.hedef.ad : "yok")} {q.yz?.YolDurum}");
        }
    }

    /// <summary>-komutansiz: iki ordu da duz hucum eder (sinif dengesi olcumu); yoksa bizim orduya da bir yapay komutan atanir.</summary>
    void KomutaKur(Savas s)
    {
        if (s.KusatmaMi || s.DuelloMu || s.KarTopuMu) return;
        bool duz = Var_("komutansiz");
        if (duz || Var_("onderyok")) OnderleriKaldir(s);
        for (int t = 0; t < 2; t++)
        {
            var o1 = s.ordular[t];
            bool duzHucum = duz || Var_("duz" + t);
            o1.yz = duzHucum ? null : t == 1 ? o1.yz : new KomutanYZ(o1);
            if (!duzHucum) continue;
            foreach (var b in o1.birlikler)
            {
                b.EmirVer(Var_("dur" + t) ? Emir.Koru : Emir.Hucum);
                if (Var_("duzen" + t)) b.DuzenVer((Duzen)Tam("duzen" + t, 0));
            }
        }
        if (Var_("yandan")) YandanBaslat(s);
    }

    /// <summary>Olcum yalniz askerler arasinda kalsin: oyuncu, komutan ve sancaktar sahadan cikar.</summary>
    static void OnderleriKaldir(Savas s)
    {
        for (int t = 0; t < 2; t++)
        {
            var o1 = s.ordular[t];
            if (o1.komutan) s.Kacti(o1.komutan);
            if (o1.sancaktar) s.Kacti(o1.sancaktar);
            o1.komutanIlk = o1.sancakIlk = false;
            o1.sancaktar = null;
            foreach (var b in o1.birlikler) b.bas = b.uye.Count(u => u.Canli);
        }
    }

    /// <summary>-yandan: bizim birlikler dusmanin yan tarafinda, 45 metre otede baslar (kanat hucumunun degeri).</summary>
    static void YandanBaslat(Savas s)
    {
        var d = s.ordular[1].birlikler[0];
        Vector3 yan = Vector3.Cross(Vector3.up, d.Ileri);
        foreach (var b in s.ordular[0].birlikler)
        {
            Vector3 c = Birlik.Sinirla(d.Ort() + yan * 45);
            foreach (var u in b.uye)
            {
                Vector3 y = c + Quaternion.LookRotation(-yan) * new Vector3(b.YuvaYerel(u).x, 0, b.YuvaYerel(u).y);
                if (Savas.Zemin(y + Vector3.up * 40, 80, out var z)) y = z;
                if (!u.Atli) u.Isinla(y, Birlik.Aci(-yan));
                else
                {
                    u.binek.tr.position = y;
                    u.binek.sapma = u.binek.istSapma = Birlik.Aci(-yan);
                    u.binek.KonumOku();
                }
            }
            b.capa = c;
            b.yon = b.hedefYon = Birlik.Aci(-yan);
            b.EmirVer(Emir.Hucum);
        }
    }

    IEnumerator SavasiIzle(Savas s)
    {
        float son = -99;
        float kt = 0;
        float ara = Ondalik("kareara", 10);
        float t0 = Time.time;
        int no = 0;
        P("kamera", out var km);
        ms.Clear();
        izler.Clear();
        sikisan = 0;
        SavasOlcum.toplam.Clear();
        SavasOlcum.ayirma.Clear();
        SavasOlcum.sure.Clear();
        SavasOlcum.ayiran.Clear();
        int catida = s.hepsi.Count(q => !q.oyuncu && SavasZemin.Hazir && q.Konum.y - SavasZemin.Yukseklik(q.Konum.x, q.Konum.z) > 1.4f);
        if (!s.KusatmaMi) Debug.Log($"TEST {(catida == 0 ? "GECTI" : "KALDI")} kimse catida baslamaz {catida}/{s.hepsi.Count}");
        // -olcbas n: kare sureleri n. saniyeden (ordular carpisinca) itibaren olculur
        float kavgaT = 0;
        float olcBas = P("olcbas", out var ob) ? float.Parse(ob) : -1;
        while (s.asama != Savas.Asama.Bitti && Time.time - t0 < sure)
        {
            // -kalabalik 1: olcum boyunca kamera bogusmanin ortasindadir (en agir goruntu)
            if (Var_("kalabalik") && s.sure > 60 && Time.time - kavgaT > .2f)
            {
                kavgaT = Time.time;
                KameraKoy(s, "kavga", (int)(s.sure / 9));
            }
            if (olcBas > 0 && s.sure > olcBas)
            {
                olcBas = -1;
                ms.Clear();
                Debug.Log($"TEST olcum basladi {s.sure:F0} sn, savasan {s.ordular[0].Kalan}-{s.ordular[1].Kalan}");
            }
            ms.Add(Time.unscaledDeltaTime * 1000);
            if (ms.Count > 60 && Time.unscaledDeltaTime > .022f && Application.isBatchMode == false) Debug.Log($"TEST takilma {Time.unscaledDeltaTime * 1000:F0} ms, savas {s.sure:F2} sn, kare {ms.Count}, gc {System.GC.CollectionCount(0)}");
            SikismaBak(s);
            if (Ayrintili && Time.frameCount % 5 == 0) EylemSay(s);
            if (Ayrintili && Time.time - son > 10)
            {
                son = Time.time;
                Ozet(s);
            }
            if (P("dusur", out var ds) && s.oyuncu == s.ilkOyuncu && s.oyuncu.Canli && s.sure > float.Parse(ds))
                s.oyuncu.HasarAl(99999, null, Bolge.Govde, s.oyuncu.Konum, Vector3.forward, HasarTur.Ezici, 0);
            if (s.ilkOyuncu && !s.ilkOyuncu.Canli && s.oyuncu == s.ilkOyuncu && Var_("devral")) DostaGec(s);
            if (P("cekil", out var cs) && s.sure > float.Parse(cs)) s.Bitir(false, "Savaş alanını terk ettin.");
            if (klasor != "" && Time.time - kt > ara)
            {
                kt = Time.time;
                KameraKoy(s, km, no);
                yield return null;
                yield return Kare($"{ad}_{no++:00}");
            }
            yield return null;
        }
    }

    /// <summary>Kapi acikken tunelin iki yanindaki noktalar avluya ulasabiliyor mu?</summary>
    static void NavTesti(Savas s)
    {
        s.harita.NavAc(true);
        var yol = new UnityEngine.AI.NavMeshPath();
        for (float z = -12; z < 6; z += .5f)
        {
            string y = "";
            for (float x = -5; x <= 5; x += 1)
            {
                bool var_ = UnityEngine.AI.NavMesh.SamplePosition(new Vector3(x, 0, z), out var h, .4f, UnityEngine.AI.NavMesh.AllAreas) && Mathf.Abs(h.position.x - x) + Mathf.Abs(h.position.z - z) < .2f;
                bool tam = var_ && UnityEngine.AI.NavMesh.CalculatePath(h.position, s.harita.avlu.position, UnityEngine.AI.NavMesh.AllAreas, yol) && yol.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                y += var_ ? tam ? "O" : "x" : ".";
            }
            Debug.Log($"TEST nav z {z,5:F1} {y}");
        }
        s.harita.NavAc(false);
    }

    /// <summary>Tema acikken savas baslamadan once askerler birbirine kar topu atmali, kimse olmemeli.</summary>
    IEnumerator SatasmaTesti(Savas s)
    {
        Time.captureFramerate = 50;
        int atilan = 0;
        int once = 0;
        for (float t = 0; t < 25; t += Time.deltaTime)
        {
            int u = Mermiler.Ucan;
            if (u > once) atilan += u - once;
            once = u;
            yield return null;
        }
        bool herkes = s.hepsi.All(q => q.Canli && q.can > q.canMax * .8f);
        T("savas oncesi kar topu satasmasi", s.KarTopuMu || atilan > 4 && herkes, $"{atilan} kar topu, herkes ayakta {herkes}");
    }

    static void DostaGec(Savas s)
    {
        var y = s.ordular[0].hepsi.Find(q => q.Canli && !q.Mesgul && !q.Atli);
        if (y) s.kontrol.Devral(y);
    }

    // ---------------------------------------------------------------- sikisan asker
    /// <summary>Yurumek isteyip dort saniyedir yarim metre bile gitmeyen, yaninda dusman da olmayan asker sikismis sayilir.</summary>
    void SikismaBak(Savas s)
    {
        sikT -= Time.deltaTime;
        if (sikT > 0) return;
        sikT = .5f;
        int simdi = 0;
        foreach (var q in s.hepsi)
        {
            if (!q.Canli || q.oyuncu || q.Mesgul || q.yz == null) continue;
            bool istiyor = q.Atli ? q.binek.istHiz > 2 : q.g.hareket.sqrMagnitude > .25f && q.eylem != Eylem.Savun;
            izler.TryGetValue(q, out var iz);
            if (!istiyor || (q.Konum - iz.p).sqrMagnitude > .25f || q.yz.hedef != null && Geo.DuzKare(q.yz.hedef.Konum, q.Konum) < 16)
            {
                izler[q] = new Iz { p = q.Konum, t = s.sure };
                continue;
            }
            if (s.sure - iz.t < 4) continue;
            simdi++;
            if (!iz.sayildi)
            {
                iz.sayildi = true;
                izler[q] = iz;
                sikisan++;
                if (sikisan < 6) Debug.Log($"TEST sikisan {q.ad} takim {q.takim} {q.Konum} emir {q.birlik?.emir} gorev {q.yz.gorev} hedef {(q.yz.hedef ? Vector3.Distance(q.yz.hedef.Konum, q.Konum).ToString("F0") : "yok")} atli {q.Atli} kacan {q.yz.kaciyor} {q.yz.YolDurum}");
            }
        }
        sikisanEn = Mathf.Max(sikisanEn, simdi);
    }

    readonly Dictionary<Eylem, int>[] eylemS = { new Dictionary<Eylem, int>(), new Dictionary<Eylem, int>() };

    string EylemYaz(int t)
    {
        float n = Mathf.Max(1, eylemS[t].Values.Sum());
        return string.Join(" ", eylemS[t].OrderByDescending(x => x.Value).Take(8).Select(x => $"{x.Key} %{x.Value / n * 100:F0}"));
    }

    /// <summary>Dusmana dort metreden yakin askerler ne yapiyor?</summary>
    void EylemSay(Savas s)
    {
        foreach (var q in s.hepsi)
        {
            if (!q.Canli || q.yz?.hedef == null || Geo.DuzKare(q.yz.hedef.Konum, q.Konum) > 16) continue;
            var d = eylemS[q.takim];
            d.TryGetValue(q.eylem, out int n);
            d[q.eylem] = n + 1;
        }
    }

    // ---------------------------------------------------------------- yazim
    static string Yuzde(List<float> l, string f = "F2")
    {
        if (l.Count < 10) return "-";
        var q = l.OrderBy(x => x).ToList();
        return $"ort {q.Average().ToString(f)} %95 {q[(int)(q.Count * .95f)].ToString(f)} %99 {q[(int)(q.Count * .99f)].ToString(f)} maks {q[^1].ToString(f)}";
    }

    void KosuYaz(Savas s)
    {
        var a = s.ordular[0];
        var b = s.ordular[1];
        bool bitti = s.asama == Savas.Asama.Bitti;
        kazananlar.Add(!bitti ? -1 : s.kazandi ? 0 : 1);
        sureler.Add(s.sure);
        kalanlar.Add(s.kazandi ? a.Kalan / Mathf.Max(1f, a.bas) : b.Kalan / Mathf.Max(1f, b.bas));
        string sonuc = bitti ? s.kazandi ? "KAZANDI" : "KAYBETTI" : "SURE DOLDU";
        if (!Ayrintili)
        {
            Debug.Log($"TEST kosu {kosuNo} {sonuc} sure {s.sure:F0} biz {a.Kalan}/{a.bas} onlar {b.Kalan}/{b.bas} dusen {a.olen}/{b.olen} kacan {a.kacan}/{b.kacan}");
            return;
        }
        Ozet(s);
        Debug.Log($"TEST kare: {Yuzde(ms.Skip(60).ToList())}");
        foreach (var e in SavasOlcum.sure) Debug.Log($"TEST olcum {e.Key}: {Yuzde(e.Value.Skip(100).ToList())}");
        Debug.Log($"TEST olcum TOPLAM betik: {Yuzde(SavasOlcum.toplam.Skip(100).ToList())}");
        var gc = SavasOlcum.ayirma.Skip(100).ToList();
        if (gc.Count > 10) Debug.Log($"TEST bellek ayirma/kare (bayt): {Yuzde(gc, "F0")} sifir olan kare %{gc.Count(x => x == 0) * 100f / gc.Count:F1} toplama {System.GC.CollectionCount(0)}");
        SavasOlcum.IzDok();
        Debug.Log("TEST bellek bolum KB: " + string.Join(", ", SavasOlcum.ayiran.OrderByDescending(x => x.Value).Take(10).Select(x => $"{x.Key} {x.Value / 1024:F0}")));
        foreach (var q in new[] { s.oyuncu, b.komutan })
        {
            if (q) Debug.Log($"TEST kisi {q.ad} can {q.can:F0} atis {q.atis} isabet {q.isabet} hasar {q.verilenHasar:F0} engellenen {q.engellenen:F0} atli {q.Atli} dayan {q.dayan:F0} eylem {q.eylem}");
        }
        for (int t = 0; t < 2; t++)
        {
            var l = s.ordular[t].hepsi;
            Debug.Log($"TEST dovus {t}: vurus {l.Sum(q => q.atis)} isabet {l.Sum(q => q.isabet)} hasar {l.Sum(q => q.verilenHasar):F0} yenen {l.Sum(q => q.alinanHasar):F0} engellenen {l.Sum(q => q.engellenen):F0} hazirlik {l.Sum(q => q.saldiriNo)} durus kirilan {l.Sum(q => q.durusKirilan)} sarsilan {l.Sum(q => q.sarsilan)}");
        }
        Debug.Log($"TEST eylem suresi biz [{EylemYaz(0)}] onlar [{EylemYaz(1)}]");
        for (int t = 0; t < 2; t++)
            Debug.Log($"TEST deviren {t}: " + string.Join(" ", s.ordular[t].hepsi.GroupBy(q => q.birim.sinif).Select(g => $"{g.Key} {g.Sum(q => q.oldurme)}")) + $" | toplam dusen karsi {s.ordular[1 - t].hepsi.Count(q => !q.Canli)}");
        Debug.Log($"TEST sikisan toplam {sikisan} aynianda {sikisanEn}");
        Debug.Log($"TEST dusen {a.olen}/{b.olen} kacan {a.kacan}/{b.kacan} moral {a.moralOrt:F0}/{b.moralOrt:F0} takviye {a.takviyeNo}/{b.takviyeNo}");
        Debug.Log($"TEST SONUC {ad}: {sonuc} '{s.bitisNeden}' sure {s.sure:F0} hata {hata}");
        if (b.yz != null) Debug.Log($"TEST komutan {b.yz.doktrin}:\n" + string.Join("\n", b.yz.gunluk.Split('\n').Select(x => "TEST   " + x)));
    }

    static void TekrarOzeti()
    {
        int n = kazananlar.Count;
        int k0 = kazananlar.Count(x => x == 0);
        int k1 = kazananlar.Count(x => x == 1);
        Debug.Log($"TEST OZET {ad} kosu {n} biz %{k0 * 100f / n:F0} onlar %{k1 * 100f / n:F0} sure ort {sureler.Average():F0} (en az {sureler.Min():F0}, en cok {sureler.Max():F0}) kazananin kalani %{kalanlar.Average() * 100:F0} hata {hata}");
    }

    static string BirlikYaz(Ordu o)
    {
        return string.Join(" ", o.birlikler.Where(b => b.Sayi > 0).Select(b =>
            $"{b.sinif.ToString().Substring(0, 3)}{b.Sayi}:{b.emir.ToString()[0]}{b.duzen.ToString()[0]}{b.moralOrt:F0}{(b.dagildi ? "x" : b.bozgun ? "!" : b.sarsik ? "?" : "")}{(b.temas ? $"/{b.uye.Count(u => u.yz != null && u.yz.SafKorumasi < 1)}s{b.uye.Count(u => u.yz?.hedef != null && Geo.DuzKare(u.yz.hedef.Konum, u.Konum) < 9)}d{b.yukseltiK * 100:F0}y" : "")}"));
    }

    static void Ozet(Savas s)
    {
        if (P("tani", out var tn) && s.sure > float.Parse(tn) && s.sure < float.Parse(tn) + 25)
        {
            for (int t = 0; t < 2; t++) foreach (var q in s.ordular[t].birlikler.Where(q => q.Sayi > 0))
            {
                Debug.Log($"TEST TANI {t} {q.sinif} serbest {q.serbest} temas {q.temas} dYakin {q.dusmanYakin:F1} karsi {q.karsi?.sinif} {q.karsiMesafe:F0} capa {q.capa:F1} merkez {q.merkez:F1} hedef {q.hedef:F1}");
                foreach (var u in q.uye.Take(2)) Debug.Log($"TEST TANI    {u.eylem} et {u.et:F1} mesgul {u.Mesgul} poz {u.Konum:F1} hiz {u.hiz.magnitude:F2} g {u.g.hareket:F2} hedef {(u.yz?.hedef ? Geo.DuzMesafe(u.yz.hedef.Konum, u.Konum) : -1):F1} uzak {u.uzaklik:F0} dayan {u.dayan:F0} gorev {u.yz?.gorev} etkin {u.enabled}/{u.gameObject.activeInHierarchy}");
            }
        }
        var a = s.ordular[0];
        var b = s.ordular[1];
        float uz = a.birlikler.Count > 0 && b.birlikler.Count > 0 ? Vector3.Distance(a.birlikler[0].Ort(), b.birlikler[0].Ort()) : 0;
        string y = $"TEST t={s.sure:F0} biz {a.Kalan}/{a.bas}+{a.yedek} [{BirlikYaz(a)}] dusman {b.Kalan}/{b.bas}+{b.yedek} [{BirlikYaz(b)}] plan {b.yz?.doktrin}/{b.yz?.plan} uzak {uz:F0} mermi {Mermiler.Ucan}";
        if (s.kusatma)
        {
            var k = s.kusatma;
            y += $" kapi {s.harita.kapi.can:F0} ele {k.ele:F2} ic {k.icSald}/{k.icSav} sur {k.surSald}/{k.surSav} merdiven {k.merdivenler.Count(m => m.kurulu)}{(k.icerdenAcildi ? " icerden" : "")}";
        }
        if (s.DuelloMu && a.komutan && b.komutan)
        {
            var p1 = a.komutan;
            var p2 = b.komutan;
            y += $" mesafe {Geo.DuzMesafe(p1.Konum, p2.Konum):F1} can {p1.can:F0}/{p2.can:F0} eylem {p1.eylem}/{p2.eylem} dayan {p1.dayan:F0}/{p2.dayan:F0} durus {p1.denge:F0}/{p2.denge:F0}";
            if (p1.Atli && p2.Atli) y += $" at hizi {p1.binek.hizi:F1}/{p2.binek.hizi:F1} ist {p1.binek.istHiz:F1}/{p2.binek.istHiz:F1} {p1.Konum} {p2.Konum}";
        }
        if (s.hedef != null) y += $" {s.hedef.Ad} {s.hedef.Oran:F2}";
        Debug.Log(y);
    }

    // ---------------------------------------------------------------- kamera
    static void KameraKoy(Savas s, string km, int n)
    {
        var k = KameraTakip.I;
        if (km == null || !k) return;
        Vector3 m = Vector3.zero;
        int c = 0;
        foreach (var q in s.hepsi)
        {
            if (!q.Canli || q.yz?.hedef == null || (q.yz.hedef.Konum - q.Konum).sqrMagnitude > 200) continue;
            m += q.Konum;
            c++;
        }
        m = c > 0 ? m / c : s.oyuncu.Konum;
        if (km == "yakin")
        {
            var e = s.hepsi.Where(q => q.Canli && q.Saldiriyor).OrderBy(q => (q.Konum - m).sqrMagnitude).FirstOrDefault();
            if (e) m = e.Konum;
        }
        float a = n * 67 * Mathf.Deg2Rad;
        float u = km == "yakin" ? 5.2f : km == "kavga" ? 9 : km == "genis" ? 34 : 15;
        float y = km == "yakin" ? 2 : km == "kavga" ? 3.4f : km == "genis" ? 13 : 5;
        Vector3 p0 = m + new Vector3(Mathf.Sin(a) * u, y, Mathf.Cos(a) * u);
        if (Savas.Zemin(p0 + Vector3.up * 40, 80, out var z)) p0.y = Mathf.Max(p0.y, z.y + 1.6f);
        k.sinema = .3f;
        k.sinePos = p0;
        k.sineRot = Quaternion.LookRotation(m + Vector3.up * 1.1f - p0);
    }
}
