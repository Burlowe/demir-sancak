using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Python'un urettigi cevre dokularini (Blender/dokular/cevre) sikistirilmis Texture2DArray varliklarina cevirir. Kaynagi degismeyen dizi yeniden kurulmaz.</summary>
public static class CevreDoku
{
    public const string KAYNAK = "../Blender/dokular/cevre/";
    public const string U = "Assets/Uretilen/Cevre";

    /// <summary>Yapi yuzeyi dilimleri. Ilk TAS_SON dilim tastir (yosun ve akinti izi alir). Blender malzeme adlari bunlardir.</summary>
    public static readonly string[] YAPI =
    {
        "stonewall", "stoneblock", "stonefloor", "darkwall", "darkblock", "stone", "darkstone", "gravelbase", "rock",
        "sandwall", "sandblock", "sandstone", "sandplaster", "plaster", "rooftile", "shingle", "planks", "oldplanks", "beam", "logs", "bark",
        "canvas", "thatch", "iron", "rope", "mosaic", "kilim", "wool", "snow",
    };
    public const float TAS_SON = 8.5f;

    /// <summary>Arazi katmanlari: HaritaBilgi.Zemin ile ayni sira.</summary>
    public static readonly string[] ARAZI = { "cimen", "kuru", "orman", "toprak", "kaya", "yol", "camur", "arnavut", "kar", "bozkir", "cakil", "tarla" };

    /// <summary>Bitki dilimleri; ilk 4'u opak kabuk/tas.</summary>
    public static readonly string[] BITKI = { "kabuk", "kabukcam", "kabukhus", "tas", "mese", "kayin", "hus", "guz", "cali", "kizil", "ladin", "cam", "egrelti", "kurudal", "cicek", "ot" };

    /// <summary>Uzak karti pisirilen agaclar (kart dizisi sirasi).</summary>
    public static readonly string[] KART = { "mese0", "mese1", "kayin0", "hus0", "hus1", "guz0", "ladin0", "ladin1", "ladin2", "cam0", "cam1", "kuru0" };

    public static Texture2DArray Yukle(string ad) => AssetDatabase.LoadAssetAtPath<Texture2DArray>($"{U}/{ad}.asset");

    public static void Hepsi()
    {
        Directory.CreateDirectory(U);
        Dizi("Yapi_A", YAPI, "", "_A", 2048, true);
        Dizi("Yapi_M", YAPI, "", "_M", 1024, false);
        Dizi("Arazi_A", ARAZI, "a_", "_A", 2048, true);
        Dizi("Arazi_M", ARAZI, "a_", "_M", 2048, false);
        Dizi("Bitki", BITKI, "b_", "", 1024, true);
        Kartlar();
        Gurultu2();
        Gurultu3();
        AssetDatabase.SaveAssets();
    }

    public static bool KartHazir()
    {
        foreach (var a in KART) if (!File.Exists($"{KAYNAK}kart_{a}_A.png")) return false;
        return true;
    }

    public static void Kartlar()
    {
        if (!KartHazir())
        {
            Debug.LogWarning("CEVRE uzak agac kartlari yok: GFX=1 bash Araclar/unity.sh kart KartPisir.Hepsi");
            return;
        }
        Dizi("Kart_A", KART, "kart_", "_A", 2048, true, 1024);
        Dizi("Kart_N", KART, "kart_", "_M", 2048, false, 1024);
    }

    static bool Guncel(string hedef, IEnumerable<string> kaynak)
    {
        if (!File.Exists(hedef)) return false;
        var t = File.GetLastWriteTimeUtc(hedef);
        foreach (var k in kaynak) if (File.GetLastWriteTimeUtc(k) > t) return false;
        return true;
    }

    static void Dizi(string ad, string[] liste, string on, string son, int en, bool srgb, int boy = 0)
    {
        if (boy == 0) boy = en;
        string hedef = $"{U}/{ad}.asset";
        var yol = Array.ConvertAll(liste, a => $"{KAYNAK}{on}{a}{son}.png");
        if (Guncel(hedef, yol)) return;
        var saat = System.Diagnostics.Stopwatch.StartNew();
        int mip = 1 + Mathf.FloorToInt(Mathf.Log(Mathf.Max(en, boy), 2));
        var d = new Texture2DArray(en, boy, liste.Length, TextureFormat.BC7, mip, !srgb) { name = ad, anisoLevel = 8, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat };
        for (int i = 0; i < liste.Length; i++)
        {
            var t = Oku(yol[i], en, boy, srgb);
            EditorUtility.CompressTexture(t, TextureFormat.BC7, UnityEditor.TextureCompressionQuality.Normal);
            for (int m = 0; m < mip; m++) d.SetPixelData(t.GetPixelData<byte>(m), m, i);
            UnityEngine.Object.DestroyImmediate(t);
        }
        d.Apply(false, false);
        Yaz(d, hedef);
        Debug.Log($"CEVRE dizi {ad}: {liste.Length} dilim {en}x{boy}, {saat.Elapsed.TotalSeconds:F0} sn");
    }

    /// <summary>PNG okur, istenen boya indirger, mip zincirini kurar.</summary>
    static Texture2D Oku(string yol, int en, int boy, bool srgb)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, !srgb);
        if (!File.Exists(yol) || !t.LoadImage(File.ReadAllBytes(yol)))
        {
            Debug.LogError("doku yok " + yol);
            t = new Texture2D(en, boy, TextureFormat.RGBA32, true, !srgb);
        }
        if (t.width == en && t.height == boy && t.format == TextureFormat.RGBA32) return t;
        int k = Mathf.Max(1, t.width / en);
        var a = t.GetPixels32();
        var b = new Color32[en * boy];
        for (int y = 0; y < boy; y++)
            for (int x = 0; x < en; x++)
            {
                int r = 0, g = 0, m = 0, al = 0;
                for (int j = 0; j < k; j++)
                    for (int i = 0; i < k; i++)
                    {
                        var p = a[Mathf.Min(t.height - 1, y * k + j) * t.width + Mathf.Min(t.width - 1, x * k + i)];
                        r += p.r; g += p.g; m += p.b; al += p.a;
                    }
                int n = k * k;
                b[y * en + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(m / n), (byte)(al / n));
            }
        UnityEngine.Object.DestroyImmediate(t);
        var c = new Texture2D(en, boy, TextureFormat.RGBA32, true, !srgb);
        c.SetPixels32(b);
        c.Apply(true);
        return c;
    }

    static void Yaz(UnityEngine.Object o, string hedef)
    {
        var e = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(hedef);
        if (e)
        {
            // ayni GUID kalsin ki malzeme baglari kopmasin
            EditorUtility.CopySerialized(o, e);
            UnityEngine.Object.DestroyImmediate(o);
            o = e;
        }
        else AssetDatabase.CreateAsset(o, hedef);
        var s = new SerializedObject(o);
        var p = s.FindProperty("m_IsReadable");
        if (p != null)
        {
            p.boolValue = false;
            s.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(o);
        AssetDatabase.SaveAssetIfDirty(o);
    }

    static void Gurultu2()
    {
        string h = $"{U}/Gurultu2.asset", k = KAYNAK + "gurultu2.png";
        if (Guncel(h, new[] { k })) return;
        var t = Oku(k, 1024, 1024, false);
        t.name = "Gurultu2";
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Trilinear;
        t.anisoLevel = 4;
        Yaz(t, h);
    }

    static void Gurultu3()
    {
        string h = $"{U}/Gurultu3.asset", k = KAYNAK + "gurultu3.bytes";
        if (Guncel(h, new[] { k })) return;
        var t = new Texture3D(128, 128, 128, TextureFormat.RGBA32, true) { name = "Gurultu3", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        t.SetPixelData(File.ReadAllBytes(k), 0);
        t.Apply(true, false);
        Yaz(t, h);
    }
}
