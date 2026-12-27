using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Haritanin ust cubugu: komutan, altin, erzak, asker, yarali, moral; sagda tarih, saat, hava ve hiz.</summary>
public class UstCubuk
{
    readonly TextMeshProUGUI ad, seviye, altin, gelir, erzak, asker, yarali, moral, gun, saat, hava, hiz;
    readonly Image xp, armaI, gunI, havaI;
    static MotorKapi M => MotorKapi.M;
    string armaAn;

    public UstCubuk(RectTransform e)
    {
        var r = UI.R(e, "ustcubuk", new Vector2(.5f, 1), Vector2.zero, new Vector2(0, 66));
        r.anchorMin = new Vector2(0, 1);
        r.anchorMax = Vector2.one;
        r.sizeDelta = new Vector2(0, 66);
        UI.Gecis(UI.Dolu(r, "golge", 0, -24, 0, 66), new Color(0, 0, 0, .7f));
        UI.Doku(UI.Dolu(r, "demir"), "doku_demir", null, true);
        UI.Gecis(UI.Dolu(r, "ic"), new Color(0, 0, 0, .45f), true);
        var al = UI.R(r, "altin", new Vector2(.5f, 0), Vector2.zero, new Vector2(0, 2));
        al.anchorMin = Vector2.zero;
        al.anchorMax = new Vector2(1, 0);
        UI.Resim(al, null, new Color(.78f, .60f, .32f));

        // komutan
        var k = UI.K(r, "komutan", 14, 0, 300, 66);
        UI.Resim(k, null, new Color(0, 0, 0, 0), false, true);
        armaI = UI.Resim(UI.K(k, "arma", 0, 5, 56, 56), null);
        ad = UI.Y(k, "", 21, 66, 6, 226, 28, TextAlignmentOptions.Left, UI.Krem, true);
        seviye = UI.Y(k, "", 17, 66, 33, 110, 24, TextAlignmentOptions.Left, UI.Soluk);
        xp = UI.Cubuk(k, 166, 40, 124, 12, UI.Altin, 0);
        IpucuBag.Bagla(k.gameObject, () => new IpucuVeri { baslik = M.O.ad, alt = $"Seviye {M.O.seviye}", metin = $"Deneyim {M.O.xp:0} / {M.SeviyeXp(M.O.seviye):0}\nCan %{M.O.can * 100:0}\nİtibar {M.O.itibar:0}" + (M.O.puan > 0 ? "\n" + UI.B($"{M.O.puan} yetenek puanın var", UI.Altin) : ""), dip = $"Karakter ekranı: {TusAyar.Yazi(Tus.Karakter)}" });

        // kaynaklar
        float x = 330;
        TextMeshProUGUI Kaynak(string simge, float w, Color c, System.Func<IpucuVeri> ip, bool renkli = false)
        {
            var q = UI.K(r, simge, x, 0, w, 66);
            UI.Resim(q, null, new Color(0, 0, 0, 0), false, true);
            UI.Resim(UI.K(q, "ayrac", 0, 14, 1.5f, 38), null, new Color(.62f, .48f, .27f, .4f));
            UI.Simge(q, simge, 14, 17, 32, renkli ? Color.white : c);
            IpucuBag.Bagla(q.gameObject, ip);
            x += w;
            return UI.Y(q, "", 23, 54, 0, w - 58, 64, TextAlignmentOptions.Left, UI.Krem, true);
        }
        altin = Kaynak("altin", 206, UI.Altin, AltinIpucu, true);
        gelir = UI.Y(altin.transform.parent, "", 18, 132, 0, 70, 64, TextAlignmentOptions.Right, UI.Yesil);
        erzak = Kaynak("ik_erzak", 146, new Color(.90f, .74f, .48f), ErzakIpucu);
        asker = Kaynak("ik_asker", 156, UI.Mavi, () => new IpucuVeri { baslik = "Asker sınırı", metin = M.AzamiAskerAciklama() + "\n\n" + Parca.SinifOzet(M.G.askerler), dip = $"Ordu ekranı: {TusAyar.Yazi(Tus.Ordu)}" });
        yarali = Kaynak("ik_yarali", 106, UI.Kirmizi, () => new IpucuVeri("Yaralılar", "Yaralı askerler savaşamaz, zamanla iyileşir. Dinlenmek ve dost bir yerleşimde kalmak iyileşmeyi hızlandırır."));
        moral = Kaynak("ik_moral", 112, new Color(1, .70f, .36f), () => new IpucuVeri("Ordu morali", M.MoralAciklama(M.G)));

        // sag: tarih, hava, hiz
        var s = UI.R(r, "sag", Vector2.one, new Vector2(-14, 0), new Vector2(560, 66));
        UI.Resim(s, null, new Color(0, 0, 0, 0));
        var h = UI.K(s, "hiz", 0, 0, 120, 66);
        UI.Resim(h, null, new Color(0, 0, 0, 0), false, true);
        UI.Simge(h, "ik_hiz", 6, 18, 30, UI.Soluk);
        hiz = UI.Y(h, "", 22, 44, 0, 74, 64, TextAlignmentOptions.Left, UI.Krem, true);
        IpucuBag.Bagla(h.gameObject, () => new IpucuVeri("Yürüyüş hızı", M.HizAciklama(M.G)));
        var w_ = UI.K(s, "hava", 126, 0, 180, 66);
        havaI = UI.Simge(w_, "hava_0", 6, 16, 34, UI.Mavi);
        hava = UI.Y(w_, "", 20, 50, 0, 128, 64, TextAlignmentOptions.Left, UI.Krem);
        var t = UI.K(s, "tarih", 312, 0, 248, 66);
        gunI = UI.Simge(t, "ik_gun", 6, 13, 40, UI.Altin);
        gun = UI.Y(t, "", 21, 58, 6, 190, 28, TextAlignmentOptions.Left, UI.Krem, true);
        saat = UI.Y(t, "", 18, 58, 33, 190, 24, TextAlignmentOptions.Left, UI.Soluk);

        ArayuzSus.Celenk(r, new Vector2(.5f, 0), new Vector2(236, -4), 70);
    }

    static float GunlukNet(out string dokum)
    {
        float vergi = M.GunlukGelir(MotorKapi.OYUNCU), maas = M.GunlukMaas(M.G), garnizon = M.GarnizonMaasi(MotorKapi.OYUNCU);
        dokum = $"Vergi ve gelirler  {UI.B(UI.Isaretli(vergi), UI.Yesil)}\nOrdu maaşları  {UI.B(UI.Isaretli(-maas), UI.Kirmizi)}" + (garnizon > 0 ? $"\nGarnizon maaşları  {UI.B(UI.Isaretli(-garnizon), UI.Kirmizi)}" : "");
        return vergi - maas - garnizon;
    }

    static IpucuVeri AltinIpucu()
    {
        float n = GunlukNet(out string s);
        return new IpucuVeri("Hazine", s + $"\n\nGünlük denge  {UI.B(UI.Isaretli(n), n >= 0 ? UI.Yesil : UI.Kirmizi)}" + (n < 0 ? $"\nAltının yaklaşık {Mathf.FloorToInt(M.O.altin / -n)} gün yeter." : ""));
    }

    static IpucuVeri ErzakIpucu() => new IpucuVeri("Erzak", $"Ambarda {M.G.erzak:0.#} erzak\nGünlük tüketim {M.GunlukErzak(M.G):0.#}\nYaklaşık {M.ErzakGun(M.G):0.#} gün yeter", "Köylerde ucuz, şehirlerde pahalı");

    public void Tazele()
    {
        var o = M.O;
        var g = M.G;
        var d = M.D;
        var s = d.devletler[MotorKapi.OYUNCU].sancak ?? o.sancak;
        string an = s.desen + "." + s.arma + s.renkA + s.renkB;
        if (an != armaAn) { armaAn = an; armaI.sprite = SancakUret.Arma(s); }
        UI.Yaz(ad, o.ad);
        UI.Yaz(seviye, o.puan > 0 ? $"Seviye {o.seviye}  {UI.B("●", UI.Altin)}" : $"Seviye {o.seviye}");
        UI.Doldur(xp, o.xp / Mathf.Max(1, M.SeviyeXp(o.seviye)));
        UI.Yaz(altin, UI.Sayi(o.altin));
        float net = GunlukNet(out _);
        UI.Yaz(gelir, UI.Isaretli(net));
        gelir.color = net >= 0 ? UI.Yesil : UI.Kirmizi;
        float eg = M.ErzakGun(g);
        UI.Yaz(erzak, eg > 30 ? "30+ gün" : $"{eg:0.#} gün");
        erzak.color = eg < 1.5f ? UI.Kirmizi : eg < 3 ? UI.Altin : UI.Krem;
        int top = 0;
        foreach (var a in g.askerler) top += a.Toplam;
        int az = M.AzamiAsker();
        UI.Yaz(asker, $"{top}<size=78%>{UI.B(" / " + az, UI.Soluk)}</size>");
        asker.color = top > az ? UI.Kirmizi : UI.Krem;
        int ya = SeferMotoru.SayYarali(g.askerler);
        UI.Yaz(yarali, ya.ToString());
        yarali.color = ya > 0 ? UI.Kirmizi : UI.Soluk;
        UI.Yaz(moral, $"{g.moral:0}");
        moral.color = g.moral < 30 ? UI.Kirmizi : g.moral < 50 ? UI.Altin : UI.Krem;
        UI.Yaz(hiz, g.durum == GrupDurum.Bekle || g.durum == GrupDurum.Kusat ? "—" : M.Hiz(g).ToString("0.0", UI.Tr));
        UI.Yaz(gun, $"{d.Gun}. gün");
        UI.Yaz(saat, $"{Parca.MevsimAd(d.Gun)}, {Parca.Saat(d.GunSaati)}");
        gunI.sprite = UI.S(Parca.GunSimge(d.GunSaati));
        int hv = Mathf.Clamp(d.hava, 0, 4);
        havaI.sprite = UI.S("hava_" + hv);
        UI.Yaz(hava, Parca.HavaAd[hv]);
    }
}
