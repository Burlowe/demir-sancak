using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Uzamsal izgara: komsu arama, carpisma itmesi ve isabet adaylari icin. Her kare duz dizilerle yeniden kurulur:
/// sozluk yok, ayirma yok, arama sirasinda Unity cagrisi yok (konumlar kurulurken bir kez kopyalanir).
/// </summary>
public class Izgara
{
    public struct Kayit
    {
        public float x, y, z;
        public int takim;
        /// <summary>Savas degeri (siradan bir er 1): sayi ustunlugu bununla olculur.</summary>
        public float guc;
        public Savasci s;
    }

    const float H = 2.5f;
    const float Ters = 1 / H;

    int gen = 1;
    float x0, z0;
    int[] bas = new int[1];
    int[] damga = new int[1];
    int[] sonraki = new int[512];
    int kare;

    public Kayit[] hep = new Kayit[512];
    public int n;
    /// <summary>Taraf basina ayakta olanlar; hedef secimi dogrudan bunlari gezer.</summary>
    public readonly Kayit[][] taraf = { new Kayit[256], new Kayit[256] };
    public readonly int[] say = new int[2];

    public void Alan(Vector3 merkez, float yaricap)
    {
        gen = Mathf.CeilToInt((yaricap * 2 + 40) * Ters);
        x0 = merkez.x - gen * H * .5f;
        z0 = merkez.z - gen * H * .5f;
        bas = new int[gen * gen];
        damga = new int[gen * gen];
        kare = 0;
    }

    int Hucre(float v, float v0)
    {
        int i = (int)((v - v0) * Ters);
        return i < 0 ? 0 : i >= gen ? gen - 1 : i;
    }

    public void Kur(List<Savasci> l)
    {
        kare++;
        n = 0;
        say[0] = say[1] = 0;
        if (l.Count > hep.Length)
        {
            System.Array.Resize(ref hep, l.Count * 2);
            System.Array.Resize(ref sonraki, l.Count * 2);
        }
        for (int i = 0; i < l.Count; i++)
        {
            var s = l[i];
            if (!s.Canli) continue;
            Vector3 p = s.Konum;
            var k = new Kayit { x = p.x, y = p.y, z = p.z, takim = s.takim, guc = s.Deger, s = s };
            int a = Hucre(p.z, z0) * gen + Hucre(p.x, x0);
            if (damga[a] != kare)
            {
                damga[a] = kare;
                bas[a] = -1;
            }
            hep[n] = k;
            sonraki[n] = bas[a];
            bas[a] = n++;
            TarafaEkle(ref k);
        }
    }

    void TarafaEkle(ref Kayit k)
    {
        int t = k.takim;
        if (say[t] == taraf[t].Length) System.Array.Resize(ref taraf[t], say[t] * 2);
        taraf[t][say[t]++] = k;
    }

    public void Ara(Vector3 p, float r, List<Savasci> son)
    {
        son.Clear();
        int cx0 = Hucre(p.x - r, x0);
        int cx1 = Hucre(p.x + r, x0);
        int cz0 = Hucre(p.z - r, z0);
        int cz1 = Hucre(p.z + r, z0);
        float r2 = r * r;
        for (int z = cz0; z <= cz1; z++)
        {
            for (int x = cx0; x <= cx1; x++)
            {
                int a = z * gen + x;
                if (damga[a] != kare) continue;
                for (int i = bas[a]; i >= 0; i = sonraki[i])
                {
                    float dx = hep[i].x - p.x;
                    float dz = hep[i].z - p.z;
                    if (dx * dx + dz * dz <= r2) son.Add(hep[i].s);
                }
            }
        }
    }

    /// <summary>Hucredeki ilk kaydin sirasi; yoksa -1. Itme gibi sik gezmeler icin.</summary>
    public int HucreBas(int cx, int cz)
    {
        if (cx < 0 || cz < 0 || cx >= gen || cz >= gen) return -1;
        int a = cz * gen + cx;
        return damga[a] == kare ? bas[a] : -1;
    }

    public int Sonraki(int i) => sonraki[i];
    public int HucreX(float x) => Hucre(x, x0);
    public int HucreZ(float z) => Hucre(z, z0);

    /// <summary>r icindeki en yakin dusman. takim -1: herkes.</summary>
    public Savasci EnYakin(Vector3 p, float r, int takim)
    {
        Savasci e = null;
        float ed = r * r;
        for (int i = 0; i < n; i++)
        {
            if (hep[i].takim == takim) continue;
            float dx = hep[i].x - p.x;
            float dy = hep[i].y - p.y;
            float dz = hep[i].z - p.z;
            float d = dx * dx + dy * dy + dz * dz;
            if (d >= ed || !hep[i].s.Canli) continue;
            ed = d;
            e = hep[i].s;
        }
        return e;
    }

    /// <summary>r icindeki toplam savas degeri (kacanlar haric).</summary>
    public float Guc(Vector3 p, float r, int takim)
    {
        float g = 0;
        float r2 = r * r;
        var l = taraf[takim];
        for (int i = 0; i < say[takim]; i++)
        {
            float dx = l[i].x - p.x;
            float dz = l[i].z - p.z;
            if (dx * dx + dz * dz > r2) continue;
            var y = l[i].s.yz;
            if (y == null || !y.kaciyor) g += l[i].guc;
        }
        return g;
    }

    /// <summary>r icindeki kisi sayisi (belirli taraf).</summary>
    public int Say(Vector3 p, float r, int takim)
    {
        int c = 0;
        float r2 = r * r;
        var l = taraf[takim];
        for (int i = 0; i < say[takim]; i++)
        {
            float dx = l[i].x - p.x;
            float dz = l[i].z - p.z;
            if (dx * dx + dz * dz <= r2) c++;
        }
        return c;
    }
}
