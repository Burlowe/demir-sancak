using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Oyuncu bir kaleyi kusatirken gorunen panel: hazirlik, durum ve hucum / birak kararlari.</summary>
public class KusatmaPaneli
{
    readonly RectTransform r;
    readonly TextMeshProUGUI baslik, durum;
    readonly Image arma, hazir;
    readonly Button hucum;
    readonly TextMeshProUGUI sans;
    float sansT;
    static MotorKapi M => MotorKapi.M;

    public KusatmaPaneli(RectTransform e, SeferArayuz a)
    {
        r = UI.R(e, "kusatma", new Vector2(.5f, 0), new Vector2(0, 92), new Vector2(620, 212));
        UI.Resim(UI.Dolu(r, "golge", -30, -34, -30, -26), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(r, "mese", 2, 2, 2, 2), "doku_mese", null, true);
        UI.Resim(UI.Dolu(r, "cerceve"), "ipucu", new Color(1, 1, 1, 1), true).fillCenter = false;
        arma = UI.Resim(UI.K(r, "arma", 22, 18, 64, 64), null);
        baslik = UI.Y(r, "", 25, 100, 14, 290, 34, TextAlignmentOptions.Left, UI.Altin, true);
        durum = UI.Y(r, "", 18.5f, 100, 50, 500, 84, TextAlignmentOptions.TopLeft, UI.Krem);
        hazir = UI.Cubuk(r, 22, 92, 64, 14, UI.Altin, 0);
        IpucuBag.Bagla(hazir.transform.parent.parent.gameObject, () => "Kuşatma hazırlığı: koçbaşı ve merdivenler");
        hucum = UI.D(r, "Hücum et", 22, 146, 280, 50, () => { if (a.Yap(M.KusatmaHucum())) a.Tazele(); }, DTur.Ana, 0, "emir_hucum");
        UI.D(r, "Kuşatmayı kaldır", 318, 146, 280, 50, () => Kutu.Onay("Kuşatmayı kaldır", "Ordun kaleden çekilecek ve hazırlıklar boşa gidecek.", "Kaldır", () => { M.KusatmaBirak(); a.Tazele(); }), DTur.Normal, 0, "emir_cekil");
        sans = UI.Y(r, "", 18.5f, 340, 14, 258, 34, TextAlignmentOptions.Right, UI.Soluk, true);
        IpucuBag.Bagla(hucum.gameObject, () => hucum.interactable ? "Hücum: karşılaşma penceresi açılır, komutayı alabilir ya da otomatik çözebilirsin." : "Koçbaşı ve merdivenler hazır olmadan hücum edilemez.");
        r.gameObject.SetActive(false);
    }

    public void Tazele()
    {
        var g = M.G;
        bool v = g.durum == GrupDurum.Kusat && g.hedefId >= 0;
        if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v);
        if (!v) return;
        var y = M.D.yerlesimler[g.hedefId];
        arma.sprite = SancakUret.Arma(M.D.devletler[y.devlet].sancak);
        UI.Yaz(baslik, y.ad + " kuşatması");
        UI.Yaz(durum, M.KusatmaDurumu());
        UI.Doldur(hazir, M.KusatmaHazirlik());
        hucum.interactable = y.kusatmaAsama >= 1;
        if (Time.unscaledTime < sansT) return;
        sansT = Time.unscaledTime + 3;
        float q = M.HucumSansi(y.id);
        sans.text = $"Kazanma şansı {UI.B($"%{q * 100:0}", q > .6f ? UI.Yesil : q > .4f ? UI.Altin : UI.Kirmizi)}";
    }
}
