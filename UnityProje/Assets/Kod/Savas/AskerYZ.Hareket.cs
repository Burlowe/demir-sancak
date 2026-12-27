using UnityEngine;
using UnityEngine.AI;

/// <summary>Yurume, yol bulma ve kalabalikta birbirini itmeden ilerleme.</summary>
public partial class AskerYZ
{
    static NavMeshPath yol;
    Vector3[] kose;
    int koseN, ki;
    float yolT;
    Vector3 yolH;

    const float AyrilmaYaricap = 1.25f;

    /// <summary>p noktasina yurur; duz hat kapaliysa (kare basi butceyle) yol sorar.</summary>
    void Yurut(Vector3 p, float dur, bool kos, float hizK = 1)
    {
        Vector3 d = Geo.Duz(p - s.Konum);
        float m = d.magnitude;
        if (m < dur) return;
        bool eskidi = koseN > 0 || (p - yolH).sqrMagnitude > 2.2f;
        if (yolT < 0 && m > 1.5f && eskidi) YolSor(p);
        if (koseN > 0)
        {
            KoseIlerle(.9f);
            d = Geo.Duz(kose[ki] - s.Konum);
            // yol hedefe varmadan bitiyor: gidilebilen son nokta
            if (ki == koseN - 1 && d.sqrMagnitude < .12f) return;
        }
        s.g.hareket = d.normalized * (Mathf.Clamp(m / 1.2f, .35f, 1) * hizK);
        s.g.kos = kos && m > 3;
        if (hedef == null || Geo.DuzKare(hedef.Konum, s.Konum) > 49) Bak(s.Konum + d);
    }

    /// <summary>Kosede takilmamak icin: siradaki koseye ancak dibine gelince ya da oradan bir sonraki gorununce gecilir.</summary>
    void KoseIlerle(float yakin)
    {
        while (ki < koseN - 1)
        {
            float d = Geo.DuzKare(kose[ki], s.Konum);
            if (d > yakin * yakin) return;
            if (d > .05f && NavMesh.Raycast(s.Konum, kose[ki + 1], out _, NavMesh.AllAreas)) return;
            ki++;
        }
    }

    float takilT, zorT;
    Vector3 takilPoz;

    /// <summary>Yurumek isteyip yerinde sayan asker (gorunmez basamak, dar gecit) bir sure duz hatta guvenmez, yol sorar.</summary>
    void TakilmaBak(float dt)
    {
        zorT -= dt;
        takilT += dt;
        if (takilT < 1.6f) return;
        bool istiyor = s.g.hareket.sqrMagnitude > .3f && s.eylem == Eylem.Yok && (hedef == null || Mes(hedef) > 3);
        if (istiyor && takilIst && Geo.DuzKare(takilPoz, s.Konum) < .36f)
        {
            zorT = 6;
            yolT = 0;
        }
        takilIst = istiyor;
        takilPoz = s.Konum;
        takilT = 0;
    }
    bool takilIst;

    void YolSor(Vector3 p)
    {
        if (zorT <= 0 && SavasZemin.AcikHat(s.Konum, p, 30))
        {
            koseN = 0;
            yolH = p;
            yolT = Random.Range(.5f, .9f);
            return;
        }
        if (Savas.YolButce <= 0) return;
        Savas.YolButce--;
        yolT = Random.Range(.8f, 1.5f);
        yolH = p;
        koseN = 0;
        if (zorT <= 0 && !NavMesh.Raycast(s.Konum, p, out _, NavMesh.AllAreas)) return;
        if (!NavMesh.SamplePosition(p, out var nh, 3, NavMesh.AllAreas)) return;
        if (yol == null) yol = new NavMeshPath();
        if (!NavMesh.CalculatePath(s.Konum, nh.position, NavMesh.AllAreas, yol)) return;
        if (kose == null) kose = new Vector3[20];
        koseN = yol.GetCornersNonAlloc(kose);
        ki = 1;
        if (koseN < 2) koseN = 0;
    }

    /// <summary>Sikisan askeri incelemek icin yol durumu.</summary>
    public string YolDurum
    {
        get
        {
            Vector3 k = s.Konum;
            Vector3 q = k + s.g.hareket * .1f;
            bool n0 = NavMesh.SamplePosition(k, out var h0, .9f, NavMesh.AllAreas);
            bool n1 = NavMesh.SamplePosition(q, out var h1, .9f, NavMesh.AllAreas);
            bool r = NavMesh.Raycast(k, koseN > 0 ? kose[ki] : yolH, out var hr, NavMesh.AllAreas);
            bool z = SavasZemin.Zemin(q + Vector3.up * 1.1f, 2.2f, out var zz);
            string ko = koseN > 0 ? $"{ki}/{koseN} {kose[ki]}" : "yok";
            return $"kose {ko} hedef {yolH} istek {s.g.hareket} hiz {s.hiz} eylem {s.eylem} yerde {s.yerde} nav {n0} {h0.position} adim {n1} {h1.position} isin {r} {hr.position} zemin {z} {zz}";
        }
    }

    void Bak(Vector3 p)
    {
        float x = p.x - s.Konum.x;
        float z = p.z - s.Konum.z;
        if (x * x + z * z < .01f) return;
        s.g.sapma = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Yerel kacinma: yakin dostlardan ayrilir, onu tikayanin yanindan gecer. Siradaki yerinde duran askeri kimildatmaz.
    /// </summary>
    void KalabalikAyar()
    {
        Vector3 h = s.g.hareket;
        float hm = h.sqrMagnitude;
        if (hm < .01f && s.uzaklik > 40) return;
        var iz = Savas.I.izgara;
        Vector3 k = s.Konum;
        bool siki = b.duzen == Duzen.Kalkan && !b.serbest;
        float r = siki ? .72f : AyrilmaYaricap;
        int cx0 = iz.HucreX(k.x - r);
        int cx1 = iz.HucreX(k.x + r);
        int cz0 = iz.HucreZ(k.z - r);
        int cz1 = iz.HucreZ(k.z + r);
        Vector3 it = Vector3.zero;
        float yanB = 0;
        for (int cz = cz0; cz <= cz1; cz++)
        {
            for (int cx = cx0; cx <= cx1; cx++)
            {
                for (int i = iz.HucreBas(cx, cz); i >= 0; i = iz.Sonraki(i))
                {
                    ref var q = ref iz.hep[i];
                    if (q.takim != s.takim || q.s == s) continue;
                    float x = k.x - q.x;
                    float z = k.z - q.z;
                    float d2 = x * x + z * z;
                    if (d2 > r * r || d2 < 1e-4f || Mathf.Abs(q.y - k.y) > 1.5f) continue;
                    float d = Mathf.Sqrt(d2);
                    float w = 1 - d / r;
                    it.x += x / d * w;
                    it.z += z / d * w;
                    if (hm > .05f) yanB += YanIt(h, -x / d, -z / d, w);
                }
            }
        }
        if (hm < .05f)
        {
            // duran asker yalniz ust uste binince aralanir
            if (it.sqrMagnitude > .18f) s.g.hareket = Vector3.ClampMagnitude(it, .35f);
            return;
        }
        Vector3 n = h.normalized;
        Vector3 sag = new Vector3(n.z, 0, -n.x);
        s.g.hareket = Vector3.ClampMagnitude(h + it * .75f + sag * Mathf.Clamp(yanB, -1, 1), Mathf.Sqrt(hm));
    }

    /// <summary>Varacagim yere giden yolda, hemen onumde duran bir dost var mi?</summary>
    bool OnumDolu(Vector3 p)
    {
        Savas.I.izgara.Ara(s.Konum, 1.1f, yak);
        Vector3 y = p - s.Konum;
        for (int i = 0; i < yak.Count; i++)
        {
            var q = yak[i];
            if (q != s && q.takim == s.takim && Geo.DuzCos(q.Konum - s.Konum, y) > .5f) return true;
        }
        return false;
    }

    /// <summary>Tam onumdeki dost yolumu kesiyorsa bos tarafa kaydiran yan kuvvet.</summary>
    float YanIt(Vector3 h, float x, float z, float w)
    {
        float hm = Mathf.Sqrt(h.x * h.x + h.z * h.z);
        float on = (x * h.x + z * h.z) / hm;
        if (on < .72f) return 0;
        float yan = (x * h.z - z * h.x) / hm;
        float taraf = Mathf.Abs(yan) > .08f ? -Mathf.Sign(yan) : (s.tohum & 1) == 0 ? 1 : -1;
        return taraf * w * 1.3f;
    }

    // ---------------------------------------------------------------- formasyon
    void YuvayaGit()
    {
        Vector3 y = b.YuvaKonum(s);
        float m = Geo.DuzMesafe(y, s.Konum);
        if (m > .4f)
        {
            bool kos = m > 5.5f || b.emir == Emir.Takip && m > 3 || b.emir == Emir.Hucum && m > 2.2f;
            Yurut(y, .25f, kos, m < 1.2f ? .6f : 1);
        }
        if (m < 2.2f) s.g.sapma = b.yon;
        bool kalkanKaldir = b.duzen == Duzen.Kalkan && m < 3 && (okT > 0 || Time.time - b.sonOk < 7 || b.temas || b.dusmanYakin < 40);
        if (!s.KalkanElde) return;
        if (kalkanKaldir)
        {
            s.g.savun = true;
            s.g.savunYon = yuvaSira == 0 ? Yon.Dur : Yon.Ust;
        }
        else if (okT > 0 && (s.eylem == Eylem.Yok || s.eylem == Eylem.Savun) && b.dusmanYakin > 12)
        {
            // ok yagarken yuruyen kalkanli kalkanini kaldirir
            s.g.savun = true;
            s.g.savunYon = Yon.Dur;
            s.g.kos = false;
        }
    }
}
