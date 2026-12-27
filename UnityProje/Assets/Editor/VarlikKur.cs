using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Blender ciktilarindan oyun varliklarini kurar: parca kutuphanesi, silahlar, cevre, malzemeler, URP ayarlari.</summary>
public static class VarlikKur
{
    public const string U = "Assets/Uretilen";
    /// <summary>Karakter doku dilimleri; sira Araclar/karakter_doku.py ve Shader/KarakterOrtak.hlsl ile aynidir.</summary>
    public static readonly string[] Kar = {
        "skin", "hair", "eye", "cloth", "wool", "gambeson", "leather", "studded", "mail", "plate", "hammered", "scale", "lamellar", "brass",
        "wood", "fur", "coat", "horn", "rope", "bannerA", "bannerB", "shieldA", "shieldA2", "shieldB", "shieldB2", "shieldA3", "patch", "strap",
        "bannerC", "shieldC", "shieldC2", "knit", "linen", "wolf", "steel" };
    public static readonly string[] Cev = { "stonewall", "stoneblock", "stonefloor", "cobble", "rooftile", "planks", "beam", "bark", "rock", "canvas", "thatch", "iron", "plaster", "rope", "bannerA", "bannerB" };
    static Vector2 Dilim(string mat, string[] dizi)
    {
        int i = mat.IndexOf("__"); string d = i < 0 ? mat : mat.Substring(0, i), r = i < 0 ? "x" : mat.Substring(i + 2, 1); int k = Array.IndexOf(dizi, d);
        if (k < 0 && dizi == Kar) k = Array.IndexOf(dizi, d == "iron" ? "hammered" : d == "bark" || d == "beam" || d == "planks" ? "wood" : d == "canvas" ? "cloth" : "cloth");
        if (k < 0) { Debug.LogError("Dilim yok: " + mat); k = 0; }
        return new Vector2(k, Mathf.Max(0, Palet.Anahtar.IndexOf(r[0])));
    }
    static void Klasor(string p) { if (!Directory.Exists(p)) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); } }
    static T Yaz<T>(T o, string yol) where T : UnityEngine.Object
    {
        var e = AssetDatabase.LoadAssetAtPath<T>(yol);
        if (e) { EditorUtility.CopySerialized(o, e); UnityEngine.Object.DestroyImmediate(o); EditorUtility.SetDirty(e); return e; }
        AssetDatabase.CreateAsset(o, yol); return o;
    }

    // ------------------------------------------------------------- URP
    public static void Ayar()
    {
        Klasor("Assets/Ayar"); PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "Demir Sancak"; PlayerSettings.productName = "Demir Sancak"; PlayerSettings.bundleVersion = "1.0"; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.gcIncremental = true; PlayerSettings.enableFrameTimingStats = false;
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Ayar/Cizici.asset");
        if (!rd)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, "Assets/Ayar/Cizici.asset"); var pp = typeof(PostProcessData).GetMethod("GetDefaultPostProcessData", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public); if (pp != null) rd.postProcessData = (PostProcessData)pp.Invoke(null, null);
            ResourceReloader.ReloadAllNullIn(rd, "Packages/com.unity.render-pipelines.universal");
            var tip = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion"); var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(tip); f.name = "SSAO"; AssetDatabase.AddObjectToAsset(f, rd); rd.rendererFeatures.Add(f);
            var so = new SerializedObject(f); void S(string n, Action<SerializedProperty> a) { var p = so.FindProperty("m_Settings." + n); if (p != null) a(p); else Debug.Log("SSAO alani yok " + n); }
            S("Intensity", p => p.floatValue = 1.6f); S("Radius", p => p.floatValue = .35f); S("DirectLightingStrength", p => p.floatValue = .15f); S("Falloff", p => p.floatValue = 90); S("Downsample", p => p.boolValue = true); S("Source", p => p.enumValueIndex = 1); so.ApplyModifiedPropertiesWithoutUndo();
            var s2 = new SerializedObject(rd); var map = s2.FindProperty("m_RendererFeatureMap"); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id); map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id; s2.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rd);
        }
        rd.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(rd);
        var ua = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Ayar/URP.asset"); if (!ua) { ua = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(ua, "Assets/Ayar/URP.asset"); }
        ua.supportsHDR = true; ua.msaaSampleCount = 4; ua.shadowDistance = 130; ua.shadowCascadeCount = 4; ua.cascade4Split = new Vector3(.07f, .19f, .46f); ua.mainLightShadowmapResolution = 4096; ua.supportsCameraDepthTexture = true; ua.supportsCameraOpaqueTexture = false; ua.shadowDepthBias = 1.1f; ua.shadowNormalBias = .7f; ua.useSRPBatcher = true; ua.colorGradingMode = ColorGradingMode.HighDynamicRange; ua.maxAdditionalLightsCount = 4;
        var us = new SerializedObject(ua); void B(string n, bool v) { var p = us.FindProperty(n); if (p != null) p.boolValue = v; else Debug.Log("URP alani yok " + n); } B("m_SoftShadowsSupported", true); B("m_MainLightShadowsSupported", true); B("m_AdditionalLightShadowsSupported", false); us.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(ua);
        PlayerSettings.meshDeformation = MeshDeformation.GPUBatched; GraphicsSettings.defaultRenderPipeline = ua; string[] adlar = QualitySettings.names; for (int i = 0; i < adlar.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = ua; QualitySettings.vSyncCount = 1; QualitySettings.lodBias = 2; QualitySettings.skinWeights = SkinWeights.FourBones; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.shadowDistance = 130; }
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var ly = tm.FindProperty("layers"); foreach (var (k, a) in new[] { (8, "Zemin"), (9, "Engel"), (10, "Ceset"), (11, "Esya"), (12, "Onizleme") }) ly.GetArrayElementAtIndex(k).stringValue = a; tm.ApplyModifiedPropertiesWithoutUndo();
        Physics.defaultSolverIterations = 6; Physics.gravity = new Vector3(0, -9.81f, 0); for (int i = 0; i < 32; i++) { Physics.IgnoreLayerCollision(10, i, !(i == 8 || i == 9 || i == 0)); Physics.IgnoreLayerCollision(11, i, !(i == 8 || i == 9 || i == 0 || i == 11)); }
        Time.fixedDeltaTime = 1f / 50; AssetDatabase.SaveAssets(); Debug.Log("AYAR tamam");
    }

    // ------------------------------------------------------------- modeller
    static Mesh Birlestir(Mesh m, Material[] mats, string[] dizi, Matrix4x4 M, string ad)
    {
        var ek = dizi == Kar ? m.uv2 : null;
        var E = new List<Vector4>();
        var r = new Mesh { name = ad, indexFormat = m.vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; int n = m.vertexCount; var v = m.vertices; var no = m.normals; var t = m.tangents; var c = m.colors; var uv = m.uv;
        // ayni kose birden cok altorgu tarafindan kullanilirsa cogalt
        var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var C = new List<Color>(); var U0 = new List<Vector2>(); var U1 = new List<Vector2>(); var I = new List<int>(); var kay = new List<int>(); bool ters = M.determinant < 0;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var d = Dilim(mats[s].name, dizi); var h = new Dictionary<int, int>(); var ix = m.GetTriangles(s);
            for (int i = 0; i < ix.Length; i++)
            {
                int k = ix[i]; if (!h.TryGetValue(k, out int y)) { y = V.Count; h[k] = y; kay.Add(k); V.Add(M.MultiplyPoint3x4(v[k])); N.Add(M.MultiplyVector(no[k]).normalized); var q = t.Length > 0 ? t[k] : new Vector4(1, 0, 0, 1); var w = M.MultiplyVector(q).normalized; T.Add(new Vector4(w.x, w.y, w.z, ters ? -q.w : q.w)); C.Add(c.Length > 0 ? c[k] : Color.white); U0.Add(uv.Length > 0 ? uv[k] : Vector2.zero); U1.Add(d); if (dizi == Kar) { var z = ek.Length > 0 ? ek[k] : Vector2.zero; E.Add(new Vector4(d.x / 255, d.y / 255, z.x, Mathf.Round(z.y * 255) / 255)); } }
                I.Add(y);
            }
        }
        if (ters) for (int i = 0; i < I.Count; i += 3) (I[i], I[i + 1]) = (I[i + 1], I[i]);
        r.SetVertices(V); r.SetNormals(N); r.SetTangents(T); r.SetColors(C); r.SetUVs(0, U0); if (dizi == Kar) r.SetUVs(1, E); else r.SetUVs(1, U1); r.SetTriangles(I, 0); r.RecalculateBounds(); son = kay; return r;
    }
    static List<int> son;
    /// <summary>"gov_levha_LOD2" -> "gov_levha", 2</summary>
    static string KademeAyir(string ad, out int l)
    {
        int i = ad.LastIndexOf("_LOD", StringComparison.Ordinal);
        l = i < 0 ? 0 : ad[ad.Length - 1] - '0';
        return i < 0 ? ad : ad.Substring(0, i);
    }
    static ParcaKutuphanesi Kutuphane(string fbx, string yol, string isk, out GameObject prefab)
    {
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var g = (GameObject)UnityEngine.Object.Instantiate(kaynak); g.name = kaynak.name; g.transform.position = Vector3.zero;
        var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>(true); Transform kok = g.GetComponentsInChildren<Transform>(true).First(x => x.name == "root"); var kem = kok.GetComponentsInChildren<Transform>(true).ToList();
        var lib = ScriptableObject.CreateInstance<ParcaKutuphanesi>(); lib.kemikler = kem.Select(k => k.name).ToArray(); var s0 = smr[0].transform; lib.bindpose = kem.Select(k => k.worldToLocalMatrix * s0.localToWorldMatrix).ToArray();
        Debug.Log($"RIG {fbx} kokler: {g.transform.rotation.eulerAngles} smr:{s0.rotation.eulerAngles} root:{kok.rotation.eulerAngles} yol:{AnimationUtility.CalculateTransformPath(kok, g.transform)}");
        AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(lib, yol); float enb = 0; var grup = new SortedDictionary<string, Mesh[]>(StringComparer.Ordinal);
        foreach (var s in smr)
        {
            string ad = KademeAyir(s.name, out int l);
            var m = s.sharedMesh; var r = Birlestir(m, s.sharedMaterials, Kar, s0.worldToLocalMatrix * s.transform.localToWorldMatrix, ad + "_" + l); var es = s.bones.Select(b => kem.IndexOf(b)).ToArray(); var bw = m.boneWeights; var bp = m.bindposes;
            for (int i = 0; i < es.Length; i++) for (int q = 0; q < 16; q++) enb = Mathf.Max(enb, Mathf.Abs((bp[i] * s.transform.worldToLocalMatrix * s0.localToWorldMatrix)[q] - lib.bindpose[es[i]][q]));
            r.boneWeights = son.Select(k => { var b = bw[k]; b.boneIndex0 = es[b.boneIndex0]; b.boneIndex1 = es[b.boneIndex1]; b.boneIndex2 = es[b.boneIndex2]; b.boneIndex3 = es[b.boneIndex3]; return b; }).ToArray(); r.bindposes = lib.bindpose;
            if (!grup.TryGetValue(ad, out var d)) grup[ad] = d = new Mesh[KarakterKur.Kademe]; d[l] = r; AssetDatabase.AddObjectToAsset(r, lib);
        }
        foreach (var k in grup) { lib.parcalar.Add(new ParcaKutuphanesi.Parca { ad = k.Key, lod = k.Value }); }
        Debug.Log($"KUTUPHANE {yol}: {lib.parcalar.Count} parca, {kem.Count} kemik, bindpose fark {enb:F5}");
        foreach (var s in smr) UnityEngine.Object.DestroyImmediate(s.gameObject);
        // iskelet prefabi: Kok(kimlik) / Govde(180) / <fbx koku> / root ...
        foreach (var a in g.GetComponentsInChildren<Animator>()) UnityEngine.Object.DestroyImmediate(a);
        var kk = new GameObject(isk); var govde = new GameObject("Govde"); govde.transform.SetParent(kk.transform, false); govde.transform.localRotation = Quaternion.Euler(0, 180, 0); g.transform.SetParent(govde.transform, false); kok.parent.gameObject.AddComponent<Animator>();
        var orgu = new GameObject("Orgu"); orgu.transform.SetParent(kk.transform, false); var sr = orgu.AddComponent<SkinnedMeshRenderer>(); sr.bones = kem.ToArray(); sr.rootBone = kem.First(k => k.name == (isk == "InsanIskelet" ? "hips" : "body"));
        prefab = PrefabUtility.SaveAsPrefabAsset(kk, $"{U}/{isk}.prefab"); UnityEngine.Object.DestroyImmediate(kk); EditorUtility.SetDirty(lib); return lib;
    }
    static Color[] PaletUygula(Mesh m, Palet p) { var c = m.colors; var u = m.uv2; for (int i = 0; i < c.Length; i++) { var q = p.Al(Mathf.RoundToInt(u[i].y)); c[i] = new Color(c[i].r * q.r, c[i].g * q.g, c[i].b * q.b, c[i].a); } return c; }
    static Material Mat(string ad, string sh, Action<Material> a = null) { string y = $"{U}/Mat/{ad}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(y); if (!m) { m = new Material(Shader.Find(sh)); AssetDatabase.CreateAsset(m, y); } m.shader = Shader.Find(sh); m.enableInstancing = true; a?.Invoke(m); EditorUtility.SetDirty(m); return m; }
    public static void Varlik()
    {
        Klasor(U); Klasor(U + "/Mat"); Klasor(U + "/Orgu"); Klasor("Assets/Resources"); foreach (var a in new[] { "bark" }) { File.Copy($"../Blender/dokular/{a}_A.png", $"Assets/Dokular/Yaprak/{a}.png", true); }
        AssetDatabase.Refresh(); var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset"); if (!v) { v = ScriptableObject.CreateInstance<Varliklar>(); AssetDatabase.CreateAsset(v, "Assets/Resources/Varliklar.asset"); }
        Texture D(string p) { var t = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Dokular/" + p + ".png"); if (!t) Debug.LogError("doku yok " + p); return t; }
        void Diz(Material m, string k) { m.SetTexture("_AlbedoDizi", D(k + "_A")); m.SetTexture("_NormalDizi", D(k + "_N")); }
        v.karakterMat = Mat("Karakter", "DS/Karakter", m => { Diz(m, "Karakter"); m.SetColor("_Toz", new Color(.42f, .36f, .27f, 1)); }); v.cevreMat = Mat("Cevre", "DS/Yuzey", m => { Diz(m, "Cevre"); m.SetFloat("_Cull", 2); }); v.bayrakMat = Mat("Bayrak", "DS/Yuzey", m => { Diz(m, "Cevre"); m.SetFloat("_Dalga", 1); });
        v.otMat = Mat("Ot", "DS/Ot"); v.dumanMat = Mat("Duman", "DS/Parcacik"); v.isiltiMat = Mat("Isilti", "DS/Parcacik", m => { m.SetFloat("_Tur", 1); m.SetFloat("_Kaynak", 5); m.SetFloat("_Hedef", 1); }); v.halkaMat = Mat("Halka", "DS/Parcacik", m => { m.SetFloat("_Tur", 2); m.SetFloat("_ZT", 8); m.SetColor("_Ton", new Color(1f, .84f, .48f, .62f)); m.renderQueue = 3050; }); v.duzMat = Mat("Duz", "DS/Parcacik", m => m.SetFloat("_Tur", 3)); v.suMat = Mat("Su", "DS/Su"); v.yaziMat = Mat("YaziGolge", "TextMeshPro/Mobile/Distance Field", m => m.EnableKeyword("UNDERLAY_ON"));
        v.insan = Kutuphane("Assets/Modeller/Insan.fbx", U + "/InsanParcalari.asset", "InsanIskelet", out v.insanIskelet); v.at = Kutuphane("Assets/Modeller/At.fbx", U + "/AtParcalari.asset", "AtIskelet", out v.atIskelet);
        // silahlar -> esya kemigi uzayi
        v.silahlar.Clear(); var sg = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modeller/Silahlar.fbx")); var smk = $"{U}/Orgu/Silahlar.asset"; AssetDatabase.DeleteAsset(smk); Mesh ilk = null;
        foreach (var s in sg.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            int b = Array.FindIndex(s.bones, x => x.name == "item.R"); var M = s.sharedMesh.bindposes[b]; var r = Birlestir(s.sharedMesh, s.sharedMaterials, Kar, M, s.name); 
            if (s.sharedMesh.blendShapeCount > 0) { int kk = s.sharedMesh.blendShapeCount - 1, n = s.sharedMesh.vertexCount; var dv = new Vector3[n]; var dn = new Vector3[n]; var dt = new Vector3[n]; s.sharedMesh.GetBlendShapeFrameVertices(kk, 0, dv, dn, dt); r.AddBlendShapeFrame("Ger", 100, son.Select(k => M.MultiplyVector(dv[k])).ToArray(), son.Select(k => M.MultiplyVector(dn[k])).ToArray(), null); }
            if (!ilk) { AssetDatabase.CreateAsset(r, smk); ilk = r; } else AssetDatabase.AddObjectToAsset(r, ilk); { string sa = KademeAyir(s.name, out int sl); v.silahlar.Add(new Varliklar.AdliMesh { ad = sl == 0 ? sa : sa + "#" + sl, mesh = r }); } if (s.name == "kilic_a" || s.name == "balta_a" || s.name == "kalkan_a") Debug.Log($"SILAH {s.name} min {r.bounds.min} max {r.bounds.max}");
        }
        UnityEngine.Object.DestroyImmediate(sg);
        // cevre
        v.esyalar.Clear(); var emk = $"{U}/Orgu/Cevre.asset"; AssetDatabase.DeleteAsset(emk); ilk = null;
        foreach (var fb in new[] { "Kale", "Esya" })
        {
            var g = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Modeller/{fb}.fbx")); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                bool cift = f.sharedMesh && f.GetComponent<MeshRenderer>().sharedMaterials.Any(x => x.name.EndsWith("__a") || x.name.EndsWith("__b"));
                for (int k = 0; k < (cift ? 2 : 1); k++) { var L = f.transform.localToWorldMatrix; L.SetColumn(3, new Vector4(0, 0, 0, 1)); string adi = f.name + (cift ? (k == 0 ? "_A" : "_B") : ""); var r = Birlestir(f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials, Cev, L, adi); r.colors = PaletUygula(r, Palet.Krallik(k)); if (!ilk) { AssetDatabase.CreateAsset(r, emk); ilk = r; } else AssetDatabase.AddObjectToAsset(r, ilk); v.esyalar.Add(new Varliklar.AdliMesh { ad = adi, mesh = r }); }
            }
            UnityEngine.Object.DestroyImmediate(g);
        }
        // bitkiler
        v.bitkiler.Clear(); var bmk = $"{U}/Orgu/Doga.asset"; AssetDatabase.DeleteAsset(bmk); ilk = null; var dg = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modeller/Doga.fbx")); dg.transform.rotation = Quaternion.identity; var hep = dg.GetComponentsInChildren<MeshFilter>(true).ToDictionary(x => x.name);
        Material YM(string ad) { ad = ad.Split(' ')[0]; if (ad == "ot__t") return v.otMat; bool k = ad.StartsWith("bark"); return Mat("Y_" + ad, "DS/Yaprak", m => { m.SetTexture("_MainTex", D("Yaprak/" + (k ? "bark" : ad))); if (k) { m.SetFloat("_Kes", 0); m.SetFloat("_Gecirgen", 0); m.SetColor("_Ton", new Color(.95f, .88f, .82f)); } else m.SetColor("_Ton", ad == "f_pine" ? new Color(1.05f, 1.10f, 1f) : new Color(1.0f, 1.0f, .95f)); if (ad == "f_fern" || ad == "f_bush") m.SetFloat("_Salinim", .12f); }); }
        Mesh Dik(MeshFilter f) { var r = UnityEngine.Object.Instantiate(f.sharedMesh); r.name = f.name; var L = f.transform.localToWorldMatrix; L.SetColumn(3, new Vector4(0, 0, 0, 1)); r.vertices = r.vertices.Select(p => L.MultiplyPoint3x4(p)).ToArray(); r.normals = r.normals.Select(p => L.MultiplyVector(p).normalized).ToArray(); if (L.determinant < 0) for (int s = 0; s < r.subMeshCount; s++) { var t = r.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]); r.SetTriangles(t, s); } r.RecalculateBounds(); if (!ilk) { AssetDatabase.CreateAsset(r, bmk); ilk = r; } else AssetDatabase.AddObjectToAsset(r, ilk); return r; }
        foreach (var f in hep.Values.Where(x => !x.name.EndsWith("_LOD1")).OrderBy(x => x.name))
        {
            var b = new Varliklar.Bitki { ad = f.name, lod0 = Dik(f), mat0 = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => YM(m.name)).ToArray() }; if (hep.TryGetValue(f.name + "_LOD1", out var f1)) { b.lod1 = Dik(f1); b.mat1 = f1.GetComponent<MeshRenderer>().sharedMaterials.Select(m => YM(m.name)).ToArray(); }
            b.boy = b.lod0.bounds.max.y; string ip = $"Assets/Dokular/Yaprak/imp_{f.name}.png"; if (File.Exists(ip)) b.kart = Mat("K_" + f.name, "DS/Yaprak", m => { m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>(ip)); m.SetFloat("_Titre", 0); m.SetFloat("_Gecirgen", .12f); m.SetColor("_Ton", new Color(.62f, .66f, .56f)); m.SetFloat("_Kart", 1); }); v.bitkiler.Add(b);
        }
        UnityEngine.Object.DestroyImmediate(dg);
        var km = new Mesh { name = "Kart" }; var kv = new List<Vector3>(); var ku = new List<Vector2>(); var kn = new List<Vector3>(); var kc = new List<Color>(); var ki = new List<int>(); for (int q = 0; q < 2; q++) { var x = q == 0 ? Vector3.right : Vector3.forward; int o = kv.Count; foreach (var (a, h) in new[] { (-.5f, 0f), (.5f, 0f), (.5f, 1f), (-.5f, 1f) }) { kv.Add(x * a + Vector3.up * h); ku.Add(new Vector2(a + .5f, h)); kn.Add((Vector3.up * .45f + x * a * 1.4f + Vector3.Cross(x, Vector3.up) * .35f).normalized); kc.Add(new Color(h * h, 0, .5f, .55f + .45f * h)); } ki.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); } km.SetVertices(kv); km.SetUVs(0, ku); km.SetNormals(kn); km.SetColors(kc); km.SetTriangles(ki, 0); AssetDatabase.AddObjectToAsset(km, ilk); v.kartMesh = km;
        v.sesler.Clear(); foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Ses" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).GroupBy(c => c.name.Substring(0, c.name.LastIndexOf('_')))) v.sesler.Add(new Varliklar.AdliSes { ad = g.Key, klipler = g.OrderBy(c => c.name).ToArray() });
        EditorUtility.SetDirty(v); Spritelar();
        //.FindAssets("t:Sprite", new[] { "Assets/Arayuz" }).Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        EditorUtility.SetDirty(v); AssetDatabase.SaveAssets(); Debug.Log($"VARLIK tamam: {v.silahlar.Count} silah, {v.esyalar.Count} esya, {v.bitkiler.Count} bitki");
    }
    public static void Spritelar() { AssetDatabase.Refresh(); var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset"); v.spritelar = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Arayuz" }).Select(g => AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g))).ToList(); EditorUtility.SetDirty(v); AssetDatabase.SaveAssets(); }
    public static void Hepsi() { Ayar(); Varlik(); AnimKur.Kur(); }
}
