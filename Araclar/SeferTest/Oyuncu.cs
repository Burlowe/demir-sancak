using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Videodaki oyuncu gibi oynayan bot: asker toplar, gorev alir, haydut avlar, ganimet satar, Kargayuva'yi kusatir, kralligini kurar ve savunur.
/// Gercek sure tahmini: haritada 2x hizla gecen sure + dovusulen savas basina 210 sn + yerlesim ziyareti basina 30 sn.
/// </summary>
public class Bot
{
    public const float SAVAS_SN = 210, ZIYARET_SN = 30;
    public readonly SeferMotoru m;
    public double sn;                                               // tahmini gercek sure
    public int savasSayisi, kazanilan, ziyaret, gorevTamam;
    public double ilkSavas = -1, kusatma = -1, krallik = -1, saldiriHaberi = -1, saldiri = -1;
    public double krallikSaat = -1, saldiriSaat = -1;
    public int ilkSavasDusman, asker10, asker15, asker25, savunma = -1; public float guc10, guc15; public int kusatmaAsker, kusatmaSeviye, kusatmaDusman;
    public Action<Olay, Karsilasma, SavasOzet> dinle;
    public string hata; public bool ayrinti; public double sonBosluk; public int yenilgi; int tehditYer = -1; double tehditT; public float savunmaSans; public string savunmaSayi = "";
    readonly Dictionary<int, double> sonZiyaret = new Dictionary<int, double>();
    readonly Zar z;
    double oncekiSaat;

    public Bot(int tohum, int zorluk, bool ay = false)
    {
        m = DunyaTest.Kur(tohum, zorluk, tohum % 3);
        z = new Zar((ulong)tohum * 977 + 5);
        oncekiSaat = m.d.saat;
        ayrinti = ay;
    }

    void L(string s) { if (ayrinti) Console.WriteLine($"  [{sn / 60,5:0.0} dk, gun {m.d.Gun,2} {m.d.GunSaati:00}h, {SeferMotoru.SayTum(m.OyuncuGrup.askerler),2} asker, {m.d.oyuncu.altin,5} altin, sv {m.d.oyuncu.seviye}] {s}"); }

    int Asker => SeferMotoru.SayTum(m.OyuncuGrup.askerler);

    void Zaman()
    {
        sn += (m.d.saat - oncekiSaat) / (SeferMotoru.SaatHizi * 2);
        oncekiSaat = m.d.saat;
        if (asker10 == 0 && sn >= 600) { asker10 = Asker; guc10 = m.GrupGuc(m.OyuncuGrup); }
        if (asker15 == 0 && sn >= 900) { asker15 = Asker; guc15 = m.GrupGuc(m.OyuncuGrup); }
        if (asker25 == 0 && sn >= 1500) asker25 = Asker;
        while (m.olaylar.Count > 0)
        {
            var o = m.olaylar.Dequeue();
            dinle?.Invoke(o, null, null);
            if (ayrinti && o.tur != OlayTur.Bilgi) L("OLAY " + o.metin);
            if (saldiriHaberi < 0 && krallik >= 0 && o.metin.Contains("kişilik bir orduyla")) saldiriHaberi = sn;
            if (o.tur == OlayTur.Gorev && o.metin.StartsWith("Görev tamam")) gorevTamam++;
            if (o.yerlesim >= 0 && o.metin.Contains("yürüyor!")) { tehditYer = o.yerlesim; tehditT = m.d.saat; }
        }
    }

    // ------------------------------------------------------------------ savas
    void KarsilasmaCoz()
    {
        var k = m.karsilasma;
        dinle?.Invoke(null, k, null);
        if (!k.dusmanca) { m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); return; }
        float sans = Math.Min(.98f, k.kazanmaSansi + .12f);
        bool kaleSavunma = k.tur == KarsilasmaTur.KaleSavunmasi;
        if (sans < .45f && !kaleSavunma)
        {
            if (k.konusOlur && m.d.oyuncu.altin >= k.harac) { L("harac " + k.harac); m.KarsilasmaSec(KarsilasmaSecim.Konus); return; }
            if (k.kacOlur) { L($"kac {k.baslik} sans {k.kacmaSansi:0.00}"); m.KarsilasmaSec(KarsilasmaSecim.Kac); return; }
            if (k.cekilOlur) { L("geri cekil " + k.baslik); m.KarsilasmaSec(KarsilasmaSecim.GeriCekil); return; }
        }
        if (ilkSavas < 0) { ilkSavas = sn; ilkSavasDusman = k.onlarSayi; }
        if (kaleSavunma && saldiri < 0) { saldiri = sn; saldiriSaat = m.d.saat; savunmaSans = k.kazanmaSansi; savunmaSayi = $"{k.bizSayi}-{k.onlarSayi} guc {k.bizGuc:0}-{k.onlarGuc:0}"; }
        int once = Asker;
        var g = m.KarsilasmaSec(KarsilasmaSecim.Savas);
        var s = Dovus(g, m, z);
        sn += SAVAS_SN;
        savasSayisi++;
        if (s.kazandi) kazanilan++; else yenilgi++;
        var o = m.SavasBitti(s);
        dinle?.Invoke(null, null, o);
        L($"SAVAS {k.tur} {k.bizSayi}-{k.onlarSayi} (sans {k.kazanmaSansi:0.00}) {(s.kazandi ? "KAZANDI" : "kaybetti")} {g.sahne} asker {once}->{Asker} altin {o.altin} xp {o.xp:0} ganimet {o.ganimet.Count}");
        if (kaleSavunma && savunma < 0) savunma = s.kazandi ? 1 : 0;
        m.GanimetAl(o, null);
        PuanDagit();
    }

    /// <summary>Savas sahnesinin yerine: ayni girdiyle otomatik savas; oyuncu yetenekli oynar (kahraman katkisi yuksek).</summary>
    public static SavasSonuc Dovus(SavasGirdi g, SeferMotoru m, Zar z, float ustalik = 2.2f)
    {
        var a = new OtoTaraf { moral = g.taraf[0].moral, kahraman = m.OyuncuGuc() * ustalik, carpan = 1.08f, yaraliOran = .45f };
        var b = new OtoTaraf { moral = g.taraf[1].moral, kahraman = g.taraf[1].komutan != null ? 3 : 0, carpan = 1.05f };
        a.EkleYigin(g.taraf[0].askerler);
        b.EkleYigin(g.taraf[1].askerler);
        if (g.tur == SavasTur.KaleSaldiri || g.tur == SavasTur.KaleSavunma)
        {
            var sv = g.tur == SavasTur.KaleSaldiri ? b : a;
            sv.surda = true;
            sv.zirh = 1.32f + .14f * g.yapi[0] + .05f * g.yapi[1] + .08f * g.yapi[2];
        }
        bool kz = OtoSavas.Coz(a, b, Arazi.Ova, z);
        var s = new SavasSonuc { kazandi = kz, oyuncuCan = z.A(.3f, .9f), oyuncuDevirdigi = z.I(3, 10), sure = 200 };
        foreach (var p in a.kayip) s.kayip[0][p.Key] = p.Value;
        foreach (var p in b.kayip) s.kayip[1][p.Key] = p.Value;
        return s;
    }

    void PuanDagit()
    {
        while (m.d.oyuncu.puan > 0)
        {
            var y = m.d.oyuncu.yetenek[3] < 4 ? Yetenek.Liderlik : m.d.oyuncu.yetenek[0] < 3 ? Yetenek.YakinDovus : Yetenek.Dayaniklilik;
            if (!m.YetenekArtir(y).ok) break;
        }
    }

    // ------------------------------------------------------------------ yerlesim ziyareti
    void Ziyaret(Yerlesim y)
    {
        ziyaret++;
        sn += ZIYARET_SN;
        sonZiyaret[y.id] = m.d.saat;
        m.EsyalariSat(y.id);
        for (int i = m.d.oyuncu.envanter.Count - 1; i >= 0; i--) if (m.d.oyuncu.envanter[i].id.StartsWith("mal:")) m.Sat(y.id, i, 99);
        int rezerv = m.KrallikVar && savunma >= 0 ? Mathf.RoundToInt(m.GunlukGider(3) * 3.5f) : 0;
        Gelistir(rezerv + (Asker < 44 ? 420 : 160));
        // gorevler
        for (int i = y.teklifler.Count - 1; i >= 0; i--)
        {
            var q = y.teklifler[i];
            bool al = false;
            if (q.tur == GorevTur.HaydutAvi || q.tur == GorevTur.KoyKoruma) al = q.adet < Asker * .95f + 3;
            else if (q.tur == GorevTur.KomutanYen) al = q.hedefGrup < 0 && q.adet < Asker * .8f + 3;
            else if (q.tur == GorevTur.KampTemizle) al = Asker > 22 && Yakin(m.Kamp(q.hedefKamp).konum) < 260;
            else if (q.tur == GorevTur.ErzakUlastir) al = q.mal == "erzak" && Yakin(m.Yer(q.hedefYer).konum) < 170 && m.d.oyuncu.altin > 260;
            if (!al) continue;
            var c = m.GorevAl(y.id, i);
            L("GOREV " + q.baslik + " -> " + c.mesaj);
            if (c.ok && q.mal == "erzak") m.ErzakAl(y.id, q.adet + 6);
        }
        float gunluk = m.GunlukMaas(m.OyuncuGrup) + 20;
        int alinan = 0;
        for (int i = y.havuz.Count - 1; i >= 0; i--)
        {
            var h = y.havuz[i];
            int f = m.IseAlimFiyat(y.id, h.tip), n = 0;
            while (n < h.saglam && Asker + n < m.AzamiAsker() && m.d.oyuncu.altin - (n + 1) * f > gunluk * 1.6f + 60 + rezerv * .6f) n++;
            if (n > 0) { var c = m.AskerTopla(y.id, h.tip, n); if (c.ok) alinan += n; }
        }
        float gunErzak = m.ErzakGun(m.OyuncuGrup);
        if (gunErzak < 6) m.ErzakAl(y.id, Mathf.CeilToInt((6 - gunErzak) * m.GunlukErzak(m.OyuncuGrup)));
        L($"ZIYARET {y.ad} +{alinan} asker");
        Gelistir(140 + rezerv);
    }

    void Gelistir(int birak)
    {
        var l = m.OyuncuGrup.askerler;
        for (int i = 0; i < l.Count; i++)
        {
            var t = Askerler.Bul(l[i].tip);
            if (t.yukselt.Length == 0) continue;
            string h = t.yukselt[z.I(0, t.yukselt.Length)];
            int n = m.Gelistirilebilir(t.id, h);
            int f = Askerler.Bul(h).gelisim;
            while (n > 0 && m.d.oyuncu.altin - n * f < birak) n--;
            if (n <= 0) continue;
            var c = m.AskerGelistir(t.id, h, n);
            if (!c.ok) { hata = hata ?? "gelistirme: " + c.mesaj; continue; }
            L($"{n} {t.ad} -> {Askerler.Bul(h).ad}");
            i = -1;
        }
    }

    float Yakin(Vector2 p) => (p - m.OyuncuGrup.konum).magnitude;

    // ------------------------------------------------------------------ yurume
    /// <summary>Hedefe varana, karsilasana ya da sure dolana kadar yurur.</summary>
    bool Yuru(Func<bool> bitti, double azami = 90)
    {
        double son = m.d.saat + azami;
        while (m.d.saat < son)
        {
            m.Adim(.04f);
            if (hata == null) { var h = DunyaTest.Denetle(m); if (h != null) hata = $"gun {m.d.Gun}: {h}"; }
            Zaman();
            if (m.karsilasma != null) { KarsilasmaCoz(); return false; }
            if (bitti()) return true;
        }
        return false;
    }

    void GitVeGir(int yer)
    {
        m.GitYerlesim(yer);
        if (Yuru(() => m.OyuncuGrup.yerlesim == yer || m.OyuncuGrup.durum == GrupDurum.Bekle) && m.OyuncuGrup.yerlesim == yer) Ziyaret(m.Yer(yer));
        else if (m.OyuncuGrup.yerlesim < 0) sonZiyaret[yer] = m.d.saat;
    }

    // ------------------------------------------------------------------ ana dongu
    public void Oyna(double azamiSn)
    {
        int tur = 0;
        while (sn < azamiSn && tur++ < 4000)
        {
            Zaman();
            if (m.karsilasma != null) { KarsilasmaCoz(); continue; }
            if (m.KrallikVar) { if (!KrallikTuru()) return; continue; }
            Tur();
        }
    }

    void Tur()
    {
        var g = m.OyuncuGrup;
        if (m.KrallikKurulabilir())
        {
            sn += 60;                                                 // krallik kurma ekrani ve toren
            var c = m.KrallikKur("Demir Krallığı", new Sancak(1, 0, "7A1F2B", "E3C071"), SeferMotoru.KARGAYUVA);
            L("KRALLIK " + c.mesaj);
            krallik = sn;
            krallikSaat = m.d.saat;
            return;
        }
        int sag = SeferMotoru.Say(g.askerler);
        float hucum = m.HucumSansi(SeferMotoru.KARGAYUVA);
        // hazir: Kargayuva
        if (sag >= 42 && hucum > .72f && m.d.oyuncu.can > .5f && m.d.oyuncu.altin > m.GunlukMaas(g) * 1.5f)
        {
            if (m.ErzakGun(g) < 3) { GitVeGir(EnYakinYer(0)); return; }
            m.GitYerlesim(SeferMotoru.KARGAYUVA);
            if (!Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle, 120) || m.KapidakiYer != SeferMotoru.KARGAYUVA) return;
            var c = m.KusatmaBaslat(SeferMotoru.KARGAYUVA);
            L($"KUSATMA {c.mesaj} sans {hucum:0.00}");
            if (!c.ok) { hata = hata ?? "kusatma: " + c.mesaj; m.Adim(4); return; }
            if (kusatma < 0) { kusatma = sn; kusatmaAsker = Asker; kusatmaSeviye = m.d.oyuncu.seviye; kusatmaDusman = SeferMotoru.Say(m.Yer(9).garnizon); }
            if (!Yuru(() => m.Yer(9).kusatmaAsama >= 1, 40)) return;
            float once = m.HucumSansi(9);
            m.KusatmaHucum();
            if (m.karsilasma != null) { var k = m.karsilasma; L($"hucum sansi {once:0.00} karsilasma {k.kazanmaSansi:0.00} biz {k.bizSayi}/{k.bizGuc:0} onlar {k.onlarSayi}/{k.onlarGuc:0} moral {g.moral:0} erzak {m.ErzakGun(g):0.0} dusman grup {k.dusmanlar.Count} saglam {SeferMotoru.Say(g.askerler)}"); KarsilasmaCoz(); }
            return;
        }
        // yarali cok: dinlen
        if (g.yerlesim >= 0 && (SeferMotoru.SayYarali(g.askerler) > Asker * .25f || m.d.oyuncu.can < .45f)) { m.Dinlen(g.yerlesim, 12); Zaman(); L("dinlendi"); return; }
        if (SeferMotoru.SayYarali(g.askerler) > Asker * .35f && g.yerlesim < 0) { GitVeGir(EnYakinYer(0)); return; }
        if (IsBul(sag)) return;
        // yeni yerlesim
        int yer = EnYakinYer(38);
        if (yer >= 0) GitVeGir(yer);
        else { if (g.yerlesim >= 0) { m.Dinlen(g.yerlesim, 6); Zaman(); } else { Yuru(() => false, 6); } }
    }

    /// <summary>Para ve deneyim getiren is: gorev hedefi ya da yakindaki zayif cete. Yaptiysa true.</summary>
    bool IsBul(int sag)
    {
        var g = m.OyuncuGrup;
        foreach (var q in m.d.gorevler)
        {
            if (q.durum != GorevDurum.Aktif) continue;
            if (q.tur == GorevTur.ErzakUlastir)
            {
                if (g.yerlesim != q.hedefYer) { GitVeGir(q.hedefYer); return true; }
                m.ErzakAl(q.hedefYer, q.adet);
                if (q.durum == GorevDurum.Aktif) continue;
                return true;
            }
            if (q.tur == GorevTur.KampTemizle)
            {
                if (m.KampSansi(q.hedefKamp) < .7f) continue;
                m.GitKamp(q.hedefKamp);
                Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle, 140);
                return true;
            }
            var h = m.GrupBul(q.hedefGrup);
            if (h == null) continue;
            if (m.SaldiriSansi(h) < .55f) { L($"sans dusuk {h.ad} {SeferMotoru.SayTum(h.askerler)}"); continue; }
            L($"hedefe git {h.ad} {SeferMotoru.SayTum(h.askerler)} uzaklik {Yakin(h.konum):0} durum {h.durum} yol {h.yol?.Count}");
            m.GitGrup(h.id);
            if (Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle, 40)) { m.Adim(.5f); }
            return true;
        }
        // gorunen zayif haydut
        Grup av = null;
        float e = 55;
        foreach (var h in m.d.gruplar)
        {
            if (h.tur != GrupTur.Haydut || !h.gorunur || h.yerlesim >= 0 || Yakin(h.konum) > e) continue;
            if (SeferMotoru.SayTum(h.askerler) < sag * .28f || m.SaldiriSansi(h) < .8f) continue;
            e = Yakin(h.konum);
            av = h;
        }
        if (av != null) { m.GitGrup(av.id); if (Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle, 7)) m.Adim(.2f); else if (m.karsilasma == null) sonBosluk++;
            if (sonBosluk < 3) return true; sonBosluk = 0; }
        return false;
    }

    int EnYakinYer(double ara)
    {
        int s = -1;
        float e = 1e9f;
        foreach (var y in m.d.yerlesimler)
        {
            if (!m.Girilir(y, out _) || y.id == m.OyuncuGrup.yerlesim) continue;
            if (sonZiyaret.TryGetValue(y.id, out var t) && m.d.saat - t < ara) continue;
            float u = Yakin(y.konum) * (y.tur == YerTur.Sehir ? .8f : 1);
            if (u < e) { e = u; s = y.id; }
        }
        return s;
    }

    // ------------------------------------------------------------------ uzun oyun
    void GarnizonDuzenle(Yerlesim y, int hedef)
    {
        var l = m.OyuncuGrup.askerler;
        for (int i = l.Count - 1; i >= 0 && SeferMotoru.SayTum(y.garnizon) < hedef; i--)
            if (Askerler.Bul(l[i].tip).kademe <= 2) m.GarnizonaVer(y.id, l[i].tip, hedef - SeferMotoru.SayTum(y.garnizon));
    }

    /// <summary>Bir sefer karari: savun, topla, kusat ya da bekle.</summary>
    public void Kampanya()
    {
        Zaman();
        var g = m.OyuncuGrup;
        if (m.karsilasma != null) { KarsilasmaCoz(); return; }
        if (g.yerlesim >= 0 && m.Yer(g.yerlesim).kusatan > 0) { m.Adim(1); Zaman(); return; }     // iceride kusatildik: hucumu bekle
        int asker = SeferMotoru.Say(g.askerler);
        // kusatilan kendi kalesi
        foreach (var y in m.d.yerlesimler)
        {
            if (y.devlet != 3 || y.kusatan <= 0 || Yakin(y.konum) > 260) continue;
            var ks = m.GrupBul(y.kusatan);
            if (ks == null || m.SaldiriSansi(ks) < .5f) continue;
            if (g.yerlesim == y.id) { m.Adim(1); Zaman(); return; }
            m.GitYerlesim(y.id);
            Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle || m.OyuncuGrup.yerlesim >= 0, 80);
            return;
        }
        // uyari geldi: kaleye don, ordu gelene ya da tehlike gecene kadar icerde bekle
        if (tehditYer >= 0)
        {
            var y = m.Yer(tehditYer);
            if (y.devlet != 3 || m.d.saat - tehditT > 80 || Yakin(y.konum) > 280) tehditYer = -1;
            else if (y.kusatan < 0 || g.yerlesim == y.id)
            {
                if (g.yerlesim == y.id) { if (m.d.saat - (sonZiyaret.TryGetValue(y.id, out var zt) ? zt : 0) > 20) Ziyaret(y); m.Adim(1); Zaman(); return; }
                m.GitYerlesim(y.id);
                Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle || m.OyuncuGrup.yerlesim >= 0, 80);
                return;
            }
        }
        for (int i = 0; i < 3; i++)                                    // ayni anda iki dusman coksa birini satin al
        {
            int dusman = 0;
            for (int q = 0; q < 3; q++) if (m.Dusman(3, q)) dusman++;
            if (dusman >= 2 && m.Dusman(3, i) && m.BarisBedeli(i) < m.d.oyuncu.altin / 2) m.BarisTeklif(i, m.BarisBedeli(i));
        }
        bool yorgun = asker < Mathf.Min(58, m.AzamiAsker() * .62f) || SeferMotoru.SayYarali(g.askerler) > asker * .3f || m.ErzakGun(g) < 2.5f || m.d.oyuncu.can < .5f
            || m.d.oyuncu.envanter.Count > 14;
        if (yorgun && m.d.oyuncu.altin < 900 && m.d.oyuncu.envanter.Count < 14 && m.ErzakGun(g) > 1 && m.d.oyuncu.can > .4f && SeferMotoru.SayYarali(g.askerler) < asker * .4f
            && IsBul(asker)) return;
        if (yorgun)
        {
            if (g.yerlesim >= 0 && (SeferMotoru.SayYarali(g.askerler) > asker * .2f || m.d.oyuncu.can < .5f)) { m.Dinlen(g.yerlesim, 12); Zaman(); return; }
            int yer = EnYakinYer(30);
            if (yer < 0) { m.Adim(3); Zaman(); return; }
            GitVeGir(yer);
            if (g.yerlesim >= 0 && m.Yer(g.yerlesim).devlet == 3)
            {
                var y = m.Yer(g.yerlesim);
                if (y.tur != YerTur.Koy) GarnizonDuzenle(y, 22);
                for (int k = 0; k < 5; k++) if (m.d.oyuncu.altin > m.YapiFiyat(y.id, (Yapi)k) * 3 && m.YapiFiyat(y.id, (Yapi)k) > 0) m.YapiKur(y.id, (Yapi)k);
            }
            return;
        }
        Yerlesim h = null;
        float e = 0;
        bool savas = false;
        foreach (var y in m.d.yerlesimler)
        {
            if (y.tur == YerTur.Koy || y.devlet == 3 || y.kusatan >= 0 || !m.Dusman(3, y.devlet)) continue;
            savas = true;
            float s = m.HucumSansi(y.id);
            if (s < .7f) continue;
            float w = s / (120 + Yakin(y.konum));
            if (w > e) { e = w; h = y; }
        }
        if (h == null)
        {
            if (!savas) for (int i = 0; i < 3; i++) if (!m.DevletAl(i).yikildi && m.SavasIlan(i).ok) break;
            int yer = EnYakinYer(40);
            if (yer >= 0) GitVeGir(yer); else { m.Adim(4); Zaman(); }
            return;
        }
        m.GitYerlesim(h.id);
        if (!Yuru(() => m.OyuncuGrup.durum == GrupDurum.Bekle, 120) || m.KapidakiYer != h.id || !m.KusatmaBaslat(h.id).ok) return;
        if (!Yuru(() => h.kusatmaAsama >= 1, 40)) return;
        m.KusatmaHucum();
        if (m.karsilasma != null) KarsilasmaCoz();
        if (h.devlet == 3)
        {
            m.YerlesimeGir(h.id);
            if (g.yerlesim == h.id) { GarnizonDuzenle(h, 24); Ziyaret(h); }
            L($"FETIH {h.ad}: {m.KaleSayisi(3)} kale");
        }
    }

    /// <summary>Krallik sonrasi: garnizon, asker, surlar; saldiriyi kalede karsilar. false: bitti.</summary>
    bool KrallikTuru()
    {
        var g = m.OyuncuGrup;
        if (savunma >= 0) return false;
        if (m.d.saat - krallikSaat > 24 * 12) return false;
        var y = m.Yer(SeferMotoru.KARGAYUVA);
        if (y.devlet != SeferMotoru.OYUNCU) { savunma = 0; if (saldiri < 0) { saldiri = sn; saldiriSaat = m.d.saat; } return false; }
        if (g.yerlesim != y.id)
        {
            m.GitYerlesim(y.id);
            Yuru(() => m.OyuncuGrup.yerlesim == y.id || m.OyuncuGrup.durum == GrupDurum.Bekle);
            if (g.yerlesim == y.id) { Ziyaret(y); m.YapiKur(y.id, Yapi.Sur); }
            return true;
        }
        if (m.d.saat - (sonZiyaret.TryGetValue(y.id, out var t) ? t : 0) > 30) { Ziyaret(y); return true; }
        m.Adim(.2f);
        if (hata == null) hata = DunyaTest.Denetle(m);
        Zaman();
        return true;
    }
}

public static class OyuncuTest
{
    /// <summary>Uzun oyun: krallik kurulduktan sonra bot fetihe cikar; haritanin tamami alinabiliyor mu, ne kadar zor?</summary>
    public static int Fetih(int n, int zorluk, int gun, int ilk = 0)
    {
        T.Sifirla();
        int tam = 0, krallik = 0, buyuyen = 0;
        for (int t = 1; t <= n; t++)
        {
            var b = new Bot((t + ilk) * 53, zorluk);
            b.Oyna(75 * 60);
            b.ayrinti = n == 1;
            if (!b.m.KrallikVar) { Console.WriteLine($"{t,2} krallik kurulamadi"); continue; }
            krallik++;
            var s = new StringBuilder();
            int bas = b.m.d.Gun, enCok = 0;
            for (int g = 0; g < gun && b.m.KaleSayisi(3) < 10; g++)
            {
                double son = b.m.d.saat + 24;
                int k = 0;
                while (b.m.d.saat < son && k++ < 300) b.Kampanya();
                enCok = Math.Max(enCok, b.m.KaleSayisi(3));
                if (g % 20 == 19) s.Append($" {b.m.KaleSayisi(3)}({b.sn / 60:0}dk)");
            }
            if (b.m.Bayrak("tamFetih") > 0) tam++;
            if (enCok >= 4) buyuyen++;
            if (n == 1) foreach (var y in b.m.d.yerlesimler) if (y.tur != YerTur.Koy) Console.WriteLine($"   {y.ad,-11} devlet {y.devlet} garnizon {SeferMotoru.SayTum(y.garnizon)} guc {SeferMotoru.Guc(y.garnizon):0} yapi {string.Join("", y.yapi)} savunma {b.m.SavunmaGucu(y.id):0} sans {b.m.HucumSansi(y.id):0.00} biz {b.m.GrupGuc(b.m.OyuncuGrup):0}");
            Console.WriteLine($"{t,2} krallik gun {bas,2}; 20 gunde bir kale{s} | en cok {enCok}, son {b.m.KaleSayisi(3)}, gun {b.m.d.Gun}, sv {b.m.d.oyuncu.seviye}, altin {b.m.d.oyuncu.altin}, savas {b.kazanilan}/{b.savasSayisi}, sure {b.sn / 3600:0.0} saat {(b.m.Bayrak("tamFetih") > 0 ? "TAM FETIH" : "")}");
            T.Ok(b.hata == null, "tutarlilik", b.hata);
        }
        Console.WriteLine($"ozet: krallik {krallik}/{n}, 4+ kaleye ulasan {buyuyen}, haritayi alan {tam}");
        T.Ok(buyuyen >= n / 2, "oyuncu krallik kurduktan sonra buyuyebiliyor");
        return T.Bitir("fetih");
    }

    static string D(double s) => s < 0 ? "  -  " : (s / 60).ToString("0.0").PadLeft(5);

    /// <summary>ilk: tohum kaydirmasi (ayarda kullanilmamis tohumlarla dogrulama icin).</summary>
    public static int Calistir(int n, int zorluk, int ayrintili, int ilk = 0)
    {
        T.Sifirla();
        if (ayrintili > 0) { var b = new Bot(ayrintili, zorluk, true); b.Oyna(75 * 60); Console.WriteLine($"savas {b.savasSayisi} hata {b.hata}"); return 0; }
        Console.WriteLine($"oyuncu: {n} tohum, zorluk {zorluk} (dakikalar: tahmini gercek sure)");
        Console.WriteLine("  # | ilk savas (dusman) | asker 10/15/25 dk | kusatma dk asker-dusman sv | krallik | haber saldiri (gun sonra) savunma | savas kaz/top ziyaret gorev");
        int tamKus = 0, tamKr = 0, okIlk = 0, okOrdu = 0, okKus = 0, okKr = 0, okSal = 0, okSav = 0, olan = 0;
        double topIlk = 0, topKus = 0, topKr = 0;
        for (int t = 1; t <= n; t++)
        {
            var b = new Bot((t + ilk) * 37, zorluk);
            b.Oyna(75 * 60);
            double sg = b.saldiri >= 0 ? (b.saldiriSaat - b.krallikSaat) / 24 : -1;
            Console.WriteLine($"{t,3} | {D(b.ilkSavas)} ({b.ilkSavasDusman,2}) | {b.asker10,2} {b.asker15,2} {b.asker25,2} guc {b.guc10:0}/{b.guc15:0} | {D(b.kusatma)} {b.kusatmaAsker,2}-{b.kusatmaDusman,2} sv{b.kusatmaSeviye} | {D(b.krallik)} | {D(b.saldiriHaberi)} {D(b.saldiri)} ({sg:0.0}) {(b.savunma < 0 ? "-" : b.savunma == 1 ? "tuttu" : "dustu")} {b.savunmaSayi} s{b.savunmaSans:0.00} | {b.kazanilan}/{b.savasSayisi} z{b.ziyaret} g{b.gorevTamam} gun {b.m.d.Gun} altin {b.m.d.oyuncu.altin}");
            T.Ok(b.hata == null, $"tohum {t} tutarlilik", b.hata);
            if (b.ilkSavas >= 0 && b.ilkSavas <= 300) okIlk++;
            if (b.asker15 >= 35) okOrdu++;
            if (b.kusatma >= 18 * 60 && b.kusatma <= 32 * 60) okKus++;
            if (b.krallik >= 22 * 60 && b.krallik <= 46 * 60) okKr++;
            if (b.kusatma >= 20 * 60 && b.kusatma <= 30 * 60) tamKus++;
            if (b.krallik >= 30 * 60 && b.krallik <= 45 * 60) tamKr++;
            if (sg >= 1 && sg <= 4) okSal++;
            if (b.savunma == 1) okSav++;
            if (b.krallik >= 0) { olan++; topKr += b.krallik; topKus += b.kusatma; }
            topIlk += b.ilkSavas;
        }
        Console.WriteLine($"ortalama: ilk savas {D(topIlk / n)}, kusatma {D(topKus / Math.Max(1, olan))}, krallik {D(topKr / Math.Max(1, olan))}; krallik kuran {olan}/{n}, saldiriyi savusturan {okSav}/{n}");
        int cogu = Mathf.CeilToInt(n * .7f);
        void Hedef(int k, string ad)                                  // sure hedefleri normal zorluk icindir; digerlerinde bilgi
        {
            if (zorluk == 1) T.Ok(k >= cogu, ad, k + "/" + n);
            Console.WriteLine($"  {(zorluk != 1 ? "bilgi" : k >= cogu ? "PASS" : "FAIL")} {ad}: {k}/{n}");
        }
        Hedef(okIlk, "ilk savas <= 5 dk");
        Hedef(okOrdu, "15. dakikada 35+ asker");
        Hedef(okKus, "ilk kusatma 18-32 dk (hedef 20-30)");
        Hedef(okKr, "krallik 22-46 dk (hedef 30-45)");
        Console.WriteLine($"  tam hedef araligi: kusatma 20-30 dk {tamKus}/{n}, krallik 30-45 dk {tamKr}/{n}");
        Hedef(okSal, "ilk buyuk saldiri krallikten 1-4 gun sonra");
        Hedef(okSav, "ilk saldiri savusturulabiliyor");
        T.Ok(olan >= cogu, "tohumlarin cogunda krallik kurulur", olan + "/" + n);
        return T.Bitir("oyuncu");
    }
}
