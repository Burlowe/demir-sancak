using System.Collections.Generic;
using UnityEngine;

/// <summary>Dusenlerin bakimi: uzakta dusenlerin animatorunu durdurur, sayi sinirini asan en eski cesetleri topraga gomer.</summary>
public static class Ceset
{
    public const float FizikUzak = 42;
    public static int Sinir = 150;

    struct Kayit
    {
        public Savasci s;
        public float t;
        public bool klip;
    }

    static readonly List<Kayit> klipli = new List<Kayit>();
    static readonly Queue<Savasci> sira = new Queue<Savasci>();
    static Savasci gomulen;
    static float gomT;

    public static void Temizle()
    {
        klipli.Clear();
        sira.Clear();
        gomulen = null;
    }

    public static void Ekle(Savasci s, bool klip)
    {
        if (klip) klipli.Add(new Kayit { s = s, t = 1.4f, klip = true });
        sira.Enqueue(s);
    }

    public static void Adim(float dt)
    {
        for (int i = klipli.Count - 1; i >= 0; i--)
        {
            var k = klipli[i];
            k.t -= dt;
            klipli[i] = k;
            if (k.t > 0) continue;
            if (k.s) k.s.an.enabled = false;
            klipli.RemoveAt(i);
        }
        if (gomulen)
        {
            Gom(dt);
            return;
        }
        if (sira.Count <= Sinir) return;
        var s = sira.Dequeue();
        if (!s) return;
        if (s == Savas.I.oyuncu || s.uzaklik < 22)
        {
            sira.Enqueue(s);
            return;
        }
        gomulen = s;
        gomT = 2;
    }

    static void Gom(float dt)
    {
        gomT -= dt;
        gomulen.tr.position += Vector3.down * dt * .35f;
        if (gomT > 0) return;
        gomulen.gameObject.SetActive(false);
        gomulen = null;
    }
}
