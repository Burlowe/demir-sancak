using System.Collections.Generic;
using UnityEngine;

/// <summary>Formasyon yuvalari: saf, kalkan duvari, kama, genis aralik. Dusenin yerini arkadaki doldurur.</summary>
public partial class Birlik
{
    static readonly List<Vector2> yuvaL = new List<Vector2>(64);
    static Savasci[] dizK = new Savasci[64];
    static float[] dizA = new float[64];
    float dizT;
    int dizN;

    public float Aralik
    {
        get
        {
            float a;
            switch (duzen)
            {
                case Duzen.Kalkan: a = .82f; break;
                case Duzen.Genis: a = 2.9f; break;
                case Duzen.Kama: a = 1.35f; break;
                default: a = sinif == Sinif.Okcu ? 1.5f : 1.2f; break;
            }
            return atliBirlik ? a * (duzen == Duzen.Genis ? 1.7f : 2.2f) : a;
        }
    }

    /// <summary>Su anki duzende on safin genisligi (metre).</summary>
    public float Genislik
    {
        get
        {
            YuvaYaz(uye.Count, duzen, Aralik, atliBirlik, yuvaL);
            float a = 0;
            float c = 0;
            for (int i = 0; i < yuvaL.Count; i++)
            {
                a = Mathf.Min(a, yuvaL[i].x);
                c = Mathf.Max(c, yuvaL[i].x);
            }
            return c - a + 1;
        }
    }

    /// <summary>Birligin cogu kalkanli mi?</summary>
    public bool KalkanliMi
    {
        get
        {
            int n = 0;
            for (int i = 0; i < uye.Count; i++)
            {
                if (uye[i].kalkan != null && uye[i].kalkanCan > 0) n++;
            }
            return n * 2 > uye.Count;
        }
    }

    public static List<Vector2> Yuvalar(int n, Duzen d, float a, bool atli)
    {
        var l = new List<Vector2>(n);
        YuvaYaz(n, d, a, atli, l);
        return l;
    }

    /// <summary>n yuvayi one gore yerel (x yana, y ileri) olarak l'ye yazar; satirlar onden arkaya, her satir soldan saga.</summary>
    public static void YuvaYaz(int n, Duzen d, float a, bool atli, List<Vector2> l)
    {
        l.Clear();
        if (d == Duzen.Kama)
        {
            for (int r = 0; l.Count < n; r++)
            {
                for (int k = 0; k <= r && l.Count < n; k++) l.Add(new Vector2((k - r * .5f) * a, -r * a * .85f));
            }
            return;
        }
        float ara = d == Duzen.Kalkan ? 1.0f : atli ? 3.6f : d == Duzen.Genis ? 3 : 1.6f;
        int satir;
        if (d == Duzen.Kalkan) satir = n <= 5 ? 1 : n < 26 ? 2 : n < 60 ? 3 : 4;
        else satir = n <= 6 ? 1 : n <= 18 ? 2 : n <= 45 ? 3 : 4;
        int kol = Mathf.CeilToInt(n / (float)satir);
        for (int i = 0; i < n; i++)
        {
            int r = i / kol;
            int c = i % kol;
            int w = Mathf.Min(kol, n - r * kol);
            float kay = r % 2 == 1 && d != Duzen.Kalkan ? a * .5f : 0;
            l.Add(new Vector2((c - (w - 1) * .5f) * a + kay, -r * ara));
        }
    }

    /// <summary>Askerleri yuvalara dagitir: onde duran onde kalir, kalkanlilar one, mizraklar ikinci siraya yonelir.</summary>
    public void Diz(bool zorla = false)
    {
        int n = uye.Count;
        if (n == 0) return;
        dizN = n;
        dizT = 1.6f;
        YuvaYaz(n, duzen, Aralik, atliBirlik, yuvaL);
        if (dizK.Length < n)
        {
            dizK = new Savasci[n * 2];
            dizA = new float[n * 2];
        }
        Vector3 c = Ort();
        Vector3 ile = Geo.Yonden(hedefYon);
        Vector3 sag = new Vector3(ile.z, 0, -ile.x);
        for (int i = 0; i < n; i++)
        {
            var u = uye[i];
            Vector3 d = u.Konum - c;
            dizK[i] = u;
            dizA[i] = -(d.x * ile.x + d.z * ile.z) - OnOncelik(u);
        }
        System.Array.Sort(dizA, dizK, 0, n);
        int bas0 = 0;
        int sira = 0;
        while (bas0 < n)
        {
            int son = bas0;
            while (son < n && Mathf.Abs(yuvaL[son].y - yuvaL[bas0].y) < .01f) son++;
            for (int i = bas0; i < son; i++)
            {
                Vector3 d = dizK[i].Konum - c;
                dizA[i] = d.x * sag.x + d.z * sag.z;
            }
            System.Array.Sort(dizA, dizK, bas0, son - bas0);
            for (int i = bas0; i < son; i++)
            {
                var y = dizK[i].yz;
                if (y == null) continue;
                y.yuva = yuvaL[i];
                y.yuvaSira = sira;
            }
            bas0 = son;
            sira++;
        }
    }

    static float OnOncelik(Savasci u)
    {
        if (u.kalkan != null && u.kalkanCan > 0) return 3;
        return u.Sil.tip == SilahTip.Mizrak ? .5f : 0;
    }

    void DizAdim(float dt)
    {
        dizT -= dt;
        if (dizT < 0 && dizN != uye.Count) Diz();
    }

    public Vector3 YuvaKonum(Savasci s)
    {
        if (s.yz == null) return capa;
        Vector2 v = s.yz.yuva;
        Vector3 ile = Geo.Yonden(yon);
        return new Vector3(capa.x + ile.z * v.x + ile.x * v.y, capa.y, capa.z - ile.x * v.x + ile.z * v.y);
    }

    public Vector2 YuvaYerel(Savasci s) => s.yz != null ? s.yz.yuva : Vector2.zero;
    public bool OnSaf(Savasci s) => YuvaYerel(s).y > -.5f;
}
