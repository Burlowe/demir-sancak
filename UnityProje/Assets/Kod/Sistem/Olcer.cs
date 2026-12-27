using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

/// <summary>Performans olcer: kare basina islemci (ana/cizim is parcacigi), ekran karti suresi ve cizim sayaclari. Gelistirme derlemesinde Unity isaretcilerini de kaydeder.</summary>
public class Olcer : MonoBehaviour
{
    readonly List<(string ad, ProfilerRecorder r, List<double> l, bool sure)> k = new List<(string, ProfilerRecorder, List<double>, bool)>(); readonly List<double> ana = new List<double>(), cizim = new List<double>(), gpu = new List<double>(), kare = new List<double>(); readonly FrameTiming[] ft = new FrameTiming[1]; int n;
    public static Olcer Baslat() { var o = new GameObject("Olcer").AddComponent<Olcer>(); return o; }
    void OnEnable()
    {
        void S(ProfilerCategory c, string ad) => k.Add((ad, ProfilerRecorder.StartNew(c, ad, 1), new List<double>(), false)); void T(ProfilerCategory c, string ad) => k.Add((ad, ProfilerRecorder.StartNew(c, ad, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame), new List<double>(), true));
        S(ProfilerCategory.Render, "Draw Calls Count"); S(ProfilerCategory.Render, "Batches Count"); S(ProfilerCategory.Render, "SetPass Calls Count"); S(ProfilerCategory.Render, "Triangles Count"); S(ProfilerCategory.Render, "Vertices Count"); S(ProfilerCategory.Render, "Shadow Casters Count"); S(ProfilerCategory.Render, "Visible Skinned Meshes Count");
        foreach (var a in new[] { "PreLateUpdate.DirectorUpdateAnimationBegin", "PreLateUpdate.DirectorUpdateAnimationEnd", "Animators.Update", "Animator.Update", "PostLateUpdate.UpdateAllSkinnedMeshes", "PostLateUpdate.UpdateAllRenderers", "MeshSkinning.Update", "FixedUpdate.PhysicsFixedUpdate", "Physics.Simulate", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "PostLateUpdate.FinishFrameRendering", "RenderPipelineManager.DoRenderLoop_Internal()", "PostLateUpdate.PlayerUpdateCanvases", "PostLateUpdate.PlayerEmitCanvasGeometry", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForGfxCommandsFromMainThread", "GC.Collect", "MainLightShadow", "DrawOpaqueObjects", "ParticleSystem.Update" }) T(ProfilerCategory.Internal, a);
    }
    void LateUpdate() { n++; FrameTimingManager.CaptureFrameTimings(); if (n < 90) return; kare.Add(Time.unscaledDeltaTime * 1000); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { ana.Add(ft[0].cpuMainThreadFrameTime); cizim.Add(ft[0].cpuRenderThreadFrameTime); gpu.Add(ft[0].gpuFrameTime); } foreach (var (_, r, l, s) in k) if (r.Valid) l.Add(s ? r.LastValue / 1e6 : r.LastValue); }
    static string O(List<double> l, string f = "F2") { if (l.Count == 0) return "-"; var q = l.OrderBy(x => x).ToList(); return $"ort {q.Average().ToString(f)} %95 {q[(int)(q.Count * .95)].ToString(f)} %99 {q[(int)(q.Count * .99)].ToString(f)}"; }
    public void Yaz() { Debug.Log($"TEST perf kare {O(kare)} | ana {O(ana)} | cizim {O(cizim)} | gpu {O(gpu)}"); foreach (var (ad, _, l, s) in k) if (l.Count > 0 && l.Max() > (s ? .02 : 0)) Debug.Log($"TEST perf {ad}: {O(l, s ? "F2" : "F0")}"); Debug.Log($"TEST perf mono {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20} MB, ayrilan {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, gfx {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB, gc {System.GC.CollectionCount(0)}"); }
    void OnDisable() { foreach (var (_, r, _, _) in k) r.Dispose(); }
}
