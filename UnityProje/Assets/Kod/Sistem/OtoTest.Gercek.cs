using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Gercek sefer motoruyla kopru testi: yeni bir sefer kurulur, haritada gercek bir karsilasma acilir (haydut grubu, kamp, kale kusatmasi, turnuva),
/// savas 3B oynanir ve sonuc motora islenir. Ayni karsilasma OtoSavas ile de yuzlerce kez cozulup iki hesabin kazanma ve kayip oranlari karsilastirilir.
/// </summary>
public partial class OtoTest
{
    /// <summary>Karsilasma aninin kaydi: her tekrar buradan baslar.</summary>
    static string gercekDurum;
    static readonly List<float> biz3B = new List<float>(), onlar3B = new List<float>();
    static int kazanma3B, otoKosu;
    static float otoKazanma, otoBiz, otoOnlar;

    static bool Gercek => ad.StartsWith("gercek");

    static SavasGirdi GercekGirdi()
    {
        var m = gercekDurum == null ? KarsilasmaKur() : new SeferMotoru(Json.Oku<SeferDurum>(gercekDurum));
        if (ad.Contains("turnuva")) return m.bekleyenSavas;
        if (gercekDurum == null)
        {
            gercekDurum = Json.Yaz(m.d);
            OtoCoz();
            m = new SeferMotoru(Json.Oku<SeferDurum>(gercekDurum));
        }
        return m.KarsilasmaSec(KarsilasmaSecim.Savas);
    }

    // ---------------------------------------------------------------- karsilasmayi haritada kur
    static SeferMotoru KarsilasmaKur()
    {
        var d = SeferMotoru.YeniSefer(new YeniSeferSecim { ad = "Alp", kultur = Tam("k0", 0), zorluk = Tam("zorluk", 1), tohum = 1000 + Tam("tohum", 1) });
        var m = new SeferMotoru(d);
        for (int i = 0; i < 40 && m.karsilasma == null; i++) m.Adim(.5f);
        if (m.karsilasma != null) m.KarsilasmaSec(KarsilasmaSecim.GeriCekil);
        d.dokunulmaz = d.saat + 2000;
        int n = Tam("asker", 30);
        var g = m.OyuncuGrup;
        g.askerler.Clear();
        foreach (var (tip, pay) in new[] { ("a_piyade", .3f), ("a_agir", .15f), ("a_mizrak", .2f), ("a_okcu", .2f), ("a_atli", .15f) }) SeferMotoru.Ekle(g.askerler, tip, Mathf.Max(1, Mathf.RoundToInt(n * pay)));
        g.erzak = 500;
        d.oyuncu.altin = 5000;
        d.oyuncu.can = 1;
        if (ad.Contains("kamp")) KampaGit(m);
        else if (ad.Contains("kusatma")) KaleyiKusat(m);
        else if (ad.Contains("turnuva")) TurnuvayaGir(m);
        else GrubaSaldir(m);
        return m;
    }

    static void Bekle(SeferMotoru m, float adim, int azami)
    {
        for (int i = 0; i < azami && m.karsilasma == null; i++) m.Adim(adim);
    }

    /// <summary>En yakin haydut grubu, bizim gucumuzun -oran1 kati olacak kadar buyutulur ve ustune gidilir.</summary>
    static void GrubaSaldir(SeferMotoru m)
    {
        var g = m.OyuncuGrup;
        var h = m.d.gruplar.Where(q => !q.silindi && q.tur == GrupTur.Haydut && q.yerlesim < 0).OrderBy(q => (q.konum - g.konum).sqrMagnitude).First();
        float hedef = SeferMotoru.Guc(g.askerler) * Ondalik("oran1", 1);
        h.askerler.Clear();
        var tarif = new[] { ("h_haydut", .35f), ("h_serseri", .2f), ("h_kazikli", .15f), ("h_pusucu", .15f), ("h_yamak", .15f) };
        for (int n = 1; n < 400 && SeferMotoru.Guc(h.askerler) < hedef; n++)
        {
            h.askerler.Clear();
            foreach (var (tip, pay) in tarif) SeferMotoru.Ekle(h.askerler, tip, Mathf.Max(1, Mathf.RoundToInt(n * pay)));
        }
        g.konum = h.konum + new Vector2(2.5f, 0);
        m.GitGrup(h.id);
        Bekle(m, .05f, 400);
    }

    static void KampaGit(SeferMotoru m)
    {
        var k = m.d.kamplar.First(q => q.aktif);
        m.OyuncuGrup.konum = k.konum + new Vector2(3, 0);
        m.GitKamp(k.id);
        Bekle(m, .05f, 400);
    }

    static void KaleyiKusat(SeferMotoru m)
    {
        var y = m.d.yerlesimler.First(q => q.tur == YerTur.Kale && q.devlet != SeferMotoru.OYUNCU && q.kusatan < 0 && q.kultur == Tam("k1", 1));
        m.OyuncuGrup.konum = y.konum + new Vector2(4, 0);
        var c = m.KusatmaBaslat(y.id);
        if (!c.ok) Debug.LogError("kusatma baslamadi: " + c.mesaj);
        for (int i = 0; i < 4000 && y.kusatmaAsama < Tam("asama", 1); i++)
        {
            m.Adim(.1f);
            if (m.karsilasma != null) m.KarsilasmaSec(KarsilasmaSecim.Otomatik);
        }
        c = m.KusatmaHucum();
        if (!c.ok) Debug.LogError("hucum olmadi: " + c.mesaj);
    }

    static void TurnuvayaGir(SeferMotoru m)
    {
        var y = m.d.yerlesimler.First(q => q.tur == YerTur.Sehir && q.kultur == 0);
        m.OyuncuGrup.konum = y.konum;
        var c = m.YerlesimeGir(y.id);
        if (!c.ok) Debug.LogError("sehre girilemedi: " + c.mesaj);
        y.turnuvaT = m.d.saat - 1;
        c = m.TurnuvaGir(y.id, 50);
        if (!c.ok) Debug.LogError("turnuva acilmadi: " + c.mesaj);
    }

    // ---------------------------------------------------------------- OtoSavas ile ayni karsilasma
    static void OtoCoz()
    {
        otoKosu = 200;
        for (int i = 0; i < otoKosu; i++)
        {
            var d = Json.Oku<SeferDurum>(gercekDurum);
            d.rastgele = (ulong)(i + 1) * 104729UL;
            var m = new SeferMotoru(d);
            m.KarsilasmaSec(KarsilasmaSecim.Otomatik);
            var o = m.sonOzet;
            if (o.kazandi) otoKazanma++;
            otoBiz += KayipOrani(o.bizim);
            otoOnlar += KayipOrani(o.onlarin);
        }
        otoKazanma /= otoKosu;
        otoBiz /= otoKosu;
        otoOnlar /= otoKosu;
    }

    static float KayipOrani(Dictionary<string, KayipT> k)
    {
        float g = 0;
        float d = 0;
        foreach (var e in k.Values)
        {
            g += e.giren;
            d += e.olen + e.yarali;
        }
        return g > 0 ? d / g : 0;
    }

    // ---------------------------------------------------------------- savas bitti: motora isle
    /// <summary>true: siradaki savas acildi (turnuva turu ya da tekrar).</summary>
    bool GercekBitir(Savas s)
    {
        var m = SeferMotoru.I;
        var g = MacAyar.I.sefer;
        var r = SavasKopru.Topla(s);
        var once = m.OyuncuGrup.askerler.ToDictionary(a => a.tip, a => a.Toplam);
        int altin = m.d.oyuncu.altin;
        int kutu = m.d.acikKarsilasma != null ? m.d.acikKarsilasma.dostlar.Count : 0;
        var oz = m.SavasBitti(r);
        T("motor sonucu isledi", oz != null && oz.kazandi == r.kazandi && m.d.acikKarsilasma == null, oz == null ? "ozet yok" : $"{oz.baslik}: {oz.metin} altin {oz.altin} xp {oz.xp:F0}");
        if (g.tur == SavasTur.Turnuva)
        {
            bool devam = r.kazandi && g.turnuvaTur < 3;
            T($"turnuva {g.turnuvaTur}. tur", m.bekleyenSavas != null == devam && (!devam || m.bekleyenSavas.turnuvaTur == g.turnuvaTur + 1), $"rakip {s.ordular[1].komutan.ad} beceri {s.ordular[1].komutan.birim.beceri:F2} kazandi {r.kazandi}");
            return SavasKopru.SiradakiSavas();
        }
        if (r.kazandi && kutu == 0)
        {
            string fark = "";
            foreach (var e in once)
            {
                r.kayip[0].TryGetValue(e.Key, out var k);
                int simdi = m.OyuncuGrup.askerler.Where(a => a.tip == e.Key).Sum(a => a.Toplam);
                if (simdi != e.Value - (k?.olen ?? 0)) fark += $" {e.Key}: {e.Value} -> {simdi} olen {k?.olen}";
            }
            T("oyuncunun ordusu tam olarak olenler kadar azaldi", fark == "", fark);
            T("ganimet altini islendi", m.d.oyuncu.altin == altin + oz.altin, $"{altin} -> {m.d.oyuncu.altin}");
        }
        if (r.kazandi) kazanma3B++;
        biz3B.Add(KayipOrani(r.kayip[0]));
        onlar3B.Add(KayipOrani(r.kayip[1]));
        return false;
    }

    static void GercekOzet()
    {
        int n = biz3B.Count;
        if (n == 0) return;
        Debug.Log($"TEST KARSILASTIRMA {ad} | 3B {n} savas: kazanma %{kazanma3B * 100f / n:F0} bizim kayip %{biz3B.Average() * 100:F0} onlarin %{onlar3B.Average() * 100:F0} | OtoSavas {otoKosu}: kazanma %{otoKazanma * 100:F0} bizim kayip %{otoBiz * 100:F0} onlarin %{otoOnlar * 100:F0}");
    }
}
