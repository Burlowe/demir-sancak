using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yerlesimlerin canli yani: sahip renkleri ve sancaklari, baca dumani, degirmen kanatlari, suruler, kusatma ordugahi, yagma ve savas gorselleri, haydut kamplari.
/// </summary>
public sealed class DunyaYerler
{
    sealed class Yer
    {
        public Transform kok;
        public MeshRenderer r;
        public readonly List<GameObject> bez = new List<GameObject>();
        public readonly List<Vector3> baca = new List<Vector3>(), ates = new List<Vector3>();
        public readonly List<(Vector3 p, float yon, float boy)> suru = new List<(Vector3, float, float)>();
        public Transform kanat, cark;
        public int devlet = -1, asama = -1;
        public float bacaT;
        public GameObject kusatma;                                       // ordugah kokü
        public readonly List<Vector3> kusatmaAtes = new List<Vector3>();
        public float yaricap;
        public Vector3 kapiYon;
    }

    readonly DunyaGorunum d;
    readonly DunyaVeri v;
    readonly DunyaFigurler f;
    readonly List<Yer> yer = new List<Yer>();
    readonly List<(Transform t, List<Vector3> ates, Renderer r)> kamp = new List<(Transform, List<Vector3>, Renderer)>();
    readonly Dictionary<string, Material> sahipMat = new Dictionary<string, Material>();
    readonly int fKoyun, fAt0, fAt1, fKoylu;
    readonly int[] fYaya = new int[4], fYayb = new int[4];
    Material vurguMat;
    int vurgulu = -1;
    public int YakinMod = -1;                                             // yerlesim ekrani acikken o yerlesim zenginlesir

    public DunyaYerler(DunyaGorunum g, DunyaVeri veri, DunyaFigurler fig)
    {
        d = g;
        v = veri;
        f = fig;
        fKoyun = f.No("f_koyun");
        fAt0 = f.No("f_at0");
        fAt1 = f.No("f_at1");
        fKoylu = f.No("f_koylu");
        for (int k = 0; k < 4; k++) { fYaya[k] = f.No("f_yaya" + k); fYayb[k] = f.No("f_yayb" + k); }
        var ky = GameObject.Find("Yerlesimler").transform;
        for (int i = 0; i < DunyaUret.Yerler.Length; i++) yer.Add(Kur(i, ky.GetChild(i)));
        var kk = GameObject.Find("Kamplar").transform;
        for (int i = 0; i < kk.childCount; i++)
        {
            var t = kk.GetChild(i);
            var l = new List<Vector3>();
            foreach (var n in v.noktalar)
            {
                if (n.sahip != "kamp") continue;
                if (n.ad == "ates") l.Add(t.TransformPoint(n.p));
                if (n.ad == "bayrak") Bez(d.SancakAl(SeferMotoru.HAYDUT, false), n, t);
            }
            var r = t.GetComponent<MeshRenderer>();
            r.sharedMaterial = SahipMat(d.SancakAl(SeferMotoru.HAYDUT, false));
            kamp.Add((t, l, r));
        }
    }

    public Transform Kok(int i) => i >= 0 && i < yer.Count ? yer[i].kok : null;

    Yer Kur(int i, Transform t)
    {
        var y = new Yer { kok = t, r = t.GetComponent<MeshRenderer>(), yaricap = v.yaricap[i] };
        string ad = $"yer_{i:00}";
        foreach (var n in v.noktalar)
        {
            if (n.sahip != ad) continue;
            var p = t.TransformPoint(n.p);
            switch (n.ad)
            {
                case "baca": y.baca.Add(p); break;
                case "ates": y.ates.Add(p); break;
                case "suru": y.suru.Add((p, n.yon, n.boy)); break;
                case "kanat": y.kanat = Parca("kanat", t, n.p, n.yon - 180); break;
                case "cark": y.cark = Parca("cark", t, n.p, n.yon); break;
            }
        }
        return y;
    }

    Transform Parca(string orgu, Transform e, Vector3 p, float yon)
    {
        var g = new GameObject(orgu);
        g.transform.SetParent(e, false);
        g.transform.localPosition = p;
        g.transform.localRotation = Quaternion.Euler(0, yon, 0);
        g.AddComponent<MeshFilter>().sharedMesh = v.Orgu(orgu);
        g.AddComponent<MeshRenderer>().sharedMaterial = v.mMinyatur;
        return g.transform;
    }

    GameObject Bez(Sancak s, DunyaVeri.Nokta n, Transform e)
    {
        var b = SancakUret.Bez(s, .95f * n.boy, 1.34f * n.boy, e);
        b.transform.localPosition = n.p;
        b.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(-.6f, .8f) * Mathf.Rad2Deg, 0);          // ruzgar yonu
        return b;
    }

    /// <summary>Sahip renkleriyle boyanmis minyatur malzemesi (devlet basina bir tane).</summary>
    public Material SahipMat(Sancak s)
    {
        string k = s.renkA + s.renkB;
        if (sahipMat.TryGetValue(k, out var m)) return m;
        m = new Material(v.mMinyatur) { name = "Sahip " + k };
        m.SetColor("_SahipA", SancakUret.Renk(s.renkA));
        m.SetColor("_SahipB", SancakUret.Renk(s.renkB));
        return sahipMat[k] = m;
    }

    public void Birak()
    {
        foreach (var m in sahipMat.Values) Object.Destroy(m);
        if (vurguMat) Object.Destroy(vurguMat);
    }

    /// <summary>Sahibi degisen yerlesimlerin sancak ve renklerini yeniler. hepsi: sancak tasarimi degisti.</summary>
    public void Tazele(bool hepsi)
    {
        for (int i = 0; i < yer.Count; i++)
        {
            var y = yer[i];
            int dv = d.motor.Yer(i).devlet;
            if (!hepsi && dv == y.devlet) continue;
            y.devlet = dv;
            foreach (var b in y.bez) Object.Destroy(b);
            y.bez.Clear();
            var s = d.SancakAl(dv, false);
            y.r.sharedMaterial = SahipMat(s);
            string ad = $"yer_{i:00}";
            foreach (var n in v.noktalar) if (n.sahip == ad && n.ad == "bayrak") y.bez.Add(Bez(s, n, y.kok));
        }
        vurgulu = -1;
    }

    void Vurgula()
    {
        int u = d.ustYerlesim;
        if (u == vurgulu) return;
        if (vurgulu >= 0) yer[vurgulu].r.sharedMaterial = SahipMat(d.SancakAl(yer[vurgulu].devlet, false));
        vurgulu = u;
        if (u < 0) return;
        if (!vurguMat) vurguMat = new Material(v.mMinyatur);
        vurguMat.CopyPropertiesFromMaterial(yer[u].r.sharedMaterial);
        vurguMat.SetColor("_Vurgu", new Color(1, .86f, .55f, .55f));
        yer[u].r.sharedMaterial = vurguMat;
    }

    public void Guncelle(float dt, float oyunDt)
    {
        Vurgula();
        var m = d.motor.d;
        float ku = d.kamera.uzak;
        for (int i = 0; i < yer.Count; i++)
        {
            var y = yer[i];
            var g = m.yerlesimler[i];
            float u = (new Vector2(y.kok.position.x, y.kok.position.z) - d.kamera.odak).magnitude;
            bool yakin = u < ku * .9f + 20 && ku < 210 || i == YakinMod;
            if (y.kanat) y.kanat.localRotation *= Quaternion.Euler(0, 0, 34 * dt);
            if (y.cark) y.cark.localRotation *= Quaternion.Euler(0, 0, 30 * dt);
            if (yakin) Yasam(i, y, g, dt);
            Kusatma(i, y, g, dt, yakin);
            bool yagma = m.saat - g.yagmaT < 30 && g.yagmaT > 0;
            if (yagma && u < ku * 1.2f + 40) Yangin(y, dt, 1 - (float)(m.saat - g.yagmaT) / 30);
        }
        for (int i = 0; i < kamp.Count; i++)
        {
            bool ac = i < m.kamplar.Count && m.kamplar[i].aktif;
            if (kamp[i].t.gameObject.activeSelf != ac) kamp[i].t.gameObject.SetActive(ac);
            if (!ac || ku > 230) continue;
            foreach (var p in kamp[i].ates) KampAtesi(p, dt, 1);
        }
        SavasGorseli(dt);
    }

    void KampAtesi(Vector3 p, float dt, float b)
    {
        if (Random.value < dt * 13) d.efekt.Alev(p, .55f * b);
        if (Random.value < dt * 2.4f) d.efekt.Baca(p + Vector3.up * .5f, 1.3f * b);
    }

    void Yasam(int i, Yer y, Yerlesim g, float dt)
    {
        // bacalar sirayla tuter
        y.bacaT -= dt * (Yilbasi.Acik || DunyaUret.Kuzey(y.kok.position.x, y.kok.position.z) > .5f ? 1.5f : 1) * (i == YakinMod ? 2 : 1);
        if (y.bacaT <= 0 && y.baca.Count > 0)
        {
            y.bacaT = Mathf.Max(.03f, .34f / Mathf.Min(y.baca.Count, 16));
            int k = Random.Range(0, Mathf.Min(y.baca.Count, 22)) * 7 % y.baca.Count;
            d.efekt.Baca(y.baca[k], 1);
        }
        foreach (var p in y.ates) KampAtesi(p, dt, 1);
        // suruler: otlayan at ya da koyunlar
        for (int s = 0; s < y.suru.Count; s++)
        {
            var (p, yon, boy) = y.suru[s];
            bool at = boy > .8f;
            for (int k = 0; k < (at ? 4 : 8); k++)
            {
                float a = at ? k * 1.57f + s : k * 2.4f + s, q = at ? .75f + .35f * (k % 2) : .25f + .85f * ((k * 7 + s * 3) % 10) / 10f, t = Time.time * .05f + k;
                var o = new Vector3(p.x + Mathf.Cos(a) * q * 1.2f + Mathf.Sin(t) * .15f, 0, p.z + Mathf.Sin(a) * q * .9f + Mathf.Cos(t * 1.3f) * .15f);
                o.y = d.ZeminY(new Vector2(o.x, o.z));
                f.Ekle(at ? k % 2 == 0 ? fAt0 : fAt1 : fKoyun, o, a * 1.7f + Mathf.Sin(t * .7f) * .5f, 0, 0, at ? .72f : .80f, 1, Color.white, Color.white);
            }
        }
        // sokaktaki halk: meydan cevresinde yavas yuruyenler
        int n = g.kusatan >= 0 ? 0 : i == YakinMod ? 9 : d.kamera.uzak < 75 ? (g.tur == YerTur.Sehir ? 6 : 3) : 0;
        if (d.isik.gece > .6f) n /= 3;
        for (int k = 0; k < n; k++)
        {
            float r = y.yaricap * (.16f + .10f * (k % 4)), w = .10f / Mathf.Max(1, r * .4f), a = k * 2.3f + Time.time * w * (k % 2 == 0 ? 1 : -1);
            var o = new Vector3(y.kok.position.x + Mathf.Cos(a) * r, y.kok.position.y + .02f, y.kok.position.z + Mathf.Sin(a) * r);
            f.Ekle(fKoylu, o, -a + (k % 2 == 0 ? 0 : Mathf.PI), Time.time * w * r / .8f + k, .42f, .62f, 1, Color.white, Color.white);
        }
    }

    void Yangin(Yer y, float dt, float g)
    {
        int n = Mathf.Min(5, Mathf.Max(1, y.baca.Count));
        for (int k = 0; k < n; k++)
        {
            var p = y.baca.Count > 0 ? y.baca[k * 3 % y.baca.Count] : y.kok.position + Vector3.up;
            p.y -= .5f;
            if (Random.value < dt * 10 * g) d.efekt.Alev(p, 1.3f);
            if (Random.value < dt * 4.5f * g) d.efekt.Kara(p + Vector3.up * .5f, 1);
        }
    }

    // ------------------------------------------------------------------ kusatma
    void Kusatma(int i, Yer y, Yerlesim g, float dt, bool yakin)
    {
        var kg = g.kusatan >= 0 ? d.motor.GrupBul(g.kusatan) : null;
        if (kg == null)
        {
            if (y.kusatma) { Object.Destroy(y.kusatma); y.kusatma = null; y.kusatmaAtes.Clear(); }
            return;
        }
        if (y.kusatma && y.asama != g.kusatmaAsama)                       // hazirlik ilerledi: kule ve mancinik eklenir
        {
            Object.Destroy(y.kusatma);
            y.kusatma = null;
            y.kusatmaAtes.Clear();
        }
        if (!y.kusatma) KusatmaKur(y, kg, g.kusatmaAsama);
        float ku = d.kamera.uzak;
        if (ku > 260 && i != YakinMod) return;
        foreach (var p in y.kusatmaAtes) KampAtesi(p, dt, .9f);
        // sur dibinde yanginlar (makineler hazir olunca)
        if (y.asama > 0 && Random.value < dt * 1.6f) d.efekt.Kara(y.kok.position + y.kapiYon * y.yaricap * .82f + new Vector3(Random.value - .5f, .3f, Random.value - .5f) * 5, 1.1f);
        if (y.asama > 0 && Random.value < dt * 5) d.efekt.Alev(y.kok.position + y.kapiYon * y.yaricap * .80f + new Vector3(y.kapiYon.z, 0, -y.kapiYon.x) * 2.6f + Vector3.up * 1.1f, 1.1f);
        // surlara yuruyen askerler
        var s = d.SancakAl(kg.devlet, kg.tur == GrupTur.Oyuncu);
        d.Renkler(s, out var a, out var b);
        int kr = kg.devlet == SeferMotoru.HAYDUT ? 3 : Mathf.Clamp(kg.tur == GrupTur.Oyuncu ? d.motor.d.oyuncu.kultur : d.motor.DevletAl(kg.devlet).kultur, 0, 3);
        var yan = new Vector3(y.kapiYon.z, 0, -y.kapiYon.x);
        float yon = Mathf.Atan2(-y.kapiYon.x, -y.kapiYon.z);
        // hazirlikta nobetciler geride bekler, sonra sura yanasirlar
        for (int k = 0; k < (y.asama > 0 ? 10 : 6); k++)
        {
            var o = y.kok.position + y.kapiYon * (y.yaricap + (y.asama > 0 ? 2.4f : 5.5f) + (k % 2) * 1.1f) + yan * ((k - 4.5f) * 1.15f + Mathf.Sin(k * 5) * .3f);
            o.y = d.ZeminY(new Vector2(o.x, o.z));
            f.Ekle(k % 3 == 0 ? fYayb[kr] : fYaya[kr], o, yon + Mathf.Sin(k * 3 + Time.time * .5f) * .15f, 0, 0, 1.05f, 1, a, b, y.asama > 0 && k % 3 == 1 ? .8f : 0);
        }
    }

    /// <param name="asama">0 hazirlik (yalniz ordugah), 1 kule ve merdivenler, 2 mancinikler</param>
    void KusatmaKur(Yer y, Grup kg, int asama)
    {
        y.asama = asama;
        // ordugah: kusatanin geldigi yonde
        var u = kg.konum - new Vector2(y.kok.position.x, y.kok.position.z);
        if (u.magnitude < 1) u = new Vector2(.6f, -.8f);
        u.Normalize();
        // duz ve acik bir yon ara
        float eg = 1e9f;
        Vector2 en = u;
        for (int k = 0; k < 12; k++)
        {
            float a = Mathf.Atan2(u.y, u.x) + (k % 2 == 0 ? 1 : -1) * (k / 2) * .26f;
            var q = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var p = new Vector2(y.kok.position.x, y.kok.position.z) + q * (y.yaricap + 11);
            float f0 = d.ZeminY(p + Vector2.right * 4), f1 = d.ZeminY(p - Vector2.right * 4), f2 = d.ZeminY(p + Vector2.up * 4), f3 = d.ZeminY(p - Vector2.up * 4);
            float c = Mathf.Max(Mathf.Max(f0, f1), Mathf.Max(f2, f3)) - Mathf.Min(Mathf.Min(f0, f1), Mathf.Min(f2, f3)) + k * .12f + (DunyaUret.I.Gecilir(p) ? 0 : 6);
            if (c < eg) { eg = c; en = q; }
        }
        y.kapiYon = new Vector3(en.x, 0, en.y);
        y.kusatma = new GameObject("Kusatma");
        y.kusatma.transform.SetParent(d.transform, false);
        var s = d.SancakAl(kg.devlet, kg.tur == GrupTur.Oyuncu);
        var mt = SahipMat(s);
        float yon = Mathf.Atan2(y.kapiYon.x, y.kapiYon.z) * Mathf.Rad2Deg;
        Transform P(string o, float uz, float yan, float don, float ol = 1)
        {
            var p = y.kok.position + y.kapiYon * uz + new Vector3(y.kapiYon.z, 0, -y.kapiYon.x) * yan;
            p.y = d.ZeminY(new Vector2(p.x, p.z)) - .04f;
            var t = Parca(o, y.kusatma.transform, p, yon + don);
            t.localScale = Vector3.one * ol;
            t.GetComponent<MeshRenderer>().sharedMaterial = mt;
            return t;
        }
        var kampT = P("kusatma", y.yaricap + 11, 0, 0);                   // -z yonu (kazikli siper) kaleye bakar
        foreach (var n in v.noktalar)
        {
            if (n.sahip != "kusatma") continue;
            if (n.ad == "ates") y.kusatmaAtes.Add(kampT.TransformPoint(n.p));
            if (n.ad == "bayrak") Bez(s, n, kampT);
        }
        if (asama < 1) { P("odun", y.yaricap + 6.5f, -3.4f, 20, 1.2f); P("odun", y.yaricap + 6.8f, -1.8f, 70, 1.2f); return; }
        P("kkule", y.yaricap + 1.6f, -3.6f, 180);
        for (int k = 0; k < 3; k++) P("merdiven", y.yaricap - .2f, 1.6f + k * 1.5f, 180);
        if (asama < 2) return;
        P("mancinik", y.yaricap + 5.4f, 4.4f, 0, 1.2f);
        P("mancinik", y.yaricap + 5.0f, -6.6f, 8, 1.2f);
    }

    // ------------------------------------------------------------------ meydan savaslari
    void SavasGorseli(float dt)
    {
        bool karli = Shader.GetGlobalFloat("_DS_Kar") > .4f;
        foreach (var s in d.motor.d.savaslar)
        {
            var p = d.Konum3(s.konum);
            if ((s.konum - d.kamera.odak).magnitude > d.kamera.uzak * 1.4f + 30) continue;
            if (Random.value < dt * 9) d.efekt.SavasTozu(p, 1, karli);
            if (Random.value < dt * 1.1f) d.efekt.Kara(p + new Vector3(Random.value * 4 - 2, .2f, Random.value * 4 - 2), .7f);
            // taraflar birbirine baksin
            Vector2 a = Orta(s.saldiran, s.konum), b = Orta(s.savunan, s.konum);
            Yonlendir(s.saldiran, b - a, s.konum);
            Yonlendir(s.savunan, a - b, s.konum);
            Kalabalik(s, a, b, p);
        }
    }

    Vector2 Orta(List<int> l, Vector2 yedek)
    {
        Vector2 t = Vector2.zero;
        int n = 0;
        foreach (int id in l) { var v_ = d.gruplar.Bul(id); if (v_ != null) { t += v_.p; n++; } }
        return n > 0 ? t / n : yedek;
    }

    void Yonlendir(List<int> l, Vector2 y, Vector2 yedek)
    {
        if (y.sqrMagnitude < .05f) y = Vector2.right;
        foreach (int id in l) { var v_ = d.gruplar.Bul(id); if (v_ != null) v_.savasYon = y.normalized; }
    }

    /// <summary>Savas noktasinda carpisan ek askerler: buyukluk hissi.</summary>
    void Kalabalik(HaritaSavasi s, Vector2 a, Vector2 b, Vector3 p)
    {
        if (d.kamera.uzak > 230 || !d.Gorunur(s.konum)) return;
        var y = a - b;
        if (y.sqrMagnitude < .1f) y = Vector2.right;
        y.Normalize();
        var yan = new Vector2(y.y, -y.x);
        for (int t = 0; t < 2; t++)
        {
            var l = t == 0 ? s.saldiran : s.savunan;
            int dv = l.Count > 0 ? d.motor.GrupBul(l[0])?.devlet ?? 4 : s.yerlesim >= 0 ? d.motor.Yer(s.yerlesim).devlet : 4;
            var sc = d.SancakAl(dv, false);
            d.Renkler(sc, out var ca, out var cb);
            int kr = dv == SeferMotoru.HAYDUT ? 3 : Mathf.Clamp(d.motor.DevletAl(dv).kultur, 0, 3);
            float i = t == 0 ? 1 : -1, yon = Mathf.Atan2(-y.x * i, -y.y * i);
            for (int k = 0; k < 7; k++)
            {
                var o = s.konum + y * (i * (.55f + (k % 2) * .9f)) + yan * ((k - 3) * .82f + .25f * Mathf.Sin(k * 4 + t));
                o += y * (Mathf.Sin(Time.time * 1.3f + k * 2.1f + t) * .14f);
                f.Ekle(k % 2 == 0 ? fYayb[kr] : fYaya[kr], d.Konum3(o), yon + Mathf.Sin(Time.time * .8f + k) * .2f, 0, 0, 1.05f * d.FigurBuyut, 1, ca, cb, 1);
            }
        }
    }

    /// <summary>Isina en yakin yerlesim (minyatur silindiri) ya da -1.</summary>
    public int Sec(Ray r)
    {
        int en = -1;
        float e = 1e9f;
        for (int i = 0; i < yer.Count; i++)
        {
            var o = yer[i].kok.position;
            float R = yer[i].yaricap * (DunyaUret.Yerler[i].tur == YerTur.Koy ? .95f : 1), h = DunyaUret.Yerler[i].tur == YerTur.Koy ? 2.4f : DunyaUret.Yerler[i].tur == YerTur.Kale ? 5 : 4.5f;
            for (int k = 0; k < 3; k++)                                   // taban, orta, tepe diskleri
            {
                float y = o.y + h * k * .5f, t = (y - r.origin.y) / r.direction.y;
                var q = r.GetPoint(t);
                float u = new Vector2(q.x - o.x, q.z - o.z).magnitude, rr = R * (1 - k * .18f);
                if (t > 0 && u < rr && t < e) { e = t; en = i; }
            }
        }
        return en;
    }

    public int KampSec(Ray r)
    {
        for (int i = 0; i < kamp.Count; i++)
        {
            if (!kamp[i].t.gameObject.activeSelf) continue;
            var o = kamp[i].t.position;
            float t = (o.y + .6f - r.origin.y) / r.direction.y;
            var q = r.GetPoint(t);
            if (new Vector2(q.x - o.x, q.z - o.z).magnitude < 5.6f) return i;
        }
        return -1;
    }
}
