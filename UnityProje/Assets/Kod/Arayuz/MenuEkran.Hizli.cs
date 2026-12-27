using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Hizli savas: mod secimi ve hazirlik (savas, ordu, donanim, rakip). Secimler hatirlanir.</summary>
public partial class MenuEkran
{
    int sekme, dSlot, dElde, rakipTarz = 4, tarz;
    float rakipGuc = 1;
    string[] sekAd = new string[0];
    RectTransform icerik;
    float IW, IH;
    TextMeshProUGUI ozet;
    static bool okundu;
    static readonly string[] TarzAd = { "Dengeli", "Savunma", "Süvari", "Okçu", "Rastgele" };
    static readonly string[] SinifS = { "s_hafif", "s_agir", "s_mizrak", "s_okcu", "s_suvari", "s_atliokcu" };

    static readonly (string id, string ad, string bilgi)[] Haritalar =
    {
        ("Ova", "Yelkıran Ovası", "Geniş çimenlik, iki hâkim tepe. Süvari için cennet; tepeyi alan okçu üstün gelir."),
        ("Gecit", "Karaçam Geçidi", "Ormanlı dağ geçidi, ortada dere. Dar boğazlar piyadeyi korur, ağaçlar okları keser."),
        ("Orman", "Sisli Koru", "Sık ağaçlar görüşü kapatır. Pusu kurmak isteyene uygundur."),
        ("Bozkir", "Kızılkum Bozkırı", "Uçsuz bucaksız kuru düzlük. Atlı okçuların evi."),
        ("Kar", "Ak Ova", "Diz boyu kar herkesi yavaşlatır; kuzeyliler alışkındır."),
        ("Dag", "Çığ Boğazı", "Dik yamaçlar arasında dar bir kapışma."),
        ("Koy", "Köy Meydanı", "Evler, çitler ve tarlalar arasında savaş."),
        ("Kamp", "Haydut Kampı", "Çadırlar ve kazıklar arasında baskın.")
    };
    static readonly (string id, string ad, string bilgi)[] Kaleler =
    {
        ("Kale", "Demirkapı Kalesi", "Kuzey geçidini tutan taş kale. Geniş avlu, iki kuleli kapı."), ("KaleBozkir", "Kurtkaya Kalesi", "Irmak geçidini gözleyen kaya üstü bozkır kalesi."), ("KaleKuzey", "Hrafnborg Kalesi", "Kuzgun yuvası: karlar içinde ahşap ve taş surlar.")
    };

    /// <summary>Derlemede bulunan haritalar (testte hepsi gosterilir).</summary>
    static List<(string id, string ad, string bilgi)> Var((string id, string ad, string bilgi)[] l) => l.Where(q => ArayuzTest.Acik || Application.CanStreamedLevelBeLoaded(q.id)).ToList();

    [Serializable] class MacKayit { public int k0, k1, z, b; public int[] o0, o1; public DonanimSecimi d; public string h; public bool s; }

    void AyarOku()
    {
        if (Ayarlar.testte || okundu) return;
        okundu = true;
        var j = PlayerPrefs.GetString("mac", "");
        if (j == "") return;
        try
        {
            var k = JsonUtility.FromJson<MacKayit>(j);
            if (k.o0 == null || k.o0.Length != 6 || k.d == null) return;
            A.kr = new[] { Mathf.Clamp(k.k0, 0, 2), Mathf.Clamp(k.k1, 0, 3) };
            A.ordu = new[] { k.o0, k.o1 };
            A.zorluk = k.z;
            A.donanim = k.d;
            A.butce = k.b;
            A.harita = k.h;
            A.oyuncuSaldiran = k.s;
        }
        catch (Exception) { }
    }

    void AyarYaz() { if (!Ayarlar.testte) PlayerPrefs.SetString("mac", JsonUtility.ToJson(new MacKayit { k0 = A.kr[0], k1 = A.kr[1], z = A.zorluk, b = A.butce, o0 = A.ordu[0], o1 = A.ordu[1], d = A.donanim, h = A.harita, s = A.oyuncuSaldiran })); }

    // ---------------------------------------------------------------- mod secimi
    void HizliSec()
    {
        var s = Sayfa("hizli", AnaKur, 0);
        UI.Resim(UI.Dolu(s, "karart"), null, new Color(.01f, .007f, .004f, .60f), false, true);
        var l = new List<(Mod m, string ad, string alt, string resim, string simge)>
        {
            (Mod.Meydan, "Meydan Savaşı", "İki ordu açık arazide. Yüze yüz askere kadar.", "yukleme_savas", "ik_guc"),
            (Mod.Kusatma, "Kale Kuşatması", "Surlara saldır ya da kaleyi savun.", "yukleme_kale", "ik_kusatma"),
            (Mod.Duello, "Düello", "Tek rakip, istediğin silahlar.", "yukleme_duello", "yet_0")
        };
        if (Yilbasi.Acik) l.Add((Mod.KarTopu, "Kar Topu Savaşı", "Silah yok, yalnızca kar. Yılbaşına özel.", "yukleme_kar", "ik_kar_topu"));
        const float ch = 560;
        float cw = l.Count > 3 ? 410 : 480, top = l.Count * cw + (l.Count - 1) * 28;
        var r = UI.R(s, "kartlar", new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(top, ch));
        UI.Gecis(UI.Dolu(s, "baslik golge", 0, UI.TuvalBoy.y / 2 + ch / 2 - 60), new Color(0, 0, 0, .86f));
        var bas = UI.Yazi(s, "HIZLI SAVAŞ", 54, new Vector2(.5f, .5f), new Vector2(0, ch / 2 + 52), new Vector2(900, 70), TextAlignmentOptions.Center, UI.Altin, true);
        bas.characterSpacing = 4;
        UI.Golge(bas);
        for (int i = 0; i < l.Count; i++)
        {
            var q = l[i];
            UI.Resim(UI.K(r, "golge", i * (cw + 28) - 30, -24, cw + 60, ch + 60), "golge", null, true).fillCenter = false;
            var k = UI.K(r, "dugme " + q.ad, i * (cw + 28), 0, cw, ch);
            var z = UI.Resim(k, "panel", null, true, true);
            UI.Tikla(z, () => HazirlikAc(q.m), "panel_secili");
            var cer = UI.K(k, "resim", 14, 14, cw - 28, 300);
            cer.gameObject.AddComponent<RectMask2D>();
            var im = UI.Dolu(cer, "im");
            UI.Resim(im, q.resim);
            im.gameObject.AddComponent<Kapla>();
            UI.Resim(UI.K(k, "kenar", 10, 10, cw - 20, 308), "kalite_0", null, true).fillCenter = false;
            UI.Simge(k, q.simge, cw / 2 - 32, 330, 64, UI.Altin);
            UI.Y(k, q.ad, 29, 20, 402, cw - 40, 44, TextAlignmentOptions.Center, UI.Krem, true);
            UI.Y(k, q.alt, 19.5f, 30, 450, cw - 60, 70, TextAlignmentOptions.Top, UI.Soluk);
        }
        var g = UI.R(s, "geri", new Vector2(.5f, .5f), new Vector2(0, -ch / 2 - 82), new Vector2(260, 60));
        UI.D(g, "Geri", 0, 0, 260, 60, AnaKur, DTur.Normal, 24, "ik_geri");
    }

    /// <summary>Hizli savasta acilacak sahnenin ekranda gorunen adi (yukleme ekrani basligi).</summary>
    public static string YerAd(Mod m, string id)
    {
        if (m == Mod.Duello) return "Talim Meydanı";
        if (m == Mod.KarTopu) return "Kar Topu Savaşı";
        foreach (var q in Haritalar) if (q.id == id) return q.ad;
        foreach (var q in Kaleler) if (q.id == id) return q.ad;
        return "Savaş";
    }

    // ---------------------------------------------------------------- hazirlik cercevesi
    public void HazirlikAc(Mod m)
    {
        SeferTemizle();
        A.mod = m;
        sekAd = m == Mod.Duello ? new[] { "Düello", "Donanım", "Rakip" } : m == Mod.KarTopu ? new[] { "Kar topu" } : new[] { "Savaş", "Ordum", "Donanım", "Rakip" };
        on.hedefDon = 18;
        if (m == Mod.Kusatma && !A.harita.StartsWith("Kale")) A.harita = "Kale";
        if (m == Mod.Meydan && A.harita.StartsWith("Kale")) A.harita = "Ova";
        if (m != Mod.KarTopu && (A.Toplam(0) == 0 || A.Tutar(0) > A.butce)) A.ordu[0] = MacAyar.Doldur(A.kr[0], A.butce, 0);
        if (m == Mod.KarTopu) KarTopuKur();
        else RakipKur();
        on.atGoster = m != Mod.KarTopu;
        on.Goster(A.donanim, A.kr[0], dElde);
        Sekme(0);
    }

    public void SekmeAc(string ad) { int i = Array.IndexOf(sekAd, ad); if (i >= 0) Sekme(i); }

    void Sekme(int i)
    {
        sekme = i;
        var s = Sayfa("hazirlik", HizliGeri, 1);
        const float w = 1180;
        var p = UI.R(s, "pano", new Vector2(0, .5f), new Vector2(44, 0), new Vector2(w, 1000));
        UI.Resim(UI.Dolu(p, "golge", -36, -42, -36, -30), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(p, "mese", 3, 3, 3, 3), "doku_mese", null, true);
        UI.Resim(UI.Dolu(p, "cerceve"), "cerceve_pencere", null, true).fillCenter = false;
        ArayuzSus.Pencere(p);
        var ic = UI.Dolu(p, "ic", 44, 36, 44, 40);
        var simge = new Dictionary<string, string> { ["Savaş"] = "ik_guc", ["Ordum"] = "ik_asker", ["Donanım"] = "sl_5", ["Rakip"] = "s_olu", ["Düello"] = "yet_0", ["Kar topu"] = "ik_kar_topu" };
        UI.Sekmeler(ic, sekAd, Array.ConvertAll(sekAd, q => simge[q]), i, 6, 0, 214, 54, Sekme);
        UI.D(ic, "Geri", w - 88 - 150, 0, 150, 46, HizliGeri, DTur.Normal, 21, "ik_geri");
        IW = w - 88;
        IH = 1000 - 76 - 52;
        icerik = UI.P(ic, 0, 52, IW, IH).rectTransform;

        ozet = UI.Yazi(s, "", 22, new Vector2(1, 0), new Vector2(-56, 142), new Vector2(560, 130), TextAlignmentOptions.BottomRight, UI.Krem);
        UI.Golge(ozet);
        var b = UI.R(s, "basla", new Vector2(1, 0), new Vector2(-56, 50), new Vector2(420, 78));
        UI.D(b, A.mod == Mod.Duello ? "DÜELLOYA GİR" : A.mod == Mod.KarTopu ? "KAR TOPU SAVAŞI" : "SAVAŞA GİR", 0, 0, 420, 78, Basla, DTur.Ana, 30, A.mod == Mod.KarTopu ? "ik_kar_topu" : "ik_guc");
        UI.Golge(UI.Yazi(s, "Sağ tuşla sürükle: karakteri çevir", 17, new Vector2(1, 0), new Vector2(-56, 18), new Vector2(420, 26), TextAlignmentOptions.Right, UI.Soluk));
        Yenile();
    }

    void HizliGeri() { AyarYaz(); on.atGoster = true; HizliSec(); }

    void Basla()
    {
        if ((A.mod == Mod.Meydan || A.mod == Mod.Kusatma) && A.Toplam(0) == 0) { Sekme(1); return; }
        AyarYaz();
        Oyun.SavasAc();
    }

    void Yenile()
    {
        UI.Temizle(icerik);
        switch (sekAd[sekme]) { case "Savaş": SavasS(); break; case "Ordum": OrduS(); break; case "Donanım": DonanimS(); break; case "Düello": DuelloS(); break; case "Kar topu": KarTopuS(); break; default: RakipS(); break; }
        Ozet();
    }

    void Ozet()
    {
        string z = "Zorluk: " + MacAyar.ZorlukAd[A.zorluk], yer = (A.mod == Mod.Kusatma ? Kaleler : Haritalar).FirstOrDefault(q => q.id == A.harita).ad ?? "";
        string n = $"{UI.B((A.Toplam(0) + 2).ToString(), UI.Altin)} askere karşı {UI.B((A.Toplam(1) + 2).ToString(), UI.Kirmizi)}";
        ozet.text = A.mod == Mod.Duello ? $"Rakip: {Tanimlar.Silah(A.rakipSilah)?.ad}\n{z}" : A.mod == Mod.KarTopu ? $"{UI.B(A.Toplam(0).ToString(), UI.Altin)} kişiye karşı {UI.B(A.Toplam(1).ToString(), UI.Kirmizi)}\nYalnızca kar topu" : $"{yer}{(A.mod == Mod.Kusatma ? A.oyuncuSaldiran ? " · saldıran" : " · savunan" : "")}\n{n}\n{z}";
    }

    const float X = 26;
    void B(string s, float y, float x = X, float w = -1) => UI.Baslik(icerik, s, x, y, w < 0 ? IW - 52 : w, 23);

    // ---------------------------------------------------------------- savas sekmesi
    void SavasS()
    {
        bool kus = A.mod == Mod.Kusatma;
        var l = Var(kus ? Kaleler : Haritalar);
        if (!l.Exists(q => q.id == A.harita)) A.harita = l.Count > 0 ? l[0].id : kus ? "Kale" : "Ova";
        B(kus ? "Kale" : "Harita", 16);
        int sut = kus ? Mathf.Max(2, l.Count) : l.Count > 4 ? 4 : Mathf.Max(2, l.Count);
        float cw = (IW - 52 - (sut - 1) * 12) / sut, ch = l.Count > 4 ? 170 : 246, y = 60;
        for (int i = 0; i < l.Count; i++)
        {
            var q = l[i];
            bool sec = q.id == A.harita;
            var k = UI.P(icerik, X + i % sut * (cw + 12), y + i / sut * (ch + 10), cw, ch, sec ? "panel_secili" : "panel");
            k.name = "harita " + q.id;
            UI.Tikla(k, () => { A.harita = q.id; Yenile(); });
            float ih = l.Count > 4 ? 112 : 130;
            var cer = UI.K(k.transform, "resim", 10, 10, cw - 20, ih);
            cer.gameObject.AddComponent<RectMask2D>();
            var im = UI.Dolu(cer, "im");
            string sp = UI.Var("harita_" + q.id.ToLowerInvariant()) ? "harita_" + q.id.ToLowerInvariant() : kus ? "yukleme_kale" : q.id == "Orman" || q.id == "Dag" ? "yukleme_orman" : "yukleme_savas";
            var rs = UI.Resim(im, sp, sec ? Color.white : new Color(.72f, .70f, .66f));
            im.gameObject.AddComponent<Kapla>().oran = rs.sprite ? rs.sprite.rect.width / rs.sprite.rect.height : 1.7f;
            UI.Y(k.transform, q.ad, 21, 14, ih + 14, cw - 28, 32, TextAlignmentOptions.Left, sec ? new Color(1, .95f, .82f) : UI.Altin, true);
            if (l.Count > 4) IpucuBag.Bagla(k.gameObject, q.ad, () => q.bilgi);
            else UI.Y(k.transform, q.bilgi, 17, 14, ih + 46, cw - 28, 62, TextAlignmentOptions.TopLeft, sec ? UI.Krem : UI.Soluk);
        }
        y += (l.Count + sut - 1) / Mathf.Max(1, sut) * (ch + 10) + 8;
        if (kus)
        {
            B("Tarafın", y);
            UI.Secenek(icerik, new[] { "Kaleye saldır", "Kaleyi savun" }, A.oyuncuSaldiran ? 0 : 1, X, y + 44, 270, 50, 12, i => { A.oyuncuSaldiran = i == 0; RakipKur(); Yenile(); }, 21);
            UI.Y(icerik, A.oyuncuSaldiran ? "Koçbaşıyla kapıyı kır ya da merdivenlerle surları aş, sonra avluyu ele geçir. Mancınığa yanaşıp baktığın yere ateş edebilirsin." : "Surlardan ok yağdır, merdivenleri ve kapıyı tut. 10 dakika dayanırsan ya da saldıranları kırarsan kale kurtulur.", 18.5f, X + 590, y + 40, IW - 52 - 590, 60, TextAlignmentOptions.Left, UI.Soluk);
            y += 112;
        }
        B("Ordu büyüklüğü", y);
        var w = UI.Y(icerik, "", 20, X + 640, y + 44, IW - 52 - 640, 36, TextAlignmentOptions.Right);
        void Yz() { w.text = $"{UI.B(UI.Sayi(A.butce), UI.Altin)} altın bütçe  (yaklaşık {A.Toplam(0)} asker)"; Ozet(); }
        UI.Surgu(icerik, X, y + 45, 610, 10, 150, A.butce / 100f, v => { A.butce = Mathf.RoundToInt(v) * 100; A.ordu[0] = MacAyar.Doldur(A.kr[0], A.butce, tarz); RakipKur(); Yz(); }, true);
        Yz();
        string[] boy = { "Çatışma (25)", "Savaş (50)", "Büyük savaş (75)", "Dev ordu (100)", "Kıyamet (150)" };
        float bw = (IW - 52 - 4 * 10) / 5;
        for (int i = 0; i < 5; i++) { int n = new[] { 25, 50, 75, 100, 150 }[i]; UI.D(icerik, boy[i], X + i * (bw + 10), y + 90, bw, 44, () => { A.butce = Butce(n); A.ordu[0] = MacAyar.Doldur(A.kr[0], A.butce, tarz); RakipKur(); Yenile(); }, DTur.Normal, 18); }
        ZorlukS(y + 150);
    }

    int Butce(int n) { for (int b = 1000; b < 20000; b += 100) if (MacAyar.Doldur(A.kr[0], b, tarz).Sum() >= n) return b; return 15000; }

    void ZorlukS(float y)
    {
        B("Zorluk", y);
        UI.Secenek(icerik, MacAyar.ZorlukAd, A.zorluk, X, y + 44, 200, 48, 10, i => { A.zorluk = i; Yenile(); }, 21);
        UI.Y(icerik, new[] { "Düşmanlar yavaş karar verir, az hasar alırsın.", "Dengeli bir savaş.", "Düşman ustaca savunur, komutanı acımaz; tam hasar alırsın." }[A.zorluk], 18.5f, X + 650, y + 44, IW - 52 - 650, 48, TextAlignmentOptions.Left, UI.Soluk);
    }

    void RakipKur()
    {
        int t = rakipTarz == 4 ? UnityEngine.Random.Range(0, 4) : rakipTarz;
        A.ordu[1] = MacAyar.Doldur(A.kr[1], Mathf.RoundToInt(A.butce * rakipGuc * (A.mod == Mod.Kusatma ? A.oyuncuSaldiran ? .56f : 1.75f : 1) / 10) * 10, t);
    }

    // ---------------------------------------------------------------- krallik kartlari
    void KrallikS(int t, float y, int say = 3)
    {
        float cw = (IW - 52 - (say - 1) * 12) / say, ch = 232;
        for (int i = 0; i < say; i++)
        {
            int q = i;
            bool sec = A.kr[t] == i;
            var k = UI.P(icerik, X + i * (cw + 12), y, cw, ch, sec ? "panel_secili" : "panel");
            k.name = "krallik " + i;
            UI.Tikla(k, () => KrallikSec(t, q));
            Parca.Arma(k.transform, SancakTasarim.Kultur(i), 14, 14, 74);
            UI.Y(k.transform, Tanimlar.KrallikAd[i], 21, 98, 14, cw - 110, 34, TextAlignmentOptions.Left, sec ? new Color(1, .95f, .82f) : UI.Altin, true);
            UI.Y(k.transform, Tanimlar.KrallikSoz[i], 16.5f, 98, 48, cw - 110, 26, TextAlignmentOptions.Left, sec ? UI.Krem : UI.Soluk);
            UI.Y(k.transform, Tanimlar.KrallikBilgi[i], say > 3 ? 14.5f : 16.5f, 16, 96, cw - 32, ch - 108, TextAlignmentOptions.TopLeft, UI.Krem);
        }
    }

    static string Ks(string a, int kr) => a + "_" + "abcb"[Mathf.Clamp(kr, 0, 3)];

    void KrallikSec(int t, int q)
    {
        if (A.kr[t] == q) return;
        A.kr[t] = q;
        if (t == 0)
        {
            A.donanim = DonanimSecimi.Varsayilan(q);
            A.ordu[0] = MacAyar.Doldur(q, A.butce, tarz);
            dElde = 0;
            on.Arka(q, h);
            on.Goster(A.donanim, q, 0);
        }
        else
        {
            RakipKur();
            A.rakipSilah = Ks("kilic", q);
            A.rakipKalkan = Ks("kalkan", q);
        }
        Yenile();
    }

    // ---------------------------------------------------------------- ordu
    void OrduS()
    {
        KrallikS(0, 18);
        B("Hazır düzen", 268, X, 200);
        UI.Secenek(icerik, TarzAd.Take(4).ToArray(), tarz, X + 220, 262, 152, 44, 8, i => { tarz = i; A.ordu[0] = MacAyar.Doldur(A.kr[0], A.butce, i); Yenile(); }, 19);
        int tut = A.Tutar(0);
        UI.Y(icerik, $"{UI.B(UI.Sayi(tut), tut > A.butce ? UI.Kirmizi : UI.Altin)} / {UI.Sayi(A.butce)} altın", 23, IW - 26 - 240, 266, 240, 36, TextAlignmentOptions.Right, UI.Krem, true);
        float rh = (IH - 324 - 44) / 6;
        for (int i = 0; i < 6; i++)
        {
            int q = i;
            var b = Tanimlar.Birim(A.kr[0], (Sinif)i);
            var s = UI.P(icerik, X, 322 + i * rh, IW - 52, rh - 7, "kart").transform;
            float cy = (rh - 7) / 2, w = IW - 52;
            UI.Simge(s, SinifS[i], 18, cy - 26, 52, UI.Altin);
            UI.Y(s, $"{b.ad}  <size=76%>{UI.B(Tanimlar.SinifAd[i], UI.Soluk)}</size>", 22, 88, cy - 32, 560, 32, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(s, b.aciklama, 17, 88, cy + 2, 600, 28, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(s, $"{b.fiyat} altın", 19, w - 370, cy - 18, 110, 34, TextAlignmentOptions.Right, UI.Altin);
            UI.Adimlayici(s, w - 240, cy - 23, 226, 46, 0, 90, A.ordu[0][i], v =>
            {
                while (v > A.ordu[0][q] && A.Tutar(0) + (v - A.ordu[0][q]) * b.fiyat > A.butce) v--;
                A.ordu[0][q] = v;
                Yenile();
            }, false);
        }
        UI.Y(icerik, "Shift ile beşer, Ctrl ile yirmişer. Her orduya bir sancaktar ve komutan ücretsiz katılır.", 17, X, IH - 38, IW - 52, 26, TextAlignmentOptions.Left, UI.Soluk);
    }

    // ---------------------------------------------------------------- donanim
    static readonly string[] SlotAd = { "Miğfer", "Zırh", "Bacak", "Eldiven", "Silah 1", "Silah 2", "Silah 3", "Silah 4", "Binek", "Pelerin", "Yüz", "Saç", "Sakal" };
    static readonly string[] SlotS = { "sl_4", "sl_5", "sl_6", "sl_7", "sl_0", "sl_3", "s_okcu", "s_mizrak", "sl_9", "sl_8", "ik_kunye", "ik_kunye", "ik_kunye" };

    void DonanimS()
    {
        var d = A.donanim;
        int kr = A.kr[0];
        const float lw = 380;
        for (int i = 0; i < SlotAd.Length; i++)
        {
            int q = i;
            var k = UI.P(icerik, X, 18 + i * 50, lw, 45, i == dSlot ? "kart_secili" : "kart");
            k.name = "yuva " + SlotAd[i];
            UI.Tikla(k, () => { dSlot = q; if (q >= 4 && q < 8) ElBul(q - 4); on.Goster(d, kr, dElde); kamH = q >= 10 ? 2 : 1; Yenile(); }, i == dSlot ? null : "kart_uzer");
            UI.Simge(k.transform, SlotS[i], 12, 9, 26, UI.Altin);
            UI.Y(k.transform, SlotAd[i], 17.5f, 48, 0, 84, 43, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(k.transform, Deger(i), 19, 132, 0, lw - 144, 43, TextAlignmentOptions.Left, UI.Krem, true);
        }
        float ty = 18 + SlotAd.Length * 50 + 14, ag = d.ToplamAgirlik, hz = 1 - Mathf.Clamp01((ag - 5) / 55) * .34f;
        UI.Y(icerik, $"{UI.B("Kafa", UI.Soluk)} {d.Kafa:0}   {UI.B("Gövde", UI.Soluk)} {d.Govde:0}   {UI.B("Kol", UI.Soluk)} {d.Kol:0}   {UI.B("Bacak", UI.Soluk)} {d.Bacak:0}", 19, X, ty, lw, 30);
        UI.Y(icerik, $"{UI.B("Ağırlık", UI.Soluk)} {ag.ToString("0.0", UI.Tr)} kg   {UI.B("Hız", UI.Soluk)} {UI.B($"%{hz * 100:0}", hz < .8f ? UI.Kirmizi : UI.Yesil)}", 19, X, ty + 32, lw, 30);
        UI.Y(icerik, ag > 34 ? "Ağır donanım: yavaşsın, dayanıklılığın geç dolar." : ag > 20 ? "Orta ağırlık: dengeli." : "Hafifsin: hızlı ve çevik, ama kırılgan.", 17, X, ty + 64, lw, 46, TextAlignmentOptions.TopLeft, UI.Soluk);

        var l = Secenekler(dSlot, kr);
        float x = X + lw + 24, w = IW - x - 14;
        B(SlotAd[dSlot], 16, x, IW - x - 26);
        bool resimli = l.Exists(q => q.resim != null);
        float rh = resimli ? 84 : 64;
        var li = Liste.Kur(icerik, x, 62, w, IH - 80, rh, (e, sw, sh) => new SecSatir(e, sw, sh, this), (r, i) => ((SecSatir)r).Koy(l[i], Al(dSlot) == l[i].id), l.Count > 9 && !resimli ? 2 : resimli && l.Count > 8 ? 2 : 1, 7);
        li.Goster(l.Count);
        int si = l.FindIndex(q => q.id == Al(dSlot));
        if (si > 0) li.Odakla(si);
    }

    class SecSatir : Liste.ISatir
    {
        public RectTransform R { get; }
        readonly Image z, im; readonly TextMeshProUGUI ad, alt; readonly float w, h; string id;

        public SecSatir(Transform e, float w, float h, MenuEkran a)
        {
            this.w = w;
            this.h = h;
            z = Parca.Kart(e, w, h);
            R = z.rectTransform;
            UI.Tikla(z, () => { a.Koy(a.dSlot, id); a.on.Goster(a.A.donanim, a.A.kr[0], a.dElde); a.Yenile(); }, null, "kusan");
            im = UI.Resim(UI.K(R, "simge", 10, 8, 96, h - 16), null);
            im.preserveAspect = true;
            ad = UI.Y(R, "", 19.5f, 16, h / 2 - 30, w - 30, 30, TextAlignmentOptions.Left, UI.Krem, true);
            alt = UI.Y(R, "", 16, 16, h / 2, w - 30, 26, TextAlignmentOptions.Left, UI.Soluk);
        }

        public void Koy((string id, string ad, string bilgi, string resim) q, bool sec)
        {
            id = q.id;
            Parca.Sec(z, sec);
            im.sprite = q.resim != null ? UI.S(q.resim) : null;
            im.enabled = im.sprite;
            float x = im.enabled ? 118 : 16;
            foreach (var t in new[] { ad, alt }) { var p = t.rectTransform; p.anchoredPosition = new Vector2(x, p.anchoredPosition.y); p.sizeDelta = new Vector2(w - x - 12, p.sizeDelta.y); }
            bool tek = string.IsNullOrEmpty(q.bilgi);
            ad.rectTransform.anchoredPosition = new Vector2(x, -(h / 2 - (tek ? 16 : 30)));
            ad.text = q.ad;
            alt.text = q.bilgi;
            ad.color = sec ? new Color(1, .95f, .82f) : UI.Krem;
        }
    }

    void ElBul(int i) => dElde = A.donanim.silahlar.Take(i).Count(s => { var t = Tanimlar.Silah(s); return t != null && t.tip != SilahTip.Kalkan; });

    string Al(int s)
    {
        var d = A.donanim;
        return s switch { 0 => d.migfer, 1 => d.govde, 2 => d.bacak, 3 => d.eldiven, 8 => d.binek, 9 => d.pelerin, 10 => d.kafa, 11 => d.sac, 12 => d.sakal, _ => d.silahlar[s - 4] };
    }

    void Koy(int s, string v)
    {
        var d = A.donanim;
        switch (s)
        {
            case 0: d.migfer = v; return;
            case 1: d.govde = v; return;
            case 2: d.bacak = v; return;
            case 3: d.eldiven = v; return;
            case 8: d.binek = v; return;
            case 9: d.pelerin = v; return;
            case 10: d.kafa = v; return;
            case 11: d.sac = v; return;
            case 12: d.sakal = v; return;
        }
        int i = s - 4;
        var t = Tanimlar.Silah(v);
        bool Kalkan(string q) => Tanimlar.Silah(q)?.tip == SilahTip.Kalkan;
        // ayni silah ya da ikinci kalkan olmasin
        for (int k = 0; k < 4; k++) if (k != i && (d.silahlar[k] == v && v != "" || t != null && t.tip == SilahTip.Kalkan && Kalkan(d.silahlar[k]))) d.silahlar[k] = "";
        d.silahlar[i] = v;
        if (d.silahlar.All(q => Tanimlar.Silah(q) == null || Kalkan(q))) d.silahlar[i == 0 ? 1 : 0] = Ks("kilic", A.kr[0]);
        ElBul(i);
    }

    string Deger(int s) => Secenekler(s, A.kr[0]).FirstOrDefault(q => q.id == Al(s)).ad ?? "Boş";

    static string Simge(string on, string ad)
    {
        if (UI.Var(on + ad)) return on + ad;
        return Tanimlar.Yedek.TryGetValue(ad, out var y) && UI.Var(on + y) ? on + y : null;
    }

    static List<(string id, string ad, string bilgi, string resim)> Secenekler(int s, int kr)
    {
        var r = new List<(string, string, string, string)>();
        bool U(int k) => k < 0 || k == kr;
        void Z(List<ZirhT> l) { foreach (var z in l) if (U(z.kr)) r.Add((z.id, z.ad, z.agirlik <= 0 ? "" : $"Kafa {z.kafa:0} · Gövde {z.govde:0} · Kol {z.kol:0} · Bacak {z.bacak:0} · {z.agirlik.ToString("0.0", UI.Tr)} kg", z.parca.Length > 0 ? Simge("z_", z.parca[0]) : null)); }
        void L(string[] id, string[] ad) { for (int i = 0; i < id.Length; i++) r.Add((id[i], ad[i], "", null)); }
        switch (s)
        {
            case 0: Z(Tanimlar.Migferler); break;
            case 1: Z(Tanimlar.Govdeler); break;
            case 2: Z(Tanimlar.Bacaklar); break;
            case 3: Z(Tanimlar.Eldivenler); break;
            case 8:
                foreach (var b in Tanimlar.Binekler) if (U(b.kr)) r.Add((b.id, b.ad, b.id == "yok" ? "Atsız savaşırsın." : $"Can {b.can:0} · Hız {b.hiz * 3.6f:0} km/s · Çeviklik %{b.manevra * 100:0} · Zırh {b.zirh:0}", b.id == "yok" ? null : Simge("z_at_", b.id)));
                break;
            case 9: r.Add(("", "Pelerinsiz", "", null)); r.Add(("ek_pelerin", "Komutan pelerini", "Kürk yakalı, sancağının renginde.", Simge("z_", "ek_pelerin"))); break;
            case 10: L(KarakterRenk.YuzId, KarakterRenk.YuzAd); break;
            case 11: L(KarakterRenk.SacId, KarakterRenk.SacAd); break;
            case 12: L(KarakterRenk.SakalId, KarakterRenk.SakalAd); break;
            default:
                r.Add(("", "Boş", "Daha hafif olursun.", null));
                foreach (var t in Tanimlar.Silahlar)
                {
                    if (!U(t.kr) || t.id == "yumruk" || t.id == "sancak" || t.id == "kar_topu") continue;
                    string kg = t.agirlik.ToString("0.0", UI.Tr) + " kg";
                    r.Add((t.id, t.ad, t.tip == SilahTip.Kalkan ? $"Dayanım {t.kalkanCan:0} · {kg}" : t.Menzilli ? $"Hasar {t.saplama:0} · {t.adet} atış · {kg}" : $"Savurma {t.savurma:0} · Saplama {t.saplama:0} · {t.uzun.ToString("0.0", UI.Tr)} m", Simge("i_", t.mesh)));
                }
                break;
        }
        return r;
    }

    // ---------------------------------------------------------------- duello ve rakip
    void DuelloS()
    {
        UI.Y(icerik, "Talim Meydanı'nda tek bir rakiple çember içinde dövüş. Yönlü saldırı ve savunmayı burada rahatça dene. Donanımından bir at seçersen rakibin de atlı gelir.", 20, X, 18, IW - 52, 60, TextAlignmentOptions.Left, UI.Krem);
        B("Krallığın", 92);
        KrallikS(0, 136);
        ZorlukS(388);
    }

    void RakipS()
    {
        KrallikS(1, 18, 4);
        if (A.mod == Mod.Duello)
        {
            B("Rakibin silahı", 268);
            var l = Tanimlar.Silahlar.Where(t => (t.kr < 0 || t.kr == A.kr[1]) && t.Yakin && t.id != "yumruk" && t.id != "kilic_sancak" && t.tip != SilahTip.Kargi).ToList();
            float bw = (IW - 52 - 2 * 10) / 3;
            for (int i = 0; i < l.Count; i++) { var t = l[i]; UI.Secili(UI.D(icerik, t.ad, X + i % 3 * (bw + 10), 312 + i / 3 * 54, bw, 46, () => { A.rakipSilah = t.id; Yenile(); }, DTur.Normal, 19), A.rakipSilah == t.id); }
            float y = 312 + (l.Count + 2) / 3 * 54 + 14;
            B("Rakibin kalkanı", y);
            var kl = Tanimlar.Silahlar.Where(t => t.tip == SilahTip.Kalkan && (t.kr == A.kr[1] || A.kr[1] == 3 && t.kr == 1)).ToList();
            UI.Secili(UI.D(icerik, "Kalkansız", X, y + 44, 240, 46, () => { A.rakipKalkan = ""; Yenile(); }, DTur.Normal, 19), A.rakipKalkan == "");
            for (int i = 0; i < kl.Count; i++) { var t = kl[i]; UI.Secili(UI.D(icerik, t.ad, X + 250 + i * 250, y + 44, 240, 46, () => { A.rakipKalkan = t.id; Yenile(); }, DTur.Normal, 19), A.rakipKalkan == t.id); }
            ZorlukS(y + 108);
            return;
        }
        B("Rakip ordunun tarzı", 268);
        UI.Secenek(icerik, TarzAd, rakipTarz, X, 312, 190, 46, 10, i => { rakipTarz = i; RakipKur(); Yenile(); }, 20);
        B("Rakip ordunun gücü", 376);
        var w = UI.Y(icerik, "", 21, X + 640, 420, IW - 52 - 640, 36, TextAlignmentOptions.Right, UI.Krem, true);
        void Yz() => w.text = $"%{rakipGuc * 100:0}  ({A.Toplam(1)} asker)";
        Yz();
        UI.Surgu(icerik, X, 421, 610, 50, 150, rakipGuc * 100, v => { rakipGuc = v / 100; RakipKur(); Yz(); Ozet(); }, true);
        B("Rakip ordu", 476);
        float cw = (IW - 52 - 24) / 3;
        for (int i = 0; i < 6; i++)
        {
            var b = Tanimlar.Birim(A.kr[1], (Sinif)i);
            var k = UI.P(icerik, X + i % 3 * (cw + 12), 520 + i / 3 * 74, cw, 66, "kart").transform;
            UI.Simge(k, SinifS[i], 14, 13, 38, UI.Altin);
            UI.Y(k, b.ad, 19.5f, 64, 0, cw - 140, 64, TextAlignmentOptions.Left, UI.Krem);
            UI.Y(k, rakipTarz == 4 ? "?" : A.ordu[1][i].ToString(), 24, cw - 76, 0, 60, 64, TextAlignmentOptions.Right, UI.Altin, true);
        }
        ZorlukS(686);
    }

    // ---------------------------------------------------------------- kar topu
    int karKisi = 15;
    void KarTopuKur()
    {
        A.karTopuSayi = karKisi;
        // ozet yazisi icin ordu sayilari
        for (int t = 0; t < 2; t++) A.ordu[t] = new[] { karKisi, 0, 0, 0, 0, 0 };
    }

    void KarTopuS()
    {
        var y = UI.Yaprak(icerik, X, 20, IW - 52, 156);
        UI.Simge(y, "ik_kar_topu", 40, 42, 72, UI.MurekkepKirmizi);
        UI.Y(y, $"Kılıçlar kınında, yayı bırak: bugün yalnızca kar var. {UI.B("[" + TusAyar.Yazi(Tus.KarTopu) + "]", UI.MurekkepKirmizi)} ya da sol tuşla at, yerden kar toplayıp yenisini yap. Yere serilen oyun dışı kalır; son ayakta kalan takım kazanır.", 21, 136, 26, IW - 52 - 180, 104, TextAlignmentOptions.Left, UI.Murekkep);
        B("Tarafın", 196);
        KrallikS(0, 240);
        B("Rakip takım", 492);
        string[] ad = { "Aldermark", "Boran", "Skarnvik" };
        UI.Secenek(icerik, ad, Mathf.Min(2, A.kr[1]), X, 536, 210, 48, 10, i => { A.kr[1] = i; Yenile(); }, 21);
        B("Takım büyüklüğü", 606);
        var w = UI.Y(icerik, "", 21, X + 640, 650, IW - 52 - 640, 36, TextAlignmentOptions.Right, UI.Krem, true);
        void Yz() { w.text = $"Takım başına {UI.B(karKisi.ToString(), UI.Altin)} kişi"; Ozet(); }
        UI.Surgu(icerik, X, 651, 610, 3, 40, karKisi, v => { karKisi = Mathf.RoundToInt(v); KarTopuKur(); Yz(); }, true);
        Yz();
        ZorlukS(712);
    }
}
