using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Kusatmalar: oyuncunun ve yapay zekanin kusatma hazirligi, aclik, hucum karari.</summary>
public partial class SeferMotoru
{
    const float MANCINIK_EK = 9;                                      // kocbasindan sonra mancinik icin gereken sure

    /// <summary>Kocbasi ve merdivenlerin hazir olma suresi (saat).</summary>
    public float KusatmaSuresi(int yer)
    {
        var y = Yer(yer);
        return y == null ? 0 : 6 + 2 * y.yapi[(int)Yapi.Kapi] + (y.tur == YerTur.Sehir ? 2 : 0);
    }

    /// <summary>Oyuncunun suren kusatmasi (yoksa null).</summary>
    public Yerlesim OyuncuKusatmasi => OyuncuGrup.durum == GrupDurum.Kusat ? Yer(OyuncuGrup.hedefId) : null;

    /// <summary>0-1: hazirlik ilerlemesi (1 = hucum edilebilir).</summary>
    public float KusatmaHazirlik()
    {
        var y = OyuncuKusatmasi;
        return y == null ? 0 : Mathf.Clamp01((float)(d.saat - y.kusatmaBas) / KusatmaSuresi(y.id));
    }

    // ------------------------------------------------------------------------------------------ oyuncu
    public Cevap KusatmaBaslat(int yer)
    {
        var y = Yer(yer);
        var g = OyuncuGrup;
        if (y == null) return Cevap.Hayir("Yer bulunamadı.");
        if (y.tur == YerTur.Koy) return Cevap.Hayir("Köyler kuşatılmaz.");
        if (y.devlet == OYUNCU) return Cevap.Hayir("Burası zaten senin.");
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Önce karşılaşmayı çöz.");
        if (g.durum == GrupDurum.Kusat && g.hedefId == yer) return Cevap.Hayir("Kuşatma zaten sürüyor.");
        if (Uz(g.konum, y.konum) > KAPI + 6) return Cevap.Hayir("Önce kaleye yaklaşmalısın.");
        if (y.kusatan >= 0) return Cevap.Hayir("Bu kale zaten kuşatma altında.");
        if (Say(g.askerler) < 10) return Cevap.Hayir("Kuşatma için en az 10 sağlam asker gerekir.");
        if (AteskesVar(OYUNCU, y.devlet, out double kalan)) return Cevap.Hayir($"{d.devletler[y.devlet].ad} ile ateşkes sürüyor ({Dil.Sure(kalan)}).");
        if (!Dusman(OYUNCU, y.devlet)) SavasBaslat(OYUNCU, y.devlet, $"{Dil.I(y.ad)} kuşatman");
        g.yerlesim = -1;
        g.durum = GrupDurum.Kusat;
        g.hedefTur = HedefTur.Yerlesim;
        g.hedefId = yer;
        YolSil(g);
        g.konum = UzakNokta(y.konum, Uz(g.konum, y.konum) < 1 ? y.konum + new Vector2(0, -1) : g.konum, KAPI - .5f);
        KusatmaAc(y, 0);
        Duyur(OlayTur.Savas, $"{Dil.I(y.ad)} kuşattın. Koçbaşı ve merdivenler {Dil.Sure(KusatmaSuresi(yer))} içinde hazır olur.", y.konum, "boru_hucum", yer);
        Ipucu("kusatma", "Kuşatmada bekledikçe mancınıklar kurulur ve garnizon aç kalır; ama yardım ordusu gelebilir.");
        return Cevap.Tamam("Kuşatma başladı.");
    }

    public Cevap KusatmaHucum()
    {
        var y = OyuncuKusatmasi;
        if (y == null) return Cevap.Hayir("Süren bir kuşatman yok.");
        if (karsilasma != null || bekleyenSavas != null) return Cevap.Hayir("Önce karşılaşmayı çöz.");
        if (y.kusatmaAsama < 1) return Cevap.Hayir($"Hazırlık sürüyor: {Dil.Sure(KusatmaSuresi(y.id) - (d.saat - y.kusatmaBas))}.");
        if (Say(OyuncuGrup.askerler) < 1) return Cevap.Hayir("Hücum edecek sağlam askerin yok.");
        KarsilasmaAc(KarsilasmaTur.KusatmaHucumu, null, y.id);
        return Cevap.Tamam();
    }

    public void KusatmaBirak()
    {
        var g = OyuncuGrup;
        if (g.durum != GrupDurum.Kusat) return;
        var y = Yer(g.hedefId);
        g.durum = GrupDurum.Bekle;
        g.hedefTur = HedefTur.Yok;
        g.hedefId = -1;
        if (y == null || y.kusatan != 0) return;
        KusatmaKaldir(y);
        Bildir(OlayTur.Bilgi, $"{y.ad} kuşatmasını kaldırdın.", y.konum);
    }

    /// <summary>Kusatma ekrani metni; kusatma yoksa bos.</summary>
    public string KusatmaDurumu()
    {
        var y = OyuncuKusatmasi;
        if (y == null) return "";
        double gecen = d.saat - y.kusatmaBas, kocbasi = KusatmaSuresi(y.id) - gecen, mancinik = kocbasi + MANCINIK_EK;
        string s = kocbasi > 0 ? $"Koçbaşı ve merdivenler: {Dil.Sure(kocbasi)}" : mancinik > 0 ? $"Hücuma hazırsınız. Mancınıklar: {Dil.Sure(mancinik)}"
            : "Mancınıklar suru dövüyor. Her şey hazır.";
        double ac = AclikKalan(y);
        s += ac > 0 ? $"\nKaledeki erzak: yaklaşık {Dil.Sure(ac)}" : "\nKalede açlık başladı; savunanlar eriyor.";
        return s + $"\nSavunan: {Say(y.garnizon)} asker, savunma gücü {SavunmaGucu(y.id):0}";
    }

    double AclikKalan(Yerlesim y) => y.erzak / ErzakTuketimi(y);
    static float ErzakTuketimi(Yerlesim y) => (60 + 30 * y.yapi[(int)Yapi.Ambar]) / ((3 + 2 * y.yapi[(int)Yapi.Ambar]) * 24f);

    // ------------------------------------------------------------------------------------------ ortak
    void KusatmaAc(Yerlesim y, int grup)
    {
        y.kusatan = grup;
        y.kusatmaBas = d.saat;
        y.kusatmaAsama = 0;
    }

    /// <summary>Kusatmayi bitirir; oradaki butun kusatmacilar serbest kalir.</summary>
    void KusatmaKaldir(Yerlesim y)
    {
        y.kusatan = -1;
        y.kusatmaAsama = 0;
        foreach (var g in d.gruplar)
        {
            if (g.silindi || g.durum != GrupDurum.Kusat || g.hedefId != y.id) continue;
            g.durum = g.id == 0 ? GrupDurum.Bekle : GrupDurum.Devriye;
            g.hedefTur = HedefTur.Yok;
            g.hedefId = -1;
            g.ozel = false;
            EmirSil(g);
            YolSil(g);
            g.sonKarar = d.saat + .3;
        }
    }

    /// <summary>Kusatma lideri yok olduysa yerine gececek grup arar; yoksa kusatma kalkar.</summary>
    void KusatmaDevret(Yerlesim y)
    {
        foreach (var g in d.gruplar)
            if (!g.silindi && g.durum == GrupDurum.Kusat && g.hedefId == y.id) { y.kusatan = g.id; return; }
        foreach (var s in d.savaslar)
        {
            if (s.yerlesim != y.id) continue;
            foreach (int id in s.saldiran)                                            // hucum suruyor: onderligi hucumdakilerden biri alir
                if (GrupBul(id) is Grup h && !h.silindi) { y.kusatan = h.id; return; }
            SavasDagit(s);                                                            // saldiran kalmadi: hucum da biter
            break;
        }
        KusatmaKaldir(y);
    }

    void KusatmaAdim()
    {
        foreach (var y in d.yerlesimler)
        {
            if (y.kusatan < 0) continue;
            var g = GrupBul(y.kusatan);
            if (g == null || g.silindi || (g.durum != GrupDurum.Kusat && g.durum != GrupDurum.Savasta)) { KusatmaDevret(y); continue; }
            double gecen = d.saat - y.kusatmaBas;
            float sure = KusatmaSuresi(y.id);
            if (y.kusatmaAsama == 0 && gecen >= sure)
            {
                y.kusatmaAsama = 1;
                if (g.id == 0) Bildir(OlayTur.Savas, "Koçbaşı ve merdivenler hazır. Hücum emrini verebilirsin.", y.konum, "boru_hucum", y.id, true);
            }
            else if (y.kusatmaAsama == 1 && gecen >= sure + MANCINIK_EK)
            {
                y.kusatmaAsama = 2;
                if (g.id == 0) Bildir(OlayTur.Savas, "Mancınıklar kuruldu, surlar dövülüyor.", y.konum, "insaat", y.id);
            }
            float once = y.erzak;
            y.erzak = Mathf.Max(0, y.erzak - ErzakTuketimi(y) * (float)(d.saat - Math.Max(y.kusatmaBas, sonAdimSaat)));
            if (y.erzak <= 0)
            {
                if (once > 0 && y.devlet == OYUNCU) Bildir(OlayTur.Kotu, $"{Dil.De(y.ad)} erzak bitti!", y.konum, "yenilgi", y.id);
                if (y.garnizon.Count > 0 && zar.O((float)(d.saat - sonAdimSaat) * .4f)) Cikar(y.garnizon, y.garnizon[zar.I(0, y.garnizon.Count)],
                    1 + SayTum(y.garnizon) / 30);
                Temizle(y.garnizon);
            }
        }
        sonAdimSaat = d.saat;
    }
    double sonAdimSaat { get => d.sonAdimSaat; set => d.sonAdimSaat = value; }

    // ------------------------------------------------------------------------------------------ yapay zeka
    void KusatmayaKatil(Grup g, Yerlesim y)
    {
        if (y.kusatan >= 0)
        {
            var ks = GrupBul(y.kusatan);
            if (ks != null && ks.devlet != g.devlet)
            {
                if (Dusman(g.devlet, ks.devlet) && ks.durum == GrupDurum.Kusat && !(ks.id == 0 && d.saat < d.dokunulmaz)
                    && GrupGuc(g) > CevreGuc(ks.konum, ks.devlet, 12) * .9f) { KovalaBasla(g, ks); return; }
                if (!g.ozel) EmirSil(g);
                DurumKur(g, GrupDurum.Devriye);
                YolSil(g);
                g.sonKarar = d.saat + 3;
                return;
            }
        }
        g.durum = GrupDurum.Kusat;
        g.kovalaBas = d.saat;
        g.hedefTur = HedefTur.Yerlesim;
        g.hedefId = y.id;
        YolSil(g);
        g.sonKarar = d.saat + 1;
        if (g.ozel && y.devlet == OYUNCU) BayrakYaz("saldiriVardi", 1);
        if (y.kusatan >= 0) return;
        KusatmaAc(y, g.id);
        string m = $"{g.ad} {Dil.I(y.ad)} kuşattı.";
        if (y.devlet == OYUNCU || OyuncuGrup.yerlesim == y.id) Duyur(OlayTur.Kotu, m + $" Hücum için {Dil.Sure(KusatmaSuresi(y.id))} hazırlık yaparlar.",
            y.konum, "boru_hucum", y.id, true);
        else Duyur(OlayTur.Savas, m, y.konum);
    }

    /// <summary>Kusatma liderinin saatlik karari: bekle, hucum et ya da vazgec.</summary>
    void KusatmaKarar(Grup g)
    {
        g.sonKarar = d.saat + zar.A(.8f, 1.2f);
        var y = Yer(g.hedefId);
        if (y == null || !Dusman(g.devlet, y.devlet) || y.kusatan < 0) { g.ozel = false; EmirSil(g); DurumKur(g, GrupDurum.Devriye); return; }
        if (y.kusatan != g.id) return;
        float biz = 0;
        bool gelen = false;
        foreach (var q in d.gruplar)
        {
            if (q.silindi || q.devlet != g.devlet) continue;
            if (q.durum == GrupDurum.Kusat && q.hedefId == y.id) biz += GrupGuc(q);
            else if (q.emir == EMIR_KUSAT && q.emirYer == y.id && Uz2(q.konum, y.konum) < 70 * 70) gelen = true;
        }
        double gecen = d.saat - y.kusatmaBas;
        float oran = biz / Mathf.Max(3, SavunmaGucu(y.id));
        if (y.kusatmaAsama >= 1)
        {
            if (gelen && gecen < KusatmaSuresi(y.id) + 12) return;
            float gerek = g.ozel ? .5f : gecen > 24 * 4 ? .88f : .99f;
            if (oran >= gerek) { HucumBaslat(y, g); return; }
        }
        if ((oran < .66f && !gelen && !g.ozel) || gecen > 24 * 7)
        {
            HaberYaz(OlayTur.Savas, $"{g.ad} {y.ad} kuşatmasını kaldırdı.", y.konum);
            if (y.devlet == OYUNCU) Bildir(OlayTur.Iyi, $"{g.ad} {y.ad} kuşatmasını kaldırdı.", y.konum, "zafer", y.id);
            KusatmaKaldir(y);
        }
    }

    /// <summary>Oyuncu savunmaya yetisebilir mi: iceride ya da 34 birim yakinda ve serbest.</summary>
    bool OyuncuSavunabilir(Yerlesim y)
    {
        var o = OyuncuGrup;
        if (o.durum == GrupDurum.Savasta || karsilasma != null) return false;
        if (o.yerlesim == y.id) return true;
        if (o.yerlesim >= 0 || o.durum == GrupDurum.Kusat) return false;
        bool ilgili = y.devlet == OYUNCU;
        foreach (var q in d.gorevler) if (q.durum == GorevDurum.Aktif && q.tur == GorevTur.KaleSavunma && q.hedefYer == y.id) ilgili = true;
        return ilgili && Uz2(o.konum, y.konum) < 34 * 34;
    }

    void HucumBaslat(Yerlesim y, Grup g)
    {
        foreach (var s in d.savaslar) if (s.yerlesim == y.id) return;
        if (OyuncuSavunabilir(y)) { KarsilasmaAc(KarsilasmaTur.KaleSavunmasi, g, y.id); return; }
        KaleHucumKur(y);
        if (y.devlet == OYUNCU) Duyur(OlayTur.Kotu, $"{Dil.E(y.ad)} hücum başladı! Yetişirsen savunmaya katılabilirsin.", y.konum, "boru_hucum", y.id, true);
    }

    /// <summary>Koye giren yagmacilara karsi oyuncu yakindaysa savunma karsilasmasi acar.</summary>
    bool KoySavunmasiAc(Grup g, Yerlesim y)
    {
        var o = OyuncuGrup;
        if (karsilasma != null || o.durum == GrupDurum.Savasta || o.durum == GrupDurum.Kusat || d.saat < d.dokunulmaz) return false;
        if (o.yerlesim != y.id && (o.yerlesim >= 0 || Uz2(o.konum, y.konum) > 15 * 15)) return false;
        if (!Dusman(OYUNCU, g.devlet) || Dusman(OYUNCU, y.devlet)) return false;
        KarsilasmaAc(KarsilasmaTur.KoySavunmasi, g, y.id);
        return true;
    }
}
