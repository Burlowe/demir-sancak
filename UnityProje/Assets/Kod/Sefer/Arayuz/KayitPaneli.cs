using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Kayit / yukleme listesi: 12 elle kayit yuvasi ve otomatik kayitlar. Ana menu ve duraklatma ekrani ortak kullanir.</summary>
public class KayitPaneli
{
    class Satir : Liste.ISatir
    {
        public RectTransform R { get; set; }
        public Image zemin, simge; public TextMeshProUGUI ad, ozet, sag, sag2; public Button is_, sil; public TextMeshProUGUI isYazi;
    }

    const int YUVA = 12;
    readonly bool yaz;
    readonly Action<SeferDurum> yuklendi;
    readonly Func<Cevap, bool> bildir;
    readonly Liste liste;
    readonly List<(string dosya, KayitBilgi b)> l = new List<(string, KayitBilgi)>();
    static MotorKapi M => MotorKapi.M;

    /// <param name="yaz">true: kaydetme kipi (bos yuvalar da gorunur)</param>
    /// <param name="yuklendi">Yukleme basarili olunca cagrilir.</param>
    public KayitPaneli(Transform e, float x, float y, float w, float h, bool yaz, Action<SeferDurum> yuklendi, Func<Cevap, bool> bildir)
    {
        this.yaz = yaz;
        this.yuklendi = yuklendi;
        this.bildir = bildir;
        liste = Liste.Kur(e, x, y, w, h, 82, Yarat, Doldur);
        Tazele();
    }

    public void Tazele()
    {
        l.Clear();
        var hep = M.Kayitlar();
        if (!yaz) foreach (var b in hep) if (b.dosya == Kayit.OTOMATIK || b.dosya == Kayit.SAVASONCESI) l.Add((b.dosya, b));
        for (int i = 1; i <= YUVA; i++)
        {
            string d = "yuva_" + i;
            var b = hep.Find(q => q.dosya == d);
            if (b != null || yaz) l.Add((d, b));
        }
        foreach (var b in hep) if (!l.Exists(q => q.dosya == b.dosya) && !yaz) l.Add((b.dosya, b));
        liste.Goster(l.Count, "Henüz kayıt yok. Yeni bir sefere çıktığında kayıtların burada görünür.");
    }

    Liste.ISatir Yarat(Transform e, float w, float h)
    {
        var s = new Satir { zemin = Parca.Kart(e, w, h) };
        s.R = s.zemin.rectTransform;
        s.simge = UI.Simge(s.R, "olay_5", 18, 20, 42, UI.Altin);
        s.ad = UI.Y(s.R, "", 22, 78, 10, w - 560, 30, TextAlignmentOptions.Left, UI.Krem, true);
        s.ozet = UI.Y(s.R, "", 18, 78, 43, w - 560, 26, TextAlignmentOptions.Left, UI.Soluk);
        s.sag = UI.Y(s.R, "", 18.5f, w - 470, 11, 210, 28, TextAlignmentOptions.Right, UI.Krem);
        s.sag2 = UI.Y(s.R, "", 17, w - 470, 43, 210, 26, TextAlignmentOptions.Right, UI.Soluk);
        s.is_ = UI.D(s.R, yaz ? "Kaydet" : "Yükle", w - 242, 16, 160, 50, null, DTur.Ana, 21);
        s.isYazi = s.is_.GetComponentInChildren<TextMeshProUGUI>();
        s.sil = UI.D(s.R, "", w - 72, 16, 54, 50, null, DTur.Normal, 0, "ik_sil");
        IpucuBag.Bagla(s.sil.gameObject, () => "Kaydı sil");
        return s;
    }

    static string YuvaAd(string d) => d == Kayit.OTOMATIK ? "Otomatik kayıt" : d == Kayit.SAVASONCESI ? "Son savaştan önce" : d.StartsWith("yuva_") ? $"Yuva {d.Substring(5)}" : d;

    void Doldur(Liste.ISatir r, int i)
    {
        var s = (Satir)r;
        var (dosya, b) = l[i];
        bool dolu = b != null, bozuk = dolu && b.bozuk;
        s.simge.sprite = UI.S(!dolu ? "ik_arti" : bozuk ? "ik_unlem" : b.otomatik ? "ik_saat" : "ik_kaydet");
        s.simge.color = !dolu ? new Color(.6f, .5f, .35f, .5f) : bozuk ? UI.Kirmizi : UI.Altin;
        s.ad.text = !dolu ? UI.B($"{YuvaAd(dosya)} — boş", UI.Soluk) : $"{b.ad}  <size=78%>{UI.B(YuvaAd(dosya), UI.Soluk)}</size>";
        s.ozet.text = !dolu ? "Bu yuvaya kaydedebilirsin." : bozuk ? UI.B("Bu kayıt okunamıyor.", UI.Kirmizi) : $"{b.karakter}, {b.seviye}. seviye · {b.gun}. gün · {UI.Sayi(b.altin)} altın · {Parca.KayitOzeti(b)}";
        s.sag.text = dolu ? b.tarih : "";
        s.sag2.text = dolu && !bozuk ? "Oynanan: " + Parca.OynananSure(b.oynanan) : "";
        s.sil.gameObject.SetActive(dolu);
        s.is_.onClick.RemoveAllListeners();
        s.is_.onClick.AddListener(() => { Ses.Cal2("tik", .6f); if (yaz) Kaydet(dosya, b); else Yukle(dosya, b); });
        UI.Kosul(s.is_, bozuk && !yaz ? "" : null);
        s.sil.onClick.RemoveAllListeners();
        s.sil.onClick.AddListener(() =>
        {
            Ses.Cal2("tik", .6f);
            Kutu.Onay("Kaydı sil", $"\"{b.ad}\" ({YuvaAd(dosya)}) kalıcı olarak silinecek.", "Sil", () => { bildir(M.KayitSil(dosya)); Tazele(); }, "Vazgeç", true);
        });
    }

    void Kaydet(string dosya, KayitBilgi eski)
    {
        void Is(string ad)
        {
            M.D.kayitAd = ad;
            var c = M.KayitYaz(dosya);
            if (c.ok) Ses.Cal2("muhur", .7f);
            bildir(c);
            Tazele();
        }
        if (eski != null) Kutu.Onay("Üzerine yaz", $"{YuvaAd(dosya)} dolu: \"{eski.ad}\", {eski.gun}. gün. Üzerine yazılsın mı?", "Üzerine yaz", () => Is(M.D.kayitAd), "Vazgeç", true);
        else Kutu.MetinSor("Kayıt adı", "Bu kayda bir ad ver.", M.D.kayitAd, 28, "Kaydet", Is);
    }

    void Yukle(string dosya, KayitBilgi b)
    {
        void Is()
        {
            var d = M.KayitOku(dosya, out string hata);
            if (d == null) { bildir(Cevap.Hayir(string.IsNullOrEmpty(hata) ? "Kayıt okunamadı." : hata)); return; }
            if (!string.IsNullOrEmpty(hata)) { Kutu.Bilgi("Kayıt yedekten açıldı", hata, () => yuklendi(d)); return; }
            yuklendi(d);
        }
        if (SeferArayuz.I) Kutu.Onay("Kaydı yükle", $"\"{b.ad}\", {b.gun}. gün yüklenecek. Kaydetmediğin ilerleme kaybolur.", "Yükle", Is);
        else Is();
    }
}
