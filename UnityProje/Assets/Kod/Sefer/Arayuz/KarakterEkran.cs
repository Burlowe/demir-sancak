using TMPro;
using UnityEngine;

/// <summary>Karakter: alti yetenek (etkileriyle), seviye ve deneyim, sefer istatistikleri.</summary>
public class KarakterEkran : SeferEkran
{
    public override string Ad => "Karakter";
    protected override Vector2 Boy => new Vector2(1560, 900);

    protected override void Kur()
    {
        var o = M.O;
        const float lw = 430;
        // kunye
        var k = UI.P(ic, 0, 0, lw, H);
        var t = k.transform;
        Parca.Arma(t, M.D.devletler[MotorKapi.OYUNCU].sancak ?? o.sancak, lw / 2 - 66, 22, 132);
        UI.Y(t, o.ad, 30, 20, 160, lw - 40, 42, TextAlignmentOptions.Center, UI.Altin, true);
        UI.Y(t, $"{Tanimlar.KrallikKisa[Mathf.Clamp(o.kultur, 0, 3)]} kökenli · {o.seviye}. seviye", 19, 20, 202, lw - 40, 28, TextAlignmentOptions.Center, UI.Soluk);
        UI.Cubuk(t, 40, 240, lw - 80, 16, UI.Altin, o.xp / Mathf.Max(1, M.SeviyeXp(o.seviye)));
        UI.Y(t, $"{o.xp:0} / {M.SeviyeXp(o.seviye):0} deneyim", 17, 20, 260, lw - 40, 26, TextAlignmentOptions.Center, UI.Soluk);
        UI.Ayrac(t, 24, 292, lw - 48);
        float y = 322;
        void S(string ad, string v, Color? c = null) { Parca.Satir(t, ad, v, 28, y, lw - 56, c); y += 34; }
        S("Can", $"%{o.can * 100:0}", o.can < .4f ? UI.Kirmizi : UI.Krem);
        S("İtibar", $"{o.itibar:0}", o.itibar < 0 ? UI.Kirmizi : UI.Yesil);
        S("Zafer / yenilgi", $"{o.kazanilan} / {o.kaybedilen}");
        S("Elinle devirdiğin", UI.Sayi(o.devirdigi));
        S("Fethedilen yer", o.fethedilen.ToString());
        S("Kazanılan turnuva", o.turnuva.ToString());
        S("Kaybedilen asker", UI.Sayi(o.toplamKayip));
        S("Toplam kazanç", UI.Sayi((float)o.toplamKazanc) + " altın");
        S("Oynanan süre", Parca.OynananSure(M.D.oynanan));

        // yetenekler
        float x = lw + 20, w = W - x;
        var p_ = UI.P(ic, x, 0, w, H);
        t = p_.transform;
        UI.Baslik(t, "Yetenekler", 24, 14, w - 48);
        UI.Y(t, o.puan > 0 ? $"{o.puan} puan dağıtabilirsin" : "Her seviyede 1 puan kazanırsın", 20, w - 424, 16, 400, 30, TextAlignmentOptions.Right, o.puan > 0 ? UI.Altin : UI.Soluk, o.puan > 0);
        float rh = (H - 74) / 6;
        for (int i = 0; i < 6; i++)
        {
            int q = i;
            int v = o.yetenek[i];
            var r = UI.P(t, 20, 62 + i * rh, w - 40, rh - 8, "kart").transform;
            float ry = (rh - 8 - 64) / 2;
            UI.Simge(r, "yet_" + i, 20, ry + 4, 56, UI.Altin);
            UI.Y(r, Parca.YetenekAd[i], 22, 96, ry - 6, 220, 32, TextAlignmentOptions.Left, UI.Krem, true);
            // on kademelik gosterge
            for (int n = 0; n < 10; n++) UI.Resim(UI.K(r, "kademe", 96 + n * 21, ry + 34, 17, 17), n < v ? "onay_dolu" : "onay_bos", n < v ? Color.white : new Color(1, 1, 1, .55f)).sprite = UI.S("daire");
            for (int n = 0; n < 10; n++) r.GetChild(2 + n).GetComponent<UnityEngine.UI.Image>().color = n < v ? UI.Altin : new Color(.30f, .24f, .17f);
            float ex = 336, ew = w - 40 - ex - 96;
            UI.Y(r, (v > 0 ? "" : "Etkisi yok. ") + (v > 0 ? M.YetenekAciklama((Yetenek)i, v) : ""), 18, ex, ry - 8, ew, 38, TextAlignmentOptions.Left, UI.Krem).enableAutoSizing = true;
            if (v < 10) UI.Y(r, "Sonraki: " + M.YetenekAciklama((Yetenek)i, v + 1), 16.5f, ex, ry + 32, ew, 36, TextAlignmentOptions.Left, UI.Soluk);
            else UI.Y(r, "En üst kademe", 16.5f, ex, ry + 32, ew, 30, TextAlignmentOptions.Left, UI.Altin);
            var b = UI.D(r, "", w - 40 - 76, ry + 4, 56, 56, () => A.Yap(M.YetenekArtir((Yetenek)q), "kusan"), DTur.Ana, 0, "ik_arti");
            b.name = "dugme yetenek " + i;
            UI.Kosul(b, v >= 10 ? "En üst kademedesin." : o.puan <= 0 ? "Yetenek puanın yok." : null);
        }
    }
}
