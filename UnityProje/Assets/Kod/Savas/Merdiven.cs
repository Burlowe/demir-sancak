using System.Collections.Generic;
using UnityEngine;

/// <summary>Kusatma merdiveni: dayanma acisi, tirmanma yolu ve uzerindekiler.</summary>
public class Merdiven : MonoBehaviour
{
    public Vector3 alt, ust;
    [System.NonSerialized] public readonly List<Savasci> tirmanan = new List<Savasci>(8);
    public bool kurulu = true;
    /// <summary>Dayanma ilerlemesi (0-1).</summary>
    [System.NonSerialized] public float kurulum;
    /// <summary>Bu merdivene yonelmis saldiran sayisi (gorev dagitimi yazar).</summary>
    [System.NonSerialized] public int sira;

    public float Boy => (ust - alt).magnitude;
    public Vector3 Ileri => Geo.Duz(ust - alt).normalized;
    public float Sapma => Mathf.Atan2(Ileri.x, Ileri.z) * Mathf.Rad2Deg;
    public Vector3 Ust => ust + Ileri * 1.15f;
    public Vector3 Nokta(float t) => Vector3.Lerp(alt, ust, t) - Ileri * .28f;

    /// <summary>Dibi bos mu: yeni biri tirmanmaya baslayabilir mi?</summary>
    public bool DibiBos
    {
        get
        {
            for (int i = 0; i < tirmanan.Count; i++)
            {
                if (tirmanan[i].TirmanY < 1.7f) return false;
            }
            return true;
        }
    }

    public static Merdiven Yarat(int no, Vector3 alt, Vector3 ust)
    {
        var g = new GameObject("Merdiven" + no);
        var m = g.AddComponent<Merdiven>();
        m.alt = alt;
        m.ust = ust;
        m.kurulu = false;
        g.AddComponent<MeshFilter>().sharedMesh = Varliklar.I.Esya("kusatma_merdiveni");
        g.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.cevreMat;
        g.transform.position = alt;
        m.Yatir(0);
        return m;
    }

    /// <summary>a 0: yerde yatik, 1: sura dayali.</summary>
    public void Yatir(float a)
    {
        Vector3 d = (ust - alt).normalized;
        Vector3 yatik = -Ileri * .999f + Vector3.up * .03f;
        Vector3 y = Vector3.Slerp(yatik, d, Mathf.SmoothStep(0, 1, a));
        Vector3 yan = Vector3.Cross(Vector3.up, Ileri);
        transform.rotation = Quaternion.LookRotation(Vector3.Cross(yan, y), y);
        transform.localScale = new Vector3(1, (Boy + .35f) / 7.4f, 1);
    }
}
