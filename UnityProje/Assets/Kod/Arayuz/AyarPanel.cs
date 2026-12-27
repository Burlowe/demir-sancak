using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ayarlar penceresi (goruntu, ses, oynanis). Ana menu, sefer ve savas ortak kullanir. Kontroller icin bkz. KontrolPanel.</summary>
public static class AyarPanel
{
    static int sekme;
    public static void TestSekme(int i) => sekme = i;
    static readonly string[] Sek = { "Görüntü", "Ses", "Oynanış" };
    static readonly string[] SekS = { "ik_gun", "ik_nara", "ik_guc" };

    public static GameObject Kontrol(Transform e, Action kapat) => KontrolPanel.Ac(e, kapat);

    public static GameObject Ayar(Transform e, Action kapat)
    {
        var p = Pencere.Ac(e, "Ayarlar", 1180, 900, kapat, .55f);
        Kur(p, kapat);
        return p.kok;
    }

    /// <summary>Ayarlar sinifinda bulunabilecek (cevre gorevinin ekledigi) tamsayi secenegi; yoksa null.</summary>
    static (FieldInfo alan, string[] ad)? Secenek(string alan, string adlar)
    {
        var f = typeof(Ayarlar).GetField(alan, BindingFlags.Public | BindingFlags.Static);
        var a = typeof(Ayarlar).GetField(adlar, BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string[];
        return f != null && a != null && f.FieldType == typeof(int) ? (f, a) : ((FieldInfo, string[])?)null;
    }

    static void Kur(Pencere p, Action kapat)
    {
        UI.Temizle(p.ic);
        UI.Sekmeler(p.ic, Sek, SekS, sekme, 6, 0, 230, 52, i => { sekme = i; Kur(p, kapat); });
        var pn = UI.P(p.ic, 0, 50, p.W, p.H - 50 - 74);
        var t = pn.transform;
        float w = p.W - 72, y = 26;
        const float x = 36, sat = 54;

        void Etiket(string ad, string ip) { var q = UI.Y(t, ad, 21, x, y, 380, 40); if (ip != null) IpucuBag.Bagla(q.gameObject, () => ip); }
        void S(string ad, float mn, float mx, float d, Action<float> f, Func<float, string> g, string ip = null)
        {
            Etiket(ad, ip);
            var v_ = UI.Y(t, g(d), 21, x + w - 120, y, 120, 40, TextAlignmentOptions.Right, UI.Altin, true);
            UI.Surgu(t, x + 400, y + 3, w - 400 - 140, mn, mx, d, v => { f(v); v_.text = g(v); Ayarlar.Uygula(); Ayarlar.Yaz(); });
            y += sat;
        }
        void B(string ad, bool d, Action<bool> f, string ip = null, bool ekran = false)
        {
            Etiket(ad, ip);
            UI.Onay(t, "", x + 400, y + 2, 60, d, v => { f(v); Ayarlar.Uygula(ekran); Ayarlar.Yaz(); }).name = "onay " + ad;
            y += sat;
        }
        void Sec(string ad, string[] l, int d, Action<int> f, string ip = null)
        {
            Etiket(ad, ip);
            float bw = (w - 400 - (l.Length - 1) * 8) / l.Length;
            UI.Secenek(t, l, d, x + 400, y, bw, 42, 8, i => { f(i); Ayarlar.Uygula(); Ayarlar.Yaz(); }, 18);
            y += sat;
        }
        string Yz(float v) => $"%{v * 100:0}";

        if (sekme == 0)
        {
            Sec("Grafik kalitesi", Ayarlar.GrafikAd, Ayarlar.grafik, i => { Ayarlar.grafik = i; Ayarlar.Uygula(); Kur(p, kapat); }, "Hazır düzey: aşağıdaki bütün seçenekleri birden değiştirir.");
            S("Görüntü ölçeği", .5f, 1, Ayarlar.goruntuOlcek, v => Ayarlar.goruntuOlcek = v, Yz, "Oyunun iç çözünürlüğü. 4K ekranda %70–80 akıcılığı çok artırır, görüntü yükseltilerek toparlanır.");
            foreach (var (ad, alan, adlar, ip) in new[]
            {
                ("Yükseltici", "yukseltici", "YukselticiAd", "Ölçek %100'ün altındayken görüntüyü toparlayan yöntem."),
                ("Gölgeler", "golge", "GolgeAd", "Kalabalık savaşta en çok yük getiren ayarlardan biri."), ("Çimen", "cim", "CimAd", (string)null), ("Model ayrıntısı", "model", "ModelAd", "Askerlerin ne kadar uzaktan ayrıntılı çizileceği."),
                ("Kenar yumuşatma", "kenar", "KenarAd", null), ("Ortam gölgesi", "ao", "AoAd", null), ("Efektler", "efekt", "EfektAd", null)
            })
            {
                var s = Secenek(alan, adlar);
                if (s == null) continue;
                var q = s.Value;
                Sec(ad, q.ad, (int)q.alan.GetValue(null), i =>
                {
                    q.alan.SetValue(null, i);
                    typeof(Ayarlar).GetMethod("OzelYap", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
                    Kur(p, kapat);                                   // hazir duzey isareti kalkar
                }, ip);
            }
            B("Tam ekran", Ayarlar.tamEkran, v => Ayarlar.tamEkran = v, null, true);
            B("Dikey eşitleme", Ayarlar.vsync, v => Ayarlar.vsync = v, "Yırtılmayı önler; kare hızını ekran hızına bağlar.");
        }
        else if (sekme == 1)
        {
            S("Genel ses", 0, 1, Ayarlar.sesGenel, v => Ayarlar.sesGenel = v, Yz);
            S("Müzik", 0, 1, Ayarlar.sesMuzik, v => Ayarlar.sesMuzik = v, Yz);
            S("Efektler", 0, 1, Ayarlar.sesEfekt, v => Ayarlar.sesEfekt = v, Yz);
        }
        else
        {
            S("Fare hassasiyeti", .2f, 3, Ayarlar.fare, v => Ayarlar.fare = v, v => v.ToString("0.00", UI.Tr));
            B("Fare Y eksenini ters çevir", Ayarlar.tersY, v => Ayarlar.tersY = v);
            B("Savunma yardımı", Ayarlar.savunYardim, v => Ayarlar.savunYardim = v, "Açıkken sağ tuşla savunurken yönü oyun seçer. Kapatırsan yön tamamen sana kalır.");
            B("Kamera sarsıntısı", Ayarlar.sarsinti, v => Ayarlar.sarsinti = v);
            B("Ordu komutları ipucu", KomutIpucu.Acik, v => KomutIpucu.Acik = v, "Savaşta birlik kartlarının altında emir tuşlarını küçük bir panelde gösterir.");
            UI.Resim(UI.K(t, "cizgi", x, y + 6, w, 1.5f), null, new Color(.72f, .56f, .30f, .4f));
            y += 22;
            B("Yılbaşı teması", Yilbasi.Acik, v => Yilbasi.Acik = v, "Kar örtüsü, süslemeler ve kar topu.");
            UI.Simge(t, "ik_kar", x + 460, y - sat + 4, 32, UI.Mavi);
            UI.Y(t, "Kar, süslemeler ve kar topu. Değişiklik bir sonraki sahnede görünür: menüye dön ya da savaşa gir.", 18, x, y - 6, w, 32, TextAlignmentOptions.Left, UI.Soluk);
        }
        UI.D(p.ic, "Tamam", p.W / 2 - 150, p.H - 60, 300, 58, () => kapat(), DTur.Ana);
    }
}
