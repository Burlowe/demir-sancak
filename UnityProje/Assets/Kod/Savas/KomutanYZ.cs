using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ordu komutani: araziyi ve iki ordunun yapisini okur, bir doktrin secer, onu asamalar halinde uygular ve rakibin hamlelerine karsilik verir.
/// Parcalar: Doktrin (secim), Hat (dizilis), Uygula (asamalar), Tepki (anlik karsiliklar).
/// </summary>
public partial class KomutanYZ
{
    public enum Plan { Kurulum, Savunma, Ilerleme, OkDuellosu, Hucum, GeriCekilme, SahteRicat, Cekilme }

    public readonly Ordu o;
    public Plan plan = Plan.Kurulum;
    public Doktrin doktrin;
    public string gunluk = "";
    /// <summary>Koy savunmasinda yagmacilarin hedefi.</summary>
    public Vector3? yagmaYeri;

    float t, planT, mizac;
    Vector3 mevzi;
    bool basladi, komutansiz;
    int kayipO, sonKalan;
    float kayipT;
    readonly Dictionary<Birlik, float> kilit = new Dictionary<Birlik, float>();
    readonly Dictionary<Birlik, int> kanat = new Dictionary<Birlik, int>();
    readonly HashSet<string> dendi = new HashSet<string>();

    // anlik durum (her kararda bir kez hesaplanir)
    Vector3 biz, onlar, ile, sag;
    float uzak, oran, okBiz, okOnlar, moral;
    bool temas;

    Ordu D => o.dusman;

    public KomutanYZ(Ordu o)
    {
        this.o = o;
        mizac = Random.value;
    }

    public void KomutanDustu() => komutansiz = true;

    /// <summary>Kesif haberi: rakip komutanin hamlesi oyuncuya duyurulur.</summary>
    void De(string s, int renk = 2, bool birKez = true)
    {
        if (birKez && !dendi.Add(s)) return;
        gunluk += $"[{Savas.I.sure:F0}s] {s}\n";
        if (o.takim == 1) Savas.I.Bildir("Keşif: " + s, renk);
    }

    // ---------------------------------------------------------------- olculer
    static float Guc(Ordu a)
    {
        float g = 1;
        for (int i = 0; i < a.birlikler.Count; i++)
        {
            var b = a.birlikler[i];
            if (!b.bozgun) g += b.Guc();
        }
        return g + a.yedek * 70;
    }

    static float Pay(Ordu a, Sinif s1, Sinif s2 = (Sinif)(-1))
    {
        float x = 0;
        float y = 1;
        for (int i = 0; i < a.birlikler.Count; i++)
        {
            var b = a.birlikler[i];
            float g = b.Guc();
            y += g;
            if (b.sinif == s1 || b.sinif == s2) x += g;
        }
        return x / y;
    }

    static Vector3 Merkez(Ordu a)
    {
        Vector3 s = Vector3.zero;
        int n = 0;
        for (int i = 0; i < a.birlikler.Count; i++)
        {
            var b = a.birlikler[i];
            if (b.Sayi == 0 || b.dagildi) continue;
            s += b.Ort() * b.Sayi;
            n += b.Sayi;
        }
        return n > 0 ? s / n : a.us;
    }

    void DurumOku()
    {
        biz = Merkez(o);
        onlar = Merkez(D);
        Vector3 y = Geo.Duz(onlar - biz);
        uzak = y.magnitude;
        ile = uzak > .1f ? y / uzak : -o.usYon;
        sag = Vector3.Cross(Vector3.up, ile);
        oran = Guc(o) / Guc(D);
        okBiz = Pay(o, Sinif.Okcu, Sinif.AtliOkcu);
        okOnlar = Pay(D, Sinif.Okcu, Sinif.AtliOkcu);
        moral = o.moralOrt;
        temas = TemasVar();
        KayipIzle();
    }

    bool TemasVar()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi > 0 && !b.atliBirlik && !b.bozgun && b.temas && b.dusmanYakin < 10) return true;
        }
        return false;
    }

    /// <summary>Son on iki saniyede kac kisi kaybettik? (temassiz kayip: ok yiyoruz)</summary>
    void KayipIzle()
    {
        kayipT += .8f;
        if (kayipT < 12) return;
        kayipT = 0;
        int k = o.Kalan;
        kayipO = Mathf.Max(0, sonKalan - k);
        sonKalan = k;
    }

    // ---------------------------------------------------------------- karar dongusu
    public void Adim(float dt)
    {
        t -= dt;
        planT += dt;
        if (t > 0) return;
        t = komutansiz ? 2.2f : .8f;
        if (!basladi)
        {
            Basla();
            return;
        }
        DurumOku();
        if (plan == Plan.Cekilme)
        {
            CekilmeAdim();
            return;
        }
        var eski = plan;
        PlanSec();
        if (eski != plan) t = .1f;
        Uygula();
        if (!komutansiz) Tepki();
    }

    void Basla()
    {
        basladi = true;
        sonKalan = o.Kalan;
        DurumOku();
        Bol();
        DoktrinSec();
        Hat(mevzi, ile, Duzen.Saf);
        De(DoktrinSozu());
    }

    void Degis(Plan p)
    {
        if (plan == p) return;
        plan = p;
        planT = 0;
        if (o.takim == 1) Davul(p);
        switch (p)
        {
            case Plan.Savunma: De("Düşman mevzilenip bizi bekliyor."); break;
            case Plan.OkDuellosu: De("Düşman okçularını öne sürüyor!"); break;
            case Plan.Ilerleme: De("Düşman hattı üzerimize yürüyor!", 1); break;
            case Plan.Hucum:
                De("Düşman topyekûn hücuma kalktı!", 1);
                Ses.Cal(o.takim == 1 ? "boru_dusman" : "boru_hucum", biz, 1);
                break;
            case Plan.GeriCekilme: De("Düşman geri çekilip toparlanıyor!", 0); break;
            case Plan.SahteRicat: De("Düşman birden geri çekiliyor!", 0); break;
            case Plan.Cekilme: De("Düşman komutanı savaşı bırakıyor, ordusu çekiliyor!", 0); break;
        }
    }

    /// <summary>Dusman emirleri uzaktan davulla duyulur: dikkatli oyuncu hamleyi gormeden isitir.</summary>
    void Davul(Plan p)
    {
        string ad = p == Plan.Hucum ? "davul_hucum" : p == Plan.Ilerleme || p == Plan.OkDuellosu ? "davul_ilerle" : p == Plan.Savunma ? "davul_dur" : "davul_cekil";
        Ses.Cal(ad, biz, .9f);
    }

    // ---------------------------------------------------------------- birlik emirleri
    bool Kilitli(Birlik b) => b.bozgun || kilit.TryGetValue(b, out float k) && k > Time.time;

    void Kilitle(Birlik b, float sn) => kilit[b] = Time.time + sn;

    void Ver(Birlik b, Emir e, Vector3 p, float y, Duzen d)
    {
        if (Kilitli(b)) return;
        if (b.duzen != d) b.DuzenVer(d);
        bool yonBozuk = !b.temas && b.dusmanYakin > 14 && Mathf.Abs(Mathf.DeltaAngle(b.hedefYon, y)) > 22;
        if (b.emir != e || yonBozuk || Geo.DuzKare(b.hedef, p) > 25) b.EmirVer(e, Birlik.Sinirla(p), y);
    }

    void HucumVer(Birlik b, Duzen d)
    {
        if (Kilitli(b) || b.emir == Emir.Hucum) return;
        if (b.duzen != d) b.DuzenVer(d);
        b.EmirVer(Emir.Hucum);
    }

    int Kanat(Birlik b)
    {
        if (kanat.TryGetValue(b, out int k)) return k;
        k = b.sinif == Sinif.AtliOkcu || b.sinif == Sinif.HafifPiyade ? -1 : 1;
        kanat[b] = k;
        return k;
    }

    /// <summary>Kalabalik hafif piyade ve atlilar iki kanada bolunur.</summary>
    void Bol()
    {
        int n = o.birlikler.Count;
        for (int i = 0; i < n && o.birlikler.Count < 8; i++)
        {
            var b = o.birlikler[i];
            bool uygun = b.sinif == Sinif.Suvari || b.sinif == Sinif.HafifPiyade || b.sinif == Sinif.AtliOkcu;
            if (!uygun || b.Sayi < 12) continue;
            var y = new Birlik { ordu = o, sinif = b.sinif, ad = b.ad.Replace(" II", "") + " II", atliBirlik = b.atliBirlik, duzen = b.duzen, capa = b.capa, yon = b.yon, hedefYon = b.yon };
            Vector3 yan = Vector3.Cross(Vector3.up, b.Ileri);
            b.uye.Sort((p, q) => Vector3.Dot(p.Konum, yan).CompareTo(Vector3.Dot(q.Konum, yan)));
            int yari = b.Sayi / 2;
            for (int k = 0; k < yari; k++)
            {
                var u = b.uye[k];
                y.uye.Add(u);
                u.birlik = y;
                if (u.yz != null) u.yz.b = y;
            }
            b.uye.RemoveRange(0, yari);
            y.bas = y.Sayi;
            b.bas = b.Sayi;
            o.birlikler.Add(y);
            kanat[y] = -1;
            kanat[b] = 1;
        }
    }
}
