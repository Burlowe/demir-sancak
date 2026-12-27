using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Ilk kez karsilasilan durumlarda kisa parsomen ipuclari. Her biri bir kez cikar; hepsi birden kapatilabilir.</summary>
public class Ogretici
{
    readonly RectTransform kok;
    readonly SeferArayuz a;
    readonly Queue<(string id, string baslik, string metin)> sira = new Queue<(string, string, string)>();
    GameObject kart;
    static MotorKapi M => MotorKapi.M;
    const string KAPALI = "ogretici_kapali";

    static readonly (string id, string baslik, string metin, Func<bool> kosul)[] Dersler =
    {
        ("hareket", "Yola çık", "Haritada bir yere tıkla: ordun oraya yürür. Zamanı {DUR} ile durdurup başlatır, {HIZ} ile hızlandırırsın.", () => true),
        ("asker", "Asker topla", "Köy ve şehirlerde gönüllüler seni bekler. Bir yerleşime tıkla, içeride \"Asker topla\" sekmesini aç.", () => M.D.saat > 9.5),
        ("erzak", "Erzağın azalıyor", "Aç kalan ordunun morali çöker. En yakın köye uğra; erzak orada ucuzdur.", () => M.ErzakGun(M.G) < 2.5f),
        ("puan", "Yetenek puanı", "Seviye atladın. {KAR} ile karakter ekranını aç ve puanını dağıt.", () => M.O.puan > 0 && M.O.seviye > 1),
        ("yarali", "Yaralıların var", "Yaralılar zamanla iyileşir. Bir yerleşimde dinlenirsen çok daha çabuk ayağa kalkarlar.", () => SeferMotoru.SayYarali(M.G.askerler) > 4),
        ("gelistir", "Askerlerini geliştir", "Bazı askerlerin terfiye hazır. {ORD} ile ordu ekranını aç, gelişim ağacından seç.", GelisenVar),
        ("krallik", "Kendi sancağın", "Bir kalen var! {KRA} ile krallık ekranını aç ve kendi devletini ilan et.", () => M.KrallikKurulabilir())
    };

    static bool GelisenVar() { foreach (var y in M.G.askerler) if (M.Gelistirilebilir(y.tip) > 2) return true; return false; }

    public Ogretici(RectTransform e, SeferArayuz a) { kok = e; this.a = a; }

    static bool Goruldu(string id) => M.D.bayrak.TryGetValue("ders_" + id, out var v) && v > 0;
    static bool Kapali => M.D.bayrak.TryGetValue(KAPALI, out var v) && v > 0;
    float t = 3;

    public void Baslat() => t = 1.5f;

    public void Adim(bool etkin)
    {
        if (kart && kart.activeSelf != etkin) kart.SetActive(etkin);
        if (!etkin || kart || Kapali) return;
        t -= Time.unscaledDeltaTime;
        if (t > 0) return;
        t = 2;
        foreach (var d in Dersler)
        {
            if (Goruldu(d.id) || !d.kosul()) continue;
            Goster(d.id, d.baslik, d.metin);
            return;
        }
    }

    static string Tuslar(string m) => m.Replace("{DUR}", B(Tus.HaritaDur)).Replace("{HIZ}", $"{B(Tus.Hiz1)} {B(Tus.Hiz2)} {B(Tus.Hiz3)}").Replace("{KAR}", B(Tus.Karakter)).Replace("{ORD}", B(Tus.Ordu)).Replace("{KRA}", B(Tus.Krallik));
    static string B(Tus x) => UI.B("[" + TusAyar.Yazi(x) + "]", UI.MurekkepKirmizi);

    public void Goster(string id, string baslik, string metin)
    {
        M.D.bayrak["ders_" + id] = 1;
        var r = UI.R(kok, "ogretici", new Vector2(0, 0), new Vector2(20, 20), new Vector2(470, 232));
        kart = r.gameObject;
        UI.Resim(UI.Dolu(r, "golge", -26, -32, -26, -22), "golge", null, true).fillCenter = false;
        var y = UI.Yaprak(r, 0, 0, 470, 232, true);
        UI.Y(y, baslik, 25, 34, 24, 400, 34, TextAlignmentOptions.Left, UI.MurekkepKirmizi, true);
        UI.Y(y, Tuslar(metin), 19.5f, 34, 62, 402, 96, TextAlignmentOptions.TopLeft, UI.Murekkep);
        UI.D(y, "Anladım", 296, 164, 140, 44, Kapat, DTur.Normal, 19);
        UI.Onay(y, "İpuçlarını kapat", 32, 168, 250, false, v => { M.D.bayrak[KAPALI] = v ? 1 : 0; if (v) Kapat(); }, 18, UI.Murekkep);
        Acilis.Ekle(kart, y);
        Ses.Cal2("sayfa", .4f);
    }

    void Kapat()
    {
        if (!kart) return;
        var k = kart;
        kart = null;
        t = 6;
        k.GetComponent<Acilis>().Kapat(() => UnityEngine.Object.Destroy(k));
    }
}
