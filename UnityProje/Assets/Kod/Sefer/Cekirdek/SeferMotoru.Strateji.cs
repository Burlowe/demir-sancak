using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Devletlerin stratejisi: savas ve baris, sefer (kusatma) plani, savunma emirleri, oyuncunun kralligina ilk buyuk saldiri.</summary>
public partial class SeferMotoru
{
    const double STRATEJI_ARALIK = 9;                                // saat

    static readonly float[] SavasHevesi = { .045f, .10f, .022f, .028f };         // Kisilik sirasi: Dengeli, Saldirgan, Savunmaci, Tuccar
    static readonly float[] BarisHevesi = { 1, .6f, 1.5f, 1.4f };

    /// <summary>Devletin toplam askeri gucu (garnizonlar yari sayilir).</summary>
    public float DevletGucu(int devlet)
    {
        float t = 0;
        foreach (var g in d.gruplar) if (g.devlet == devlet && !g.silindi && (g.tur == GrupTur.Lord || g.tur == GrupTur.Oyuncu)) t += GrupGuc(g);
        foreach (var y in d.yerlesimler) if (y.devlet == devlet) t += Guc(y.garnizon) * .5f;
        return t;
    }

    /// <summary>Devletin elindeki kale ve sehir sayisi.</summary>
    public int KaleSayisi(int devlet) { int n = 0; foreach (var y in d.yerlesimler) if (y.devlet == devlet && y.tur != YerTur.Koy) n++; return n; }

    float DevletUzakligi(int a, int b)
    {
        float e = 1e9f;
        foreach (var x in d.yerlesimler)
        {
            if (x.devlet != a || x.tur == YerTur.Koy) continue;
            foreach (var y in d.yerlesimler) if (y.devlet == b && y.tur != YerTur.Koy) e = Mathf.Min(e, Uz(x.konum, y.konum));
        }
        return e;
    }

    void StratejiAdim(Devlet v)
    {
        v.sonStrateji = d.saat + STRATEJI_ARALIK + zar.A(-1, 1);
        if (v.yikildi || !v.kurulu) return;
        v.hazine += DEVLET_TABAN * (float)STRATEJI_ARALIK / 24;
        if (v.savasta.Count > 0) v.yorgunluk = Mathf.Min(100, v.yorgunluk + .75f);
        else v.yorgunluk = Mathf.Max(0, v.yorgunluk - 1.7f);
        DiplomasiAdim(v);
        SavunmaEmri(v);
        SeferAdim(v);
        BuyukSaldiriAdim(v);
    }

    // ------------------------------------------------------------------------------------------ savas ve baris
    double SavasSuresi(Devlet v, int o) => v.savasBas.TryGetValue(o, out var t) ? d.saat - t : 0;
    bool AteskesVar(int a, int b, out double kalan)
    {
        kalan = d.devletler[a].ateskes.TryGetValue(b, out var t) ? t - d.saat : 0;
        return kalan > 0;
    }

    void DiplomasiAdim(Devlet v)
    {
        // baris: iki taraf da yorulduysa (cifti bir kez dusunmek icin kucuk kimlik karar verir)
        for (int o = v.id + 1; o < 3; o++)
        {
            if (!v.savasta.Contains(o)) continue;
            var k = d.devletler[o];
            double sure = SavasSuresi(v, o);
            if (sure < 24 * 6) continue;
            float p = Mathf.Clamp(((v.yorgunluk + k.yorgunluk) * .5f - 20) / 160, 0, .4f) * (BarisHevesi[(int)v.kisilik] + BarisHevesi[(int)k.kisilik]) * .5f;
            if (KaleSayisi(v.id) <= 1 || KaleSayisi(o) <= 1) p += .05f;                 // cok ezilen masaya oturur
            if (sure > 24 * 30) p += .06f;
            if (KaleSayisi(OYUNCU) >= 4) p += .05f;                                      // buyuyen oyuncuya karsi aralarinda anlasirlar
            if (zar.O(p)) BarisYap(v.id, o, zar.A(10, 18));
        }
        // yeni savas
        if (d.saat < 24 * 6) return;
        int suren = 0;
        foreach (int o in v.savasta) if (o < HAYDUT) suren++;
        float bizim = DevletGucu(v.id), ortalama = 0;
        int sayi = 0, benimKale = KaleSayisi(v.id);
        for (int i = 0; i < 3; i++) if (!d.devletler[i].yikildi) { ortalama += DevletGucu(i); sayi++; }
        ortalama /= Mathf.Max(1, sayi);
        if (suren > 1 || (suren == 1 && bizim < ortalama * 1.15f) || v.yorgunluk > 40 || benimKale == 0) return;
        for (int o = 0; o <= OYUNCU; o++)
        {
            if (o == v.id || v.savasta.Contains(o) || AteskesVar(v.id, o, out _)) continue;
            var k = d.devletler[o];
            if (!k.kurulu || k.yikildi || KaleSayisi(o) == 0) continue;
            float onlar = DevletGucu(o), oran = bizim / Mathf.Max(5, onlar);
            float pay = KaleSayisi(o) / 10f;
            float p = SavasHevesi[(int)v.kisilik] * Mathf.Clamp(oran, .3f, 1.7f);
            p *= Mathf.Clamp(260 / (100 + DevletUzakligi(v.id, o)), .5f, 1.6f);
            if (pay >= .4f) p += .05f * (pay * 10 - 3);                                 // cok buyuyene karsi ittifak
            if (o == OYUNCU) p = p * (1 - Mathf.Clamp(v.oyuncuIliski, -60, 60) * .01f) * new[] { .6f, 1, 1.35f }[Zorluk];
            else if (d.saat < 24 * 14) p *= .5f;
            if (oran < .62f && pay < .4f) p = 0;
            if (suren == 1) p *= .4f;
            if (zar.O(p)) { SavasBaslat(v.id, o, pay < .4f ? null : o == OYUNCU ? "gücünün büyümesinden duyulan korku" : "gücünün büyümesi"); return; }
        }
    }

    static readonly string[] SavasNedeni = { "sınır köylerindeki otlak kavgası", "ödenmeyen geçiş vergisi", "bir elçinin eli boş dönmesi",
        "eski bir miras davası", "yağmalanan kervanlar" };

    /// <summary>Iki devlet arasinda savas baslatir. neden null: rastgele bir bahane.</summary>
    void SavasBaslat(int a, int b, string neden)
    {
        if (a == b || a == HAYDUT || b == HAYDUT || Dusman(a, b)) return;
        Devlet x = d.devletler[a], y = d.devletler[b];
        x.savasta.Add(b);
        y.savasta.Add(a);
        x.savasBas[b] = d.saat;
        y.savasBas[a] = d.saat;
        x.ateskes.Remove(b);
        y.ateskes.Remove(a);
        if (a == OYUNCU || b == OYUNCU)
        {
            int o = a == OYUNCU ? b : a;
            IliskiDegistir(o, -25);
            Duyur(OlayTur.Krallik, a == OYUNCU ? $"{Dil.In(d.devletler[o].ad)} düşmanı oldun" + (neden != null ? $": {neden}." : ".")
                : $"{d.devletler[o].ad} sana savaş açtı!" + (neden != null ? $" Sebep: {neden}." : ""), null, "boru_hucum");
            return;
        }
        if (d.saat < 10) return;                                                     // baslangictaki savas haber degil
        Duyur(OlayTur.Krallik, $"{x.ad} {Dil.E(y.ad)} savaş açtı. Bahane: {neden ?? SavasNedeni[zar.I(0, SavasNedeni.Length)]}.", null, "boru_hucum");
    }

    void BarisYap(int a, int b, float gun)
    {
        Devlet x = d.devletler[a], y = d.devletler[b];
        if (!x.savasta.Remove(b)) return;
        y.savasta.Remove(a);
        x.ateskes[b] = y.ateskes[a] = d.saat + gun * 24;
        x.savasBas.Remove(b);
        y.savasBas.Remove(a);
        x.yorgunluk *= .55f;
        y.yorgunluk *= .55f;
        BarisTemizle(a, b);
        if (a == OYUNCU || b == OYUNCU) Duyur(OlayTur.Iyi, $"{d.devletler[a == OYUNCU ? b : a].ad} ile {gun:0} günlük ateşkes imzalandı.", null, "zafer");
        else Duyur(OlayTur.Krallik, $"{x.ad} ile {y.ad} ateşkes yaptı.");
    }

    /// <summary>Baris olunca suren kusatmalar kalkar, emirler silinir.</summary>
    void BarisTemizle(int a, int b)
    {
        foreach (var y in d.yerlesimler)
        {
            if (y.kusatan < 0) continue;
            var g = GrupBul(y.kusatan);
            if (g != null && ((g.devlet == a && y.devlet == b) || (g.devlet == b && y.devlet == a))) KusatmaKaldir(y);
        }
        foreach (var g in d.gruplar)
        {
            if (g.emirYer < 0 || (g.devlet != a && g.devlet != b)) continue;
            if (!Dusman(g.devlet, Yer(g.emirYer).devlet) && (g.emir == EMIR_KUSAT || g.emir == EMIR_YAGMA)) { EmirSil(g); g.ozel = false;
                if (g.durum == GrupDurum.Yagma || g.durum == GrupDurum.Git) DurumKur(g, GrupDurum.Devriye); }
        }
        for (int i = 0; i < 3; i++)
        {
            var v = d.devletler[i];
            if (v.seferAsama > 0 && !Dusman(i, Yer(v.hedefYer).devlet)) SeferBitir(v, 24);
        }
    }

    // ------------------------------------------------------------------------------------------ savunma
    void SavunmaEmri(Devlet v)
    {
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != v.id) continue;
            var h = SaldiranBul(y);
            if (h == null) continue;
            float onlar = CevreGuc(h.konum, h.devlet, 14), biz = y.kusatan >= 0 ? IceridenYardim(y) : 0, hazir = 0;
            foreach (var g in d.gruplar)
            {
                if (g.silindi || g.devlet != v.id || g.tur != GrupTur.Lord || g.durum == GrupDurum.Savasta || g.durum == GrupDurum.Kusat || g.yerlesim == y.id) continue;
                if (g.emir == EMIR_SAVUN && g.emirYer == y.id) biz += GrupGuc(g);
                else if (LordBosta(g, y.konum, 330)) hazir += GrupGuc(g);
            }
            if (biz >= onlar * 1.15f) continue;
            if (biz + hazir < onlar * .85f && y.id != v.baskent) continue;               // bosuna olume gonderme
            while (biz < onlar * 1.2f)
            {
                Grup s = null;
                float e = 330;
                foreach (var g in d.gruplar)
                {
                    if (g.silindi || g.devlet != v.id || g.tur != GrupTur.Lord || !LordBosta(g, y.konum, e)) continue;
                    if (g.emir == EMIR_SAVUN || (g.yerlesim == y.id && y.kusatan >= 0)) continue;
                    e = Uz(g.konum, y.konum);
                    s = g;
                }
                if (s == null) break;
                biz += GrupGuc(s);
                EmirVer(s, EMIR_SAVUN, y.id, 60);
            }
        }
    }

    /// <summary>Yardim ordusu gelince surlardan cikip destek verebilecek guc.</summary>
    float IceridenYardim(Yerlesim y)
    {
        float t = Guc(y.garnizon) * .35f;
        foreach (var g in d.gruplar) if (g.yerlesim == y.id && !g.silindi && g.tur == GrupTur.Lord && g.devlet == y.devlet) t += GrupGuc(g) * .5f;
        return t;
    }

    bool LordBosta(Grup g, Vector2 p, float r)
    {
        if (g.ozel || g.durum == GrupDurum.Savasta || g.durum == GrupDurum.Kusat || g.durum == GrupDurum.Kac || Uz2(g.konum, p) > r * r) return false;
        if (g.emir == EMIR_KUSAT) return false;
        var l = LordBul(g.lord);
        return l != null && Say(g.askerler) >= LordHedefAsker(l) * .5f;
    }

    // ------------------------------------------------------------------------------------------ sefer
    static readonly List<Grup> adaylar = new List<Grup>();

    void SeferBitir(Devlet v, float bekle)
    {
        foreach (var g in d.gruplar)
            if (g.devlet == v.id && g.tur == GrupTur.Lord && !g.ozel && (g.emir == EMIR_TOPLAN || g.emir == EMIR_KUSAT) && g.durum != GrupDurum.Kusat
                && g.durum != GrupDurum.Savasta) EmirSil(g);
        v.seferAsama = 0;
        v.hedefYer = -1;
        v.seferT = d.saat + bekle;
    }

    void SeferAdim(Devlet v)
    {
        if (v.seferAsama == 0) { if (d.saat >= v.seferT && v.savasta.Count > 0) SeferPlanla(v); return; }
        var y = Yer(v.hedefYer);
        if (y == null || !Dusman(v.id, y.devlet)) { SeferBitir(v, 30); return; }
        float toplam = 0, gelen = 0;
        int n = 0;
        foreach (var g in d.gruplar)
        {
            if (g.silindi || g.devlet != v.id || g.tur != GrupTur.Lord || g.ozel || g.emirYer < 0) continue;
            bool top = g.emir == EMIR_TOPLAN && g.emirYer == v.toplanYer, kus = g.emir == EMIR_KUSAT && g.emirYer == y.id;
            if (!top && !kus) continue;
            n++;
            float gc = GrupGuc(g);
            toplam += gc;
            if (Uz2(g.konum, Yer(v.toplanYer).konum) < 14 * 14) gelen += gc;
        }
        double sure = d.saat - v.seferT;
        if (n == 0) { SeferBitir(v, 40); return; }
        if (v.seferAsama == 1)
        {
            if (gelen < toplam * .8f && sure < 40) return;
            if (gelen < SavunmaGucu(y.id) * 1.02f) { SeferBitir(v, 36); return; }
            v.seferAsama = 2;
            v.seferT = d.saat;
            foreach (var g in d.gruplar)
                if (g.devlet == v.id && !g.silindi && g.emir == EMIR_TOPLAN && g.emirYer == v.toplanYer
                    && Uz2(g.konum, Yer(v.toplanYer).konum) < 14 * 14) EmirVer(g, EMIR_KUSAT, y.id, 24 * 8);
            HaberYaz(OlayTur.Savas, $"{v.ad} ordusu {Dil.E(y.ad)} yürüyor.", Yer(v.toplanYer).konum);
            if (y.devlet == OYUNCU) Bildir(OlayTur.Kotu, $"{v.ad} ordusu {Dil.E(y.ad)} yürüyor!", Yer(v.toplanYer).konum, "boru_hucum", y.id, true);
            return;
        }
        if (sure > 24 * 8) SeferBitir(v, 48);
    }

    void SeferPlanla(Devlet v)
    {
        bool saldirgan = v.kisilik == Kisilik.Saldirgan;
        int azami = saldirgan ? 4 : 3;
        adaylar.Clear();
        foreach (var g in d.gruplar)
        {
            if (g.silindi || g.devlet != v.id || g.tur != GrupTur.Lord || g.emir != EMIR_YOK || g.ozel || g.durum == GrupDurum.Savasta
                || g.durum == GrupDurum.Kusat || g.durum == GrupDurum.Kac) continue;
            if (Say(g.askerler) >= LordHedefAsker(LordBul(g.lord)) * .66f) adaylar.Add(g);
        }
        if (adaylar.Count < 2) { v.seferT = d.saat + 12; return; }
        Yerlesim sec = null, secTop = null;
        float enIyi = 0;
        foreach (var y in d.yerlesimler)
        {
            if (y.tur == YerTur.Koy || !Dusman(v.id, y.devlet) || y.kusatan >= 0) continue;
            if (y.devlet == HAYDUT && d.saat < 24 * 32) continue;                        // Kargayuva once oyuncunun firsati
            if (y.devlet == OYUNCU && Bayrak("saldiriDevlet") > 0 && (Bayrak("saldiriBitti") <= 0 || d.saat - Bayrak("saldiriBitti") < 24 * (Zorluk == 0 ? 10
                : Zorluk == 1 ? 6 : 3))) continue;   // ilk buyuk saldiri tek ordudur; sonra nefes payi
            Yerlesim t = null;
            float e = 1e9f;
            foreach (var q in d.yerlesimler)
            {
                if (q.devlet != v.id || q.tur == YerTur.Koy || q.kusatan >= 0) continue;
                float m = Uz(q.konum, y.konum);
                if (m < e) { e = m; t = q; }
            }
            if (t == null || e > 330) continue;
            float kuvvet = EnYakinKuvvet(t.konum, azami), savunma = SavunmaGucu(y.id) + CevreGuc(y.konum, y.devlet, 45) * .6f, oran = kuvvet / Mathf.Max(5, savunma);
            if (oran < (saldirgan ? 1.14f : 1.3f)) continue;
            float deger = (y.tur == YerTur.Sehir ? 1.7f : 1) * (y.ilkDevlet == v.id ? 1.9f : 1);
            int kalan = KaleSayisi(y.devlet);
            if (y.devlet < 3 && kalan <= 1) deger *= d.saat < 24 * 48 ? 0 : .3f;         // son kalesine kolay kolay yuklenmez
            else if (y.devlet < 3 && kalan == 2) deger *= .55f;
            if (kalan >= 5) deger *= 1.6f;
            if (y.devlet == OYUNCU) deger *= new[] { .6f, .95f, 1.3f }[Zorluk] * (kalan <= 1 ? .5f : 1);
            if (KaleSayisi(v.id) >= 5) deger *= KaleSayisi(v.id) >= 6 ? .12f : .4f;       // genisleyen devlet once elindekini tutar
            float skor = deger * Mathf.Min(oran, 2) / (90 + e);
            if (skor > enIyi) { enIyi = skor; sec = y; secTop = t; }
        }
        if (sec == null || !zar.O(saldirgan ? .55f : .3f)) { v.seferT = d.saat + 14; return; }
        v.hedefYer = sec.id;
        v.toplanYer = secTop.id;
        v.seferAsama = 1;
        v.seferT = d.saat;
        float gereken = SavunmaGucu(sec.id) * 1.7f, yollanan = 0;
        for (int i = 0; i < azami && (i < 2 || yollanan < gereken); i++)
        {
            var g = EnYakinAday(secTop.konum);
            if (g == null) break;
            yollanan += GrupGuc(g);
            EmirVer(g, EMIR_TOPLAN, secTop.id, 70);
            adaylar.Remove(g);
        }
    }

    float EnYakinKuvvet(Vector2 p, int n)
    {
        // en yakin n adayin toplam gucu (aday listesi kisa: secmeli siralama yeter)
        float t = 0, onceki = -1;
        for (int i = 0; i < n; i++)
        {
            float e = 1e9f;
            Grup s = null;
            foreach (var g in adaylar)
            {
                float m = Uz2(g.konum, p) + g.id * .001f;
                if (m > onceki && m < e) { e = m; s = g; }
            }
            if (s == null) break;
            onceki = e;
            t += GrupGuc(s);
        }
        return t;
    }

    Grup EnYakinAday(Vector2 p)
    {
        Grup s = null;
        float e = 1e9f;
        foreach (var g in adaylar) { float m = Uz2(g.konum, p) + g.id * .001f; if (m < e) { e = m; s = g; } }
        return s;
    }

    // ------------------------------------------------------------------------------------------ oyuncunun kralligina ilk buyuk saldiri
    /// <summary>Krallik kurulunca cagrilir: hangi devletin, ne zaman gelecegi belirlenir.</summary>
    void BuyukSaldiriKur()
    {
        int sec = -1;
        float e = 0;
        for (int i = 0; i < 3; i++)
        {
            var v = d.devletler[i];
            if (v.yikildi || KaleSayisi(i) == 0 || AteskesVar(i, OYUNCU, out _)) continue;
            float w = (Dusman(i, OYUNCU) ? 3 : 1) * (1 - v.oyuncuIliski * .006f) / (80 + DevletUzakligi(i, OYUNCU)) * (v.kisilik == Kisilik.Saldirgan ? 1.35f : 1);
            if (w > e) { e = w; sec = i; }
        }
        if (sec < 0) return;
        BayrakYaz("saldiriDevlet", sec + 1);
        BayrakYaz("saldiriT", (float)d.saat + zar.A(4, 11));
    }

    void BuyukSaldiriAdim(Devlet v)
    {
        if ((int)Bayrak("saldiriDevlet") != v.id + 1 || Bayrak("saldiriBitti") > 0) return;
        if (Bayrak("saldiriBasladi") > 0)
        {
            var eski = GrupBul((int)Bayrak("saldiriGrup"));
            if (eski != null && eski.ozel) return;
            if (Bayrak("saldiriVardi") > 0 || Bayrak("saldiriDeneme") >= 3) { BayrakYaz("saldiriBitti", (float)d.saat); return; }
            BayrakYaz("saldiriDeneme", Bayrak("saldiriDeneme") + 1);                  // yolda dagildi: yenisi toplanir
            BayrakYaz("saldiriBasladi", 0);
            BayrakYaz("saldiriT", (float)d.saat + zar.A(6, 16));
            return;
        }
        if (d.saat < Bayrak("saldiriT")) return;
        if (AteskesVar(v.id, OYUNCU, out _)) { BayrakYaz("saldiriDevlet", 0); return; }
        // hedef: oyuncunun bize en yakin kalesi
        Yerlesim hedef = null, cikis = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != OYUNCU || y.tur == YerTur.Koy) continue;
            foreach (var q in d.yerlesimler)
            {
                if (q.devlet != v.id || q.tur == YerTur.Koy || q.kusatan >= 0) continue;
                float m = Uz(y.konum, q.konum);
                if (m < e) { e = m; hedef = y; cikis = q; }
            }
        }
        if (hedef == null) return;
        // komutan: bosta en yakin lord; yoksa yenilmis bir lord yeni birlikle gelir
        Grup g = null;
        e = 1e9f;
        foreach (var q in d.gruplar)
        {
            if (q.silindi || q.devlet != v.id || q.tur != GrupTur.Lord || q.durum == GrupDurum.Savasta || q.durum == GrupDurum.Kusat || q.ozel) continue;
            float m = Uz(q.konum, cikis.konum) + (LordBul(q.lord).hukumdar ? 120 : 0);
            if (m < e) { e = m; g = q; }
        }
        if (g == null)
        {
            foreach (var l in d.lordlar) if (l.devlet == v.id && l.grup < 0) { g = LordGrubuKur(l, 20, cikis.id); break; }
            if (g == null) return;
        }
        if (!Dusman(v.id, OYUNCU)) SavasBaslat(v.id, OYUNCU, $"{Dil.In(hedef.ad)} eski bir {v.kisa} toprağı sayılması");
        float bizim = GrupGuc(OyuncuGrup) + Guc(hedef.garnizon);
        // yolda gecen iki gunde oyuncu da guclenir: varista yaklasik 0.9-1.2 kati olur
        float amac = Mathf.Max(34, bizim * zar.A(1.08f, 1.28f) * new[] { .8f, 1, 1.18f }[Zorluk]);
        var lord = LordBul(g.lord);
        if (e > 60 || !g.gorunur) { g.konum = cikis.konum; g.yerlesim = -1; }
        for (int i = 0; i < 140 && GrupGuc(g) < amac && SayTum(g.askerler) < 110; i++) AskerUret(g.askerler, lord.kultur, 1, LordKalite(lord), zar);
        g.ozel = true;
        g.moral = 72;
        g.erzak = 20;
        EmirVer(g, EMIR_KUSAT, hedef.id, 24 * 12);
        GitYer(g, hedef.id);
        g.emir = EMIR_KUSAT;
        g.emirYer = hedef.id;
        BayrakYaz("saldiriBasladi", (float)d.saat);
        BayrakYaz("saldiriGrup", g.id);
        string sure = Dil.Sure(YolSuresi(g.konum, hedef.konum, HizTaban(g)));
        string haber = $"{lord.ad} {SayTum(g.askerler)} kişilik bir orduyla {Dil.E(hedef.ad)} yürüyor! Yaklaşık {sure} içinde surların önünde olur.";
        Duyur(OlayTur.Kotu, haber, g.konum, "boru_hucum", hedef.id, true);
    }
}
