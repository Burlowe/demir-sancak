using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Hareketli minyatur figurler: her kare yeniden doldurulan tek tampon, tur basina tek ornekli cizim.</summary>
public sealed class DunyaFigurler : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Birim { public Vector4 yer, can, a, b; }

    sealed class Tur
    {
        public Mesh orgu;
        public Material mat;
        public Birim[] l = new Birim[32];
        public int n;
        public MaterialPropertyBlock mpb = new MaterialPropertyBlock();
    }

    const int AZAMI = 2048;
    readonly DunyaVeri v;
    readonly Dictionary<string, int> no = new Dictionary<string, int>();
    readonly List<Tur> turler = new List<Tur>();
    readonly GraphicsBuffer tampon = new GraphicsBuffer(GraphicsBuffer.Target.Structured, AZAMI, 64);
    public int sonSayi;

    public DunyaFigurler(DunyaVeri veri) { v = veri; }

    /// <summary>Figur turunun numarasi (bir kez alinip saklanir).</summary>
    public int No(string ad)
    {
        if (no.TryGetValue(ad, out int k)) return k;
        var m = v.Orgu(ad);
        if (!m) { Debug.LogError("DUNYA figur yok: " + ad); return no[ad] = -1; }
        var t = new Tur { orgu = m, mat = ad == "kus" ? v.mKus : v.mFigur };
        t.mpb.SetBuffer("_Birim", tampon);
        turler.Add(t);
        return no[ad] = turler.Count - 1;
    }

    /// <param name="tempo">0 dur, .5 yuru, 1 dortnal</param>
    public void Ekle(int tur, Vector3 p, float yonRad, float faz, float tempo, float olcek, float gorunur, Color a, Color b, float vurus = 0, float vurgu = 0)
    {
        if (tur < 0 || gorunur < .01f) return;
        var t = turler[tur];
        if (t.n == t.l.Length) Array.Resize(ref t.l, t.n * 2);
        t.l[t.n++] = new Birim { yer = new Vector4(p.x, p.y, p.z, yonRad), can = new Vector4(faz, tempo, olcek, gorunur), a = new Vector4(a.r, a.g, a.b, vurus), b = new Vector4(b.r, b.g, b.b, vurgu) };
    }

    public void Ciz()
    {
        int bas = 0;
        foreach (var t in turler)
        {
            int n = Mathf.Min(t.n, AZAMI - bas);
            t.n = 0;
            if (n <= 0) continue;
            tampon.SetData(t.l, 0, bas, n);
            t.mpb.SetInteger("_BirimBas", bas);
            var rp = new RenderParams(t.mat) { matProps = t.mpb, worldBounds = DunyaCizim.Dunya, receiveShadows = true, shadowCastingMode = ShadowCastingMode.On };
            Graphics.RenderMeshPrimitives(rp, t.orgu, 0, n);
            bas += n;
        }
        sonSayi = bas;
    }

    public void Dispose() => tampon.Dispose();
}
