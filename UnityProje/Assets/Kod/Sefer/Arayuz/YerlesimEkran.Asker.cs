using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Yerlesim ekrani: gonullu toplama ve garnizon sekmeleri.</summary>
public partial class YerlesimEkran
{
    /// <summary>Icerik alaninin boyu (kenar paylari YerlesimEkran.cs'deki "icerik" ile ayni).</summary>
    static float AlanW => UI.TuvalBoy.x - 80;
    static float AlanH => UI.TuvalBoy.y - 215;

    class ToplaSatir : Liste.ISatir
    {
        public RectTransform R { get; set; }
        public RectTransform asker; public TextMeshProUGUI ad, alt, say, fiyat; public UI.Adim adim; public Button topla; public int i;
    }

    void AskerS()
    {
        const float w = 1180;
        var p = UI.P(icerik, 0, 0, w, AlanH, "panel", true);
        UI.Baslik(p.transform, "Gönüllüler", 24, 14, w - 48);
        UI.Y(p.transform, "Yeni gönüllüler her gün gelir. Zengin ve sana bağlı yerlerde daha ustaları bulunur.", 17.5f, w - 764, 18, 740, 28, TextAlignmentOptions.Right, UI.Soluk);
        Liste l = null;
        l = Liste.Kur(p.transform, 18, 66, w - 34, AlanH - 84, 92, (e, lw, h) =>
        {
            var z = Parca.Kart(e, lw, h);
            var s = new ToplaSatir { R = z.rectTransform };
            s.asker = Parca.Asker(s.R, null, 14, 11, 70);
            s.ad = UI.Y(s.R, "", 22, 100, 12, 320, 32, TextAlignmentOptions.Left, UI.Krem, true);
            s.alt = UI.Y(s.R, "", 17, 100, 47, 360, 26, TextAlignmentOptions.Left, UI.Soluk);
            s.say = UI.Y(s.R, "", 20, 460, 0, 110, h - 2, TextAlignmentOptions.Center, UI.Krem);
            s.fiyat = UI.Y(s.R, "", 20, 570, 0, 160, h - 2, TextAlignmentOptions.Center, UI.Altin, true);
            s.adim = UI.Adimlayici(s.R, 742, 24, 244, 44, 1, 1, 1, v => Fiyat(s));
            s.topla = UI.D(s.R, "Topla", lw - 134, 21, 120, 50, () => { var a = Y.havuz[s.i]; A.Yap(M.AskerTopla(yer, a.tip, s.adim.deger), "para"); }, DTur.Ana, 21);
            return s;
        }, (r, i) =>
        {
            var s = (ToplaSatir)r;
            s.i = i;
            var a = Y.havuz[i];
            var t = Askerler.Bul(a.tip);
            Parca.AskerKoy(s.asker, a.tip);
            s.ad.text = t.ad;
            s.alt.text = $"{Tanimlar.SinifAd[(int)t.sinif]} · {t.kademe}. kademe · günlük maaş {t.maas:0.#}";
            s.say.text = $"{a.saglam} <size=80%>{UI.B("kişi", UI.Soluk)}</size>";
            int top = 0;
            foreach (var q in M.G.askerler) top += q.Toplam;
            int f = M.IseAlimFiyat(yer, a.tip), n = Mathf.Min(a.saglam, Mathf.Min(M.AzamiAsker() - top, M.O.altin / Mathf.Max(1, f)));
            s.adim.enCok = Mathf.Max(1, n);
            s.adim.Koy(Mathf.Max(1, n), false);
            Fiyat(s);
            UI.Kosul(s.topla, n < 1 ? top >= M.AzamiAsker() ? "Asker sınırına ulaştın." : "Altının yetmiyor." : null);
        });
        l.Goster(Y.havuz.Count, "Bugün gönüllü yok. Birkaç gün sonra yine uğra.");
        // sag: ordunun durumu
        float x = w + 20;
        var o = UI.R(icerik, "ordu", Vector2.one, Vector2.zero, new Vector2(Mathf.Max(440, 0), 470));
        var op = UI.Resim(o, "panel", null, true, true).transform;
        UI.Baslik(op, "Ordun", 22, 14, 396);
        int say = 0;
        foreach (var q in M.G.askerler) say += q.Toplam;
        Parca.Satir(op, "Asker", $"{say} / {M.AzamiAsker()}", 22, 62, 396);
        UI.Cubuk(op, 22, 96, 396, 14, say >= M.AzamiAsker() ? UI.Kirmizi : UI.Mavi, say / Mathf.Max(1f, M.AzamiAsker()));
        Parca.Satir(op, "Günlük maaş", UI.Sayi(M.GunlukMaas(M.G)) + " altın", 22, 122, 396);
        Parca.Satir(op, "Erzak", $"{M.ErzakGun(M.G):0.#} gün", 22, 154, 396, M.ErzakGun(M.G) < 2 ? UI.Kirmizi : UI.Krem);
        var n_ = new int[6];
        foreach (var q in M.G.askerler) { int s = (int)Askerler.Bul(q.tip).sinif; if (s < 6) n_[s] += q.Toplam; }
        for (int i = 0; i < 6; i++)
        {
            float gy = 204 + i * 41;
            UI.Simge(op, Parca.SinifSimge((Sinif)i), 24, gy, 30, UI.Altin);
            UI.Y(op, Tanimlar.SinifAd[i], 18.5f, 66, gy, 150, 30, TextAlignmentOptions.Left, UI.Krem);
            UI.Cubuk(op, 218, gy + 9, 140, 12, UI.Altin, n_[i] / Mathf.Max(1f, say));
            UI.Y(op, n_[i].ToString(), 19, 364, gy, 54, 30, TextAlignmentOptions.Right, UI.Krem, true);
        }
    }

    void Fiyat(ToplaSatir s)
    {
        if (s.i >= Y.havuz.Count) return;
        int f = M.IseAlimFiyat(yer, Y.havuz[s.i].tip);
        s.fiyat.text = $"{UI.Sayi(f * s.adim.deger)}<size=74%>{UI.B($"  ({f} × {s.adim.deger})", UI.Soluk)}</size>";
    }

    // ---------------------------------------------------------------- garnizon
    class Sira : Liste.ISatir { public RectTransform R { get; set; } public RectTransform asker; public TextMeshProUGUI ad, alt, say; public Button b; public int i; }

    void GarnizonS()
    {
        float w = (AlanW - 24) / 2;
        int g = SeferMotoru.Say(Y.garnizon) + SeferMotoru.SayYarali(Y.garnizon), sin = M.GarnizonSiniri(yer);
        Taraf(0, w, "Ordun", $"{SeferMotoru.Say(M.G.askerler)} sağlam asker", M.G.askerler, true, sin - g);
        Taraf(w + 24, w, Y.ad + " garnizonu", $"{g} / {sin} asker · savunma gücü {M.SavunmaGucu(yer):0} · günlük maaş yarıdır", Y.garnizon, false, 999);
    }

    void Taraf(float x, float w, string ad, string alt, List<AskerYigin> l, bool ver, int yerKalan)
    {
        var p = UI.P(icerik, x, 0, w, AlanH, "panel", true);
        UI.Baslik(p.transform, ad, 24, 14, w - 48);
        UI.Y(p.transform, alt, 18, w - 524, 18, 500, 28, TextAlignmentOptions.Right, UI.Soluk);
        var li = Liste.Kur(p.transform, 18, 66, w - 34, AlanH - 84, 76, (e, lw, h) =>
        {
            var z = Parca.Kart(e, lw, h);
            var s = new Sira { R = z.rectTransform };
            s.asker = Parca.Asker(s.R, null, 12, 9, 58);
            s.ad = UI.Y(s.R, "", 21, 84, 8, lw - 330, 30, TextAlignmentOptions.Left, UI.Krem, true);
            s.alt = UI.Y(s.R, "", 16.5f, 84, 40, lw - 330, 24, TextAlignmentOptions.Left, UI.Soluk);
            s.say = UI.Y(s.R, "", 25, lw - 240, 0, 70, h - 2, TextAlignmentOptions.Right, UI.Krem, true);
            s.b = UI.D(s.R, ver ? "Bırak" : "Al", lw - 150, 14, 136, 48, () => Aktar(l[s.i], ver, yerKalan), DTur.Normal, 20, ver ? "ik_ileri" : "ik_geri");
            return s;
        }, (r, i) =>
        {
            var s = (Sira)r;
            s.i = i;
            var a = l[i];
            var t = Askerler.Bul(a.tip);
            Parca.AskerKoy(s.asker, a.tip);
            s.ad.text = t.ad;
            s.alt.text = $"{Tanimlar.SinifAd[(int)t.sinif]} · {t.kademe}. kademe" + (a.yarali > 0 ? $" · {UI.B(a.yarali + " yaralı", UI.Kirmizi)}" : "");
            s.say.text = a.saglam.ToString();
            UI.Kosul(s.b, a.saglam < 1 ? "Sağlam asker yok." : yerKalan < 1 ? "Garnizon dolu. Kışlayı büyüt." : null);
        });
        li.Goster(l.Count, ver ? "Ordunda asker kalmadı." : "Garnizon boş. Boş kale davetiyedir.");
    }

    void Aktar(AskerYigin a, bool ver, int kalan)
    {
        int top = 0;
        foreach (var q in M.G.askerler) top += q.Toplam;
        int n = ver ? Mathf.Min(a.saglam, kalan) : Mathf.Min(a.saglam, M.AzamiAsker() - top);
        if (n < 1) { A.Mesaj("Ordunda yer yok.", UI.Kirmizi); return; }
        string ad = Askerler.Bul(a.tip).ad;
        Kutu.SayiSor(ver ? "Garnizona bırak" : "Orduna al", $"Kaç {ad}?", 1, n, n, v => $"{v} {ad}", ver ? "Bırak" : "Al", v => A.Yap(ver ? M.GarnizonaVer(yer, a.tip, v) : M.GarnizondanAl(yer, a.tip, v), "kusan"));
    }
}
