using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Savas arayuzu: iki ordunun gucu, kusatma durumu, birlik kartlari ve emir cubugu.</summary>
public partial class SavasArayuz
{
    class BirlikKart { public Birlik b; public Image z, moral, emir, duzen, ates; public TextMeshProUGUI n, durum; public int son = -1, sb = -1, se = -1, sd = -1, sa = -1; }

    static readonly string[] EmirS = { "emir_koru", "emir_takip", "emir_hucum", "emir_ilerle", "emir_cekil" };
    static readonly string[] DuzenS = { "duzen_saf", "duzen_kalkan", "duzen_kama", "duzen_genis" };
    static readonly string[] EmirY = { "Koruyor", "Takipte", "Hücumda", "İlerliyor", "Çekiliyor" };

    RectTransform birlikR, emirR, emirKisa;
    Image gucA, gucB, moralA, moralB, kapiI, avluI;
    TextMeshProUGUI sayA, sayB, zamanY, yedA, yedB, secY, avluY;
    readonly List<BirlikKart> kart = new List<BirlikKart>();
    readonly int[] son = { -1, -1, -1, -1, -1 };
    int secOz = -1;
    RectTransform hedefR;
    Image hedefI;
    TextMeshProUGUI hedefY;
    float kisaT;

    static Tus BirlikTus(Birlik b) => b.sinif switch { Sinif.HafifPiyade => Tus.Birlik1, Sinif.AgirPiyade => Tus.Birlik2, Sinif.Mizrakli => Tus.Birlik3, Sinif.Okcu => Tus.Birlik4, _ => Tus.Birlik5 };

    void OrduKur()
    {
        var kokT = UI.AltTuval(hud, "ordu", true);
        // ---- ust orta: guc
        var u = UI.R(kokT, "guc", OU, new Vector2(0, -10), new Vector2(980, 92));
        UI.Resim(UI.Dolu(u, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
        for (int t = 0; t < 2; t++)
        {
            bool a = t == 0;
            var ar = UI.R(u, "arma" + t, a ? SU : SGU, new Vector2(0, -2), new Vector2(76, 76));
            var ai = UI.Resim(ar, null);
            ai.sprite = SancakUret.Arma(SavasVeri.Sancak(sv, t));
            var ad = UI.Yazi(u, SavasVeri.Ad(sv, t), 19, a ? SU : SGU, new Vector2(a ? 86 : -86, -4), new Vector2(300, 26), a ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, UI.Krem, true);
            UI.Sigdir(ad, false);
            UI.Golge(ad);
            var g = UI.Cubuk(u, a ? SU : SGU, new Vector2(a ? 86 : -86, -32), new Vector2(330, 22), SavasVeri.Renk(sv, t), out var gk);
            if (!a) { g.rectTransform.pivot = new Vector2(1, .5f); }
            var m = UI.Cubuk(u, a ? SU : SGU, new Vector2(a ? 86 : -86, -57), new Vector2(200, 9), new Color(1, .74f, .36f), out _);
            var s = UI.Yazi(u, "", 27, a ? SU : SGU, new Vector2(a ? 296 : -296, -52), new Vector2(120, 34), a ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, UI.Krem, true);
            var y = UI.Yazi(u, "", 17, a ? SU : SGU, new Vector2(a ? 86 : -86, -68), new Vector2(210, 24), a ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, UI.Soluk);
            UI.Golge(s);
            UI.Golge(y);
            if (a) { gucA = g; moralA = m; sayA = s; yedA = y; } else { gucB = g; moralB = m; sayB = s; yedB = y; }
        }
        zamanY = UI.Yazi(u, "", 25, OU, new Vector2(0, -26), new Vector2(130, 34), TextAlignmentOptions.Center, UI.Krem, true);
        UI.Golge(zamanY);
        UI.Simge(u, "ik_saat", 479, 4, 22, UI.Soluk);

        // ---- kusatma durumu
        if (sv.KusatmaMi)
        {
            var ks = UI.R(kokT, "kusatma", OU, new Vector2(0, -112), new Vector2(660, 40));
            UI.Resim(UI.Dolu(ks, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
            UI.Simge(ks, "yapi_1", 0, 6, 28, UI.Altin);
            kapiI = UI.Cubuk(ks, SU, new Vector2(38, -12), new Vector2(230, 16), UI.Renk2("B58A52"), out _);
            UI.Simge(ks, "s_sancak", 336, 6, 28, UI.Altin);
            avluI = UI.Cubuk(ks, SU, new Vector2(374, -12), new Vector2(200, 16), UI.Altin, out _);
            avluY = UI.Y(ks, "", 18, 584, 4, 90, 32, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Golge(UI.Y(ks, "Kapı", 16, 38, 28, 230, 22, TextAlignmentOptions.Center, UI.Soluk));
            UI.Golge(UI.Y(ks, "Avlunun kontrolü", 16, 374, 28, 200, 22, TextAlignmentOptions.Center, UI.Soluk));
        }
        if (SavasVeri.KarTopuMod(sv)) return;

        // ---- sol: birlikler
        birlikR = UI.R(kokT, "birlikler", SU, new Vector2(20, -KART_UST), new Vector2(268, 560));
        BirlikKur();
        EmirKur();
    }

    /// <summary>Komuta ekranindaki emir dugmeleri ve secimden sonraki kisa tus seridi.</summary>
    void EmirKur()
    {
        if (emirR) Destroy(emirR.gameObject);
        if (emirKisa) Destroy(emirKisa.gameObject);
        secOz = -1;
        var kokT = birlikR.parent;
        emirR = UI.R(kokT, "emirler", OA, new Vector2(0, 150), new Vector2(1130, 196));
        UI.Resim(UI.Dolu(emirR, "golge", -30, -34, -30, -26), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(emirR, "mese", 2, 2, 2, 2), "doku_mese", null, true);
        UI.Resim(UI.Dolu(emirR, "cerceve"), "ipucu", null, true).fillCenter = false;
        secY = UI.Y(emirR, "", 20, 24, 10, 720, 30, TextAlignmentOptions.Left, UI.Altin, true);
        UI.Y(emirR, "Yere tıkla: oraya ilerlerler · Sürükle: yön ver", 18, 606, 10, 500, 30, TextAlignmentOptions.Right, UI.Soluk);
        var em = new (string ad, string s, Tus t, Action f)[]
        {
            ("Takip", EmirS[1], Tus.Takip, () => k.Ver(Emir.Takip)), ("Hücum", EmirS[2], Tus.Hucum, () => k.Ver(Emir.Hucum)), ("Koru", EmirS[0], Tus.Koru, () => k.Ver(Emir.Koru)), ("Çekil", EmirS[4], Tus.Cekil, () => k.Ver(Emir.Cekil)), ("Ateş", "emir_ates", Tus.Ates, () => k.AtesDegistir()),
            ("Saf", DuzenS[0], Tus.DuzenSaf, () => k.DuzenVer(Duzen.Saf)), ("Kalkan", DuzenS[1], Tus.DuzenKalkan, () => k.DuzenVer(Duzen.Kalkan)), ("Kama", DuzenS[2], Tus.DuzenKama, () => k.DuzenVer(Duzen.Kama)), ("Geniş", DuzenS[3], Tus.DuzenGenis, () => k.DuzenVer(Duzen.Genis)),
            ("Hepsi", "ik_asker", Tus.BirlikHepsi, () => { foreach (var b in sv.ordular[0].birlikler) b.secili = true; })
        };
        for (int i = 0; i < em.Length; i++)
        {
            float x = 22 + i * 108 + (i > 4 ? 6 : 0) + (i > 8 ? 6 : 0);
            var b = UI.D(emirR, "", x, 48, 102, 130, em[i].f, DTur.Normal, 0, em[i].s);
            b.name = "dugme emir " + em[i].ad;
            var sm = (RectTransform)b.transform.Find("simge");
            sm.anchoredPosition = new Vector2(27, -14);
            sm.sizeDelta = new Vector2(48, 48);
            UI.Y(b.transform, em[i].ad, 19, 4, 66, 94, 28, TextAlignmentOptions.Center, UI.Krem, true);
            UI.Y(b.transform, TusAyar.Yazi(em[i].t), 17, 4, 94, 94, 26, TextAlignmentOptions.Center, UI.Altin, true);
        }
        emirR.gameObject.SetActive(false);

        // ---- birlik secilince kisa hatirlatma
        emirKisa = UI.R(kokT, "emirkisa", OA, new Vector2(0, 212), new Vector2(900, 58));
        UI.Resim(UI.Dolu(emirKisa, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
        for (int i = 0; i < 9; i++)
        {
            UI.Simge(emirKisa, em[i].s, 8 + i * 100, 13, 32, UI.Krem);
            UI.Golge(UI.Y(emirKisa, TusAyar.Yazi(em[i].t), 18, 46 + i * 100, 12, 50, 34, TextAlignmentOptions.Left, UI.Altin, true));
        }
        emirKisa.gameObject.SetActive(false);
    }

    const float KART_UST = 112;

    /// <summary>Kartlari ve altlarindaki komut hatirlatmasini dizer. Birlik cok olunca (ikiye bolunmus siniflar) kartlar incelir ki alttaki can gostergesine degmesin.</summary>
    void BirlikKur()
    {
        UI.Temizle(birlikR);
        kart.Clear();
        komutR = null;
        var l = sv.ordular[0].birlikler;
        float komut = KomutKur(0);
        float yer = UI.TuvalBoy.y - KART_UST - 166 - (komut > 0 ? komut + 8 : 0);
        float adim = Mathf.Clamp(yer / Mathf.Max(1, l.Count), 34, 71), h = adim - 5;
        foreach (var b in l) kart.Add(KartKur(b, kart.Count * adim, h));
        if (komutR) komutR.anchoredPosition = new Vector2(0, -(kart.Count * adim + 4));
    }

    /// <summary>Test: kartlari hemen yeniden dizer.</summary>
    public void BirlikYenile() => BirlikKur();

    BirlikKart KartKur(Birlik b, float y, float h)
    {
        bool dar = h < 58;
        var z = UI.Resim(UI.K(birlikR, "birlik " + b.ad, 0, y, 268, h), "kart", null, true, true);
        UI.Tikla(z, () => k.SecBirlik(b, Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed), null, null);
        var t = z.transform;
        float sb = dar ? Mathf.Min(26, h - 8) : 38, ust = dar ? (h - 5 - 24) / 2 : 5;
        UI.Simge(t, Parca.SinifSimge(b.sinif), 12, dar ? (h - 4 - sb) / 2 : 12, sb, UI.Altin);
        float x = dar ? 46 : 60;
        var ad = UI.Y(t, $"{UI.B(TusAyar.Yazi(BirlikTus(b)), UI.Altin)}  {b.ad}", dar ? 17 : 18, x, ust, dar ? 138 : 144, dar ? 24 : 27, TextAlignmentOptions.Left, UI.Krem, true);
        ad.fontSizeMin = 12.5f;
        var q = new BirlikKart { b = b, z = z };
        q.n = UI.Y(t, "", dar ? 21 : 25, 208, dar ? ust : 3, 48, dar ? 24 : 32, TextAlignmentOptions.Right, UI.Krem, true);
        float iy = dar ? ust + 3 : h - 35;
        q.emir = UI.Simge(t, EmirS[0], dar ? 186 : 60, iy, dar ? 18 : 20, UI.Soluk);
        if (!dar)
        {
            q.durum = UI.Y(t, "", 15.5f, 84, iy - 2, 94, 24, TextAlignmentOptions.Left, UI.Soluk);
            q.duzen = UI.Simge(t, DuzenS[0], 186, iy, 20, UI.Soluk);
            q.ates = UI.Simge(t, "emir_ates", 214, iy, 20, UI.Soluk);
            q.ates.enabled = b.sinif == Sinif.Okcu || b.sinif == Sinif.AtliOkcu;
        }
        q.moral = UI.Cubuk(t, x, h - (dar ? 8 : 12), 254 - x, dar ? 5 : 7, UI.Yesil, 1);
        return q;
    }

    static string Mevcut(int bas, int yedek) => yedek > 0 ? $"başta {bas} · yedekte {yedek}" : $"başta {bas}";

    static void Ters(Image i, float o)
    {
        // sagdan sola bosalan cubuk
        var r = i.rectTransform;
        float v = 1 - Mathf.Clamp01(o);
        if (Mathf.Abs(r.anchorMin.x - v) < .0015f) return;
        r.anchorMin = new Vector2(v, 0);
        r.offsetMin = Vector2.zero;
    }

    void OrduTazele()
    {
        var a = sv.ordular[0];
        var b = sv.ordular[1];
        int ka = a.Kalan, kb = b.Kalan;
        if (son[0] != ka) { son[0] = ka; sayA.SetText("{0}", ka); }
        if (son[1] != kb) { son[1] = kb; sayB.SetText("{0}", kb); }
        int ya = SavasVeri.Yedek(a), yb = SavasVeri.Yedek(b);
        if (son[2] != ya + a.bas * 1000) { son[2] = ya + a.bas * 1000; yedA.text = Mevcut(a.bas, ya); }
        if (son[3] != yb + b.bas * 1000) { son[3] = yb + b.bas * 1000; yedB.text = Mevcut(b.bas, yb); }
        UI.Doldur(gucA, (ka + ya) / (float)Mathf.Max(1, a.bas + ya));
        Ters(gucB, (kb + yb) / (float)Mathf.Max(1, b.bas + yb));
        UI.Doldur(moralA, SavasVeri.Moral(a));
        Ters(moralB, SavasVeri.Moral(b));
        int s = (int)(sv.KusatmaMi ? Mathf.Max(0, Kusatma.Sure - sv.sure) : sv.sure);
        if (son[4] != s) { son[4] = s; zamanY.SetText("{0}:{1:00}", s / 60, s % 60); }
        if (sv.kusatma)
        {
            UI.Doldur(kapiI, sv.harita.kapi.can / Mathf.Max(1, sv.harita.kapi.canMax));
            UI.Doldur(avluI, sv.kusatma.ele);
            avluI.color = sv.kusatma.saldiran == 0 ? UI.Yesil : UI.Kirmizi;
            UI.Yaz(avluY, sv.kusatma.ele > 0 ? $"%{sv.kusatma.ele * 100:0}" : "—");
        }
        HedefTazele();
        if (birlikR) BirlikTazele();
    }

    /// <summary>Savasin ozel hedefi varsa (kamp, koy) guc cubugunun altinda ilerleme gosterir.</summary>
    void HedefTazele()
    {
        if (sv.KusatmaMi || !SavasVeri.Hedef(sv, out string ad, out float o, out bool iyi)) return;
        if (!hedefR)
        {
            hedefR = UI.R(gucA.canvas.transform, "hedef", OU, new Vector2(0, -112), new Vector2(420, 40));
            UI.Resim(UI.Dolu(hedefR, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
            UI.Simge(hedefR, "ik_odak", 0, 6, 28, UI.Altin);
            hedefI = UI.Cubuk(hedefR, SU, new Vector2(40, -12), new Vector2(380, 16), UI.Altin, out _);
            hedefY = UI.Y(hedefR, "", 16.5f, 40, 28, 380, 24, TextAlignmentOptions.Center, UI.Krem);
            UI.Golge(hedefY);
            mesajR.anchoredPosition = new Vector2(0, -186);
        }
        UI.Doldur(hedefI, o);
        hedefI.color = iyi ? UI.Yesil : UI.Kirmizi;
        UI.Yaz(hedefY, ad);
    }

    void BirlikTazele()
    {
        if (kart.Count != sv.ordular[0].birlikler.Count || komutAcik != KomutIpucu.Acik || komutR && komutOkcu != OkcuVar()) BirlikKur();
        int oz = 0;
        for (int i = 0; i < kart.Count; i++)
        {
            var q = kart[i];
            var b = q.b;
            int n = b.Sayi;
            if (q.son != n) { q.son = n; q.n.SetText("{0}", n); q.n.color = n == 0 ? UI.Kirmizi : UI.Krem; }
            bool sec = b.secili && n > 0;
            if (sec) oz |= 1 << i;
            int sb = n == 0 ? 2 : sec ? 1 : 0;
            if (q.sb != sb) { q.sb = sb; q.z.sprite = UI.S(sb == 1 ? "kart_secili" : "kart"); q.z.color = sb == 2 ? new Color(.6f, .6f, .6f, .55f) : new Color(1, 1, 1, sb == 1 ? 1 : .93f); }
            float m = SavasVeri.Moral(b);
            UI.Doldur(q.moral, n == 0 ? 0 : m);
            var r = m > .55f ? UI.Yesil : m > .3f ? UI.Altin : UI.Kirmizi;
            if (q.moral.color != r) q.moral.color = r;
            int se = n == 0 ? 9 : (int)b.emir;
            if (q.se != se) { q.se = se; if (q.durum) q.durum.text = n == 0 ? "Dağıldı" : EmirY[se]; q.emir.sprite = UI.S(EmirS[Mathf.Min(se, 4)]); q.emir.enabled = n > 0; }
            if (!q.duzen) continue;
            if (q.sd != (int)b.duzen) { q.sd = (int)b.duzen; q.duzen.sprite = UI.S(DuzenS[q.sd]); }
            int at = b.ates ? 1 : 0;
            if (q.sa != at) { q.sa = at; q.ates.sprite = UI.S(b.ates ? "emir_ates" : "emir_ateskes"); q.ates.color = b.ates ? UI.Soluk : UI.Kirmizi; }
        }
        if (oz == secOz) return;
        if (secOz >= 0) kisaT = 4.5f;
        secOz = oz;
        string ad = "";
        int say = 0, tum = 0;
        foreach (var q in kart) { if (q.b.Sayi == 0) continue; tum++; if (!q.b.secili) continue; say++; ad += (ad == "" ? "" : ", ") + q.b.ad; }
        secY.text = say == 0 ? "Birlik seçili değil" : "Emir alacak: " + (say == tum ? "bütün ordu" : ad);
    }

    void EmirTazele(float dt)
    {
        if (!emirR) return;
        bool v = k.komutaEkrani && !k.duraklat && !sonucAcik;
        if (emirR.gameObject.activeSelf != v) emirR.gameObject.SetActive(v);
        KomutTazele();
        // hatirlatma paneli kapaliysa secimden sonra tuslar kisaca gorunur
        kisaT -= dt;
        bool q = kisaT > 0 && !KomutIpucu.Acik && !v && sv.asama == Savas.Asama.Savas && !k.duraklat;
        if (emirKisa.gameObject.activeSelf != q) emirKisa.gameObject.SetActive(q);
    }
}
