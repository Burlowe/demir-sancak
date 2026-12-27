using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>Assets/Ses ice aktarma ayarlari, Varliklar.sesler kaydi ve koddaki anahtarlarin denetimi.</summary>
public class SesIceAktar : AssetPostprocessor
{
    const string Kok = "Assets/Ses/";
    /// <summary>1,6 sn'den kisa mono WAV (44,1 kHz, 16 bit) sikistirilmadan tutulur: vurus baslangici bozulmaz.</summary>
    const long HamSinir = 142000;

    public override int GetPostprocessOrder() => 100;           // genel IceAktar'dan sonra: son soz burada
    public override uint GetVersion() => 5;                      // artinca butun sesler yeniden aktarilir

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Kok)) return;
        var a = (AudioImporter)assetImporter;
        bool uzun = assetPath.Contains("/Uzun/");
        bool ham = !uzun && new FileInfo(assetPath).Length < HamSinir;
        a.forceToMono = false;                                  // kisa dosyalar zaten mono; Unity'nin tepe normallestirmesi gurluk dengesini bozardi
        a.loadInBackground = uzun;
        var s = a.defaultSampleSettings;
        s.preloadAudioData = true;
        s.loadType = uzun ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = ham ? AudioCompressionFormat.PCM : AudioCompressionFormat.Vorbis;
        s.quality = uzun ? .60f : .85f;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        a.defaultSampleSettings = s;
    }

    /// <summary>Birlestirme adimi: sesleri aktarir ve yalniz Varliklar.sesler listesini yeniler (baska alana dokunmaz), sonra denetler.</summary>
    public static void Kur()
    {
        AssetDatabase.Refresh();
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
        var klipler = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Ses" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g)));
        v.sesler.Clear();
        foreach (var g in klipler.GroupBy(c => c.name.Substring(0, c.name.LastIndexOf('_'))).OrderBy(g => g.Key))
            v.sesler.Add(new Varliklar.AdliSes { ad = g.Key, klipler = g.OrderBy(c => c.name).ToArray() });
        EditorUtility.SetDirty(v);
        AssetDatabase.SaveAssets();
        Debug.Log($"TEST SES kayit: {v.sesler.Count} anahtar, {v.sesler.Sum(s => s.klipler.Length)} klip");
        Denetle();
    }

    /// <summary>Koddaki Ses.*("anahtar") cagrilarinin her biri icin klip var mi?</summary>
    public static void Denetle()
    {
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
        var var_ = new HashSet<string>(v.sesler.Where(s => s.klipler.Length > 0 && s.klipler.All(k => k)).Select(s => s.ad));
        var cagri = new Regex(@"\bSes\.(?:Cal2?|Muzik|Ortam|OrtamEk)\(([^;]*)");
        int adet = 0, eksik = 0;
        foreach (var f in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
            foreach (Match m in cagri.Matches(File.ReadAllText(f)))
                foreach (Match a in Regex.Matches(IlkDegisken(m.Groups[1].Value, m.Value.Contains("OrtamEk")), "(?<!Contains\\()\"([a-z][a-z0-9_]*)\""))
                {
                    adet++;
                    if (var_.Contains(a.Groups[1].Value)) continue;
                    eksik++;
                    Debug.LogWarning($"TEST SES EKSIK anahtar '{a.Groups[1].Value}' ({f})");
                }
        Debug.Log($"TEST SES koddaki {adet} kullanim denetlendi, eksik {eksik}");
        foreach (var t in SesTablo.Hepsi)
            if (!var_.Contains(t.ad)) Debug.LogWarning("TEST SES tabloda olup klibi olmayan: " + t.ad);
    }

    /// <summary>Cagrinin ilk degiskeni (kosullu ifade olabilir); OrtamEk'te ikinci degisken anahtardir.</summary>
    static string IlkDegisken(string s, bool ikinci)
    {
        int derin = 0;
        for (int k = 0; k < s.Length; k++)
        {
            if (s[k] == '(') derin++;
            else if (s[k] == ')' && derin-- == 0 || s[k] == ',' && derin == 0 && !ikinci) return s.Substring(0, k);
        }
        return s;
    }
}
