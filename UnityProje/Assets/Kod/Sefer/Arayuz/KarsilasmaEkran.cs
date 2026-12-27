using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Haritada iki ordu karsilasinca acilan karar penceresi: iki tarafin dizilimi, guc cubugu, kazanma sansi ve secenekler.</summary>
public class KarsilasmaEkran : SeferEkran
{
    readonly Karsilasma k;
    public KarsilasmaEkran(Karsilasma k) { this.k = k; }

    public override string Ad => k.baslik;
    public override bool Kapatilir => false;
    protected override Vector2 Boy => new Vector2(1320, 880);
    protected override float Karart => .45f;

    protected override void Kur()
    {
        // anlatim
        var y = UI.Yaprak(ic, 0, 0, W, 104);
        UI.Y(y, k.metin, 22, 40, 18, W - 80, 68, TextAlignmentOptions.Center, UI.Murekkep);

        // iki taraf
        float w = (W - 40) / 2;
        Taraf(0, 118, w, true);
        Taraf(w + 40, 118, w, false);

        // guc ve sans
        var g = UI.K(ic, "guc", 0, 566, W, 96);
        var bs = M.D.devletler[MotorKapi.OYUNCU].sancak ?? M.O.sancak;
        int ddv = DusmanDevlet();
        Parca.GucCubugu(g, 0, 40, W, 24, k.bizGuc, k.onlarGuc, Parca.Parlak(bs.renkA), Parca.DevletRenk(ddv) * new Color(.9f, .9f, .9f));
        UI.Y(g, $"Gücümüz  {k.bizGuc:0}", 20, 0, 6, 300, 30, TextAlignmentOptions.Left, UI.Krem, true);
        UI.Y(g, $"Düşman gücü  {k.onlarGuc:0}", 20, W - 300, 6, 300, 30, TextAlignmentOptions.Right, UI.Krem, true);
        float s = k.kazanmaSansi;
        string sozle = s > .85f ? "Zafer neredeyse kesin" : s > .62f ? "Üstünüz" : s > .42f ? "Denk bir savaş" : s > .2f ? "Zor bir savaş" : "Umutsuz görünüyor";
        UI.Y(g, $"{sozle}  {UI.B($"%{s * 100:0}", s > .6f ? UI.Yesil : s > .4f ? UI.Altin : UI.Kirmizi)}", 22, W / 2 - 260, 4, 520, 32, TextAlignmentOptions.Center, UI.Krem, true);
        UI.Y(g, $"Arazi: {AraziAd(k.arazi)}  ·  Hava: {Parca.HavaAd[Mathf.Clamp(M.D.hava, 0, 4)].ToLower(UI.Tr)}  ·  Tahmin otomatik savaş içindir; komutayı alırsan sonucu sen belirlersin.", 17, 0, 70, W, 26, TextAlignmentOptions.Center, UI.Soluk);

        Secenekler();
    }

    static string AraziAd(Arazi a) => a switch { Arazi.Orman => "orman", Arazi.Bozkir => "bozkır", Arazi.Kar => "karlı düzlük", Arazi.KarOrman => "karlı orman", Arazi.Tepe => "tepelik", Arazi.Dag => "dağ geçidi", Arazi.Kiyi => "kıyı", _ => "ova" };

    int DusmanDevlet()
    {
        var g = k.dusmanGrup >= 0 ? SeferMotoru.I.GrupBul(k.dusmanGrup) : null;
        if (g != null) return g.devlet;
        if (k.kamp >= 0) return MotorKapi.HAYDUT;
        foreach (int i in k.dusmanlar) { var q = SeferMotoru.I.GrupBul(i); if (q != null) return q.devlet; }
        return k.yerlesim >= 0 ? M.D.yerlesimler[k.yerlesim].devlet : MotorKapi.HAYDUT;
    }

    /// <summary>Yerlesimin garnizonu hangi yanda savasiyor? Suren savasa katilirken bizim sayimiz garnizonu iceriyorsa bizdedir.</summary>
    bool GarnizonBizde()
    {
        if (k.tur != KarsilasmaTur.SavasaKatil) return k.tur == KarsilasmaTur.KaleSavunmasi || k.tur == KarsilasmaTur.KoySavunmasi || k.tur == KarsilasmaTur.GrubaSaldirdin;
        int n = 1 + SeferMotoru.Say(M.G.askerler);
        foreach (int id in k.dostlar) { var g = SeferMotoru.I.GrupBul(id); if (g != null) n += SeferMotoru.Say(g.askerler); }
        return k.bizSayi > n;
    }

    void Taraf(float x, float y, float w, bool biz)
    {
        var p_ = UI.P(ic, x, y, w, 434);
        var t = p_.transform;
        var l = new List<List<AskerYigin>>();
        var adlar = new List<string>();
        if (biz) l.Add(M.G.askerler);
        foreach (int id in biz ? k.dostlar : k.dusmanlar) { var g = SeferMotoru.I.GrupBul(id); if (g != null) { l.Add(g.askerler); adlar.Add(g.ad); } }
        if (k.yerlesim >= 0 && k.tur != KarsilasmaTur.GrupSaldirdi && GarnizonBizde() == biz && SeferMotoru.Say(M.D.yerlesimler[k.yerlesim].garnizon) > 0) { l.Add(M.D.yerlesimler[k.yerlesim].garnizon); adlar.Add(M.D.yerlesimler[k.yerlesim].ad + " garnizonu"); }
        if (k.kamp >= 0 && !biz) { l.Add(M.D.kamplar[k.kamp].garnizon); adlar.Add(M.D.kamplar[k.kamp].ad); }

        int dv = biz ? MotorKapi.OYUNCU : DusmanDevlet();
        var d = M.D.devletler[dv];
        Parca.Arma(t, biz ? d.sancak ?? M.O.sancak : d.sancak, 20, 16, 76);
        UI.Y(t, biz ? d.kurulu ? d.ad : M.O.ad : k.dusmanca ? d.ad : d.ad + " (tarafsız)", 25, 110, 16, w - 230, 34, TextAlignmentOptions.Left, UI.Altin, true);
        string kom = biz ? "Komuta sende" + (adlar.Count > 0 ? " · " + string.Join(", ", adlar) : "") : string.Join(", ", adlar);
        UI.Y(t, kom, 18, 110, 52, w - 230, 40, TextAlignmentOptions.TopLeft, UI.Soluk);
        UI.Y(t, (biz ? k.bizSayi : k.onlarSayi).ToString(), 44, w - 124, 12, 100, 56, TextAlignmentOptions.Right, UI.Krem, true);
        UI.Y(t, biz ? "asker, sen dâhil" : "asker", 17, w - 204, 64, 180, 24, TextAlignmentOptions.Right, UI.Soluk);
        UI.Ayrac(t, 20, 98, w - 40);

        var a = Parca.Birlestir(l);
        if (biz && k.tur == KarsilasmaTur.KoySavunmasi)
        {
            // koyluler de silahlanir
            int milis = k.bizSayi - 1;
            foreach (var q in a) milis -= q.saglam;
            if (milis > 0) a.Add(new AskerYigin { tip = Askerler.Acemi(M.D.yerlesimler[k.yerlesim].kultur), saglam = milis });
        }
        const int SAT = 5;
        float cw = (w - 52) / 2;
        for (int i = 0; i < a.Count && i < SAT * 2; i++)
        {
            float ax = 20 + i / SAT * (cw + 12), ay = 126 + i % SAT * 59;
            bool son = i == SAT * 2 - 1 && a.Count > SAT * 2;
            if (son)
            {
                int kal = 0;
                for (int q = i; q < a.Count; q++) kal += a[q].saglam;
                UI.Y(t, $"ve {kal} asker daha", 19, ax + 8, ay + 12, cw, 30, TextAlignmentOptions.Left, UI.Soluk);
                break;
            }
            Parca.Asker(t, a[i].tip, ax, ay, 52);
            UI.Y(t, Askerler.Bul(a[i].tip)?.ad ?? "?", 19, ax + 62, ay + 3, cw - 128, 46, TextAlignmentOptions.Left, UI.Krem);
            UI.Y(t, a[i].saglam.ToString(), 24, ax + cw - 60, ay + 3, 56, 46, TextAlignmentOptions.Right, UI.Krem, true);
        }
    }

    void Secenekler()
    {
        // basarisiz kacistan sonra ayni karsilasma daha az secenekle yeniden acilir
        bool yakalandi = k.tur == KarsilasmaTur.GrupSaldirdi && !k.cekilOlur && !k.kacOlur;
        var l = new List<(string ad, string simge, string alt, string neden, KarsilasmaSecim s, DTur t)>
        {
            (k.dusmanca ? "Savaşa katıl" : "Saldır", "ik_guc", k.dusmanca ? "Komutayı sen al" : "Savaş sebebi sayılır", k.savasOlur ? null : "Savaşacak sağlam askerin yok.", KarsilasmaSecim.Savas, DTur.Ana),
            ("Otomatik savaş", "ik_saat", k.dusmanca ? "Komutanların yönetsin" : "Savaş sebebi sayılır", k.otomatikOlur ? null : "Bu savaş sana bağlı; otomatik çözülemez.", KarsilasmaSecim.Otomatik, DTur.Normal)
        };
        if (k.konusOlur) l.Add((k.harac > 0 ? $"{UI.Sayi(k.harac)} altın öde" : "Konuş", "altin", k.harac > 0 ? "Kan dökülmesin" : "Selam ver, yoluna git", k.harac > M.O.altin ? "Bu kadar altının yok." : null, KarsilasmaSecim.Konus, DTur.Normal));
        l.Add(("Geri çekil", "emir_cekil", k.tur == KarsilasmaTur.GrupSaldirdi ? "Artçılar kayıp verir" : "Kayıpsız ayrıl", k.cekilOlur ? null : yakalandi ? "Yetiştiler; artık çekilemezsin." : "Buradan çekilemezsin.", KarsilasmaSecim.GeriCekil, DTur.Normal));
        if (k.tur == KarsilasmaTur.GrupSaldirdi) l.Add(("Kaçmaya çalış", "ik_hiz", $"Şansın %{k.kacmaSansi * 100:0}", k.kacOlur ? null : yakalandi ? "Bir kez denedin, yetiştiler." : "Düşman senden hızlı, kaçamazsın.", KarsilasmaSecim.Kac, DTur.Normal));
        float bw = (W - (l.Count - 1) * 12) / l.Count;
        for (int i = 0; i < l.Count; i++)
        {
            var q = l[i];
            float x = i * (bw + 12);
            var b = UI.D(ic, q.ad, x, H - 90, bw, 58, () => Sec(q.s), q.t, 22, q.simge);
            UI.Kosul(b, q.neden);
            UI.Y(ic, q.neden ?? q.alt, 16.5f, x + 4, H - 28, bw - 8, 26, TextAlignmentOptions.Center, q.neden != null || q.alt == "Savaş sebebi sayılır" ? UI.Kirmizi : UI.Soluk);
        }
    }

    void Sec(KarsilasmaSecim s)
    {
        bool saldiri = s == KarsilasmaSecim.Savas || s == KarsilasmaSecim.Otomatik;
        if (saldiri && !k.dusmanca)
        {
            Kutu.Onay("Savaş sebebi", "Tarafsız birine saldırmak itibarını düşürür ve savaş ilanı sayılır.", "Yine de saldır", () => A.KarsilasmaSonuc(s), "Vazgeç", true);
            return;
        }
        A.KarsilasmaSonuc(s);
    }
}
