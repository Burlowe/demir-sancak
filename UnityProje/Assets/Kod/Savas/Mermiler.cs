using System.Collections.Generic;
using UnityEngine;

/// <summary>Ok, arbalet oku, cirit, kar topu ve gulle ucusu: yercekimi, kalkan ve govde isabeti, yuzeye saplanma.</summary>
public static class Mermiler
{
    class Mermi
    {
        public Vector3 p, v;
        public Savasci s;
        public SilahT t;
        public float d, omur;
        public Transform g;
        public TrailRenderer iz;
        public MeshRenderer mr;
        public bool gulle, kar;
        public int takim;
        public float boy;
    }

    /// <summary>Bir adimda carpilan ilk sey.</summary>
    struct Carpan
    {
        public float oran;
        public Savasci kisi;
        public Binek at;
        public bool kalkan, dunya;
        public YilbasiNesne sus;
        public Bolge bolge;
        public Vector3 nokta;
        public RaycastHit isin;
    }

    const float G = 9.81f;
    const int SapliAzami = 260;
    const int CarpMaske = 1 << 8 | 1 << 9 | 1 << 11;

    static readonly List<Mermi> l = new List<Mermi>(128);
    static readonly Stack<Mermi> bos = new Stack<Mermi>();
    static readonly Stack<Transform> havuz = new Stack<Transform>();
    static readonly Queue<Transform> sapli = new Queue<Transform>();
    static readonly List<Savasci> ad = new List<Savasci>(32);
    static Transform kok;

    public static int Ucan => l.Count;

    public static void Temizle()
    {
        l.Clear();
        havuz.Clear();
        sapli.Clear();
        kok = null;
    }

    // ---------------------------------------------------------------- havuz
    static Transform Al(Mesh m, Material mat)
    {
        if (!kok) kok = new GameObject("Mermiler").transform;
        Transform g = null;
        while (havuz.Count > 0 && !g) g = havuz.Pop();
        if (!g) g = Yeni();
        g.SetParent(kok, false);
        g.localScale = Vector3.one;
        g.gameObject.SetActive(true);
        g.GetComponent<MeshFilter>().sharedMesh = m;
        g.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return g;
    }

    static Transform Yeni()
    {
        var o = new GameObject("mermi");
        o.AddComponent<MeshFilter>();
        o.AddComponent<MeshRenderer>();
        var iz = o.AddComponent<TrailRenderer>();
        iz.sharedMaterial = Varliklar.I.duzMat;
        iz.time = .16f;
        iz.startWidth = .022f;
        iz.endWidth = 0;
        iz.startColor = new Color(1, 1, .95f, .35f);
        iz.endColor = new Color(1, 1, 1, 0);
        iz.minVertexDistance = .4f;
        iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return o.transform;
    }

    public static void Birak(GameObject o)
    {
        if (!o) return;
        o.transform.SetParent(kok, false);
        o.SetActive(false);
        havuz.Push(o.transform);
    }

    static Mermi MermiAl(Transform g)
    {
        var m = bos.Count > 0 ? bos.Pop() : new Mermi();
        m.g = g;
        m.iz = g.GetComponent<TrailRenderer>();
        m.mr = g.GetComponent<MeshRenderer>();
        m.iz.enabled = true;
        m.iz.Clear();
        m.gulle = m.kar = false;
        m.iz.time = .16f;
        m.iz.startWidth = .022f;
        m.s = null;
        m.t = null;
        l.Add(m);
        return m;
    }

    // ---------------------------------------------------------------- atis
    public static void At(Savasci s, SilahT t, Vector3 p, Vector3 v, float d)
    {
        bool kar = t.id == "kar_topu";
        var orgu = Varliklar.I.Silah(t.tip == SilahTip.Yay ? "ok" : t.tip == SilahTip.Arbalet ? "cap_ok" : t.mesh);
        bool yedek = kar && !orgu;
        var g = Al(yedek ? KarOrgu : orgu, yedek ? KarMat : Varliklar.I.karakterMat);
        g.SetPositionAndRotation(p, Quaternion.FromToRotation(Vector3.up, v));
        var m = MermiAl(g);
        m.p = p;
        m.v = v;
        m.s = s;
        m.t = t;
        m.d = d;
        m.kar = kar;
        if (kar)
        {
            // kar topu ok gibi cizgi birakmaz: kisa, tozlu bir kuyruk
            m.iz.time = .06f;
            m.iz.startWidth = .06f;
        }
        m.omur = 8;
        m.takim = s.takim;
        m.boy = kar ? 0 : t.tip == SilahTip.Yay ? .79f : t.tip == SilahTip.Arbalet ? .39f : t.id == "cirit" ? .8f : .3f;
    }

    public static void Gulle(int takim, Vector3 p, Vector3 v)
    {
        var g = Al(Varliklar.I.Esya("gulle"), Varliklar.I.cevreMat);
        g.position = p;
        var m = MermiAl(g);
        m.p = p;
        m.v = v;
        m.d = 70;
        m.omur = 14;
        m.gulle = true;
        m.takim = takim;
        m.boy = 0;
    }

    // ---------------------------------------------------------------- ucus
    public static void Adim(float dt)
    {
        for (int i = l.Count - 1; i >= 0; i--)
        {
            var m = l[i];
            m.omur -= dt;
            m.v += Vector3.down * (G * dt);
            if (!m.gulle) m.v *= 1 - (m.kar ? .12f : .035f) * dt;
            Vector3 b = m.p + m.v * dt;
            if (!m.gulle && !m.kar && (m.s == null || !m.s.oyuncu)) Ses.OkYolu(m.p, m.v, dt);
            var c = Tara(m, m.p, b);
            bool bitti = true;
            if (c.kisi) KisiyeDegdi(m, ref c);
            else if (c.at) AtaDegdi(m, ref c);
            else if (c.sus) SuseDegdi(m, ref c);
            else if (c.dunya) DunyayaDegdi(m, ref c);
            else bitti = !Ilerlet(m, b, dt);
            if (!bitti) continue;
            l[i] = l[l.Count - 1];
            l.RemoveAt(l.Count - 1);
            bos.Push(m);
        }
    }

    static bool Ilerlet(Mermi m, Vector3 b, float dt)
    {
        m.p = b;
        if (m.omur < 0)
        {
            Birak(m.g.gameObject);
            return false;
        }
        if (m.gulle) m.g.SetPositionAndRotation(b, m.g.rotation * Quaternion.Euler(300 * dt, 90 * dt, 0));
        else if (m.kar) m.g.position = b;
        else if (m.t.id == "firlatma_balta") m.g.SetPositionAndRotation(b, Quaternion.LookRotation(m.v) * Quaternion.Euler(Time.time * 1100 % 360, 0, 0));
        else m.g.SetPositionAndRotation(b - m.v.normalized * (m.boy * .5f), Quaternion.FromToRotation(Vector3.up, m.v));
        return true;
    }

    static Carpan Tara(Mermi m, Vector3 a, Vector3 b)
    {
        var c = new Carpan { oran = 2, nokta = b };
        Vector3 d = b - a;
        float boy = Mathf.Max(d.magnitude, 1e-4f);
        if (SavasZemin.CarpabilirMi(a, b) && Physics.Raycast(a, d, out var rh, boy, CarpMaske, QueryTriggerInteraction.Ignore))
        {
            c.oran = rh.distance / boy;
            c.dunya = true;
            c.nokta = rh.point;
            c.isin = rh;
        }
        if (m.gulle) return c;
        KisileriTara(m, a, b, boy, ref c);
        AtlariTara(m, a, b, d / boy, boy, ref c);
        if (Yilbasi.MermiKes(a, b, c.oran, out float so, out var sn)) c = new Carpan { oran = so, sus = sn, nokta = Vector3.Lerp(a, b, so) };
        return c;
    }

    /// <summary>Yilbasi susu (kardan adam, cam): sus tepki verir, ok saplanir, kar topu dagilir.</summary>
    static void SuseDegdi(Mermi m, ref Carpan c)
    {
        Vector3 yo = m.v.normalized;
        c.sus.Vuruldu(c.nokta, yo, 1);
        if (m.kar)
        {
            Birak(m.g.gameObject);
            return;
        }
        m.g.position = c.nokta - yo * (m.boy * .8f);
        m.g.SetParent(c.sus.transform, true);
        Sapla(m);
    }

    static void KisileriTara(Mermi m, Vector3 a, Vector3 b, float boy, ref Carpan c)
    {
        Savas.I.izgara.Ara((a + b) * .5f, boy * .5f + 1.8f, ad);
        for (int i = 0; i < ad.Count; i++)
        {
            var s = ad[i];
            if (s.takim == m.takim || !s.Canli) continue;
            if (s.KalkanKes(a, b, s.eylem == Eylem.Savun ? 1.12f : 1, out float t) && t < c.oran)
            {
                c = new Carpan { oran = t, kisi = s, kalkan = true, nokta = Vector3.Lerp(a, b, t) };
                continue;
            }
            if (s.GovdeKes(a, b, m.kar ? .07f : .02f, out var bo, out float u, out var np) && u < c.oran)
                c = new Carpan { oran = u, kisi = s, bolge = bo, nokta = np };
        }
    }

    static void AtlariTara(Mermi m, Vector3 a, Vector3 b, Vector3 yon, float boy, ref Carpan c)
    {
        var atlar = Savas.I.atlar;
        for (int i = 0; i < atlar.Count; i++)
        {
            var at = atlar[i];
            if (!at.Canli || at.takim == m.takim || Geo.DuzKare(at.Konum, a) > 12) continue;
            if (!at.Kes(a, b, .02f, out var np)) continue;
            float u = Vector3.Dot(np - a, yon) / boy;
            if (u < c.oran) c = new Carpan { oran = u, at = at, nokta = np };
        }
    }

    // ---------------------------------------------------------------- isabet
    static void KisiyeDegdi(Mermi m, ref Carpan c)
    {
        var h = c.kisi;
        Vector3 yo = m.v.normalized;
        if (m.kar)
        {
            KarPatla(c.nokta, -yo, 1);
            Ses.Cal("kar_topu_isabet", c.nokta, .9f, Random.Range(.92f, 1.1f));
            if (!c.kalkan) h.KarYedi(m.s, c.bolge, yo);
            if (m.s && m.s.oyuncu && !c.kalkan) Savas.I.OyuncuKarVurdu(h, c.bolge == Bolge.Kafa);
            Birak(m.g.gameObject);
            return;
        }
        float hizK = Mathf.Clamp(m.v.magnitude / m.t.mermiHiz, .4f, 1.25f);
        if (c.kalkan) KalkanaDegdi(m, h, c.nokta, yo, hizK);
        else GovdeyeDegdi(m, h, c.bolge, c.nokta, yo, hizK);
        if (h.yz != null) h.yz.OkYedi();
    }

    static void KalkanaDegdi(Mermi m, Savasci h, Vector3 n, Vector3 yo, float hizK)
    {
        h.KalkanYe(m.d * hizK * (m.t.id == "firlatma_balta" ? 2.4f : m.t.id == "arbalet" ? 1.1f : .7f));
        h.dayan = Mathf.Max(0, h.dayan - 2);
        h.engellenen += m.d;
        Ses.Cal("ok_kalkan", n, .8f, Random.Range(.92f, 1.1f));
        Efekt.Tahta(n, 3);
        SavasMoral.OkIsabet(h, true);
        var kt = h.KalkanT;
        if (!kt)
        {
            Birak(m.g.gameObject);
            return;
        }
        m.g.position = n - yo * (m.boy * .82f);
        m.g.SetParent(kt, true);
        Sapla(m);
    }

    static void GovdeyeDegdi(Mermi m, Savasci h, Bolge b, Vector3 n, Vector3 yo, float hizK)
    {
        float d = m.d * hizK * (Savas.I.kusatma ? Savas.I.kusatma.OkKoruma(h) : 1);
        float dr = h.HasarAl(d, m.s, b, n, yo, HasarTur.Delici, m.t.tip == SilahTip.Arbalet ? 1.2f : .7f);
        if (m.s)
        {
            m.s.isabet++;
            if (m.s.oyuncu) Savas.I.OyuncuVurdu(dr, b == Bolge.Kafa, Vector3.Distance(m.s.Konum, n));
        }
        bool zirhli = h.ZirhAl(b) > 21;
        Ses.Cal(zirhli ? "ok_zirh" : "ok_et", n, .8f, Random.Range(.92f, 1.1f));
        Efekt.Darbe(n, yo, zirhli);
        SavasMoral.OkIsabet(h, false);
        m.g.position = n - yo * (m.boy * .84f);
        m.iz.enabled = false;
        h.OkSapla(m.g, b);
    }

    static void AtaDegdi(Mermi m, ref Carpan c)
    {
        Vector3 yo = m.v.normalized;
        if (m.kar)
        {
            KarPatla(c.nokta, -yo, 1);
            Ses.Cal("kar_topu_isabet", c.nokta, .9f);
            Birak(m.g.gameObject);
            return;
        }
        float d = m.d * .9f;
        c.at.HasarAl(d, m.s, c.nokta, yo);
        if (m.s)
        {
            m.s.isabet++;
            if (m.s.oyuncu) Savas.I.OyuncuVurdu(d, false);
        }
        Ses.Cal("ok_et", c.nokta, .8f);
        Efekt.Darbe(c.nokta, yo, false);
        m.g.position = c.nokta - yo * (m.boy * .84f);
        m.g.SetParent(c.at.kEyer, true);
        Sapla(m);
    }

    static void DunyayaDegdi(Mermi m, ref Carpan c)
    {
        if (m.gulle)
        {
            Savas.I.GullePatla(c.nokta, m.takim, m.d);
            Birak(m.g.gameObject);
            return;
        }
        var rh = c.isin;
        if (m.kar)
        {
            KarPatla(c.nokta, rh.normal, .8f);
            Ses.Cal("kar_topu_isabet", c.nokta, .5f, .9f);
            if (rh.rigidbody) rh.rigidbody.AddForceAtPosition(m.v * .05f, c.nokta, ForceMode.Impulse);
            Birak(m.g.gameObject);
            return;
        }
        Vector3 yo = m.v.normalized;
        bool toprak = rh.collider.gameObject.layer == 8;
        m.g.SetPositionAndRotation(c.nokta - yo * (m.boy * .88f), Quaternion.FromToRotation(Vector3.up, m.v));
        Ses.Cal(toprak ? "ok_toprak" : rh.collider is MeshCollider ? "ok_tas" : "ok_ahsap", c.nokta, .55f, Random.Range(.9f, 1.1f));
        if (toprak) Efekt.OkSaplan(c.nokta, rh.normal);
        if (rh.rigidbody)
        {
            rh.rigidbody.AddForceAtPosition(m.v * .12f, c.nokta, ForceMode.Impulse);
            m.g.SetParent(rh.transform, true);
        }
        Sapla(m);
    }

    /// <summary>Saplanan mermi sahnede kalir; sinir asilinca en eskisi havuza doner.</summary>
    static void Sapla(Mermi m)
    {
        m.iz.enabled = false;
        sapli.Enqueue(m.g);
        while (sapli.Count > SapliAzami)
        {
            var g = sapli.Dequeue();
            if (g) Birak(g.gameObject);
        }
    }

    // ---------------------------------------------------------------- kar topu yedek gorunumu
    static Mesh karOrgu;
    static Material karMat;

    /// <summary>Uretilmis kar topu modeli yoksa kullanilan kucuk kure.</summary>
    public static Mesh KarOrgu
    {
        get
        {
            if (karOrgu) return karOrgu;
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var s = g.GetComponent<MeshFilter>().sharedMesh;
            var v = s.vertices;
            var renk = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] *= .11f;
                renk[i] = new Color(.93f, .95f, 1);
            }
            karOrgu = new Mesh { name = "KarTopuYedek", vertices = v, normals = s.normals, triangles = s.triangles, uv = s.uv, colors = renk };
            Object.Destroy(g);
            return karOrgu;
        }
    }

    public static Material KarMat => karMat ? karMat : karMat = new Material(Varliklar.I.duzMat) { color = new Color(.93f, .95f, 1) };

    /// <summary>Kar patlamasi (beyaz toz bulutu).</summary>
    public static void KarPatla(Vector3 p, Vector3 yon, float g)
    {
        var eski = Efekt.tozRenk;
        Efekt.tozRenk = new Color(.96f, .98f, 1, .85f);
        Efekt.Toz(p - Vector3.up * .1f, g > .6f ? 7 : 3, .42f * g + .1f);
        Efekt.tozRenk = eski;
    }
}
