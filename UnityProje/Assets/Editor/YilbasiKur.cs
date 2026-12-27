using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Yilbasi varliklarini kurar: doku ayarlari, malzemeler, Yilbasi.fbx orguleri ve Resources/YilbasiVarlik.asset kutugu. VarlikKur.Varlik'tan sonra calistirilir.</summary>
public static class YilbasiKur
{
    const string K = "Assets/Uretilen/Yilbasi";
    /// <summary>Yuzey_A/N dizisindeki dilim sirasi.</summary>
    static readonly string[] Dilim = { "ykar", "ybuz", "ymum", "yportakal", "yyaprak", "yserit", "wool", "ysaman", "wood", "planks", "iron", "brass", "bark", "canvas", "rope", "ypirinc" };

    static void Doku(string ad, bool dizi, bool veri)
    {
        string y = $"{K}/{ad}.png";
        var t = (TextureImporter)AssetImporter.GetAtPath(y);
        if (!t) { Debug.LogError("YILBASI doku yok " + y); return; }
        t.textureType = TextureImporterType.Default;
        t.sRGBTexture = !veri;
        t.mipmapEnabled = true;
        t.anisoLevel = 8;
        t.filterMode = FilterMode.Trilinear;
        t.wrapMode = dizi ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.alphaIsTransparency = false;
        t.mipMapsPreserveCoverage = !dizi && !veri;
        t.alphaTestReferenceValue = .40f;
        var p = t.GetDefaultPlatformTextureSettings();
        p.maxTextureSize = 8192;
        p.format = TextureImporterFormat.Automatic;
        p.textureCompression = TextureImporterCompression.CompressedHQ;
        t.SetPlatformTextureSettings(p);
        var s = new TextureImporterSettings();
        t.ReadTextureSettings(s);
        s.textureShape = dizi ? TextureImporterShape.Texture2DArray : TextureImporterShape.Texture2D;
        if (dizi) { s.flipbookColumns = 4; s.flipbookRows = 4; }
        t.SetTextureSettings(s);
        t.SaveAndReimport();
    }

    static Material Mat(string ad, string golge, Action<Material> a)
    {
        string y = $"{K}/{ad}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(y);
        if (!m)
        {
            m = new Material(Shader.Find(golge));
            AssetDatabase.CreateAsset(m, y);
        }
        m.shader = Shader.Find(golge);
        m.enableInstancing = false;                               // SRP toplayici yeterli
        a(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture D(string ad) => AssetDatabase.LoadAssetAtPath<Texture>($"{K}/{ad}.png");

    /// <summary>FBX orgusunu tek kose akisina cevirir: uv1 = (dilim, isima, salinim); cam dali dilimi -1, parilti kareleri sonda.</summary>
    static Mesh Cevir(MeshFilter f, List<(Vector3 p, float boy, int tur)> isik, out int maske)
    {
        var m = f.sharedMesh;
        var mats = f.GetComponent<MeshRenderer>().sharedMaterials;
        var L = f.transform.localToWorldMatrix;
        L.SetColumn(3, new Vector4(0, 0, 0, 1));
        var M = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * L;            // modelin onu yerel +Z olur
        bool ters = M.determinant < 0;
        var v = m.vertices; var n = m.normals; var t = m.tangents; var c = m.colors; var uv = m.uv;
        var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var C = new List<Color32>(); var U = new List<Vector2>(); var U1 = new List<Vector3>();
        var ix = new[] { new List<int>(), new List<int>(), new List<int>() };
        for (int s = 0; s < m.subMeshCount; s++)
        {
            string ad = mats[s].name;
            int a = ad.IndexOf("__", StringComparison.Ordinal);
            string dl = a < 0 ? ad : ad.Substring(0, a);
            bool isi = a >= 0 && ad.Length > a + 2 && ad[a + 2] == 'i', dal = dl == "ydal";
            int k = dal ? -1 : Array.IndexOf(Dilim, dl);
            if (k < 0 && !dal) { Debug.LogError("YILBASI dilim yok " + ad); k = 0; }
            var h = new Dictionary<int, int>();
            var tr = m.GetTriangles(s);
            var hd = ix[dal ? 1 : 0];
            foreach (int q in tr)
            {
                if (!h.TryGetValue(q, out int y))
                {
                    h[q] = y = V.Count;
                    V.Add(M.MultiplyPoint3x4(v[q]));
                    N.Add(M.MultiplyVector(n[q]).normalized);
                    var w = t.Length > 0 ? t[q] : new Vector4(1, 0, 0, 1);
                    var e = M.MultiplyVector(w).normalized;
                    T.Add(new Vector4(e.x, e.y, e.z, ters ? -w.w : w.w));
                    C.Add(c.Length > 0 ? c[q] : Color.white);
                    U.Add(uv.Length > 0 ? uv[q] : Vector2.zero);
                    U1.Add(new Vector3(k, isi ? 1 : 0, 0));
                }
                hd.Add(y);
            }
        }
        if (ters)
            for (int g = 0; g < 2; g++)
                for (int i = 0; i < ix[g].Count; i += 3) (ix[g][i], ix[g][i + 1]) = (ix[g][i + 1], ix[g][i]);
        MumIsigi(V, N, C, U1, isik);
        float pay = 0;
        var rs = new System.Random(isik.Count * 31 + 7);
        void Kare(Vector3 p, float boy, int tur)
        {
            int o = V.Count;
            float r = 10 + (float)rs.NextDouble() * .98f;
            pay = Mathf.Max(pay, boy * .5f);
            for (int k = 0; k < 4; k++)
            {
                V.Add(p); N.Add(Vector3.up); T.Add(new Vector4(1, 0, 0, 1)); C.Add(Color.white);
                U.Add(new Vector2(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1));
                U1.Add(new Vector3(boy, tur, r));
            }
            ix[2].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }
        foreach (var (p, boy, tur) in isik)
        {
            if (tur == 0) { Kare(p, boy * .42f, 0); Kare(p + Vector3.up * boy * .12f, boy * 1.9f, 1); }
            else if (tur == 2) { Kare(p, boy, 2); Kare(p + Vector3.up * .1f, boy * .8f, 2); }
            else Kare(p, boy, tur);
        }
        var r2 = new Mesh { name = f.name, indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        r2.SetVertices(V); r2.SetNormals(N); r2.SetTangents(T); r2.SetColors(C); r2.SetUVs(0, U); r2.SetUVs(1, U1);
        maske = 0;
        for (int k = 0; k < 3; k++) if (ix[k].Count > 0) maske |= 1 << k;
        r2.subMeshCount = ix.Count(x => x.Count > 0);
        int z = 0;
        for (int k = 0; k < 3; k++) if (ix[k].Count > 0) r2.SetTriangles(ix[k], z++);
        r2.RecalculateBounds();
        var b = r2.bounds;
        b.Expand(pay * .6f);
        r2.bounds = b;
        return r2;
    }

    /// <summary>Mum ve fenerlerin yakin cevresini aydinlatmasini koselere pisirir: dalda renk.g, yuzeyde uv1.y = -miktar (gercek isik gerekmez).</summary>
    static void MumIsigi(List<Vector3> V, List<Vector3> N, List<Color32> C, List<Vector3> U1, List<(Vector3 p, float boy, int tur)> isik)
    {
        for (int i = 0; i < V.Count; i++)
        {
            float t = 0;
            foreach (var (p, boy, tur) in isik)
            {
                if (tur == 3) continue;
                float R = tur == 0 ? boy * 2.6f : tur == 1 ? boy * .75f : boy * 1.7f;
                var d = p - V[i];
                float q = d.sqrMagnitude / (R * R);
                if (q > 5) continue;
                t += Mathf.Exp(-q) * Mathf.Clamp01(.45f + .75f * Vector3.Dot(N[i], d.normalized)) * (tur == 2 ? .5f : tur == 1 ? .45f : 1);
            }
            t = Mathf.Min(1, t);
            var u = U1[i];
            if (u.x < 0) { var c = C[i]; c.g = (byte)(t * 255); c.r = (byte)(c.r * .4f); C[i] = c; }
            else if (u.y < .5f) { u.y = -t; U1[i] = u; }
        }
    }

    public static void Kur()
    {
        AssetDatabase.Refresh();
        Doku("Yuzey_A", true, false);
        Doku("Yuzey_N", true, true);
        Doku("Dal_A", false, false);
        Doku("Dal_N", false, true);
        string yol = "Assets/Resources/YilbasiVarlik.asset";
        var v = AssetDatabase.LoadAssetAtPath<YilbasiVarlik>(yol);
        if (!v)
        {
            v = ScriptableObject.CreateInstance<YilbasiVarlik>();
            AssetDatabase.CreateAsset(v, yol);
        }
        v.yuzey = Mat("Yuzey", "DS/YilbasiYuzey", m => { m.SetTexture("_AlbedoDizi", D("Yuzey_A")); m.SetTexture("_NormalDizi", D("Yuzey_N")); });
        v.dal = Mat("Dal", "DS/YilbasiDal", m => { m.SetTexture("_DalA", D("Dal_A")); m.SetTexture("_DalN", D("Dal_N")); });
        v.parilti = Mat("Parilti", "DS/YilbasiParilti", m => { });
        Orguler(v);
        KarTopu();
        EditorUtility.SetDirty(v);
        AssetDatabase.SaveAssets();
        Debug.Log($"VARLIK yilbasi tamam: {v.modeller.Count} model, {v.modeller.Sum(m => m.lod.Sum(x => x.vertexCount))} kose");
    }

    static void Orguler(YilbasiVarlik v)
    {
        var isik = new Dictionary<string, List<(Vector3, float, int)>>();
        foreach (var s in File.ReadAllLines(K + "/isiklar.txt"))
        {
            var p = s.Split(' ');
            if (p.Length < 6) continue;
            float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
            if (!isik.TryGetValue(p[0], out var l)) isik[p[0]] = l = new List<(Vector3, float, int)>();
            l.Add((new Vector3(-F(1), F(3), F(2) * -1), F(4), int.Parse(p[5])));
        }
        string mk = K + "/Orgu.asset";
        AssetDatabase.DeleteAsset(mk);
        Mesh ilk = null;
        v.modeller.Clear();
        var g = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modeller/Yilbasi.fbx"));
        g.transform.position = Vector3.zero;
        g.transform.rotation = Quaternion.identity;
        var hep = g.GetComponentsInChildren<MeshFilter>(true).ToDictionary(x => x.name);
        var bos = new List<(Vector3, float, int)>();
        foreach (var ad in hep.Keys.Where(a => !a.Contains("_LOD")).OrderBy(a => a, StringComparer.Ordinal))
        {
            var kay = isik.TryGetValue(ad, out var ia) ? ia : bos;
            var md = new YilbasiVarlik.Model { ad = ad, isik = kay.Select(x => new Vector4(x.Item1.x, x.Item1.y, x.Item1.z, x.Item2)).ToArray(), isikTur = kay.Select(x => x.Item3).ToArray() };
            var ms = new List<Mesh>();
            var mk2 = new List<int>();
            for (int l = 0; l < 3; l++)
            {
                string a = l == 0 ? ad : $"{ad}_LOD{l}";
                if (!hep.TryGetValue(a, out var f)) break;
                var m = Cevir(f, isik.TryGetValue(a, out var ib) ? ib : kay, out int ma);
                if (!ilk) { AssetDatabase.CreateAsset(m, mk); m.name = a; ilk = m; }
                else AssetDatabase.AddObjectToAsset(m, ilk);
                ms.Add(m);
                mk2.Add(ma);
            }
            md.lod = ms.ToArray();
            md.maske = mk2.ToArray();
            v.modeller.Add(md);
        }
        UnityEngine.Object.DestroyImmediate(g);
        var k = v.modeller.Find(m => m.ad == "kardan_sovalye");
        if (k != null) Debug.Log($"VARLIK yilbasi olcu kardan_sovalye {k.lod[0].bounds.size} en ust {k.lod[0].bounds.max.y:F2}");
    }

    /// <summary>Kar topu silah orgusu: karakter malzemesiyle (kumas dilimi, beyaz) Varliklar.silahlar'a eklenir.</summary>
    static void KarTopu()
    {
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
        var y = AssetDatabase.LoadAssetAtPath<YilbasiVarlik>("Assets/Resources/YilbasiVarlik.asset");
        var kay = y.Al("kar_topu");
        if (!v || kay == null) { Debug.LogError("YILBASI kar_topu eklenemedi"); return; }
        var m = UnityEngine.Object.Instantiate(kay.lod[0]);
        m.name = "kar_topu";
        int d = Array.IndexOf(VarlikKur.Kar, "cloth");
        var u = m.uv;
        for (int i = 0; i < u.Length; i++) u[i] = new Vector2(.5f + (u[i].x % 1) * .02f, .5f + (u[i].y % 1) * .02f);
        m.uv = u;
        // karakter malzemesinin uv2 duzeni: Karakter.shader (dilim/255, palet/255, salinim, bolge/255), eski Yuzey.shader (dilim, palet)
        float x = Palet.Anahtar.IndexOf('x');
        bool yeni = v.karakterMat && v.karakterMat.shader.name == "DS/Karakter";
        if (yeni) m.SetUVs(1, Enumerable.Repeat(new Vector4(d / 255f, x / 255f, 0, 0), m.vertexCount).ToList());
        else m.SetUVs(1, Enumerable.Repeat(new Vector2(d, x), m.vertexCount).ToList());
        Debug.Log($"VARLIK yilbasi kar_topu: karakter malzemesi {(v.karakterMat ? v.karakterMat.shader.name : "yok")}, uv2 {(yeni ? "yeni (4 bilesen)" : "eski (2 bilesen)")}");
        m.colors32 = m.colors32.Select(c => new Color32(255, 255, 255, c.a)).ToArray();
        string yol = K + "/KarTopu.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        v.silahlar.RemoveAll(a => a.ad == "kar_topu");
        v.silahlar.Add(new Varliklar.AdliMesh { ad = "kar_topu", mesh = m });
        EditorUtility.SetDirty(v);
    }

    /// <summary>Uc yilbasi golgelendiricisini derler ve hatalari yazar (Ortak.hlsl degisince calistir; ekran karti gerekir: GFX=1).</summary>
    public static void GolgeDenetle()
    {
        foreach (string a in new[] { "DS/YilbasiYuzey", "DS/YilbasiDal", "DS/YilbasiParilti" })
        {
            var s = Shader.Find(a);
            var m = new Material(s);
            for (int i = 0; i < m.passCount; i++) ShaderUtil.CompilePass(m, i, true);
            var h = ShaderUtil.GetShaderMessages(s).Where(x => x.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();
            Debug.Log($"TEST golgelendirici {a}: {m.passCount} gecis, {h.Length} hata");
            foreach (var x in h.Take(4)) Debug.Log($"TEST golgelendirici hata {x.file}:{x.line} {x.message}");
        }
    }

    /// <summary>Kurulum + Windows derlemesi (test icin).</summary>
    public static void KurVeDerle() { Kur(); Derle.Win(); }
    public static void YalnizDerle() { Derle.Win(); }
}
