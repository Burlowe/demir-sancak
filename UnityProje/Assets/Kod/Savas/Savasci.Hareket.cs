using UnityEngine;
using UnityEngine.AI;

/// <summary>Yaya hareketi: ivme, donus ataleti, egim hizi, zemin takibi, ziplama ve siyrilma adimi.</summary>
public partial class Savasci
{
    /// <summary>Bu karede uygulanacak dis itme (kalabalik, darbe). Metre cinsinden; uygulaninca sifirlanir.</summary>
    [System.NonSerialized] public Vector3 itme;
    float dusBas;
    bool donuyor;
    float siyrilT;
    Vector3 siyrilYon;

    const float YuruHiz = 3.9f, DeparHiz = 6.3f, YanHiz = 3.0f, GeriHiz = 2.5f;

    public float HizCarpan
    {
        get
        {
            float k = birim.hiz * (1 - Mathf.Clamp01((yuk - 5) / 55) * .34f);
            return bitkin ? k * .84f : k;
        }
    }

    public void OyuncuYap(bool ac)
    {
        oyuncu = ac;
        if (ac && !Atli) CCAc();
        else if (cc)
        {
            Destroy(cc);
            cc = null;
        }
        if (binek) binek.OyuncuYap(ac);
    }

    void CCAc()
    {
        if (!cc) cc = gameObject.AddComponent<CharacterController>();
        cc.radius = .32f;
        cc.height = 1.75f;
        cc.center = new Vector3(0, .92f, 0);
        cc.stepOffset = .42f;
        cc.slopeLimit = 50;
        cc.skinWidth = .04f;
        cc.minMoveDistance = 0;
    }

    void YayaHareket(float dt)
    {
        bool kilit = TamGovde;
        Vector3 h = kilit ? Vector3.zero : Vector3.ClampMagnitude(Geo.Duz(g.hareket), 1);
        float mg = h.magnitude;
        Don(dt, kilit, mg);
        float ileriOran = mg > .01f ? Vector3.Dot(h / mg, ileri) : 0;
        depar = g.kos && mg > .5f && ileriOran > .55f && !bitkin && dayan > 2 && DeparOlur;
        float v = IstenenHiz(ileriOran, h, mg);
        if (depar) dayan = Mathf.Max(0, dayan - dt * (6.5f + yuk * .10f));
        Vector3 hz = Ivmelen(Geo.Duz(hiz), h * v, mg, kilit, dt);
        if (eylem == Eylem.Tekme || eylem == Eylem.Vur && saldiriYon == Yon.Dur && et < vurA1) hz += ileri * (dt * 3);
        SiyrilAdim(ref hz, dt, kilit);
        Zipla(kilit);
        if (cc) OyuncuIlerle(ref hz, dt);
        else YZIlerle(ref hz, dt);
        hiz = hz;
        itme = Vector3.zero;
    }

    bool DeparOlur => eylem != Eylem.Savun && eylem != Eylem.YayGer && eylem != Eylem.ArbNisan && eylem != Eylem.ArbKur && eylem != Eylem.KarYap;

    /// <summary>Hizli kosarken govde agir doner; vurus sirasinda yon neredeyse kilitlidir.</summary>
    void Don(float dt, bool kilit, float mg)
    {
        if (kilit) return;
        float v2 = hiz.x * hiz.x + hiz.z * hiz.z;
        float don = Mathf.Lerp(oyuncu ? 640 : 440, oyuncu ? 380 : 300, Mathf.Clamp01((v2 - 16) / 20));
        if (eylem == Eylem.Vur) don *= .35f;
        float fark = Mathf.DeltaAngle(sapma, g.sapma);
        bool duruyor = oyuncu && mg < .05f && eylem == Eylem.Yok && Mathf.Abs(fark) < 50 && !donuyor;
        if (duruyor) fark = 0;
        else donuyor = Mathf.Abs(fark) > 4;
        if (Mathf.Abs(fark) < .01f) return;
        sapma += Mathf.Clamp(fark * 14 * dt, -don * dt, don * dt);
        ileri = Geo.Yonden(sapma);
        tr.rotation = Quaternion.Euler(0, sapma, 0);
    }

    float IstenenHiz(float ileriOran, Vector3 h, float mg)
    {
        float v = depar ? DeparHiz : ileriOran < -.3f ? GeriHiz : ileriOran < .5f ? YanHiz : YuruHiz;
        v *= HizCarpan;
        switch (eylem)
        {
            case Eylem.Savun: v *= .52f; break;
            case Eylem.YayGer:
            case Eylem.ArbNisan: v *= nefesTutuyor ? .2f : .42f; break;
            case Eylem.ArbKur: v *= .25f; break;
            case Eylem.KarYap: v *= .1f; break;
            case Eylem.Hazir:
            case Eylem.Hazirla: v *= .86f; break;
            case Eylem.Vur: v *= .72f; break;
        }
        if (mg < .1f) return v;
        float eg = SavasZemin.Egim(konum, h / mg);
        return v * (eg > 0 ? Mathf.Clamp(1 - eg * .85f, .55f, 1) : Mathf.Min(1.10f, 1 - eg * .28f)) * Savas.HavaHiz;
    }

    /// <summary>Kalkis cabuk, depar kademeli; agir zirh ve yuksek hiz durmayi uzatir.</summary>
    Vector3 Ivmelen(Vector3 hz, Vector3 hedef, float mg, bool kilit, float dt)
    {
        float v = hz.magnitude;
        float iv;
        if (!yerde) iv = 2.5f;
        else if (kilit) iv = eylem == Eylem.Yerde ? 5 : 11;
        else if (mg < .05f) iv = v > 4.2f ? 9 : 17;
        else if (Vector3.Dot(hz, hedef) < 0) iv = v > 4.6f ? 13 : 20;
        else if (v < 3) iv = 15;
        else iv = depar ? 6.5f : 9;
        return Vector3.MoveTowards(hz, hedef, iv * (1 - Mathf.Min(60, yuk) * .008f) * dt);
    }

    // ---------------------------------------------------------------- siyrilma
    /// <summary>Savunurken Bosluk + yon: kisa bir yan adim. Ziplamanin yerini yalniz savunma tutulurken alir.</summary>
    void SiyrilAdim(ref Vector3 hz, float dt, bool kilit)
    {
        siyrilT -= dt;
        if (g.siyril && siyrilT < -.35f && !kilit && yerde && !Atli && dayan > 8 && g.hareket.sqrMagnitude > .05f)
        {
            siyrilT = .24f;
            siyrilYon = Geo.Duz(g.hareket).normalized;
            Harca(14);
            if (uzaklik < 25) Ses.Cal(yuk > 16 ? "adim_zirh" : "adim", konum, .7f, .85f);
            Efekt.Toz(konum, 3, .6f);
        }
        if (siyrilT > 0) hz = siyrilYon * (7.2f * HizCarpan);
        else if (siyrilT > -.05f) hz = Vector3.ClampMagnitude(hz, 2.2f);
    }

    void Zipla(bool kilit)
    {
        if (!g.zipla || !yerde || kilit || dayan <= 8 || !oyuncu) return;
        dusey = 4.7f;
        yerde = false;
        havaY = 0;
        Harca(10);
        Taban("zipla", .05f);
        an.Play(H("zipla"), 0, .35f);
        dusBas = konum.y;
    }

    // ---------------------------------------------------------------- oyuncu: CharacterController
    void OyuncuIlerle(ref Vector3 hz, float dt)
    {
        dusey = yerde && dusey <= 0 ? -3f : dusey - 13f * dt;
        var f = cc.Move((hz + itme * 6 + Vector3.up * dusey) * dt);
        konum = tr.position;
        bool y = (f & CollisionFlags.Below) != 0;
        if (y && !yerde) Kon();
        else if (!y && yerde && dusey < 0)
        {
            if (SavasZemin.Zemin(konum + Vector3.up * .3f, .85f, out _)) y = true;
            else
            {
                dusey = Mathf.Max(dusey, -1);
                dusBas = konum.y;
                havaY = 0;
            }
        }
        yerde = y;
        if (!yerde)
        {
            havaY += dt;
            dusBas = Mathf.Max(dusBas, konum.y);
        }
        if ((f & CollisionFlags.Sides) != 0)
        {
            Vector3 gv = Geo.Duz(cc.velocity);
            if (gv.sqrMagnitude < hz.sqrMagnitude * .36f) hz = gv;
        }
        Vector3 ic = Savas.SinirIci(konum, 1);
        if (ic.x != konum.x || ic.z != konum.z) KonumYaz(ic);
    }

    // ---------------------------------------------------------------- yapay zeka: yurunebilir alan
    void YZIlerle(ref Vector3 hz, float dt)
    {
        Vector3 p = konum + (hz + itme * 6) * dt;
        if (!yerde)
        {
            Dus(p, dt);
            return;
        }
        bool oynadi = hz.sqrMagnitude > .0004f || itme.sqrMagnitude > 1e-6f;
        if (!oynadi) return;
        if (SavasZemin.Serbest(p)) p.y = Mathf.Lerp(p.y, SavasZemin.Yukseklik(p.x, p.z), 1 - Mathf.Exp(-22 * dt));
        else
        {
            p = AlandaTut(p, ref hz, dt);
            if (SavasZemin.Zemin(new Vector3(p.x, p.y + 1.1f, p.z), 2.2f, out var z))
                p.y = Mathf.Abs(z.y - p.y) < .35f ? Mathf.Lerp(p.y, z.y, 1 - Mathf.Exp(-22 * dt)) : z.y;
            else
            {
                yerde = false;
                dusey = 0;
                havaY = 0;
                dusBas = p.y;
            }
        }
        KonumYaz(p);
    }

    /// <summary>Engel yakininda adimi yurunebilir alana oturtur; sikisan asker alana geri yurur.</summary>
    Vector3 AlandaTut(Vector3 p, ref Vector3 hz, float dt)
    {
        bool itildi = eylem == Eylem.Yerde || eylem == Eylem.Sendele;
        if (itildi)
        {
            Vector3 y = p - konum;
            return Physics.Raycast(konum + Vector3.up * .8f, y, .5f, Savas.DuvarMaske) ? konum : p;
        }
        if (NavMesh.SamplePosition(p, out var nh, .9f, NavMesh.AllAreas) && Mathf.Abs(nh.position.y - p.y) < 1.6f)
        {
            // duvara surtunen asker hizini duvara gore duzeltir: titreme olmaz
            Vector3 q = new Vector3(nh.position.x, p.y, nh.position.z);
            if (Geo.DuzKare(q, p) > 1e-5f) hz = Vector3.Lerp(hz, Geo.Duz(q - konum) / Mathf.Max(dt, 1e-3f), .5f);
            return q;
        }
        if (NavMesh.SamplePosition(konum, out nh, 6f, NavMesh.AllAreas)) return Vector3.MoveTowards(konum, nh.position, 4 * dt);
        return konum;
    }

    void Dus(Vector3 p, float dt)
    {
        dusey -= 13 * dt;
        p.y += dusey * dt;
        havaY += dt;
        dusBas = Mathf.Max(dusBas, konum.y);
        if (dusey < 0 && SavasZemin.Zemin(new Vector3(p.x, p.y + 1.2f, p.z), 1.25f, out var z))
        {
            p.y = z.y;
            KonumYaz(p);
            Kon();
            return;
        }
        KonumYaz(p);
        if (p.y < -60) Ol(Vector3.zero, p);
    }

    void Kon()
    {
        float d = dusBas - konum.y;
        dusey = 0;
        yerde = true;
        if (havaY > .25f && !TamGovde)
        {
            Taban("kon", .05f);
            an.Play(H("kon"), 0, 0);
            if (uzaklik < 25) Ses.Cal("adim_zirh", konum, .6f, .8f);
            Efekt.Toz(konum, 3, .6f);
        }
        if (d > 3.2f)
        {
            float h = (d - 3.2f) * 15;
            HasarAl(h, null, Bolge.Bacak, konum, Vector3.down, HasarTur.Ezici, 0);
            if (Canli && h > 22) Devril(hiz * .5f);
        }
        havaY = 0;
        dusBas = konum.y;
    }
}
