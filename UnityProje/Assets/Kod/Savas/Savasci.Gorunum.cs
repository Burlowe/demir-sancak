using UnityEngine;

/// <summary>
/// Askerin gorunumu: animasyon surme, nisan bukulmesi, bakis, yaslanma, el ve ayak IK, bekleme cesitleri,
/// ayrinti kademesi. Oyun kurallarina karismaz; kemikleri yalniz GecAdim icinde (animatorden sonra) oynatir.
/// </summary>
public partial class Savasci
{
    const float YakinAyrinti = 30;      // IK, bakis ve nefes bu mesafeye kadar
    const float AyakUzak = 20;
    float egN, doN, yatN, kalcaIn;
    float bakYaw, bakEgim, bakT;
    float yasOn, yasYan, donHiz, oncSapma, nefesFaz, nefesG = 1, ayakG;
    Vector3 oncHiz;

    // ---------------------------------------------------------------- LateUpdate
    public void GecAdim(float dt)
    {
        if (!Canli) return;
        if (Atli) EyereOtur(dt);
        bool serbest = !TamGovde, yakin = uzaklik < YakinAyrinti;
        if (yakin && serbest) Yaslan(dt);
        if (serbest && ustA > .3f) NisanBuk(dt);
        if (eylem == Eylem.Vur && (saldiriYon == Yon.Dur || saldiriYon == Yon.Ust)) HedefeCevir();
        if (yakin)
        {
            if (serbest) { Nefes(dt); Bak(dt); }
            if (Sil.IkiEl && Sil.tip != SilahTip.Yay && serbest && ustA > .8f && silahObj && eylem != Eylem.ArbKur) SolElTut();
            if (Atli && !KalkanElde && !Sil.IkiEl && serbest) DizginTut();
            if (!Atli && uzaklik < AyakUzak) AyakIK(serbest, dt);
        }
        if (eylem == Eylem.Vur && et >= vurA0 && et <= vurA1 + .02f) SilahIzi();
        else if (eylem == Eylem.KargiHucum && et > .2f) SilahIzi();
        else izVar = false;
    }

    bool Nisanda => eylem == Eylem.YayGer || eylem == Eylem.YayBirak || eylem == Eylem.ArbNisan || eylem == Eylem.ArbAt || eylem == Eylem.FirlatHazir || eylem == Eylem.FirlatVur;

    /// <summary>Omurgayi nisan egimine, atta donus yonune ve yana sarkmaya gore buker.</summary>
    void NisanBuk(float dt)
    {
        float eg = Mathf.Clamp(g.egim, -55, 60), yat = 0, don = 0;
        bool nis = Nisanda;
        float hed;
        if (nis) hed = eg;
        else if (Saldiriyor) hed = eg * .62f + (saldiriYon == Yon.Dur ? eg * .25f : 0);
        else if (eylem == Eylem.Savun) hed = eg * .3f;
        else if (eylem == Eylem.KargiHucum) hed = eg * .8f + 3;
        else hed = eg * .15f;
        if (Atli)
        {
            don = Mathf.Clamp(Mathf.DeltaAngle(sapma, g.sapma), -115, 115);
            if (!(nis || Saldiriyor || eylem == Eylem.Savun)) don *= .35f;
            if (Saldiriyor && Sil.tip == SilahTip.TekEl)
            {
                float asagi = Mathf.Clamp01((eg - 4) / 14);
                hed += 16 * asagi;
                yat = (don > 12 ? 1 : don < -12 ? -1 : saldiriYon == Yon.Sol ? -1 : 1) * Mathf.Lerp(10, 28, asagi);
            }
        }
        egN = Mathf.Lerp(egN, hed, dt * 14);
        doN = Mathf.Lerp(doN, don, dt * 12);
        yatN = Mathf.Lerp(yatN, yat, dt * 9);
        if (Mathf.Abs(egN) + Mathf.Abs(doN) + Mathf.Abs(yatN) <= .4f) return;
        var r = Quaternion.AngleAxis(doN * .5f, Vector3.up) * Quaternion.AngleAxis(egN * .5f, Quaternion.AngleAxis(doN, Vector3.up) * tr.right) * Quaternion.AngleAxis(-yatN * .5f, tr.forward);
        kOmurga.rotation = r * kOmurga.rotation;
        kGogus.rotation = r * kGogus.rotation;
        if (nis || Atli) kBas.rotation = Quaternion.AngleAxis(-egN * .15f, tr.right) * kBas.rotation;
    }
    /// <summary>Saplama ve tepeden vurusta silah ucunu bakilan yone ceker.</summary>
    void HedefeCevir()
    {
        var nd = Quaternion.Euler(0, g.sapma, 0) * Vector3.forward;
        if (Atli) nd = Quaternion.Euler(0, sapma + Mathf.Clamp(Mathf.DeltaAngle(sapma, g.sapma), -110, 110), 0) * Vector3.forward;
        var uc = Geo.Duz(kEsyaR.TransformPoint(0, Sil.uzun, 0) - kGogus.position);
        if (uc.sqrMagnitude <= .3f) return;
        float hat = Mathf.Clamp(Vector3.SignedAngle(uc, nd, Vector3.up), -32, 32) * Mathf.Clamp01(et / Mathf.Max(.02f, vurA0 * 1.5f)) * Mathf.Clamp01((vurSure - et) / .2f);
        kOmurga.rotation = Quaternion.AngleAxis(hat * .85f, Vector3.up) * kOmurga.rotation;
    }

    // ---------------------------------------------------------------- canlilik: yaslanma, nefes, bakis
    /// <summary>Hizlanirken one, dururken arkaya, donerken ice yaslanir (govde ayaklar etrafinda doner).</summary>
    void Yaslan(float dt)
    {
        if (dt <= 0) return;
        float k = 1 - Mathf.Exp(-7 * dt), on = 0, yan = 0;
        if (!Atli && yerde)
        {
            var iv = tr.InverseTransformDirection((hiz - oncHiz) / dt);
            float v = hiz.magnitude;
            on = Mathf.Clamp(iv.z * .85f, -8, 9);
            yan = Mathf.Clamp(-donHiz * v * .012f, -10, 10) + Mathf.Clamp(-iv.x * .5f, -5, 5);
        }
        oncHiz = hiz;
        yasOn = Mathf.Lerp(yasOn, on, k);
        yasYan = Mathf.Lerp(yasYan, yan, k);
        if (Mathf.Abs(yasOn) + Mathf.Abs(yasYan) < .25f) return;
        var q = Quaternion.AngleAxis(yasOn, tr.right) * Quaternion.AngleAxis(yasYan, tr.forward);
        var p = tr.position;
        kKalca.SetPositionAndRotation(p + q * (kKalca.position - p), q * kKalca.rotation);
    }
    void Nefes(float dt)
    {
        float yor = 1 - Mathf.Clamp01(dayan / 70);
        nefesFaz += dt * Mathf.Lerp(1.5f, 4.6f, yor);
        // vurus sirasinda nefes durur: rastgele faz silahin ucunu kaydirip vurusu iskalatmasin
        nefesG = Mathf.MoveTowards(nefesG, Saldiriyor ? 0 : 1, dt * 6);
        float s = Mathf.Sin(nefesFaz + tohum), g_ = Mathf.Lerp(.7f, 2.4f, yor) * nefesG;
        kGogus.rotation = Quaternion.AngleAxis(-s * g_, tr.right) * kGogus.rotation;
        kBas.rotation = Quaternion.AngleAxis(s * g_ * .8f, tr.right) * kBas.rotation;
    }
    static Vector3 basOn;
    /// <summary>Bas kemiginin yerel "ileri" yonu (dinlenme pozundan).</summary>
    static Vector3 BasOn
    {
        get
        {
            if (basOn != Vector3.zero) return basOn;
            var kok = Varliklar.I.insanIskelet.transform;
            foreach (var t in kok.GetComponentsInChildren<Transform>(true))
                if (t.name == "head") basOn = Quaternion.Inverse(t.rotation) * kok.forward;
            return basOn;
        }
    }
    /// <summary>Bas hedefe (yapay zeka) ya da kamera yonune (oyuncu) doner.</summary>
    void Bak(float dt)
    {
        float yaw = 0, eg = 0;
        if (oyuncu)
        {
            yaw = Mathf.DeltaAngle(sapma, g.sapma);
            eg = g.egim * .5f;
        }
        else if (yz != null && yz.hedef != null && yz.hedef.Canli)
        {
            var d = yz.hedef.kBas.position - kBas.position;
            if (d.sqrMagnitude < 400)
            {
                yaw = Mathf.DeltaAngle(sapma, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                eg = -Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg;
            }
        }
        if (Mathf.Abs(yaw) > 115) yaw = 0;
        float k = 1 - Mathf.Exp(-6 * dt);
        bakYaw = Mathf.Lerp(bakYaw, Mathf.Clamp(yaw, -62, 62), k);
        bakEgim = Mathf.Lerp(bakEgim, Mathf.Clamp(eg, -28, 30), k);
        // durus govdeyi zaten cevirir: basin su anki yonune gore kalan farki uygula
        var on = Geo.Duz(kBas.rotation * BasOn);
        float simdi = on.sqrMagnitude > .01f ? Mathf.DeltaAngle(sapma, Mathf.Atan2(on.x, on.z) * Mathf.Rad2Deg) : 0;
        if (Mathf.Abs(simdi) > 90) simdi = 0;
        float ver = Mathf.Clamp(bakYaw - simdi, -55, 55) * (bekleKlip ? .15f : .8f);
        var r = Quaternion.AngleAxis(ver * .4f, Vector3.up);
        kBoyun.rotation = r * kBoyun.rotation;
        kBas.rotation = Quaternion.AngleAxis(ver * .6f, Vector3.up) * Quaternion.AngleAxis(bakEgim * .6f, tr.right) * kBas.rotation;
    }

    // ---------------------------------------------------------------- el IK
    void SolElTut()
    {
        Vector3 h;
        if (Sil.tip == SilahTip.Arbalet) h = kEsyaR.TransformPoint(0, -.02f, -.30f);
        else if (Sil.tip == SilahTip.Mizrak)
        {
            var d = kEsyaR.up;
            float u = Mathf.Clamp(Vector3.Dot(kEsyaL.position - kEsyaR.position, d), .25f, .85f);
            h = kEsyaR.position + d * u;
        }
        else h = kEsyaR.TransformPoint(0, Sil.solEl, 0);
        if ((h - kEsyaL.position).sqrMagnitude > .16f) return;
        IK(kUstL, kOnL, kElL, h + (kElL.position - kEsyaL.position), -tr.right * .5f - Vector3.up, 1);
    }
    void DizginTut() => IK(kUstL, kOnL, kElL, binek.DizginNokta + (kElL.position - kEsyaL.position), -tr.right - Vector3.up, .9f);

    /// <summary>Iki kemikli IK: a kok, b eklem, c uc; h hedef, w agirlik.</summary>
    public static void IK(Transform a, Transform b, Transform c, Vector3 h, Vector3 kutup, float w)
    {
        Vector3 A = a.position, B = b.position, C = c.position;
        h = Vector3.Lerp(C, h, w);
        float l1 = (B - A).magnitude, l2 = (C - B).magnitude;
        var d = h - A;
        float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .998f);
        var u = d.normalized;
        float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L), y = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        var p = Vector3.ProjectOnPlane(B - A, u);
        if (p.sqrMagnitude < 1e-5f) p = Vector3.ProjectOnPlane(kutup, u);
        p.Normalize();
        var nB = A + u * x + p * y;
        var cr = c.rotation;
        a.rotation = Quaternion.FromToRotation(B - A, nB - A) * a.rotation;
        b.rotation = Quaternion.FromToRotation(c.position - b.position, A + u * L - b.position) * b.rotation;
        c.rotation = cr;
    }

    // ---------------------------------------------------------------- ayak IK
    /// <summary>Dururken ve yavas yururken ayaklari zemine oturtur, kalcayi alcak ayaga indirir, tabani egime yatirir.</summary>
    void AyakIK(bool serbest, float dt)
    {
        float v2 = hiz.sqrMagnitude;
        bool ac = serbest && yerde && v2 < 6.5f;
        ayakG = Mathf.MoveTowards(ayakG, ac ? (v2 < .3f ? 1 : .8f) : 0, dt * 6);
        if (ayakG < .02f) { kalcaIn = 0; return; }
        if (!Physics.Raycast(kAyR.position + Vector3.up * .7f, Vector3.down, out var r, 1.3f, Savas.DuvarMaske, QueryTriggerInteraction.Ignore)) return;
        if (!Physics.Raycast(kAyL.position + Vector3.up * .7f, Vector3.down, out var l, 1.3f, Savas.DuvarMaske, QueryTriggerInteraction.Ignore)) return;
        float y0 = tr.position.y;
        float dr = Mathf.Clamp(r.point.y - y0, -.35f, .35f) * ayakG, dl = Mathf.Clamp(l.point.y - y0, -.35f, .35f) * ayakG;
        kalcaIn = Mathf.Lerp(kalcaIn, Mathf.Min(Mathf.Min(dr, dl), 0), 1 - Mathf.Exp(-10 * dt));
        Vector3 ar = kAyR.position, al = kAyL.position;
        Quaternion qr = kAyR.rotation, ql = kAyL.rotation;
        kKalca.position += Vector3.up * kalcaIn;
        IK(kButR, kBalR, kAyR, ar + Vector3.up * dr, tr.forward, 1);
        IK(kButL, kBalL, kAyL, al + Vector3.up * dl, tr.forward, 1);
        kAyR.rotation = Yatir(r.normal, Basma(ar.y - y0)) * qr;
        kAyL.rotation = Yatir(l.normal, Basma(al.y - y0)) * ql;
    }
    // bilek yerden .09 m yukarida: tam basista 1, havada 0
    float Basma(float bilekY) => Mathf.Clamp01(1 - (bilekY - .10f) / .08f) * ayakG;
    static Quaternion Yatir(Vector3 n, float w) => Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, n), w);

    // ---------------------------------------------------------------- goruntu kademesi
    KarakterGorunum gor;
    GameObject bagliSilah, bagliKalkan;
    bool bagliAcik, kirikKalkan;
#pragma warning disable 0414
    bool silahGolge;    // Savasci.SilahTak yazar; artik kullanilmiyor
#pragma warning restore 0414
    KarakterGorunum Gor => gor ? gor : gor = smr.GetComponentInParent<KarakterGorunum>();

    /// <summary>Savas.Gorunum sirayla cagirir: kademe, golge, esya birlestirme, savas kiri ve kalkan hasari.</summary>
    public void Gorunum(float uz, bool gorunur, float lk)
    {
        uzaklik = uz;
        EsyaBak(true);
        lodSimdi = Gor.Sec(uz, lk, Canli);
        gor.Durum(Mathf.Clamp01(1.05f - can / canMax) * .75f, Canli ? Mathf.Clamp01((Atli ? binek.hizi : hiz.magnitude) / 11) : 0);
        float hasar = kalkan != null ? 1 - Mathf.Clamp01(kalkanCan / kalkanMax) : 0;
        gor.SilahBoya(oldurme > 0 ? Mathf.Min(.9f, .35f + oldurme * .12f) : 0, hasar);
        if (hasar > .62f && !kirikKalkan && kalkanObj) KalkanParcala();
        if (Canli || olumTarz) return;
        if (ragdoll) OlumTarzi();
        else if (!an.enabled) an.enabled = true;        // seyrek guncellenirken dustuyse dusme klibi oynasin
        olumTarz = true;
    }
    bool olumTarz;
    /// <summary>Ragdoll baslarken govdeye farkli bir yikilma bicimi verir: diz ustu cokme, geri savrulma, donerek dusme, one kapanma, yana yigilma.</summary>
    void OlumTarzi()
    {
        var kalca = kKalca.GetComponent<Rigidbody>();
        var gogus = kGogus.GetComponent<Rigidbody>();
        var bas = kBas.GetComponent<Rigidbody>();
        if (!kalca || !gogus || !bas) return;
        Vector3 on = tr.forward, sag = tr.right, yuk_ = Vector3.up;
        float hizla = gogus.linearVelocity.magnitude;
        int t = hizla > 5 ? (Random.value < .5f ? 1 : 2) : Random.Range(0, 5);
        float yan = Random.value < .5f ? -1 : 1;
        switch (t)
        {
            case 0:
                kalca.linearVelocity += -yuk_ * 1.6f - on * .2f;
                gogus.linearVelocity += on * .7f;
                break;
            case 1:
                gogus.linearVelocity += -on * 1.7f + yuk_ * .5f;
                bas.linearVelocity += -on * 1.1f;
                kalca.linearVelocity += on * .5f;
                break;
            case 2:
                gogus.angularVelocity += yuk_ * 5.5f * yan;
                kalca.angularVelocity += yuk_ * 3.5f * yan;
                gogus.linearVelocity += sag * .8f * yan;
                break;
            case 3:
                gogus.linearVelocity += on * 1.9f - yuk_ * .4f;
                kalca.linearVelocity += -on * .4f;
                break;
            default:
                gogus.linearVelocity += sag * 1.6f * yan;
                kalca.linearVelocity += -yuk_ * .8f - sag * .3f * yan;
                break;
        }
    }
    void KalkanParcala()
    {
        kirikKalkan = true;
        var m = Varliklar.I.Silah(kalkan.mesh + "_kirik");
        if (m) kalkanObj.GetComponent<MeshFilter>().sharedMesh = m;
    }
    /// <summary>Eldeki silah/kalkan nesnesi degistiyse gorunume bildirir (nesneleri Savasci.SilahTak kurar).</summary>
    void EsyaBak(bool acikMi)
    {
        bool ac = !acikMi ? bagliAcik : silahObj && silahObj.activeSelf;
        if (ReferenceEquals(silahObj, bagliSilah) && ReferenceEquals(kalkanObj, bagliKalkan) && ac == bagliAcik) return;
        if (!ReferenceEquals(kalkanObj, bagliKalkan)) kirikKalkan = false;
        bagliSilah = silahObj;
        bagliKalkan = kalkanObj;
        bagliAcik = ac;
        bool sirtta = kalkanObj && kalkanObj.transform.parent == kGogus;
        Gor.Esya(silahObj, silahObj ? Sil.mesh : null, kalkanObj, kalkanObj ? kalkan.mesh : null, sirtta);
    }

    // ---------------------------------------------------------------- animator surme
    static readonly int pSiddet = Animator.StringToHash("Siddet");
    static readonly int hBos = Animator.StringToHash("Bos"), hKon = Animator.StringToHash("kon"), hSevinc = Animator.StringToHash("sevinc");
    static readonly string[] sevincler = { "sevinc", "sevinc2", "sevinc3", "hazir_nara" };
    static readonly string[] beklemeler = { "bekle_omuz", "bekle_bak", "bekle_migfer" };
    float oncTepki, bekleT = 4, bekleSon;
    bool bekleKlip;

    /// <summary>En uzak kademede bosta duran ya da yuruyen askerin animatoru iki karede bir calisir (klipler faz surumlu oldugundan hiz bozulmaz).</summary>
    void Seyrelt()
    {
        bool seyrek = lodSimdi >= 3 && eylem == Eylem.Yok && tepkiA <= 0 && !bekleKlip && yerde && SeyrekAcik;
        bool ac = !seyrek || ((Time.frameCount + tohum) & 1) == 0;
        if (an.enabled != ac) an.enabled = ac;
    }
    static int seyrekAcik = -1;
    static bool SeyrekAcik
    {
        get
        {
            if (seyrekAcik < 0) seyrekAcik = OtoTest.Acik && OtoTest.P("animtam", out _) ? 0 : 1;
            return seyrekAcik == 1;
        }
    }

    void AnimAdim(float dt)
    {
        EsyaBak(false);
        Seyrelt();
        bool tam = TamGovde;
        donHiz = Mathf.Lerp(donHiz, dt > 0 ? Mathf.DeltaAngle(oncSapma, sapma) / dt : 0, 1 - Mathf.Exp(-12 * dt));
        oncSapma = sapma;
        ustA = Mathf.MoveTowards(ustA, tam ? 0 : 1, dt * 7);
        an.SetLayerWeight(1, ustA);
        var y = tr.InverseTransformDirection(hiz);
        float v = Mathf.Sqrt(y.x * y.x + y.z * y.z);
        bool dur = !Atli && yerde && v < .6f && !tam, yerindeDon = dur && Mathf.Abs(donHiz) > 38;
        altA = Mathf.MoveTowards(altA, dur && !yerindeDon ? 1 : 0, dt * 6);
        an.SetLayerWeight(2, altA);
        TepkiAdim(dt);
        if (eylem == Eylem.YayGer) an.SetFloat(pGer, ger);
        SevincSec(dt);
        if (Atli) { AtliAnim(); return; }
        Bekleme(dt, dur && !yerindeDon);
        if (yerindeDon) y.x = Mathf.Sign(donHiz) * .55f;        // yerinde donerken adim atar
        an.SetFloat(pVX, y.x, .08f, dt);
        an.SetFloat(pVZ, y.z, .08f, dt);
        an.SetFloat(pHizO, Mathf.Clamp01(v / 4), .15f, dt);
        float ho = yerindeDon ? Mathf.Clamp(Mathf.Abs(donHiz) / 110, .8f, 1.7f) : v < .1f ? .3f : Mathf.Max(v, 1.45f) / AdimBoyu(y, v);
        faz = Mathf.Repeat(faz + ho * dt, 1);
        an.SetFloat(pFaz, faz);
        AdimSesi(v, ho, dt);
        if (tam) return;
        if (!yerde && havaY > .35f) Taban("havada", .15f);
        else if (yerde && tabanDurum != hKon || et > .3f && yerde) Taban("Hareket", .16f);
    }
    void AtliAnim()
    {
        an.SetFloat(pFaz, binek.faz);
        an.SetFloat(pHizO, Mathf.Clamp01(binek.hizi / 10));
        Taban(binek.yuruyus == 3 ? "bin_dortnal" : binek.yuruyus == 2 ? "bin_tiris" : binek.yuruyus == 1 ? "bin_yuru" : "bin_dur", .25f);
    }
    /// <summary>Cevrim basina yol: kliplerin adim boyuna esit tutulur, ayak kaymaz.</summary>
    static float AdimBoyu(Vector3 y, float v)
    {
        if (v < .1f) return 1.46f;
        float az = Mathf.Abs(y.z) / (Mathf.Abs(y.x) + Mathf.Abs(y.z));
        float Lz = y.z < 0 ? Mathf.Lerp(1.10f, 1.9f, (v - 1.4f) / 1.6f) : v < 4 ? Mathf.Lerp(1.46f, 2.75f, (v - 1.5f) / 2.5f) : Mathf.Lerp(2.75f, 3.9f, (v - 4) / 2.4f);
        float Lx = Mathf.Lerp(1.05f, 2f, (v - 1.4f) / 1.6f);
        return Mathf.Lerp(Lx, Lz, az);
    }
    void AdimSesi(float v, float ho, float dt)
    {
        if (v <= 1 || !yerde || uzaklik >= 22) return;
        sesAdim += ho * dt * 2;
        if (sesAdim <= 1) return;
        sesAdim -= 1;
        Ses.Cal(yuk > 16 ? "adim_zirh" : "adim", Konum, v > 3 ? .34f : .18f, Random.Range(.9f, 1.1f));
        if (v > 4.5f && uzaklik < 14) Efekt.Toz(Konum, 1, .35f);
    }
    /// <summary>Darbe tepkisi: siddet, hafif ve agir klip arasinda harmanlanir.</summary>
    void TepkiAdim(float dt)
    {
        if (tepkiA > oncTepki + .01f) an.SetFloat(pSiddet, Mathf.InverseLerp(.45f, 1.05f, tepkiA));
        if (tepkiA > 0)
        {
            tepkiA -= dt * 1.9f;
            an.SetLayerWeight(3, Mathf.Clamp01(tepkiA * 1.4f));
        }
        oncTepki = tepkiA;
    }
    void SevincSec(float dt)
    {
        if (eylem != Eylem.Gosteri || ustDurum != hSevinc || et > dt * 2) return;
        int i = (Mathf.Abs(tohum) + (int)(Time.time * .3f)) % sevincler.Length;
        if (i > 0) Ust(sevincler[i], .15f, .2f * (Mathf.Abs(tohum) % 3));
    }
    /// <summary>Bosta bekleyen yakin askerler ara sira kipirdanir; savas oncesinde kalkan doverler.</summary>
    void Bekleme(float dt, bool dur)
    {
        bool uygun = dur && eylem == Eylem.Yok && !oyuncu && uzaklik < 45 && Sil.tip != SilahTip.Sancak && !Sil.IkiEl && bekleSilah <= 0;
        if (bekleKlip)
        {
            bekleSon -= dt;
            if (uygun && bekleSon > 0) return;
            bekleKlip = false;
            if (eylem == Eylem.Yok) UstDurus(.25f);
            return;
        }
        if (!uygun) return;
        bekleT -= dt;
        if (bekleT > 0) return;
        bekleT = Random.Range(5f, 14f);
        if (yz != null && yz.hedef != null && (yz.hedef.Konum - Konum).sqrMagnitude < 90) return;
        bool once = Savas.I && Savas.I.asama == Savas.Asama.Kurulum;
        string ad_ = once && KalkanElde && Random.value < .6f ? "hazir_kalkan" : once && Random.value < .35f ? "hazir_nara" : beklemeler[Random.Range(0, beklemeler.Length)];
        bekleSon = ad_ == "hazir_kalkan" ? 2.1f : ad_ == "bekle_bak" ? 3.1f : ad_ == "bekle_omuz" ? 2.3f : 1.9f;
        bekleKlip = true;
        Ust(ad_, .2f);
    }
}
