using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>At: kademeli hizlanma, yuruyus-tiris-dortnal, hiza bagli donus, egime uyum ve kendi sagligi. Ezme kurallari Binek.Hucum'da.</summary>
public partial class Binek : MonoBehaviour
{
    [System.NonSerialized] public BinekT t;
    [System.NonSerialized] public Savasci binici, sahip;
    [System.NonSerialized] public int takim;
    [System.NonSerialized] public Transform tr, kEyer;
    [System.NonSerialized] public Quaternion eyerTers;
    public float can, canMax, hizi, sapma, faz, dayan = 100;
    public int yuruyus;
    public Vector3 itme;
    // binici ya da yapay zeka girdisi: istenen hiz (m/s) ve yon
    public float istHiz, istSapma;
    public bool zipla;

    public bool Canli => can > 0;
    public Vector3 HizVek => ileri * hizi;
    public Vector3 Konum => konum;
    public Vector3 Ileri => ileri;
    public float AzamiHiz => t.hiz * etki.atHiz;

    Vector3 konum;
    Vector3 ileri = Vector3.forward;
    YetenekEtki etki = YetenekEtki.Yok;
    Animator an;
    Transform[] kem;
    Transform kGog, kSag, kBoy, kBas;
    SkinnedMeshRenderer smr;
    Mesh[] lod;
    int lodS = -1;
    CharacterController cc;
    int durum, kareKay;
    float kilit, kilitZ, donH, egimX, egimZ, dusey, sesT, uzaklik = 10, ozgurT, cagri;
    bool yerde = true;
    bool otla;

    static readonly int pFaz = Animator.StringToHash("Faz");

    public static Binek Yarat(BinekT t, int kr, int tohum, Vector3 p, float sapma, Sancak sancak = null, YetenekEtki etki = null)
    {
        var g = new GameObject("At " + t.ad);
        var b = g.AddComponent<Binek>();
        b.t = t;
        b.tr = g.transform;
        b.etki = etki ?? YetenekEtki.Yok;
        b.tr.SetPositionAndRotation(p, Quaternion.Euler(0, sapma, 0));
        b.konum = p;
        b.sapma = b.istSapma = sapma;
        b.ileri = Geo.Yonden(sapma);
        b.can = b.canMax = t.can;
        var pal = KarakterKur.AtPalet(kr, Mathf.Abs(tohum) % 12);
        if (sancak != null)
        {
            pal.a = SancakUret.Renk(sancak.renkA);
            pal.b = SancakUret.Renk(sancak.renkB);
        }
        b.lod = KarakterKur.Al(Varliklar.I.at, t.parca, pal);
        b.smr = KarakterKur.Kur(Varliklar.I.atIskelet, b.lod, b.tr, out b.an, out b.kem);
        foreach (var k in b.kem)
        {
            switch (k.name)
            {
                case "saddle": b.kEyer = k; break;
                case "chest": b.kGog = k; break;
                case "pelvis": b.kSag = k; break;
                case "neck1": b.kBoy = k; break;
                case "head": b.kBas = k; break;
            }
        }
        b.eyerTers = Quaternion.Inverse(b.kEyer.rotation) * b.tr.rotation;
        b.faz = Mathf.Abs(tohum * .61f) % 1;
        b.kareKay = tohum & 1;
        Savas.I?.atlar.Add(b);
        return b;
    }

    public Vector3 DizginNokta => tr.TransformPoint(0, 1.72f, .30f) + (kEyer.position - tr.TransformPoint(0, 1.565f, -.02f));

    public void OyuncuYap(bool ac)
    {
        if (ac && !cc)
        {
            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = .55f;
            cc.height = 1.9f;
            cc.center = new Vector3(0, 1.05f, .25f);
            cc.stepOffset = .45f;
            cc.slopeLimit = 46;
            cc.skinWidth = .05f;
        }
        else if (!ac && cc)
        {
            Destroy(cc);
            cc = null;
        }
    }

    public void Dur() => istHiz = 0;

    /// <summary>Konum disaridan degistirildiyse onbellegi tazeler.</summary>
    public void KonumOku()
    {
        konum = tr.position;
        ileri = Geo.Yonden(sapma);
    }

    void Oyna(string s, float g = .22f)
    {
        int h = Animator.StringToHash(s);
        if (durum == h) return;
        durum = h;
        an.CrossFadeInFixedTime(h, g, 0);
    }

    public void Sahlan()
    {
        if (kilit > 0 || !Canli) return;
        kilit = 1.55f;
        durum = 0;
        hizi *= .1f;
        Oyna("at_sahlan", .1f);
        Ses.Cal("kisneme", konum + Vector3.up * 1.6f, .9f, Random.Range(.92f, 1.08f));
    }

    public bool Sahlaniyor => kilit > 0;

    public bool Kes(Vector3 a, Vector3 b, float kal, out Vector3 p)
    {
        p = default;
        Vector3 c = konum + Vector3.up * 1.2f;
        Vector3 d = b - a;
        float k = d.sqrMagnitude;
        float u = k < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(c - a, d) / k);
        if ((a + d * u - c).sqrMagnitude > 4.8f) return false;
        Vector3 bas = kBas.position;
        bool deg = Geo.ParcaParca(a, b, kGog.position + ileri * .15f, kSag.position - ileri * .15f, out _, out var p1, out var p2) < .31f + kal
            || Geo.ParcaParca(a, b, kBoy.position, bas, out _, out p1, out p2) < .15f + kal
            || Geo.ParcaParca(a, b, bas, bas + kBas.up * .5f, out _, out p1, out p2) < .11f + kal;
        if (deg) p = Vector3.Lerp(p2, p1, .8f);
        return deg;
    }

    // ---------------------------------------------------------------- ana adim
    public void Adim(float dt)
    {
        if (!Canli) return;
        kilit -= dt;
        kilitZ -= dt;
        if (!binici) Bosta(dt);
        HizAdim(dt);
        DonusAdim(dt);
        EgimAdim(dt);
        Vector3 hv = ileri * hizi + itme * 5;
        itme = Vector3.zero;
        if (cc) OyuncuIlerle(hv, dt);
        else YZIlerle(hv, dt);
        tr.rotation = Quaternion.Euler(egimX, sapma, egimZ);
        if (hizi > 3.5f) Ez();
        YuruyusAdim(dt);
    }

    void HizAdim(float dt)
    {
        float mx = AzamiHiz * (dayan < 10 ? .72f : 1) * Savas.HavaHiz;
        float hd = Mathf.Clamp(istHiz, -1.6f, mx);
        if (kilit > 0) hd = 0;
        dayan = Mathf.Clamp(dayan + dt * (hizi > 9 ? -4.2f : hizi > 5 ? 2 : 9), 0, 100);
        float iv;
        if (hd > hizi) iv = hizi < 2 ? 3.2f : hizi < 6 ? t.ivme : t.ivme * .62f;
        else iv = hd < .5f ? 7.5f : 4.6f;
        hizi = Mathf.MoveTowards(hizi, hd, iv * dt);
    }

    /// <summary>Yavasken yerinde doner, dortnalda genis kavis cizer; sert dizgin hizi yer ama kavisi daraltir.</summary>
    void DonusAdim(float dt)
    {
        float v = Mathf.Abs(hizi);
        float dm = Mathf.Lerp(158, 54, Mathf.Clamp01(v / 12)) * t.manevra * etki.atManevra;
        float f = Mathf.DeltaAngle(sapma, istSapma);
        if (Mathf.Abs(f) > 42 && hizi > 6.5f)
        {
            dm *= 1.28f;
            hizi -= dt * 4.2f;
        }
        float dh = kilit > 0 ? 0 : Mathf.Clamp(f * 3.4f, -dm, dm);
        donH = Mathf.MoveTowards(donH, dh, dm * 4.5f * dt);
        if (Mathf.Abs(donH) < .01f) return;
        sapma += donH * dt;
        ileri = Geo.Yonden(sapma);
    }

    void EgimAdim(float dt)
    {
        float eg = 0;
        if (uzaklik < 90)
        {
            float on = konum.y;
            float ar = konum.y;
            if (SavasZemin.Zemin(konum + ileri * .75f + Vector3.up * 1.3f, 3, out var a)) on = a.y;
            if (SavasZemin.Zemin(konum - ileri * .75f + Vector3.up * 1.3f, 3, out var b)) ar = b.y;
            eg = Mathf.Clamp(-Mathf.Atan2(on - ar, 1.5f) * Mathf.Rad2Deg, -26, 26);
        }
        egimX = Mathf.Lerp(egimX, yerde ? eg : egimX, dt * 7);
        egimZ = Mathf.Lerp(egimZ, -donH / 60 * Mathf.Clamp01(hizi / 9) * 10, dt * 5);
        if (eg < -8 && hizi > 4) hizi -= dt * (-eg - 8) * .16f;
        else if (eg > 8 && hizi > 4 && hizi < AzamiHiz * 1.06f && istHiz > hizi) hizi += dt * (eg - 8) * .05f;
    }

    void OyuncuIlerle(Vector3 hv, float dt)
    {
        if (zipla && yerde && hizi > 4 && kilit <= 0)
        {
            dusey = 5.2f;
            yerde = false;
            durum = 0;
            Oyna("at_zipla", .06f);
            kilitZ = .8f;
        }
        zipla = false;
        dusey = yerde && dusey <= 0 ? -4 : dusey - 13 * dt;
        var c = cc.Move((hv + Vector3.up * dusey) * dt);
        konum = tr.position;
        bool y = (c & CollisionFlags.Below) != 0;
        if (!y && yerde && dusey < 0 && SavasZemin.Zemin(konum + Vector3.up * .5f, 1.3f, out _)) y = true;
        if (y && !yerde)
        {
            Ses.Cal("nal", konum, .9f, .8f);
            Efekt.Toz(konum, 6, 1);
            dusey = 0;
        }
        yerde = y;
        float gv = Geo.Duz(cc.velocity).magnitude;
        if (gv < Mathf.Abs(hizi) * .5f && (c & CollisionFlags.Sides) != 0) EngeleCarp(gv);
        Vector3 ic = Savas.SinirIci(konum, 1);
        if (ic.x == konum.x && ic.z == konum.z) return;
        konum = ic;
        tr.position = ic;
    }

    void EngeleCarp(float gv)
    {
        if (hizi > 7)
        {
            Sahlan();
            if (binici) binici.HasarAl(4, null, Bolge.Bacak, konum, -ileri, HasarTur.Ezici, 0);
        }
        hizi = Mathf.Min(hizi, gv + .5f);
    }

    void YZIlerle(Vector3 hv, float dt)
    {
        Vector3 q = konum + hv * dt;
        if (SavasZemin.Serbest(q)) q.y = Mathf.Lerp(q.y, SavasZemin.Yukseklik(q.x, q.z), 1 - Mathf.Exp(-14 * dt));
        else
        {
            if (NavMesh.SamplePosition(q, out var nh, 1.2f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - q.y) < 2)
            {
                if (Geo.DuzKare(nh.position, q) > .0144f) hizi -= dt * 14 * Mathf.Sign(hizi);
                q.x = nh.position.x;
                q.z = nh.position.z;
            }
            else if (NavMesh.SamplePosition(konum, out nh, 8, NavMesh.AllAreas))
            {
                q = Vector3.MoveTowards(konum, nh.position, 4 * dt);
                hizi *= .9f;
            }
            else q = konum;
            if (SavasZemin.Zemin(q + Vector3.up * 1.5f, 4, out var z)) q.y = Mathf.Lerp(q.y, z.y, 1 - Mathf.Exp(-14 * dt));
        }
        // engele surten at hizini kaybeder
        float gercek = Geo.DuzMesafe(q, konum);
        if (hizi > 2 && gercek < hizi * dt * .4f) hizi = Mathf.MoveTowards(hizi, 1.5f, 18 * dt);
        konum = q;
        tr.position = q;
    }

    // ---------------------------------------------------------------- yuruyus, ses
    void YuruyusAdim(float dt)
    {
        float v = Mathf.Abs(hizi);
        int g;
        if (v < .25f) g = 0;
        else if (v < (yuruyus <= 1 ? 2.6f : 2.1f)) g = 1;
        else if (v < (yuruyus <= 2 ? 6.4f : 5.5f)) g = 2;
        else g = 3;
        yuruyus = g;
        float adim = g == 3 ? Mathf.Lerp(4.2f, 5.9f, (v - 5) / 8) : g == 2 ? Mathf.Lerp(2.1f, 3.1f, (v - 2) / 4) : 1.75f;
        if (hizi < -.1f) adim = 1.2f;
        if (g != 0) faz = Mathf.Repeat(faz + v / adim * dt, 1);
        else if (Mathf.Abs(donH) > 14) faz = Mathf.Repeat(faz + Mathf.Abs(donH) / 90 * dt, 1);
        if (uzaklik < 40 || ((Time.frameCount + kareKay) & 1) == 0) an.SetFloat(pFaz, faz);
        if (kilit <= 0 && kilitZ <= 0) Oyna(YuruyusKlip(g), g == 0 ? .3f : .25f);
        if (g > 0 && uzaklik < 55) NalSesi(v, adim, g, dt);
        if (binici && uzaklik < 30 && Random.value < dt * .05f) Ses.Cal("at_soluk", kBas.position, .4f);
    }

    string YuruyusKlip(int g)
    {
        if (hizi < -.1f) return "at_geri";
        switch (g)
        {
            case 3: return "at_dortnal";
            case 2: return "at_tiris";
            case 1: return "at_yuru";
        }
        return Mathf.Abs(donH) > 14 ? "at_don" : otla ? "at_otla" : "at_dur";
    }

    void NalSesi(float v, float adim, int g, float dt)
    {
        sesT += v / adim * dt * (g == 3 ? 3 : g == 2 ? 2 : 4);
        if (sesT < 1) return;
        sesT -= 1;
        Ses.Cal("nal", konum, g == 3 ? .75f : .4f, Random.Range(.88f, 1.12f));
        if (g < 2 || uzaklik > 45) return;
        Vector3 sag = new Vector3(ileri.z, 0, -ileri.x);
        Efekt.Toz(konum + ileri * Random.Range(-.8f, .8f) + sag * Random.Range(-.2f, .2f), g == 3 ? 2 : 1, g == 3 ? .9f : .5f);
    }

    // ---------------------------------------------------------------- binicisiz
    void Bosta(float dt)
    {
        ozgurT -= dt;
        if (ozgurT < 0)
        {
            ozgurT = Random.Range(3f, 7f);
            otla = Random.value < .5f;
            istHiz = 0;
            bool oyuncunun = sahip && sahip.Canli && sahip.oyuncu;
            if (!oyuncunun && Random.value < .6f && Savas.I.izgara.EnYakin(konum, 9, -1)) Urk();
        }
        if (cagri <= 0 || !sahip || !sahip.Canli) return;
        cagri -= dt;
        Vector3 d = Geo.Duz(sahip.Konum - konum);
        float m = d.magnitude;
        otla = false;
        istSapma = Birlik.Aci(d);
        istHiz = m > 12 ? 10 : m > 2.6f ? 3.4f : 0;
        if (istHiz == 0) cagri = 0;
    }

    void Urk()
    {
        istSapma = Random.Range(0f, 360f);
        istHiz = 6;
        otla = false;
        ozgurT = 2.5f;
    }

    public void Cagir()
    {
        cagri = 14;
        ozgurT = 14;
    }
}
