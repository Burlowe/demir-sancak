using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Gorevler: teklif uretimi, kabul, ilerleme, odul ve basarisizlik.</summary>
public partial class SeferMotoru
{
    public const int AZAMI_GOREV = 5;

    GorevT GorevBul(int id) { foreach (var q in d.gorevler) if (q.id == id) return q; return null; }
    GorevT AktifGorev(int id) { var q = id >= 0 ? GorevBul(id) : null; return q != null && q.durum == GorevDurum.Aktif ? q : null; }

    /// <summary>Grup, suren bir gorevin hedefi mi?</summary>
    public bool GorevHedefiMi(Grup g)
    {
        foreach (var q in d.gorevler) if (q.durum == GorevDurum.Aktif && q.hedefGrup == g.id) return true;
        return false;
    }

    // ------------------------------------------------------------------------------------------ teklifler
    void TeklifTazele(Yerlesim y)
    {
        y.teklifT = d.saat + zar.A(48, 80);
        y.teklifler.Clear();
        if (y.devlet == HAYDUT || y.kusatan >= 0) return;
        int n = y.tur == YerTur.Koy ? 1 + zar.I(0, 2) : y.tur == YerTur.Sehir ? 2 + zar.I(0, 2) : 1 + zar.I(0, 2);
        if (y.tur != YerTur.Koy) TeklifEkle(y, GorevTur.KaleSavunma);                  // kusatma varsa her zaman ilk sirada
        for (int i = 0; i < 12 && y.teklifler.Count < n; i++)
        {
            float r = zar.F();
            GorevTur t;
            if (y.tur == YerTur.Koy) t = r < .34f ? GorevTur.HaydutAvi : r < .62f ? GorevTur.KoyKoruma : r < .82f ? GorevTur.ErzakUlastir : GorevTur.KampTemizle;
            else if (y.tur == YerTur.Sehir) t = r < .30f ? GorevTur.KervanEskort : r < .50f ? GorevTur.KomutanYen : r < .68f ? GorevTur.ErzakUlastir : r < .86f
                ? GorevTur.KampTemizle : GorevTur.HaydutAvi;
            else t = r < .34f ? GorevTur.KomutanYen : r < .62f ? GorevTur.KampTemizle : r < .86f ? GorevTur.HaydutAvi : GorevTur.KervanEskort;
            TeklifEkle(y, t);
        }
    }

    /// <summary>Teklif uretir; o anda anlamli degilse ya da ayni turden varsa false.</summary>
    bool TeklifEkle(Yerlesim y, GorevTur tur)
    {
        foreach (var t in y.teklifler) if (t.tur == tur) return false;
        var q = new GorevT { id = d.sonrakiId++, tur = tur, durum = GorevDurum.Teklif, veren = y.id };
        float gun = (float)d.saat / 24;
        int bizim = Mathf.Max(7, SayTum(OyuncuGrup.askerler));
        int cete = Mathf.RoundToInt(Mathf.Clamp(bizim * zar.A(.42f, .62f) + Mathf.Min(gun * .1f, bizim * .15f), 4, 30));
        switch (tur)
        {
            case GorevTur.HaydutAvi:
                q.adet = cete;
                q.baslik = "Haydut avı: " + y.ad;
                q.aciklama = $"{Dil.In(y.ad)} çevresinde {q.adet} kişilik bir çete dolaşıyor; değirmene gidenleri soyuyorlar. Bul ve dağıt.";
                Odul(q, 95 + cete * 13, 30 + cete * 4, 2, 24 * 7);
                break;
            case GorevTur.KoyKoruma:
                if (y.tur != YerTur.Koy) return false;
                q.adet = cete;
                q.hedefYer = y.id;
                q.baslik = $"{Dil.I(y.ad)} koru";
                q.aciklama = $"Çoban çocuk {q.adet} kadar haydudun köye yürüdüğünü görmüş. Bir güne kalmaz burada olurlar. Köyde bekle ya da yolda karşıla.";
                Odul(q, 120 + cete * 14, 40 + cete * 4, 3, 24 * 4);
                break;
            case GorevTur.KervanEskort:
            {
                var h = GorevYeri(y, 110, 430, false);
                if (h == null) return false;
                float yol = YolUzunlugu(YolAl(y.konum, h.konum));
                q.hedefYer = h.id;
                q.baslik = $"{Dil.E(h.ad)} kervan";
                q.aciklama = $"Tüccarlar {Dil.E(h.ad)} mal götürecek ama yol tekin değil. Kervandan ayrılma; uzaklaşırsan seni beklerler.";
                Odul(q, 150 + Mathf.RoundToInt(yol * .55f), 60 + yol * .12f, 3, Mathf.Max(24 * 6, yol / 4.6f * 2.4f));
                break;
            }
            case GorevTur.KampTemizle:
            {
                HaydutKampi k = null;
                float e = 340;
                foreach (var c in d.kamplar) if (c.aktif && Uz(c.konum, y.konum) < e) { e = Uz(c.konum, y.konum); k = c; }
                if (k == null) return false;
                q.hedefKamp = k.id;
                q.adet = SayTum(k.garnizon);
                q.baslik = Dil.I(k.ad) + " dağıt";
                q.aciklama = $"Yolları kesen çetelerin yuvası {k.ad}. Baskın yap, çadırlarını yak.";
                Odul(q, 260 + q.adet * 13, 90 + q.adet * 4, 4, Mathf.Max(24 * 9, YolSuresi(y.konum, k.konum) * 3));
                break;
            }
            case GorevTur.KomutanYen:
            {
                // savastaki devlet bazen dusman lordun basina odul koyar; yoksa namli bir haydut beyi
                if (y.devlet < 3 && zar.O(.4f))
                    foreach (int o in d.devletler[y.devlet].savasta)
                    {
                        if (o >= 3) continue;
                        foreach (var g in d.gruplar)
                        {
                            if (g.silindi || g.tur != GrupTur.Lord || g.devlet != o || g.gorev >= 0 || g.ozel || GrupGuc(g) > GrupGuc(OyuncuGrup) * 1.5f
                                || Uz(g.konum, y.konum) > 420) continue;
                            q.hedefGrup = g.id;
                            q.adet = SayTum(g.askerler);
                            q.baslik = Dil.I(g.ad) + " yen";
                            q.aciklama = $"{Dil.In(d.devletler[y.devlet].ad)} düşmanı {g.ad} bozguna uğratılacak. Bu, {Dil.In(d.devletler[o].ad)} gazabını da üstüne çeker.";
                            Odul(q, 380 + q.adet * 9, 140, 5, 24 * 12);
                            y.teklifler.Add(q);
                            return true;
                        }
                    }
                q.adet = Mathf.Clamp(Mathf.RoundToInt(cete * 1.25f), 7, 34);
                q.mal = HaydutBeyAdlari[zar.I(0, HaydutBeyAdlari.Length)];
                q.baslik = $"{Dil.In(q.mal)} başı";
                q.aciklama = $"{q.mal} adlı haydut beyi {q.adet} adamıyla {y.ad} yollarını kesiyor. Başına ödül kondu.";
                Odul(q, 210 + q.adet * 14, 60 + q.adet * 5, 4, 24 * 8);
                break;
            }
            case GorevTur.ErzakUlastir:
            {
                var h = GorevYeri(y, 40, 260, true);
                if (h == null) return false;
                bool erzak = zar.O(.4f);
                string[] mallar = { "bugday", "balik", "odun", "tuz", "demir", "yun" };
                q.mal = erzak ? "erzak" : mallar[zar.I(0, mallar.Length)];
                if (!erzak && h.uretim == q.mal) q.mal = "erzak";
                q.adet = q.mal == "erzak" ? 10 + zar.I(0, 11) : 5 + zar.I(0, 5);
                q.hedefYer = h.id;
                var t = Esyalar.Bul(q.mal == "erzak" ? "erzak" : "mal:" + q.mal);
                q.baslik = $"{Dil.E(h.ad)} {(q.mal == "erzak" ? "erzak" : t.ad.ToLowerInvariant())}";
                q.aciklama = $"{h.ad} darda. {q.adet} birim {t.ad} götürürsen iyi öderler. Malı istediğin pazardan bulabilirsin.";
                float yol = Uz(y.konum, h.konum);
                Odul(q, Mathf.RoundToInt(q.adet * t.fiyat * 1.45f + 60 + yol * .3f), 35 + yol * .1f, 2, Mathf.Max(24 * 6, YolSuresi(y.konum, h.konum) * 3.5f));
                break;
            }
            case GorevTur.KaleSavunma:
            {
                Yerlesim h = null;
                float e = 420;
                foreach (var c in d.yerlesimler)
                {
                    if (c.devlet != y.devlet || c.kusatan <= 0 || c.id == y.id || Uz(c.konum, y.konum) > e) continue;
                    e = Uz(c.konum, y.konum);
                    h = c;
                }
                if (h == null || !(GrupBul(h.kusatan) is Grup ks)) return false;
                q.hedefYer = h.id;
                q.baslik = $"{Dil.I(h.ad)} kurtar";
                q.aciklama = $"{ks.ad} {Dil.I(h.ad)} kuşattı. Kuşatmacıları dağıt ya da surlarda savunmaya katıl." + (ks.devlet < 3 && !Dusman(OYUNCU, ks.devlet)
                    ? $" {Dil.In(d.devletler[ks.devlet].ad)} düşmanı olursun." : "");
                Odul(q, 520, 170, 7, 24 * 7);
                break;
            }
        }
        y.teklifler.Add(q);
        return true;
    }

    static readonly string[] HaydutBeyAdlari = { "Tek Göz Hamdi", "Deli Kasım", "Çolak Durmuş", "Kanlı Berta", "Kurt Dişi Orlo", "Sarı Yılan", "Kör Matis",
        "Zincirkıran Sefer" };

    static void Odul(GorevT q, int altin, float xp, float itibar, float sure)
    {
        q.odulAltin = Mathf.RoundToInt(altin * .85f) / 5 * 5;
        q.odulXp = Mathf.Round(xp * 1.25f);
        q.odulItibar = itibar;
        q.sure = Mathf.Round(sure);
    }

    /// <summary>Oyuncunun girebilecegi, belli uzakliktaki rastgele bir yerlesim.</summary>
    Yerlesim GorevYeri(Yerlesim y, float az, float cok, bool koyOlur)
    {
        Yerlesim s = null;
        float e = 0;
        foreach (var h in d.yerlesimler)
        {
            if (h == y || (!koyOlur && h.tur == YerTur.Koy) || !Girilir(h, out _) || Dusman(y.devlet, h.devlet)) continue;
            float u = Uz(h.konum, y.konum), w = zar.F();
            if (u >= az && u <= cok && w > e) { e = w; s = h; }
        }
        return s;
    }

    // ------------------------------------------------------------------------------------------ kabul ve birakma
    public Cevap GorevAl(int yer, int sira)
    {
        var y = Yer(yer);
        if (y == null || sira < 0 || sira >= y.teklifler.Count) return Cevap.Hayir("Geçersiz görev.");
        if (OyuncuGrup.yerlesim != yer) return Cevap.Hayir("Görevi almak için yerleşimde olmalısın.");
        int n = 0;
        foreach (var g in d.gorevler) if (g.durum == GorevDurum.Aktif) n++;
        if (n >= AZAMI_GOREV) return Cevap.Hayir($"En çok {AZAMI_GOREV} görev yürütebilirsin.");
        var q = y.teklifler[sira];
        if (q.tur == GorevTur.KampTemizle && !Kamp(q.hedefKamp).aktif) { y.teklifler.RemoveAt(sira); return Cevap.Hayir("Bu kamp çoktan dağılmış."); }
        if (q.tur == GorevTur.KaleSavunma && Yer(q.hedefYer).kusatan < 0) { y.teklifler.RemoveAt(sira); return Cevap.Hayir("Kuşatma çoktan kalkmış."); }
        if (q.tur == GorevTur.KomutanYen && q.hedefGrup >= 0 && GrupBul(q.hedefGrup) == null) { y.teklifler.RemoveAt(sira);
            return Cevap.Hayir("Hedef artık ortada yok."); }
        y.teklifler.RemoveAt(sira);
        q.durum = GorevDurum.Aktif;
        q.biter = d.saat + q.sure;
        d.gorevler.Add(q);
        GorevBaslat(q, y);
        Bildir(OlayTur.Gorev, "Görev alındı: " + q.baslik, GorevHedefi(q), "gorev");
        return Cevap.Tamam($"Görev alındı. Süre: {Dil.Sure(q.sure)}.");
    }

    void GorevBaslat(GorevT q, Yerlesim y)
    {
        switch (q.tur)
        {
            case GorevTur.HaydutAvi:
            {
                var g = HaydutGrubu(GorevNoktasi(y.konum, 30, 52), q.adet, EnYakinKamp(y.konum));
                g.gorev = q.id;
                q.hedefGrup = g.id;
                break;
            }
            case GorevTur.KoyKoruma:
            {
                var g = HaydutGrubu(GorevNoktasi(y.konum, 62, 85), q.adet, EnYakinKamp(y.konum), "Akıncı haydutlar");
                g.gorev = q.id;
                g.ozel = true;
                q.hedefGrup = g.id;
                EmirVer(g, EMIR_YAGMA, y.id, 24 * 6);
                g.sonKarar = d.saat + 3;
                break;
            }
            case GorevTur.KervanEskort:
            {
                var g = new Grup
                {
                    id = d.sonrakiId++, tur = GrupTur.Kervan, devlet = y.devlet, ad = $"{y.ad} kervanı", konum = y.konum, yerlesim = -1, durum = GrupDurum.Bekle,
                        kaynakId = y.id, moral = 60, erzak = 20,
                    dogum = d.saat, sonKarar = d.saat + .5, gunT = d.saat + 24, gorev = q.id, ozel = true
                };
                AskerUret(g.askerler, y.kultur, 8, .25f, zar);
                g.yuk["kumas"] = 4;
                d.gruplar.Add(g);
                q.hedefGrup = g.id;
                break;
            }
            case GorevTur.KomutanYen:
            {
                if (q.hedefGrup >= 0) break;                                          // dusman lord zaten haritada
                var g = HaydutGrubu(GorevNoktasi(y.konum, 38, 75), q.adet, EnYakinKamp(y.konum), q.mal);
                Terfi3(g);
                var l = new Lord
                {
                    id = d.sonrakiId++, devlet = HAYDUT, kultur = 3, ad = q.mal, kisilik = Kisilik.Saldirgan, seviye = Mathf.Clamp(3 + d.oyuncu.seviye / 2, 3,
                        12), grup = g.id,
                    migfer = zar.O(.5f) ? "ketil" : "h_ortu", govde = zar.O(.5f) ? "deri" : "h_yama", bacak = "cizme", eldiven = "deri", binek = zar.O(.4f)
                        ? "bozkir" : "yok",
                    silah = zar.O(.5f) ? new[] { "sopa_civili", "kalkan_b" } : new[] { "cift_balta" }, kafa = "kafa_f", sac = "sac_uzun",
                        sakal = q.mal == "Kanlı Berta" ? "" : "sakal_gur"
                };
                if (q.mal == "Kanlı Berta") l.kafa = "kafa_e";
                d.lordlar.Add(l);
                g.lord = l.id;
                g.gorev = q.id;
                q.hedefGrup = g.id;
                break;
            }
        }
    }

    void Terfi3(Grup g)                                                               // beyin seckin adamlari
    {
        int n = Mathf.Max(1, SayTum(g.askerler) / 7);
        for (int i = 0; i < n; i++)
        {
            var a = YiginBul(g.askerler, "h_serseri");
            if (a == null || a.saglam < 1) return;
            Cikar(g.askerler, a, 1);
            Ekle(g.askerler, "h_yamak", 1);
        }
    }

    /// <summary>Yurunerek ulasilabilen, kiyidan kopuk olmayan bir nokta.</summary>
    Vector2 GorevNoktasi(Vector2 m, float az, float cok)
    {
        for (int i = 0; i < 10; i++)
        {
            var p = RastgeleNokta(m, az, cok);
            var l = dunya.YolBul(m, p);
            if (l.Count >= 2 && Uz(l[l.Count - 1], p) < 6 && YolUzunlugu(l) < cok * 2.2f) return p;
        }
        return dunya.YakinGecilir(m + new Vector2(az, 0));
    }

    int EnYakinKamp(Vector2 p)
    {
        int s = 0;
        float e = 1e9f;
        foreach (var k in d.kamplar) if (Uz(k.konum, p) < e) { e = Uz(k.konum, p); s = k.id; }
        return s;
    }

    Vector2 GorevMerkezi(Grup g) { var q = GorevBul(g.gorev); return q != null && Yer(q.veren) != null ? Yer(q.veren).konum : g.konum; }

    public Cevap GorevBirak(int id)
    {
        var q = AktifGorev(id);
        if (q == null) return Cevap.Hayir("Böyle bir görev yok.");
        GorevBitir(q, GorevDurum.Basarisiz);
        ItibarVer(-1);
        return Cevap.Tamam("Görev bırakıldı.");
    }

    /// <summary>Haritada gosterilecek hedef: canli grup, kamp ya da yerlesim.</summary>
    public Vector2? GorevHedefi(GorevT g)
    {
        if (g == null) return null;
        if (g.hedefGrup >= 0 && GrupBul(g.hedefGrup) is Grup grup) return grup.konum;
        if (Kamp(g.hedefKamp) != null) return Kamp(g.hedefKamp).konum;
        if (Yer(g.hedefYer) != null) return Yer(g.hedefYer).konum;
        return Yer(g.veren)?.konum;
    }

    // ------------------------------------------------------------------------------------------ bitis
    void GorevBitir(GorevT q, GorevDurum s)
    {
        q.durum = s;
        foreach (var g in d.gruplar) if (g.gorev == q.id) { g.gorev = -1; g.ozel = false; }
        int biten = 0;
        for (int i = d.gorevler.Count - 1; i >= 0; i--) if (d.gorevler[i].durum != GorevDurum.Aktif && ++biten > 20) d.gorevler.RemoveAt(i);
    }

    void GorevTamam(GorevT q)
    {
        if (q == null || q.durum != GorevDurum.Aktif) return;
        q.ilerleme = 1;
        GorevBitir(q, GorevDurum.Tamam);
        d.oyuncu.altin += q.odulAltin;
        d.oyuncu.toplamKazanc += q.odulAltin;
        ItibarVer(q.odulItibar);
        var y = Yer(q.veren);
        if (y != null) { if (y.devlet < 3) IliskiDegistir(y.devlet, q.tur == GorevTur.KaleSavunma ? 12 : 4); y.sadakat = Mathf.Min(100, y.sadakat + 4); }
        Duyur(OlayTur.Gorev, $"Görev tamam: {q.baslik}. +{q.odulAltin} altın, +{q.odulXp:0} deneyim.", y != null ? y.konum : (Vector2?)null, "gorev");
        XpVer(q.odulXp);
    }

    void GorevBasarisiz(GorevT q, string neden, bool ceza)
    {
        if (q == null || q.durum != GorevDurum.Aktif) return;
        GorevBitir(q, GorevDurum.Basarisiz);
        if (ceza) { ItibarVer(-2); if (Yer(q.veren) != null) IliskiDegistir(Yer(q.veren).devlet, -3); }
        Duyur(ceza ? OlayTur.Kotu : OlayTur.Gorev, $"{q.baslik}: {neden}", null, ceza ? "yenilgi" : "gorev");
    }

    /// <summary>Bir grup yenildi: onu hedefleyen gorevleri sonuclandirir.</summary>
    void GorevGrupBitti(Grup g, int kazanan)
    {
        for (int i = d.gorevler.Count - 1; i >= 0; i--)
        {
            var q = d.gorevler[i];
            if (q.durum != GorevDurum.Aktif || q.hedefGrup != g.id) continue;
            if (q.tur == GorevTur.KervanEskort) GorevBasarisiz(q, "kervan yağmalandı.", true);
            else if (kazanan == OYUNCU) GorevTamam(q);
            else GorevBasarisiz(q, "bu işi senden önce başkaları halletti.", false);
        }
    }

    void GorevYagmalandi(int id) => GorevBasarisiz(AktifGorev(id), "köy yağmalandı.", true);

    void GorevSavasSonrasi(Karsilasma k, bool kazandi)
    {
        if (!kazandi) return;
        for (int i = d.gorevler.Count - 1; i >= 0; i--)
        {
            if (i >= d.gorevler.Count) continue;
            var q = d.gorevler[i];
            if (q.durum != GorevDurum.Aktif) continue;
            if (q.tur == GorevTur.KampTemizle && k.kamp >= 0 && k.kamp == q.hedefKamp) GorevTamam(q);
            else if (q.tur == GorevTur.KaleSavunma)
            {
                var y = Yer(q.hedefYer);
                if (k.yerlesim != y.id && Uz2(OyuncuGrup.konum, y.konum) > 40 * 40) continue;
                q.ilerleme = 1;
                if (y.kusatan < 0) GorevTamam(q);
            }
        }
    }

    /// <summary>Yerlesime girince (ya da orada alisveris edince) teslim edilecek mal varsa gorevi bitirir.</summary>
    void GorevVaris(Yerlesim y)
    {
        for (int i = d.gorevler.Count - 1; i >= 0; i--)
        {
            if (i >= d.gorevler.Count) continue;
            var q = d.gorevler[i];
            if (q.durum != GorevDurum.Aktif || q.tur != GorevTur.ErzakUlastir || q.hedefYer != y.id) continue;
            if (TasinanMal(q.mal) < q.adet) { Bildir(OlayTur.Gorev, $"{y.ad} {q.adet} birim {MalAd(q.mal)} bekliyor; sende {TasinanMal(q.mal):0} var.", y.konum);
                continue; }
            if (q.mal == "erzak") OyuncuGrup.erzak -= q.adet;
            else
                foreach (var e in d.oyuncu.envanter)
                    if (e.id == "mal:" + q.mal) { e.adet -= q.adet; if (e.adet <= 0) d.oyuncu.envanter.Remove(e); break; }
            if (q.mal != "erzak") y.stok[q.mal] = (y.stok.TryGetValue(q.mal, out var s) ? s : 0) + q.adet;
            GorevTamam(q);
        }
    }

    float TasinanMal(string mal)
    {
        if (mal == "erzak") return OyuncuGrup.erzak;
        foreach (var e in d.oyuncu.envanter) if (e.id == "mal:" + mal) return e.adet;
        return 0;
    }
    static string MalAd(string mal) => (Esyalar.Bul(mal == "erzak" ? "erzak" : "mal:" + mal) ?? Esyalar.Bul("erzak")).ad;

    // ------------------------------------------------------------------------------------------ yarim saatlik denetim
    void GorevAdim()
    {
        for (int i = d.gorevler.Count - 1; i >= 0; i--)
        {
            if (i >= d.gorevler.Count) continue;
            var q = d.gorevler[i];
            if (q.durum != GorevDurum.Aktif) continue;
            if (d.saat > q.biter) { GorevBasarisiz(q, "süre doldu.", true); continue; }
            switch (q.tur)
            {
                case GorevTur.HaydutAvi: case GorevTur.KoyKoruma: case GorevTur.KomutanYen:
                {
                    var g = GrupBul(q.hedefGrup);
                    if (g == null || g.silindi) { GorevBasarisiz(q, "hedef ortadan kayboldu.", false); break; }
                    if (q.tur == GorevTur.KoyKoruma) q.ilerleme = Mathf.Clamp01(1 - Uz(g.konum, Yer(q.hedefYer).konum) / 80);
                    break;
                }
                case GorevTur.ErzakUlastir: q.ilerleme = Mathf.Clamp01(TasinanMal(q.mal) / q.adet); break;
                case GorevTur.KampTemizle: if (!Kamp(q.hedefKamp).aktif) GorevBasarisiz(q, "kamp dağılmış.", false); break;
                case GorevTur.KervanEskort: if (GrupBul(q.hedefGrup) == null) GorevBasarisiz(q, "kervan yağmalandı.", true); break;
                case GorevTur.KaleSavunma:
                {
                    var y = Yer(q.hedefYer);
                    if (y.kusatan >= 0) break;
                    if (q.ilerleme >= 1) GorevTamam(q);
                    else if (y.devlet != Yer(q.veren).devlet) GorevBasarisiz(q, "kale düştü.", true);
                    else GorevBasarisiz(q, "kuşatma kendiliğinden kalktı.", false);
                    break;
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------ eskort kervani
    const float ESKORT_UZAK = 38;

    void EskortKarar(Grup g)
    {
        g.sonKarar = d.saat + .4;
        var q = AktifGorev(g.gorev);
        if (q == null) { g.gorev = -1; g.ozel = false; return; }
        var h = Yer(q.hedefYer);
        var o = OyuncuGrup;
        if (Dusman(g.devlet, h.devlet)) { GorevBasarisiz(q, $"{Dil.In(h.ad)} kapıları kervana kapandı.", false); return; }
        float u = Uz(g.konum, o.konum);
        if (o.yerlesim >= 0 || u > ESKORT_UZAK || o.durum == GrupDurum.Kusat)
        {
            if (g.durum == GrupDurum.Git) { DurumKur(g, GrupDurum.Bekle); YolSil(g); if (u > ESKORT_UZAK) Bildir(OlayTur.Gorev, "Kervan seni bekliyor.", g.konum); }
            return;
        }
        if (g.durum != GrupDurum.Git || g.hedefId != h.id || YolBitti(g)) GitYer(g, h.id);
        float toplam = Mathf.Max(20, Uz(Yer(q.veren).konum, h.konum));
        q.ilerleme = Mathf.Clamp(1 - Uz(g.konum, h.konum) / toplam, 0, .99f);
        if (q.adet > 0 || q.ilerleme < .3f || !zar.O(.12f)) return;
        // pusu
        q.adet = Mathf.RoundToInt(Mathf.Clamp(SayTum(o.askerler) * zar.A(.45f, .65f) + 3, 7, 30));
        int i = Mathf.Min(g.yolI + 1, g.yol.Count - 1);
        var ileri = (g.yol[i] - g.konum).normalized;
        var p = g.konum + ileri * 17;
        if (!dunya.Gecilir(p)) p = dunya.YakinGecilir(p);
        var c = HaydutGrubu(p, q.adet, EnYakinKamp(p), "Pusucular");
        c.gorev = q.id;
        c.ozel = true;
        KovalaBasla(c, g);
        Bildir(OlayTur.Kotu, $"Pusu! {q.adet} haydut kervana saldırıyor!", p, "boru_hucum", -1, true);
    }

    /// <summary>Kervan yolun sonuna geldi.</summary>
    void EskortVardi(Grup g, Yerlesim y)
    {
        var q = AktifGorev(g.gorev);
        if (q != null && q.tur == GorevTur.KervanEskort && q.hedefYer == y.id) GorevTamam(q);
        g.gorev = -1;
        g.ozel = false;
    }
}
