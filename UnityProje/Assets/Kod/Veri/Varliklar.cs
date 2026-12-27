using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Oyunun butun uretilmis varliklarina tek erisim noktasi (Resources/Varliklar).</summary>
public class Varliklar : ScriptableObject
{
    [Serializable] public class AdliMesh { public string ad; public Mesh mesh; }
    [Serializable] public class AdliPrefab { public string ad; public GameObject prefab; }
    [Serializable] public class AdliSes { public string ad; public AudioClip[] klipler; }
    [Serializable] public class AdliDoku { public string ad; public Texture2D doku; }
    [Serializable] public class Bitki { public string ad; public Mesh lod0, lod1; public Material[] mat0, mat1; public Material kart; public float boy; }
    public ParcaKutuphanesi insan, at;
    public GameObject insanIskelet, atIskelet;
    public RuntimeAnimatorController insanKontrol, atKontrol;
    public Material karakterMat, cevreMat, bayrakMat, otMat, dumanMat, isiltiMat, halkaMat, duzMat, suMat, yaziMat;
    public Mesh kartMesh;
    public List<AdliMesh> silahlar = new List<AdliMesh>(), esyalar = new List<AdliMesh>();
    public List<AdliPrefab> prefablar = new List<AdliPrefab>();
    public List<AdliSes> sesler = new List<AdliSes>();
    public List<Sprite> spritelar = new List<Sprite>(); Dictionary<string, Sprite> sp; public Sprite S(string ad) { if (sp == null) { sp = new Dictionary<string, Sprite>(); foreach (var a in spritelar) if (a) sp[a.name] = a; } return sp.TryGetValue(ad ?? "", out var r) ? r : null; }
    public UnityEngine.Rendering.VolumeProfile isikProfili;
    public List<AdliDoku> dokular = new List<AdliDoku>();
    public List<Bitki> bitkiler = new List<Bitki>();
    static Varliklar i; public static Varliklar I { get { if (!i) i = Resources.Load<Varliklar>("Varliklar"); return i; } }
    Dictionary<string, Mesh> sm, em; Dictionary<string, AudioClip[]> ss; Dictionary<string, Texture2D> dd; Dictionary<string, GameObject> pp;
    public Mesh Silah(string ad) { if (sm == null) { sm = new Dictionary<string, Mesh>(); foreach (var a in silahlar) sm[a.ad] = a.mesh; } if (!sm.TryGetValue(ad ?? "", out var m) && Tanimlar.Yedek.TryGetValue(ad ?? "", out var y)) sm.TryGetValue(y, out m); return m; }
    public Mesh Esya(string ad) { if (em == null) { em = new Dictionary<string, Mesh>(); foreach (var a in esyalar) em[a.ad] = a.mesh; } if (!em.TryGetValue(ad ?? "", out var m) && Tanimlar.Yedek.TryGetValue(ad ?? "", out var y)) em.TryGetValue(y, out m); return m; }
    public GameObject Prefab(string ad) { if (pp == null) { pp = new Dictionary<string, GameObject>(); foreach (var a in prefablar) pp[a.ad] = a.prefab; } pp.TryGetValue(ad, out var m); return m; }
    public AudioClip Ses(string ad) { if (ss == null) { ss = new Dictionary<string, AudioClip[]>(); foreach (var a in sesler) ss[a.ad] = a.klipler; } return ss.TryGetValue(ad, out var k) && k.Length > 0 ? k[UnityEngine.Random.Range(0, k.Length)] : null; }
    public Texture2D Doku(string ad) { if (dd == null) { dd = new Dictionary<string, Texture2D>(); foreach (var a in dokular) dd[a.ad] = a.doku; } dd.TryGetValue(ad, out var m); return m; }
    public Bitki Bitkisi(string ad) => bitkiler.Find(b => b.ad == ad);
}
