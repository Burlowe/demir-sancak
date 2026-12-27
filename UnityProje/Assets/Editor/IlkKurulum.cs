using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Kaynak deposunu yeni indirenler icin: 100 MB sinirina takildigi icin parcalanan dosyalari birlestirir, sonra uretilen varliklari ve sahneleri kurar.
/// Her sey yerindeyse hicbir sey yapmaz.
/// </summary>
public static class IlkKurulum
{
    const string PARCA = "../BuyukDosyalar";

    /// <summary>Uretilen varliklarin varligini gosteren dosyalar.</summary>
    static readonly string[] kanit = { "Assets/Uretilen/InsanParcalari.asset", "Assets/Uretilen/Dunya/DunyaVeri.asset", "Assets/Sahneler/Menu.unity", "Assets/Sahneler/Dunya.unity" };

    static bool Eksik => kanit.Any(k => !File.Exists(k)) || Parcalar().Any(p => !File.Exists(p));

    [InitializeOnLoadMethod]
    static void Bak()
    {
        if (Application.isBatchMode || SessionState.GetBool("ilkKurulum", false)) return;
        SessionState.SetBool("ilkKurulum", true);
        EditorApplication.delayCall += () =>
        {
            if (!Eksik) return;
            if (EditorUtility.DisplayDialog("Demir Sancak: ilk kurulum",
                "Büyük dokular birleştirilecek, malzemeler ve sahneler üretilecek. Bilgisayara göre 10-30 dakika sürer ve yalnız bir kez yapılır.", "Kur", "Sonra")) Kur();
        };
    }

    [MenuItem("Demir Sancak/İlk kurulum (kaynak deposu)")]
    public static void Kur()
    {
        Birlestir();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Derle.Kur();
        AssetDatabase.Refresh();
        Debug.Log(Eksik ? "ILK KURULUM eksik kaldi: " + string.Join(", ", kanit.Where(k => !File.Exists(k))) : "ILK KURULUM tamam");
    }

    static string[] Parcalar() => !Directory.Exists(PARCA) ? new string[0] : Directory.GetFiles(PARCA, "*.meta.txt", SearchOption.AllDirectories)
        .Select(m => m.Substring(PARCA.Length + 1).Replace('\\', '/')).Select(m => m.Substring(0, m.Length - ".meta.txt".Length)).ToArray();

    /// <summary>BuyukDosyalar/Assets/.../X.png.001, .002... dosyalarini Assets/.../X.png yapar; .meta da geri konur ki baglantilar kopmasin.</summary>
    static void Birlestir()
    {
        foreach (var y in Parcalar())
        {
            if (File.Exists(y)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(y));
            using (var o = File.Create(y + ".gecici"))
                foreach (var p in Directory.GetFiles(Path.GetDirectoryName($"{PARCA}/{y}"), Path.GetFileName(y) + ".0*").OrderBy(p => p, System.StringComparer.Ordinal))
                    using (var i = File.OpenRead(p)) i.CopyTo(o);
            File.Copy($"{PARCA}/{y}.meta.txt", y + ".meta", true);
            File.Move(y + ".gecici", y);
            Debug.Log("ILK KURULUM birlestirildi: " + y);
        }
    }
}
