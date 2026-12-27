using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Haritada suren yapay zeka savaslari ve kale hucumlari: kurulus, katilma, otomatik cozum.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ harita savaslari (yapay zeka)
    HaritaSavasi SavasBulId(int id) { if (id >= 0) foreach (var s in d.savaslar) if (s.id == id) return s; return null; }

    void SavasaSok(List<int> l, Grup g)
    {
        l.Add(g.id);
        g.durum = GrupDurum.Savasta;
        YolSil(g);
    }

    /// <summary>Acik arazide iki dusman grup carpisti; yakindaki yoldaslar katilir.</summary>
    void HaritaSavasiKur(Grup a, Grup b)
    {
        var s = new HaritaSavasi { id = d.sonrakiId++, konum = (a.konum + b.konum) * .5f, bas = d.saat };
        if (!dunya.Gecilir(s.konum)) s.konum = b.konum;
        int kusatilan = b.durum == GrupDurum.Kusat ? b.hedefId : -1;
        SavasaSok(s.saldiran, a);
        SavasaSok(s.savunan, b);
        foreach (var g in d.gruplar)
        {
            if (g.id == 0 || g.silindi || g.yerlesim >= 0 || g.durum == GrupDurum.Savasta) continue;
            float u2 = Uz2(g.konum, s.konum);
            bool ayniKusatma = kusatilan >= 0 && g.durum == GrupDurum.Kusat && g.hedefId == kusatilan;
            if (u2 > 12 * 12 && !ayniKusatma) continue;
            if (!SavasciGrup(g) && g.devlet != b.devlet) continue;
            if (g.devlet == a.devlet && SavasciGrup(g)) SavasaSok(s.saldiran, g);
            else if (g.devlet == b.devlet) SavasaSok(s.savunan, g);
            else if (g.tur == GrupTur.Lord && a.devlet == HAYDUT && Dusman(g.devlet, HAYDUT) && !Dusman(g.devlet, b.devlet)) SavasaSok(s.savunan, g);
        }
        int n = 0;
        foreach (int id in s.saldiran) n += SayTum(GrupBul(id).askerler);
        foreach (int id in s.savunan) n += SayTum(GrupBul(id).askerler);
        s.biter = d.saat + Mathf.Clamp(1.2f + n / 45f, 1.4f, 4.5f);
        d.savaslar.Add(s);
        if (Uz(s.konum, OyuncuGrup.konum) < GorusMenzili()) Bildir(OlayTur.Savas, $"{a.ad} ile {b.ad} çarpışıyor.", s.konum);
    }

    void SavasaKat(Grup g, Grup h)
    {
        var s = SavasBul(h.id);
        if (s == null) { DurumKur(g, GrupDurum.Devriye); return; }
        SavasaSok(s.saldiran.Contains(h.id) ? s.savunan : s.saldiran, g);
        s.biter += .5;
    }

    /// <summary>Kusatmacilarin hucumu: haritada birkac saat surer, sonra otomatik cozulur.</summary>
    void KaleHucumKur(Yerlesim y)
    {
        foreach (var q in d.savaslar) if (q.yerlesim == y.id) return;
        var s = new HaritaSavasi { id = d.sonrakiId++, konum = y.konum, yerlesim = y.id, bas = d.saat, biter = d.saat + 3.5 };
        var ks = GrupBul(y.kusatan);
        if (ks == null) { KusatmaKaldir(y); return; }
        foreach (var g in d.gruplar)
        {
            if (g.id == 0 || g.silindi || g.durum == GrupDurum.Savasta) continue;
            if (g.durum == GrupDurum.Kusat && g.hedefId == y.id) SavasaSok(s.saldiran, g);
            else if (g.yerlesim == y.id && g.tur == GrupTur.Lord) SavasaSok(s.savunan, g);
        }
        d.savaslar.Add(s);
    }

    void HaritaSavasAdim()
    {
        for (int i = d.savaslar.Count - 1; i >= 0; i--) if (i < d.savaslar.Count && d.saat >= d.savaslar[i].biter) SavasCoz(d.savaslar[i]);
    }

    /// <summary>Savastan sag cikan gruplari serbest birakir ve savasi siler.</summary>
    void SavasDagit(HaritaSavasi s)
    {
        foreach (var l in new[] { s.saldiran, s.savunan })
            foreach (int id in l)
            {
                var g = GrupBul(id);
                if (g == null || g.silindi || g.id == 0) continue;
                if (g.yerlesim >= 0) g.durum = GrupDurum.Yerlesimde;
                else if (s.yerlesim >= 0 && s.saldiran.Contains(id) && Yer(s.yerlesim).kusatan >= 0) { g.durum = GrupDurum.Kusat; g.hedefId = s.yerlesim;
                    g.hedefTur = HedefTur.Yerlesim; }
                else g.durum = GrupDurum.Devriye;
                g.kovalaBas = d.saat;
                g.sonKarar = d.saat + zar.A(1, 2.5f);
            }
        d.savaslar.Remove(s);
    }

    void TarafKur(OtoTaraf t, List<Kaynak> ks, List<int> l)
    {
        t.Sifirla();
        ks.Clear();
        float moral = 0, n = 0;
        Lord km = null;
        foreach (int id in l)
        {
            var g = GrupBul(id);
            if (g == null || g.silindi) continue;
            KaynakEkle(ks, g);
            t.EkleYigin(g.askerler);
            float s = Say(g.askerler);
            moral += g.moral * s;
            n += s;
            var q = g.lord >= 0 ? LordBul(g.lord) : null;
            if (q != null) { t.kahraman += 1 + .15f * q.seviye; if (km == null || q.seviye > km.seviye) km = q; }
        }
        t.moral = n > 0 ? moral / n : 60;
        t.carpan = LordCarpan(km);
    }

    void SavasCoz(HaritaSavasi s)
    {
        TarafKur(otoA, bizK, s.saldiran);
        TarafKur(otoB, onlarK, s.savunan);
        var y = Yer(s.yerlesim);
        int dvA = TarafDevlet(s.saldiran, -1), dvB = TarafDevlet(s.savunan, s.yerlesim);
        if (y != null)
        {
            onlarK.Add(new Kaynak { l = y.garnizon, y = y });
            otoB.EkleYigin(y.garnizon);
            otoB.zirh = SurK(y) * (y.kusatmaAsama > 1 ? .9f : 1);
            otoB.surda = true;
            if (y.devlet == OYUNCU) otoB.carpan *= OyuncuCarpan();
        }
        bool a = dvA >= 0 && OtoSavas.Coz(otoA, otoB, dunya.Tur(s.konum), zar);
        KayipDagit(bizK, otoA.kayip);
        KayipDagit(onlarK, otoB.kayip);
        var yenilen = a ? s.savunan : s.saldiran;
        var yenen = a ? s.saldiran : s.savunan;
        int dvYenen = a ? dvA : dvB, dvYenilen = a ? dvB : dvA;
        Grup bas = null;
        foreach (int id in yenen)
        {
            var g = GrupBul(id);
            if (g == null || g.silindi) continue;
            if (SayTum(g.askerler) == 0) { GrupYenildi(g, dvYenilen); continue; }     // kazandi ama kimsesi kalmadi
            if (bas == null || Say(g.askerler) > Say(bas.askerler)) bas = g;
            g.moral = Mathf.Min(90, g.moral + 7);
            if (OrtGuc(g.askerler) < 2.5f) Terfi(g.askerler, Mathf.Min(8, 1 + SayTum(g.askerler) / 9), zar);
            var l = g.lord >= 0 ? LordBul(g.lord) : null;
            if (l != null) { l.zafer++; if (l.zafer % 5 == 0 && l.seviye < 16) l.seviye++; }
        }
        string kaybedenAd = null;
        foreach (int id in yenilen)
        {
            var g = GrupBul(id);
            if (g == null || g.silindi) continue;
            kaybedenAd = kaybedenAd ?? g.ad;
            if (g.tur == GrupTur.Kervan && dvYenen < 3) d.devletler[dvYenen].hazine += 150;
            else if (g.tur == GrupTur.Lord && dvYenen < 3) d.devletler[dvYenen].hazine += 220;
            GrupYenildi(g, dvYenen);
        }
        if (bas != null && kaybedenAd != null && (dvYenen < 3 || dvYenilen < 3) && Uz(s.konum, OyuncuGrup.konum) < GorusMenzili()) Bildir(OlayTur.Savas,
            $"{bas.ad} {Dil.I(kaybedenAd)} yendi.", s.konum);
        if (y != null)
        {
            if (a) { SavasDagit(s); Fethet(y, dvA, bas); return; }
            KusatmaKaldir(y);
            Duyur(OlayTur.Savas, $"{Dil.In(y.ad)} surları dayandı; hücum püskürtüldü.", y.konum, y.devlet == OYUNCU ? "zafer" : null, y.id);
        }
        SavasDagit(s);
        // acik arazide kusatmacilar yenildiyse kusatma kalkar
        foreach (var q in d.yerlesimler) if (q.kusatan > 0 && (GrupBul(q.kusatan) is not Grup kg || kg.silindi)) KusatmaDevret(q);
    }
}
