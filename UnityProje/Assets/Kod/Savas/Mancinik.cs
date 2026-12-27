using UnityEngine;

/// <summary>Karsi agirlikli mancinik.</summary>
public class Mancinik : MonoBehaviour
{
    Transform kol, gulle;
    float t, aci = 1, otoT;
    int takim;
    Vector3 hedef;
    bool atiyor, birakti;

    public bool hazir => t <= 0;

    public static Mancinik Yarat(Transform p, int takim)
    {
        var g = new GameObject("Mancinik");
        g.transform.SetPositionAndRotation(p.position, p.rotation);
        g.layer = 9;
        var m = g.AddComponent<Mancinik>();
        m.takim = takim;
        Parca("mancinik_govde", g.transform, Vector3.zero);
        m.kol = Parca("mancinik_kol", g.transform, new Vector3(0, 4.4f, 0));
        m.gulle = Parca("gulle", m.kol, new Vector3(0, -2.0f, 5.15f));
        m.kol.localRotation = Quaternion.Euler(0, 180, 0);
        var b = g.AddComponent<BoxCollider>();
        b.center = new Vector3(0, 1.4f, 0);
        b.size = new Vector3(3, 2.8f, 5.4f);
        Physics.SyncTransforms();
        SavasZemin.YapiEkle(b);
        m.t = Random.Range(3f, 8f);
        m.otoT = Random.Range(9f, 16f);
        return m;
    }

    static Transform Parca(string ad, Transform e, Vector3 y)
    {
        var o = new GameObject(ad);
        o.transform.SetParent(e, false);
        o.transform.localPosition = y;
        o.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya(ad);
        o.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
        return o.transform;
    }

    public void At(Vector3 h, float sac)
    {
        if (!hazir || atiyor) return;
        hedef = h + new Vector3(Random.Range(-sac, sac), 0, Random.Range(-sac, sac));
        atiyor = true;
        birakti = false;
        aci = 0;
        Ses.Cal("mancinik", transform.position + Vector3.up * 3, 1);
    }

    public void Adim(float dt)
    {
        if (atiyor)
        {
            Savur(dt);
            return;
        }
        t -= dt;
        kol.localRotation = Quaternion.Slerp(kol.localRotation, Quaternion.Euler(34, 180, 0), dt * .8f);
        if (t < 1.5f && !gulle.gameObject.activeSelf) gulle.gameObject.SetActive(true);
        if (Savas.I.asama != Savas.Asama.Savas) return;
        otoT -= dt;
        if (otoT >= 0 || !hazir) return;
        otoT = Random.Range(17f, 26f);
        At(Savas.I.kusatma.GulleHedef(), 3);
    }

    void Savur(float dt)
    {
        aci += dt / .75f;
        kol.localRotation = Quaternion.Euler(-Mathf.Lerp(-34, 62, Mathf.Clamp01(aci * aci)), 180, 0);
        if (!birakti && aci > .86f)
        {
            birakti = true;
            gulle.gameObject.SetActive(false);
            Firlat(gulle.position);
        }
        if (aci <= 1.3f) return;
        atiyor = false;
        t = 9;
    }

    /// <summary>44 derecelik yayla hedefe ulasacak hizi cozer.</summary>
    void Firlat(Vector3 p)
    {
        const float a = 44 * Mathf.Deg2Rad;
        Vector3 d = Geo.Duz(hedef - p);
        float x = d.magnitude;
        float y = hedef.y - p.y;
        float v2 = 9.81f * x * x / (2 * Mathf.Pow(Mathf.Cos(a), 2) * Mathf.Max(.5f, x * Mathf.Tan(a) - y));
        Mermiler.Gulle(takim, p, (d.normalized * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * Mathf.Sqrt(v2));
    }
}
