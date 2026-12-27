using UnityEditor;
using UnityEngine;
using System.Linq;

/// <summary>Model, doku ve seslerin ice aktarma ayarlari.</summary>
public class IceAktar : AssetPostprocessor
{
    public static readonly string[] Dongu = { "dur", "yuru", "kos", "depar", "geri", "geri_kos", "sag", "sol", "sag_kos", "sol_kos", "havada", "bin_dur", "bin_yuru", "bin_tiris", "bin_dortnal", "tirman", "it", "at_yuru", "at_tiris", "at_dortnal", "at_geri", "at_don", "at_dur", "at_otla" };
    public override uint GetVersion() => 9;
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Modeller/")) return; var m = (ModelImporter)assetImporter; string ad = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool anim = ad.EndsWith("Anim"), rig = anim || ad == "Insan" || ad == "At" || ad == "Silahlar";
        m.bakeAxisConversion = true; m.useFileScale = true; m.globalScale = 1; m.isReadable = true; m.meshCompression = ModelImporterMeshCompression.Off; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.importCameras = m.importLights = false; m.importVisibility = false; m.importBlendShapes = ad == "Silahlar"; m.importBlendShapeNormals = ModelImporterNormals.Calculate; m.optimizeMeshPolygons = true; m.optimizeMeshVertices = true; m.indexFormat = ModelImporterIndexFormat.Auto; m.weldVertices = true; m.addCollider = false;
        m.materialImportMode = anim ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard; m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        m.animationType = rig ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; if (rig) m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.importAnimation = anim; if (anim) { m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; m.animationRotationError = .15f; m.animationPositionError = .1f; m.animationScaleError = .5f; m.resampleCurves = true; }
    }
    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith("Assets/Modeller/")) return; var m = (ModelImporter)assetImporter; var k = m.defaultClipAnimations;
        foreach (var c in k) { string ad = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name; c.name = ad; bool d = Dongu.Contains(ad) || ad.StartsWith("dur_") || ad.StartsWith("kos_"); c.loopTime = d; c.loopPose = false; c.wrapMode = d ? WrapMode.Loop : WrapMode.ClampForever; }
        m.clipAnimations = k;
    }
    void OnPostprocessAnimation(GameObject kok, AnimationClip c)
    {
        foreach (var b in AnimationUtility.GetCurveBindings(c))
        {
            bool sil = b.path == "" || b.propertyName.Contains("Scale"); string son = b.path.Substring(b.path.LastIndexOf('/') + 1);
            if (b.propertyName.Contains("Position") && !(son == "hips" || son == "body")) sil = true;
            if (son == "root") sil = true;
            if (sil) AnimationUtility.SetEditorCurve(c, b, null);
        }
    }
    void OnPreprocessTexture()
    {
        var t = (TextureImporter)assetImporter; if (assetPath.StartsWith("Assets/Dokular/"))
        {
            bool n = assetPath.EndsWith("_N.png"); t.mipmapEnabled = true; t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Repeat; t.sRGBTexture = !n; t.alphaIsTransparency = false; var p = t.GetDefaultPlatformTextureSettings(); p.maxTextureSize = System.IO.Path.GetFileName(assetPath).StartsWith("Karakter_") ? 16384 : 8192; p.format = TextureImporterFormat.Automatic; p.textureCompression = TextureImporterCompression.CompressedHQ; t.SetPlatformTextureSettings(p);
            string ad = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (ad.StartsWith("Karakter_") || ad.StartsWith("Cevre_")) { t.textureShape = TextureImporterShape.Texture2DArray; var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = ad.StartsWith("Kar") ? 7 : 4; s.flipbookRows = ad.StartsWith("Kar") ? 5 : 4; t.SetTextureSettings(s); }
            else if (assetPath.Contains("/Arazi/") && n) t.textureType = TextureImporterType.NormalMap;
            else if (assetPath.Contains("/Yaprak/")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .42f; t.wrapMode = TextureWrapMode.Clamp; }
        }
        else if (assetPath.StartsWith("Assets/Arayuz/")) { t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = false; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; string sa = System.IO.Path.GetFileNameWithoutExtension(assetPath); var st = new TextureImporterSettings(); t.ReadTextureSettings(st); st.spriteBorder = sa.StartsWith("panel") ? new Vector4(26, 26, 26, 26) : sa.StartsWith("dugme") ? new Vector4(16, 16, 16, 16) : Vector4.zero; st.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(st); }
    }
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Ses/")) return; var a = (AudioImporter)assetImporter; bool uzun = assetPath.Contains("/Uzun/"); a.forceToMono = !uzun; var s = a.defaultSampleSettings; s.loadType = uzun ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = uzun ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; a.defaultSampleSettings = s;
    }
}
