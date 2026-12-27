using UnityEngine;

/// <summary>Haritada imlecin altindaki yerlesim, grup, kamp ya da arazi icin ipucu.</summary>
public class HaritaIpucu
{
    int yer = -9, grup = -9, kamp = -9;
    float bekle, yenile;
    Vector2 nokta;
    bool acik;
    static MotorKapi M => MotorKapi.M;

    public void Adim(bool etkin)
    {
        var g = DunyaGorunum.I;
        if (!g || !etkin || SavasArayuz.FareArayuzde) { Kapat(); return; }
        yenile -= Time.unscaledDeltaTime;
        if (g.ustYerlesim != yer || g.ustGrup != grup || g.ustKamp != kamp || yenile < 0 && acik)
        {
            yer = g.ustYerlesim;
            grup = g.ustGrup;
            kamp = g.ustKamp;
            yenile = .5f;
            nokta = g.ustNokta;
            bekle = 0;
            var v = yer >= 0 ? Yer(yer) : grup > 0 ? Grup_(grup) : kamp >= 0 ? Kamp(kamp) : null;
            if (v != null) { Ipucu.Goster(v, this); acik = true; } else Kapat(false);
            return;
        }
        if (yer >= 0 || grup > 0 || kamp >= 0) return;
        // bos arazide biraz bekleyince arazi bilgisi
        if ((g.ustNokta - nokta).sqrMagnitude > 4) { nokta = g.ustNokta; bekle = 0; if (acik) Kapat(false); return; }
        bekle += Time.unscaledDeltaTime;
        if (bekle > .7f && !acik && g.ustKara) { Ipucu.Goster(Arazi_(nokta), this); acik = true; yenile = 3; }
    }

    public void Kapat(bool sifirla = true)
    {
        if (acik) Ipucu.Gizle(this);
        acik = false;
        if (sifirla) { yer = grup = kamp = -9; bekle = 0; }
    }

    static string Iliski(int dv)
    {
        if (dv == MotorKapi.OYUNCU) return UI.B("Senin", UI.Altin);
        if (M.Dusman(MotorKapi.OYUNCU, dv)) return UI.B("Savaştasınız", UI.Kirmizi);
        float i = M.D.devletler[dv].oyuncuIliski;
        return i > 25 ? UI.B("Dost", UI.Yesil) : i < -25 ? UI.B("Soğuk", UI.Kirmizi) : UI.B("Tarafsız", UI.Soluk);
    }

    static string sansAn;
    static float sansV, sansT;

    /// <summary>Kazanma tahmini pahalidir: ayni hedef icin 3 saniyede bir yenilenir.</summary>
    static string Sans(string an, System.Func<float> f, string ad)
    {
        if (an != sansAn || Time.unscaledTime > sansT) { sansAn = an; sansV = f(); sansT = Time.unscaledTime + 3; }
        return $"\n{UI.B(ad, UI.Soluk)}  {UI.B($"%{sansV * 100:0}", sansV > .6f ? UI.Yesil : sansV > .4f ? UI.Altin : UI.Kirmizi)}";
    }

    static IpucuVeri Yer(int id)
    {
        var y = M.D.yerlesimler[id];
        var dv = M.D.devletler[y.devlet];
        string m = $"{UI.B(dv.ad, Parca.DevletYazi(y.devlet))} · {Iliski(y.devlet)}\n";
        if (y.tur != YerTur.Koy) m += $"{UI.B("Garnizon", UI.Soluk)}  {SeferMotoru.Say(y.garnizon)}   {UI.B("Savunma gücü", UI.Soluk)}  {M.SavunmaGucu(id):0}\n";
        m += $"{UI.B("Zenginlik", UI.Soluk)}  {y.zenginlik:0}";
        if (!string.IsNullOrEmpty(y.uretim)) m += $"   {UI.B("Üretim", UI.Soluk)}  {Esyalar.Bul("mal:" + y.uretim)?.ad}";
        if (y.tur != YerTur.Koy && y.devlet != MotorKapi.OYUNCU && M.Dusman(MotorKapi.OYUNCU, y.devlet)) m += Sans("y" + id, () => M.HucumSansi(id), "Hücumda kazanma şansı");
        if (y.kusatan >= 0) m += "\n" + UI.B("Kuşatma altında!", UI.Kirmizi);
        return new IpucuVeri { baslik = y.ad, alt = Parca.YerTurAd[(int)y.tur], renk = UI.Altin, metin = m, dip = "Tıkla: oraya git" };
    }

    static IpucuVeri Grup_(int id)
    {
        var g = SeferMotoru.I.GrupBul(id);
        if (g == null) return null;
        var dv = M.D.devletler[g.devlet];
        float biz = SeferMotoru.Guc(M.G.askerler), o = SeferMotoru.Guc(g.askerler);
        float k = o / Mathf.Max(1, biz);
        string kiyas = k < .5f ? UI.B("çok zayıf", UI.Yesil) : k < .85f ? UI.B("senden zayıf", UI.Yesil) : k < 1.2f ? UI.B("denk", UI.Altin) : k < 2 ? UI.B("senden güçlü", UI.Kirmizi) : UI.B("çok güçlü", UI.Kirmizi);
        string m = $"{UI.B(dv.ad, Parca.DevletYazi(g.devlet))} · {Iliski(g.devlet)}\n{UI.B("Asker", UI.Soluk)}  {SeferMotoru.Say(g.askerler)}   {UI.B("Güç", UI.Soluk)}  {kiyas}\n{Parca.SinifOzet(g.askerler)}\n{UI.B("Hız", UI.Soluk)}  {M.Hiz(g):0.0}  {UI.B($"(sen {M.Hiz(M.G):0.0})", UI.Soluk)}";
        if (M.Dusman(MotorKapi.OYUNCU, g.devlet)) m += Sans("g" + id, () => M.SaldiriSansi(g), "Kazanma şansı");
        string[] tur = { "", "Lord ordusu", "Haydut çetesi", "Kervan", "Köylüler" };
        return new IpucuVeri { baslik = g.ad, alt = tur[(int)g.tur] + (g.durum == GrupDurum.Savasta ? " · savaşta" : g.durum == GrupDurum.Kusat ? " · kuşatmada" : ""), metin = m, dip = "Tıkla: peşine düş" };
    }

    static IpucuVeri Kamp(int id)
    {
        var k = M.D.kamplar[id];
        return new IpucuVeri { baslik = k.ad, alt = "Haydut kampı", renk = UI.Kirmizi, metin = k.aktif ? $"{UI.B("Haydut", UI.Soluk)}  {SeferMotoru.Say(k.garnizon)}\n{Parca.SinifOzet(k.garnizon)}{Sans("k" + id, () => M.KampSansi(id), "Kazanma şansı")}\nTemizlenirse çevredeki yollar güvenli olur." : "Terk edilmiş. Bir süre sonra yeniden dolabilir.", dip = k.aktif ? "Tıkla: baskın yap" : null };
    }

    static readonly string[] araziAd = { "Deniz", "Nehir", "Dağ", "Ova", "Bozkır", "Orman", "Karlı düzlük", "Karlı orman", "Tepelik", "Kıyı" };
    static IpucuVeri Arazi_(Vector2 p)
    {
        var d = DunyaUret.I;
        float h = d.HizK(p);
        bool yol = d.YolMu(p);
        return new IpucuVeri(null, $"{(yol ? "Yol" : araziAd[(int)d.Tur(p)])}  " + (h <= 0 ? UI.B("geçilmez", UI.Kirmizi) : Mathf.Abs(h - 1) < .005f ? UI.B("olağan hız", UI.Soluk) : UI.B($"hız {(h >= 1 ? "+" : "−")}%{Mathf.Abs(h - 1) * 100:0}", h >= 1 ? UI.Yesil : UI.Kirmizi)));
    }
}
