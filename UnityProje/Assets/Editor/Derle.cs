using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Windows x64 surumunu derler. Komut satirindan "-cikti ad" verilirse surum Build/ad/Build/Windows klasorune, yoksa Build/Windows'a yazilir.
/// </summary>
public static class Derle
{
    /// <summary>Yayin surumu.</summary>
    [MenuItem("Demir Sancak/Windows surumunu derle")]
    public static void Win()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetArchitecture(NamedBuildTarget.Standalone, 0);
        Yap(Yol("Windows"), BuildOptions.CompressWithLz4HC);
    }

    /// <summary>Olcum surumu: profil isaretcileri acik.</summary>
    public static void Olcum() => Yap(Yol("Olcum/Build/Windows"), BuildOptions.CompressWithLz4 | BuildOptions.Development);

    /// <summary>
    /// Kaynaklardan butun uretilen varliklari dogru sirada kurar, sonra derler. VarlikKur esya listesini bosalttigi icin sahneler ondan sonra kurulur.
    /// Harita sahnesi yalnizca yoksa kurulur (birkac dakika surer; elle: DunyaKur.Tam).
    /// </summary>
    [MenuItem("Demir Sancak/Her seyi kur ve derle")]
    public static void Hepsi()
    {
        Kur();
        Win();
    }

    /// <summary>Hepsi'nin derlemesiz hali.</summary>
    [MenuItem("Demir Sancak/Varliklari ve sahneleri kur")]
    public static void Kur()
    {
        Adim("varlik", VarlikKur.Hepsi);
        Adim("ses", SesIceAktar.Kur);
        Adim("arayuz", ArayuzAktar.Kur);
        Adim("yilbasi", YilbasiKur.Kur);
        Adim("sahneler", SahneKur.Hepsi);
        if (!File.Exists("Assets/Sahneler/Dunya.unity") || !File.Exists("Assets/Uretilen/Dunya/DunyaVeri.asset")) Adim("dunya", DunyaKur.Tam);
        SahneListesi();
        AssetDatabase.SaveAssets();
    }

    static void Adim(string ad, Action f)
    {
        var s = System.Diagnostics.Stopwatch.StartNew();
        f();
        Debug.Log($"DERLE adim {ad} {s.Elapsed.TotalSeconds:F0} s");
    }

    /// <summary>Sahneler klasorundeki her sahne surume girer; ilk acilan her zaman menudur.</summary>
    static void SahneListesi()
    {
        var l = Directory.GetFiles("Assets/Sahneler", "*.unity").Select(p => p.Replace('\\', '/')).OrderBy(p => p.EndsWith("/Menu.unity") ? 0 : 1).ThenBy(p => p, StringComparer.Ordinal);
        EditorBuildSettings.scenes = l.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
    }

    static string Yol(string asil)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-cikti");
        return $"../Build/{(i > 0 && i + 1 < a.Length ? a[i + 1] + "/Build/Windows" : asil)}/DemirSancak.exe";
    }

    static void Yap(string yol, BuildOptions s)
    {
        SahneListesi();
        PlayerSettings.enableFrameTimingStats = true;
        var o = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Select(x => x.path).ToArray(),
            locationPathName = yol,
            target = BuildTarget.StandaloneWindows64,
            options = s
        };
        var r = BuildPipeline.BuildPlayer(o).summary;
        Debug.Log($"DERLE {r.result} {r.totalSize / 1048576} MB, {o.scenes.Length} sahne, hata {r.totalErrors}, sure {r.totalTime.TotalSeconds:F0} s -> {yol}");
        if (r.result != BuildResult.Succeeded) EditorApplication.Exit(2);
    }
}
