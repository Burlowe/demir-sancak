using UnityEngine;

/// <summary>Kirilabilir kale kapisi: hasar aldikca sarsilir, kiymik ve toz atar; kirilinca kanatlar devrilir ve yuruyus alani acilir.</summary>
public class Kapi : MonoBehaviour
{
    public float can = 6000, canMax = 6000;
    public Transform[] kanat;
    public bool Kirik => can <= 0;

    float sars;
    Vector3[] ilk;

    void Start()
    {
        ilk = new Vector3[kanat.Length];
        for (int i = 0; i < ilk.Length; i++) ilk[i] = kanat[i].localPosition;
    }

    /// <summary>d: hasar (50 ustu koc/mancinik vurusu), p: vurus noktasi.</summary>
    public void Vur(float d, Vector3 p)
    {
        if (Kirik) return;
        can -= d;
        sars = Mathf.Min(1, sars + d / 90);
        bool agir = d > 50;
        Efekt.Tahta(p, agir ? 16 : 4);
        if (agir)
        {
            Ses.Cal("kocbasi", p, 1);
            Efekt.Toz(p, 5, 1);
            if (Vector3.Distance(KameraTakip.I.transform.position, p) < 25) KameraTakip.Sars(.35f);
        }
        else Ses.Cal("kalkan", p, .7f, .8f);
        if (Kirik) Kir();
    }

    void Update()
    {
        if (Kirik || sars <= 0) return;
        sars -= Time.deltaTime * 3;
        var y = Vector3.forward * (Mathf.Max(0, sars) * .12f * Mathf.Sin(Time.time * 50));
        for (int i = 0; i < kanat.Length; i++) kanat[i].localPosition = ilk[i] + y;
    }

    void Kir()
    {
        if (!Savas.I) return;
        Ses.Cal("kapi_kir", transform.position, 1);
        Efekt.Patlama(transform.position + Vector3.up * 2);
        foreach (var k in kanat) Devir(k);
        Savas.I.harita.NavAc(true);
        Savas.I.Bildir("Kapı kırıldı!", Savas.I.ayar.oyuncuSaldiran ? 0 : 1);
    }

    void Devir(Transform k)
    {
        foreach (var c in k.GetComponents<Collider>()) Destroy(c);
        k.gameObject.layer = 11;
        var b = k.gameObject.AddComponent<BoxCollider>();
        var m = k.GetComponent<MeshFilter>().sharedMesh.bounds;
        b.center = m.center;
        b.size = m.size;
        var r = k.gameObject.AddComponent<Rigidbody>();
        r.mass = 160;
        r.linearVelocity = transform.forward * 3.5f + Vector3.up;
        r.angularVelocity = transform.right * 1.6f;
        Destroy(k.gameObject, 14);
    }
}
