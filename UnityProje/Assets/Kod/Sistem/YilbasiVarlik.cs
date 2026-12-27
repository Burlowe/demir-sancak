using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Yilbasi suslemelerinin varlik kutugu (Resources/YilbasiVarlik): orguler, LOD'lar, isik noktalari, malzemeler. Editor/YilbasiKur uretir.</summary>
public class YilbasiVarlik : ScriptableObject
{
    [Serializable]
    public class Model
    {
        public string ad;
        public Mesh[] lod;
        /// <summary>LOD basina altorgu maskesi: 1 yuzey, 2 cam dali, 4 parilti (altorguler bu sirayla).</summary>
        public int[] maske;
        /// <summary>xyz yerel konum, w boy.</summary>
        public Vector4[] isik;
        public int[] isikTur;
    }

    public List<Model> modeller = new List<Model>();
    public Material yuzey, dal, parilti;

    static YilbasiVarlik i;
    Dictionary<string, Model> d;

    public static YilbasiVarlik I
    {
        get
        {
            if (!i) i = Resources.Load<YilbasiVarlik>("YilbasiVarlik");
            return i;
        }
    }

    public Model Al(string ad)
    {
        if (d == null)
        {
            d = new Dictionary<string, Model>();
            foreach (var m in modeller) d[m.ad] = m;
            KarTonu();
        }
        return d.TryGetValue(ad, out var r) ? r : null;
    }

    const string Isaret = "~";

    /// <summary>Kar yiginlarinin tonunu arazinin karina esler (kose rengi golgelendiricide karesiyle carpilir). Kardan adam ve agac karlari bir ton acik kalir; dipleri yere karisir.</summary>
    void KarTonu()
    {
        Vector3 yer = new Vector3(.852f, .869f, .896f), ust = new Vector3(.93f, .94f, .95f);
        var uv = new List<Vector3>();
        foreach (var m in modeller)
        {
            bool yigin = m.ad.StartsWith("kar_");
            foreach (var o in m.lod)
            {
                if (!o || !o.isReadable || o.name.EndsWith(Isaret)) continue;          // editorde ikinci kez boyanmasin
                o.GetUVs(1, uv);
                var c = o.colors32;
                if (uv.Count != c.Length) continue;
                var v = o.vertices;
                bool var_ = false;
                for (int k = 0; k < c.Length; k++)
                {
                    if (uv[k].x < -.5f || uv[k].x > .5f || uv[k].z > 5) continue;       // yalniz kar dilimi
                    var t = yigin ? yer : Vector3.Lerp(yer, ust, Mathf.InverseLerp(.10f, .55f, v[k].y));
                    c[k].r = (byte)(c[k].r * t.x);
                    c[k].g = (byte)(c[k].g * t.y);
                    c[k].b = (byte)(c[k].b * t.z);
                    var_ = true;
                }
                if (var_) o.colors32 = c;
                o.name += Isaret;
            }
        }
    }

    static readonly Material[][] mat = new Material[8][];

    /// <summary>Maskeye uyan malzeme dizisi (paylasilan, degistirme).</summary>
    public Material[] Malzemeler(int maske)
    {
        if (mat[maske] != null && mat[maske][0]) return mat[maske];
        var l = new List<Material>();
        if ((maske & 1) != 0) l.Add(yuzey);
        if ((maske & 2) != 0) l.Add(dal);
        if ((maske & 4) != 0) l.Add(parilti);
        return mat[maske] = l.ToArray();
    }
}
