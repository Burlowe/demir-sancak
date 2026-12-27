using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Savas arayuzu: nisangah ve yon oklari, vurus/savunma geri bildirimi, mesajlar, dusenler listesi, etkilesim.</summary>
public partial class SavasArayuz
{
    // ---- nisan
    RectTransform nisanR;
    readonly RectTransform[] cizgi = new RectTransform[4];
    readonly Image[] cizgiI = new Image[4], yonI = new Image[4];
    Image tehI, vurI, yaraYon, yaraI, parI;
    float vurT, yaraT, yaraYonT, yaraYonA, parT;
    // ---- mesaj
    RectTransform mesajR;
    CanvasGroup mesajG;
    TextMeshProUGUI mesaj;
    Image mesajS;
    readonly Queue<(string m, int r)> sira = new Queue<(string, int)>();
    float mesajT;
    // ---- havuzlar
    class Sayi { public TextMeshProUGUI t; public float s; }
    class Dusen { public RectTransform r, z; public TextMeshProUGUI a, b; public Image s; public CanvasGroup g; public float t, y; }
    readonly Sayi[] sayi = new Sayi[8];
    readonly Dusen[] dusen = new Dusen[6];
    readonly List<Dusen> acikD = new List<Dusen>();
    int sayiI;
    // ---- etkilesim
    RectTransform etkR;
    TextMeshProUGUI etkY, etkT;
    string etkSon;
    TextMeshProUGUI bilgiY;

    void YaraKur()
    {
        var r = UI.AltTuval(kok, "yara");
        yaraI = UI.Resim(UI.Dolu(r, "vinyet"), "vinyet", new Color(.50f, .05f, .02f, 0));
    }

    void NisanKur()
    {
        var t = UI.AltTuval(hud, "nisan");
        nisanR = UI.R(t, "merkez", O, Vector2.zero, new Vector2(10, 10));
        for (int i = 0; i < 4; i++)
        {
            cizgi[i] = UI.R(nisanR, "c" + i, O, Vector2.zero, i % 2 == 0 ? new Vector2(12, 2.5f) : new Vector2(2.5f, 12));
            cizgiI[i] = UI.Resim(cizgi[i], null, new Color(1, .96f, .85f, .8f));
        }
        float[] ac = { -90, 90, 0, 180 };
        for (int i = 0; i < 4; i++)
        {
            var r = UI.R(nisanR, "y" + i, O, Vector2.zero, new Vector2(104, 104));
            r.localRotation = Quaternion.Euler(0, 0, ac[i]);
            yonI[i] = UI.Resim(r, "yay_ok", new Color(1, 1, 1, 0));
        }
        tehI = UI.Resim(UI.R(nisanR, "tehdit", O, Vector2.zero, new Vector2(146, 146)), "yay_ok", new Color(.95f, .25f, .15f, 0));
        vurI = UI.Resim(UI.R(nisanR, "vurus", O, Vector2.zero, new Vector2(58, 58)), "ik_kapat", new Color(1, 1, 1, 0));
        parI = UI.Resim(UI.R(nisanR, "savunma", O, Vector2.zero, new Vector2(120, 120)), "halka", new Color(.6f, .85f, 1, 0));
        yaraYon = UI.Resim(UI.R(nisanR, "yarayon", O, Vector2.zero, new Vector2(290, 290)), "yay_ok", new Color(.9f, .2f, .12f, 0));
    }

    void OlayKur()
    {
        var t = UI.AltTuval(hud, "olay");
        // mesaj
        mesajR = UI.R(t, "mesaj", OU, new Vector2(0, sv.KusatmaMi ? -186 : -128), new Vector2(760, 54));
        mesajG = mesajR.gameObject.AddComponent<CanvasGroup>();
        mesajG.alpha = 0;
        UI.Resim(UI.Dolu(mesajR, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
        mesaj = UI.Yazi(mesajR, "", 28, O, Vector2.zero, new Vector2(1100, 50), TextAlignmentOptions.Center, UI.Krem, true);
        mesaj.textWrappingMode = TextWrappingModes.NoWrap;
        UI.Golge(mesaj);
        mesajS = UI.Simge(mesajR, "olay_0", 0, 10, 32);
        // dusenler
        var dk = UI.R(t, "dusenler", SGU, new Vector2(-20, -112), new Vector2(420, 260));
        for (int i = 0; i < dusen.Length; i++)
        {
            var r = UI.R(dk, "d" + i, SGU, Vector2.zero, new Vector2(420, 32));
            var z = UI.Resim(UI.R(r, "zemin", SGU, new Vector2(8, -1), new Vector2(420, 30), new Vector2(0, 1)), "gecis", new Color(.03f, .02f, .015f, .86f)).rectTransform;
            z.localScale = new Vector3(-1, 1, 1);
            var d = new Dusen { r = r, z = z, g = r.gameObject.AddComponent<CanvasGroup>() };
            d.a = UI.Y(r, "", 18, 0, 0, 190, 32, TextAlignmentOptions.Right);
            d.s = UI.Simge(r, "s_olu", 197, 5, 22, UI.Krem);
            d.b = UI.Y(r, "", 18, 226, 0, 188, 32, TextAlignmentOptions.Left);
            UI.Golge(d.a);
            UI.Golge(d.b);
            r.gameObject.SetActive(false);
            dusen[i] = d;
        }
        // hasar sayilari
        for (int i = 0; i < sayi.Length; i++)
        {
            var y = UI.Yazi(t, "", 26, O, Vector2.zero, new Vector2(300, 40), TextAlignmentOptions.Left, UI.Krem, true);
            UI.Golge(y);
            y.gameObject.SetActive(false);
            sayi[i] = new Sayi { t = y };
        }
        // etkilesim
        etkR = UI.R(t, "etkilesim", OA, new Vector2(0, 150), new Vector2(560, 52));
        UI.Resim(UI.Dolu(etkR, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
        etkT = TusKap(etkR, TusAyar.Yazi(Tus.Etkilesim), 0, 4, 48, 44);
        etkY = UI.Yazi(etkR, "", 24, new Vector2(0, .5f), new Vector2(60, 0), new Vector2(620, 44), TextAlignmentOptions.Left, UI.Krem, true);
        etkY.textWrappingMode = TextWrappingModes.NoWrap;
        UI.Golge(etkY);
        etkR.gameObject.SetActive(false);
        bilgiY = UI.Yazi(t, "", 21, O, new Vector2(0, -112), new Vector2(700, 60), TextAlignmentOptions.Center, UI.Altin, true);
        UI.Golge(bilgiY);
    }

    // ---------------------------------------------------------------- nisan
    void NisanTazele(Savasci p, bool canli, float dt)
    {
        bool v = canli && sv.asama != Savas.Asama.Bitti && !k.komutaEkrani && !k.duraklat;
        if (nisanR.gameObject.activeSelf != v) nisanR.gameObject.SetActive(v);
        if (!v) return;
        var t = p.Sil;
        bool m = t.Menzilli || SavasVeri.KarTopuMod(sv);
        float ar = m ? 6 + p.SacilmaDerece(p.eylem == Eylem.YayGer ? p.ger : 1) * 13 : 7;
        var cr = new Color(1, .96f, .85f, m ? .92f : .34f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90 * Mathf.Deg2Rad;
            cizgi[i].anchoredPosition = Vector2.Lerp(cizgi[i].anchoredPosition, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ar + 6), dt * 14);
            if (cizgiI[i].color != cr) cizgiI[i].color = cr;
        }
        bool sav = p.eylem == Eylem.Savun;
        var y = sav ? p.savunYon : p.Saldiriyor ? p.saldiriYon : k.yon;
        var ana = sav ? new Color(.55f, .80f, 1) : p.eylem == Eylem.Hazir ? new Color(1, .78f, .34f) : new Color(1, .95f, .82f);
        for (int i = 0; i < 4; i++)
        {
            float a = m ? 0 : i == (int)y ? sav || p.Saldiriyor ? .95f : .36f : 0;
            ana.a = Mathf.Lerp(yonI[i].color.a, a, dt * 16);
            if (ana.a > .003f || yonI[i].color.a > 0) yonI[i].color = ana;
        }
        var th = k.otomatik ? null : k.Tehdit();
        float ta = 0;
        if (th)
        {
            float g = th.saldiriYon == Yon.Sag ? 90 : th.saldiriYon == Yon.Sol ? -90 : th.saldiriYon == Yon.Ust ? 0 : 180;
            tehI.rectTransform.localRotation = Quaternion.Euler(0, 0, g);
            ta = th.eylem == Eylem.Vur ? .95f : .6f;
        }
        tehI.color = new Color(.96f, .27f, .16f, Mathf.Lerp(tehI.color.a, ta, dt * 14));
        vurT = Mathf.MoveTowards(vurT, 0, dt * 3.4f);
        var vc = vurI.color;
        vc.a = vurT * .9f;
        vurI.color = vc;
        vurI.rectTransform.localScale = Vector3.one * (1.35f - vurT * .45f);
        parT = Mathf.MoveTowards(parT, 0, dt * 2.6f);
        parI.color = new Color(.62f, .86f, 1, parT * .85f);
        parI.rectTransform.localScale = Vector3.one * (1.9f - parT * .9f);
        yaraYonT = Mathf.MoveTowards(yaraYonT, 0, dt * .8f);
        yaraYon.color = new Color(.92f, .2f, .12f, Mathf.Clamp01(yaraYonT) * .65f);
        if (yaraYonT > 0) yaraYon.rectTransform.localRotation = Quaternion.Euler(0, 0, yaraYonA + k.kSapma);
    }

    // ---------------------------------------------------------------- dongu
    void OlayTazele(Savasci p, bool canli, float dt)
    {
        // ekran kenari: yara ve dusuk can
        yaraT = Mathf.MoveTowards(yaraT, 0, dt * 1.2f);
        float dus = canli ? Mathf.Clamp01(1 - p.can / Mathf.Max(1, p.canMax) * 2.8f) * (.42f + .12f * Mathf.Sin(Time.unscaledTime * 4)) : 0;
        float ya = Mathf.Clamp01(yaraT * .8f + dus);
        if (Mathf.Abs(yaraI.color.a - ya) > .004f) yaraI.color = new Color(.50f, .05f, .02f, ya);
        bool yv = ya > .004f;
        if (yaraI.enabled != yv) yaraI.enabled = yv;

        // mesaj sirasi
        mesajT -= dt;
        if (mesajT < .4f && sira.Count > 0) MesajKoy();
        float ma = Mathf.Clamp01(mesajT * 2.4f);
        if (Mathf.Abs(mesajG.alpha - ma) > .004f) mesajG.alpha = ma;

        for (int i = acikD.Count - 1; i >= 0; i--)
        {
            var d = acikD[i];
            d.t -= dt;
            if (d.t < 0) { d.r.gameObject.SetActive(false); acikD.RemoveAt(i); continue; }
            d.y = Mathf.Lerp(d.y, (acikD.Count - 1 - i) * 34, Mathf.Min(1, dt * 12));
            d.r.anchoredPosition = new Vector2(0, -d.y);
            d.g.alpha = Mathf.Clamp01(d.t * 2);
        }
        for (int i = 0; i < sayi.Length; i++)
        {
            var s = sayi[i];
            if (s.s <= 0) continue;
            s.s -= dt;
            if (s.s <= 0) { s.t.gameObject.SetActive(false); continue; }
            s.t.rectTransform.anchoredPosition += new Vector2(0, dt * 46);
            s.t.alpha = Mathf.Clamp01(s.s * 2.4f);
        }

        // etkilesim ve kisa bilgi
        string e = sv.asama == Savas.Asama.Savas && !k.komutaEkrani && !k.duraklat ? k.etkilesim : "";
        if (e != etkSon)
        {
            etkSon = e;
            bool v = !string.IsNullOrEmpty(e);
            etkR.gameObject.SetActive(v);
            if (v)
            {
                etkY.text = e;
                float w = etkY.GetPreferredValues(e).x + 64;
                etkR.sizeDelta = new Vector2(w, 52);
            }
        }
        string b = !canli && !sv.DuelloMu && sv.asama == Savas.Asama.Savas ? "Düştün. Sol ve sağ tuşla başka bir askeri izle." : canli && p.Sil.tip == SilahTip.Arbalet && !p.yuklu ? "Kuruluyor..." : "";
        UI.Yaz(bilgiY, b);
    }

    void MesajKoy()
    {
        var (m, r) = sira.Dequeue();
        mesaj.text = m;
        mesaj.color = r == 0 ? UI.Renk2("C3E39C") : r == 1 ? UI.Renk2("F59478") : r == 3 ? UI.Altin : UI.Krem;
        mesajS.sprite = UI.S(r == 0 ? "olay_1" : r == 1 ? "olay_2" : r == 3 ? "ik_nara" : "olay_0");
        mesajS.color = mesaj.color;
        float w = mesaj.GetPreferredValues(m).x;
        mesajR.sizeDelta = new Vector2(w + 96, 54);
        mesaj.rectTransform.anchoredPosition = new Vector2(20, 0);
        ((RectTransform)mesajS.transform).anchoredPosition = new Vector2(8, -10);
        mesajT = sira.Count > 1 ? 1.9f : 3.4f;
    }

    // ---------------------------------------------------------------- savasin cagirdigi olaylar
    /// <summary>r: 0 iyi, 1 kotu, 2 bilgi, 3 emir (hemen gosterilir).</summary>
    public void Bildir(string m, int r)
    {
        if (r == 3) { sira.Clear(); mesajT = 0; }
        if (sira.Count < 5) sira.Enqueue((m, r));
    }

    /// <summary>Siradaki yaziyi verir; ekranda duranlari bir satir yukari iter ki ust uste binmesin.</summary>
    Sayi SayiAl()
    {
        for (int i = 0; i < sayi.Length; i++) if (sayi[i].s > 0) sayi[i].t.rectTransform.anchoredPosition += new Vector2(0, 36);
        var s = sayi[sayiI];
        sayiI = (sayiI + 1) % sayi.Length;
        return s;
    }

    public void VurusIsareti(float d, bool kafa, float mesafe)
    {
        vurT = 1;
        vurI.color = kafa ? new Color(1, .75f, .25f) : Color.white;
        var s = SayiAl();
        s.s = .95f;
        s.t.gameObject.SetActive(true);
        s.t.fontSize = kafa ? 32 : 26;
        s.t.color = kafa ? UI.Altin : UI.Krem;
        int h = Mathf.RoundToInt(d), u = Mathf.RoundToInt(mesafe);
        if (kafa) { if (u > 25) s.t.SetText("Kafa! {0}  <size=72%>{1} m</size>", h, u); else s.t.SetText("Kafa! {0}", h); }
        else if (u > 25) s.t.SetText("{0}  <size=72%>{1} m</size>", h, u);
        else s.t.SetText("{0}", h);
        s.t.rectTransform.anchoredPosition = new Vector2(Random.Range(190f, 214f), 18);
    }

    public void Engellendi() { vurT = .8f; vurI.color = new Color(.6f, .75f, 1); }

    public void Engelledi(bool tam)
    {
        parT = tam ? 1 : .55f;
        if (!tam) return;
        var s = SayiAl();
        s.s = 1.1f;
        s.t.gameObject.SetActive(true);
        s.t.fontSize = 28;
        s.t.color = UI.Mavi;
        s.t.text = "Kusursuz!";
        s.t.rectTransform.anchoredPosition = new Vector2(200, 18);
    }

    public void Yara(float d, Vector3 n)
    {
        yaraT = Mathf.Min(1, yaraT + d / 45);
        var y = Geo.Duz(n - k.p.Konum);
        if (y.sqrMagnitude > .1f) { yaraYonA = -Birlik.Aci(y); yaraYonT = 1; }
    }

    public void AtYara() => yaraT = Mathf.Max(yaraT, .18f);

    public void OlumEkle(Savasci v, Savasci o)
    {
        if (sv.DuelloMu) return;
        bool bizim = o.takim == 0, oy = v && v.oyuncu || o.oyuncu;
        if (!oy && acikD.Count > 3 && Random.value < .6f) return;
        Dusen d = null;
        foreach (var q in dusen) if (!q.r.gameObject.activeSelf) { d = q; break; }
        if (d == null) { d = acikD[0]; acikD.RemoveAt(0); }
        Color biz = SavasVeri.Renk(sv, 0), on = SavasVeri.Renk(sv, 1);
        d.a.text = v ? v.ad : "Düşüş";
        d.b.text = o.ad;
        d.a.color = Color.Lerp(bizim ? on : biz, Color.white, .52f);
        d.b.color = Color.Lerp(bizim ? biz : on, Color.white, .52f);
        d.a.fontStyle = d.b.fontStyle = oy ? FontStyles.Bold : FontStyles.Normal;
        d.s.color = oy ? UI.Altin : UI.Krem;
        // sagdan sola dizilir: dusen, kurukafa, deviren
        float wb = Mathf.Min(d.b.GetPreferredValues(d.b.text).x + 4, 188), wa = Mathf.Min(d.a.GetPreferredValues(d.a.text).x + 4, 188);
        d.b.rectTransform.anchoredPosition = new Vector2(420 - 8 - wb, 0);
        d.b.rectTransform.sizeDelta = new Vector2(wb, 32);
        d.s.rectTransform.anchoredPosition = new Vector2(420 - 8 - wb - 30, -5);
        d.a.rectTransform.anchoredPosition = new Vector2(420 - 8 - wb - 38 - wa, 0);
        d.a.rectTransform.sizeDelta = new Vector2(wa, 32);
        d.z.sizeDelta = new Vector2(wa + wb + 210, 30);
        d.t = oy ? 7 : 4;
        d.y = 0;
        // eskiler hemen bir satir iner: ust uste binmez
        for (int i = 0; i < acikD.Count; i++) acikD[i].y = (acikD.Count - i) * 34;
        d.r.gameObject.SetActive(true);
        acikD.Add(d);
    }
}
