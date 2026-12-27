using UnityEngine;

/// <summary>
/// Ucuncu sahis kamera: omuz ustu, at, nisan, izleme. Mil noktasi yayla izler, carpismada hemen yaklasir, yavas acilir;
/// darbeler kisa bir donme tekmesi ve titresim verir.
/// </summary>
public class KameraTakip : MonoBehaviour
{
    public static KameraTakip I;
    public Camera kam;
    public float uzak = 3.2f;
    public Transform sabit;
    public float sinema;
    public Vector3 sinePos;
    public Quaternion sineRot;

    float sars, fov = 62, omuz = .5f, uzN = 3.2f, kalabalik, kalT;
    Vector3 mil;
    bool ilk = true;
    Vector2 tekme, tekmeV;

    void Awake()
    {
        I = this;
        kam = GetComponent<Camera>();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public static bool Dinleyici(out Vector3 p)
    {
        if (I)
        {
            p = I.transform.position;
            return true;
        }
        var c = Camera.main;
        p = c ? c.transform.position : default;
        return c;
    }

    public static void Sars(float g)
    {
        if (I && Ayarlar.sarsinti) I.sars = Mathf.Min(1.2f, I.sars + g);
    }

    /// <summary>Darbenin geldigi yonde kisa bir bas donmesi (derece mertebesinde).</summary>
    public static void Tekme(Vector3 yon, float g)
    {
        if (!I || !Ayarlar.sarsinti || yon.sqrMagnitude < .01f) return;
        Vector3 y = I.transform.InverseTransformDirection(yon.normalized);
        I.tekmeV += new Vector2(-y.y * 26 + y.z * 14, y.x * 34) * g;
        I.tekmeV = Vector2.ClampMagnitude(I.tekmeV, 60);
    }

    public void Guncelle(float dt)
    {
        if (sinema > 0)
        {
            sinema -= dt;
            transform.SetPositionAndRotation(sinePos, sineRot);
            return;
        }
        if (sabit)
        {
            transform.SetPositionAndRotation(sabit.position, sabit.rotation);
            return;
        }
        var k = Savas.I.kontrol;
        if (!k) return;
        var s = k.p && k.p.Canli ? k.p : k.izlenen ? k.izlenen : k.p;
        if (!s) return;
        bool atli = s.binek;
        bool nisan = k.nisan || s.oyuncu && (s.eylem == Eylem.YayGer || s.eylem == Eylem.FirlatHazir);
        MilIzle(s, atli, dt);
        KalabalikBak(s, dt);
        uzN = Yumusat(uzN, Uzaklik(k, s, atli, nisan), 7, dt);
        float om = nisan ? .62f : atli ? .55f : .52f;
        omuz = Yumusat(omuz, k.omuzSol ? -om : om, 7, dt);
        fov = Yumusat(fov, GorusAcisi(k, s, atli, nisan), s.nefesTutuyor ? 5 : 8, dt);
        Yerlestir(k, s, atli, nisan, dt);
    }

    static float Yumusat(float a, float b, float hiz, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-hiz * dt));

    /// <summary>Yatayda siki, dikeyde yumusak takip: merdiven, tumsek ve adim titremesi kameraya gecmez.</summary>
    void MilIzle(Savasci s, bool atli, float dt)
    {
        Vector3 h = s.Canli ? s.Konum + Vector3.up * (atli ? 1.72f : 1.60f) : s.kKalca.position + Vector3.up * .5f;
        if (ilk || (mil - h).sqrMagnitude > 9)
        {
            mil = h;
            ilk = false;
            return;
        }
        float y = 1 - Mathf.Exp(-28 * dt);
        mil = new Vector3(Mathf.Lerp(mil.x, h.x, y), Mathf.Lerp(mil.y, h.y, 1 - Mathf.Exp(-11 * dt)), Mathf.Lerp(mil.z, h.z, y));
    }

    /// <summary>Cevre kalabaliklasinca kamera hafifce geri ve yukari acilir ki yandan geleni goresin.</summary>
    void KalabalikBak(Savasci s, float dt)
    {
        kalT -= dt;
        if (kalT < 0)
        {
            kalT = .3f;
            int n = Savas.I.DuelloMu || !s.Canli ? 0 : Savas.I.izgara.Say(s.Konum, 6, 1 - s.takim);
            kalHedef = Mathf.Clamp01((n - 1) / 4f);
        }
        kalabalik = Mathf.MoveTowards(kalabalik, kalHedef, dt * .7f);
    }

    float kalHedef;

    float Uzaklik(OyuncuKontrol k, Savasci s, bool atli, bool nisan)
    {
        if (!s.Canli) return 5.5f;
        if (k.komutaEkrani) return 9.5f;
        if (atli) return nisan ? 3.4f : 5.0f + kalabalik * .5f;
        return nisan ? 2.0f : 3.25f + kalabalik * .75f;
    }

    float GorusAcisi(OyuncuKontrol k, Savasci s, bool atli, bool nisan)
    {
        if (k.nisan) return s.nefesTutuyor ? 27 : 40;
        if (nisan) return s.nefesTutuyor ? 36 : 52;
        if (atli) return 62 + Mathf.Clamp01(s.binek.hizi / 13) * 10;
        return s.depar ? 66 : 61;
    }

    void Yerlestir(OyuncuKontrol k, Savasci s, bool atli, bool nisan, float dt)
    {
        TekmeAdim(dt);
        float eg = Mathf.Clamp(k.kEgim + (k.komutaEkrani ? 22 : kalabalik * 2), -62, 78);
        var q = Quaternion.Euler(eg, k.kSapma, 0);
        Vector3 yan = q * Vector3.right * omuz + Vector3.up * (nisan ? .08f : .12f);
        Vector3 bas = mil;
        if (Physics.SphereCast(bas, .18f, yan.normalized, out var h0, yan.magnitude, Savas.DuvarMaske)) yan = yan.normalized * Mathf.Max(0, h0.distance - .05f);
        bas += yan;
        Vector3 geri = q * Vector3.back;
        float u = uzN;
        if (Physics.SphereCast(bas, .22f, geri, out var h, uzN, Savas.DuvarMaske)) u = Mathf.Max(.35f, h.distance - .08f);
        uzak = Mathf.Min(u, Yumusat(uzak, u, u < uzak ? 30 : 5, dt));
        Vector3 p = bas + geri * uzak;
        if (SavasZemin.Zemin(p + Vector3.up * 2, 4, out var z) && p.y < z.y + .3f && p.y > z.y - 1.5f) p.y = z.y + .3f;
        if (atli && s.binek.yuruyus == 3) p += Vector3.up * (Mathf.Sin(s.binek.faz * 6.28f) * .03f);
        q *= Quaternion.Euler(tekme.x, tekme.y, -tekme.y * .4f);
        sars = Mathf.MoveTowards(sars, 0, dt * 2.6f);
        if (sars > 0) q *= Titresim(sars * sars);
        transform.SetPositionAndRotation(p, q);
        kam.fieldOfView = fov;
    }

    /// <summary>Kritik sonumlu yay: tekme bir kez gider, sallanmadan doner.</summary>
    void TekmeAdim(float dt)
    {
        const float sertlik = 190;
        const float sonum = 26;
        tekmeV += (-sertlik * tekme - sonum * tekmeV) * dt;
        tekme += tekmeV * dt;
    }

    static Quaternion Titresim(float a)
    {
        float t = Time.time * 31;
        return Quaternion.Euler((Mathf.PerlinNoise(t, 0) - .5f) * 5 * a, (Mathf.PerlinNoise(0, t) - .5f) * 5 * a, (Mathf.PerlinNoise(t, t) - .5f) * 4 * a);
    }
}
