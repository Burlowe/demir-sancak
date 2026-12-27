using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Kale kusatmasi: kocbasi, merdivenler, mancinik, kapinin icerden acilmasi, avluyu ele gecirme ve bitis kosullari.
/// Gorev dagitimi Kusatma.Gorev'de. Yonler haritadan okunur; kalenin hangi tarafa baktigi onemsizdir.
/// </summary>
public partial class Kusatma : MonoBehaviour
{
    public const float Sure = 600;
    const float EleSure = 55, IcAcmaSure = 7, KapiSaglamlik = 1.8f;

    public int saldiran, savunan;
    public readonly List<Merdiven> merdivenler = new List<Merdiven>();
    public readonly List<Mancinik> manciniklar = new List<Mancinik>();
    public float ele;
    public Kocbasi koc;
    public int icSald, icSav;
    /// <summary>Sur ustundeki saldiran ve savunan sayisi.</summary>
    [System.NonSerialized] public int surSald, surSav;
    /// <summary>Saldiranlar kapiyi icerden aciyor (0-1).</summary>
    [System.NonSerialized] public float icAcma;
    [System.NonSerialized] public bool icerdenAcildi;

    Savas sv;
    HaritaBilgi h;
    /// <summary>Kapidan avluya bakan yatay yon.</summary>
    Vector3 ic, yanY;
    float t, sayT;
    int surSeviye;
    bool ilkMerdiven, navYenilendi;
    readonly Dictionary<Savasci, Transform> yuva = new Dictionary<Savasci, Transform>();

    Ordu Sa => sv.ordular[saldiran];
    Ordu Sv => sv.ordular[savunan];
    public bool KapiDusman(int takim) => takim == saldiran;
    public bool Acik => h.kapi.Kirik;
    public Vector3 TakviyeNokta => h.avlu.position + ic * 11;
    Vector3 KapiIci => h.kapi.transform.position + ic * 5.5f;

    bool Yukarida(Vector3 p) => p.y > h.avlu.position.y + 3.5f;
    float Derinlik(Vector3 p) => Vector3.Dot(p - h.kapi.transform.position, ic);

    // ---------------------------------------------------------------- kurulum
    public void Hazirla(Savas s)
    {
        sv = s;
        h = s.harita;
        saldiran = s.ayar.oyuncuSaldiran ? 0 : 1;
        savunan = 1 - saldiran;
        ic = Geo.Duz(h.avlu.position - h.kocSon.position).normalized;
        yanY = Vector3.Cross(Vector3.up, ic);
        var g = s.ayar.sefer;
        float kapi = KapiSaglamlik;
        if (g != null)
        {
            surSeviye = Seviye(g, Yapi.Sur);
            kapi *= 1 + .35f * Seviye(g, Yapi.Kapi);
        }
        h.kapi.canMax *= kapi;
        h.kapi.can = h.kapi.canMax;
    }

    static int Seviye(SavasGirdi g, Yapi y) => g.yapi != null && g.yapi.Length > (int)y ? Mathf.Clamp(g.yapi[(int)y], 0, 3) : 0;

    /// <summary>Seferde mancinik yalniz kusatma hazirligi tamamlandiysa vardir (0: kocbasi ve merdiven).</summary>
    static bool MancinikVar(SavasGirdi g) => g == null || g.kusatmaHazirlik > 0;

    public void Yerlestir()
    {
        for (int i = 0; i < h.merdivenAlt.Length; i++) merdivenler.Add(Merdiven.Yarat(i, h.merdivenAlt[i].position, h.merdivenUst[i].position));
        if (MancinikVar(sv.ayar.sefer))
        {
            foreach (var p in h.mancinik) manciniklar.Add(Mancinik.Yarat(p, saldiran));
        }
        koc = Kocbasi.Yarat(h, this);
        KuleOkculari();
        SavunmaYerlestir();
        foreach (var b in Sa.birlikler)
        {
            b.emir = Emir.Hucum;
            b.duzen = Duzen.Saf;
        }
        Sv.usYon = ic;
        DalgaKur();
    }

    /// <summary>Okcu kulesi yapisi her seviyede dort nobetci okcu verir; bunlar garnizondan sayilmaz.</summary>
    void KuleOkculari()
    {
        var g = sv.ayar.sefer;
        int n = g == null ? 0 : Seviye(g, Yapi.OkcuKulesi) * 4;
        if (n == 0) return;
        var b = Sv.birlikler.Find(x => x.sinif == Sinif.Okcu);
        if (b == null)
        {
            b = new Birlik { ordu = Sv, sinif = Sinif.Okcu, ad = Tanimlar.SinifAd[(int)Sinif.Okcu] };
            Sv.birlikler.Add(b);
        }
        for (int i = 0; i < n; i++) sv.Ekle(Tanimlar.Birim(Sv.kr, Sinif.Okcu), savunan, h.avlu.position, Birlik.Aci(-ic), b);
        b.bas = b.Sayi;
    }

    /// <summary>Okcular sur yuvalarina, digerleri ic mevzilere.</summary>
    void SavunmaYerlestir()
    {
        int k = 0;
        int j = 0;
        float yon = Birlik.Aci(-ic);
        foreach (var b in Sv.birlikler)
        {
            foreach (var s in b.uye)
            {
                bool sur = Ok(s) && k < h.surYuva.Length;
                Transform y = sur ? h.surYuva[k++] : h.icYuva[j++ % h.icYuva.Length];
                yuva[s] = y;
                Vector3 r = Random.insideUnitSphere * 1.6f;
                Koy(s, y.position + (sur ? Vector3.zero : new Vector3(r.x, 0, r.z)), y.eulerAngles.y);
            }
        }
        foreach (var b in Sv.birlikler)
        {
            b.capa = b.hedef = b.Ort();
            b.emir = Emir.Koru;
        }
        if (Sv.komutan)
        {
            Koy(Sv.komutan, h.avlu.position - ic * 6, yon);
            if (Sv.takim == 0) sv.oyuncu.g.sapma = yon;
        }
        if (!Sv.sancaktar) return;
        Koy(Sv.sancaktar, h.avlu.position, yon);
        yuva[Sv.sancaktar] = h.avlu;
    }

    static void Koy(Savasci s, Vector3 p, float y)
    {
        if (NavMesh.SamplePosition(p, out var n, 2.5f, NavMesh.AllAreas)) p = n.position;
        if (SavasZemin.Zemin(p + Vector3.up * 1.2f, 4, out var z)) p = z;
        s.Isinla(p, y);
    }

    // ---------------------------------------------------------------- etkiler
    /// <summary>Mazgal ve sur seviyesi, surdaki savunani oklardan korur.</summary>
    public float OkKoruma(Savasci s) => s.takim == savunan && Yukarida(s.Konum) ? .48f - .08f * surSeviye : 1;

    public float MoralEk(int takim)
    {
        float m = takim == savunan ? 18 : 4;
        float k = takim == saldiran ? 1 : -1;
        if (Acik) m += 5 * k;
        if (icSald > icSav + 2) m += 9 * k;
        if (surSald > surSav + 3) m += 6 * k;
        if (takim == saldiran && !Acik && surSald == 0 && sv.sure > 240) m -= 6;
        return m;
    }

    public Vector3 KacisNokta(Savasci s) => s.takim == saldiran ? h.us0.position - ic * 25 : h.avlu.position + ic * 12;

    // ---------------------------------------------------------------- bitis
    public bool Sonuc(out bool kz, out string n)
    {
        kz = false;
        n = "";
        bool biz = saldiran == 0;
        if (ele >= 1)
        {
            kz = biz;
            n = kz ? "Avluya sancağını diktin, kale senin!" : "Düşman kaleyi ele geçirdi.";
            return true;
        }
        if (sv.sure > Sure)
        {
            kz = !biz;
            n = kz ? "Kale son ana kadar dayandı!" : "Kuşatma uzadı, ordumuz çekildi.";
            return true;
        }
        if (Time.frameCount % 10 != 0) return false;
        int a = Sa.Savasan + Sa.yedek;
        int b = Sv.Savasan + Sv.yedek;
        if (sv.sure > 90 && a < Mathf.Max(3, Sa.bas * .12f)) a = 0;
        if (a == 0)
        {
            kz = !biz;
            n = kz ? "Kuşatma kırıldı, kale bizde kaldı." : "Saldırımız eridi, kale düşmedi.";
            return true;
        }
        if (b > 0) return false;
        kz = biz;
        n = kz ? "Kaledeki son savunmacı da düştü." : "Kalede savunacak kimse kalmadı.";
        return true;
    }

    // ---------------------------------------------------------------- adim
    public void Adim(float dt)
    {
        if (Acik && !navYenilendi)
        {
            navYenilendi = true;
            SavasZemin.NavDegisti();
        }
        koc.Adim(dt);
        for (int i = 0; i < manciniklar.Count; i++) manciniklar[i].Adim(dt);
        MerdivenAdim(dt);
        sayT -= dt;
        if (sayT < 0)
        {
            sayT = .25f;
            SayimYap();
        }
        AvluAdim(dt);
        IcKapiAdim(dt);
        t -= dt;
        if (t > 0) return;
        t = .8f;
        GorevDagit();
    }

    void SayimYap()
    {
        icSald = icSav = surSald = surSav = 0;
        Vector3 a = h.avlu.position;
        for (int i = 0; i < sv.izgara.n; i++)
        {
            ref var k = ref sv.izgara.hep[i];
            bool sal = k.takim == saldiran;
            if (k.y > a.y + 3.5f)
            {
                if (sal) surSald++;
                else surSav++;
                continue;
            }
            float x = k.x - a.x;
            float z = k.z - a.z;
            if (x * x + z * z > 144 || k.y < a.y - 3) continue;
            if (k.s.yz != null && k.s.yz.kaciyor) continue;
            if (sal) icSald++;
            else icSav++;
        }
    }

    void AvluAdim(float dt)
    {
        if (icSald > icSav)
        {
            if (ele == 0) sv.Bildir(saldiran == 0 ? "Avluyu ele geçiriyoruz!" : "Düşman avluyu ele geçiriyor!", saldiran == 0 ? 0 : 1);
            ele = Mathf.Min(1, ele + dt / EleSure * Mathf.Clamp((icSald - icSav) / 5f, .5f, 1.6f));
        }
        else if (icSav > 0 || icSald == 0) ele = Mathf.Max(0, ele - dt / 40f);
    }

    /// <summary>Surdan inip kapinin arkasini tutan saldiranlar kapiyi icerden acar: suru almak kusatmayi kisaltir.</summary>
    void IcKapiAdim(float dt)
    {
        if (Acik) return;
        int sal = sv.izgara.Say(KapiIci, 4.5f, saldiran);
        int sav = sv.izgara.Say(KapiIci, 5.5f, savunan);
        bool tutuyor = sal >= 2 && sal > sav && KapiIcindeMi(saldiran);
        if (tutuyor && icAcma == 0) sv.Bildir(saldiran == 0 ? "Adamlarımız kapıyı içeriden açıyor!" : "Düşman kapıyı içeriden açıyor!", saldiran == 0 ? 0 : 1);
        icAcma = Mathf.Clamp01(icAcma + (tutuyor ? dt / IcAcmaSure : -dt / 5));
        if (icAcma < 1) return;
        icerdenAcildi = true;
        sv.Bildir(saldiran == 0 ? "Kapı içeriden açıldı!" : "Düşman kapıyı içeriden açtı!", saldiran == 0 ? 0 : 1);
        h.kapi.Vur(h.kapi.can + 1, h.kapi.transform.position + Vector3.up * 1.5f);
    }

    /// <summary>Sayilanlar gercekten iceride mi (kapinin disinda yigilanlar sayilmasin)?</summary>
    bool KapiIcindeMi(int takim)
    {
        int n = 0;
        for (int i = 0; i < sv.izgara.n; i++)
        {
            ref var k = ref sv.izgara.hep[i];
            if (k.takim != takim) continue;
            var p = new Vector3(k.x, k.y, k.z);
            if (Derinlik(p) > 1.5f && !Yukarida(p) && Geo.DuzKare(p, KapiIci) < 21) n++;
        }
        return n >= 2;
    }

    void MerdivenAdim(float dt)
    {
        for (int i = 0; i < merdivenler.Count; i++)
        {
            var m = merdivenler[i];
            if (m.kurulu || !MerdivenAcik(i)) continue;
            int n = sv.izgara.Say(m.alt, 2.65f, saldiran);
            if (n >= 2 || m.kurulum > .3f) m.kurulum = Mathf.Min(1, m.kurulum + dt * .16f * (1 - .14f * surSeviye) * Mathf.Clamp(n, 1, 4));
            if (m.kurulum > 0) m.Yatir(m.kurulum);
            if (m.kurulum < 1) continue;
            m.kurulu = true;
            Ses.Cal("merdiven", m.ust, .9f);
            Efekt.Toz(m.ust, 5, 1);
            if (ilkMerdiven) continue;
            ilkMerdiven = true;
            sv.Bildir(saldiran == 0 ? "Merdivenler dayandı, surlara!" : "Düşman surlara merdiven dayadı!", saldiran == 0 ? 0 : 1);
        }
    }

    // ---------------------------------------------------------------- mancinik
    public void GulleVurdu(Vector3 p, int takim)
    {
        if (takim == saldiran && Vector3.Distance(p, h.kapi.transform.position) < 6) h.kapi.Vur(140, p);
    }

    public bool MancinikYakin(Savasci p, out Mancinik m)
    {
        m = null;
        if (p.takim != saldiran) return false;
        for (int i = 0; i < manciniklar.Count; i++)
        {
            if (Vector3.Distance(manciniklar[i].transform.position, p.Konum) >= 4.6f) continue;
            m = manciniklar[i];
            return true;
        }
        return false;
    }

    public Vector3 GulleHedef()
    {
        int n = sv.izgara.say[savunan];
        if (n == 0) return h.avlu.position;
        var s = sv.izgara.taraf[savunan][Random.Range(0, n)].s;
        return s.Konum + new Vector3(Random.Range(-11f, 11f), 0, Random.Range(-11f, 11f));     // sura dogru atar, tek askeri avlamaz
    }
}
