using UnityEngine;

/// <summary>Isabet geometrisi: parca-kapsul, parca-kutu, duzlem yardimcilari ve balistik.</summary>
public static class Geo
{
    /// <summary>Iki dogru parcasi arasindaki en kisa uzaklik. s: birinci parcadaki oran.</summary>
    public static float ParcaParca(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s, out Vector3 c1, out Vector3 c2)
    {
        Vector3 d1 = q1 - p1;
        Vector3 d2 = q2 - p2;
        Vector3 r = p1 - p2;
        float a = Vector3.Dot(d1, d1);
        float e = Vector3.Dot(d2, d2);
        float f = Vector3.Dot(d2, r);
        float t;
        if (a <= 1e-8f && e <= 1e-8f)
        {
            s = 0;
            c1 = p1;
            c2 = p2;
            return (c1 - c2).magnitude;
        }
        if (a <= 1e-8f)
        {
            s = 0;
            t = Mathf.Clamp01(f / e);
        }
        else
        {
            float c = Vector3.Dot(d1, r);
            if (e <= 1e-8f)
            {
                t = 0;
                s = Mathf.Clamp01(-c / a);
            }
            else
            {
                float b = Vector3.Dot(d1, d2);
                float dn = a * e - b * b;
                s = dn > 1e-8f ? Mathf.Clamp01((b * f - c * e) / dn) : 0;
                t = (b * s + f) / e;
                if (t < 0)
                {
                    t = 0;
                    s = Mathf.Clamp01(-c / a);
                }
                else if (t > 1)
                {
                    t = 1;
                    s = Mathf.Clamp01((b - c) / a);
                }
            }
        }
        c1 = p1 + d1 * s;
        c2 = p2 + d2 * t;
        return (c1 - c2).magnitude;
    }

    /// <summary>Parca, yerel kutuyla kesisiyor mu (t: 0-1).</summary>
    public static bool ParcaKutu(Vector3 a, Vector3 b, Vector3 mer, Vector3 yari, out float t)
    {
        Vector3 d = b - a;
        Vector3 o = a - mer;
        float t0 = 0;
        float t1 = 1;
        t = 0;
        for (int i = 0; i < 3; i++)
        {
            if (Mathf.Abs(d[i]) < 1e-7f)
            {
                if (Mathf.Abs(o[i]) > yari[i]) return false;
                continue;
            }
            float k = 1 / d[i];
            float u = (-yari[i] - o[i]) * k;
            float v = (yari[i] - o[i]) * k;
            if (u > v) (u, v) = (v, u);
            t0 = Mathf.Max(t0, u);
            t1 = Mathf.Min(t1, v);
            if (t0 > t1) return false;
        }
        t = t0;
        return true;
    }

    public static Vector3 Duz(Vector3 v)
    {
        v.y = 0;
        return v;
    }

    /// <summary>Yatay uzaklik.</summary>
    public static float DuzMesafe(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return Mathf.Sqrt(x * x + z * z);
    }

    /// <summary>Yatay uzakligin karesi.</summary>
    public static float DuzKare(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return x * x + z * z;
    }

    /// <summary>Iki yatay yonun arasindaki acinin kosinusu (sifir vektorde 1).</summary>
    public static float DuzCos(Vector3 a, Vector3 b)
    {
        float k = (a.x * a.x + a.z * a.z) * (b.x * b.x + b.z * b.z);
        return k < 1e-8f ? 1 : (a.x * b.x + a.z * b.z) / Mathf.Sqrt(k);
    }

    public static float Aci(Vector3 a, Vector3 b) => Vector3.Angle(Duz(a), Duz(b));

    /// <summary>Sapma acisindan (derece) yatay birim yon.</summary>
    public static Vector3 Yonden(float sapma)
    {
        float r = sapma * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r));
    }

    /// <summary>Balistik nisan: v hizla hedefe duz yay acisi. Hedef menzil disindaysa false.</summary>
    public static bool Balistik(Vector3 p, Vector3 h, float v, float g, out Vector3 yon, out float sure)
    {
        Vector3 d = h - p;
        float y = d.y;
        d.y = 0;
        float x = d.magnitude;
        float v2 = v * v;
        float k = v2 * v2 - g * (g * x * x + 2 * y * v2);
        yon = (h - p).normalized;
        sure = x / v;
        if (k < 0 || x < .01f) return false;
        float a = Mathf.Atan((v2 - Mathf.Sqrt(k)) / (g * x));
        yon = d / x * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
        sure = x / (v * Mathf.Cos(a));
        return true;
    }
}
