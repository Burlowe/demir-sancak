using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Agac, kaya, cim, ekin: hucrelere bolunmus sabit ornekler. Her tur ve ayrinti kademesi icin kare basina tek dolayli cizim cagrisi yapilir;
/// islemci yalniz gorunen hucrelerin komutlarini yazar.
/// Serpinti dosyasi: int tur; tur basina { string ad, int n, n * (x, y, z, olcek) } ornekler hucre sirasinda.
/// </summary>
public sealed class DunyaCizim : IDisposable
{
    public static readonly Bounds Dunya = new Bounds(new Vector3(500, 20, 380), new Vector3(2000, 200, 1700));

    sealed class Tur
    {
        public string ad;
        public Mesh[] lod;
        public float[] uzak;                                    // her kademenin bittigi uzaklik
        public Material mat;
        public bool golge;
        public GraphicsBuffer ornek;
        public GraphicsBuffer[] arg;
        public GraphicsBuffer.IndirectDrawIndexedArgs[][] komut;
        public int[] n;
        public readonly int[] bas = new int[DunyaArazi.HX * DunyaArazi.HY], say = new int[DunyaArazi.HX * DunyaArazi.HY];
        public MaterialPropertyBlock mpb;
        public int toplam;
    }

    readonly List<Tur> turler = new List<Tur>();
    public int Toplam { get { int n = 0; foreach (var t in turler) n += t.toplam; return n; } }

    public DunyaCizim(DunyaVeri v)
    {
        using var ms = new System.IO.MemoryStream(v.serpinti.bytes);
        using var r = new System.IO.BinaryReader(ms);
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            string ad = r.ReadString();
            int m = r.ReadInt32();
            var o = new Vector4[m];
            for (int k = 0; k < m; k++) o[k] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            Ekle(v, ad, o);
        }
    }

    void Ekle(DunyaVeri v, string ad, Vector4[] o)
    {
        if (o.Length == 0) return;
        var t = new Tur { ad = ad, toplam = o.Length };
        bool cim = ad.StartsWith("ot") || ad.StartsWith("ekin"), kaya = ad.StartsWith("kaya"), kucuk = ad.StartsWith("cali") || ad.StartsWith("cit") || ad.StartsWith("saman") || ad.StartsWith("balya");
        var l = new List<Mesh>();
        for (int k = 0; k < 3; k++)
        {
            var m = v.Orgu(ad + "_" + k);
            if (m) l.Add(m);
        }
        if (l.Count == 0) l.Add(v.Orgu(ad));
        if (!l[0]) { Debug.LogError("DUNYA orgu yok: " + ad); return; }
        t.lod = l.ToArray();
        t.uzak = cim ? new[] { ad.StartsWith("ekin") ? 125f : 92f } : kucuk ? (l.Count > 1 ? new[] { 70f, 260f } : new[] { 280f }) : kaya ? new[] { 90f, 900f } : new[] { 62f, 170f, 5000f };
        t.mat = cim ? v.mCim : kaya || ad.StartsWith("cit") || ad.StartsWith("saman") || ad.StartsWith("balya") ? v.mKaya : v.mAgac;
        t.golge = !cim;
        // hucrelere sirali geldi: baslangic ve sayilar
        for (int k = 0; k < o.Length; k++)
        {
            int h = Hucre(o[k].x, o[k].z);
            if (t.say[h] == 0) t.bas[h] = k;
            t.say[h]++;
        }
        t.ornek = new GraphicsBuffer(GraphicsBuffer.Target.Structured, o.Length, 16);
        t.ornek.SetData(o);
        t.mpb = new MaterialPropertyBlock();
        t.mpb.SetBuffer("_Ornek", t.ornek);
        int ln = t.lod.Length;
        t.arg = new GraphicsBuffer[ln];
        t.komut = new GraphicsBuffer.IndirectDrawIndexedArgs[ln][];
        t.n = new int[ln];
        for (int k = 0; k < ln; k++)
        {
            t.arg[k] = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, DunyaArazi.HX * DunyaArazi.HY, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            t.komut[k] = new GraphicsBuffer.IndirectDrawIndexedArgs[DunyaArazi.HX * DunyaArazi.HY];
        }
        turler.Add(t);
    }

    public static int Hucre(float x, float z)
    {
        int hx = Mathf.Clamp((int)((x - DunyaVeri.X0) / DunyaArazi.HUCRE), 0, DunyaArazi.HX - 1), hy = Mathf.Clamp((int)((z - DunyaVeri.Z0) / DunyaArazi.HUCRE), 0, DunyaArazi.HY - 1);
        return hy * DunyaArazi.HX + hx;
    }

    /// <param name="kalite">ayrinti uzakligi carpani</param>
    public void Ciz(DunyaArazi a, float kalite)
    {
        foreach (var t in turler)
        {
            int ln = t.lod.Length;
            for (int k = 0; k < ln; k++) t.n[k] = 0;
            for (int q = 0; q < a.gorunenN; q++)
            {
                int h = a.gorunen[q];
                if (t.say[h] == 0) continue;
                float d = a.uzaklik[q] / kalite;
                int k = 0;
                while (k < ln && d > t.uzak[k]) k++;
                if (k == ln) continue;
                var c = new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = t.lod[k].GetIndexCount(0), instanceCount = (uint)t.say[h], startInstance = (uint)t.bas[h] };
                t.komut[k][t.n[k]++] = c;
            }
            for (int k = 0; k < ln; k++)
            {
                if (t.n[k] == 0) continue;
                t.arg[k].SetData(t.komut[k], 0, 0, t.n[k]);
                var rp = new RenderParams(t.mat) { matProps = t.mpb, worldBounds = Dunya, receiveShadows = true, shadowCastingMode = t.golge ? ShadowCastingMode.On : ShadowCastingMode.Off };
                Graphics.RenderMeshIndirect(rp, t.lod[k], t.arg[k], t.n[k]);
            }
        }
    }

    public void Dispose()
    {
        foreach (var t in turler)
        {
            t.ornek.Dispose();
            foreach (var a in t.arg) a.Dispose();
        }
        turler.Clear();
    }
}
