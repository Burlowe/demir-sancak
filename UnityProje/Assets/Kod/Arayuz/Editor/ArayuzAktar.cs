#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Arayuz resimlerinin ice aktarma ayarlari (9 dilim kenarlari, kucuk boy icin mipmap) ve sancak bezi malzemesi.
/// GetVersion bilerek 0'dir: diger dokularin yeniden aktarilmasina yol acmaz.</summary>
public class ArayuzAktar : AssetPostprocessor
{
    const string KLASOR = "Assets/Arayuz/";
    public const string MAT = "Assets/Uretilen/Mat/SancakBez.mat", PREFAB = "Assets/Uretilen/SancakBez.prefab";

    /// <summary>Dilim kenarlari, piksel: sol, alt, sag, ust. Once tam ad, sonra on ek aranir.</summary>
    static readonly (string ad, Vector4 k)[] Kenar =
    {
        ("cerceve_pencere", Vector4.one * 128), ("cerceve_parsomen", Vector4.one * 90), ("golge", Vector4.one * 90), ("hud_zemin", Vector4.one * 136),
        ("levha", new Vector4(150, 0, 150, 0)), ("ayrac", new Vector4(340, 0, 340, 0)), ("bildirim", new Vector4(40, 0, 90, 0)),
        ("cubuk_zemin", Vector4.one * 16), ("oyuk", Vector4.one * 24), ("yuva", Vector4.one * 40), ("secim", Vector4.one * 40), ("kalite_", Vector4.one * 40),
        ("panel", Vector4.one * 40), ("kart", Vector4.one * 40), ("ipucu", Vector4.one * 40), ("dugme", Vector4.one * 44), ("sekme", new Vector4(44, 8, 44, 44)),
    };

    public override int GetPostprocessOrder() => 50;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(KLASOR)) return;
        var t = (TextureImporter)assetImporter;
        string ad = Path.GetFileNameWithoutExtension(assetPath);
        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.spriteBorder = Kenar.FirstOrDefault(k => ad.StartsWith(k.ad)).k;
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.mipmapEnabled = !ad.StartsWith("yukleme_");
        s.filterMode = FilterMode.Trilinear;
        s.aniso = 1;
        s.wrapMode = ad.StartsWith("doku_") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        s.readable = ad.StartsWith("sancak_arma_");
        t.SetTextureSettings(s);
        var p = t.GetDefaultPlatformTextureSettings();
        p.maxTextureSize = 4096;
        p.textureCompression = s.readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        t.SetPlatformTextureSettings(p);
    }

    /// <summary>Resimleri yeniden aktarir, sancak malzemesini kurar ve Varliklar listesini tazeler. Birlestirmeden sonra bir kez calistirilir.</summary>
    public static void Kur()
    {
        AssetDatabase.Refresh();
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { KLASOR.TrimEnd('/') }))
        {
            string y = AssetDatabase.GUIDToAssetPath(g);
            var t = (TextureImporter)AssetImporter.GetAtPath(y);
            string ad = Path.GetFileNameWithoutExtension(y);
            bool eski = !t.mipmapEnabled && !ad.StartsWith("yukleme_") || t.spriteBorder != Kenar.FirstOrDefault(k => ad.StartsWith(k.ad)).k;
            if (eski) AssetDatabase.ImportAsset(y, ImportAssetOptions.ForceUpdate);
        }
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
        v.spritelar = AssetDatabase.FindAssets("t:Sprite", new[] { KLASOR.TrimEnd('/') }).Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).Where(s => s).ToList();
        SancakMalzemesi(v);
        EditorUtility.SetDirty(v);
        AssetDatabase.SaveAssets();
        Debug.Log($"VARLIK arayuz: {v.spritelar.Count} resim, sancak golgelendiricisi {(Shader.Find("DS/Sancak") ? "var" : "YOK")}");
    }

    /// <summary>Kur + Windows derlemesi tek Unity acilisinda (gelistirme dongusu icin).</summary>
    public static void KurVeDerle()
    {
        Kur();
        System.Type.GetType("Derle, Assembly-CSharp-Editor")?.GetMethod("Win")?.Invoke(null, null);
    }

    /// <summary>Bez malzemesi bir prefab araciligiyla Varliklar'a baglanir; boylece golgelendirici derlemeye girer.</summary>
    static void SancakMalzemesi(Varliklar v)
    {
        var sh = Shader.Find("DS/Sancak");
        if (!sh) { Debug.LogError("VARLIK sancak golgelendiricisi yok"); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(MAT));
        var m = AssetDatabase.LoadAssetAtPath<Material>(MAT);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, MAT); }
        m.shader = sh;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        var g = new GameObject("SancakBez");
        g.AddComponent<MeshFilter>();
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        var p = PrefabUtility.SaveAsPrefabAsset(g, PREFAB);
        Object.DestroyImmediate(g);
        v.prefablar.RemoveAll(x => x.ad == "sancak_bez");
        v.prefablar.Add(new Varliklar.AdliPrefab { ad = "sancak_bez", prefab = p });
    }
}
#endif
