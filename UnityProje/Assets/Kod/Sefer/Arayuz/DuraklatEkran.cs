using System;
using UnityEngine;

/// <summary>Duraklatma: kaydet, yukle, ayarlar, kontroller, rehber ve cikis. Alt sayfalar ayni pencerede acilir.</summary>
public class DuraklatEkran : SeferEkran
{
    public override string Ad => "Duraklatıldı";
    protected override Vector2 Boy => new Vector2(560, 760);
    Pencere alt;
    GameObject altP;
    Transform kokT;

    public override void Ac(SeferArayuz a, Transform kok) { kokT = kok; base.Ac(a, kok); }

    protected override void Kur()
    {
        var l = new (string ad, string s, Action f)[]
        {
            ("Devam et", "ik_hiz1", () => A.Kapat()), ("Kaydet", "ik_kaydet", () => Kayitlar(true)), ("Yükle", "ik_yukle", () => Kayitlar(false)),
            ("Ayarlar", "ik_ayar", () => AltAc(AyarPanel.Ayar)), ("Kontroller", "ik_kunye", () => AltAc(AyarPanel.Kontrol)), ("Rehber", "ik_kitap", () => A.Ac(new RehberEkran())),
            ("Ana menü", "ik_geri", () => Cik("Ana menüye dön", () => Oyun.Menu())), ("Masaüstüne çık", "ik_kapat", () => Cik("Oyundan çık", Application.Quit))
        };
        float h = H / l.Length;
        for (int i = 0; i < l.Length; i++)
        {
            int q = i;
            UI.D(ic, l[i].ad, 30, i * h + 4, W - 60, h - 12, () => l[q].f(), i == 0 ? DTur.AnaListe : DTur.Liste, 24, l[i].s);
        }
    }

    void Cik(string baslik, Action f) => Kutu.Onay(baslik, "Kaydetmediğin ilerleme kaybolur. Çıkmadan önce kaydedelim mi?", "Kaydet ve çık", () => { var c = M.KayitYaz(Kayit.OTOMATIK); if (c.ok) f(); else A.Mesaj(c.mesaj, UI.Kirmizi); }, "Vazgeç", false, null, "Kaydetmeden çık", f);

    void Kayitlar(bool yaz)
    {
        p.govde.gameObject.SetActive(false);
        alt = Pencere.Ac(kokT, yaz ? "Kaydet" : "Yükle", 1240, 900, AltKapat, 0);
        new KayitPaneli(alt.ic, 0, 0, alt.W, alt.H, yaz, d => { AltKapat(); A.Kapat(); M.SefereGir(d); }, c => { A.Mesaj(c.mesaj, c.ok ? UI.Krem : UI.Kirmizi); return c.ok; });
    }

    public void TestKayit(bool yaz) => Kayitlar(yaz);

    void AltAc(Func<Transform, Action, GameObject> f)
    {
        p.govde.gameObject.SetActive(false);
        altP = f(kokT, AltKapat);
    }

    void AltKapat()
    {
        alt?.Kapat();
        alt = null;
        if (altP) UnityEngine.Object.Destroy(altP);
        altP = null;
        if (p.kok) p.govde.gameObject.SetActive(true);
    }

    public override void Yenile() { }
    public override void EscIle(SeferArayuz a) { if (alt != null || altP) AltKapat(); else a.Kapat(); }
    public override void Kapandi() { AltKapat(); base.Kapandi(); }
}
