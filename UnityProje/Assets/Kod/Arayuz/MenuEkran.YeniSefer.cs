using System;
using TMPro;
using UnityEngine;

/// <summary>Yeni sefer kurulumu: karakter, sancak, baslangic ve ozet. Sagda canli karakter ve dalgalanan sancak.</summary>
public partial class MenuEkran
{
    YeniSeferSecim ys;
    int adim;
    GameObject ysBez;
    Transform ysDirek;
    static readonly string[] AdimAd = { "Karakter", "Sancak", "Sefer" };
    static readonly string[] AdimS = { "ik_kunye", "s_sancak", "yer_1" };

    static readonly (string ad, string simge, string etki, string oyku)[] Gecmis =
    {
        ("Asker çocuğu", "yet_0", "Yakın dövüş +1, Liderlik +1", "Kışla avlusunda büyüdün; ilk oyuncağın tahta kılıçtı."),
        ("Avcı", "yet_1", "Okçuluk +2", "Ormanı ezbere bilirsin. Ok atmadan önce nefesini tutmayı babandan öğrendin."),
        ("At yetiştiricisi", "yet_2", "Binicilik +2", "Yürümeden önce ata bindin; atlar seni dinler."),
        ("Tüccar", "yet_4", "Ticaret +2", "Kervan yollarında pazarlık öğrendin. Altının nereden geldiğini bilirsin.")
    };
    static readonly (string ad, string simge, string ac)[] Takim =
    {
        ("Kılıç ve kalkan", "ik_kalkan", "Dengeli başlangıç"), ("Yay ve yedek kılıç", "s_okcu", "Uzaktan dövüşenlere"), ("Mızrak, balta, kalkan", "s_mizrak", "Süvariye karşı güçlü"), ("İki elli silah", "yet_0", "Ağır vuruşlar, kalkansız")
    };
    static readonly string[] ZorlukBilgi =
    {
        "1.500 altınla başlarsın. Maaşlar %20 düşüktür, düşman orduları küçüktür, yaralıların çabuk iyileşir. Savaşta aldığın hasar yarıdan azdır.",
        "1.000 altınla başlarsın. Düşman lordlar dengeli güçtedir, savaşta aldığın hasar biraz azaltılmıştır. İlk oyun için uygundur.",
        "700 altınla başlarsın. Maaşlar %15 yüksektir, düşmanlar kalabalık ve ustaca dövüşür, yaralıların ağır iyileşir. Hasarı tam alırsın."
    };

    void YeniSefer()
    {
        ys = new YeniSeferSecim { ad = "Alp", kayitAd = "Demir Yemin", kafa = "kafa_a", sac = "sac_kisa", sakal = "sakal_kisa", sacRenk = 0, tenRenk = 1 };
        adim = 0;
        SeferSayfa();
        KarakterTazele();
    }

    void SeferSayfa()
    {
        var s = Sayfa("yenisefer", SeferCik, 1);
        const float w = 900;
        var p = UI.R(s, "pano", new Vector2(0, .5f), new Vector2(44, 0), new Vector2(w, 990));
        UI.Resim(UI.Dolu(p, "golge", -36, -42, -36, -30), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(p, "mese", 3, 3, 3, 3), "doku_mese", null, true);
        UI.Resim(UI.Dolu(p, "cerceve"), "cerceve_pencere", null, true).fillCenter = false;
        ArayuzSus.Pencere(p);
        var ic = UI.Dolu(p, "ic", 44, 36, 44, 40);
        float W = w - 88, H = 990 - 76;
        UI.Sekmeler(ic, AdimAd, AdimS, adim, 6, 0, 256, 54, i => { adim = i; SeferSayfa(); });
        var pn = UI.P(ic, 0, 52, W, H - 52 - 78).transform;
        float ph = H - 52 - 78;
        switch (adim) { case 1: SancakAdim(pn, W, ph); break; case 2: SeferAdim(pn, W, ph); break; default: KarakterAdim(pn, W, ph); break; }
        UI.D(ic, adim == 0 ? "Vazgeç" : "Geri", 0, H - 62, 250, 60, () => { if (adim == 0) SeferCik(); else { adim--; SeferSayfa(); } }, DTur.Normal, 24, "ik_geri");
        if (adim < 2) UI.D(ic, "İleri", W - 250, H - 62, 250, 60, () => { adim++; SeferSayfa(); }, DTur.Ana, 24, "ik_ileri");
        else UI.D(ic, "Sefere çık", W - 340, H - 62, 340, 60, SefereCik, DTur.Ana, 27, "s_sancak");
        UI.Golge(UI.Yazi(s, "Sağ tuşla sürükle: karakteri çevir", 17, new Vector2(1, 0), new Vector2(-50, 24), new Vector2(420, 26), TextAlignmentOptions.Right, UI.Soluk));
        kamH = adim == 0 && yuzYakin ? 2 : 1;
    }

    bool yuzYakin;

    void SeferCik() => AnaKur();

    /// <summary>Sefer kurulumundan kalan sancagi kaldirir, sahneyi hizli savas secimlerine dondurur.</summary>
    void SeferTemizle()
    {
        if (!ysDirek) return;
        Destroy(ysDirek.gameObject);
        ysDirek = null;
        yuzYakin = false;
        on.atGoster = true;
        on.Goster(A.donanim, A.kr[0], 0);
        on.Arka(A.kr[0], h);
    }

    // ---------------------------------------------------------------- 1: karakter
    void KarakterAdim(Transform t, float w, float ph)
    {
        const float x = 26;
        float iw = w - 52, y = 18;
        UI.Y(t, "Adın", 20, x, y, 160, 48, TextAlignmentOptions.Left, UI.Soluk);
        UI.MetinKutusu(t, x + iw * .30f, y, iw * .70f, 48, ys.ad, "Adını yaz", 18, v => ys.ad = v);
        y += 64;
        UI.Baslik(t, "Kökenin", x, y, iw, 22);
        y += 42;
        float cw = (iw - 24) / 3;
        for (int i = 0; i < 3; i++)
        {
            int q = i;
            var k = UI.P(t, x + i * (cw + 12), y, cw, 92, ys.kultur == i ? "kart_secili" : "kart");
            k.name = "kultur " + i;
            UI.Tikla(k, () =>
            {
                ys.kultur = q;
                // kokene yakisan ilk gorunum
                (ys.kafa, ys.sac, ys.sakal) = q == 1 ? ("kafa_c", "sac_topuz", "sakal_pala") : q == 2 ? ("kafa_b", "sac_orgu", "sakal_orgu") : ("kafa_a", "sac_kisa", "sakal_kisa");
                on.Arka(q, h, ys.sancak);
                SeferSayfa();
                KarakterTazele();
            }, ys.kultur == i ? null : "kart_uzer");
            Parca.Arma(k.transform, SancakTasarim.Kultur(i), 12, 14, 62);
            UI.Y(k.transform, Tanimlar.KrallikKisa[i], 22, 84, 10, cw - 92, 34, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(k.transform, new[] { "Zırh ve kalkan", "Yay ve at", "Balta ve cesaret" }[i], 16.5f, 84, 44, cw - 92, 28, TextAlignmentOptions.Left, UI.Soluk);
        }
        y += 108;
        UI.Baslik(t, "Görünüş", x, y, iw, 22);
        UI.Onay(t, "Yüze yaklaş", x + iw - 190, y - 6, 190, yuzYakin, v => { yuzYakin = v; kamH = v ? 2 : 1; }, 18, UI.Soluk);
        y += 44;
        void S(string ad, string[] l, string[] id, string deger, Action<string> f) { UI.Secici(t, ad, l, Mathf.Max(0, Array.IndexOf(id, deger)), x, y, iw, i => { f(id[i]); KarakterTazele(); }); y += 52; }
        S("Yüz", KarakterRenk.YuzAd, KarakterRenk.YuzId, ys.kafa, v => ys.kafa = v);
        S("Saç", KarakterRenk.SacAd, KarakterRenk.SacId, ys.sac, v => ys.sac = v);
        S("Sakal", KarakterRenk.SakalAd, KarakterRenk.SakalId, ys.sakal, v => ys.sakal = v);
        UI.Y(t, "Saç rengi", 20, x, y, 160, 40, TextAlignmentOptions.Left, UI.Soluk);
        UI.RenkSec(t, Array.ConvertAll(KarakterRenk.Sac, c => Color.Lerp(c, Color.white, .06f)), ys.sacRenk, x + iw * .30f + 4, y + 4, 34, 14, 10, i => { ys.sacRenk = i; KarakterTazele(); });
        y += 50;
        UI.Y(t, "Ten rengi", 20, x, y, 160, 40, TextAlignmentOptions.Left, UI.Soluk);
        UI.RenkSec(t, KarakterRenk.Ten, ys.tenRenk, x + iw * .30f + 4, y + 4, 34, 14, 10, i => { ys.tenRenk = i; KarakterTazele(); });
        y += 56;
        UI.Baslik(t, "Geçmişin", x, y, iw, 22);
        y += 42;
        float gw = (iw - 12) / 2, gh = Mathf.Min(74, (ph - y - 14) / 2 - 8);
        for (int i = 0; i < 4; i++)
        {
            int q = i;
            var k = UI.P(t, x + i % 2 * (gw + 12), y + i / 2 * (gh + 8), gw, gh, ys.gecmis == i ? "kart_secili" : "kart");
            k.name = "gecmis " + i;
            UI.Tikla(k, () => { ys.gecmis = q; SeferSayfa(); }, ys.gecmis == i ? null : "kart_uzer");
            UI.Simge(k.transform, Gecmis[i].simge, 14, (gh - 38) / 2, 38, UI.Altin);
            UI.Y(k.transform, Gecmis[i].ad, 20.5f, 66, gh / 2 - 30, gw - 80, 30, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(k.transform, Gecmis[i].etki, 17, 66, gh / 2 + 1, gw - 80, 26, TextAlignmentOptions.Left, UI.Yesil);
            IpucuBag.Bagla(k.gameObject, () => Gecmis[q].oyku);
        }
    }

    static readonly string[][] BasSilah =
    {
        new[] { "kilic_a", "kalkan_a" }, new[] { "kilic_b", "kalkan_b2" }, new[] { "kilic_c", "kalkan_c" },
        new[] { "yay_a", "kilic_a" }, new[] { "yay_b", "kilic_b" }, new[] { "yay_c", "kilic_c" },
        new[] { "mizrak_a", "balta_a", "kalkan_a" }, new[] { "mizrak_b", "balta_b", "kalkan_b2" }, new[] { "mizrak_c", "balta_c", "kalkan_c" },
        new[] { "cift_kilic", "balta_a" }, new[] { "cift_kilic", "balta_b" }, new[] { "uzun_balta_c", "balta_c" }
    };

    /// <summary>Secilen koken ve takimin baslangic donanimi (motorun verdiginin gorunumu).</summary>
    DonanimSecimi BasDonanim()
    {
        int k = ys.kultur;
        var s = BasSilah[ys.baslangicSeti * 3 + k];
        var l = new[] { "", "", "", "" };
        for (int i = 0; i < s.Length; i++) l[i] = s[i];
        // yuz adiminda miğfer takilmaz ki sac ve yuz gorunsun
        return new DonanimSecimi
        {
            kafa = ys.kafa, sac = ys.sac, sakal = ys.sakal, sacRenk = ys.sacRenk, tenRenk = ys.tenRenk, migfer = "yok", govde = new[] { "gambeson", "kaftan", "c_yun" }[k], bacak = new[] { "cizme", "cizme", "c_kurk" }[k],
            eldiven = "deri", pelerin = "", binek = new[] { "ova", "bozkir", "kuzey" }[k], silahlar = l
        };
    }

    void KarakterTazele()
    {
        on.atGoster = true;
        on.Goster(BasDonanim(), ys.kultur, 0, ys.sancak);
        if (on.hedefDon < 5 || on.hedefDon > 40) on.hedefDon = 18;
        SancakTazele();
    }

    void SancakTazele()
    {
        if (!ysDirek)
        {
            // karakterin arkasinda, solunda dalgalanan sancak
            var o = on.transform;
            var p = o.position + o.right * .55f - o.forward * 2.3f;
            if (Savas.Zemin(p + Vector3.up * 5, 12, out var z)) p = z;
            ysDirek = new GameObject("SeferSancagi").transform;
            ysDirek.position = p;
            var d = new GameObject("direk");
            d.transform.SetParent(ysDirek, false);
            d.transform.localScale = new Vector3(1, .54f, 1);
            d.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya("bayrak_direk");
            d.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
            var k = new GameObject("bezk").transform;
            k.SetParent(ysDirek, false);
            k.position = p + Vector3.up * 3.36f;
            k.rotation = Quaternion.LookRotation(-o.forward, Vector3.up);
            ysBez = SancakUret.Bez(ys.sancak, 1.35f, 2.02f, k);
        }
        else SancakUret.BezDegistir(ysBez, ys.sancak);
    }

    // ---------------------------------------------------------------- 2: sancak
    void SancakAdim(Transform t, float w, float ph)
    {
        UI.Y(t, "Bu sancak savaşta askerlerinin kumaşına, haritada topraklarına rengini verir. Krallığını kurarken yeniden tasarlayabilirsin.", 18.5f, 26, 16, w - 52, 52, TextAlignmentOptions.Left, UI.Soluk);
        new SancakTasarim(t, 26, 82, w - 52, ys.sancak, () => { SancakTazele(); on.Goster(BasDonanim(), ys.kultur, 0, ys.sancak); });
        UI.D(t, "Rastgele tasarla", w / 2 - 140, ph - 66, 280, 48, () =>
        {
            ys.sancak.desen = UnityEngine.Random.Range(0, SancakUret.DesenAd.Length);
            ys.sancak.arma = UnityEngine.Random.Range(0, 16);
            int a = UnityEngine.Random.Range(0, SancakUret.Boya.Length), b;
            do b = UnityEngine.Random.Range(0, SancakUret.Boya.Length); while (Fark(SancakUret.Boya[a], SancakUret.Boya[b]) < .32f);
            ys.sancak.renkA = SancakUret.Boya[a];
            ys.sancak.renkB = SancakUret.Boya[b];
            SeferSayfa();
            KarakterTazele();
        }, DTur.Normal, 20);
    }

    static float Fark(string a, string b) => Mathf.Abs(SancakUret.Renk(a).grayscale - SancakUret.Renk(b).grayscale);

    // ---------------------------------------------------------------- 3: sefer
    void SeferAdim(Transform t, float w, float ph)
    {
        const float x = 26;
        float iw = w - 52, y = 18;
        UI.Y(t, "Seferin adı", 20, x, y, 200, 48, TextAlignmentOptions.Left, UI.Soluk);
        UI.MetinKutusu(t, x + iw * .30f, y, iw * .70f, 48, ys.kayitAd, "Kayıtta görünecek ad", 28, v => ys.kayitAd = v);
        y += 66;
        UI.Baslik(t, "Zorluk", x, y, iw, 22);
        y += 44;
        for (int i = 0; i < 3; i++)
        {
            int q = i;
            var k = UI.P(t, x, y, iw, 100, ys.zorluk == i ? "kart_secili" : "kart");
            k.name = "zorluk " + i;
            UI.Tikla(k, () => { ys.zorluk = q; SeferSayfa(); }, ys.zorluk == i ? null : "kart_uzer");
            for (int s = 0; s <= i; s++) UI.Simge(k.transform, "yet_0", 18 + s * 26, 28, 42, UI.Altin);
            UI.Y(k.transform, MacAyar.ZorlukAd[i], 23, 120, 8, 200, 34, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(k.transform, ZorlukBilgi[i], 17.5f, 120, 40, iw - 140, 52, TextAlignmentOptions.TopLeft, ys.zorluk == i ? new Color(.98f, .92f, .80f) : UI.Soluk);
            y += 108;
        }
        y += 6;
        UI.Baslik(t, "Başlangıç donanımı", x, y, iw, 22);
        y += 44;
        float gw = (iw - 12) / 2;
        for (int i = 0; i < 4; i++)
        {
            int q = i;
            var k = UI.P(t, x + i % 2 * (gw + 12), y + i / 2 * 82, gw, 74, ys.baslangicSeti == i ? "kart_secili" : "kart");
            k.name = "takim " + i;
            UI.Tikla(k, () => { ys.baslangicSeti = q; SeferSayfa(); KarakterTazele(); }, ys.baslangicSeti == i ? null : "kart_uzer", "kusan");
            UI.Simge(k.transform, Takim[i].simge, 14, 18, 38, UI.Altin);
            UI.Y(k.transform, Takim[i].ad, 20.5f, 66, 7, gw - 80, 30, TextAlignmentOptions.Left, UI.Krem, true);
            UI.Y(k.transform, Takim[i].ac, 17, 66, 38, gw - 80, 26, TextAlignmentOptions.Left, UI.Soluk);
        }
        y += 176;
        UI.Y(t, "12 asker, birkaç günlük erzak ve bir at seni bekliyor. Aldenhal yakınında, savaşın eşiğindeki bir ülkede yola çıkıyorsun.", 19, x, y, iw, 56, TextAlignmentOptions.Center, UI.Krem);
    }

    void SefereCik()
    {
        if (string.IsNullOrWhiteSpace(ys.ad)) { Kutu.Bilgi("Adın eksik", "Karakterine bir ad vermelisin.", () => { adim = 0; SeferSayfa(); }); return; }
        ys.ad = ys.ad.Trim();
        ys.kayitAd = string.IsNullOrWhiteSpace(ys.kayitAd) ? ys.ad + " seferi" : ys.kayitAd.Trim();
        Ses.Cal2("muhur", .8f);
        M.SefereGir(M.YeniSefer(ys));
    }
}
