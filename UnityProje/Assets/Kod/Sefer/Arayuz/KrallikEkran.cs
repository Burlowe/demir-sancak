using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Krallik: kurulus tasarimi, genel durum, diplomasi, yerlesim yonetimi ve devletler arasi guc dengesi.</summary>
public class KrallikEkran : SeferEkran
{
    int sekme;
    public KrallikEkran(int sekme = 0) { this.sekme = sekme; }
    static readonly string[] Sek = { "Genel", "Diplomasi", "Topraklar", "Güç dengesi" };
    static readonly string[] SekS = { "s_komutan", "ik_baris", "yer_1", "ik_denge" };
    Devlet Biz => M.D.devletler[MotorKapi.OYUNCU];

    public override string Ad => Biz.kurulu ? Biz.ad : "Krallık";
    protected override Vector2 Boy => new Vector2(1660, 940);

    protected override void Kur()
    {
        if (!Biz.kurulu && sekme == 0) { Kurulus(); return; }
        UI.Sekmeler(ic, Sek, SekS, sekme, 6, 0, 216, 52, i => { sekme = i; Yenile(); });
        var p_ = UI.P(ic, 0, 50, W, H - 50);
        var t = p_.transform;
        float w = W, h = H - 50;
        switch (sekme) { case 1: Diplomasi(t, w, h); break; case 2: Topraklar(t, w, h); break; case 3: Denge(t, w, h); break; default: Genel(t, w, h); break; }
    }

    // ---------------------------------------------------------------- kurulus
    void Kurulus()
    {
        UI.Sekmeler(ic, Sek, SekS, 0, 6, 0, 216, 52, i => { sekme = i; Yenile(); });
        var p_ = UI.P(ic, 0, 50, W, H - 50);
        var t = p_.transform;
        float w = W, h = H - 50;
        var kaleler = M.D.yerlesimler.Where(y => y.devlet == MotorKapi.OYUNCU && y.tur != YerTur.Koy).ToList();
        bool olur = M.KrallikKurulabilir();
        if (!olur)
        {
            var y = UI.Yaprak(t, w / 2 - 480, 90, 960, 470);
            UI.Y(y, "Henüz bir tahtın yok", 36, 60, 48, 840, 50, TextAlignmentOptions.Center, UI.MurekkepKirmizi, true);
            UI.Ayrac(y, 200, 104, 560).color = new Color(.55f, .36f, .20f);
            UI.Y(y, "Kral olmak için önce bir kalen ya da şehrin olmalı.\n\nKolay bir hedef: haydut beyi Kara Rüstem'in çöktüğü Kargayuva Kalesi. Surları yıkık, garnizonu disiplinsizdir. En az 25–30 deneyimli askerle git, kuşat ve ele geçir.\n\nKaleyi alınca bu ekrandan krallığının adını, sancağını ve başkentini seçersin.", 22, 80, 142, 800, 230, TextAlignmentOptions.Top, UI.Murekkep);
            UI.D(y, "Kargayuva'yı haritada göster", 280, 384, 400, 52, () => { var k = M.D.yerlesimler.Find(q => q.ad == "Kargayuva"); if (k != null) A.Odakla(k.konum); }, DTur.Ana, 20, "ik_odak");
            return;
        }
        var s = (Biz.sancak ?? M.O.sancak).Kopya();
        string ad = M.O.ad.Split(' ')[0] + " Krallığı";
        int bas = 0;
        // sol: ad ve baskent
        const float lw = 500;
        UI.Baslik(t, "Krallığının adı", 28, 18, lw);
        UI.MetinKutusu(t, 28, 66, lw, 54, ad, "Bir ad yaz", 26, v => ad = v);
        UI.Baslik(t, "Başkent", 28, 146, lw);
        UI.Secici(t, "Merkez", kaleler.Select(q => q.ad).ToArray(), 0, 28, 192, lw, i => bas = i);
        var sahne = UI.K(t, "sancak", 28, 254, lw, h - 254 - 104);
        var o = OnizlemeSahne.Kur(sahne, false);
        o.karakter.atGoster = false;
        o.karakter.Goster(Esyalar.Donanim(M.O), M.O.kultur, 0, s);
        o.Bak(1.45f, 6.2f, .25f);
        o.Sancak(s, .95f, -.7f, 1.25f);
        UI.Resim(UI.K(t, "cerceve", 24, 250, lw + 8, h - 254 - 96), "kalite_0", null, true).fillCenter = false;
        // sag: sancak tasarimi
        new SancakTasarim(t, lw + 64, 18, w - lw - 96, s, () => { o.Sancak(s); o.karakter.Goster(Esyalar.Donanim(M.O), M.O.kultur, 0, s); });
        UI.D(t, "Krallığını ilan et", w / 2 - 220, h - 82, 440, 60, () =>
        {
            if (string.IsNullOrWhiteSpace(ad)) { A.Mesaj("Krallığına bir ad ver.", UI.Kirmizi); return; }
            Kutu.Onay("Yeni bir krallık", $"{ad.Trim()} kurulacak, başkenti {kaleler[bas].ad} olacak. Komşu hükümdarlar bunu duyacak.", "İlan et", () =>
            {
                if (!A.Yap(M.KrallikKur(ad.Trim(), s, kaleler[bas].id), "muhur")) return;
                M.O.sancak = s.Kopya();
                A.SancakDegisti();
                // kutlama sinematigi (lider gorevi) varsa oynatilir
                var sn = typeof(KrallikEkran).Assembly.GetType("KrallikSinematik")?.GetMethod("Oynat", BindingFlags.Public | BindingFlags.Static);
                if (sn != null && !(M is OrnekMotor)) { A.Kapat(); sn.Invoke(null, null); }
            });
        }, DTur.Ana, 25, "s_komutan");
    }

    // ---------------------------------------------------------------- genel
    void Genel(Transform t, float w, float h)
    {
        const float lw = 500;
        Parca.Arma(t, Biz.sancak, lw / 2 - 84, 24, 168);
        UI.Y(t, Biz.ad, 30, 20, 200, lw - 40, 42, TextAlignmentOptions.Center, UI.Altin, true);
        UI.Y(t, Biz.soz ?? "", 19, 20, 242, lw - 40, 28, TextAlignmentOptions.Center, UI.Soluk);
        float y = 288;
        void S(string ad, string v, Color? c = null) { Parca.Satir(t, ad, v, 34, y, lw - 68, c); y += 36; }
        var yer = M.D.yerlesimler.Where(q => q.devlet == MotorKapi.OYUNCU).ToList();
        S("Hükümdar", M.O.ad);
        S("Başkent", Biz.baskent >= 0 ? M.D.yerlesimler[Biz.baskent].ad : "Yok");
        S("Şehir ve kale", yer.Count(q => q.tur != YerTur.Koy).ToString());
        S("Köy", yer.Count(q => q.tur == YerTur.Koy).ToString());
        S("Garnizonlar", $"{yer.Sum(q => SeferMotoru.Say(q.garnizon))} asker");
        S("Güç", $"{M.DevletGucu(MotorKapi.OYUNCU):0}");
        S("İtibarın", $"{M.O.itibar:0}", M.O.itibar < 0 ? UI.Kirmizi : UI.Yesil);
        UI.D(t, "Sancağı değiştir", 60, h - 76, lw - 120, 52, SancakDegis, DTur.Normal, 21, "s_sancak");

        // gelir gider
        float x = lw + 20, rw = w - x - 24;
        UI.Baslik(t, "Günlük gelir ve gider", x, 18, rw);
        float vergi = M.GunlukGelir(MotorKapi.OYUNCU), maas = M.GunlukMaas(M.G), gar = M.GarnizonMaasi(MotorKapi.OYUNCU), net = vergi - maas - gar;
        float enb = Mathf.Max(1, vergi, maas + gar);
        void B(string ad, float v, float yy, Color c)
        {
            UI.Y(t, ad, 20, x, yy, 230, 30, TextAlignmentOptions.Left, UI.Krem);
            UI.Cubuk(t, x + 240, yy + 5, rw - 400, 20, c, Mathf.Abs(v) / enb);
            UI.Y(t, UI.Isaretli(v), 22, x + rw - 150, yy, 150, 30, TextAlignmentOptions.Right, c, true);
        }
        B("Vergi", vergi, 68, UI.Yesil);
        B("Ordu maaşları", -maas, 106, UI.Kirmizi);
        B("Garnizon maaşları", -gar, 144, UI.Kirmizi);
        UI.Resim(UI.K(t, "cizgi", x, 184, rw, 1.5f), null, new Color(.72f, .56f, .30f, .45f));
        UI.Y(t, "Günlük denge", 22, x, 190, 300, 36, TextAlignmentOptions.Left, UI.Krem, true);
        UI.Y(t, UI.Isaretli(net) + " altın", 25, x + rw - 300, 190, 300, 36, TextAlignmentOptions.Right, net >= 0 ? UI.Yesil : UI.Kirmizi, true);

        // toprak ozeti
        UI.Baslik(t, "Topraklar", x, 248, rw);
        var l = Liste.Kur(t, x, 296, rw + 10, h - 316, 66, (e, lw2, lh) => new YerSatir(e, lw2, lh, this, false), (r, i) => ((YerSatir)r).Koy(yer[i]));
        l.Goster(yer.Count, "Henüz toprağın yok.");
    }

    void SancakDegis()
    {
        var s = Biz.sancak.Kopya();
        Pencere q = null;
        q = Pencere.Ac(p.kok.transform, "Sancak", 1240, 860, () => q.Kapat(), .5f, false);
        var o = UI.K(q.ic, "onizleme", 0, 0, 330, 500);
        var im = o.gameObject.AddComponent<RawImage>();
        im.texture = SancakUret.Doku(s);
        im.rectTransform.sizeDelta = new Vector2(333, 500);
        var ar = Parca.Arma(q.ic, s, 100, 520, 130);
        new SancakTasarim(q.ic, 380, 0, q.W - 380, s, () => { im.texture = SancakUret.Doku(s); ar.sprite = SancakUret.Arma(s); });
        UI.D(q.ic, "Kabul et", q.W - 300, q.H - 60, 300, 58, () => { Biz.sancak = s; M.O.sancak = s.Kopya(); q.Kapat(); A.SancakDegisti(); Ses.Cal2("muhur", .7f); Yenile(); }, DTur.Ana);
        UI.D(q.ic, "Vazgeç", q.W - 560, q.H - 60, 240, 58, () => q.Kapat());
    }

    class YerSatir : Liste.ISatir
    {
        public RectTransform R { get; }
        readonly Image s; readonly TextMeshProUGUI ad, alt, gar, gelir, sad; readonly Button git;
        Yerlesim y;

        public YerSatir(Transform e, float w, float h, KrallikEkran a, bool genis)
        {
            var z = Parca.Kart(e, w, h);
            R = z.rectTransform;
            s = UI.Simge(R, "yer_1", 14, (h - 40) / 2, 40, UI.Altin);
            ad = UI.Y(R, "", 21, 70, h / 2 - 28, 230, 30, TextAlignmentOptions.Left, UI.Krem, true);
            alt = UI.Y(R, "", 16.5f, 70, h / 2 + 2, 230, 24, TextAlignmentOptions.Left, UI.Soluk);
            float k = (w - 310 - 190) / 3;
            gar = UI.Y(R, "", 18.5f, 306, 0, k, h - 2, TextAlignmentOptions.Center);
            sad = UI.Y(R, "", 18.5f, 306 + k, 0, k, h - 2, TextAlignmentOptions.Center);
            gelir = UI.Y(R, "", 20, 306 + k * 2, 0, k, h - 2, TextAlignmentOptions.Center, UI.Yesil, true);
            git = UI.D(R, "Göster", w - 174, (h - 44) / 2, 160, 44, () => a.A.Odakla(y.konum), DTur.Normal, 18, "ik_odak");
        }

        public void Koy(Yerlesim y)
        {
            this.y = y;
            s.sprite = UI.S("yer_" + (int)y.tur);
            ad.text = y.ad;
            alt.text = Parca.YerTurAd[(int)y.tur] + (y.insaat >= 0 ? $" · {Parca.YapiAd[y.insaat]} yapılıyor" : "");
            gar.text = y.tur == YerTur.Koy ? UI.B("—", UI.Soluk) : $"{SeferMotoru.Say(y.garnizon)} asker";
            sad.text = $"Sadakat {UI.B(y.sadakat.ToString("0"), y.sadakat < 35 ? UI.Kirmizi : y.sadakat < 55 ? UI.Altin : UI.Yesil)}";
            gelir.text = UI.Isaretli(M.VergiGeliri(y.id));
        }
    }

    // ---------------------------------------------------------------- diplomasi
    void Diplomasi(Transform t, float w, float h)
    {
        var l = M.D.devletler.Where(d => d.id != MotorKapi.OYUNCU && d.id != MotorKapi.HAYDUT && !d.yikildi).ToList();
        float rh = (h - 40) / Mathf.Max(1, l.Count);
        for (int i = 0; i < l.Count; i++)
        {
            var d = l[i];
            var k = UI.P(t, 20, 20 + i * rh, w - 40, rh - 14, "kart").transform;
            float kh = rh - 14, cy = kh / 2;
            Parca.Arma(k, d.sancak, 24, cy - 68, 136);
            UI.Y(k, d.ad, 27, 184, 22, 420, 38, TextAlignmentOptions.Left, Parca.DevletYazi(d.id), true);
            UI.Y(k, $"{d.hukumdar} · {d.soz}", 18, 184, 60, 440, 28, TextAlignmentOptions.Left, UI.Soluk);
            bool sv = M.Dusman(MotorKapi.OYUNCU, d.id);
            bool ate = d.ateskes.TryGetValue(MotorKapi.OYUNCU, out double bit) && bit > M.D.saat;
            UI.Y(k, sv ? UI.B("Savaş halindesiniz", UI.Kirmizi) : ate ? UI.B($"Ateşkes: {Parca.Sure(bit - M.D.saat)}", UI.Altin) : "Barış içindesiniz", 20, 184, 92, 440, 30, TextAlignmentOptions.Left, UI.Yesil, true);
            string dus = string.Join(", ", d.savasta.Where(q => q != MotorKapi.OYUNCU && q != MotorKapi.HAYDUT).Select(q => Parca.DevletKisa(M.D.devletler[q])));
            UI.Y(k, dus == "" ? "Başka savaşı yok" : "Savaştığı: " + dus, 18, 184, 124, 440, 28, TextAlignmentOptions.Left, UI.Soluk);

            // iliski olcegi: -100..100
            float ix = 660, iw = w - 40 - ix - 340;
            UI.Y(k, "Sana bakışı", 18, ix, cy - 66, 200, 28, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(k, IliskiAd(d.oyuncuIliski), 20, ix + iw - 260, cy - 66, 260, 28, TextAlignmentOptions.Right, IliskiRenk(d.oyuncuIliski), true);
            var cb = UI.K(k, "iliski", ix, cy - 32, iw, 18);
            UI.Resim(cb, "cubuk_zemin", null, true);
            float o = Mathf.Clamp(d.oyuncuIliski / 100, -1, 1);
            var dl = UI.Dolu(cb, "d", 2.5f, 2.5f, 2.5f, 2.5f);
            dl.anchorMin = new Vector2(o < 0 ? .5f + o * .5f : .5f, 0);
            dl.anchorMax = new Vector2(o < 0 ? .5f : .5f + o * .5f, 1);
            UI.Resim(dl, "cubuk_dolu", IliskiRenk(d.oyuncuIliski));
            UI.Resim(UI.R(cb, "orta", new Vector2(.5f, .5f), Vector2.zero, new Vector2(2, 26)), null, UI.Altin);
            float bg = M.DevletGucu(MotorKapi.OYUNCU), og = M.DevletGucu(d.id);
            UI.Y(k, "Güç karşılaştırması", 18, ix, cy + 4, 220, 28, TextAlignmentOptions.Left, UI.Soluk);
            UI.Y(k, $"sen {bg:0}  ·  o {og:0}", 18.5f, ix + iw - 260, cy + 4, 260, 28, TextAlignmentOptions.Right, UI.Krem);
            Parca.GucCubugu(k, ix, cy + 38, iw, 18, bg, og, Parca.DevletRenk(MotorKapi.OYUNCU), Parca.DevletRenk(d.id));

            float bx = w - 40 - 300;
            if (sv)
            {
                int bed = M.BarisBedeli(d.id);
                if (bed == 0) UI.D(k, "Barışı kabul et", bx, cy - 58, 280, 54, () => Kutu.Onay("Barış", $"{d.ad} elçileri bedel istemeden ateşkese razı.", "Barış yap", () => A.Yap(M.BarisTeklif(d.id, 0), "muhur")), DTur.Ana, 21, "ik_baris");
                else UI.D(k, "Barış teklif et", bx, cy - 58, 280, 54, () => Kutu.SayiSor("Barış teklifi", $"{d.ad} için uygun görülen bedel {UI.Sayi(bed)} altın. Azını önerirsen reddedebilirler.", 0, Mathf.Max(1, M.O.altin), Mathf.Min(bed, M.O.altin), v => v >= bed ? "Büyük olasılıkla kabul edilir" : v > bed * .7f ? "Kabul edilmesi zor" : "Hakaret sayılabilir", "Elçi gönder", v => A.Yap(M.BarisTeklif(d.id, v), "muhur")), DTur.Ana, 21, "ik_baris");
                UI.Y(k, bed == 0 ? "Bedel istemiyorlar" : $"Bedel yaklaşık {UI.Sayi(bed)} altın", 17, bx, cy + 2, 280, 26, TextAlignmentOptions.Center, UI.Soluk);
            }
            else
            {
                var b = UI.D(k, "Savaş ilan et", bx, cy - 58, 280, 54, () => Kutu.Onay("Savaş ilanı", $"{d.ad} ile savaşa gireceksin. Lordları topraklarına yürüyecek, şehirleri sana kapanacak.", "Savaş ilan et", () => A.Yap(M.SavasIlan(d.id), "boru_hucum"), "Vazgeç", true), DTur.Normal, 21, "ik_guc");
                UI.Kosul(b, ate ? "Ateşkes bitmeden savaş ilan edemezsin." : null);
                UI.Y(k, ate ? "Ateşkes sürüyor" : "Barış bozulur, itibarın düşer", 17, bx, cy + 2, 280, 26, TextAlignmentOptions.Center, UI.Soluk);
            }
        }
    }

    static string IliskiAd(float v) => v < -60 ? "Düşmanca" : v < -20 ? "Soğuk" : v < 20 ? "Tarafsız" : v < 60 ? "Dostça" : "Müttefik gibi";
    static Color IliskiRenk(float v) => v < -20 ? UI.Kirmizi : v < 20 ? UI.Soluk : UI.Yesil;

    // ---------------------------------------------------------------- topraklar
    void Topraklar(Transform t, float w, float h)
    {
        var yer = M.D.yerlesimler.Where(q => q.devlet == MotorKapi.OYUNCU).OrderBy(q => q.tur).ToList();
        UI.Baslik(t, "Yerleşimlerin", 24, 16, w - 48);
        UI.Y(t, "İçine girdiğinde garnizonu ve yapıları yönetirsin.", 18, w - 624, 20, 600, 28, TextAlignmentOptions.Right, UI.Soluk);
        var l = Liste.Kur(t, 20, 66, w - 32, h - 84, 80, (e, lw, lh) => new YerSatir(e, lw, lh, this, true), (r, i) => ((YerSatir)r).Koy(yer[i]));
        l.Goster(yer.Count, "Henüz toprağın yok.");
    }

    // ---------------------------------------------------------------- guc dengesi
    void Denge(Transform t, float w, float h)
    {
        var l = M.D.devletler.Where(d => d.id != MotorKapi.HAYDUT && !d.yikildi && (d.kurulu || d.id == MotorKapi.OYUNCU)).ToList();
        UI.Baslik(t, "Devletler arası güç dengesi", 24, 16, w - 48);
        // sol: harita uzerinde sahiplik
        float mw = 620, mh = mw * DunyaUret.Boy / DunyaUret.En;
        var m = UI.K(t, "harita", 28, 72, mw, mh);
        UI.Resim(m, "harita_parsomen");
        UI.Resim(UI.Dolu(m, "cerceve", -5, -5, -5, -5), "kalite_0", null, true).fillCenter = false;
        foreach (var y in M.D.yerlesimler)
        {
            float b = y.tur == YerTur.Koy ? 22 : 34;
            var n = UI.R(m, "yer", Vector2.zero, new Vector2(y.konum.x / DunyaUret.En * mw, y.konum.y / DunyaUret.Boy * mh), new Vector2(b, b), new Vector2(.5f, .5f));
            var a = UI.Resim(n, null, null, false, true);
            a.sprite = SancakUret.Arma(M.D.devletler[y.devlet].sancak);
            IpucuBag.Bagla(n.gameObject, () => new IpucuVeri(y.ad, $"{Parca.YerTurAd[(int)y.tur]} · {M.D.devletler[y.devlet].ad}"));
        }
        // sag: cubuk grafikler
        float x = mw + 70, rw = w - x - 28;
        (string ad, string s, System.Func<Devlet, float> f, string b)[] olcu =
        {
            ("Askerî güç", "ik_guc", d => M.DevletGucu(d.id), "0"),
            ("Sahadaki asker", "ik_asker", d => M.D.gruplar.Where(g => g.devlet == d.id && (g.tur == GrupTur.Lord || g.tur == GrupTur.Oyuncu)).Sum(g => SeferMotoru.Say(g.askerler)), "0"),
            ("Garnizonlar", "yapi_3", d => M.D.yerlesimler.Where(y => y.devlet == d.id).Sum(y => SeferMotoru.Say(y.garnizon)), "0"),
            ("Şehir, kale ve köy", "yer_1", d => M.D.yerlesimler.Count(y => y.devlet == d.id), "0"),
            ("Günlük gelir", "altin", d => M.GunlukGelir(d.id), "0")
        };
        float gh = (h - 72 - 20) / olcu.Length;
        for (int i = 0; i < olcu.Length; i++)
        {
            float gy = 68 + i * gh;
            UI.Simge(t, olcu[i].s, x, gy + 2, 26, olcu[i].s == "altin" ? Color.white : UI.Altin);
            UI.Y(t, olcu[i].ad, 19, x + 36, gy, 320, 30, TextAlignmentOptions.Left, UI.Krem, true);
            var v = l.Select(d => olcu[i].f(d)).ToArray();
            float en = Mathf.Max(1, v.Max());
            float bh = Mathf.Min(24, (gh - 42) / l.Count);
            for (int k = 0; k < l.Count; k++)
            {
                float by = gy + 33 + k * bh;
                UI.Y(t, Parca.DevletKisa(l[k]), 16.5f, x, by - 1, 130, bh, TextAlignmentOptions.Left, l[k].id == MotorKapi.OYUNCU ? UI.Altin : UI.Soluk);
                UI.Cubuk(t, x + 134, by + 2, rw - 134 - 84, bh - 6, Parca.DevletRenk(l[k].id), v[k] / en);
                UI.Y(t, UI.Sayi(v[k]), 17.5f, x + rw - 78, by - 1, 78, bh, TextAlignmentOptions.Right, UI.Krem, true);
            }
        }
        UI.Y(t, "Renkler devletlerin sancak renkleridir. Haritadaki armaların üstüne gelince sahibini görürsün.", 17, 28, 72 + mh + 16, mw, 50, TextAlignmentOptions.TopLeft, UI.Soluk);
    }
}
