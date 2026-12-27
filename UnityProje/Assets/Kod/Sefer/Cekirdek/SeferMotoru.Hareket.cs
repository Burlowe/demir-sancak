using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>Zamanin akisi, yurume, yollar, gorus ve oyuncunun hareket emirleri.</summary>
public partial class SeferMotoru
{
    /// <summary>En buyuk alt adim (saat). Buyuk Adim cagrilari buna bolunur.</summary>
    const float AZAMI_ADIM = .2f;
    const float TEMAS = 3.2f;                                      // iki grubun karsilasma uzakligi
    const float KAPI = 8.5f;                                       // giremedigimiz yerlesimin onunde durma uzakligi

    /// <summary>Dunyayi ilerletir (oyun saati). Harita gorunumu her kare cagirir. Karsilasma acikken ya da savas surerken hicbir sey yapmaz.</summary>
    public void Adim(float saat)
    {
        if (saat <= 0 || karsilasma != null || bekleyenSavas != null) return;
        while (saat > 1e-5f && karsilasma == null)
        {
            float a = Mathf.Min(saat, AZAMI_ADIM);
            AltAdim(a);
            saat -= a;
        }
        d.rastgele = zar.s;
    }

    /// <summary>Bu alt adimda kalan yol arama hakki: aramalar karelere yayilir, takilma olmaz. Hakki biten grup bir sonraki adimda dusunur.</summary>
    int yolHakki;

    void AltAdim(float dt)
    {
        d.saat += dt;
        yolHakki = 1 + (int)(dt / .06f);
        IlkIpuclari();
        HavaAdim();
        for (int i = 0; i < d.gruplar.Count; i++)
        {
            var g = d.gruplar[i];
            if (!g.silindi) Ilerlet(g, dt);
        }
        OyuncuAdim(dt);
        // kararlar zamana yayilidir: her grubun kendi karar saati vardir
        for (int i = 1; i < d.gruplar.Count; i++)
        {
            var g = d.gruplar[i];
            if (g.silindi || g.durum == GrupDurum.Savasta) continue;
            if (g.durum == GrupDurum.Kovala || g.durum == GrupDurum.Kac) TakipAdim(g);
            else if (g.durum == GrupDurum.Git) VarisAdim(g);
            if (karsilasma != null) break;
            if (g.silindi || g.durum == GrupDurum.Savasta || d.saat < g.sonKarar || yolHakki <= 0) continue;
            Karar(g);
            if (karsilasma != null) break;
        }
        for (int i = 1; i < d.gruplar.Count; i++)
        {
            var g = d.gruplar[i];
            if (!g.silindi && d.saat >= g.gunT) GrupGunluk(g);
        }
        HaritaSavasAdim();
        KusatmaAdim();
        foreach (var y in d.yerlesimler)
        {
            if (y.insaat >= 0 && d.saat >= y.insaatBiter && y.kusatan < 0) InsaatBitir(y);
            if (d.saat >= y.gunT) YerlesimGunluk(y);
        }
        for (int i = 0; i < 3; i++)
        {
            var v = d.devletler[i];
            if (d.saat >= v.sonStrateji) StratejiAdim(v);
        }
        if (d.saat >= d.nufusT) { d.nufusT = d.saat + 1.5; NufusAdim(); }
        if (d.saat >= d.gorevT) { d.gorevT = d.saat + .5; GorevAdim(); }
        SilinenleriAt();
    }

    /// <summary>Yok olan gruplari listeden atar; onderligini yitiren kusatmayi hemen devreder ya da kaldirir (arayuz bosta kimlik gormesin).</summary>
    void SilinenleriAt()
    {
        bool atildi = false;
        for (int i = d.gruplar.Count - 1; i > 0; i--)
        {
            if (!d.gruplar[i].silindi) continue;
            d.gruplar.RemoveAt(i);
            atildi = true;
        }
        if (!atildi) return;
        foreach (var y in d.yerlesimler) if (y.kusatan > 0 && GrupBul(y.kusatan) == null) KusatmaDevret(y);
    }

    void HavaAdim()
    {
        if (d.saat < d.havaBiter) return;
        bool kuzey = DunyaUret.Kuzey(OyuncuGrup.konum.x, OyuncuGrup.konum.y) > .5f, bozkir = DunyaUret.Bozkirlik(OyuncuGrup.konum.x, OyuncuGrup.konum.y) > .5f;
        float r = zar.F();
        if (kuzey) d.hava = r < .38f ? 0 : r < .62f ? 1 : r < .70f ? 3 : 4;
        else if (bozkir) d.hava = r < .66f ? 0 : r < .90f ? 1 : r < .96f ? 2 : 3;
        else d.hava = r < .48f ? 0 : r < .74f ? 1 : r < .91f ? 2 : 3;
        d.havaBiter = d.saat + zar.A(9, 30);
    }

    public bool Gece => d.GunSaati < 5.5f || d.GunSaati > 21.5f;

    // ------------------------------------------------------------------------------------------ hiz
    const float TABAN_HIZ = 6f;

    /// <summary>Birim/saat; arazi, buyukluk, gece ve hava dahil.</summary>
    public float Hiz(Grup g) => HizTaban(g) * Mathf.Max(.45f, dunya.HizK(g.konum)) * OrtamHizK();

    float OrtamHizK() => (Gece ? .9f : 1) * (d.hava == 2 ? .95f : d.hava == 4 ? .92f : 1);

    static float BuyuklukK(int n) => Mathf.Clamp(1.14f - .0044f * n, .74f, 1.12f);

    /// <summary>Araziden bagimsiz hiz.</summary>
    float HizTaban(Grup g)
    {
        int n = 0, yarali = 0, atli = 0;
        foreach (var a in g.askerler)
        {
            n += a.Toplam;
            yarali += a.yarali;
            if (Askerler.Bul(a.tip).Atli) atli += a.Toplam;
        }
        if (g.tur == GrupTur.Oyuncu) n++;
        float h = TABAN_HIZ * BuyuklukK(n) * (n > 0 ? 1 + .24f * atli / n - .16f * yarali / n : 1);
        switch (g.tur)
        {
            case GrupTur.Kervan: h *= .86f; break;
            case GrupTur.Koylu: h *= .8f; break;
            case GrupTur.Haydut: if (g.durum == GrupDurum.Kac) h *= .8f; break;      // ganimet yuklu, daginik kacis: yetisilebilir
            case GrupTur.Oyuncu:
                h *= (1 + .02f * Yt(Yetenek.Binicilik)) * (1 + YedekAtK()) * (d.oyuncu.kusanilan[Karakter.BINEK] != null ? 1.05f : 1);
                h *= YukK();
                if (g.erzak <= 0) h *= .8f;
                break;
        }
        return h;
    }

    int YedekAt() { int n = 0; foreach (var e in d.oyuncu.envanter) if (e.id == "mal:at") n += e.adet; return n; }
    float YedekAtK() => Mathf.Min(.10f, YedekAt() * .02f);

    /// <summary>Tasinan yuk (mal, esya, erzak) ve tasima siniri.</summary>
    public float YukAgirligi()
    {
        float a = OyuncuGrup.erzak * .5f;
        foreach (var e in d.oyuncu.envanter)
        {
            var t = Esyalar.Bul(e.id);
            if (t != null && t.id != "mal:at") a += t.agirlik * e.adet;
        }
        return a;
    }
    public float YukSiniri() => 80 + SayTum(OyuncuGrup.askerler) * 9 + YedekAt() * 90;
    float YukK() { float o = YukAgirligi() / YukSiniri(); return o <= 1 ? 1 : Mathf.Max(.7f, 1 - (o - 1) * .35f); }

    /// <summary>Hizi olusturan etkenler, satir satir.</summary>
    public string HizAciklama(Grup g)
    {
        var b = new StringBuilder();
        void S(string ad, float k)
        {
            int y = Mathf.RoundToInt((k - 1) * 100);
            if (y != 0) b.Append(ad).Append(y > 0 ? " +%" : " -%").Append(Mathf.Abs(y)).Append('\n');
        }
        int n = SayTum(g.askerler), yarali = SayYarali(g.askerler), atli = 0;
        foreach (var a in g.askerler) if (Askerler.Bul(a.tip).Atli) atli += a.Toplam;
        b.Append($"Toplam {Hiz(g):0.0}\n");
        S(ZeminAd(g.konum), dunya.HizK(g.konum));
        S(n + " asker", BuyuklukK(n + (g.tur == GrupTur.Oyuncu ? 1 : 0)));
        if (n > 0) { S("Atlılar", 1 + .24f * atli / n); S("Yaralılar", 1 - .16f * yarali / n); }
        if (g.tur == GrupTur.Oyuncu)
        {
            S("Binicilik", 1 + .02f * Yt(Yetenek.Binicilik));
            S("Yedek atlar", 1 + YedekAtK());
            S("Kendi atın", d.oyuncu.kusanilan[Karakter.BINEK] != null ? 1.05f : 1);
            S("Ağır yük", YukK());
            if (g.erzak <= 0) S("Açlık", .8f);
        }
        S("Gece", Gece ? .9f : 1);
        S(d.hava == 2 ? "Yağmur" : "Kar yağışı", d.hava == 2 ? .95f : d.hava == 4 ? .92f : 1);
        return b.ToString().TrimEnd('\n');
    }

    public string ZeminAd(Vector2 p)
    {
        int k = DunyaUret.Hucre(p);
        if (dunya.kopru[k]) return "Köprü";
        if (dunya.yol[k]) return "Yol";
        switch ((Arazi)dunya.tur[k])
        {
            case Arazi.Orman: return "Orman";
            case Arazi.KarOrman: return "Karlı orman";
            case Arazi.Kar: return "Kar";
            case Arazi.Tepe: return "Yamaç";
            case Arazi.Bozkir: return "Bozkır";
            case Arazi.Kiyi: return "Kıyı";
            case Arazi.Dag: return "Dağ";
            case Arazi.Deniz: return "Deniz";
            case Arazi.Nehir: return "Nehir";
            default: return "Ova";
        }
    }

    // ------------------------------------------------------------------------------------------ gorus
    public float GorusMenzili()
    {
        float m = 90;
        if (Gece) m *= .75f;
        if (d.hava == 3) m *= .65f;
        else if (d.hava == 2 || d.hava == 4) m *= .88f;
        return m * (1 + .015f * Yt(Yetenek.Okculuk));
    }

    void GorunurlukTazele()
    {
        var o = OyuncuGrup;
        float m = GorusMenzili();
        for (int i = 0; i < d.gruplar.Count; i++)
        {
            var g = d.gruplar[i];
            g.hizi = Hiz(g);
            if (i == 0) { g.gorunur = true; continue; }
            bool gizliYer = g.yerlesim >= 0;
            bool g2 = !gizliYer && Uz2(g.konum, o.konum) < m * m;
            if (!g2 && !gizliYer)                                                   // kendi topraklarimizdan gelen haber
                foreach (var y in d.yerlesimler) if (y.devlet == OYUNCU && Uz2(y.konum, g.konum) < 45 * 45) { g2 = true; break; }
            if (!g2 && !gizliYer) g2 = GorevHedefiMi(g);                              // gorev hedefi uzaktan izlenir
            g.gorunur = g2;
        }
    }

    /// <summary>Hedef grup izlenebilir mi: gorev hedefleri uzaktan da bulunur (halk yolunu tarif eder), digerleri goruste olmali.</summary>
    bool TakipEdilir(Grup h) => GorevHedefiMi(h) || Uz(h.konum, OyuncuGrup.konum) < GorusMenzili() * 1.15f;

    // ------------------------------------------------------------------------------------------ yol ve yurume
    static readonly Dictionary<int, List<Vector2>> yolOnbellek = new Dictionary<int, List<Vector2>>();

    /// <summary>Yerlesimden yerlesime yollar onbelleklidir (sonuc yalniz uclara baglidir, kayitla degismez).</summary>
    List<Vector2> YolAl(Vector2 a, Vector2 b)
    {
        int ya = YerTam(a), yb = ya >= 0 ? YerTam(b) : -1;
        yolHakki--;
        if (yb < 0) return dunya.YolBul(a, b);
        int an = ya * 100 + yb;
        if (!yolOnbellek.TryGetValue(an, out var l)) yolOnbellek[an] = l = dunya.YolBul(a, b);
        return new List<Vector2>(l);
    }

    int YerTam(Vector2 p) { foreach (var y in d.yerlesimler) if (y.konum == p) return y.id; return -1; }

    void HedefeYuru(Grup g, Vector2 p)
    {
        g.hedef = p;
        g.yolT = d.saat;
        g.yol = YolAl(g.konum, p);
        g.yolI = g.yol.Count > 1 ? 1 : 0;
    }

    static void YolSil(Grup g) { g.yol = null; g.yolI = 0; }
    static bool YolBitti(Grup g) => g.yol == null || g.yolI >= g.yol.Count;

    static float YolUzunlugu(List<Vector2> l) { float u = 0; for (int i = 1; i < l.Count; i++) u += (l[i] - l[i - 1]).magnitude; return u; }

    /// <summary>Iki nokta arasinin tahmini suresi (saat).</summary>
    float YolSuresi(Vector2 a, Vector2 b, float hiz = 5.6f)
    {
        var l = YolAl(a, b);
        float t = 0;
        for (int i = 1; i < l.Count; i++) t += (l[i] - l[i - 1]).magnitude / (hiz * Mathf.Max(.45f, dunya.HizK((l[i] + l[i - 1]) * .5f)));
        return t;
    }

    static bool Yurur(GrupDurum s) => s != GrupDurum.Savasta && s != GrupDurum.Kusat && s != GrupDurum.Yerlesimde && s != GrupDurum.Bekle && s != GrupDurum.Yagma;

    void Ilerlet(Grup g, float dt)
    {
        g.hizi = 0;
        if (!Yurur(g.durum) || YolBitti(g)) return;
        g.hizi = Hiz(g);
        float kalan = g.hizi * dt;
        var yon = Vector2.zero;
        while (kalan > 0 && g.yolI < g.yol.Count)
        {
            var h = g.yol[g.yolI];
            var f = h - g.konum;
            float m = f.magnitude;
            if (m <= kalan)
            {
                if (dunya.Gecilir(h)) g.konum = h;
                g.yolI++;
                kalan -= m;
                if (m > .01f) yon = f / m;
                continue;
            }
            yon = f / m;
            var q = g.konum + yon * kalan;
            if (!dunya.Gecilir(q)) q = KoseGec(g, yon, kalan, m);
            g.konum = q;
            break;
        }
        if (yon != Vector2.zero) g.yon = Mathf.Atan2(yon.x, yon.y) * Mathf.Rad2Deg;
    }

    /// <summary>Kisaltilmis yol gecilmez bir hucrenin kosesine degerse az ilerideki gecilir noktaya atlar.</summary>
    Vector2 KoseGec(Grup g, Vector2 yon, float adim, float azami)
    {
        for (float s = adim + .3f; s < Mathf.Min(azami, 5); s += .3f)
        {
            var q = g.konum + yon * s;
            if (dunya.Gecilir(q)) return q;
        }
        g.yol = dunya.YolBul(g.konum, g.yol[g.yol.Count - 1]);
        g.yolI = Mathf.Min(1, g.yol.Count);
        return g.konum;
    }

    // ------------------------------------------------------------------------------------------ oyuncu emirleri
    bool EmirAlir => karsilasma == null && bekleyenSavas == null && OyuncuGrup.durum != GrupDurum.Savasta;

    /// <summary>Emir oncesi: kusatmayi birakir, yerlesimden cikar. Cikis bir karsilasma actiysa (kusatma altinda huruc) false.</summary>
    bool YolaHazir()
    {
        if (!EmirAlir) return false;
        var g = OyuncuGrup;
        if (g.durum == GrupDurum.Kusat) KusatmaBirak();
        if (g.yerlesim >= 0) YerlesimdenCik();
        return karsilasma == null;
    }

    public void GitNokta(Vector2 p)
    {
        if (float.IsNaN(p.x) || float.IsNaN(p.y) || !YolaHazir()) return;
        OyuncuHedef(HedefTur.Nokta, -1, p);
    }

    public void GitYerlesim(int yer)
    {
        var y = Yer(yer);
        if (y == null || !EmirAlir) return;
        var g = OyuncuGrup;
        if (g.yerlesim == yer || (g.durum == GrupDurum.Kusat && g.hedefId == yer)) return;
        if (YolaHazir()) OyuncuHedef(HedefTur.Yerlesim, yer, y.konum);
    }

    public void GitGrup(int grup)
    {
        var h = GrupBul(grup);
        if (h == null || h.id == 0 || h.silindi || !YolaHazir()) return;
        OyuncuHedef(HedefTur.Grup, grup, h.konum);
    }

    public void GitKamp(int kamp)
    {
        var k = Kamp(kamp);
        if (k == null || !YolaHazir()) return;
        OyuncuHedef(HedefTur.Kamp, kamp, k.konum);
    }

    /// <summary>Durur; yerlesimde ve kusatmada bir sey yapmaz.</summary>
    public void Dur()
    {
        var g = OyuncuGrup;
        if (g.durum == GrupDurum.Kusat || g.durum == GrupDurum.Savasta || g.yerlesim >= 0) return;
        g.durum = GrupDurum.Bekle;
        g.hedefTur = HedefTur.Yok;
        g.hedefId = -1;
        YolSil(g);
    }

    void OyuncuHedef(HedefTur tur, int id, Vector2 p)
    {
        var g = OyuncuGrup;
        g.hedefTur = tur;
        g.hedefId = id;
        g.durum = tur == HedefTur.Grup ? GrupDurum.Kovala : GrupDurum.Git;
        HedefeYuru(g, p);
    }

    // ------------------------------------------------------------------------------------------ oyuncunun her adimi
    void OyuncuAdim(float dt)
    {
        var g = OyuncuGrup;
        OyuncuBakim(g, dt);
        if (((int)(d.saat * 10)) != ((int)((d.saat - dt) * 10))) GorunurlukTazele();
        if (d.saat >= d.oyuncuGunT) { d.oyuncuGunT += 24; OyuncuGunluk(); }
        if (g.durum == GrupDurum.Git || g.durum == GrupDurum.Kovala) OyuncuVaris(g);
    }

    void OyuncuVaris(Grup g)
    {
        switch (g.hedefTur)
        {
            case HedefTur.Nokta:
                if (YolBitti(g)) Dur();
                break;
            case HedefTur.Yerlesim:
            {
                var y = Yer(g.hedefId);
                if (y == null) { Dur(); break; }
                float u = Uz(g.konum, y.konum);
                if (!Girilir(y, out string neden) && u < KAPI)
                {
                    Dur();
                    if (y.kusatan > 0 && GrupBul(y.kusatan) is Grup ks && Dusman(OYUNCU, ks.devlet)) { GrupTemas(ks); break; }
                    Bildir(OlayTur.Bilgi, neden, y.konum, null, y.id, true);
                    break;
                }
                if (u < 1.5f || YolBitti(g)) YerlesimeGir(y.id);
                break;
            }
            case HedefTur.Grup:
            {
                var h = GrupBul(g.hedefId);
                if (h == null || h.silindi || h.yerlesim >= 0 || !TakipEdilir(h))
                {
                    Dur();
                    Bildir(OlayTur.Bilgi, "Hedef gözden kayboldu.");
                    break;
                }
                float u = Uz(g.konum, h.konum);
                if (h.gorev >= 0 && h.tur == GrupTur.Kervan && !Dusman(OYUNCU, h.devlet))     // eskort: durmadan izler
                {
                    if (u < 6) { YolSil(g); break; }
                }
                else if (u < TEMAS) { Dur(); GrupTemas(h); break; }
                if (YolBitti(g) || (d.saat - g.yolT > (u < 20 ? .15f : .6f) && Uz(g.hedef, h.konum) > 1.5f)) HedefeYuru(g, h.konum);
                break;
            }
            case HedefTur.Kamp:
            {
                var k = Kamp(g.hedefId);
                if (k == null) { Dur(); break; }
                if (Uz(g.konum, k.konum) > 4 && !YolBitti(g)) break;
                Dur();
                if (k.aktif) KarsilasmaAc(KarsilasmaTur.KampaSaldirdin, null, -1, k.id);
                else Bildir(OlayTur.Bilgi, k.ad + " terk edilmiş; yalnızca sönmüş ateşler var.", k.konum);
                break;
            }
            default: Dur(); break;
        }
    }

    /// <summary>Kapisi bize kapali bir yerlesimin onundeysek kimligi (arayuz kusatma/yagma dugmelerini gosterir), degilsek -1.</summary>
    public int KapidakiYer
    {
        get
        {
            var g = OyuncuGrup;
            if (g.yerlesim >= 0) return -1;
            foreach (var y in d.yerlesimler) if (Uz2(g.konum, y.konum) < (KAPI + 4) * (KAPI + 4) && !Girilir(y, out _)) return y.id;
            return -1;
        }
    }

    void IlkIpuclari()
    {
        if (Bayrak("ipucu_basla") > 0) return;
        Ipucu("basla", $"Hoş geldin {d.oyuncu.ad}. On iki askerin ve küçük bir kesen var. Önce {Dil.E("Rosenbach")} uğra: asker topla, köylülerin derdini dinle.");
    }
}
