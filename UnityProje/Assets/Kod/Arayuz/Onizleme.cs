using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Canli karakter onizlemesi (menu, sefer kurulumu, envanter) ve arka plan askerleri.</summary>
public class Onizleme : MonoBehaviour
{
    GameObject g, at;
    Animator an;
    float faz, don;
    public float hedefDon = 200;
    /// <summary>Karakterin yanindaki ati gosterir (envanterde atsiz istenebilir).</summary>
    public bool atGoster = true;
    /// <summary>Atin karaktere gore yeri.</summary>
    public Vector3 atYer = new Vector3(1.55f, 0, -1.5f);
    public float atDon = 252;
    readonly List<Animator> fig = new List<Animator>();
    readonly List<GameObject> figG = new List<GameObject>();
    static readonly int pF = Animator.StringToHash("Faz");

    public static void Tak(Transform[] kem, SilahT t, string kemik, Transform govde)
    {
        var m = Varliklar.I.Silah(t.mesh);
        if (!m) return;
        var o = new GameObject(t.id);
        o.layer = govde.gameObject.layer;
        o.transform.SetParent(System.Array.Find(kem, k => k.name == kemik), false);
        if (m.blendShapeCount > 0)
        {
            var s = o.AddComponent<SkinnedMeshRenderer>();
            s.sharedMesh = m;
            s.sharedMaterial = Varliklar.I.karakterMat;
            s.localBounds = m.bounds;
            return;
        }
        o.AddComponent<MeshFilter>().sharedMesh = m;
        o.AddComponent<MeshRenderer>().sharedMaterial = Varliklar.I.karakterMat;
    }

    static string Durus(SilahT t, bool kl) => t.tip switch
    {
        SilahTip.CiftEl => "D_k2", SilahTip.Mizrak => "D_mz", SilahTip.Kargi => "D_snc", SilahTip.Yay => "D_yay", SilahTip.Arbalet => "D_arb", SilahTip.Sancak => "D_snc", _ => kl ? "D_kk" : "D_k1"
    };

    static void Katman(GameObject o, int k) { foreach (var t in o.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = k; }

    /// <summary>Donanimi giydirilmis karakteri kurar. elde: hangi silah elde (kalkanlar sayilmaz). s: kumas renkleri bu sancaktan.</summary>
    public void Goster(DonanimSecimi d, int kr, int elde, Sancak s = null)
    {
        if (g) Destroy(g);
        if (at) Destroy(at);
        var v = Varliklar.I;
        var b = Tanimlar.Birim(kr, Sinif.Komutan);
        g = new GameObject("Kahraman") { layer = gameObject.layer };
        g.transform.SetParent(transform, false);
        g.transform.localRotation = Quaternion.Euler(0, don, 0);
        var pal = KarakterRenk.Uygula(KarakterKur.BirimPalet(kr, 4), d, s);
        var m = KarakterKur.Al(v.insan, d.Parcalar(b), pal);
        KarakterKur.Kur(v.insanIskelet, m, g.transform, out an, out var kem);
        var l = d.silahlar.Select(Tanimlar.Silah).Where(t => t != null).ToList();
        var kl = l.Find(t => t.tip == SilahTip.Kalkan);
        var sl = l.Where(t => t.tip != SilahTip.Kalkan).ToList();
        var e = sl.Count > 0 ? sl[Mathf.Clamp(elde, 0, sl.Count - 1)] : Tanimlar.Silah("yumruk");
        Tak(kem, e, e.tip == SilahTip.Yay ? "item.L" : "item.R", g.transform);
        bool kt = kl != null && !e.IkiEl;
        if (kt) Tak(kem, kl, "item.L", g.transform);
        an.Play(Durus(e, kt), 1, 0);
        an.SetLayerWeight(1, 1);
        an.SetLayerWeight(2, 1);
        an.updateMode = AnimatorUpdateMode.UnscaledTime;
        var bt = atGoster ? Tanimlar.Binek(d.binek) : null;
        if (bt != null)
        {
            at = new GameObject("At");
            at.transform.SetParent(transform, false);
            at.transform.localPosition = atYer;
            at.transform.localRotation = Quaternion.Euler(0, atDon, 0);
            var ap = KarakterKur.AtPalet(kr, 3);
            if (s != null) { ap.a = SancakUret.Renk(s.renkA); ap.b = SancakUret.Renk(s.renkB); }
            KarakterKur.Kur(v.atIskelet, KarakterKur.Al(v.at, bt.parca, ap), at.transform, out var aa, out _);
            aa.updateMode = AnimatorUpdateMode.UnscaledTime;
            aa.Play("at_dur");
            Katman(at, gameObject.layer);
        }
        Katman(g, gameObject.layer);
    }

    /// <summary>Arka plandaki bekleyen askerler; s verilirse sancaktarin bezi o tasarimdan.</summary>
    public void Arka(int kr, HaritaBilgi h, Sancak s = null)
    {
        foreach (var x in figG) Destroy(x);
        figG.Clear();
        fig.Clear();
        var v = Varliklar.I;
        for (int i = 0; i < h.icYuva.Length; i++)
        {
            var sn = (Sinif)new[] { 1, 2, 0, 3, 6, 1, 2, 3 }[i % 8];
            var b = Tanimlar.Birim(kr, sn);
            int t = i * 11 + 5;
            var o = new GameObject("fig");
            o.transform.SetPositionAndRotation(h.icYuva[i].position, h.icYuva[i].rotation);
            var pal = KarakterKur.BirimPalet(kr, t);
            if (s != null) { pal.a = SancakUret.Renk(s.renkA); pal.b = SancakUret.Renk(s.renkB); }
            var m = KarakterKur.Al(v.insan, KarakterKur.BirimParcalari(b, t), pal);
            KarakterKur.Kur(v.insanIskelet, m, o.transform, out var a, out var k);
            var sl = b.silah[t % b.silah.Length].Select(Tanimlar.Silah).ToList();
            var e = sl[0];
            Tak(k, e, e.tip == SilahTip.Yay ? "item.L" : "item.R", o.transform);
            if (e.tip == SilahTip.Sancak) SancakUret.Bez(s ?? SancakTasarim.Kultur(kr), 1.25f, 1.7f, System.Array.Find(k, x => x.name == "item.R")).transform.localPosition = new Vector3(0, 2.22f, 0);
            var kl = sl.Find(x => x.tip == SilahTip.Kalkan);
            if (kl != null && !e.IkiEl) Tak(k, kl, "item.L", o.transform);
            a.Play(Durus(e, kl != null && !e.IkiEl), 1, 0);
            a.SetLayerWeight(1, 1);
            a.SetLayerWeight(2, 1);
            a.SetFloat(pF, i * .13f);
            fig.Add(a);
            figG.Add(o);
        }
    }

    void Update()
    {
        faz = Mathf.Repeat(faz + Time.unscaledDeltaTime * .28f, 1);
        if (an) an.SetFloat(pF, faz);
        for (int i = 0; i < fig.Count; i++) if (fig[i]) fig[i].SetFloat(pF, Mathf.Repeat(faz + i * .17f, 1));
        don = Mathf.LerpAngle(don, hedefDon, Time.unscaledDeltaTime * 5);
        if (g) g.transform.localRotation = Quaternion.Euler(0, don, 0);
    }
}
