using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Savas ici arayuz. Bu dosya: kurulum ve dongu. Parcalar: Durum (can, silah), Ordu (guc, birlikler, emirler), Olay (geri bildirim), Ekran (duraklatma, istatistik, sonuc).
/// Sik degisen bolumler ayri alt tuvallerdedir; metinler yalniz deger degisince yazilir.
/// </summary>
public partial class SavasArayuz : MonoBehaviour
{
    Savas sv;
    OyuncuKontrol k;
    RectTransform kok, hud;
    float yavasT;
    bool sonucAcik;

    static readonly Vector2 SA = Vector2.zero, SGA = new Vector2(1, 0), SU = new Vector2(0, 1), SGU = Vector2.one, OA = new Vector2(.5f, 0), OU = new Vector2(.5f, 1), O = new Vector2(.5f, .5f);

    /// <summary>Imlec bir arayuz parcasinin ustunde mi.</summary>
    public static bool FareArayuzde => EventSystem.current && EventSystem.current.IsPointerOverGameObject();

    public void Kur(Savas s)
    {
        sv = s;
        k = s.kontrol;
        s.arayuz = this;
        var c = UI.Tuval("SavasArayuz", 10);
        c.transform.SetParent(transform);
        kok = (RectTransform)c.transform;
        YaraKur();
        hud = UI.Dolu(kok, "hud");
        NisanKur();
        DurumKur();
        if (!s.DuelloMu) OrduKur();
        OlayKur();
        KurulumKur();
        tusSurum = TusAyar.Surum;
        YavasTazele();
    }

    void Update()
    {
        if (!sv || !k) return;
        float dt = Time.unscaledDeltaTime;
        Girdi();
        var p = k.p;
        bool canli = p && p.Canli;
        DurumTazele(p, canli);
        NisanTazele(p, canli, dt);
        OlayTazele(p, canli, dt);
        yavasT -= dt;
        if (yavasT < 0) { yavasT = .2f; YavasTazele(); }
        if (!sv.DuelloMu) EmirTazele(dt);
        KurulumTazele();
        Istatistik(k.istatistik && sv.asama != Savas.Asama.Bitti && !k.duraklat);
        BitisTazele();
    }

    void Girdi()
    {
        var kb = Keyboard.current;
        if (kb == null || k.otomatik || TusYakala.Bekliyor) return;
        if (kb.escapeKey.wasPressedThisFrame && !sonucAcik) { if (!Kutu.Geri()) Duraklat(!k.duraklat || altP); }
        if (sv.asama == Savas.Asama.Kurulum && kb.enterKey.wasPressedThisFrame && !k.duraklat) sv.Basla();
    }

    void BitisTazele()
    {
        if (sv.asama != Savas.Asama.Bitti || sonucAcik) return;
        if (sv.bitisT < 1.4f) Time.timeScale = .35f;
        else if (!k.duraklat) Time.timeScale = 1;
        if (sv.bitisT > 4.2f) Sonuc();
    }

    void YavasTazele()
    {
        if (tusSurum != TusAyar.Surum) TuslarDegisti();
        if (!sv.DuelloMu) OrduTazele();
    }

    void OnApplicationFocus(bool f)
    {
        if (!f && !OtoTest.Acik && !ArayuzTest.Acik && sv && k && !k.duraklat && !sonucAcik && sv.asama != Savas.Asama.Bitti && !Application.isEditor) Duraklat(true);
    }

    // ---------------------------------------------------------------- kurulum asamasi
    RectTransform kurulumR;

    void KurulumKur()
    {
        if (sv.asama != Savas.Asama.Kurulum) return;
        bool d = sv.DuelloMu;
        kurulumR = UI.R(hud, "kurulum", OA, new Vector2(0, d ? 210 : 196), new Vector2(d ? 620 : 1060, d ? 92 : 128));
        UI.Resim(UI.Dolu(kurulumR, "golge", -24, -28, -24, -20), "golge", null, true);
        UI.Resim(UI.Dolu(kurulumR, "zemin"), "ipucu", null, true);
        float w = kurulumR.sizeDelta.x;
        TusKap(kurulumR, "Enter", w / 2 - (d ? 210 : 170), 20, 88, 44);
        UI.Y(kurulumR, d ? "Düelloyu başlat" : "Savaşı başlat", 27, w / 2 - (d ? 106 : 66), 20, 340, 44, TextAlignmentOptions.Left, UI.Krem, true);
        if (!d) UI.Y(kurulumR, $"Hazırlık: {B(Tus.Birlik1)} {B(Tus.Birlik2)} {B(Tus.Birlik3)} {B(Tus.Birlik4)} {B(Tus.Birlik5)} ile birlik seç, {B(Tus.Ilerle)} basılıyken yer göster, {B(Tus.DuzenSaf)} {B(Tus.DuzenKalkan)} {B(Tus.DuzenKama)} {B(Tus.DuzenGenis)} ile düzen ver. İlk emir savaşı başlatır.", 19, 30, 76, w - 60, 34, TextAlignmentOptions.Center, UI.Soluk);
    }

    static string B(Tus t) => UI.B(TusAyar.Yazi(t), UI.Altin);

    void KurulumTazele()
    {
        if (!kurulumR) return;
        bool v = sv.asama == Savas.Asama.Kurulum && !k.komutaEkrani;
        if (kurulumR.gameObject.activeSelf != v) kurulumR.gameObject.SetActive(v);
        if (sv.asama != Savas.Asama.Kurulum) { Destroy(kurulumR.gameObject); kurulumR = null; }
    }

    /// <summary>Klavye tusu gorunumlu etiket.</summary>
    static TextMeshProUGUI TusKap(Transform e, string m, float x, float y, float w, float h)
    {
        var r = UI.K(e, "tus", x, y, w, h);
        UI.Resim(r, "dugme", null, true);
        return UI.Y(r, m, h * .44f, 5, 0, w - 10, h - 4, TextAlignmentOptions.Center, UI.Altin, true);
    }
}
