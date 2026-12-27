using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Batchmode'da (ekran karti acik) goruntu alarak varliklari dogrular.</summary>
public static class Gorsel
{
    public static void Cek(Camera c, string yol, int w = 1600, int h = 900)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; c.targetTexture = rt; var rq = new UniversalRenderPipeline.SingleCameraRequest { destination = rt }; for (int i = 0; i < 2; i++) { if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else c.Render(); }
        RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(yol)); File.WriteAllBytes(yol, t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Debug.Log("TEST resim " + yol);
    }
    public static Camera Sahne()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var l = new GameObject("G").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 2.2f; l.color = new Color(1, .94f, .84f); l.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(42, -35, 0); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.52f, .60f, .72f); RenderSettings.ambientEquatorColor = new Color(.45f, .46f, .46f); RenderSettings.ambientGroundColor = new Color(.24f, .22f, .18f); Shader.SetGlobalVector("_DS_Ruzgar", new Vector4(.8f, .6f, 1, 1));
        var sm = new Material(Shader.Find("DS/Gokyuzu")); sm.SetVector("_GunesYon", -l.transform.forward); RenderSettings.skybox = sm; RenderSettings.sun = l;
        var c = new GameObject("K").AddComponent<Camera>(); c.fieldOfView = 35; c.farClipPlane = 800; c.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; var z = GameObject.CreatePrimitive(PrimitiveType.Plane); z.transform.localScale = Vector3.one * 20; z.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.35f, .37f, .27f) }; DynamicGI.UpdateEnvironment(); return c;
    }
    public static void Asker(int kr, Sinif s, int toh, Vector3 p, float donus, string taban, float tt, string ust, float ut, float ger = 0)
    {
        var v = Varliklar.I; var b = Tanimlar.Birim(kr, s); var g = new GameObject(b.ad); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, donus, 0)); var m = KarakterKur.Al(v.insan, KarakterKur.BirimParcalari(b, toh), KarakterKur.BirimPalet(kr, toh)); KarakterKur.Kur(v.insanIskelet, m, g.transform, out var an, out var kem);
        an.SetFloat("Faz", tt); an.SetFloat("Ger", ger); an.Play(taban, 0, tt); an.Play(ust, 1, ut); an.SetLayerWeight(1, 1); an.SetLayerWeight(2, taban == "Hareket" ? 1 : 0); an.Update(0); an.Update(.001f);
        void Tak(string id, string kemik, float ge) { var t = Tanimlar.Silah(id); if (t == null) return; var k = System.Array.Find(kem, x => x.name == kemik); var q = new GameObject(id); q.transform.SetParent(k, false); var me = v.Silah(t.mesh); if (me.blendShapeCount > 0) { var sr = q.AddComponent<SkinnedMeshRenderer>(); sr.sharedMesh = me; sr.sharedMaterial = v.karakterMat; sr.SetBlendShapeWeight(0, ge * 100); } else { q.AddComponent<MeshFilter>().sharedMesh = me; q.AddComponent<MeshRenderer>().sharedMaterial = v.karakterMat; } KarakterKur.Boya(q.GetComponent<Renderer>(), (uint)KarakterKur.KimlikAl(m).palet); }
        var sl = b.silah[toh % b.silah.Length]; var t0 = Tanimlar.Silah(sl[0]); Tak(sl[0], t0.tip == SilahTip.Yay ? "item.L" : "item.R", ger); foreach (var x in sl) if (Tanimlar.Silah(x).tip == SilahTip.Kalkan && !t0.IkiEl) Tak(x, "item.L", 0);
        if (b.binek != null) { var ag = new GameObject("At"); ag.transform.SetPositionAndRotation(p, g.transform.rotation); var am = KarakterKur.Al(v.at, Tanimlar.Binek(b.binek).parca, KarakterKur.AtPalet(kr, toh)); KarakterKur.Kur(v.atIskelet, am, ag.transform, out var aa, out var ak); string gait = taban.Replace("bin_", "at_"); aa.SetFloat("Faz", tt); aa.Play(gait, 0, tt); aa.Update(0); aa.Update(.001f); var sd = System.Array.Find(ak, x => x.name == "saddle"); g.transform.position = sd.position - Vector3.up * .865f; }
    }
    public static void Dizilis()
    {
        var c = Sahne(); for (int kr = 0; kr < 2; kr++) { float x = -6.2f; foreach (Sinif s in System.Enum.GetValues(typeof(Sinif))) { bool atli = Tanimlar.Birim(kr, s).binek != null; string ust = s == Sinif.Okcu ? (kr == 0 ? "arb_nisan" : "yay_ger") : s == Sinif.AtliOkcu ? "yay_ger" : s == Sinif.Mizrakli ? "D_mz" : s == Sinif.Sancaktar ? "D_snc" : s == Sinif.Suvari ? "kargi_hucum" : "D_kk"; Asker(kr, s, 3 + (int)s * 7, new Vector3(x, 0, kr * 30), 180 + (atli ? 35 : 12), atli ? "bin_dortnal" : "Hareket", .3f, ust, 1, 1); x += atli ? 2.3f : 1.35f; } c.transform.position = new Vector3(.2f, 1.9f, kr * 30 - 13); c.transform.LookAt(new Vector3(.2f, 1.15f, kr * 30)); c.fieldOfView = 34; Cek(c, $"../Loglar/resim/dizilis{kr}.png", 1900, 800); }
        c.transform.position = new Vector3(-4.6f, 1.7f, 27.2f); c.transform.LookAt(new Vector3(-4.8f, 1.35f, 30)); c.fieldOfView = 30; Cek(c, "../Loglar/resim/yakin1.png", 1400, 900); c.transform.position = new Vector3(-4.6f, 1.7f, -2.8f); c.transform.LookAt(new Vector3(-4.8f, 1.35f, 0)); Cek(c, "../Loglar/resim/yakin0.png", 1400, 900);
    }
}
