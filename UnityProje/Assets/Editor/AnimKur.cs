using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Animator Controller'lari, Blend Tree'leri ve maskeleri kurar.</summary>
public static class AnimKur
{
    static Dictionary<string, AnimationClip> K(string f) => AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToDictionary(c => c.name);
    static AvatarMask Maske(string yol, GameObject isk, System.Func<string, bool> ic)
    {
        var m = new AvatarMask(); var a = isk.GetComponentInChildren<Animator>().transform; var t = a.GetComponentsInChildren<Transform>(true); m.transformCount = t.Length; for (int i = 0; i < t.Length; i++) { string p = AnimationUtility.CalculateTransformPath(t[i], a); m.SetTransformPath(i, p); m.SetTransformActive(i, ic(p)); }
        AssetDatabase.DeleteAsset(yol); AssetDatabase.CreateAsset(m, yol); return m;
    }
    static AnimatorController C(string yol) { AssetDatabase.DeleteAsset(yol); return AnimatorController.CreateAnimatorControllerAtPath(yol); }
    public static void Kur()
    {
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset"); var k = K("Assets/Modeller/InsanAnim.fbx"); Debug.Log("KLIP insan " + k.Count + " ornek yol " + AnimationUtility.GetCurveBindings(k["yuru"]).Select(b => b.path).Distinct().Skip(3).First());
        string U = VarlikKur.U; var ust = Maske(U + "/UstGovde.mask", v.insanIskelet, p => p.Contains("spine")); var alt = Maske(U + "/AltGovde.mask", v.insanIskelet, p => (p.EndsWith("hips") || p.Contains("thigh")) && !p.Contains("spine"));
        var c = C(U + "/Insan.controller"); foreach (var p in new[] { "VX", "VZ", "Faz", "HizO", "AtkHiz", "Ger", "Siddet" }) c.AddParameter(p, AnimatorControllerParameterType.Float); var ps = c.parameters; foreach (var p in ps) if (p.name == "AtkHiz") p.defaultFloat = 1; c.parameters = ps;
        AnimatorState St(AnimatorStateMachine m, string ad, Motion mo, string faz = null, string hiz = null) { var s = m.AddState(ad); s.motion = mo; s.writeDefaultValues = false; if (faz != null) { s.timeParameterActive = true; s.timeParameter = faz; } if (hiz != null) { s.speedParameterActive = true; s.speedParameter = hiz; } return s; }
        BlendTree BT(string ad, BlendTreeType tip, string x, string y) { var b = new BlendTree { name = ad, blendType = tip, blendParameter = x, blendParameterY = y ?? x, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy }; AssetDatabase.AddObjectToAsset(b, c); return b; }
        var L0 = c.layers[0].stateMachine; var lo = BT("Hareket", BlendTreeType.FreeformCartesian2D, "VX", "VZ"); foreach (var (ad, x, z) in new[] { ("dur", 0f, 0f), ("yuru", 0, 1.5f), ("kos", 0, 4f), ("depar", 0, 6.4f), ("geri", 0, -1.4f), ("geri_kos", 0, -3f), ("sag", 1.4f, 0), ("sol", -1.4f, 0), ("sag_kos", 3f, 0), ("sol_kos", -3f, 0) }) lo.AddChild(k[ad], new Vector2(x, z)); L0.defaultState = St(L0, "Hareket", lo, "Faz");
        foreach (var a in new[] { "bin_dur", "bin_yuru", "bin_tiris", "bin_dortnal", "tirman", "it" }) St(L0, a, k[a], "Faz"); foreach (var a in new[] { "dus", "kalk", "sendele", "tekme", "zipla", "havada", "kon", "bin", "in", "mz_dur_sabit" }) St(L0, a, k[a]);
        c.AddLayer("Ust"); c.AddLayer("Alt"); c.AddLayer("Tepki"); var L = c.layers; var S1 = L[1].stateMachine; L[1].avatarMask = ust; L[1].defaultWeight = 1; L[2].avatarMask = alt; L[2].syncedLayerIndex = 1; L[2].syncedLayerAffectsTiming = false; L[2].defaultWeight = 0; L[3].avatarMask = ust; L[3].defaultWeight = 0;
        foreach (var d in new[] { "k1", "kk", "k2", "mz", "mk", "yay", "arb", "snc", "kar" }) { var b = BT("D_" + d, BlendTreeType.Simple1D, "HizO", null); b.AddChild(k["dur_" + d], 0); b.AddChild(k["kos_" + d], 1); var s = St(S1, "D_" + d, b, "Faz"); if (d == "k1") S1.defaultState = s; }
        St(S1, "Bos", null); foreach (var a in k.Keys.Where(a => a.EndsWith("_h") || a.EndsWith("_v")).OrderBy(a => a)) St(S1, a, k[a], null, "AtkHiz"); foreach (var a in k.Keys.Where(a => a.Contains("_sav_")).OrderBy(a => a)) St(S1, a, k[a]);
        St(S1, "yay_ger", k["yay_ger"], "Ger"); foreach (var a in new[] { "yay_birak", "yay_al", "arb_nisan", "arb_at", "arb_kur", "kargi_hucum", "sevinc", "sevinc2", "sevinc3", "nara", "emir", "sarsil", "bekle_omuz", "bekle_migfer", "bekle_bak", "hazir_kalkan", "hazir_nara" }) St(S1, a, k[a]);
        L[3].stateMachine.defaultState = St(L[3].stateMachine, "Bos", null); St(L[3].stateMachine, "sarsil", k["sarsil"]);
        foreach (var a in new[] { "vur_on", "vur_arka", "vur_sag", "vur_sol" })
        {
            // hafif ve agir darbe tek durumda, Siddet ile harmanlanir
            var b = BT("T_" + a, BlendTreeType.Simple1D, "Siddet", null);
            b.AddChild(k[a], 0);
            b.AddChild(k[a + "_agir"], 1);
            St(L[3].stateMachine, a, b);
        }
        foreach (var cs in S1.states) if (cs.state.motion) L[2].SetOverrideMotion(cs.state, cs.state.motion); c.layers = L; v.insanKontrol = c;
        // at
        k = K("Assets/Modeller/AtAnim.fbx"); c = C(U + "/At.controller"); c.AddParameter("Faz", AnimatorControllerParameterType.Float); L0 = c.layers[0].stateMachine; foreach (var a in new[] { "at_dur", "at_yuru", "at_tiris", "at_dortnal", "at_geri", "at_don" }) { var s = St(L0, a, k[a], a == "at_dur" ? null : "Faz"); if (a == "at_dur") L0.defaultState = s; } foreach (var a in new[] { "at_otla", "at_sahlan", "at_zipla", "at_vur", "at_dus" }) St(L0, a, k[a]); v.atKontrol = c;
        // prefablara bagla
        foreach (var (p, kc) in new[] { (v.insanIskelet, v.insanKontrol), (v.atIskelet, v.atKontrol) }) { string y = AssetDatabase.GetAssetPath(p); var g = PrefabUtility.LoadPrefabContents(y); var an = g.GetComponentInChildren<Animator>(); an.runtimeAnimatorController = kc; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; g.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = v.karakterMat; PrefabUtility.SaveAsPrefabAsset(g, y); PrefabUtility.UnloadPrefabContents(g); }
        EditorUtility.SetDirty(v); AssetDatabase.SaveAssets(); Debug.Log("ANIM tamam");
    }
}
