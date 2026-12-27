using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Harita gruplarinin ortak kararlari ve lordlar: tehdit, av, devriye, emirler, varis, yagma. Her grup kendi karar saatinde (sonKarar) dusunur.</summary>
public partial class SeferMotoru
{
    public const int EMIR_YOK = 0, EMIR_SAVUN = 1, EMIR_TOPLAN = 2, EMIR_KUSAT = 3, EMIR_YAGMA = 4;
    const float YAGMA_SURE = 5;

    // ------------------------------------------------------------------------------------------ guc
    /// <summary>Oyuncunun kendi savas degeri (asker gucu birimiyle).</summary>
    public float OyuncuGuc()
    {
        var o = d.oyuncu;
        float donanim = 0;
        for (int i = 0; i < 10; i++)
        {
            var e = o.kusanilan[i];
            var t = e == null ? null : Esyalar.Bul(e.id);
            if (t != null) donanim += t.kademe * .16f;
        }
        float y = Mathf.Max(Yt(Yetenek.YakinDovus), Yt(Yetenek.Okculuk)) * .35f + (Yt(Yetenek.Binicilik) + Yt(Yetenek.Dayaniklilik)) * .15f;
        return (2.2f + .22f * o.seviye + donanim + y) * Mathf.Lerp(.35f, 1, o.can);
    }

    /// <summary>Grubun savas gucu: askerler, moral, komutan.</summary>
    public float GrupGuc(Grup g)
    {
        float k = Guc(g.askerler) * (.85f + .25f * g.moral / 100);
        if (g.tur == GrupTur.Oyuncu) return k + OyuncuGuc();
        if (g.lord >= 0)
        {
            var l = LordBul(g.lord);
            if (l != null) k = k * (1 + .008f * l.seviye) + 1.5f + .2f * l.seviye;
        }
        return k;
    }

    bool SavasciGrup(Grup g) => g.tur == GrupTur.Lord || g.tur == GrupTur.Haydut || g.tur == GrupTur.Oyuncu;

    /// <summary>Bir noktanin cevresinde ayni devletin acik arazideki toplam gucu.</summary>
    float CevreGuc(Vector2 p, int devlet, float r)
    {
        float t = 0;
        foreach (var g in d.gruplar)
            if (g.devlet == devlet && !g.silindi && g.yerlesim < 0 && SavasciGrup(g) && Uz2(g.konum, p) < r * r) t += GrupGuc(g);
        return t;
    }

    Grup TehditBul(Grup g, float menzil, out float oran)
    {
        oran = 0;
        Grup r = null;
        float biz = -1;
        foreach (var h in d.gruplar)
        {
            if (h == g || h.silindi || h.yerlesim >= 0 || h.durum == GrupDurum.Savasta || !SavasciGrup(h) || !Dusman(g.devlet, h.devlet)
                || Uz2(g.konum, h.konum) > menzil * menzil) continue;
            if (h.tur == GrupTur.Oyuncu && g.tur == GrupTur.Lord && !Dusman(OYUNCU, g.devlet)) continue;
            if (biz < 0) biz = Mathf.Max(.1f, g.tur == GrupTur.Kervan || g.tur == GrupTur.Koylu ? GrupGuc(g) : CevreGuc(g.konum, g.devlet, 12));
            float o = CevreGuc(h.konum, h.devlet, 12) / biz;
            if (o > oran) { oran = o; r = h; }
        }
        return r;
    }

    // ------------------------------------------------------------------------------------------ ortak
    void Karar(Grup g)
    {
        switch (g.tur)
        {
            case GrupTur.Lord: KararLord(g); break;
            case GrupTur.Haydut: KararHaydut(g); break;
            case GrupTur.Kervan: KararKervan(g); break;
            case GrupTur.Koylu: KararKoylu(g); break;
        }
    }

    void DurumKur(Grup g, GrupDurum s)
    {
        g.durum = s;
        g.kovalaBas = d.saat;
    }

    void GitYer(Grup g, int yer, GrupDurum s = GrupDurum.Git)
    {
        g.yerlesim = -1;
        g.hedefTur = HedefTur.Yerlesim;
        g.hedefId = yer;
        DurumKur(g, s);
        HedefeYuru(g, Yer(yer).konum);
    }

    void GitYerNokta(Grup g, Vector2 p, GrupDurum s = GrupDurum.Devriye)
    {
        g.yerlesim = -1;
        g.hedefTur = HedefTur.Nokta;
        g.hedefId = -1;
        DurumKur(g, s);
        HedefeYuru(g, p);
    }

    void KovalaBasla(Grup g, Grup h)
    {
        g.yerlesim = -1;
        g.hedefTur = HedefTur.Grup;
        g.hedefId = h.id;
        DurumKur(g, GrupDurum.Kovala);
        HedefeYuru(g, h.konum);
        if (h.id == 0 && Uz(g.konum, h.konum) < 45 && d.saat > Bayrak("pesinde"))
        {
            BayrakYaz("pesinde", (float)d.saat + 4);
            Bildir(OlayTur.Kotu, $"{g.ad} ({SayTum(g.askerler)}) peşinde!", g.konum, "boru_hucum");
        }
    }

    void EmirSil(Grup g) { g.emir = EMIR_YOK; g.emirYer = -1; }

    void EmirVer(Grup g, int emir, int yer, float sure)
    {
        g.emir = emir;
        g.emirYer = yer;
        g.emirBiter = d.saat + sure;
        if (g.durum != GrupDurum.Savasta) g.sonKarar = Math.Min(g.sonKarar, d.saat + zar.A(.1f, 1.2f));
    }

    void GrupGirer(Grup g, Yerlesim y)
    {
        g.yerlesim = y.id;
        g.konum = y.konum;
        g.hedefTur = HedefTur.Yok;
        g.hedefId = -1;
        DurumKur(g, GrupDurum.Yerlesimde);
        YolSil(g);
        g.sonKarar = d.saat + zar.A(.5f, 1.5f);
    }

    /// <summary>Kovalayan ve kacan gruplarin her adimdaki yol takibi ve temas denetimi; ayrica varis.</summary>
    void TakipAdim(Grup g)
    {
        if (g.durum == GrupDurum.Kac)
        {
            if (!YolBitti(g)) return;
            var s = g.hedefTur == HedefTur.Yerlesim ? Yer(g.hedefId) : null;
            if (s != null && Uz(g.konum, s.konum) < 3 && !Dusman(g.devlet, s.devlet) && s.kusatan < 0) GrupGirer(g, s);
            else { DurumKur(g, GrupDurum.Devriye); g.sonKarar = d.saat; }
            return;
        }
        var h = GrupBul(g.hedefId);
        if (h == null || h.silindi || h.yerlesim >= 0 || !Dusman(g.devlet, h.devlet) || d.saat - g.kovalaBas > (g.ozel ? 60 : 8) || (h.id == 0 && d.saat < d.dokunulmaz))
        {
            DurumKur(g, GrupDurum.Devriye);
            YolSil(g);
            g.sonKarar = d.saat;
            return;
        }
        float u = Uz(g.konum, h.konum);
        if (u < TEMAS)
        {
            if (h.durum == GrupDurum.Savasta) SavasaKat(g, h);
            else if (h.id == 0 || (h.gorev >= 0 && h.tur == GrupTur.Kervan && Uz2(h.konum, OyuncuGrup.konum) < 17 * 17 && OyuncuGrup.yerlesim < 0
                && OyuncuGrup.durum != GrupDurum.Savasta)) KarsilasmaAc(KarsilasmaTur.GrupSaldirdi, g);
            else HaritaSavasiKur(g, h);
            return;
        }
        double gecen = d.saat - g.yolT;
        if (yolHakki <= 0) return;
        if ((YolBitti(g) && gecen > .1) || (gecen > (u < 14 ? .3 : 1.3) && Uz2(g.hedef, h.konum) > 4)) HedefeYuru(g, h.konum);
    }

    void KacBasla(Grup g, Grup tehdit)
    {
        Yerlesim s = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler)
        {
            if (y.kusatan >= 0 || Dusman(g.devlet, y.devlet) || (y.devlet != g.devlet && g.tur == GrupTur.Lord) || y.devlet == HAYDUT != (g.devlet == HAYDUT)) continue;
            float m = Uz(g.konum, y.konum), t = Uz(tehdit.konum, y.konum);
            if (m > t + 6 || m > 150) continue;
            if (y.tur == YerTur.Koy) m += 25;
            if (m < e) { e = m; s = y; }
        }
        if (s != null) { GitYer(g, s.id, GrupDurum.Kac); }
        else
        {
            var yon = (g.konum - tehdit.konum).normalized;
            if (yon == Vector2.zero) yon = new Vector2(1, 0);
            var p = g.konum + yon * 30;
            if (!dunya.Gecilir(p)) p = dunya.YakinGecilir(p);
            if (Uz(p, tehdit.konum) < Uz(g.konum, tehdit.konum)) p = dunya.YakinGecilir(g.konum + new Vector2(-yon.y, yon.x) * 28);
            GitYerNokta(g, p, GrupDurum.Kac);
        }
        g.sonKarar = d.saat + 2.2;
    }

    // ------------------------------------------------------------------------------------------ lord
    public int LordHedefAsker(Lord l)
    {
        var v = d.devletler[l.devlet];
        float n = 36 + 1.1f * l.seviye + (l.hukumdar ? 12 : 0) + Mathf.Clamp(v.hazine / 400, 0, 10) + (v.savasta.Count > 0 ? 5 : 0);
        if (v.id < 3 && d.zorluk != 1) n *= d.zorluk == 0 ? .9f : 1.1f;
        return Mathf.RoundToInt(Mathf.Min(74, n));
    }

    void KararLord(Grup g)
    {
        g.sonKarar = d.saat + zar.A(.9f, 1.5f);
        var l = LordBul(g.lord);
        if (l == null) { g.silindi = true; return; }
        if (g.durum == GrupDurum.Kusat) { KusatmaKarar(g); return; }
        if (g.durum == GrupDurum.Yagma) { YagmaKarar(g); return; }
        int saglam = Say(g.askerler), hedef = LordHedefAsker(l);
        if (g.emir != EMIR_YOK && d.saat > g.emirBiter && !g.ozel) EmirSil(g);
        if (g.yerlesim >= 0) { LordIcerde(g, l, saglam, hedef); return; }
        if (!g.ozel)
        {
            var t = TehditBul(g, 24, out float oran);
            if (t != null && oran > (l.kisilik == Kisilik.Saldirgan ? 1.5f : 1.28f)) { KacBasla(g, t); return; }
            if (saglam < hedef * .42f || g.erzak < 1 || g.moral < 30)
            {
                if (g.emir != EMIR_SAVUN || saglam < 14) { EmirSil(g); EveDon(g); return; }
            }
        }
        switch (g.emir)
        {
            case EMIR_SAVUN: if (LordSavun(g)) return; break;
            case EMIR_TOPLAN: if (Uz(g.konum, Yer(g.emirYer).konum) > 3) GitYer(g, g.emirYer); else GrupGirer(g, Yer(g.emirYer)); return;
            case EMIR_KUSAT:
                if (!Dusman(g.devlet, Yer(g.emirYer).devlet)) { EmirSil(g); g.ozel = false; break; }
                if (g.durum != GrupDurum.Git || g.hedefId != g.emirYer || YolBitti(g)) GitYer(g, g.emirYer);
                return;
            case EMIR_YAGMA:
                if (!Dusman(g.devlet, Yer(g.emirYer).devlet)) { EmirSil(g); break; }
                if (g.durum != GrupDurum.Git || g.hedefId != g.emirYer) GitYer(g, g.emirYer);
                return;
        }
        if (g.durum == GrupDurum.Kovala) return;
        if (AvBul(g, l)) return;
        if (g.durum == GrupDurum.Git && !YolBitti(g)) return;
        if (g.durum == GrupDurum.Devriye && !YolBitti(g)) return;
        LordDevriye(g, l);
    }

    void EveDon(Grup g)
    {
        Yerlesim s = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != g.devlet || y.kusatan >= 0) continue;
            float m = Uz(g.konum, y.konum) + (y.tur == YerTur.Koy ? 90 : 0);
            if (m < e) { e = m; s = y; }
        }
        if (s == null) { GitYerNokta(g, RastgeleNokta(g.konum, 20, 40)); return; }
        if (g.durum == GrupDurum.Git && g.hedefTur == HedefTur.Yerlesim && g.hedefId == s.id && !YolBitti(g)) return;
        GitYer(g, s.id);
    }

    void LordIcerde(Grup g, Lord l, int saglam, int hedef)
    {
        var y = Yer(g.yerlesim);
        var v = d.devletler[g.devlet];
        if (Dusman(g.devlet, y.devlet)) { g.yerlesim = -1; DurumKur(g, GrupDurum.Devriye); return; }
        int toplam = SayTum(g.askerler);
        if (y.devlet == g.devlet)
        {
            int n = Mathf.Min(hedef - toplam, y.tur == YerTur.Koy ? 1 : l.hukumdar ? 3 : 2, (int)(v.hazine / 28));
            if (n > 0 && y.kusatan < 0) { AskerUret(g.askerler, l.kultur, n, LordKalite(l) * .8f, zar); v.hazine -= n * 28; }
            g.erzak = 8;
        }
        Iyilestir(g.askerler, 1.2f, .7f);
        g.moral += (70 - g.moral) * .08f;
        double kaldi = d.saat - g.kovalaBas;
        if (y.kusatan >= 0) return;                                                // kusatmada iceride savunur
        if (g.emir == EMIR_TOPLAN && g.emirYer == y.id) return;
        bool hazir = saglam >= hedef * .84f || (v.hazine < 40 && kaldi > 30) || kaldi > 90;
        bool emirVar = g.emir != EMIR_YOK && saglam >= hedef * .42f;
        if (!emirVar && (!hazir || kaldi < 5)) return;
        if (!emirVar && Gece && !zar.O(.15f)) return;                               // geceyi iceride gecirir
        var t = TehditBul(g, 20, out float oran);
        if (t != null && oran > 1.2f && !g.ozel) return;
        g.yerlesim = -1;
        DurumKur(g, GrupDurum.Devriye);
        g.sonKarar = d.saat + .05;
    }

    /// <summary>Savunma emri: kusatan ya da yagmalayan dusmana yurur; gucumuz yetmiyorsa yakinda bekler.</summary>
    bool LordSavun(Grup g)
    {
        var y = Yer(g.emirYer);
        var h = SaldiranBul(y);
        if (h == null) { EmirSil(g); return false; }
        float u = Uz(g.konum, h.konum);
        if (u > 32) { if (g.durum != GrupDurum.Git || g.hedefId != y.id || YolBitti(g)) GitYer(g, y.id); return true; }
        float biz = CevreGuc(g.konum, g.devlet, 26) + (h.durum == GrupDurum.Kusat ? IceridenYardim(y) : 0), onlar = CevreGuc(h.konum, h.devlet, 14);
        if (biz > onlar * .92f) { if (g.durum != GrupDurum.Kovala || g.hedefId != h.id) KovalaBasla(g, h); }
        else
        {
            g.durum = GrupDurum.Devriye;                                            // yardim gelene kadar uzaktan izler
            YolSil(g);
            if (u < 20) KacBasla(g, h);
        }
        return true;
    }

    /// <summary>Yerlesimi kusatan ya da yagmalayan dusman grup.</summary>
    Grup SaldiranBul(Yerlesim y)
    {
        if (y.kusatan >= 0) return GrupBul(y.kusatan);
        foreach (var g in d.gruplar)
            if (!g.silindi && Dusman(g.devlet, y.devlet) && (g.durum == GrupDurum.Yagma || g.emir == EMIR_YAGMA) && g.emirYer == y.id
                && Uz2(g.konum, y.konum) < 40 * 40) return g;
        return null;
    }

    /// <summary>Yakindaki zayif dusmanin pesine duser.</summary>
    bool AvBul(Grup g, Lord l)
    {
        float biz = -1, enIyi = 0;
        Grup s = null;
        foreach (var h in d.gruplar)
        {
            if (h.silindi || h == g || h.yerlesim >= 0 || h.durum == GrupDurum.Savasta || !Dusman(g.devlet, h.devlet) || h.gorev >= 0 || h.ozel) continue;
            float u2 = Uz2(g.konum, h.konum);
            if (u2 > 40 * 40) continue;
            if (h.id == 0 && d.saat < d.dokunulmaz) continue;
            if ((h.tur == GrupTur.Kervan || h.tur == GrupTur.Koylu) && l.kisilik != Kisilik.Saldirgan) continue;
            if (biz < 0) biz = CevreGuc(g.konum, g.devlet, 12);
            float onlar = Mathf.Max(.5f, SavasciGrup(h) ? CevreGuc(h.konum, h.devlet, 12) : GrupGuc(h)), o = biz / onlar;
            if (o < (l.kisilik == Kisilik.Saldirgan ? 1.08f : l.kisilik == Kisilik.Savunmaci ? 1.3f : 1.18f)) continue;
            float u = Mathf.Sqrt(u2);
            if (u > 14 && HizTaban(h) > HizTaban(g) * 1.08f) continue;
            float p = Mathf.Min(o, 2.5f) * (h.tur == GrupTur.Lord || h.id == 0 ? 1.8f : 1) / (12 + u);
            if (p > enIyi) { enIyi = p; s = h; }
        }
        if (s == null || !zar.O(.7f)) return false;
        KovalaBasla(g, s);
        return true;
    }

    void LordDevriye(Grup g, Lord l)
    {
        var v = d.devletler[g.devlet];
        if (zar.O(.22f)) { EveDon(g); return; }
        // savastaki saldirgan lordlar dusman koyune akin eder
        if (v.savasta.Count > 0 && d.saat > 72 && zar.O(l.kisilik == Kisilik.Saldirgan ? .22f : l.kisilik == Kisilik.Dengeli ? .08f : .03f))
        {
            var k = AkinHedefi(g);
            if (k != null) { EmirVer(g, EMIR_YAGMA, k.id, 60); GitYer(g, k.id); return; }
        }
        // kendi yerlesimleri arasinda dolasir; sinirdakiler agir basar
        Yerlesim s = null;
        float e = 0;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet != g.devlet) continue;
            float w = zar.F() * (y.tur == YerTur.Koy ? .8f : 1) / (1 + Uz(g.konum, y.konum) / 220);
            if (Uz2(g.konum, y.konum) < 20 * 20) w *= .3f;
            if (y.id == g.ev) w *= 1.25f;
            if (w > e) { e = w; s = y; }
        }
        if (s == null) GitYerNokta(g, RastgeleNokta(g.konum, 20, 50));
        else GitYerNokta(g, RastgeleNokta(s.konum, 9, 22));
    }

    Yerlesim AkinHedefi(Grup g)
    {
        Yerlesim s = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler)
        {
            if (y.tur != YerTur.Koy || !Dusman(g.devlet, y.devlet) || y.devlet == HAYDUT || d.saat - y.yagmaT < 24 * 8) continue;
            float m = Uz(g.konum, y.konum) * zar.A(.7f, 1.3f);
            if (m < e && m < 210) { e = m; s = y; }
        }
        return s;
    }

    Vector2 RastgeleNokta(Vector2 m, float az, float cok)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = zar.F() * 6.2831f, r = zar.A(az, cok);
            var p = m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (dunya.Gecilir(p) && (i > 8 || !EngelArada(m, p))) return p;
        }
        return dunya.YakinGecilir(m);
    }

    /// <summary>Iki nokta arasinda dag, nehir ya da deniz var mi (dolambacli devriye yollarini onler).</summary>
    bool EngelArada(Vector2 a, Vector2 b)
    {
        int n = Mathf.CeilToInt(Uz(a, b) / 4);
        for (int i = 1; i < n; i++) if (dunya.HizK(Vector2.Lerp(a, b, i / (float)n)) <= 0) return true;
        return false;
    }

    // ------------------------------------------------------------------------------------------ varis (Git bitince)
    /// <summary>Git durumundaki grubun her adimdaki varis denetimi.</summary>
    void VarisAdim(Grup g)
    {
        if (g.durum != GrupDurum.Git || g.hedefTur != HedefTur.Yerlesim) { if (YolBitti(g) && g.durum == GrupDurum.Git) { DurumKur(g, GrupDurum.Devriye);
            g.sonKarar = d.saat; } return; }
        var y = Yer(g.hedefId);
        float u2 = Uz2(g.konum, y.konum);
        bool dusman = Dusman(g.devlet, y.devlet);
        if (dusman && u2 < KAPI * KAPI)
        {
            if (g.emir == EMIR_KUSAT && y.tur != YerTur.Koy) { KusatmayaKatil(g, y); return; }
            if (g.emir == EMIR_YAGMA && y.tur == YerTur.Koy) { YagmaBasla(g, y); return; }
            EmirSil(g);
            DurumKur(g, GrupDurum.Devriye);
            YolSil(g);
            g.sonKarar = d.saat;
            return;
        }
        if (u2 > 2 && !YolBitti(g)) return;
        if (y.kusatan >= 0 || dusman)                                              // kusatma altinda: disarida kalir
        {
            DurumKur(g, GrupDurum.Devriye);
            YolSil(g);
            g.sonKarar = d.saat + .5;
            return;
        }
        GrupGirer(g, y);
        if (g.tur == GrupTur.Kervan && g.gorev >= 0) EskortVardi(g, y);
        if (g.tur == GrupTur.Kervan) KervanVardi(g, y);
        else if (g.tur == GrupTur.Koylu) KoyluVardi(g, y);
    }

    // ------------------------------------------------------------------------------------------ yagma
    void YagmaBasla(Grup g, Yerlesim y)
    {
        DurumKur(g, GrupDurum.Yagma);
        YolSil(g);
        g.emirYer = y.id;
        g.sonKarar = d.saat + 1;
        if (KoySavunmasiAc(g, y)) return;
        if (y.devlet == OYUNCU) Duyur(OlayTur.Kotu, $"{g.ad} {Dil.I(y.ad)} yağmalıyor!", y.konum, "boru_hucum", y.id);
        else if (g.gorev >= 0) Bildir(OlayTur.Kotu, $"Haydutlar {Dil.E(y.ad)} girdi! Köylüler dayanmaya çalışıyor.", y.konum, "boru_hucum", y.id);
    }

    void YagmaKarar(Grup g)
    {
        var y = Yer(g.emirYer);
        if (y == null || !Dusman(g.devlet, y.devlet)) { EmirSil(g); DurumKur(g, GrupDurum.Devriye); return; }
        if (KoySavunmasiAc(g, y)) return;
        var t = TehditBul(g, 22, out float oran);
        if (t != null && oran > 1.2f) { EmirSil(g); KacBasla(g, t); return; }
        if (d.saat - g.kovalaBas < YAGMA_SURE) { g.sonKarar = d.saat + .6; return; }
        // milis direnir: birkac kayip
        int kayip = zar.I(0, 1 + MilisSayisi(y) / 4);
        for (int i = 0; i < kayip && SayTum(g.askerler) > 3; i++) Cikar(g.askerler, g.askerler[zar.I(0, g.askerler.Count)], 1);
        YagmaIsle(y);
        if (g.devlet < 3) d.devletler[g.devlet].hazine += 260;
        else g.altin += 160;
        HaberYaz(OlayTur.Kotu, $"{g.ad} {Dil.I(y.ad)} yağmaladı.", y.konum);
        if (y.devlet == OYUNCU || g.gorev >= 0) Bildir(OlayTur.Kotu, $"{g.ad} {Dil.I(y.ad)} yağmaladı.", y.konum, "yenilgi", y.id);
        if (g.gorev >= 0) GorevYagmalandi(g.gorev);
        g.gorev = -1;
        g.ozel = false;
        EmirSil(g);
        DurumKur(g, GrupDurum.Devriye);
        g.sonKarar = d.saat + .1;
    }
}
