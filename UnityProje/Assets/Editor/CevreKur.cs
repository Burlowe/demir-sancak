using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Cevre varliklarini kurar: doku dizileri, malzemeler, yapi/esya ve bitki orguleri, CevreSeti. VarlikKur.Varlik'ten sonra calisir ve onun V1 cevre listelerinin yerine gecer.</summary>
public static class CevreKur
{
    const string U = CevreDoku.U, MODEL = "Assets/Modeller/";
    public const string SET = U + "/CevreSeti.asset";
    /// <summary>Blender RENK_PAY (.92) ve golgelendiricideki kare alma icin karsilik.</summary>
    const float TON = 1f / (.92f * .92f);

    public static void Varlik()
    {
        Directory.CreateDirectory(U);
        AssetDatabase.Refresh();
        CevreDoku.Hepsi();
        var set = AssetDatabase.LoadAssetAtPath<CevreSeti>(SET);
        if (!set)
        {
            set = ScriptableObject.CreateInstance<CevreSeti>();
            AssetDatabase.CreateAsset(set, SET);
        }
        Malzemeler(set);
        Bitkiler(set);
        YardimciOrgu(set);
        EditorUtility.SetDirty(set);
        Yapilar(set);
        AssetDatabase.SaveAssets();
        Debug.Log($"CEVRE varlik tamam: {set.turler.Count} bitki turu");
    }

    // ------------------------------------------------------------------ malzeme
    static Material Mat(string ad, string sh, Action<Material> a = null)
    {
        string y = $"{U}/{ad}.mat";
        var s = Shader.Find(sh);
        if (!s) Debug.LogError("golgelendirici yok " + sh);
        var m = AssetDatabase.LoadAssetAtPath<Material>(y);
        if (!m)
        {
            m = new Material(s);
            AssetDatabase.CreateAsset(m, y);
        }
        m.shader = s;
        a?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Malzemeler(CevreSeti s)
    {
        s.gurultu2 = AssetDatabase.LoadAssetAtPath<Texture2D>(U + "/Gurultu2.asset");
        s.gurultu3 = AssetDatabase.LoadAssetAtPath<Texture3D>(U + "/Gurultu3.asset");
        s.bitki = Mat("Bitki", "DS/Bitki", m => m.SetTexture("_Dizi", CevreDoku.Yukle("Bitki")));
        s.kart = Mat("Kart", "DS/Kart", m =>
        {
            m.SetTexture("_KartA", CevreDoku.Yukle("Kart_A"));
            m.SetTexture("_KartN", CevreDoku.Yukle("Kart_N"));
        });
        s.cim = Mat("Cim", "DS/Cim");
        s.gok = Mat("Gok", "DS/Gokyuzu", m => m.SetTexture("_Gurultu", s.gurultu2));
        s.su = Mat("Su", "DS/Su");
        s.yagmur = Mat("Yagmur", "DS/Yagis", m => m.SetColor("_Renk", new Color(.72f, .78f, .86f, .30f)));
        s.karYagisi = Mat("KarYagisi", "DS/Yagis", m =>
        {
            m.SetFloat("_Kip", 1);
            m.SetColor("_Renk", new Color(1, 1, 1, .85f));
        });
        s.sicrama = Mat("Sicrama", "DS/Yagis", m =>
        {
            m.SetFloat("_Kip", 2);
            m.SetColor("_Renk", new Color(.85f, .90f, .95f, .45f));
        });
        s.arazi = Mat("Arazi", "DS/Arazi", AraziDoku);
        s.araziUzak = Mat("AraziUzak", "DS/AraziUzak", AraziDoku);
        s.kaya = Mat("Kaya", "DS/Yuzey", m =>
        {
            Yuzey(m);
            m.SetFloat("_UcYuz", 1 / 3.2f);
        });
        s.huzme = Mat("Huzme", "DS/Huzme");
        s.bulutPisir = Shader.Find("Hidden/DS/BulutPisir");
        s.ezme = Shader.Find("Hidden/DS/Ezme");
    }

    static void AraziDoku(Material m)
    {
        m.SetTexture("_KatmanA", CevreDoku.Yukle("Arazi_A"));
        m.SetTexture("_KatmanN", CevreDoku.Yukle("Arazi_M"));
    }

    static void Yuzey(Material m)
    {
        m.SetTexture("_AlbedoDizi", CevreDoku.Yukle("Yapi_A"));
        m.SetTexture("_NormalDizi", CevreDoku.Yukle("Yapi_M"));
        m.SetFloat("_Cull", 2);
        m.SetFloat("_Cevre", 1);
        m.SetFloat("_TasSon", CevreDoku.TAS_SON);
        m.SetColor("_Ton", new Color(TON, TON, TON, 1).gamma);
        m.enableInstancing = true;
    }

    // ------------------------------------------------------------------ bitkiler
    struct Ozellik { public Vector4 ayar; public Color ton; public bool golge; public float son; }

    static Ozellik Oz(string ad)
    {
        Ozellik o(float sal, float tit, float gec, float oyn, bool g, float son, Color? t = null) => new Ozellik { ayar = new Vector4(sal, tit, gec, oyn), ton = t ?? Color.white, golge = g, son = son };
        switch (ad.TrimEnd('0', '1', '2', '3'))
        {
            case "mese": return o(.32f, .045f, .75f, .36f, true, 0);
            case "kayin": return o(.34f, .045f, .85f, .34f, true, 0);
            case "hus": return o(.50f, .060f, .95f, .30f, true, 0);
            case "guz": return o(.32f, .050f, .85f, .45f, true, 0, new Color(.90f, .92f, .95f));
            case "ladin": return o(.26f, .018f, .35f, .30f, true, 0);
            case "cam": return o(.34f, .022f, .40f, .28f, true, 0);
            case "kuru": return o(.14f, .010f, .0f, .20f, true, 0);
            case "cali": return o(.16f, .030f, .75f, .35f, true, 95, new Color(1.2f, 1.2f, 1.1f));
            case "kizil": return o(.14f, .022f, .45f, .30f, true, 85);
            case "diken": return o(.10f, .012f, .0f, .25f, true, 80);
            case "egrelti": return o(.12f, .030f, .65f, .32f, false, 60, new Color(.88f, .80f, .84f));
            case "saz": return o(.38f, .030f, .55f, .25f, false, 80);
            case "basak": return o(.30f, .025f, .75f, .22f, false, 70);
            case "sorguc": return o(.34f, .025f, .80f, .30f, false, 65);
            case "uzunot": return o(.28f, .025f, .60f, .32f, false, 60, new Color(.92f, .86f, .80f));
            case "cakil": return o(0, 0, 0, .22f, false, 46);
            case "dalcik": return o(0, 0, 0, .2f, false, 42, new Color(1.5f, 1.45f, 1.4f));
            default: return o(.18f, .020f, .75f, .12f, false, 48);      // cicekler
        }
    }

    static void Bitkiler(CevreSeti set)
    {
        string yol = U + "/BitkiOrgu.asset";
        AssetDatabase.DeleteAsset(yol);
        set.turler.Clear();
        var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL + "Cevre_Doga.fbx");
        var g = (GameObject)UnityEngine.Object.Instantiate(kaynak);
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var hep = g.GetComponentsInChildren<MeshFilter>(true).ToDictionary(x => x.name);
        Mesh ilk = null;
        foreach (var f in hep.Values.Where(x => !x.name.Contains("_LOD")).OrderBy(x => x.name, StringComparer.Ordinal))
        {
            var o = Oz(f.name);
            var t = new CevreSeti.Tur { ad = f.name, ayar = o.ayar, ton = o.ton, golge = o.golge, son = o.son, kart = Array.IndexOf(CevreDoku.KART, f.name) };
            var l = new List<Mesh>();
            for (int i = 0; i < 3; i++)
            {
                if (!hep.TryGetValue(i == 0 ? f.name : $"{f.name}_LOD{i}", out var q)) break;
                var m = BitkiOrgu(q);
                if (!ilk)
                {
                    AssetDatabase.CreateAsset(m, yol);
                    ilk = m;
                }
                else AssetDatabase.AddObjectToAsset(m, ilk);
                l.Add(m);
            }
            t.lod = l.ToArray();
            var b = l[0].bounds;
            t.boy = b.max.y;
            t.yaricap = Mathf.Max(b.max.x, -b.min.x, Mathf.Max(b.max.z, -b.min.z));
            t.kartBoy = Mathf.Max(t.boy * 1.02f, t.yaricap * 2.04f);
            set.turler.Add(t);
        }
        UnityEngine.Object.DestroyImmediate(g);
    }

    /// <summary>Butun altorguleri birlestirir: uv.z = dilim, uv.w = opak (kabuk/tas).</summary>
    static Mesh BitkiOrgu(MeshFilter f)
    {
        var m = f.sharedMesh;
        var mat = f.GetComponent<MeshRenderer>().sharedMaterials;
        var L = f.transform.localToWorldMatrix;
        L.SetColumn(3, new Vector4(0, 0, 0, 1));
        bool ters = L.determinant < 0;
        var v = m.vertices;
        var n = m.normals;
        var c = m.colors;
        var u = m.uv;
        var V = new List<Vector3>();
        var N = new List<Vector3>();
        var C = new List<Color>();
        var W = new List<Vector4>();
        var I = new List<int>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            string ad = mat[s].name.Split(' ')[0].Split('.')[0];
            int d = Array.IndexOf(CevreDoku.BITKI, ad);
            if (d < 0) Debug.LogError("Bitki dilimi yok: " + ad);
            float opak = d < 4 ? 1 : 0;
            var h = new Dictionary<int, int>();
            var t = m.GetTriangles(s);
            for (int i = 0; i < t.Length; i++)
            {
                int k = t[i];
                if (!h.TryGetValue(k, out int y))
                {
                    h[k] = y = V.Count;
                    V.Add(L.MultiplyPoint3x4(v[k]));
                    N.Add(L.MultiplyVector(n[k]).normalized);
                    C.Add(c.Length > 0 ? c[k] : Color.white);
                    W.Add(new Vector4(u[k].x, u[k].y, d, opak));
                }
                I.Add(y);
            }
        }
        if (ters) for (int i = 0; i < I.Count; i += 3) (I[i], I[i + 1]) = (I[i + 1], I[i]);
        var r = new Mesh { name = f.name, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        r.SetVertices(V);
        r.SetNormals(N);
        r.SetColors(C);
        r.SetUVs(0, W);
        r.SetTriangles(I, 0);
        r.RecalculateBounds();
        return r;
    }

    // ------------------------------------------------------------------ yapilar ve esyalar
    static readonly string[] kaplama = { "_A", "_B", "_C", "_D" };

    /// <summary>Krallik kumas renkleri: Aldermark, Boran, Skarnvik, haydut (V2 sancak renkleri).</summary>
    static readonly (string a, string b)[] renk = { ("2B4580", "D6D8DC"), ("8C241F", "DEA645"), ("21543D", "DBDED1"), ("2A2522", "85382A") };

    static void Yapilar(CevreSeti set)
    {
        var v = AssetDatabase.LoadAssetAtPath<Varliklar>("Assets/Resources/Varliklar.asset");
        Yuzey(v.cevreMat);
        v.cevreMat.shader = Shader.Find("DS/Yuzey");
        EditorUtility.SetDirty(v.cevreMat);
        if (v.bayrakMat)
        {
            v.bayrakMat.SetTexture("_AlbedoDizi", CevreDoku.Yukle("Yapi_A"));
            v.bayrakMat.SetTexture("_NormalDizi", CevreDoku.Yukle("Yapi_M"));
            EditorUtility.SetDirty(v.bayrakMat);
        }
        v.suMat = set.su;
        string yol = U + "/YapiOrgu.asset";
        AssetDatabase.DeleteAsset(yol);
        v.esyalar.Clear();
        Mesh ilk = null;
        void Ekle(string ad, Mesh m)
        {
            m.name = ad;
            if (!ilk)
            {
                AssetDatabase.CreateAsset(m, yol);
                ilk = m;
            }
            else AssetDatabase.AddObjectToAsset(m, ilk);
            v.esyalar.Add(new Varliklar.AdliMesh { ad = ad, mesh = m });
        }
        foreach (var fb in new[] { "Cevre_Kale", "Cevre_Esya" })
        {
            var k = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL + fb + ".fbx");
            if (!k)
            {
                Debug.LogError("model yok " + fb);
                continue;
            }
            var g = (GameObject)UnityEngine.Object.Instantiate(k);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                var mats = f.GetComponent<MeshRenderer>().sharedMaterials;
                bool renkli = mats.Any(x => x.name.EndsWith("__a") || x.name.EndsWith("__b"));
                string lod = f.name.Contains("_LOD") ? f.name.Substring(f.name.IndexOf("_LOD", StringComparison.Ordinal)) : "";
                string ad = lod == "" ? f.name : f.name.Substring(0, f.name.Length - lod.Length);
                if (!renkli)
                {
                    Ekle(ad + lod, YapiOrgu(f, mats, 0));
                    continue;
                }
                for (int i = 0; i < 4; i++) Ekle(ad + kaplama[i] + lod, YapiOrgu(f, mats, i));
            }
            UnityEngine.Object.DestroyImmediate(g);
        }
        EditorUtility.SetDirty(v);
        Debug.Log($"CEVRE yapi: {v.esyalar.Count} orgu");
    }

    /// <summary>Koyu pencere cami (modeldeki .055,.055,.065 ve .06,.055,.06 renkleri): gece bir kismi yanar.</summary>
    static bool Cam(Color c) => c.r < .3f && c.g <= c.r + .004f && c.b >= c.r - .004f;

    static Color Renk(string mat, int kr)
    {
        int i = mat.IndexOf("__", StringComparison.Ordinal);
        char r = i < 0 ? 'x' : mat[i + 2];
        Color H(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.white;
        switch (r)
        {
            case 'a': return H(renk[kr].a);
            case 'b': return H(renk[kr].b);
            case 'n': return new Color(.90f, .84f, .73f);
            case 'w': return new Color(1, .97f, .92f);
            case 'd': return new Color(.88f, .87f, .86f);
            case 'm': return Color.white;
            case 'i': return new Color(.62f, .50f, .34f);      // isikli pencere: gece golgelendirici parlatir
            default: return Color.white;
        }
    }

    static Mesh YapiOrgu(MeshFilter f, Material[] mats, int kr)
    {
        var m = f.sharedMesh;
        var L = f.transform.localToWorldMatrix;
        L.SetColumn(3, new Vector4(0, 0, 0, 1));
        bool ters = L.determinant < 0;
        var v = m.vertices;
        var n = m.normals;
        var t = m.tangents;
        var c = m.colors;
        var u = m.uv;
        var V = new List<Vector3>();
        var N = new List<Vector3>();
        var T = new List<Vector4>();
        var C = new List<Color>();
        var U0 = new List<Vector2>();
        var U1 = new List<Vector2>();
        var I = new List<int>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            string ad = mats[s].name.Split(' ')[0].Split('.')[0];
            int i0 = ad.IndexOf("__", StringComparison.Ordinal);
            int d = Array.IndexOf(CevreDoku.YAPI, i0 < 0 ? ad : ad.Substring(0, i0));
            if (d < 0)
            {
                Debug.LogError("Yapi dilimi yok: " + ad);
                d = 0;
            }
            var r = Renk(ad, kr);
            var h = new Dictionary<int, int>();
            var q = m.GetTriangles(s);
            bool camYanar = false;
            int cam = 0;            // pencere sirasi: her cam 12 ucgenlik bir kutudur
            for (int i = 0; i < q.Length; i++)
            {
                int k = q[i];
                bool camMi = ad == "iron__d" && c.Length > 0 && Cam(c[k]);
                if (camMi && cam++ % 36 == 0)
                {
                    // alcak kutular pencere degildir (baca agzi)
                    float alt = float.MaxValue, ust = float.MinValue;
                    for (int j = i; j < Mathf.Min(i + 36, q.Length); j++)
                    {
                        float y0 = L.MultiplyPoint3x4(v[q[j]]).y;
                        alt = Mathf.Min(alt, y0);
                        ust = Mathf.Max(ust, y0);
                    }
                    camYanar = ust - alt > .4f;
                }
                if (!h.TryGetValue(k, out int y))
                {
                    h[k] = y = V.Count;
                    V.Add(L.MultiplyPoint3x4(v[k]));
                    N.Add(L.MultiplyVector(n[k]).normalized);
                    var w = t.Length > 0 ? t[k] : new Vector4(1, 0, 0, 1);
                    var wt = L.MultiplyVector(w).normalized;
                    T.Add(new Vector4(wt.x, wt.y, wt.z, ters ? -w.w : w.w));
                    var cc = c.Length > 0 ? c[k] : Color.white;
                    C.Add(new Color(cc.r * r.r, cc.g * r.g, cc.b * r.b, cc.a));
                    U0.Add(u.Length > 0 ? u[k] : Vector2.zero);
                    U1.Add(new Vector2(d, ad.EndsWith("__a") ? 1 : ad.EndsWith("__b") ? 2 : ad.EndsWith("__i") ? 3 : camMi && camYanar ? 4 + Mathf.Repeat((cam - 1) / 36 * .618f + .31f, 1) * .9f : 0));
                }
                I.Add(y);
            }
        }
        if (ters) for (int i = 0; i < I.Count; i += 3) (I[i], I[i + 1]) = (I[i + 1], I[i]);
        var o = new Mesh { indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        o.SetVertices(V);
        o.SetNormals(N);
        o.SetTangents(T);
        o.SetColors(C);
        o.SetUVs(0, U0);
        o.SetUVs(1, U1);
        o.SetTriangles(I, 0);
        o.RecalculateBounds();
        return o;
    }

    // ------------------------------------------------------------------ yardimci orguler
    static void YardimciOrgu(CevreSeti set)
    {
        string yol = U + "/YardimciOrgu.asset";
        AssetDatabase.DeleteAsset(yol);
        var kart = new Mesh { name = "Kart" };
        kart.SetVertices(new[] { new Vector3(-.5f, 0, 0), new Vector3(.5f, 0, 0), new Vector3(-.5f, 1, 0), new Vector3(.5f, 1, 0) });
        kart.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
        kart.SetTriangles(new[] { 0, 1, 2, 2, 1, 3 }, 0);
        AssetDatabase.CreateAsset(kart, yol);
        set.kartMesh = kart;
        set.yagisMesh = Yagis(9000);
        AssetDatabase.AddObjectToAsset(set.yagisMesh, kart);
        set.cimMesh = new Mesh[4];
        for (int i = 0; i < 4; i++)
        {
            set.cimMesh[i] = CimOrgu.Uret(i);
            AssetDatabase.AddObjectToAsset(set.cimMesh[i], kart);
        }
        set.kirisDilim = Array.IndexOf(CevreDoku.YAPI, "beam");
    }

    static Mesh Yagis(int n)
    {
        var v = new Vector3[n * 4];
        var t = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            v[i * 4] = new Vector3(-1, 0, i + 1);
            v[i * 4 + 1] = new Vector3(1, 0, i + 1);
            v[i * 4 + 2] = new Vector3(-1, 1, i + 1);
            v[i * 4 + 3] = new Vector3(1, 1, i + 1);
            int o = i * 6, k = i * 4;
            t[o] = k; t[o + 1] = k + 1; t[o + 2] = k + 2; t[o + 3] = k + 2; t[o + 4] = k + 1; t[o + 5] = k + 3;
        }
        var m = new Mesh { name = "Yagis", indexFormat = IndexFormat.UInt32 };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 100);
        return m;
    }
}
