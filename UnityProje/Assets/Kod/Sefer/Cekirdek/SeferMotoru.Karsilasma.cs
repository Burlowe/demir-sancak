using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Karsilasmalar: acilis, guc ve sans hesabi, taraflar, oyuncunun secimi (savas, otomatik, cekil, kac, konus) ve savas sahnesi girdisi.</summary>
public partial class SeferMotoru
{
    /// <summary>Bir savasa asker veren kaynak: grup, garnizon, kamp ya da milis.</summary>
    struct Kaynak { public List<AskerYigin> l; public Grup g; public Yerlesim y; public HaydutKampi k; }

    readonly List<Kaynak> bizK = new List<Kaynak>(), onlarK = new List<Kaynak>();
    readonly List<AskerYigin> milis = new List<AskerYigin>();
    readonly OtoTaraf otoA = new OtoTaraf(), otoB = new OtoTaraf();

    // ------------------------------------------------------------------------------------------ karsilasma acma
    /// <summary>Oyuncu bir gruba ulasti: dusmansa karsilasma, savastaysa katilma, degilse selamlasma.</summary>
    void GrupTemas(Grup h)
    {
        if (h.durum == GrupDurum.Savasta)
        {
            var sv = SavasBul(h.id);
            if (sv == null) return;
            if (KatilinacakTaraf(sv) < 0) { Bildir(OlayTur.Bilgi, "Bu savaş seni ilgilendirmiyor: iki taraf da düşmanın değil.", h.konum); return; }
            KarsilasmaAc(KarsilasmaTur.SavasaKatil, null, sv.yerlesim, -1, sv);
            return;
        }
        KarsilasmaAc(KarsilasmaTur.GrubaSaldirdin, h);
    }

    HaritaSavasi SavasBul(int grup)
    {
        foreach (var s in d.savaslar) if (s.saldiran.Contains(grup) || s.savunan.Contains(grup)) return s;
        return null;
    }

    int TarafDevlet(List<int> l, int yer) { foreach (int id in l) { var g = GrupBul(id); if (g != null) return g.devlet; } return yer >= 0 ? Yer(yer).devlet : -1; }

    /// <summary>Oyuncunun katilacagi taraf: 0 saldiran, 1 savunan, -1 yok (dusmani olmayan taraf, karsisinda dusmani varsa).</summary>
    int KatilinacakTaraf(HaritaSavasi sv)
    {
        int a = TarafDevlet(sv.saldiran, -1), b = TarafDevlet(sv.savunan, sv.yerlesim);
        bool da = Dusman(OYUNCU, a), db = Dusman(OYUNCU, b);
        if (da && !db) return 1;
        if (db && !da) return 0;
        return -1;
    }

    void KarsilasmaAc(KarsilasmaTur tur, Grup h, int yer = -1, int kamp = -1, HaritaSavasi sv = null)
    {
        if (karsilasma != null) return;
        var o = OyuncuGrup;
        var p = kamp >= 0 ? Kamp(kamp).konum : yer >= 0 && tur != KarsilasmaTur.GrubaSaldirdin ? Yer(yer).konum : o.konum;
        var k = new Karsilasma { tur = tur, dusmanGrup = h != null ? h.id : -1, yerlesim = yer, kamp = kamp, savas = sv != null ? sv.id : -1, arazi = dunya.Tur(p) };
        if (sv != null)
        {
            bool saldiran = KatilinacakTaraf(sv) == 0;
            k.dostlar.AddRange(saldiran ? sv.saldiran : sv.savunan);
            k.dusmanlar.AddRange(saldiran ? sv.savunan : sv.saldiran);
        }
        else
        {
            int dv = h != null ? h.devlet : kamp >= 0 ? HAYDUT : tur == KarsilasmaTur.KusatmaHucumu ? Yer(yer).devlet : HAYDUT;
            k.dusmanca = Dusman(OYUNCU, dv) || h == null;
            bool sehirIci = tur == KarsilasmaTur.KusatmaHucumu;
            foreach (var g in d.gruplar)
            {
                if (g.id == 0 || g.silindi || g.durum == GrupDurum.Savasta) continue;
                bool icerde = g.yerlesim >= 0 && g.yerlesim == yer;
                if (g == h) { k.dusmanlar.Add(g.id); continue; }
                if (g.yerlesim >= 0 && !icerde) continue;
                if (g.devlet == dv && (SavasciGrup(g) || h == g))
                {
                    // ayni kusatmadakiler ve yakindaki yoldaslari
                    bool ayniKusatma = h != null && h.durum == GrupDurum.Kusat && g.durum == GrupDurum.Kusat && g.hedefId == h.hedefId;
                    if (ayniKusatma || (sehirIci ? icerde : !icerde && Uz2(g.konum, h != null ? h.konum : p) < 14 * 14)) k.dusmanlar.Add(g.id);
                    continue;
                }
                if (!k.dusmanca || Dusman(OYUNCU, g.devlet) || !Dusman(g.devlet, dv)) continue;
                bool eskort = g.gorev >= 0 && g.tur == GrupTur.Kervan;
                if (g.tur != GrupTur.Lord && !eskort) continue;
                if (!eskort && g.devlet < 3 && d.devletler[g.devlet].oyuncuIliski < -20) continue;
                if (icerde || Uz2(g.konum, o.konum) < 17 * 17) k.dostlar.Add(g.id);
            }
        }
        YolSil(o);
        if (o.durum == GrupDurum.Kovala || o.durum == GrupDurum.Git) { o.durum = GrupDurum.Bekle; o.hedefTur = HedefTur.Yok; }
        KarsilasmaDoldur(k);
        karsilasma = k;
        d.acikKarsilasma = k;
        Bildir(k.dusmanca ? OlayTur.Savas : OlayTur.Bilgi, k.baslik, p, k.dusmanca ? "boru_hucum" : null, yer, true);
        if (k.dusmanca) Ipucu("ilkSavas", "Savaşı kendin yönetebilir, komutanlarına bırakabilir ya da geri çekilebilirsin. Güç çubuğu şansını gösterir.");
    }

    /// <summary>Guc, sayi, sans ve metinleri hesaplar.</summary>
    void KarsilasmaDoldur(Karsilasma k)
    {
        var o = OyuncuGrup;
        TaraflariKur(k);
        k.bizSayi = SaySaglam(otoA.askerler) + 1;
        k.onlarSayi = SaySaglam(otoB.askerler);
        k.bizGuc = Guc(otoA.askerler) * otoA.carpan * otoA.zirh + OyuncuGuc();
        k.onlarGuc = Guc(otoB.askerler) * otoB.carpan * otoB.zirh + otoB.kahraman;
        k.kazanmaSansi = OtoSavas.Tahmin(otoA, otoB, k.arazi);
        var h = GrupBul(k.dusmanGrup);
        string kim = h != null ? h.ad : "";
        k.konusOlur = false;
        k.harac = 0;
        k.savasOlur = k.bizSayi > 1 || d.oyuncu.can > .3f;
        k.otomatikOlur = true;                                                      // her durumda en az bir cikis yolu kalsin
        switch (k.tur)
        {
            case KarsilasmaTur.GrupSaldirdi:
                k.baslik = kim + " saldırıyor!";
                k.kacOlur = true;
                k.kacmaSansi = KacmaSansi(h, k);
                if (h != null && h.devlet == HAYDUT && !h.ozel)
                {
                    k.harac = Mathf.RoundToInt((30 + k.onlarSayi * 7 + d.oyuncu.altin * .06f) / 10) * 10;
                    k.konusOlur = true;
                    k.metin = $"\"Kesenizi bırakın, canınız sizde kalsın!\" Geçiş için {k.harac} altın istiyorlar.";
                }
                else k.metin = h != null && h.devlet == HAYDUT ? "Çalıların ardından silah sesleri yükseliyor: pusu!"
                    : $"{Dil.In(DevletAd(h != null ? h.devlet : HAYDUT))} sancağı üstünüze geliyor.";
                break;
            case KarsilasmaTur.GrubaSaldirdin:
                if (k.dusmanca)
                {
                    k.baslik = k.yerlesim >= 0 ? $"{Dil.Den(Yer(k.yerlesim).ad)} huruç" : $"{Dil.Bas(kim)} önünüzde";
                    k.metin = k.yerlesim >= 0 ? "Kapılar açıldı; garnizonla birlikte kuşatmacıların üstüne yürüyorsunuz." : h.tur == GrupTur.Kervan
                        ? "Kervancılar arabaları çember yapıp silaha sarıldı."
                        : h.durum == GrupDurum.Kusat && Yer(h.hedefId) is Yerlesim ky && ky.devlet == OYUNCU
                        ? $"{Dil.I(ky.ad)} kuşatıyorlar. Geri çekilip yakında beklersen, hücum başladığında savunmaya surlardan komuta edersin."
                        : "Askerlerin emrini bekliyor.";
                    if (k.yerlesim >= 0)                                              // kusatma altindaki kaleden savasmadan cikmanin yolu
                    {
                        k.kacOlur = true;
                        k.kacmaSansi = Mathf.Clamp(KacmaSansi(h, k) + (Gece ? .15f : 0), .1f, .9f);
                        k.metin += " Gizlice sızıp çıkmayı da deneyebilirsin.";
                    }
                }
                else
                {
                    k.baslik = kim;
                    k.konusOlur = true;
                    k.metin = h.tur == GrupTur.Lord ? $"{h.ad} seni selamlıyor. {Dil.In(DevletAd(h.devlet))} askerleri mızraklarını indirmiyor."
                        : "Yolcular silahlarına uzanmadan seni süzüyor.";
                }
                break;
            case KarsilasmaTur.KampaSaldirdin:
                k.baslik = Kamp(k.kamp).ad;
                k.metin = "Çadırların arasında ateşler yanıyor. Nöbetçiler sizi henüz fark etmedi.";
                break;
            case KarsilasmaTur.KusatmaHucumu:
                k.baslik = $"{Dil.E(Yer(k.yerlesim).ad)} hücum";
                k.metin = Yer(k.yerlesim).kusatmaAsama > 1 ? "Mancınıklar suru dövdü, merdivenler hazır. Emir sende." : "Koçbaşı ve merdivenler hazır. Emir sende.";
                break;
            case KarsilasmaTur.KaleSavunmasi:
                k.baslik = $"{Dil.E(Yer(k.yerlesim).ad)} hücum ediyorlar!";
                k.metin = o.yerlesim == k.yerlesim ? "Düşman merdivenleri sura dayadı. Adamların mazgallarda seni bekliyor."
                    : "Kale hücum altında; arka kapıdan girip savunmaya katılabilirsin.";
                k.cekilOlur = o.yerlesim != k.yerlesim || Yer(k.yerlesim).devlet != OYUNCU;
                break;
            case KarsilasmaTur.KoySavunmasi:
                k.baslik = $"{Dil.De(Yer(k.yerlesim).ad)} yağma!";
                k.metin = "Köylüler yabalarına sarıldı. Yanlarında durursan dayanırlar.";
                break;
            case KarsilasmaTur.SavasaKatil:
                k.baslik = "Süren savaşa katıl";
                k.metin = k.dostlar.Count > 0 && GrupBul(k.dostlar[0]) is Grup dost ? $"{dost.ad} yardımını bekliyor." : "Savunanlar yardımını bekliyor.";
                break;
        }
        if (k.dostlar.Count > 0 && k.tur != KarsilasmaTur.SavasaKatil)
        {
            var adlar = new List<string>();
            foreach (int id in k.dostlar) if (GrupBul(id) is Grup g) adlar.Add(g.ad);
            if (adlar.Count > 0) k.metin += $" Yanında: {Dil.Ve(adlar)}.";
        }
    }

    static int SaySaglam(List<AskerYigin> l) => Say(l);

    /// <summary>Haritadaki bir gruba simdi saldirsak kazanma sansi (0-1; ipucu icin, pahali degil ama her kare cagirma).</summary>
    public float SaldiriSansi(Grup h)
    {
        if (h == null || h.silindi || karsilasma != null) return 0;
        var k = new Karsilasma { tur = KarsilasmaTur.GrubaSaldirdin, dusmanGrup = h.id, arazi = dunya.Tur(h.konum) };
        k.dusmanlar.Add(h.id);
        TaraflariKur(k);
        return OtoSavas.Tahmin(otoA, otoB, k.arazi, 16);
    }

    /// <summary>Kaleye (ya da sehre) hucum etsek kazanma sansi.</summary>
    public float HucumSansi(int yer)
    {
        var y = Yer(yer);
        if (y == null || karsilasma != null) return 0;
        var k = new Karsilasma { tur = KarsilasmaTur.KusatmaHucumu, yerlesim = yer, arazi = dunya.Tur(y.konum) };
        foreach (var g in d.gruplar) if (g.id != 0 && !g.silindi && g.yerlesim == yer && g.devlet == y.devlet && SavasciGrup(g)) k.dusmanlar.Add(g.id);
        TaraflariKur(k);
        return OtoSavas.Tahmin(otoA, otoB, k.arazi, 16);
    }

    /// <summary>Kampa baskin yapsak kazanma sansi.</summary>
    public float KampSansi(int kamp)
    {
        if (Kamp(kamp) == null || karsilasma != null) return 0;
        var k = new Karsilasma { tur = KarsilasmaTur.KampaSaldirdin, kamp = kamp, arazi = dunya.Tur(Kamp(kamp).konum) };
        TaraflariKur(k);
        return OtoSavas.Tahmin(otoA, otoB, k.arazi, 16);
    }

    float KacmaSansi(Grup h, Karsilasma k)
    {
        if (h == null) return .5f;
        float oran = HizTaban(OyuncuGrup) / Mathf.Max(1, HizTaban(h));
        return Mathf.Clamp(.45f + (oran - 1) * 1.7f + .035f * Yt(Yetenek.Binicilik) - Mathf.Max(0, SayTum(OyuncuGrup.askerler) - 30) * .003f + (Gece ? .08f : 0),
            .05f, .95f);
    }

    // ------------------------------------------------------------------------------------------ taraflar
    void KaynakEkle(List<Kaynak> l, Grup g) { if (g != null && !g.silindi) l.Add(new Kaynak { l = g.askerler, g = g }); }

    /// <summary>Karsilasmanin iki yanindaki butun asker listelerini toplar (sira sabittir: once oyuncu, sonra gruplar, sonra garnizon).</summary>
    void KaynakTopla(Karsilasma k)
    {
        bizK.Clear();
        onlarK.Clear();
        KaynakEkle(bizK, OyuncuGrup);
        foreach (int id in k.dostlar) KaynakEkle(bizK, GrupBul(id));
        foreach (int id in k.dusmanlar) KaynakEkle(onlarK, GrupBul(id));
        var y = Yer(k.yerlesim);
        switch (k.tur)
        {
            case KarsilasmaTur.KampaSaldirdin: onlarK.Add(new Kaynak { l = Kamp(k.kamp).garnizon, k = Kamp(k.kamp) }); break;
            case KarsilasmaTur.KusatmaHucumu: onlarK.Add(new Kaynak { l = y.garnizon, y = y }); break;
            case KarsilasmaTur.KaleSavunmasi: bizK.Add(new Kaynak { l = y.garnizon, y = y }); break;
            case KarsilasmaTur.GrubaSaldirdin: if (y != null) bizK.Add(new Kaynak { l = y.garnizon, y = y }); break;
            case KarsilasmaTur.KoySavunmasi:
                milis.Clear();
                Ekle(milis, Askerler.Acemi(y.kultur), MilisSayisi(y));
                bizK.Add(new Kaynak { l = milis });
                break;
            case KarsilasmaTur.SavasaKatil:
                if (y != null) (OyuncuSaldiran(k) ? onlarK : bizK).Add(new Kaynak { l = y.garnizon, y = y });
                break;
        }
    }

    bool OyuncuSaldiran(Karsilasma k)
    {
        if (k.tur == KarsilasmaTur.SavasaKatil)
        {
            foreach (var s in d.savaslar) if (s.id == k.savas) return KatilinacakTaraf(s) == 0;
            return true;
        }
        return k.tur == KarsilasmaTur.GrubaSaldirdin || k.tur == KarsilasmaTur.KampaSaldirdin || k.tur == KarsilasmaTur.KusatmaHucumu;
    }

    Lord KomutanBul(Karsilasma k)
    {
        Lord en = null;
        foreach (int id in k.dusmanlar)
        {
            var g = GrupBul(id);
            var l = g != null && g.lord >= 0 ? LordBul(g.lord) : null;
            if (l != null && (en == null || l.seviye > en.seviye)) en = l;
        }
        if (en == null && k.tur == KarsilasmaTur.KusatmaHucumu && k.yerlesim == KARGAYUVA && Yer(KARGAYUVA).devlet == HAYDUT)
            foreach (var l in d.lordlar) if (l.devlet == HAYDUT && l.hukumdar) return l;
        return en;
    }

    float OyuncuCarpan() => 1 + .008f * d.oyuncu.seviye + .02f * Yt(Yetenek.Liderlik) + Mathf.Min(.08f, d.oyuncu.itibar * .001f);
    static float LordCarpan(Lord l) => l == null ? 1 : 1 + .01f * l.seviye;
    float OyuncuYaraliOran() => Mathf.Clamp((.42f + .022f * Yt(Yetenek.Dayaniklilik)) * new[] { 1.15f, 1, .92f }[Zorluk], .2f, .7f);

    /// <summary>otoA (biz) ve otoB (onlar) girdilerini kurar; KaynakTopla da calisir.</summary>
    void TaraflariKur(Karsilasma k)
    {
        KaynakTopla(k);
        otoA.Sifirla();
        otoB.Sifirla();
        foreach (var s in bizK) otoA.EkleYigin(s.l);
        foreach (var s in onlarK) otoB.EkleYigin(s.l);
        otoA.moral = OyuncuGrup.moral;
        otoA.carpan = OyuncuCarpan();
        otoA.kahraman = OyuncuGuc() * 1.15f;
        otoA.yaraliOran = OyuncuYaraliOran();
        var l = KomutanBul(k);
        var h = GrupBul(k.dusmanGrup);
        otoB.moral = h != null ? h.moral : 60;
        otoB.carpan = LordCarpan(l) * ZorlukYz[Zorluk];
        otoB.kahraman = l != null ? 1.5f + .22f * l.seviye : 0;
        var y = Yer(k.yerlesim);
        if (y != null && k.tur != KarsilasmaTur.GrubaSaldirdin && k.tur != KarsilasmaTur.KoySavunmasi)
        {
            var sv = OyuncuSaldiran(k) ? otoB : otoA;
            sv.zirh = SurK(y) * (y.kusatmaAsama > 1 ? .88f : 1);
            sv.surda = true;
            sv.moral = Mathf.Min(90, sv.moral + 8);
        }
        if (k.tur == KarsilasmaTur.KampaSaldirdin) otoB.zirh = 1.06f;
    }

    // ------------------------------------------------------------------------------------------ secim
    /// <summary>Savas secilirse savas sahnesi girdisini dondurur (ve bekleyenSavas'a yazar); digerlerinde null, sonuc ozeti sonOzet'e yazilir.</summary>
    public SavasGirdi KarsilasmaSec(KarsilasmaSecim s)
    {
        var k = karsilasma;
        if (k == null) return null;
        switch (s)
        {
            case KarsilasmaSecim.Savas:
                if (!k.savasOlur) return null;
                TarafsizaSaldiri(k);
                bekleyenSavas = GirdiYap(k);
                karsilasma = null;                                                  // d.acikKarsilasma savas bitene kadar durur
                return bekleyenSavas;
            case KarsilasmaSecim.Otomatik:
                if (!k.otomatikOlur) return null;
                TarafsizaSaldiri(k);
                karsilasma = null;
                sonOzet = SonucIsle(k, OtoSonuc(k));
                break;
            case KarsilasmaSecim.GeriCekil:
                if (!k.cekilOlur) return null;
                GeriCekil(k);
                break;
            case KarsilasmaSecim.Kac:
                if (!k.kacOlur) return null;
                Kac(k);
                break;
            case KarsilasmaSecim.Konus:
                if (k.konusOlur) Konus(k);
                break;
        }
        d.rastgele = zar.s;
        return null;
    }

    void KarsilasmaKapat()
    {
        karsilasma = null;
        d.acikKarsilasma = null;
    }

    /// <summary>Tarafsiz bir gruba saldirmak savas sebebidir.</summary>
    void TarafsizaSaldiri(Karsilasma k)
    {
        if (k.dusmanca) return;
        var h = GrupBul(k.dusmanGrup);
        k.dusmanca = true;
        if (h == null) return;
        ItibarVer(h.tur == GrupTur.Lord ? -4 : -9);
        IliskiDegistir(h.devlet, h.tur == GrupTur.Lord ? -30 : -22);
        if (h.tur == GrupTur.Lord || (h.devlet < 3 && d.devletler[h.devlet].oyuncuIliski < -40)) SavasBaslat(OYUNCU, h.devlet, h.tur == GrupTur.Lord
            ? $"{Dil.E(h.ad)} saldırman" : "yolcularına saldırman");
    }

    SavasSonuc OtoSonuc(Karsilasma k)
    {
        TaraflariKur(k);
        bool kazandi = OtoSavas.Coz(otoA, otoB, k.arazi, zar);
        var s = new SavasSonuc { kazandi = kazandi, otomatik = true, sure = 60 };
        foreach (var p in otoA.kayip) s.kayip[0][p.Key] = p.Value;
        foreach (var p in otoB.kayip) s.kayip[1][p.Key] = p.Value;
        float zarar = otoA.kayipOrani * zar.A(.2f, .9f);
        s.oyuncuDustu = !kazandi && zar.O(.6f);
        s.oyuncuCan = Mathf.Clamp(d.oyuncu.can - zarar, .12f, 1);
        s.oyuncuDevirdigi = zar.I(0, 2 + d.oyuncu.seviye / 3);
        s.dusmanKomutanDustu = kazandi;
        return s;
    }

    void GeriCekil(Karsilasma k)
    {
        var g = OyuncuGrup;
        KarsilasmaKapat();
        if (k.tur == KarsilasmaTur.KaleSavunmasi)
        {
            var y = Yer(k.yerlesim);
            if (g.yerlesim == y.id) { g.yerlesim = -1; g.durum = GrupDurum.Bekle; }
            g.konum = UzakNokta(y.konum, g.konum, 24);
            d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + 5);
            Bildir(OlayTur.Kotu, $"{Dil.I(y.ad)} kaderine bıraktın.", y.konum);
            KaleHucumKur(y);
            return;
        }
        if (k.tur == KarsilasmaTur.KoySavunmasi || k.tur == KarsilasmaTur.SavasaKatil || k.tur != KarsilasmaTur.GrupSaldirdi)
        {
            if (k.tur == KarsilasmaTur.KoySavunmasi) { g.yerlesim = -1; g.durum = GrupDurum.Bekle; d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + YAGMA_SURE + 1); }
            else if (g.durum == GrupDurum.Bekle && g.yerlesim < 0 && k.tur == KarsilasmaTur.GrubaSaldirdin
                && k.dusmanca) { g.konum = UzakNokta(GrupBul(k.dusmanGrup)?.konum ?? g.konum, g.konum, 7); d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + 1.5); }
            return;
        }
        // saldiri altinda duzenli cekilme: artci kaybi
        float oran = Mathf.Clamp(.07f + .10f * Mathf.Clamp(k.onlarGuc / Mathf.Max(1, k.bizGuc) - .8f, 0, 1.6f), .05f, .22f);
        int n = Mathf.Max(1, Mathf.RoundToInt(Say(g.askerler) * oran)), giden = 0, yarali = 0;
        for (int i = 0; i < n && Say(g.askerler) > 0; i++)
        {
            var a = g.askerler[zar.I(0, g.askerler.Count)];
            if (a.saglam <= 0) continue;
            if (zar.O(.35f)) { a.saglam--; a.yarali++; yarali++; }
            else giden += Cikar(g.askerler, a, 1);
        }
        d.oyuncu.toplamKayip += giden;
        MoralEtki(-3);
        g.moral = Mathf.Max(10, g.moral - 6);
        Siyril(k);
        Bildir(OlayTur.Kotu, $"Geri çekildiniz. Artçılardan {giden} kayıp, {yarali} yaralı.", g.konum, "yenilgi");
    }

    void Kac(Karsilasma k)
    {
        var g = OyuncuGrup;
        if (zar.O(k.kacmaSansi))
        {
            KarsilasmaKapat();
            Siyril(k);
            Bildir(OlayTur.Iyi, "İzinizi kaybettirdiniz.", g.konum);
            return;
        }
        k.kacOlur = false;
        k.cekilOlur = false;
        k.konusOlur = false;
        g.moral = Mathf.Max(10, g.moral - 8);
        k.kazanmaSansi = Mathf.Max(.02f, k.kazanmaSansi - .05f);
        k.metin = "Yetiştiler! Atları terli, kılıçları çekili. Artık savaşmaktan başka yol yok.";
        Bildir(OlayTur.Kotu, "Kaçamadınız!", g.konum, "boru_hucum");
    }

    /// <summary>Oyuncuyu dusmandan uzaklastirir; kusatma varsa bozulur.</summary>
    void Siyril(Karsilasma k)
    {
        var g = OyuncuGrup;
        if (g.durum == GrupDurum.Kusat) KusatmaBirak();
        var h = GrupBul(k.dusmanGrup);
        if (h != null)
        {
            g.konum = UzakNokta(h.konum, g.konum, 20);
            DurumKur(h, GrupDurum.Devriye);
            YolSil(h);
            h.sonKarar = d.saat + 2.5;
        }
        g.yerlesim = -1;
        g.durum = GrupDurum.Bekle;
        d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + 4);
    }

    Vector2 UzakNokta(Vector2 kimden, Vector2 p, float uzaklik)
    {
        var yon = (p - kimden).normalized;
        if (yon == Vector2.zero) yon = new Vector2(0, -1);
        for (int i = 0; i < 8; i++)
        {
            float a = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * .5f, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var q = kimden + new Vector2(yon.x * c - yon.y * s, yon.x * s + yon.y * c) * uzaklik;
            if (dunya.Gecilir(q)) return q;
        }
        return dunya.YakinGecilir(p);
    }

    void Konus(Karsilasma k)
    {
        var h = GrupBul(k.dusmanGrup);
        if (h == null) { KarsilasmaKapat(); return; }
        if (k.dusmanca)
        {
            if (d.oyuncu.altin < k.harac) { k.metin = "\"Bu kadar mı? Dalga mı geçiyorsun?\" Altının yetmiyor."; k.konusOlur = false; return; }
            d.oyuncu.altin -= k.harac;
            h.altin += k.harac;
            ItibarVer(-1);
            KarsilasmaKapat();
            Siyril(k);
            d.dokunulmaz = d.saat + 10;
            Bildir(OlayTur.Ekonomi, $"{k.harac} altın haraç ödedin. Haydutlar yolu açtı.", h.konum, "para");
            return;
        }
        KarsilasmaKapat();
        string soz;
        if (h.tur == GrupTur.Lord)
        {
            var l = LordBul(h.lord);
            var v = d.devletler[h.devlet];
            string dusman = null;
            foreach (int o in v.savasta) if (o < 3) dusman = d.devletler[o].ad;
            soz = v.oyuncuIliski < -25 ? "\"Yolundan çekil. Seninle konuşacak bir şeyim yok.\"" : dusman != null
                ? $"\"{dusman} ile savaştayız. Kılıcın keskinse bizden yana dur.\"" : l.kisilik == Kisilik.Tuccar
                ? "\"Yollar sakin, pazarlar dolu. Barış iyi kazandırır.\"" : "\"Yolun açık olsun. Haydutlardan sakın.\"";
            if (Bayrak("konus" + h.lord) < d.saat) { BayrakYaz("konus" + h.lord, (float)d.saat + 72); IliskiDegistir(h.devlet, 1); }
        }
        else soz = PazarSozu(h);
        Bildir(OlayTur.Bilgi, $"{h.ad}: {soz}", h.konum);
    }

    /// <summary>Kervan ve koyluler gercek bir ticaret ipucu verir.</summary>
    string PazarSozu(Grup h)
    {
        Yerlesim al = null, sat = null;
        string mal = null;
        float e = 0;
        foreach (var y in d.yerlesimler)
        {
            if (y.devlet == HAYDUT || Uz(y.konum, h.konum) > 260) continue;
            foreach (var (m, _, f, _) in Esyalar.Mallar)
            {
                if (y.uretim != m) continue;
                foreach (var q in d.yerlesimler)
                {
                    if (q.tur == YerTur.Koy || q.devlet == HAYDUT) continue;
                    float kar = (MalK(q, m) - MalK(y, m)) * f;
                    if (kar > e) { e = kar; al = y; sat = q; mal = m; }
                }
            }
        }
        if (mal == null) return "\"Yollar tekin değil; arkamızı kollayarak yürüyoruz.\"";
        return $"\"{Esyalar.Bul("mal:" + mal).ad} {Dil.De(al.ad)} ucuz, {Dil.De(sat.ad)} ise kapış kapış gidiyor.\"";
    }

    // ------------------------------------------------------------------------------------------ savas sahnesi girdisi
    SavasGirdi GirdiYap(Karsilasma k)
    {
        TaraflariKur(k);
        var o = OyuncuGrup;
        var y = Yer(k.yerlesim);
        var p = k.kamp >= 0 ? Kamp(k.kamp).konum : y != null ? y.konum : o.konum;
        bool kale = y != null && y.tur != YerTur.Koy && k.tur != KarsilasmaTur.GrubaSaldirdin;
        int dv = k.dusmanlar.Count > 0 && GrupBul(k.dusmanlar[0]) is Grup h ? h.devlet : y != null && k.tur == KarsilasmaTur.KusatmaHucumu ? y.devlet : y != null
            && k.tur == KarsilasmaTur.SavasaKatil ? y.devlet : HAYDUT;
        var g = new SavasGirdi { gunSaati = d.GunSaati, oyuncu = d.oyuncu, baslik = k.baslik, yerAd = YakinAd(p) };
        bool saldiran = OyuncuSaldiran(k);
        g.tur = kale ? (saldiran ? SavasTur.KaleSaldiri : SavasTur.KaleSavunma) : k.tur == KarsilasmaTur.KampaSaldirdin ? SavasTur.KampBaskini
            : k.tur == KarsilasmaTur.KoySavunmasi ? SavasTur.KoySavunma : SavasTur.Meydan;
        g.sahne = kale ? (y.kultur == 1 ? "KaleBozkir" : y.kultur == 2 ? "KaleKuzey" : "Kale") : g.tur == SavasTur.KampBaskini ? "Kamp"
            : g.tur == SavasTur.KoySavunma ? "Koy" : SahneSec(p);
        bool karli = DunyaUret.Kuzey(p.x, p.y) > .5f;
        g.hava = d.hava == 2 && karli ? 4 : d.hava == 4 && !karli ? 2 : d.hava;
        if (kale)
        {
            for (int i = 0; i < 5; i++) g.yapi[i] = y.yapi[i];
            g.kusatmaHazirlik = y.kusatmaAsama > 1 ? 1 : 0;
        }
        var biz = g.taraf[0];
        var v = d.devletler[OYUNCU];
        biz.devlet = OYUNCU;
        biz.ad = DevletAd(OYUNCU);
        biz.sancak = (KrallikVar ? v.sancak : d.oyuncu.sancak).Kopya();
        biz.kultur = d.oyuncu.kultur;
        biz.saldiran = saldiran;
        biz.moral = o.moral;
        foreach (var a in otoA.askerler) biz.askerler.Add(new AskerYigin(a.tip, a.saglam));
        var on = g.taraf[1];
        on.devlet = dv;
        on.ad = DevletAd(dv);
        on.sancak = d.devletler[dv].sancak.Kopya();
        on.kultur = d.devletler[dv].kultur;
        on.saldiran = !saldiran;
        on.moral = otoB.moral;
        on.komutan = KomutanBul(k);
        foreach (var a in otoB.askerler) on.askerler.Add(new AskerYigin(a.tip, a.saglam));
        return g;
    }

    string YakinAd(Vector2 p)
    {
        Yerlesim s = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler) { float m = Uz2(y.konum, p); if (m < e) { e = m; s = y; } }
        return s == null ? "" : e < 100 ? s.ad : s.ad + " yakını";
    }

    /// <summary>Meydan savasinin sahnesi: o noktadaki arazi.</summary>
    public string SahneSec(Vector2 p)
    {
        var a = dunya.Tur(p);
        bool dag = a == Arazi.Tepe, yol = dunya.YolMu(p) || dunya.YolMu(p + new Vector2(5, 0)) || dunya.YolMu(p - new Vector2(5, 0))
            || dunya.YolMu(p + new Vector2(0, 5)) || dunya.YolMu(p - new Vector2(0, 5));
        for (int i = 0; i < 8 && !dag; i++)
        {
            float r = i * .7854f;
            dag = dunya.Tur(p + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * (yol ? 24 : 11)) == Arazi.Dag;
        }
        if (dag) return yol ? "Gecit" : "Dag";
        switch (a)
        {
            case Arazi.Orman: return "Orman";
            case Arazi.KarOrman: case Arazi.Kar: return "Kar";
            case Arazi.Bozkir: return "Bozkir";
            default: return DunyaUret.Kuzey(p.x, p.y) > .5f ? "Kar" : DunyaUret.Bozkirlik(p.x, p.y) > .5f ? "Bozkir" : "Ova";
        }
    }
}
