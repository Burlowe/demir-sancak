using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Savas arayuzu: istatistik (basili), duraklatma ve savas sonucu ekranlari.</summary>
public partial class SavasArayuz
{
    Pencere istatP, duraklatP, sonucP;
    GameObject altP;

    // ---------------------------------------------------------------- istatistik
    void Istatistik(bool ac)
    {
        if (!ac)
        {
            if (istatP != null) { istatP.Kapat(); istatP = null; }
            return;
        }
        if (istatP != null) return;
        istatP = Pencere.Ac(kok, "Savaş durumu", 1320, 760, null, .25f, false);
        Tablolar(istatP.ic, 0, istatP.W, istatP.H - 150, false);
        Kahramanlik(istatP.ic, 0, istatP.H - 138, istatP.W, 138);
    }

    struct Sat { public string ad; public Sprite s; public int giren, dusen, kacan, devirdi; public Sinif? sinif; public string tip; }

    /// <summary>Seferde asker turune, hizli savasta sinifa gore satirlar.</summary>
    List<Sat> Satirlar(int t, bool sonuc)
    {
        var o = sv.ordular[t];
        var l = new List<Sat>();
        if (sonuc && sv.ayar.sefer != null)
        {
            var k_ = SavasKopru.Topla(sv).kayip[t];
            foreach (var q in k_.OrderByDescending(z => Askerler.Bul(z.Key)?.guc ?? 0))
            {
                var a = Askerler.Bul(q.Key);
                if (a != null) l.Add(new Sat { ad = a.ad, tip = q.Key, giren = q.Value.giren, dusen = q.Value.olen + q.Value.yarali, kacan = q.Value.kacan, devirdi = q.Value.devirdigi });
            }
            if (l.Count > 0) return l;
        }
        for (int s = 0; s < 8; s++)
            if (o.basS[s] > 0) l.Add(new Sat { ad = Tanimlar.SinifAd[s], sinif = (Sinif)s, giren = o.basS[s], dusen = o.olenS[s], devirdi = o.oldurenS[s] });
        return l;
    }

    void Tablolar(Transform e, float y, float w, float h, bool sonuc)
    {
        float tw = (w - 24) / 2;
        for (int t = 0; t < 2; t++)
        {
            var o = sv.ordular[t];
            var p = UI.P(e, t * (tw + 24), y, tw, h).transform;
            Parca.Arma(p, SavasVeri.Sancak(sv, t), 20, 14, 60);
            UI.Y(p, SavasVeri.Ad(sv, t), 24, 94, 14, tw - 220, 34, TextAlignmentOptions.Left, UI.Altin, true);
            UI.Y(p, t == 0 ? "Bizim ordu" : "Düşman", 17, 94, 48, tw - 220, 24, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(p, $"{o.Kalan}<size=66%>{UI.B(" / " + o.bas, UI.Soluk)}</size>", 34, tw - 170, 16, 150, 48, TextAlignmentOptions.Right, UI.Krem, true);
            float[] kx = { tw - 324, tw - 238, tw - 118 };
            string[] kb = { "Giren", "Düşen", "Devirdiği" };
            float ky = 88;
            for (int i = 0; i < 3; i++) UI.Y(p, kb[i], 16.5f, kx[i] - 8, ky, i == 2 ? 104 : 84, 26, TextAlignmentOptions.Right, UI.Soluk);
            UI.Resim(UI.K(p, "cizgi", 20, ky + 28, tw - 40, 1.5f), null, new Color(.72f, .56f, .30f, .4f));
            var l = Satirlar(t, sonuc);
            float sat = Mathf.Min(37, (h - ky - 36 - 44) / Mathf.Max(1, l.Count));
            int azami = Mathf.Max(1, Mathf.FloorToInt((h - ky - 36 - 44) / 26));
            if (l.Count > azami) l = l.Take(azami).ToList();
            float yy = ky + 34;
            foreach (var q in l)
            {
                string sm = q.sinif != null ? Parca.SinifSimge(q.sinif.Value) : Parca.SinifSimge(Askerler.Bul(q.tip).sinif);
                UI.Simge(p, sm, 22, yy + (sat - 24) / 2, 24, UI.Altin);
                UI.Y(p, q.ad, 19, 56, yy, tw - 390, sat, TextAlignmentOptions.Left, UI.Krem);
                UI.Y(p, q.giren.ToString(), 19, kx[0], yy, 76, sat, TextAlignmentOptions.Right);
                UI.Y(p, q.dusen == 0 ? "–" : q.dusen.ToString(), 19, kx[1], yy, 76, sat, TextAlignmentOptions.Right, q.dusen > 0 && t == 0 ? UI.Kirmizi : UI.Krem);
                UI.Y(p, q.devirdi == 0 ? "–" : q.devirdi.ToString(), 19, kx[2], yy, 96, sat, TextAlignmentOptions.Right, q.devirdi > 0 && t == 0 ? UI.Yesil : UI.Krem);
                yy += sat;
            }
            string kac = o.kacan > 0 ? $"  ({o.kacan} kaçtı)" : "";
            UI.Y(p, "Toplam" + kac, 20, 22, h - 42, tw - 360, 32, TextAlignmentOptions.Left, UI.Altin, true);
            UI.Y(p, o.bas.ToString(), 20, kx[0], h - 42, 76, 32, TextAlignmentOptions.Right, UI.Altin, true);
            UI.Y(p, o.olen.ToString(), 20, kx[1], h - 42, 76, 32, TextAlignmentOptions.Right, UI.Altin, true);
            UI.Y(p, o.oldurenS.Sum().ToString(), 20, kx[2], h - 42, 96, 32, TextAlignmentOptions.Right, UI.Altin, true);
        }
    }

    void Kahramanlik(Transform e, float x, float y, float w, float h)
    {
        var p = UI.P(e, x, y, w, h).transform;
        var o = sv.oyuncu;
        UI.Baslik(p, "Senin savaşın", 24, 10, w - 48, 21);
        var l = new (string, string)[]
        {
            ("Devirdiğin", o.oldurme.ToString()), ("Verdiğin hasar", UI.Sayi(o.verilenHasar)), ("Aldığın hasar", UI.Sayi(o.alinanHasar)),
            ("İsabet", o.atis > 0 ? $"%{Mathf.Min(100, o.isabet * 100 / o.atis)}  ({o.isabet}/{o.atis})" : "–"), ("Kusursuz savunma", sv.engelTam.ToString()), ("En uzun atış", sv.enUzunAtis > 0 ? $"{sv.enUzunAtis:0} m" : "–")
        };
        float cw = (w - 48) / 3;
        for (int i = 0; i < 6; i++) Parca.Satir(p, l[i].Item1, l[i].Item2, 24 + i % 3 * cw, 52 + i / 3 * 34, cw - 40, null, 19);
    }

    // ---------------------------------------------------------------- duraklat
    public void Duraklat(bool ac)
    {
        if (altP)
        {
            Destroy(altP);
            altP = null;
            if (duraklatP != null) duraklatP.kok.SetActive(true);
            if (ac) return;
        }
        k.duraklat = ac;
        Time.timeScale = ac ? 0 : 1;
        AudioListener.pause = ac;
        OyuncuKontrol.Imlec(!ac);
        if (duraklatP != null) { duraklatP.Kapat(); duraklatP = null; }
        if (!ac) return;
        bool sef = sv.ayar.sefer != null;
        var l = new List<(string, string, Action)>
        {
            ("Devam et", "ik_hiz1", () => Duraklat(false)), ("Ayarlar", "ik_ayar", () => AltAc(AyarPanel.Ayar)), ("Kontroller", "ik_kunye", () => AltAc(AyarPanel.Kontrol)),
        };
        if (!sef) l.Add(("Savaşı yeniden başlat", "ik_saat", () => Kutu.Onay("Yeniden başlat", "Bu savaş baştan başlayacak.", "Baştan başla", Oyun.YenidenBasla)));
        l.Add(("Savaştan çekil", "emir_cekil", () => Kutu.Onay("Savaştan çekil", sef ? "Çekilirsen savaş kaybedilir; ordunun bir kısmı artçıda düşer." : "Çekilirsen savaş kaybedilir.", "Çekil", () =>
        {
            Duraklat(false);
            if (sv.asama == Savas.Asama.Kurulum && !sef) { Oyun.Menu(); return; }
            var m = typeof(Savas).GetMethod("Cekil");
            if (m != null && m.GetParameters().Length == 0) m.Invoke(sv, null);
            else sv.Bitir(false, "Savaş alanını terk ettin.");
        }, "Vazgeç", true)));
        if (!sef) l.Add(("Ana menü", "ik_geri", () => Kutu.Onay("Ana menü", "Bu savaş yarıda kalacak.", "Menüye dön", () => Oyun.Menu())));
        duraklatP = Pencere.Ac(kok, "Duraklatıldı", 560, 112 + l.Count * 76 + 20, () => Duraklat(false), .55f);
        for (int i = 0; i < l.Count; i++) { int q = i; UI.D(duraklatP.ic, l[i].Item1, 30, 8 + i * 76, duraklatP.W - 60, 66, () => l[q].Item3(), i == 0 ? DTur.AnaListe : DTur.Liste, 24, l[i].Item2); }
    }

    void AltAc(Func<Transform, Action, GameObject> f)
    {
        duraklatP.kok.SetActive(false);
        altP = f(kok, () => { if (altP) Destroy(altP); altP = null; if (duraklatP != null) duraklatP.kok.SetActive(true); });
    }

    // ---------------------------------------------------------------- sonuc
    void Sonuc()
    {
        sonucAcik = true;
        Istatistik(false);
        hud.gameObject.SetActive(false);
        yaraI.enabled = false;
        OyuncuKontrol.Imlec(false);
        bool sef = sv.ayar.sefer != null, kz = sv.kazandi;
        Ses.Muzik(kz ? "muzik_zafer" : "muzik_yenilgi", .6f);
        sonucP = Pencere.Ac(kok, kz ? "Zafer" : "Yenilgi", 1480, 940, null, .62f);
        var e = sonucP.ic;
        float w = sonucP.W, h = sonucP.H;
        if (sonucP.baslik) { sonucP.baslik.color = kz ? UI.Altin : UI.Kirmizi; sonucP.baslik.fontSizeMax = 34; }
        int sn = (int)sv.sure;
        UI.Y(e, sv.bitisNeden, 26, 0, 0, w, 38, TextAlignmentOptions.Center, UI.Krem, true);
        UI.Y(e, $"{(sef && !string.IsNullOrEmpty(sv.ayar.sefer.baslik) ? sv.ayar.sefer.baslik + "  ·  " : "")}Süre {sn / 60}:{sn % 60:00}", 19, 0, 38, w, 28, TextAlignmentOptions.Center, UI.Soluk);
        float th = h - 78 - 236;
        Tablolar(e, 76, w, th, true);

        // gunun askeri
        float y = 76 + th + 12;
        var en = sv.hepsi.Where(s => s && !s.oyuncu).OrderByDescending(s => s.oldurme).FirstOrDefault();
        const float gw = 420;
        Kahramanlik(e, 0, y, w - gw - 16, 138);
        var g = UI.Yaprak(e, w - gw, y, gw, 138);
        UI.Y(g, "Günün askeri", 19, 36, 18, gw - 72, 28, TextAlignmentOptions.Center, UI.MurekkepSoluk);
        if (en && en.oldurme > 0)
        {
            UI.Y(g, en.ad, 25, 36, 44, gw - 72, 36, TextAlignmentOptions.Center, UI.MurekkepKirmizi, true);
            UI.Y(g, $"{SavasVeri.Ad(sv, en.takim)} · {en.oldurme} kişi devirdi", 18, 36, 80, gw - 72, 28, TextAlignmentOptions.Center, UI.Murekkep);
        }
        else UI.Y(g, "Bugün kimse öne çıkmadı", 20, 36, 54, gw - 72, 34, TextAlignmentOptions.Center, UI.Murekkep);

        float by = h - 60;
        if (sef) UI.D(e, "Haritaya dön", w / 2 - 200, by, 400, 60, SavasKopru.HaritayaDon, DTur.Ana, 26, "ik_harita");
        else
        {
            bool kar = SavasVeri.KarTopuMod(sv);
            UI.D(e, "Yeniden savaş", w / 2 - 516, by, 330, 60, Oyun.YenidenBasla, DTur.Ana, 24, kar ? "ik_kar_topu" : "ik_guc");
            UI.D(e, "Hazırlığa dön", w / 2 - 165, by, 330, 60, () => Oyun.Menu(true), DTur.Normal, 24, "ik_ayar");
            UI.D(e, "Ana menü", w / 2 + 186, by, 330, 60, () => Oyun.Menu(), DTur.Normal, 24, "ik_geri");
        }
    }

    /// <summary>Test: sonuc ekranini hemen acar.</summary>
    public void SonucGoster() { if (!sonucAcik) Sonuc(); }
}
