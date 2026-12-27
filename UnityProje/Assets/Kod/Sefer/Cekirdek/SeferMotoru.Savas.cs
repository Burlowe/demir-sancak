using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Savas sonucunun haritaya islenmesi: kayiplar, deneyim, ganimet, zafer ve yenilgi.</summary>
public partial class SeferMotoru
{
    // ------------------------------------------------------------------------------------------ gercek savas bitti
    /// <summary>Gercek savas bitti: kayiplar, yaralilar, deneyim, ganimet, fetih islenir. Ozet sonOzet'e de yazilir. Turnuvada siradaki tur bekleyenSavas'a konur.</summary>
    public SavasOzet SavasBitti(SavasSonuc s)
    {
        if (bekleyenSavas == null) return sonOzet;
        var girdi = bekleyenSavas;
        bekleyenSavas = null;
        s = s ?? new SavasSonuc { cekildi = true };
        if (girdi.tur == SavasTur.Turnuva) return sonOzet = TurnuvaSonuc(s);
        var k = d.acikKarsilasma;
        if (k == null) return sonOzet = null;
        sonOzet = SonucIsle(k, s);
        d.rastgele = zar.s;
        return sonOzet;
    }

    /// <summary>Kayiplari kaynaklara oranli dagitir. Giren/olen sayilari asiri gelirse sinirlanir.</summary>
    void KayipDagit(List<Kaynak> ks, Dictionary<string, KayipT> kayip)
    {
        if (kayip == null) return;
        foreach (var e in kayip)
        {
            int top = 0;
            foreach (var s in ks) { var a = YiginBul(s.l, e.Key); if (a != null) top += a.saglam; }
            int olen = Mathf.Clamp(e.Value.olen, 0, top), yarali = Mathf.Clamp(e.Value.yarali, 0, top - olen);
            foreach (var s in ks)
            {
                if (top <= 0) break;
                var a = YiginBul(s.l, e.Key);
                if (a == null || a.saglam <= 0) continue;
                int var_ = a.saglam;
                int o = Mathf.Min(olen, Mathf.RoundToInt(olen * (float)var_ / top)), y = Mathf.Min(yarali, Mathf.RoundToInt(yarali * (float)var_ / top));
                if (var_ == top) { o = olen; y = yarali; }
                o = Mathf.Min(o, var_);
                y = Mathf.Min(y, var_ - o);
                olen -= o;
                yarali -= y;
                top -= var_;
                a.saglam -= y;
                a.yarali += y;
                if (s.g != null && s.g.id == 0) d.oyuncu.toplamKayip += o;
                Cikar(s.l, a, o);
            }
        }
        foreach (var s in ks) Temizle(s.l);
    }

    SavasOzet SonucIsle(Karsilasma k, SavasSonuc s)
    {
        d.acikKarsilasma = null;
        var o = d.oyuncu;
        var g = OyuncuGrup;
        var oz = new SavasOzet { kazandi = s.kazandi };
        KaynakTopla(k);
        Dictionary<string, KayipT> bizimKayip = s.kayip != null && s.kayip.Length > 0 ? s.kayip[0] : null, onlarKayip = s.kayip != null && s.kayip.Length > 1
            ? s.kayip[1] : null;
        float gucDusen = 0;
        int dusen = 0;
        if (onlarKayip != null)
            foreach (var e in onlarKayip)
            {
                var t = Askerler.Bul(e.Key);
                if (t == null) continue;
                int n = Mathf.Max(0, e.Value.olen) + Mathf.Max(0, e.Value.yarali);
                dusen += n;
                gucDusen += t.guc * (n + .3f * Mathf.Max(0, e.Value.kacan));
                oz.onlarin[e.Key] = e.Value;
            }
        if (bizimKayip != null) foreach (var e in bizimKayip) if (Askerler.Bul(e.Key) != null) oz.bizim[e.Key] = e.Value;
        KayipDagit(bizK, bizimKayip);
        KayipDagit(onlarK, onlarKayip);
        foreach (int id in k.dostlar) if (GrupBul(id) is Grup bosalan && SayTum(bosalan.askerler) == 0) GrupYenildi(bosalan, HAYDUT);
        o.can = Mathf.Clamp(s.oyuncuCan, .08f, 1);
        o.devirdigi += Mathf.Max(0, s.oyuncuDevirdigi);
        // deneyim
        float zorluk = Mathf.Clamp(k.onlarGuc / Mathf.Max(1, k.bizGuc), .6f, 1.5f);
        oz.xp = s.kazandi ? 18 + gucDusen * 9.5f * zorluk + s.oyuncuDevirdigi * 2.5f : gucDusen * 4 + s.oyuncuDevirdigi;
        int bizSag = 0;
        foreach (var q in bizK) bizSag += Say(q.l);
        float kisi = Mathf.Min(42, gucDusen * (s.kazandi ? 36 : 14) / Mathf.Max(6, bizSag)) * (1 + .04f * Yt(Yetenek.Liderlik));
        foreach (var a in g.askerler) a.xp += a.saglam * kisi;
        oz.seviyeAtladi = XpVer(oz.xp);
        if (Bayrak("ilkSavas") < 1) BayrakYaz("ilkSavas", (float)d.saat);

        if (s.kazandi) OyuncuKazandi(k, s, oz, gucDusen, dusen);
        else OyuncuKaybetti(k, s, oz);
        GorevSavasSonrasi(k, s.kazandi);
        SilinenleriAt();
        GorunurlukTazele();
        return oz;
    }

    // ------------------------------------------------------------------------------------------ zafer
    void OyuncuKazandi(Karsilasma k, SavasSonuc s, SavasOzet oz, float gucDusen, int dusen)
    {
        var o = d.oyuncu;
        var g = OyuncuGrup;
        o.kazanilan++;
        oz.baslik = "Zafer";
        oz.metin = $"{dusen} düşman saf dışı kaldı.";
        // altin
        float pay = 0;
        int bizTop = 0;
        foreach (var q in bizK) { int n = Say(q.l); bizTop += n; if (q.g == g) pay = n; }
        pay = bizTop > 0 ? Mathf.Clamp(pay / bizTop + .15f, .3f, 1) : 1;
        float altin = 0;
        foreach (var e in oz.onlarin)
        {
            var t = Askerler.Bul(e.Key);
            altin += (e.Value.olen + e.Value.yarali) * (7 + 9 * t.kademe) + e.Value.kacan * 4;
        }
        foreach (var q in onlarK)
        {
            if (q.g == null) continue;
            altin += q.g.altin;
            if (q.g.lord >= 0) { var l = LordBul(q.g.lord); if (l != null) { altin += l.devlet < 3 ? 220 + 34 * l.seviye : 90 + 22 * l.seviye; oz.notlar.Add($"{l.ad} yenildi."); } }
            foreach (var (mal, _, _, _) in Esyalar.Mallar) if (q.g.yuk.TryGetValue(mal, out var n)
                && n >= 1) oz.ganimet.Add(new Esya("mal:" + mal, 1, Mathf.FloorToInt(n)));
        }
        if (k.tur == KarsilasmaTur.KampaSaldirdin) altin += 110 + 60 * Kamp(k.kamp).guc;
        oz.altin = Mathf.RoundToInt(altin * pay * zar.A(.88f, 1.12f));
        o.altin += oz.altin;
        o.toplamKazanc += oz.altin;
        GanimetUret(oz, dusen, pay);
        // itibar
        oz.itibar = Mathf.Clamp(.8f + 2.4f * (k.onlarGuc / Mathf.Max(1, k.bizGuc) - .5f), .5f, 4);
        if (KomutanBul(k) is Lord km && km.devlet < 3) oz.itibar += 2;
        ItibarVer(oz.itibar);
        MoralEtki(3);
        g.moral = Mathf.Min(95, g.moral + 7);
        foreach (int id in k.dostlar) { var q = GrupBul(id); if (q != null && q.devlet < 3) IliskiDegistir(q.devlet, 4); }
        if (o.kazanilan == 1) oz.notlar.Add("İlk zaferin! Deneyim kazanan askerlerini ordu ekranında geliştirebilirsin.");
        Bildir(OlayTur.Iyi, $"Zafer! {oz.altin} altın, {oz.xp:0} deneyim.", g.konum, "zafer");

        var sv = SavasBulId(k.savas);
        bool dostSaldiran = sv != null && KatilinacakTaraf(sv) == 0;
        int dostDevlet = sv != null ? TarafDevlet(dostSaldiran ? sv.saldiran : sv.savunan, dostSaldiran ? -1 : sv.yerlesim) : -1;
        foreach (int id in k.dusmanlar) { var q = GrupBul(id); if (q != null && !q.silindi) GrupYenildi(q, OYUNCU); }
        if (sv != null) { SavasDagit(sv); }
        switch (k.tur)
        {
            case KarsilasmaTur.KampaSaldirdin: KampTemizlendi(Kamp(k.kamp), oz); break;
            case KarsilasmaTur.KusatmaHucumu:
                oz.fethedilen = k.yerlesim;
                oz.itibar += 6;
                ItibarVer(6);
                oz.baslik = $"{Yer(k.yerlesim).ad} fethedildi";
                {
                    var f = Yer(k.yerlesim);                                          // kalenin hazinesi
                    int hazine = Mathf.RoundToInt((160 + f.zenginlik * 6) * (f.tur == YerTur.Sehir ? 2.6f : 1) / 10) * 10;
                    oz.altin += hazine;
                    o.altin += hazine;
                    o.toplamKazanc += hazine;
                    oz.notlar.Add($"Kale hazinesinden {hazine} altın çıktı.");
                }
                Fethet(Yer(k.yerlesim), OYUNCU, null);
                break;
            case KarsilasmaTur.KaleSavunmasi:
                KusatmaKaldir(Yer(k.yerlesim));
                oz.baslik = $"{Yer(k.yerlesim).ad} savunuldu";
                if (Yer(k.yerlesim).devlet < 3) IliskiDegistir(Yer(k.yerlesim).devlet, 12);
                break;
            case KarsilasmaTur.KoySavunmasi:
                Yer(k.yerlesim).sadakat = Mathf.Min(100, Yer(k.yerlesim).sadakat + 8);
                if (Yer(k.yerlesim).devlet < 3) IliskiDegistir(Yer(k.yerlesim).devlet, 5);
                break;
            case KarsilasmaTur.SavasaKatil:
                if (k.yerlesim >= 0 && dostSaldiran) Fethet(Yer(k.yerlesim), dostDevlet, k.dostlar.Count > 0 ? GrupBul(k.dostlar[0]) : null);
                else if (k.yerlesim >= 0) KusatmaKaldir(Yer(k.yerlesim));
                break;
            case KarsilasmaTur.GrubaSaldirdin:
                if (k.yerlesim >= 0) KusatmaKaldir(Yer(k.yerlesim));
                break;
        }
        if (g.durum == GrupDurum.Savasta) g.durum = GrupDurum.Bekle;
        d.dokunulmaz = Math.Max(d.dokunulmaz, d.saat + 2);
    }

    /// <summary>Dusen dusmanlarin kusandiklarindan parca toplar.</summary>
    void GanimetUret(SavasOzet oz, int dusen, float pay)
    {
        int n = Mathf.Min(14, Mathf.RoundToInt(dusen * .36f * pay + zar.A(.6f, 1.6f)));
        int toplam = 0;
        foreach (var e in oz.onlarin) toplam += e.Value.olen + e.Value.yarali;
        for (int i = 0; i < n && toplam > 0; i++)
        {
            int r = zar.I(0, toplam);
            AskerT t = null;
            foreach (var e in oz.onlarin)
            {
                r -= e.Value.olen + e.Value.yarali;
                if (r < 0) { t = Askerler.Bul(e.Key); break; }
            }
            string id = t == null ? null : AskerEsyasi(t);
            if (id == null) continue;
            float q = zar.F();
            int kalite = q < .46f ? 0 : q < .92f ? 1 : q < .985f ? 2 : 3;
            bool var_ = false;
            foreach (var e in oz.ganimet) if (e.id == id && e.kalite == kalite) { e.adet++; var_ = true; break; }
            if (!var_) oz.ganimet.Add(new Esya(id, kalite, 1));
        }
        if (dusen >= 6) oz.ganimet.Add(new Esya("erzak", 1, Mathf.Clamp(dusen / 3, 2, 14)));
    }

    static Dictionary<string, string> parcaEsya;

    string AskerEsyasi(AskerT t)
    {
        if (parcaEsya == null)
        {
            parcaEsya = new Dictionary<string, string>();
            foreach (var e in Esyalar.Hepsi) if (e.ikon != null && e.ikon.StartsWith("z_", StringComparison.Ordinal)) parcaEsya[e.ikon.Substring(2)] = e.id;
        }
        float r = zar.F();
        string p = null;
        if (r < .5f)
        {
            var s = t.b.silah[zar.I(0, t.b.silah.Length)];
            p = "s:" + s[zar.I(0, s.Length)];
            return Esyalar.Bul(p) != null ? p : null;
        }
        if (r < .68f) p = t.b.mig[zar.I(0, t.b.mig.Length)];
        else if (r < .82f) p = t.b.gov[zar.I(0, t.b.gov.Length)];
        else if (r < .93f) p = t.b.bac[zar.I(0, t.b.bac.Length)];
        else if (t.Atli) return Esyalar.Bul("a:" + t.b.binek) != null ? "a:" + t.b.binek : null;
        else p = t.b.el;
        return !string.IsNullOrEmpty(p) && parcaEsya.TryGetValue(p, out var id) ? id : null;
    }

    /// <summary>Ganimet ekraninda secilenler (null: hepsi). Ozet kapanir.</summary>
    public void GanimetAl(SavasOzet o, List<Esya> secilen)
    {
        if (o != null)
        {
            foreach (var e in secilen ?? o.ganimet) if (e != null && (secilen == null || o.ganimet.Contains(e))) EnvanterEkle(e);
            o.ganimet.Clear();
        }
        if (sonOzet == o) sonOzet = null;
    }

    void KampTemizlendi(HaydutKampi k, SavasOzet oz)
    {
        k.aktif = false;
        k.garnizon.Clear();
        k.temizT = d.saat + 24 * zar.A(9, 15);
        ItibarVer(2);
        if (oz != null) { oz.itibar += 2; oz.baslik = k.ad + " dağıtıldı"; }
        Duyur(OlayTur.Iyi, $"{k.ad} dağıtıldı; çevre yollar bir süre rahat edecek.", k.konum);
        for (int i = 0; i < 3; i++) if (DevletUzakligiNokta(i, k.konum) < 170) IliskiDegistir(i, 3);
    }

    float DevletUzakligiNokta(int devlet, Vector2 p)
    {
        float e = 1e9f;
        foreach (var y in d.yerlesimler) if (y.devlet == devlet) e = Mathf.Min(e, Uz(y.konum, p));
        return e;
    }

    /// <summary>Yenilen grubu haritadan kaldirir; lordsa bir sure sonra kucuk bir birlikle doner.</summary>
    void GrupYenildi(Grup g, int kazanan)
    {
        if (g.id == 0) return;
        if (kazanan == OYUNCU && g.ozel && g.tur == GrupTur.Lord) BayrakYaz("saldiriVardi", 1);
        g.silindi = true;
        if (g.tur == GrupTur.Lord)
        {
            var l = LordBul(g.lord);
            if (l != null)
            {
                l.grup = -1;
                l.yenilgi++;
                l.donus = d.saat + zar.A(72, 130);
                if (l.devlet < 3) d.devletler[l.devlet].yorgunluk = Mathf.Min(100, d.devletler[l.devlet].yorgunluk + 5);
                if (l.devlet < 3) HaberYaz(OlayTur.Savas, kazanan == OYUNCU ? $"{d.oyuncu.ad} {Dil.I(l.ad)} yendi."
                    : $"{l.ad} yenildi; dağılan adamlarını topluyor.", g.konum);
            }
            if (kazanan == OYUNCU) IliskiDegistir(g.devlet, -5);
        }
        else if (g.lord >= 0) { var l = LordBul(g.lord); if (l != null) l.grup = -1; }
        GorevGrupBitti(g, kazanan);
    }

    // ------------------------------------------------------------------------------------------ yenilgi
    void OyuncuKaybetti(Karsilasma k, SavasSonuc s, SavasOzet oz)
    {
        var o = d.oyuncu;
        var g = OyuncuGrup;
        o.kaybedilen++;
        bool cekildi = s.cekildi && k.tur != KarsilasmaTur.KaleSavunmasi && Say(g.askerler) > 0;
        MoralEtki(cekildi ? -5 : -9);
        ItibarVer(cekildi ? -1 : -2);
        oz.itibar = cekildi ? -1 : -2;
        int once = SayTum(g.askerler);
        bool artciVerildi = cekildi && s.sure > 0 && !s.otomatik;                     // sahada cekilenin artci kaybini savasin kendisi verdi
        float sag = artciVerildi ? 1 : cekildi ? .8f : new[] { .42f, .3f, .2f }[Zorluk], yar = artciVerildi ? .9f : cekildi ? .6f : new[] { .45f, .35f, .25f }[Zorluk];
        for (int i = g.askerler.Count - 1; i >= 0; i--)
        {
            var a = g.askerler[i];
            int t = a.Toplam, sg = Mathf.CeilToInt(a.saglam * sag - .001f), yr = Mathf.RoundToInt(a.yarali * yar);
            if (t > 0) a.xp *= (sg + yr) / (float)t;
            a.saglam = sg;
            a.yarali = yr;
        }
        Temizle(g.askerler);
        int kacan = once - SayTum(g.askerler);
        o.toplamKayip += kacan;
        // kazanan taraf yarasini sarar; kusatma ve yagma surer
        foreach (var q in onlarK) if (q.g != null && !q.g.silindi) { q.g.moral = Mathf.Min(90, q.g.moral + 8);
            if (q.g.lord >= 0 && LordBul(q.g.lord) is Lord l) l.zafer++; }
        foreach (int id in k.dostlar) { var q = GrupBul(id); if (q != null && !q.silindi) GrupYenildi(q, onlarK.Count > 0 && onlarK[0].g != null
            ? onlarK[0].g.devlet : HAYDUT); }
        var sv = SavasBulId(k.savas);
        if (sv != null) SavasDagit(sv);
        var dusman = GrupBul(k.dusmanGrup) ?? (k.dusmanlar.Count > 0 ? GrupBul(k.dusmanlar[0]) : null);
        if (k.tur == KarsilasmaTur.KusatmaHucumu) KusatmaBirak();
        if (g.durum == GrupDurum.Kusat) KusatmaBirak();
        bool kaleDustu = false;
        if ((k.tur == KarsilasmaTur.KaleSavunmasi || (k.tur == KarsilasmaTur.SavasaKatil && k.yerlesim >= 0
            && Dusman(OYUNCU, dusman != null ? dusman.devlet : OYUNCU))) && dusman != null)
        {
            var y = Yer(k.yerlesim);
            if (dusman.devlet != y.devlet) { kaleDustu = true; if (g.yerlesim == y.id) g.yerlesim = -1; Fethet(y, dusman.devlet, dusman); }
        }
        if (cekildi)
        {
            oz.baslik = "Geri çekildiniz";
            oz.metin = kacan > 0 ? $"Savaş alanını bıraktınız. {kacan} asker yolda kaldı." : "Savaş alanını düzenli biçimde bıraktınız.";
            if (!kaleDustu) Siyril(k);
            Bildir(OlayTur.Kotu, "Savaş alanından çekildiniz.", g.konum, "yenilgi");
            return;
        }
        // esaret: kese hafifler, bir sure sonra dost bir yerlesim yakininda birakilir
        int kayipAltin = Mathf.RoundToInt(o.altin * new[] { .15f, .28f, .38f }[Zorluk]);
        o.altin -= kayipAltin;
        oz.altin = -kayipAltin;
        oz.baslik = kaleDustu ? $"{Yer(k.yerlesim).ad} düştü" : "Yenilgi";
        oz.metin = $"Esir düştün. {kayipAltin} altın ve {kacan} asker kaybettin; birkaç sadık adamın seni bırakmadı.";
        Bildir(OlayTur.Kotu, "Yenildiniz.", g.konum, "yenilgi");
        g.yerlesim = -1;
        g.durum = GrupDurum.Savasta;                                                 // esirken kimse dokunmaz, emir almaz
        YolSil(g);
        double bas = d.saat, son = d.saat + zar.A(14, 24);
        while (d.saat < son && karsilasma == null) AltAdim(AZAMI_ADIM);
        var yer = SiginakBul(g.konum);
        g.durum = GrupDurum.Bekle;
        g.hedefTur = HedefTur.Yok;
        if (yer != null) g.konum = RastgeleNokta(yer.konum, 10, 14);
        // yeniden ayaga kalkma payi: adini duyan gonulluler ve koylulerin toplandigi birkac kurus
        int enAz = 5 + Mathf.Clamp((int)(o.itibar / 8), 0, 7), gelen = enAz - SayTum(g.askerler);
        if (gelen > 0) { Ekle(g.askerler, Askerler.Acemi(yer != null ? yer.kultur : o.kultur), gelen); oz.notlar.Add($"{gelen} gönüllü sancağına katıldı."); }
        if (o.altin < 150) { oz.notlar.Add($"Köylüler sana {150 - o.altin} altın topladı."); o.altin = 150; }
        o.can = Mathf.Max(o.can, .45f);
        g.moral = Mathf.Max(g.moral, 38);
        g.erzak = Mathf.Max(g.erzak, Mathf.Ceil(GunlukErzak(g) * 3));
        g.maasBorcu = 0;
        d.dokunulmaz = d.saat + 20;
        oz.notlar.Add($"{Dil.Sure(d.saat - bas)} sonra {(yer != null ? Dil.In(yer.ad) + " yakınında" : "bozkırda")} serbest bırakıldın.");
        Duyur(OlayTur.Kotu, $"{(yer != null ? Dil.In(yer.ad) + " yakınında" : "Yol kenarında")} serbest kaldın. Yeniden asker topla.", g.konum);
    }

    Yerlesim SiginakBul(Vector2 p)
    {
        Yerlesim s = null;
        float e = 1e9f;
        foreach (var y in d.yerlesimler)
        {
            if (!Girilir(y, out _)) continue;
            float m = Uz(y.konum, p) + (y.devlet == OYUNCU ? -60 : 0) + (y.tur == YerTur.Kale ? 15 : 0);
            if (m < e) { e = m; s = y; }
        }
        return s;
    }
}
