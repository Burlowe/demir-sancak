using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Kontroller penceresi: savas ve harita tuslari, yeniden atama, cakisma cozumu ve varsayilana donus.</summary>
public static class KontrolPanel
{
    static int sekme;
    public static void TestSekme(int i) => sekme = i;

    static readonly (string baslik, Tus[] l)[] Savas =
    {
        ("Hareket", new[] { Tus.Ileri, Tus.Geri, Tus.Sol, Tus.Sag, Tus.Kos, Tus.Yavas, Tus.Zipla, Tus.Etkilesim, Tus.AtCagir, Tus.Omuz }),
        ("Dövüş", new[] { Tus.Tekme, Tus.Nara, Tus.KarTopu, Tus.Silah1, Tus.Silah2, Tus.Silah3, Tus.Silah4, Tus.Istatistik, Tus.Komuta }),
        ("Emirler", new[] { Tus.Takip, Tus.Hucum, Tus.Koru, Tus.Ilerle, Tus.Cekil, Tus.Ates, Tus.DuzenSaf, Tus.DuzenKalkan, Tus.DuzenKama, Tus.DuzenGenis }),
        ("Birlik seçimi", new[] { Tus.Birlik1, Tus.Birlik2, Tus.Birlik3, Tus.Birlik4, Tus.Birlik5, Tus.BirlikHepsi })
    };
    static readonly (string baslik, Tus[] l)[] Harita =
    {
        ("Zaman", new[] { Tus.HaritaDur, Tus.Hiz1, Tus.Hiz2, Tus.Hiz3 }),
        ("Ekranlar", new[] { Tus.Envanter, Tus.Ordu, Tus.Karakter, Tus.Gorevler, Tus.Krallik, Tus.HizliKayit }),
        ("Kamera", new[] { Tus.HaritaSolaDon, Tus.HaritaSagaDon, Tus.HaritaOdak })
    };
    static readonly (string, string)[] FareSavas = { ("Fare", "Kamera ve vuruş yönü"), ("Sol tuş", "Basılı tut: hazırla · bırak: vur, at"), ("Sağ tuş", "Yönlü savunma · yayda nişan"), ("Tekerlek", "Silah değiştir"), ("Esc", "Duraklat"), ("Enter", "Savaşı başlat") };
    static readonly (string, string)[] FareHarita = { ("Sol tuş", "Git, seç"), ("Tekerlek", "Yakınlaş, uzaklaş"), ("Sağ tuş", "Sürükle: kamerayı çevir"), ("Orta tuş", "Sürükle: haritayı kaydır"), ("Hareket", "Savaştaki yön tuşlarıyla kaydır"), ("Esc", "Duraklat, ekranı kapat") };

    public static GameObject Ac(Transform e, Action kapat)
    {
        var p = Pencere.Ac(e, "Kontroller", 1640, 960, kapat, .55f);
        Kur(p, kapat);
        return p.kok;
    }

    static void Kur(Pencere p, Action kapat)
    {
        UI.Temizle(p.ic);
        UI.Sekmeler(p.ic, new[] { "Savaş", "Sefer haritası" }, new[] { "ik_guc", "ik_harita" }, sekme, 6, 0, 250, 52, i => { sekme = i; Kur(p, kapat); });
        UI.Y(p.ic, "Değiştirmek için tuşun üstüne tıkla, sonra yeni tuşa bas.", 18.5f, p.W - 640, 10, 620, 32, TextAlignmentOptions.Right, UI.Soluk);
        var pn = UI.P(p.ic, 0, 50, p.W, p.H - 50 - 74);
        var t = pn.transform;
        var grup = sekme == 0 ? Savas : Harita;
        const int SUT = 4;
        float cw = (p.W - 48 - (SUT - 1) * 24) / SUT;
        for (int g = 0; g < grup.Length; g++)
        {
            float x = 24 + g * (cw + 24), y = 18;
            UI.Baslik(t, grup[g].baslik, x, y, cw);
            y += 46;
            foreach (var q in grup[g].l) { Satir(t, q, x, y, cw, p, kapat); y += 47; }
        }
        // sabit fare tuslari
        var f = sekme == 0 ? FareSavas : FareHarita;
        float fx = 24 + 3 * (cw + 24), fy = sekme == 0 ? 364 : 18, fw = cw;
        UI.Baslik(t, "Fare ve sabit tuşlar", fx, fy, fw);
        for (int i = 0; i < f.Length; i++)
        {
            UI.Y(t, f[i].Item1, 18, fx, fy + 46 + i * 38, 92, 34, TextAlignmentOptions.Left, UI.Altin, true);
            UI.Y(t, f[i].Item2, 17.5f, fx + 98, fy + 46 + i * 38, fw - 98, 34, TextAlignmentOptions.Left, UI.Krem);
        }
        if (sekme == 0) UI.Y(t, "Saldırıya basmadan hemen önce fareyi oynattığın yön vuruşun yönüdür. Rakibin vuruşunu geldiği yönde karşıla; tam zamanında savunursan karşı saldırın hızlanır.", 18, 24, p.H - 50 - 74 - 84, (cw + 24) * 3 - 24, 60, TextAlignmentOptions.Left, UI.Soluk);
        UI.D(p.ic, "Varsayılana dön", 0, p.H - 60, 280, 58, () => Kutu.Onay("Varsayılan tuşlar", "Bütün tuş atamaları ilk hâline dönecek.", "Sıfırla", () => { TusAyar.Sifirla(); if (p.kok) Kur(p, kapat); }), DTur.Normal, 21);
        UI.D(p.ic, "Tamam", p.W / 2 - 150, p.H - 60, 300, 58, () => kapat(), DTur.Ana);
    }

    static void Satir(Transform t, Tus q, float x, float y, float w, Pencere p, Action kapat)
    {
        string ad = TusAyar.Ad[(int)q].Replace("Emir: ", "").Replace("Harita: ", "");
        ad = UI.Buyuk(ad.Substring(0, 1)) + ad.Substring(1);
        UI.Y(t, ad, 19, x, y, w - 128, 40, TextAlignmentOptions.Left, UI.Krem);
        bool degisik = TusAyar.Al(q) != TusAyar.Varsayilan(q);
        var b = UI.D(t, TusAyar.Yazi(q), x + w - 122, y, 122, 40, null, DTur.Normal, 18);
        b.name = "dugme tus " + q;
        var yz = b.GetComponentInChildren<TextMeshProUGUI>();
        if (degisik) yz.color = UI.Altin;
        b.onClick.AddListener(() =>
        {
            UI.Secili(b, true);
            yz.text = "...";
            TusYakala.Bekle(b.gameObject, k =>
            {
                if (k == UnityEngine.InputSystem.Key.None) { if (p.kok) Kur(p, kapat); return; }
                var c = TusAyar.Cakisan(q, k);
                if (c == null) { TusAyar.Koy(q, k); Ses.Cal2("tik", .6f); if (p.kok) Kur(p, kapat); return; }
                Kutu.Onay("Tuş kullanımda", $"{TusAyar.Yazi(k)} tuşu şu an \"{TusAyar.Ad[(int)c.Value]}\" için kullanılıyor. İki işin tuşları yer değiştirsin mi?", "Yer değiştir", () => { TusAyar.Takas(q, c.Value); if (p.kok) Kur(p, kapat); }, "Vazgeç", false, () => { if (p.kok) Kur(p, kapat); });
            });
        });
    }
}
