using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Esyalarin arayuzde gosterimi: simge, kalite rengi, ozellikler ve kusanilanla karsilastirma.</summary>
public static class EsyaBilgi
{
    public struct Deger { public string ad, birim; public float v; public bool azIyi; public string bicim; }

    static readonly string[] YuvaAd = { "Silah 1", "Silah 2", "Silah 3", "Silah 4", "Miğfer", "Gövde", "Bacak", "Eldiven", "Pelerin", "Binek" };
    public static string Yuva(int y) => YuvaAd[y];
    public static readonly string[] TurAd = { "Silah", "Kalkan", "Miğfer", "Gövde zırhı", "Bacaklık", "Eldiven", "Pelerin", "Binek", "Erzak", "Ticaret malı" };
    static readonly string[] SilahAd = { "Tek el", "Çift el", "Mızrak", "Süvari kargısı", "Yay", "Arbalet", "Fırlatma", "Kalkan", "Sancak" };
    static readonly string[] HasarAd = { "Kesici", "Delici", "Ezici" };

    public static bool Mal(EsyaT t) => t.tur == EsyaTur.Mal || t.tur == EsyaTur.Erzak;
    public static Color Renk(Esya e) { var t = Esyalar.Bul(e.id); return t == null || Mal(t) ? UI.Krem : UI.Kalite[Mathf.Clamp(e.kalite, 0, 4)]; }

    /// <summary>Esya simgesi; henuz uretilmemisse turunun siluetine duser (soluk).</summary>
    public static Sprite Simge(string id, out bool siluet)
    {
        siluet = false;
        var t = Esyalar.Bul(id);
        if (t == null) return null;
        var s = UI.S(t.ikon);
        if (!s && t.ikon != null && t.ikon.Length > 2 && Tanimlar.Yedek.TryGetValue(t.ikon.Substring(2), out var y)) s = UI.S(t.ikon.Substring(0, 2) + y);
        if (s) return s;
        siluet = true;
        return UI.S("sl_" + SiluetNo(t.tur));
    }

    static int SiluetNo(EsyaTur t) => t switch { EsyaTur.Silah => 0, EsyaTur.Kalkan => 3, EsyaTur.Migfer => 4, EsyaTur.Govde => 5, EsyaTur.Bacak => 6, EsyaTur.Eldiven => 7, EsyaTur.Pelerin => 8, _ => 9 };

    /// <summary>Kare yuva: zemin, simge, kalite cercevesi ve adet.</summary>
    public class YuvaG
    {
        public RectTransform r; public Image zemin, simge, cerceve; public TMPro.TextMeshProUGUI adet;
        public void Koy(Esya e, int bosSiluet = -1)
        {
            bool var_ = e != null;
            bool sil = false;
            var s = var_ ? Simge(e.id, out sil) : bosSiluet >= 0 ? UI.S("sl_" + bosSiluet) : null;
            simge.sprite = s;
            simge.enabled = s;
            // uzun silahlar kare yuvayi capraz doldurur
            bool uzun = s && !sil && var_ && s.rect.width > s.rect.height * 1.7f;
            simge.rectTransform.localRotation = Quaternion.Euler(0, 0, uzun ? 45 : 0);
            simge.rectTransform.localScale = Vector3.one * (uzun ? 1.34f : 1);
            simge.color = !var_ ? new Color(.62f, .52f, .38f, .30f) : sil ? new Color(.86f, .76f, .58f, .85f) : Color.white;
            var t = var_ ? Esyalar.Bul(e.id) : null;
            cerceve.enabled = var_ && t != null && !Mal(t);
            if (cerceve.enabled) cerceve.sprite = UI.S("kalite_" + Mathf.Clamp(e.kalite, 0, 4));
            adet.text = var_ && e.adet > 1 ? e.adet.ToString() : "";
        }
    }

    public static YuvaG Kur(Transform e, float x, float y, float boy)
    {
        var q = new YuvaG { r = UI.K(e, "yuva", x, y, boy, boy) };
        q.zemin = UI.Resim(q.r, "yuva", null, true, true);
        q.simge = UI.Resim(UI.Dolu(q.r, "simge", boy * .11f, boy * .11f, boy * .11f, boy * .11f), null);
        q.simge.preserveAspect = true;
        q.cerceve = UI.Resim(UI.Dolu(q.r, "kalite"), "kalite_1", null, true);
        q.cerceve.fillCenter = true;
        q.adet = UI.Y(q.r, "", Mathf.Max(16, boy * .22f), boy * .30f, boy * .70f, boy * .62f, boy * .26f, TMPro.TextAlignmentOptions.Right, UI.Krem, true);
        UI.Golge(q.adet);
        return q;
    }

    // ---------------------------------------------------------------- ozellikler
    public static List<Deger> Degerler(Esya e)
    {
        var l = new List<Deger>();
        var t = Esyalar.Bul(e.id);
        if (t == null) return l;
        void E(string ad, float v, string birim = "", string b = "0", bool azIyi = false) => l.Add(new Deger { ad = ad, v = v, birim = birim, bicim = b, azIyi = azIyi });
        float kz = Tanimlar.KaliteZirh[Mathf.Clamp(e.kalite, 0, 4)];
        if (t.tur == EsyaTur.Silah || t.tur == EsyaTur.Kalkan)
        {
            var s = Tanimlar.SilahK(t.savasId, e.kalite);
            if (s == null) return l;
            if (s.tip == SilahTip.Kalkan) E("Dayanım", s.kalkanCan);
            else if (s.Menzilli) { E("Hasar", s.saplama); E("Atış", s.adet); E("Menzil gücü", s.mermiHiz); if (s.gerSure > 0) E("Gerilme", s.gerSure, " sn", "0.00", true); }
            else { if (s.savurma > 0) E("Savurma", s.savurma); if (s.saplama > 0) E("Saplama", s.saplama); E("Hız", s.hiz * 100); E("Uzunluk", s.uzun * 100, " cm"); }
            E("Ağırlık", s.agirlik, " kg", "0.0", true);
        }
        else if (t.tur == EsyaTur.Binek)
        {
            var b = Tanimlar.Binek(t.savasId);
            if (b == null) return l;
            E("Can", b.can * kz); E("Hız", b.hiz * 3.6f, " km/s"); E("Çeviklik", b.manevra * 100); E("Zırh", b.zirh * kz);
        }
        else if (!Mal(t))
        {
            var z = Zirh(t);
            if (z != null)
            {
                if (z.kafa > 0) E("Kafa", z.kafa * kz);
                if (z.govde > 0) E("Gövde", z.govde * kz);
                if (z.kol > 0) E("Kol", z.kol * kz);
                if (z.bacak > 0) E("Bacak", z.bacak * kz);
            }
            E("Ağırlık", t.agirlik, " kg", "0.0", true);
        }
        return l;
    }

    static ZirhT Zirh(EsyaT t) => t.tur switch
    {
        EsyaTur.Migfer => Tanimlar.Zirh(Tanimlar.Migferler, t.savasId),
        EsyaTur.Govde => Tanimlar.Zirh(Tanimlar.Govdeler, t.savasId),
        EsyaTur.Bacak => Tanimlar.Zirh(Tanimlar.Bacaklar, t.savasId),
        EsyaTur.Eldiven => Tanimlar.Zirh(Tanimlar.Eldivenler, t.savasId),
        _ => null
    };

    /// <summary>Tek satirlik ozet: "Savurma 32 · Saplama 26 · ..."</summary>
    public static string Ozet(Esya e, int enCok = 3)
    {
        var l = Degerler(e);
        var s = new StringBuilder();
        for (int i = 0; i < l.Count && i < enCok; i++)
        {
            if (i > 0) s.Append(" · ");
            s.Append(l[i].ad).Append(' ').Append(l[i].v.ToString(l[i].bicim, UI.Tr)).Append(l[i].birim);
        }
        return s.ToString();
    }

    public static string TurYazi(EsyaT t)
    {
        if (t.tur != EsyaTur.Silah) return TurAd[(int)t.tur];
        var s = Tanimlar.Silah(t.savasId);
        return s == null ? TurAd[0] : SilahAd[(int)s.tip] + (s.Menzilli ? "" : " · " + HasarAd[(int)s.tur]);
    }

    /// <summary>Ayni turden kusanilmis esya (karsilastirma icin). Silahta once ayni tip aranir.</summary>
    public static Esya Kusanilan(Karakter k, Esya e)
    {
        var t = Esyalar.Bul(e.id);
        if (t == null || Mal(t)) return null;
        Esya ilk = null;
        for (int i = 0; i < 10; i++)
        {
            var q = k.kusanilan[i];
            if (q == null || ReferenceEquals(q, e)) continue;
            var qt = Esyalar.Bul(q.id);
            if (qt == null || qt.tur != t.tur) continue;
            if (t.tur != EsyaTur.Silah) return q;
            var a = Tanimlar.Silah(t.savasId);
            var b = Tanimlar.Silah(qt.savasId);
            if (a == null || b == null) continue;
            if (a.tip == b.tip) return q;
            if (ilk == null && a.Menzilli == b.Menzilli) ilk = q;
        }
        return ilk;
    }

    static string DegerMetni(Esya e, Esya kiyas)
    {
        var l = Degerler(e);
        var k = kiyas != null ? Degerler(kiyas) : null;
        var s = new StringBuilder();
        foreach (var d in l)
        {
            if (s.Length > 0) s.Append('\n');
            s.Append(UI.B(d.ad, UI.Soluk)).Append("  ").Append(d.v.ToString(d.bicim, UI.Tr)).Append(d.birim);
            if (k == null) continue;
            float o = 0;
            foreach (var q in k) if (q.ad == d.ad) o = q.v;
            float f = d.v - o;
            if (Mathf.Abs(f) < .045f) continue;
            bool iyi = f > 0 != d.azIyi;
            s.Append("  ").Append(UI.B((f > 0 ? "+" : "−") + Mathf.Abs(f).ToString(d.bicim, UI.Tr), iyi ? UI.Yesil : UI.Kirmizi));
        }
        return s.ToString();
    }

    /// <summary>Esya ipucu; k verilirse kusanilanla yan yana karsilastirir. dip: fiyat, tiklama bilgisi.</summary>
    public static IpucuVeri Ipucu(Esya e, Karakter k = null, string dip = null)
    {
        var t = Esyalar.Bul(e.id);
        if (t == null) return null;
        bool mal = Mal(t);
        var kus = k != null ? Kusanilan(k, e) : null;
        string m = DegerMetni(e, kus);
        var v = new IpucuVeri { baslik = Esyalar.Ad(e), renk = Renk(e), alt = TurYazi(t), metin = (m == "" ? "" : m + "\n") + UI.B(t.aciklama ?? "", UI.Soluk), dip = dip };
        if (mal) v.metin = t.aciklama;
        if (kus != null) v.kiyas = new IpucuVeri { baslik = Esyalar.Ad(kus), renk = Renk(kus), alt = UI.B("Kuşanılan", UI.Altin), metin = DegerMetni(kus, null) };
        return v;
    }
}
