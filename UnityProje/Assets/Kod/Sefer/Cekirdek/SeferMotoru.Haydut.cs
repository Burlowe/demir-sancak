using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Haydutlar, kervanlar, koyluler; gruplarin gunluk bakimi ve haritadaki grup sayisinin dengesi.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ haydut
    static readonly string[] HaydutAd = { "Serseri takımı", "Yol kesiciler", "Haydut çetesi", "Kara çete" };

    Grup HaydutGrubu(Vector2 p, int asker, int kamp, string ad = null)
    {
        if (!dunya.Gecilir(p)) p = dunya.YakinGecilir(p);
        var g = new Grup
        {
            id = d.sonrakiId++, tur = GrupTur.Haydut, devlet = HAYDUT, konum = p, kaynakId = kamp, durum = GrupDurum.Devriye, moral = 55, erzak = 10,
            ad = ad ?? HaydutAd[asker < 10 ? 0 : asker < 16 ? 1 : asker < 23 ? 2 : 3], dogum = d.saat, sonKarar = d.saat + zar.A(.1f, 1.5f), gunT = d.saat + zar.A(12, 24)
        };
        AskerUret(g.askerler, 3, asker, Mathf.Clamp(.14f + (float)d.saat / 24 * .012f, .14f, .62f), zar);
        d.gruplar.Add(g);
        return g;
    }

    Vector2 HaydutYurdu(Grup g) => g.kaynakId >= 0 && g.kaynakId < d.kamplar.Count ? d.kamplar[g.kaynakId].konum : Yer(KARGAYUVA).konum;

    bool OyuncuyaSaldirir(float guc, float bizim)
    {
        var o = OyuncuGrup;
        if (d.saat < d.dokunulmaz || o.yerlesim >= 0 || o.durum == GrupDurum.Savasta || d.saat < 12) return false;
        float oran = guc / Mathf.Max(.5f, bizim);
        if (d.saat < 8 + 48) return oran > .85f && oran < 1.12f;                     // ilk iki gun ezici cete saldirmaz
        return oran > new[] { 1.35f, 1.18f, 1.05f }[Zorluk];
    }

    void KararHaydut(Grup g)
    {
        g.sonKarar = d.saat + zar.A(.8f, 1.5f);
        if (g.durum == GrupDurum.Yagma) { YagmaKarar(g); return; }
        int saglam = Say(g.askerler);
        if (saglam <= 2) { g.silindi = true; return; }
        float guc = GrupGuc(g), oran = 0;
        // cete gec fark eder; gorevdeki cete ininden kacmaz (oyuncu bosuna kovalamasin)
        var t = g.ozel || g.gorev >= 0 ? null : TehditBul(g, 13, out oran);
        if (t != null && oran > 1.3f) { KacBasla(g, t); return; }
        if (g.emir == EMIR_YAGMA)
        {
            if (g.durum != GrupDurum.Git || g.hedefId != g.emirYer || YolBitti(g)) GitYer(g, g.emirYer);
            return;
        }
        if (g.durum == GrupDurum.Kovala) return;
        g.ozel = false;                                                           // hedefini yitiren pusucu siradan ceteye doner
        if (g.gorev >= 0 && AktifGorev(g.gorev) is GorevT q && q.tur == GorevTur.KoyKoruma && zar.O(.3f))
        {
            g.ozel = true;                                                        // urkutulen akincilar yeniden dener
            EmirVer(g, EMIR_YAGMA, q.hedefYer, 24 * 6);
            GitYer(g, q.hedefYer);
            return;
        }
        // kampina don: yaslanan cete kampa katilir
        var yurt = HaydutYurdu(g);
        if (d.saat - g.dogum > 24 * 7 && g.gorev < 0)
        {
            if (Uz(g.konum, yurt) < 9) { KampaKatil(g); return; }
            if (g.durum != GrupDurum.Git) GitYerNokta(g, yurt, GrupDurum.Git);
            return;
        }
        // av ara
        Grup s = null;
        float e = 0;
        foreach (var h in d.gruplar)
        {
            if (h.silindi || h.devlet == HAYDUT || h.yerlesim >= 0 || h.durum == GrupDurum.Savasta) continue;
            float u2 = Uz2(g.konum, h.konum);
            if (u2 > 34 * 34) continue;
            float onlar = SavasciGrup(h) ? CevreGuc(h.konum, h.devlet, 12) : GrupGuc(h);
            if (h.id == 0 ? !OyuncuyaSaldirir(guc, onlar) : guc < onlar * (h.tur == GrupTur.Lord ? 1.3f : 1.05f)) continue;
            if (h.gorev >= 0 && h.tur == GrupTur.Kervan) continue;                  // eskort kervanina yalniz gorevin pusucusu saldirir
            float p = (h.tur == GrupTur.Kervan ? 1.8f : h.tur == GrupTur.Koylu ? 1.1f : 1) / (10 + Mathf.Sqrt(u2));
            if (p > e) { e = p; s = h; }
        }
        if (s != null && zar.O(.6f)) { KovalaBasla(g, s); return; }
        if (g.durum == GrupDurum.Devriye && !YolBitti(g)) return;
        if (d.saat > 72 && saglam >= 9 && g.gorev < 0 && zar.O(.035f))
        {
            foreach (var y in d.yerlesimler)
            {
                if (y.tur != YerTur.Koy || d.saat - y.yagmaT < 24 * 12 || Uz2(y.konum, g.konum) > 130 * 130 || !zar.O(.5f)) continue;
                EmirVer(g, EMIR_YAGMA, y.id, 80);
                GitYer(g, y.id);
                return;
            }
        }
        GitYerNokta(g, g.gorev >= 0 ? RastgeleNokta(GorevMerkezi(g), 6, 26) : RastgeleNokta(yurt, 24, 105));
    }

    void KampaKatil(Grup g)
    {
        if (g.kaynakId >= 0 && g.kaynakId < d.kamplar.Count)
        {
            var k = d.kamplar[g.kaynakId];
            if (k.aktif) foreach (var a in g.askerler) if (SayTum(k.garnizon) < 26) Ekle(k.garnizon, a.tip, a.Toplam);
        }
        g.silindi = true;
    }

    // ------------------------------------------------------------------------------------------ kervan ve koylu
    Grup KervanCikar(int devlet)
    {
        var v = d.devletler[devlet];
        Yerlesim y = null;
        int n = 0;
        foreach (var q in d.yerlesimler) if (q.devlet == devlet && q.tur == YerTur.Sehir && q.kusatan < 0 && zar.I(0, ++n) == 0) y = q;
        if (y == null) return null;
        var g = new Grup
        {
            id = d.sonrakiId++, tur = GrupTur.Kervan, devlet = devlet, ad = (v.kisa ?? v.ad) + " kervanı", konum = y.konum, yerlesim = y.id,
                durum = GrupDurum.Yerlesimde, kaynakId = y.id,
            moral = 60, erzak = 20, dogum = d.saat, sonKarar = d.saat + zar.A(1, 9), gunT = d.saat + 24, kovalaBas = d.saat
        };
        AskerUret(g.askerler, v.kultur, 9 + zar.I(0, 6) + Mathf.Min(6, d.Gun / 8), .36f, zar);
        d.gruplar.Add(g);
        return g;
    }

    void KararKervan(Grup g)
    {
        g.sonKarar = d.saat + zar.A(1.2f, 2);
        if (g.gorev >= 0) { EskortKarar(g); return; }
        if (g.yerlesim >= 0)
        {
            if (d.saat - g.kovalaBas < 5 || Yer(g.yerlesim).kusatan >= 0) return;
            if (Gece && zar.O(.7f)) return;
            KervanYukle(g, Yer(g.yerlesim));
            return;
        }
        if (Tehdit(g)) return;
        if (g.durum != GrupDurum.Git && g.durum != GrupDurum.Kac)
        {
            var h = Yer(g.hedefId);
            if (g.hedefTur == HedefTur.Yerlesim && h != null && !Dusman(g.devlet, h.devlet) && h.kusatan < 0) GitYer(g, h.id);
            else KervanHedef(g);
        }
    }

    bool Tehdit(Grup g)
    {
        if (g.durum == GrupDurum.Kac) return true;
        var t = TehditBul(g, 17, out float oran);
        if (t == null || oran < .95f || zar.O(.35f)) return false;                    // bazen gec fark eder
        KacBasla(g, t);
        return true;
    }

    void KervanHedef(Grup g)
    {
        Yerlesim s = null;
        float e = 0;
        foreach (var y in d.yerlesimler)
        {
            if (y.tur == YerTur.Koy || y.id == g.yerlesim || y.kusatan >= 0 || y.devlet == HAYDUT || Dusman(g.devlet, y.devlet)) continue;
            float w = zar.F() * (y.tur == YerTur.Sehir ? 2.4f : .8f);
            if (w > e) { e = w; s = y; }
        }
        if (s != null) GitYer(g, s.id);
        else g.sonKarar = d.saat + 8;
    }

    void KervanYukle(Grup g, Yerlesim y)
    {
        KervanHedef(g);
        var h = g.durum == GrupDurum.Git ? Yer(g.hedefId) : null;
        if (h == null) return;
        g.yuk.Clear();
        for (int t = 0; t < 3; t++)
        {
            float k = 1.06f;
            int en = -1;
            for (int i = 0; i < Esyalar.Mallar.Length; i++)
            {
                string m = Esyalar.Mallar[i].id;
                if (g.yuk.ContainsKey(m) || !(y.stok.TryGetValue(m, out var st) && st > 5)) continue;
                float o = MalK(h, m) / MalK(y, m);
                if (o > k) { k = o; en = i; }
            }
            if (en < 0) break;
            string mal = Esyalar.Mallar[en].id;
            float n = Mathf.Min(7, y.stok[mal] * .35f);
            y.stok[mal] -= n;
            g.yuk[mal] = n;
        }
    }

    void KervanVardi(Grup g, Yerlesim y)
    {
        float kar = 0;
        foreach (var (mal, _, fiyat, _) in Esyalar.Mallar)
        {
            if (!g.yuk.TryGetValue(mal, out var n) || n <= 0) continue;
            y.stok[mal] = (y.stok.TryGetValue(mal, out var s) ? s : 0) + n;
            kar += n * fiyat * .35f;
        }
        g.yuk.Clear();
        y.zenginlik = Mathf.Min(100, y.zenginlik + 1.6f);
        var ev = Yer(g.kaynakId);
        if (ev != null && ev.devlet == g.devlet) ev.zenginlik = Mathf.Min(100, ev.zenginlik + 1.2f);
        if (g.devlet < 3) d.devletler[g.devlet].hazine += kar * (d.devletler[g.devlet].kisilik == Kisilik.Tuccar ? 1.25f : 1);
        else if (g.devlet == OYUNCU) { d.oyuncu.altin += Mathf.RoundToInt(kar * .6f); d.oyuncu.toplamKazanc += kar * .6f; }
        // yol kayiplarini tamamlar
        if (SayTum(g.askerler) < 9) AskerUret(g.askerler, d.devletler[g.devlet].kultur, 9 - SayTum(g.askerler), .3f, zar);
        Iyilestir(g.askerler, 24, 1);
    }

    Grup KoyluCikar(Yerlesim y)
    {
        if (y.tur != YerTur.Koy || y.devlet == HAYDUT || y.bagli < 0) return null;
        var g = new Grup
        {
            id = d.sonrakiId++, tur = GrupTur.Koylu, devlet = y.devlet, ad = y.ad + " köylüleri", konum = y.konum, yerlesim = -1, kaynakId = y.id, moral = 45,
                erzak = 6, dogum = d.saat,
            sonKarar = d.saat + zar.A(.1f, 2), gunT = d.saat + 24
        };
        AskerUret(g.askerler, y.kultur, 5 + zar.I(0, 4), 0, zar);
        if (!string.IsNullOrEmpty(y.uretim) && y.stok.TryGetValue(y.uretim, out var s))
        {
            float n = Mathf.Min(6, s * .3f);
            y.stok[y.uretim] = s - n;
            g.yuk[y.uretim] = n;
        }
        d.gruplar.Add(g);
        GitYer(g, y.bagli);
        return g;
    }

    void KararKoylu(Grup g)
    {
        g.sonKarar = d.saat + zar.A(1.3f, 2.2f);
        if (g.yerlesim >= 0)
        {
            if (d.saat - g.kovalaBas < 4 || (Gece && zar.O(.7f)) || Yer(g.yerlesim).kusatan >= 0) return;
            GitYer(g, g.kaynakId);
            return;
        }
        if (Tehdit(g)) return;
        if (g.durum == GrupDurum.Git) return;
        var h = Yer(g.hedefTur == HedefTur.Yerlesim ? g.hedefId : g.kaynakId);
        if (h == null || Dusman(g.devlet, h.devlet) || h.kusatan >= 0) h = Yer(g.kaynakId);
        if (h == null || Dusman(g.devlet, h.devlet)) { g.silindi = true; return; }
        GitYer(g, h.id);
    }

    void KoyluVardi(Grup g, Yerlesim y)
    {
        if (y.id == g.kaynakId) { y.zenginlik = Mathf.Min(100, y.zenginlik + 1.2f); g.silindi = true; return; }
        foreach (var (mal, _, _, _) in Esyalar.Mallar) if (g.yuk.TryGetValue(mal, out var n)) y.stok[mal] = (y.stok.TryGetValue(mal, out var s) ? s : 0) + n;
        g.yuk.Clear();
        y.zenginlik = Mathf.Min(100, y.zenginlik + .5f);
    }

    // ------------------------------------------------------------------------------------------ gunluk ve nufus
    void GrupGunluk(Grup g)
    {
        g.gunT += 24;
        if (g.tur == GrupTur.Lord)
        {
            var v = d.devletler[g.devlet];
            var l = LordBul(g.lord);
            v.hazine -= HamMaas(g.askerler) * YZ_MAAS;
            g.erzak -= 1;
            g.moral += (62 - g.moral) * .3f;
            Iyilestir(g.askerler, 24, .2f);
            if (l != null && v.hazine > 300 && OrtGuc(g.askerler) < 2.0f + .03f * l.seviye) { int n = Terfi(g.askerler, 1 + l.seviye / 6, zar); v.hazine -= n * 40; }
            if (v.hazine < -400 && g.askerler.Count > 0) { v.hazine += 60; Cikar(g.askerler, g.askerler[zar.I(0, g.askerler.Count)], 2); }
        }
        else if (g.tur == GrupTur.Haydut)
        {
            Iyilestir(g.askerler, 24, .3f);
            if (SayTum(g.askerler) < 28 && g.gorev < 0 && zar.O(.5f)) AskerUret(g.askerler, 3, zar.I(1, 3), .25f, zar);
        }
        else Iyilestir(g.askerler, 24, .2f);
    }

    int Sayac(GrupTur t, int devlet) { int n = 0; foreach (var g in d.gruplar) if (!g.silindi && g.tur == t && (devlet < 0 || g.devlet == devlet)) n++; return n; }

    /// <summary>Haritadaki grup sayisini dengede tutar: cete, kervan, koylu, geri donen lordlar, yeniden kurulan kamplar.</summary>
    void NufusAdim()
    {
        // haydutlar
        int hedef = Mathf.Min(15, 9 + d.Gun / 9), var_ = Sayac(GrupTur.Haydut, HAYDUT);
        if (var_ < hedef && zar.O(.45f))
        {
            int k = zar.I(0, d.kamplar.Count + 1);
            bool kale = k == d.kamplar.Count;
            if (kale ? Yer(KARGAYUVA).devlet == HAYDUT && Yer(KARGAYUVA).kusatan < 0 : d.kamplar[k].aktif)
            {
                int kendi = 0;
                foreach (var g in d.gruplar) if (g.tur == GrupTur.Haydut && !g.silindi && g.kaynakId == (kale ? -1 : k)) kendi++;
                if (kendi < 3)
                {
                    float gun = (float)d.saat / 24;
                    int n = Mathf.RoundToInt(Mathf.Min(30, zar.A(6, 12) + gun * zar.A(.12f, .55f)) * ZorlukHaydut[Zorluk]);
                    HaydutGrubu(RastgeleNokta(kale ? Yer(KARGAYUVA).konum : d.kamplar[k].konum, 5, 12), Mathf.Max(5, n), kale ? -1 : k);
                }
            }
        }
        foreach (var k in d.kamplar)
        {
            if (k.aktif)
            {
                if (d.saat - k.dogumT > 30)
                {
                    k.dogumT = d.saat;
                    k.guc = Mathf.Min(3, k.guc + .06f);
                    if (SayTum(k.garnizon) < Mathf.Min(28, 9 + k.guc * 5)) AskerUret(k.garnizon, 3, 2, .2f + k.guc * .08f, zar);
                }
            }
            else if (d.saat > k.temizT && Uz(OyuncuGrup.konum, k.konum) > 60)
            {
                k.aktif = true;
                k.guc = Mathf.Max(1, k.guc - .4f);
                k.garnizon.Clear();
                AskerUret(k.garnizon, 3, 8 + zar.I(0, 5) + Mathf.Min(6, d.Gun / 8), .3f, zar);
                HaberYaz(OlayTur.Kotu, $"{Dil.De(k.ad)} yeniden ateşler yanıyor.", k.konum);
            }
        }
        // kervanlar
        for (int i = 0; i <= OYUNCU; i++)
        {
            var v = d.devletler[i];
            if (!v.kurulu || v.yikildi) continue;
            int n = Sayac(GrupTur.Kervan, i), h = v.kisilik == Kisilik.Tuccar ? 3 : i == OYUNCU ? 1 : 2;
            if (n < h && zar.O(.06f)) KervanCikar(i);
        }
        // koyluler
        if (Sayac(GrupTur.Koylu, -1) < 7 && !Gece && zar.O(.5f))
        {
            var y = d.yerlesimler[zar.I(0, d.yerlesimler.Count)];
            bool uygun = y.tur == YerTur.Koy && y.kusatan < 0 && d.saat - y.yagmaT > 72 && Yer(y.bagli) != null && !Dusman(y.devlet, Yer(y.bagli).devlet);
            foreach (var g in d.gruplar) if (g.tur == GrupTur.Koylu && g.kaynakId == y.id && !g.silindi) uygun = false;
            if (uygun) KoyluCikar(y);
        }
        // yenilen lordlar kucuk bir birlikle doner
        foreach (var l in d.lordlar)
        {
            if (l.grup >= 0 || l.devlet >= 3 || d.saat < l.donus || d.devletler[l.devlet].yikildi) continue;
            var g = LordGrubuKur(l, 13 + zar.I(0, 7));
            if (g == null) l.donus = d.saat + 24;
        }
        for (int i = d.lordlar.Count - 1; i >= Lordlar.Length; i--) if (GrupBul(d.lordlar[i].grup) == null) d.lordlar.RemoveAt(i);   // gorev icin turetilen beyler
    }
}
