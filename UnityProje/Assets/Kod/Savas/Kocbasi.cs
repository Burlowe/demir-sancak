using System.Collections.Generic;
using UnityEngine;

/// <summary>Askerlerin ittigi, kapiyi doven kocbasi.</summary>
public class Kocbasi : MonoBehaviour
{
    public readonly List<Savasci> murettebat = new List<Savasci>(8);
    public bool Vardi => y >= 1;

    HaritaBilgi h;
    Kusatma k;
    Transform tok;
    float y, sal, sesT;
    bool vurdu;

    public static Kocbasi Yarat(HaritaBilgi h, Kusatma k)
    {
        var g = new GameObject("Kocbasi");
        var c = g.AddComponent<Kocbasi>();
        c.h = h;
        c.k = k;
        Parca("kocbasi_govde", g.transform, Vector3.zero);
        c.tok = Parca("kocbasi_tokmak", g.transform, new Vector3(0, 1.15f, 0));
        g.transform.position = h.kocBas.position;
        g.transform.rotation = Quaternion.LookRotation(Geo.Duz(h.kocSon.position - h.kocBas.position));
        g.layer = 9;
        var b = g.AddComponent<BoxCollider>();
        b.center = new Vector3(0, 1.6f, 0);
        b.size = new Vector3(2.0f, 3f, 5.6f);
        return c;
    }

    static Transform Parca(string ad, Transform e, Vector3 yer)
    {
        var o = new GameObject(ad);
        o.transform.SetParent(e, false);
        o.transform.localPosition = yer;
        o.transform.localRotation = Quaternion.Euler(0, 180, 0);
        o.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya(ad);
        o.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
        return o.transform;
    }

    Vector3 Yer(int i) => transform.TransformPoint(i % 2 == 0 ? -1.75f : 1.75f, 0, 1.9f - i / 2 * 1.3f);

    public void Adim(float dt)
    {
        if (h.kapi.Kirik)
        {
            tok.localPosition = Vector3.Lerp(tok.localPosition, new Vector3(0, 1.15f, 0), dt * 3);
            return;
        }
        int n = MurettebatAdim();
        float v = n < 2 ? 0 : Mathf.Lerp(.7f, 1.75f, (n - 2) / 6f);
        if (y < 1) Yuru(v, dt);
        transform.position = YolNokta();
        for (int i = 0; i < murettebat.Count; i++)
        {
            var s = murettebat[i];
            if (s && s.Canli && s.eylem == Eylem.It) s.ItYuru(Yer(i), transform.eulerAngles.y, y < 1 ? v : 0, dt);
        }
        if (y >= 1 && n > 0) Dov(n, dt);
    }

    int MurettebatAdim()
    {
        int n = 0;
        for (int i = 0; i < murettebat.Count; i++)
        {
            var s = murettebat[i];
            if (!s || !s.Canli || s.yz == null) continue;
            if (s.eylem == Eylem.It)
            {
                n++;
                continue;
            }
            Vector3 p = Yer(i);
            s.yz.gorev = Gorev.Koc;
            s.yz.gorevNokta = p;
            if (Geo.DuzKare(s.Konum, p) < 2.2f && !s.Mesgul) s.ItBasla();
        }
        return n;
    }

    void Yuru(float v, float dt)
    {
        float yol = Geo.DuzMesafe(h.kocSon.position, h.kocBas.position);
        y = Mathf.Min(1, y + v * dt / yol);
        if (v > 0)
        {
            sesT -= dt;
            if (sesT < 0)
            {
                sesT = 1.6f;
                Ses.Cal("tekerlek", transform.position, .8f, Random.Range(.9f, 1.1f));
            }
        }
        if (y >= 1) Savas.I.Bildir(k.saldiran == 0 ? "Koçbaşı kapıya dayandı!" : "Koçbaşı kapımıza dayandı!", k.saldiran == 0 ? 0 : 1);
    }

    Vector3 YolNokta()
    {
        Vector3 yer = Vector3.Lerp(h.kocBas.position, h.kocSon.position, y);
        if (Physics.Raycast(yer + Vector3.up * 6, Vector3.down, out var rh, 14, 1 << 8)) yer.y = rh.point.y;
        return yer;
    }

    void Dov(int n, float dt)
    {
        sal += dt * Mathf.Lerp(.55f, 1, n / 8f);
        float f = sal / 2.3f % 1;
        float o;
        if (f < .62f) o = -Mathf.Sin(f / .62f * 1.5708f) * 1.1f;
        else if (f < .74f) o = Mathf.Lerp(-1.1f, .75f, (f - .62f) / .12f);
        else o = Mathf.Lerp(.75f, 0, (f - .74f) / .26f);
        tok.localPosition = new Vector3(0, 1.15f + o * o * .10f, o);
        if (f > .74f && !vurdu)
        {
            vurdu = true;
            h.kapi.Vur(105 + n * 6, h.kapi.transform.position + Vector3.up * 1.4f);
        }
        if (f < .5f) vurdu = false;
    }
}
