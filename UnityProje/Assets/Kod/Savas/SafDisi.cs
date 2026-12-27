using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Kar Topu Savasi'nda saf disi kalan: karda sirtustu gulerek yatar, kalkar, kenara cekilip kendi takimini alkislar. Kimse olmez.
/// </summary>
public class SafDisi : MonoBehaviour
{
    enum Hal { Yat, Kalk, Yuru, Izle }

    static readonly int pFaz = Animator.StringToHash("Faz"), pVZ = Animator.StringToHash("VZ"), pVX = Animator.StringToHash("VX"), pHizO = Animator.StringToHash("HizO");

    Savasci s;
    Hal hal;
    float t, faz, kutla;
    Vector3 yer;
    NavMeshPath yol;
    readonly Vector3[] kose = new Vector3[12];
    int koseN, ki;

    public void Kur(Savasci s_)
    {
        s = s_;
        for (int i = 1; i < 4; i++) s.an.SetLayerWeight(i, 0);
        s.an.CrossFadeInFixedTime("dus", .06f, 0);
        Mermiler.KarPatla(s.Konum + Vector3.up * .3f, Vector3.up, 1);
        yer = KenarYeri();
    }

    /// <summary>Kendi tarafinin yan cizgisi.</summary>
    Vector3 KenarYeri()
    {
        var o = Savas.I.ordular[s.takim];
        Vector3 sag = Vector3.Cross(Vector3.up, o.usYon);
        float taraf = Vector3.Dot(s.Konum - Savas.I.harita.merkez, sag) > 0 ? 1 : -1;
        Vector3 p = Savas.I.harita.merkez + sag * (taraf * (30 + Random.value * 4)) + o.usYon * Random.Range(2f, 20f);
        return Birlik.Sinirla(p);
    }

    void Koy(Hal h)
    {
        hal = h;
        t = 0;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        switch (hal)
        {
            case Hal.Yat:
                if (t < 2.6f) return;
                Koy(Hal.Kalk);
                s.an.CrossFadeInFixedTime("kalk", .2f, 0);
                break;
            case Hal.Kalk:
                if (t < 1.4f) return;
                Koy(Hal.Yuru);
                YolBul();
                s.an.CrossFadeInFixedTime("Hareket", .2f, 0);
                break;
            case Hal.Yuru: Yuru(dt); break;
            default: Izle(dt); break;
        }
    }

    void YolBul()
    {
        yol = new NavMeshPath();
        ki = 1;
        if (NavMesh.CalculatePath(transform.position, yer, NavMesh.AllAreas, yol)) koseN = yol.GetCornersNonAlloc(kose);
    }

    void Yuru(float dt)
    {
        const float v = 1.6f;
        Vector3 h = ki < koseN ? kose[ki] : yer;
        Vector3 d = Geo.Duz(h - transform.position);
        if (d.sqrMagnitude < .2f)
        {
            if (ki < koseN - 1)
            {
                ki++;
                return;
            }
            Koy(Hal.Izle);
            Surat(0);
            s.an.CrossFadeInFixedTime("D_k1", .2f, 1);
            s.an.SetLayerWeight(1, 1);
            return;
        }
        d.Normalize();
        Vector3 p = transform.position + d * (v * dt);
        if (SavasZemin.Zemin(p + Vector3.up * 1.2f, 3, out var z)) p = z;
        transform.SetPositionAndRotation(p, Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240 * dt));
        Surat(v);
        faz = Mathf.Repeat(faz + v / 1.46f * dt, 1);
        s.an.SetFloat(pFaz, faz);
        if (t > 40) Koy(Hal.Izle);
    }

    void Surat(float v)
    {
        s.an.SetFloat(pVX, 0);
        s.an.SetFloat(pVZ, v);
        s.an.SetFloat(pHizO, v / 4);
    }

    void Izle(float dt)
    {
        faz = Mathf.Repeat(faz + dt * .28f, 1);
        s.an.SetFloat(pFaz, faz);
        Vector3 d = Geo.Duz(Savas.I.harita.merkez - transform.position);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 120 * dt);
        kutla -= dt;
        if (kutla > 0) return;
        kutla = Random.Range(3f, 8f);
        s.an.CrossFadeInFixedTime("sevinc", .15f, 1);
    }
}
