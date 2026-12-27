using System.Collections.Generic;
using UnityEngine;

/// <summary>Olen askerin fizik iskeleti. Yerlesince dondurulur; performans icin eszamanli sayi sinirlidir.</summary>
public class Ragdoll : MonoBehaviour
{
    static readonly Queue<Ragdoll> etkin = new Queue<Ragdoll>();
    public static int Sinir = 28;

    readonly List<Rigidbody> rb = new List<Rigidbody>(12);
    readonly List<Object> par = new List<Object>(24);
    float t;
    bool bitti;

    public static void Temizle() => etkin.Clear();

    Rigidbody Ekle(Transform k, float m, float r, float L, Rigidbody ust, float bukul, bool kutu = false)
    {
        var b = k.gameObject.AddComponent<Rigidbody>();
        b.mass = m;
        b.linearDamping = .15f;
        b.angularDamping = .9f;
        b.interpolation = RigidbodyInterpolation.Interpolate;
        b.maxDepenetrationVelocity = 3;
        b.solverIterations = 8;
        k.gameObject.layer = 10;
        par.Add(Carpan(k, r, L, kutu));
        if (ust) par.Insert(0, Eklem(k, ust, bukul));
        rb.Add(b);
        return b;
    }

    static Collider Carpan(Transform k, float r, float L, bool kutu)
    {
        if (kutu)
        {
            var b = k.gameObject.AddComponent<BoxCollider>();
            b.center = new Vector3(0, L / 2, 0);
            b.size = new Vector3(r * 2.3f, L, r * 1.5f);
            return b;
        }
        var c = k.gameObject.AddComponent<CapsuleCollider>();
        c.direction = 1;
        c.radius = r;
        c.height = L + r;
        c.center = new Vector3(0, L / 2, 0);
        return c;
    }

    static CharacterJoint Eklem(Transform k, Rigidbody ust, float bukul)
    {
        var j = k.gameObject.AddComponent<CharacterJoint>();
        j.connectedBody = ust;
        j.axis = Vector3.right;
        j.swingAxis = Vector3.forward;
        j.enablePreprocessing = false;
        j.lowTwistLimit = new SoftJointLimit { limit = -bukul };
        j.highTwistLimit = new SoftJointLimit { limit = bukul };
        j.swing1Limit = new SoftJointLimit { limit = bukul };
        j.swing2Limit = new SoftJointLimit { limit = bukul * .6f };
        j.enableProjection = true;
        return j;
    }

    public void Kur(Savasci s, Vector3 hiz, Vector3 p)
    {
        while (etkin.Count >= Sinir)
        {
            var e = etkin.Dequeue();
            if (e) e.Dondur();
        }
        etkin.Enqueue(this);
        hiz = Vector3.ClampMagnitude(hiz, 11);
        var kalca = Ekle(s.kKalca, 14, .13f, .14f, null, 0, true);
        var gogus = Ekle(s.kGogus, 22, .15f, .26f, kalca, 28, true);
        Ekle(s.kBas, 5, .105f, .16f, gogus, 32);
        Kol(s.kUstR, s.kOnR, gogus);
        Kol(s.kUstL, s.kOnL, gogus);
        Bacak(s.kButR, s.kBalR, kalca);
        Bacak(s.kButL, s.kBalL, kalca);
        Rigidbody yakin = gogus;
        float en = 9;
        foreach (var b in rb)
        {
            b.linearVelocity = hiz * .7f;
            float d = (b.position - p).sqrMagnitude;
            if (d >= en) continue;
            en = d;
            yakin = b;
        }
        yakin.AddForceAtPosition(hiz * 9, p, ForceMode.Impulse);
    }

    void Kol(Transform ust, Transform on, Rigidbody gogus)
    {
        var u = Ekle(ust, 3, .05f, .26f, gogus, 62);
        Ekle(on, 2.2f, .042f, .30f, u, 55);
    }

    void Bacak(Transform but, Transform bal, Rigidbody kalca)
    {
        var u = Ekle(but, 9, .075f, .38f, kalca, 48);
        Ekle(bal, 5, .055f, .42f, u, 45);
    }

    void Update()
    {
        if (bitti) return;
        t += Time.deltaTime;
        bool duruldu = t > 2.2f && rb[0].linearVelocity.sqrMagnitude < .02f;
        if (t > 6.5f || duruldu || rb[0].position.y < -40) Dondur();
    }

    void Dondur()
    {
        if (bitti || !this) return;
        bitti = true;
        foreach (var o in par)
        {
            if (o) Destroy(o);
        }
        foreach (var b in rb)
        {
            if (b) Destroy(b);
        }
        enabled = false;
    }
}
