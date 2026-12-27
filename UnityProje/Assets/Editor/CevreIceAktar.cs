using UnityEditor;

/// <summary>Cevre_*.fbx ice aktarma ayarlari (genel ayarlar IceAktar'da; burada yalniz farklar).</summary>
public class CevreIceAktar : AssetPostprocessor
{
    public override int GetPostprocessOrder() => 10;
    public override uint GetVersion() => 2;

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Modeller/Cevre_")) return;
        var m = (ModelImporter)assetImporter;
        bool doga = assetPath.EndsWith("Cevre_Doga.fbx");
        m.importTangents = doga ? ModelImporterTangents.None : ModelImporterTangents.CalculateMikk;
        m.importBlendShapes = false;
        m.animationType = ModelImporterAnimationType.None;
        m.importAnimation = false;
        m.indexFormat = ModelImporterIndexFormat.Auto;
        m.isReadable = true;
    }
}
