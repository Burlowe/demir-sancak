using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Ana menu: sefer (devam, yeni, yukle), hizli savas, ayarlar, kontroller, emegi gecenler. Arkada canli kamp sahnesi.</summary>
public partial class MenuEkran : MonoBehaviour
{
    Canvas c;
    RectTransform kok, sayfa;
    HaritaBilgi h;
    Onizleme on;
    MacAyar A => MacAyar.I;
    static MotorKapi M => MotorKapi.M;
    GameObject alt;
    Action geri;                    // Esc: bulunulan sayfadan geri
    float kamN, kamH;               // 0 genis manzara, 1 karakter boy, 2 yuz
    static bool selamlandi;

    public void Kur(HaritaBilgi hb)
    {
        h = hb;
        AyarOku();
        on = new GameObject("Onizleme").AddComponent<Onizleme>();
        on.transform.SetPositionAndRotation(h.us0.position, h.us0.rotation);
        on.Arka(A.kr[0], h);
        on.Goster(A.donanim, A.kr[0], 0);
        Efekt.Kur();
        c = UI.Tuval("Menu", 5);
        kok = (RectTransform)c.transform;
        ArayuzSus.Kar(kok);
        OyuncuKontrol.Imlec(false);
        Ses.Muzik("muzik_menu", .8f);
        Ses.Ortam("ortam_ova", .3f);
        AnaKur();
        if (Oyun.hazirligaDon) HazirlikAc(A.mod);
        Oyun.hazirligaDon = false;
        OtoTest.MenuAcildi(this);
    }

    // ---------------------------------------------------------------- sayfa yonetimi
    RectTransform Sayfa(string ad, Action geriIs, float kam)
    {
        if (sayfa) Destroy(sayfa.gameObject);
        sayfa = UI.Dolu(kok, ad);
        Acilis.Ekle(sayfa.gameObject, null);
        geri = geriIs;
        kamH = kam;
        return sayfa;
    }

    void Alt(Func<Transform, Action, GameObject> f)
    {
        if (alt) Destroy(alt);
        alt = f(kok, AltKapat);
    }

    void AltKapat() { if (alt) Destroy(alt); alt = null; }

    // ---------------------------------------------------------------- ana sayfa
    public void AnaKur()
    {
        SeferTemizle();
        var s = Sayfa("ana", null, 0);
        var g = UI.R(s, "golge", Vector2.zero, Vector2.zero, new Vector2(1180, 0));
        g.anchorMax = new Vector2(0, 1);
        UI.Resim(g, "gecis", new Color(.02f, .014f, .01f, .97f));

        // baslik
        const float x = 92;
        var b = UI.Yazi(s, "DEMİR SANCAK", 96, new Vector2(0, 1), new Vector2(x, -66), new Vector2(940, 116), TextAlignmentOptions.Left, Color.white, true);
        b.characterSpacing = 5;
        b.enableVertexGradient = true;
        b.colorGradient = new VertexGradient(new Color(1, .90f, .66f), new Color(1, .90f, .66f), new Color(.80f, .57f, .26f), new Color(.80f, .57f, .26f));
        UI.Golge(b);
        UI.Resim(UI.K(s, "serit", x, 184, 560, 3), "gecis", UI.Altin);
        bool yb = ArayuzSus.Acik;
        UI.Golge(UI.Y(s, yb ? "Mutlu yıllar! Sancağın karda da dalgalansın." : "Sancak düşmedikçe savaş bitmez.", 25, x + 2, 196, 720, 38, TextAlignmentOptions.Left, yb ? new Color(1, .93f, .80f) : UI.Krem));
        if (yb)
        {
            ArayuzSus.Dal(s, new Vector2(0, 1), new Vector2(82, -84), 170);
            ArayuzSus.Can(s, new Vector2(0, 1), new Vector2(x + 556, -204), 66);
            ArayuzSus.Mum(s, new Vector2(0, 0), new Vector2(x + 262, 58), 74);
            b.rectTransform.SetAsLastSibling();
            if (!selamlandi) { selamlandi = true; Ses.Cal2("can", .5f); }
        }

        // sefer
        string son = M.SonKayit();
        var kb = son == null ? null : M.Kayitlar().Find(q => q.dosya == son && !q.bozuk);
        float y = 262;
        if (kb != null)
        {
            var k = UI.Resim(UI.K(s, "dugme Devam Et", x, y, 520, 118), "dugme_ana", null, true, true);
            UI.Tikla(k, () => Devam(son), "dugme_ana_uzer");
            UI.Simge(k.transform, "s_sancak", 26, 32, 54, UI.Altin);
            UI.Y(k.transform, "Devam Et", 30, 100, 10, 400, 42, TextAlignmentOptions.Left, new Color(1, .95f, .84f), true);
            UI.Y(k.transform, $"{kb.karakter}, {kb.seviye}. seviye · {kb.gun}. gün", 18.5f, 100, 52, 400, 26, TextAlignmentOptions.Left, new Color(1, .90f, .78f));
            UI.Y(k.transform, Parca.KayitOzeti(kb), 17, 100, 78, 400, 26, TextAlignmentOptions.Left, new Color(.96f, .80f, .66f));
            y += 130;
        }
        void D(string ad, string simge, Action f, DTur t = DTur.Liste) { UI.D(s, ad, x, y, 380, 58, f, t, 25, simge); y += 68; }
        D("Yeni Sefer", "yer_1", YeniSefer, kb == null ? DTur.AnaListe : DTur.Liste);
        if (kb != null) D("Kayıt Yükle", "ik_yukle", () => Alt(YukleAc));
        D("Hızlı Savaş", "ik_guc", HizliSec);
        y += 14;
        D("Ayarlar", "ik_ayar", () => Alt(AyarPanel.Ayar));
        D("Kontroller", "ik_kunye", () => Alt(AyarPanel.Kontrol));
        D("Emeği geçenler", "ik_kitap", () => Alt(Emek));
        D("Çıkış", "ik_kapat", () => Kutu.Onay("Çıkış", "Masaüstüne dönmek istiyor musun?", "Çık", Application.Quit));
        UI.Golge(UI.Yazi(s, "Sürüm 2.0 · Krallık ve Sefer", 17, Vector2.zero, new Vector2(x, 26), new Vector2(500, 26), TextAlignmentOptions.Left, UI.Soluk));
    }

    void Devam(string dosya)
    {
        var d = M.KayitOku(dosya, out string hata);
        if (d == null) { Ses.Cal2("hata", .6f); Kutu.Bilgi("Kayıt açılamadı", string.IsNullOrEmpty(hata) ? "Bu kayıt okunamıyor." : hata); return; }
        if (!string.IsNullOrEmpty(hata)) { Kutu.Bilgi("Kayıt yedekten açıldı", hata, () => M.SefereGir(d)); return; }
        M.SefereGir(d);
    }

    GameObject YukleAc(Transform e, Action kapat)
    {
        var p = Pencere.Ac(e, "Kayıt yükle", 1240, 900, kapat, .55f);
        new KayitPaneli(p.ic, 0, 0, p.W, p.H, false, d => M.SefereGir(d), c => { if (!string.IsNullOrEmpty(c.mesaj) && !c.ok) { Ses.Cal2("hata", .6f); Kutu.Bilgi("Kayıt", c.mesaj); } return c.ok; });
        return p.kok;
    }

    static GameObject Emek(Transform e, Action kapat)
    {
        var p = Pencere.Ac(e, "Emeği geçenler", 900, 700, kapat, .55f);
        var y = UI.Yaprak(p.ic, 0, 0, p.W, p.H - 76);
        UI.Y(y, "Demir Sancak 2.0", 34, 40, 40, p.W - 80, 48, TextAlignmentOptions.Center, UI.MurekkepKirmizi, true);
        UI.Ayrac(y, 160, 94, p.W - 320).color = new Color(.55f, .36f, .20f);
        UI.Y(y, "Yapımcı: Pronalt", 28, 40, 122, p.W - 80, 40, TextAlignmentOptions.Center, UI.MurekkepKirmizi, true);
        UI.Y(y, "youtube.com/@Pronalt", 21, 40, 164, p.W - 80, 32, TextAlignmentOptions.Center, UI.Murekkep);
        UI.Y(y, "Tasarım, kod, model, animasyon, doku, ses ve müzik bu oyun için sıfırdan üretildi. Hiçbir hazır oyun varlığı kullanılmadı.\n\nUnity 6 ve Blender ile yapıldı.\n\nAldermark, Boran ve Skarnvik; içindeki bütün kişi ve yer adları uydurmadır.\n\nOynadığın için teşekkürler.", 22, 60, 222, p.W - 120, p.H - 340, TextAlignmentOptions.Top, UI.Murekkep);
        UI.D(p.ic, "Tamam", p.W / 2 - 150, p.H - 60, 300, 58, () => kapat(), DTur.Ana);
        return p.kok;
    }

    // ---------------------------------------------------------------- kamera ve girdi
    void Update()
    {
        var kt = KameraTakip.I;
        if (!kt) return;
        float dt = Time.unscaledDeltaTime, z = Time.unscaledTime;
        kamN = Mathf.Lerp(kamN, kamH, dt * 3);
        var t = h.tanitimKamera;
        var o = on.transform;
        var a = t.position + t.right * Mathf.Sin(z * .10f) * .35f + t.up * Mathf.Sin(z * .13f) * .06f;
        // boy cekimi: karakter ekranin sag yarisinda; yuz cekimi: daha yakin
        float yk = Mathf.Clamp01(kamN - 1);
        float uz = Mathf.Lerp(3.9f, 1.75f, yk), kay = Mathf.Lerp(1.36f, .60f, yk), by = Mathf.Lerp(1.02f, 1.60f, yk);
        var hd = o.position + Vector3.up * by + o.right * kay;
        var p = o.position + o.forward * uz + o.right * kay + Vector3.up * (by + .33f * (1 - yk));
        float n = Mathf.Clamp01(kamN);
        kt.sabit = null;
        kt.sinema = 1;
        kt.sinePos = Vector3.Lerp(a, p, n);
        kt.sineRot = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(hd - p), n);
        kt.kam.fieldOfView = Mathf.Lerp(42, 40, n);
        kt.Guncelle(0);
        if (Mouse.current != null && kamH > .5f && Mouse.current.rightButton.isPressed) on.hedefDon -= Mouse.current.delta.ReadValue().x * .4f;
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || TusYakala.Bekliyor) return;
        if (Kutu.Geri()) return;
        if (alt) AltKapat();
        else geri?.Invoke();
    }

    // ---------------------------------------------------------------- arayuz testi kancalari
    public string TestDurum => $"{kamH}|{on.hedefDon:0}|{A.harita}{A.zorluk}{A.butce}{A.kr[0]}{A.kr[1]}{A.oyuncuSaldiran}{A.rakipSilah}{A.rakipKalkan}|{Ayarlar.grafik}{Ayarlar.vsync}{Ayarlar.tamEkran}{Ayarlar.tersY}{Yilbasi.Acik}";
    public void TestGoster(bool v) { if (this && c) c.gameObject.SetActive(v); AltKapat(); enabled = v; }
    public void TestAc(string ne)
    {
        int n = ne[ne.Length - 1] - '0';
        if (ne == "hizli") HizliSec();
        else if (ne.StartsWith("yeni")) { YeniSefer(); adim = n; SeferSayfa(); }
        else if (ne.StartsWith("ayar")) { AyarPanel.TestSekme(n); Alt(AyarPanel.Ayar); }
        else if (ne.StartsWith("kontrol")) { KontrolPanel.TestSekme(n); Alt(KontrolPanel.Ac); }
        else if (ne == "yukle") Alt(YukleAc);
        else if (ne == "emek") Alt(Emek);
    }
}
