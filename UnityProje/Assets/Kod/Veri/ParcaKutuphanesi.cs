using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ayni iskelete bagli model parcalari. Blender FBX'lerinden Editor/VarlikKur uretir.</summary>
public class ParcaKutuphanesi : ScriptableObject
{
    [Serializable] public class Parca { public string ad; public Mesh[] lod; }
    public string[] kemikler;
    public Matrix4x4[] bindpose;
    public List<Parca> parcalar = new List<Parca>();
    Dictionary<string, Parca> harita;
    public Parca Bul(string ad)
    {
        if (harita == null) { harita = new Dictionary<string, Parca>(); foreach (var p in parcalar) harita[p.ad] = p; }
        if (!harita.TryGetValue(ad, out var r) && Tanimlar.Yedek.TryGetValue(ad, out var y)) harita.TryGetValue(y, out r); return r;
    }
}
