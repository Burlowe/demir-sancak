using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Sefer haritasi sahnesini kurar: Unity.exe -executeMethod DunyaKur.Tam
/// Girdi: Minyatur.fbx + minyatur_nokta.json (Blender), Uretilen/Dunya/Doku, DunyaUret. Cikti: Uretilen/Dunya, Sahneler/Dunya.unity.
/// </summary>
public static partial class DunyaKur
{
    const string D = "Assets/Uretilen/Dunya/", SAHNE = "Assets/Sahneler/Dunya.unity";
    static DunyaVeri veri;

    public static void Tam()
    {
        Directory.CreateDirectory(D + "Mat");
        VeriAl();
        OrguAl();
        KesifYerleri();
        AraziPisir();
        KesifOturt();
        veri.bolge = DunyaSinir.BolgeHesapla();
        SerpintiKur();
        AssetDatabase.Refresh();
        DokulariBagla();
        Malzemeler();
        SahneYap();
        EditorUtility.SetDirty(veri);
        AssetDatabase.SaveAssets();
        Debug.Log("DUNYA tamam");
    }

    /// <summary>Yalniz malzeme ve sahneyi yeniler (arazi pisirmeden).</summary>
    public static void Hizli()
    {
        VeriAl();
        OrguAl();
        DokulariBagla();
        Malzemeler();
        SahneYap();
        EditorUtility.SetDirty(veri);
        AssetDatabase.SaveAssets();
        Debug.Log("DUNYA hizli tamam");
    }

    /// <summary>Yalniz malzeme renkleri.</summary>
    public static void Renk()
    {
        VeriAl();
        DokulariBagla();
        Malzemeler();
        AssetDatabase.SaveAssets();
        Debug.Log("DUNYA renk tamam");
    }

    /// <summary>
    /// Yerlesimlerin yol, deniz ve nehir yonlerini Blender/minyatur_yerler.json dosyasina yazar (sehir kapilari yollara baksin diye).
    /// Yalniz DunyaUret'te yerlesim, yol ya da nehir degisirse gerekir; ardindan minyatur.blend guncellenip Minyatur.fbx olarak aktarilir ve DunyaKur.Tam calistirilir.
    /// </summary>
    public static void YerlerYaz()
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        var d = DunyaUret.I;
        var l = new List<string>();
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            var y = DunyaUret.Yerler[i];
            float R = y.tur == YerTur.Sehir ? 13 : 9;
            float Aci(Vector2 q) => Mathf.Atan2(q.y - y.p.y, q.x - y.p.x) * Mathf.Rad2Deg;
            var yol = new List<string>();
            foreach (var n in d.yollar)
                for (int e = 0; e < 2; e++)
                {
                    if ((n[e == 0 ? 0 : n.Count - 1] - y.p).magnitude > 1) continue;
                    for (int k = 0; k < n.Count; k++)
                    {
                        var q = n[e == 0 ? k : n.Count - 1 - k];
                        if ((q - y.p).magnitude <= R) continue;
                        yol.Add(Aci(q).ToString("F1", c));
                        break;
                    }
                }
            float du = 999, da = 0, nu = 999, na = 0;
            for (int g = 0; g < 360; g += 5)
                for (float r = 6; r < 90; r += 2)
                {
                    if (DunyaUret.Kara(y.p.x + r * Mathf.Cos(g * Mathf.Deg2Rad), y.p.y + r * Mathf.Sin(g * Mathf.Deg2Rad)) >= 0) continue;
                    if (r < du) { du = r; da = g; }
                    break;
                }
            foreach (var r in d.nehirler)
                foreach (var q in r)
                    if ((q - y.p).magnitude < nu) { nu = (q - y.p).magnitude; na = Aci(q); }
            l.Add(string.Format(c, " {{\"id\":{0},\"ad\":\"{1}\",\"tur\":{2},\"kr\":{3},\"devlet\":{4},\"x\":{5},\"y\":{6},\"yol\":[{7}],\"deniz\":[{8:F0},{9:F0}],\"nehir\":[{10:F0},{11:F0}]}}",
                i, y.ad, (int)y.tur, y.kultur, y.devlet, y.p.x, y.p.y, string.Join(",", yol), du, da, nu, na));
        }
        File.WriteAllText("../Blender/minyatur_yerler.json", "[\n" + string.Join(",\n", l) + "\n]\n");
        Debug.Log($"DUNYA yerler yazildi: {l.Count}");
    }

    static void VeriAl()
    {
        AssetDatabase.Refresh();
        string y = D + "DunyaVeri.asset";
        veri = AssetDatabase.LoadAssetAtPath<DunyaVeri>(y);
        if (veri) return;
        veri = ScriptableObject.CreateInstance<DunyaVeri>();
        AssetDatabase.CreateAsset(veri, y);
    }

    // ------------------------------------------------------------------ minyatur orguler
    [Serializable] class NoktaJ { public string ad; public float x, y, z, yon, boy; }

    static void OrguAl()
    {
        const string fbx = "Assets/Modeller/Minyatur.fbx";
        AssetDatabase.ImportAsset(fbx);
        var g = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var hep = g.GetComponentsInChildren<MeshFilter>(true);
        // eksen denetimi: Blender (3, 1) -> Unity (3, _, 1)
        var e = hep.First(f => f.name == "eksen");
        var c = Duz(e).MultiplyPoint3x4(e.sharedMesh.bounds.center);
        var M = Matrix4x4.Scale(new Vector3(Mathf.Sign(c.x), 1, Mathf.Sign(c.z)));
        if (Mathf.Abs(Mathf.Abs(c.x) - 3) > .05f || Mathf.Abs(Mathf.Abs(c.z) - 1) > .05f || M.determinant < 0) Debug.LogError("DUNYA eksen beklenmedik: " + c);
        var malz = e.GetComponent<MeshRenderer>().sharedMaterials;
        string yol = D + "Minyatur.asset";
        AssetDatabase.DeleteAsset(yol);
        Mesh ilk = null;
        veri.orguler.Clear();
        long uc = 0;
        foreach (var f in hep)
        {
            if (f.name == "eksen") continue;
            var m = Donustur(f.sharedMesh, M * Duz(f), f.name);
            uc += m.GetIndexCount(0) / 3;
            if (!ilk) { AssetDatabase.CreateAsset(m, yol); ilk = m; }
            else AssetDatabase.AddObjectToAsset(m, ilk);
            veri.orguler.Add(new DunyaVeri.AdliOrgu { ad = f.name, orgu = m });
        }
        UnityEngine.Object.DestroyImmediate(g);
        NoktalariAl();
        Debug.Log($"DUNYA {veri.orguler.Count} orgu, {uc} ucgen, {veri.noktalar.Count} nokta");
    }

    static Matrix4x4 Duz(MeshFilter f)
    {
        var L = f.transform.localToWorldMatrix;
        L.SetColumn(3, new Vector4(0, 0, 0, 1));
        return L;
    }

    static Mesh Donustur(Mesh m, Matrix4x4 M, string ad)
    {
        var r = new Mesh { name = ad, indexFormat = m.vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        var p = m.vertices;
        var n = m.normals;
        for (int i = 0; i < p.Length; i++)
        {
            p[i] = M.MultiplyPoint3x4(p[i]);
            n[i] = M.MultiplyVector(n[i]).normalized;
        }
        r.vertices = p;
        r.normals = n;
        r.colors = m.colors;
        r.uv = m.uv;
        r.uv2 = m.uv2;
        if (ad.StartsWith("f_")) { r.uv3 = m.uv3; r.uv4 = m.uv4; }
        var t = new List<int>();
        for (int s = 0; s < m.subMeshCount; s++) t.AddRange(m.GetTriangles(s));
        if (M.determinant < 0) for (int i = 0; i < t.Count; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]);
        r.SetTriangles(t, 0);
        r.RecalculateBounds();
        if (ad.StartsWith("f_")) { var b = r.bounds; b.Expand(1.5f); r.bounds = b; }
        r.UploadMeshData(false);
        return r;
    }

    static void NoktalariAl()
    {
        // JsonUtility sozluk okumaz: kucuk elle ayristirma
        string s = File.ReadAllText(D + "minyatur_nokta.json");
        veri.noktalar.Clear();
        int a = s.IndexOf("\"nokta\":{", StringComparison.Ordinal) + 9, b = s.IndexOf("},\"yaricap\"", a, StringComparison.Ordinal);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s.Substring(a, b - a), "\"([a-z_0-9]+)\":\\[(.*?)\\]"))
            foreach (System.Text.RegularExpressions.Match q in System.Text.RegularExpressions.Regex.Matches(m.Groups[2].Value, "\\{.*?\\}"))
            {
                var j = JsonUtility.FromJson<NoktaJ>(q.Value);
                veri.noktalar.Add(new DunyaVeri.Nokta { sahip = m.Groups[1].Value, ad = j.ad, p = new Vector3(j.x, j.z, j.y), yon = 90 - j.yon, boy = j.boy });
            }
        var yr = new float[DunyaUret.Yerler.Length];
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s, "\"yer_(\\d+)\":([0-9.]+)"))
            yr[int.Parse(m.Groups[1].Value)] = float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        veri.yaricap = yr;
    }

    // ------------------------------------------------------------------ kesif noktalari ve limanlar
    static readonly (string orgu, string ad, float x, float z, float r)[] Kesif = {
        ("taslar", "Dikili Taşlar", 296, 372, 3.4f), ("taslar", "Dev Halkası", 402, 262, 3.4f), ("yigin", "Geçit Taş Yığını", 398, 494, 1.6f), ("yigin", "Yolcu Yığını", 706, 512, 1.6f), ("yigin", "Kuzgun Yığını", 566, 610, 1.6f),
        ("ykule", "Yıkık Gözcü Kulesi", 470, 196, 2.6f), ("ykule", "Eski Sınır Kulesi", 636, 402, 2.6f), ("ykule", "Terk Edilmiş Kule", 144, 214, 2.6f), ("runtasi", "Rün Taşı", 338, 598, 1.2f), ("runtasi", "Atalar Taşı", 640, 640, 1.2f), ("runtasi", "Buz Rünü", 782, 622, 1.2f),
        ("balbal", "Kağan Kurganı", 806, 330, 4.4f), ("balbal", "Balballı Tepe", 690, 262, 4.4f), ("balbal", "Dokuz Er Kurganı", 902, 262, 4.4f), ("uluagac", "Dilek Ağacı", 366, 318, 2.4f), ("uluagac", "Ulu Karaağaç", 206, 384, 2.4f), ("uluagac", "Bozkır Çınarı", 782, 214, 2.4f) };

    static readonly (int yer, float yon)[] Limanlar = { (0, 180), (2, 205), (13, 260), (18, 95) };   // yerlesim, denize dogru yon

    static void KesifYerleri()
    {
        var d = DunyaUret.I;
        veri.kesif.Clear();
        patikaHedef.Clear();
        kesifYer.Clear();
        foreach (var k in Kesif)
        {
            // ilk uygun noktayi disa dogru ara
            Vector2 p = new Vector2(k.x, k.z), en = p;
            bool ok = false;
            for (float r = 0; r < 60 && !ok; r += 2)
                for (int a = 0; a < 16 && !ok; a++)
                {
                    var q = p + new Vector2(Mathf.Cos(a * Mathf.PI / 8), Mathf.Sin(a * Mathf.PI / 8)) * r;
                    if (KesifUygun(d, q, k.r)) { en = q; ok = true; }
                }
            if (!ok) { Debug.LogWarning("DUNYA kesif yeri yok " + k.ad); continue; }
            veri.kesif.Add(new DunyaVeri.Parca { orgu = k.orgu, ad = k.ad, p = new Vector3(en.x, 0, en.y), yon = Zar((int)en.x, (int)en.y, 3) * 360 });
            kesifYer.Add(new Vector4(en.x, 0, en.y, k.r));
            if (k.orgu == "taslar" || k.orgu == "uluagac") patikaHedef.Add(en);
        }
        // limanlar: yerlesimden denize yuru, kiyiyi bul
        foreach (var (yer, yon) in Limanlar)
        {
            Vector2 y = DunyaUret.Yerler[yer].p, u = new Vector2(Mathf.Cos(yon * Mathf.Deg2Rad), Mathf.Sin(yon * Mathf.Deg2Rad)), k = y;
            for (float r = 6; r < 180; r += .5f)
            {
                k = y + u * r;
                if (DunyaUret.Kara(k.x, k.y) < 0) break;
            }
            // kiyiya dik yon
            float e = 3;
            var n = new Vector2(DunyaUret.Kara(k.x - e, k.y) - DunyaUret.Kara(k.x + e, k.y), DunyaUret.Kara(k.x, k.y - e) - DunyaUret.Kara(k.x, k.y + e)).normalized;
            float aci = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg;
            var yan = new Vector2(n.y, -n.x);
            void E(string o, Vector2 p, float a, float ol = 1) => veri.kesif.Add(new DunyaVeri.Parca { orgu = o, p = new Vector3(p.x, 0, p.y), yon = a, olcek = ol });
            E("iskele", k - n * 1.4f, aci);
            E("iskele", k - n * 1.2f + yan * 4.6f, aci + 4, .85f);
            E("vinc", k - n * 2.3f + yan * 2.2f, aci);
            E(yer == 0 || yer == 13 ? "gemi_0" : "gemi_2", k + n * 4.0f - yan * 2.0f, aci + 180 + 6);
            E("kayik", k + n * 2.2f + yan * 2.2f, aci + 40);
            E("kayik", k + n * 1.6f + yan * 6.4f, aci - 60);
            E(yer == 0 || yer == 13 ? "evA" : "evC", k - n * 4.6f - yan * 2.2f, aci + 90);
            E(yer == 0 || yer == 13 ? "ambar" : "evC", k - n * 4.9f + yan * 5.4f, aci + 180);
            kesifYer.Add(new Vector4(k.x - n.x * 3, 0, k.y - n.y * 3, 6.5f));
            patikaHedef.Add(k - n * 2.6f);
        }
        // Batik Iskele kampinin yanindaki enkaz + Rosenbach su degirmeni
        Vector2 w = DunyaUret.Kamplar[4].p;
        for (int k = 0; k < 200 && DunyaUret.Kara(w.x, w.y) > .3f; k++) w.y -= .5f;
        veri.kesif.Add(new DunyaVeri.Parca { orgu = "enkaz", ad = "Batık Gemi", p = new Vector3(w.x + 2, 0, w.y), yon = 62 });
        kesifYer.Add(new Vector4(w.x + 2, 0, w.y, 3));
        SuDegirmeni();
    }

    /// <summary>Rosenbach'in su degirmeni: nehir kiyisinda, carki suya bakar.</summary>
    static void SuDegirmeni()
    {
        Vector2 y = DunyaUret.Yerler[10].p, en = y, yn = Vector2.up;
        float e = 1e9f, gen = 3;
        foreach (var r in DunyaUret.I.nehirler)
            for (int k = 1; k < r.Count - 1; k++)
            {
                float u = (r[k] - y).magnitude;
                if (u >= e) continue;
                e = u;
                en = r[k];
                yn = (r[k + 1] - r[k - 1]).normalized;
                gen = NehirGen(k / (float)(r.Count - 1)) * .80f;
            }
        var dik = new Vector2(yn.y, -yn.x);
        if (Vector2.Dot(dik, y - en) < 0) dik = -dik;
        var p = en + dik * (gen + .95f);
        veri.kesif.Add(new DunyaVeri.Parca { orgu = "sudeg", ad = "Su Değirmeni", p = new Vector3(p.x, 0, p.y), yon = Mathf.Atan2(-dik.x, -dik.y) * Mathf.Rad2Deg });
        kesifYer.Add(new Vector4(p.x, 0, p.y, 2.2f));
        patikaHedef.Add(p + dik * 1.6f);
    }

    static bool KesifUygun(DunyaUret d, Vector2 p, float r)
    {
        if (!d.Gecilir(p) || DunyaUret.Kara(p.x, p.y) < 10 || DunyaUret.Orman(p.x, p.y) > .22f) return false;
        for (int a = 0; a < 8; a++)
        {
            var q = p + new Vector2(Mathf.Cos(a * Mathf.PI / 4), Mathf.Sin(a * Mathf.PI / 4)) * (r + 2.5f);
            if (!d.Gecilir(q) || d.YolMu(q)) return false;
        }
        for (int s = 0; s < DunyaUret.Yerler.Length; s++) if ((DunyaUret.Yerler[s].p - p).magnitude < Yaricap(s) + 24) return false;
        foreach (var c in DunyaUret.Kamplar) if ((c.p - p).magnitude < 18) return false;
        return true;
    }

    /// <summary>Kesif parcalarini pismis araziye oturtur; kopruleri iki kiyi arasina kurar.</summary>
    static void KesifOturt()
    {
        foreach (var k in veri.kesif)
        {
            bool suda = k.orgu.StartsWith("gemi") || k.orgu == "kayik";
            k.p.y = suda ? 0 : k.orgu == "iskele" ? .12f : k.orgu == "enkaz" ? Al(yuk, k.p.x, k.p.z) - .05f : Al(yuk, k.p.x, k.p.z) - .04f;
        }
        veri.kopruler.Clear();
        foreach (var (p, yon) in DunyaUret.I.kopruler)
        {
            // kopruye en yakin yol ve su ustunde kalan parcasi
            List<Vector2> en = null;
            int ei = 0;
            float e = 1e9f;
            foreach (var (n, g) in yollar)
                if (g > .9f)
                    for (int i = 0; i < n.Count; i++)
                    {
                        float u = (n[i] - p).magnitude + Mathf.Max(0, Al(nehU, n[i].x, n[i].y)) * 2;
                        if (u < e) { e = u; en = n; ei = i; }
                    }
            int a = ei, b = ei;
            while (a > 0 && Al(nehU, en[a].x, en[a].y) < 1.5f) a--;
            while (b < en.Count - 1 && Al(nehU, en[b].x, en[b].y) < 1.5f) b++;
            Vector2 A = en[a], C = en[b], q = C - A;
            var o = (A + C) / 2;
            int kr = DunyaUret.Kuzey(o.x, o.y) > .5f ? 2 : DunyaUret.Bozkirlik(o.x, o.y) > .35f ? 1 : 0;
            veri.kopruler.Add(new DunyaVeri.Kopru { p = o, yon = Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg, yarim = q.magnitude / 2 + .5f, y = (Al(yuk, A.x, A.y) + Al(yuk, C.x, C.y)) / 2 - .06f, kr = kr });
            Debug.Log($"DUNYA kopru {o} yarim {q.magnitude / 2:F1} kr {kr}");
        }
        veri.gemiRota.Clear();
        Rota("gemi_0", new[] { V(40, 560), V(34, 430), V(38, 300), V(30, 190), V(60, 60), V(200, 36), V(330, 30), V(425, 62), V(540, 30), V(700, 26), V(880, 22), V(940, 8), V(700, 4), V(300, 6), V(60, 16), V(8, 120), V(6, 400), V(10, 545) });
        Rota("gemi_2", new[] { V(30, 620), V(90, 637), V(160, 643), V(200, 646), V(160, 640), V(90, 630), V(30, 600), V(16, 520), V(10, 590) });
        Rota("kayik", new[] { V(415, 70), V(440, 84), V(455, 66), V(435, 52) });
    }

    static Vector2 V(float x, float y) => new Vector2(x, y);

    static void Rota(string o, Vector2[] n)
    {
        for (int i = 0; i < n.Length; i++)
            for (int k = 0; k < 60 && DunyaUret.Kara(n[i].x, n[i].y) > -7; k++)
            {
                var p = n[i];
                n[i] += new Vector2(DunyaUret.Kara(p.x - 2, p.y) - DunyaUret.Kara(p.x + 2, p.y), DunyaUret.Kara(p.x, p.y - 2) - DunyaUret.Kara(p.x, p.y + 2)).normalized * 1.5f;
            }
        veri.gemiRota.Add(new DunyaVeri.Rota { orgu = o, n = n });
    }

    // ------------------------------------------------------------------ dokular
    static void DokulariBagla()
    {
        T Al_<T>(string yol) where T : Texture { var t = AssetDatabase.LoadAssetAtPath<T>(D + yol); if (!t) Debug.LogError("DUNYA doku yok " + yol); return t; }
        void Ayar(string yol, Action<TextureImporter> f)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(D + yol);
            i.mipmapEnabled = true;
            i.anisoLevel = 8;
            i.filterMode = FilterMode.Trilinear;
            i.wrapMode = TextureWrapMode.Repeat;
            i.alphaIsTransparency = false;
            i.npotScale = TextureImporterNPOTScale.None;
            f(i);
            if (EditorUtility.IsDirty(i)) i.SaveAndReimport();
        }
        void Bicim(TextureImporter i, TextureImporterFormat f)
        {
            i.maxTextureSize = 8192;
            var p = i.GetDefaultPlatformTextureSettings();
            p.maxTextureSize = 8192;
            i.SetPlatformTextureSettings(p);
            var s = i.GetPlatformTextureSettings("Standalone");
            s.overridden = true;
            s.maxTextureSize = 8192;
            s.format = f;
            i.SetPlatformTextureSettings(s);
            EditorUtility.SetDirty(i);
        }
        foreach (var (ad, sat) in new[] { ("Minyatur", 5), ("Arazi", 2) })
            foreach (var ek in new[] { "_A", "_N" })
                Ayar("Doku/" + ad + ek + ".png", i =>
                {
                    i.sRGBTexture = ek == "_A";
                    var s = new TextureImporterSettings();
                    i.ReadTextureSettings(s);
                    s.textureShape = TextureImporterShape.Texture2DArray;
                    s.flipbookColumns = 4;
                    s.flipbookRows = sat;
                    i.SetTextureSettings(s);
                    Bicim(i, TextureImporterFormat.BC7);
                });
        foreach (var ad in new[] { "Gurultu", "Su", "Bulut", "Duman" }) Ayar("Doku/" + ad + ".png", i => { i.sRGBTexture = false; if (ad == "Duman") i.wrapMode = TextureWrapMode.Clamp; Bicim(i, TextureImporterFormat.RGBA32); });
        Ayar("Yukseklik.png", i => { i.sRGBTexture = false; i.mipmapEnabled = false; i.isReadable = true; i.wrapMode = TextureWrapMode.Clamp; i.filterMode = FilterMode.Bilinear; Bicim(i, TextureImporterFormat.R16); });
        foreach (var ad in new[] { "Normal", "Iklim", "Uzaklik", "Tarla" }) Ayar(ad + ".png", i => { i.sRGBTexture = false; i.wrapMode = TextureWrapMode.Clamp; i.mipmapEnabled = ad != "Tarla"; Bicim(i, TextureImporterFormat.RGBA32); });
        veri.yuk = Al_<Texture2D>("Yukseklik.png");
        veri.nor = Al_<Texture2D>("Normal.png");
        veri.biyom = Al_<Texture2D>("Iklim.png");
        veri.mes = Al_<Texture2D>("Uzaklik.png");
        veri.tarla = Al_<Texture2D>("Tarla.png");
        veri.gurultu = Al_<Texture2D>("Doku/Gurultu.png");
        veri.su = Al_<Texture2D>("Doku/Su.png");
        veri.bulut = Al_<Texture2D>("Doku/Bulut.png");
        veri.duman = Al_<Texture2D>("Doku/Duman.png");
        veri.araziA = Al_<Texture2DArray>("Doku/Arazi_A.png");
        veri.araziN = Al_<Texture2DArray>("Doku/Arazi_N.png");
        veri.minyaturA = Al_<Texture2DArray>("Doku/Minyatur_A.png");
        veri.minyaturN = Al_<Texture2DArray>("Doku/Minyatur_N.png");
        veri.serpinti = AssetDatabase.LoadAssetAtPath<TextAsset>(D + "serpinti.bytes");
        // katman ortalamalari
        var ham = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ham.LoadImage(File.ReadAllBytes(D + "Doku/Arazi_A.png"));
        var px = ham.GetPixels32();
        int q = ham.width / 4;
        for (int k = 0; k < 8; k++)
        {
            Vector3 t = Vector3.zero;
            int n = 0;
            for (int y = 0; y < q; y += 4)
                for (int x = 0; x < q; x += 4)
                {
                    var c = ((Color)px[(ham.height - (k / 4 + 1) * q + y) * ham.width + k % 4 * q + x]).linear;
                    t += new Vector3(c.r, c.g, c.b);
                    n++;
                }
            veri.ort[k] = t / n;
        }
        UnityEngine.Object.DestroyImmediate(ham);
    }

    // ------------------------------------------------------------------ malzemeler
    static Material Mat(string ad, string golge, Action<Material> f = null)
    {
        string y = D + "Mat/" + ad + ".mat";
        var s = Shader.Find(golge);
        if (!s) Debug.LogError("DUNYA golgelendirici yok " + golge);
        var m = AssetDatabase.LoadAssetAtPath<Material>(y);
        if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, y); }
        m.shader = s;
        f?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Malzemeler()
    {
        void Diz(Material m) { m.SetTexture("_A", veri.minyaturA); m.SetTexture("_N", veri.minyaturN); }
        veri.mArazi = Mat("Arazi", "DS/DunyaArazi", m =>
        {
            m.SetTexture("_A", veri.araziA);
            m.SetTexture("_N", veri.araziN);
            m.SetTexture("_Nor", veri.nor);
            m.SetTexture("_Mes", veri.mes);
            m.SetTexture("_Tar", veri.tarla);
            foreach (var (k, h) in AraziRenk) m.SetColor(k, SancakUret.Renk(h));
        });
        veri.mDeniz = Mat("Deniz", "DS/DunyaSu", m => { SuRenk(m, "7DB5A6", "33707A", "15425A"); m.SetFloat("_Tur", 0); m.SetTexture("_Su", veri.su); m.SetTexture("_Mes", veri.mes); });
        veri.mNehir = Mat("Nehir", "DS/DunyaSu", m => { SuRenk(m, "86A88C", "3F7578", "245560"); m.SetFloat("_Tur", 1); m.SetTexture("_Su", veri.su); m.SetTexture("_Mes", veri.mes); m.renderQueue = (int)RenderQueue.Transparent - 58; });
        veri.mMinyatur = Mat("Minyatur", "DS/DunyaMinyatur", m => { Diz(m); m.enableInstancing = true; });
        veri.mAgac = Mat("Agac", "DS/DunyaBitki", m => { Diz(m); m.SetFloat("_Salin", .022f); m.SetFloat("_Gecir", .42f); m.SetFloat("_KarTut", .66f); });
        veri.mKaya = Mat("Kaya", "DS/DunyaBitki", m => { Diz(m); m.SetFloat("_Salin", 0); m.SetFloat("_Gecir", 0); });
        veri.mCim = Mat("Cim", "DS/DunyaBitki", m => { Diz(m); m.SetFloat("_Salin", .55f); m.SetFloat("_Gecir", .6f); m.SetFloat("_Kayb", 88); m.SetFloat("_Yere", 1); m.SetFloat("_Egil", 1); m.SetFloat("_KarTut", .6f); });
        veri.mFigur = Mat("Figur", "DS/DunyaFigur", Diz);
        veri.mKus = Mat("Kus", "DS/DunyaFigur", m => { Diz(m); m.SetFloat("_Kus", 1); });
        veri.mIsaret = Mat("Isaret", "DS/DunyaIsaret");
        veri.mDuman = Mat("Duman", "DS/DunyaDuman", m => { m.SetTexture("_Doku", veri.duman); m.SetFloat("_Tur", 0); m.SetFloat("_Hedef", (float)BlendMode.OneMinusSrcAlpha); });
        veri.mAlev = Mat("Alev", "DS/DunyaDuman", m => { m.SetTexture("_Doku", veri.duman); m.SetFloat("_Tur", 1); m.SetFloat("_Hedef", (float)BlendMode.One); m.renderQueue = 3020; });
        veri.mBulut = Mat("Bulut", "DS/DunyaDuman", m => { m.SetTexture("_Doku", veri.duman); m.SetFloat("_Tur", 2); m.SetFloat("_Hedef", (float)BlendMode.OneMinusSrcAlpha); m.renderQueue = 3015; });
        veri.mYagis = Mat("Yagis", "DS/DunyaYagis");
    }

    static void SuRenk(Material m, string a, string b, string c) { m.SetColor("_Sig", SancakUret.Renk(a)); m.SetColor("_Orta", SancakUret.Renk(b)); m.SetColor("_Derin", SancakUret.Renk(c)); }

    static readonly (string, string)[] AraziRenk = {
        ("_Cim1", "4C6631"), ("_Cim2", "6F8A42"), ("_Cim3", "8F9654"), ("_Boz1", "AF8C48"), ("_Boz2", "BCA069"), ("_Boz3", "888A49"), ("_Orman", "6E5E3A"), ("_Kaya1", "918A84"), ("_Kaya2", "B09A7E"),
        ("_Kum", "E4CC9A"), ("_Yol", "A98A64"), ("_Toprak", "8C6A4A"), ("_Bugday", "CFA64C"), ("_Sebze", "6B8640"), ("_Tas", "A8937A") };

    // ------------------------------------------------------------------ sahne
    static void SahneYap()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var g = new GameObject("Dunya").AddComponent<DunyaGorunum>();
        g.veri = veri;
        var l = new GameObject("Gunes").AddComponent<Light>();
        l.type = LightType.Directional;
        l.shadows = LightShadows.Soft;
        l.intensity = 2;
        l.transform.rotation = Quaternion.Euler(48, 40, 0);
        g.gunes = l;
        RenderSettings.sun = l;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.62f, .72f, .86f);
        RenderSettings.ambientEquatorColor = new Color(.50f, .52f, .50f);
        RenderSettings.ambientGroundColor = new Color(.28f, .25f, .20f);
        RenderSettings.fog = false;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        var v = new GameObject("Isik Ayari").AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = Profil();

        var k = new GameObject("Kopruler").transform;
        foreach (var q in veri.kopruler)
        {
            var o = Parca("kopru_" + q.kr, k, new Vector3(q.p.x, q.y, q.p.y), q.yon);
            o.transform.localScale = new Vector3(1.05f, 1, q.yarim / 7f);
        }
        var ks = new GameObject("Kesif").transform;
        foreach (var q in veri.kesif) Parca(q.orgu, ks, q.p, q.yon).transform.localScale = Vector3.one * q.olcek;
        var y = new GameObject("Yerlesimler").transform;
        for (int i = 0; i < DunyaUret.Yerler.Length; i++)
        {
            var p = DunyaUret.Yerler[i].p;
            Parca($"yer_{i:00}", y, new Vector3(p.x, YukOku(p), p.y), 0);
        }
        var ka = new GameObject("Kamplar").transform;
        foreach (var c in DunyaUret.Kamplar) Parca("kamp", ka, new Vector3(c.p.x, YukOku(c.p), c.p.y), Zar((int)c.p.x, 3, 1) * 360);
        Sular();
        Directory.CreateDirectory("Assets/Sahneler");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SAHNE);
        var sl = EditorBuildSettings.scenes.ToList();
        if (!sl.Any(s => s.path == SAHNE))
        {
            sl.Add(new EditorBuildSettingsScene(SAHNE, true));
            EditorBuildSettings.scenes = sl.ToArray();
        }
        Debug.Log($"DUNYA sahne: {veri.kopruler.Count} kopru, {veri.kesif.Count} kesif parcasi");
    }

    static float YukOku(Vector2 p)
    {
        var t = veri.yuk;
        var h = t.GetPixelData<ushort>(0);
        int i = Mathf.Clamp((int)((p.x - DunyaVeri.X0) / ADIM), 0, W - 1), j = Mathf.Clamp((int)((p.y - DunyaVeri.Z0) / ADIM), 0, B - 1);
        return h[j * W + i] / 65535f * 100 - 10;
    }

    static GameObject Parca(string orgu, Transform e, Vector3 p, float yon)
    {
        var g = new GameObject(orgu);
        g.transform.SetParent(e, false);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yon, 0));
        var m = veri.Orgu(orgu);
        if (!m) Debug.LogError("DUNYA orgu yok " + orgu);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = veri.mMinyatur;
        return g;
    }

    static VolumeProfile Profil()
    {
        string y = D + "Isik.asset";
        AssetDatabase.DeleteAsset(y);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, y);
        T A<T>() where T : VolumeComponent
        {
            var c = p.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
        var b = A<Bloom>();
        b.threshold.Override(1.25f);
        b.intensity.Override(.32f);
        b.scatter.Override(.64f);
        A<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var r = A<ColorAdjustments>();
        r.postExposure.Override(.36f);
        r.contrast.Override(6);
        r.saturation.Override(0);
        A<WhiteBalance>().temperature.Override(4);
        var v = A<Vignette>();
        v.intensity.Override(.20f);
        v.smoothness.Override(.55f);
        EditorUtility.SetDirty(p);
        return p;
    }

    // ------------------------------------------------------------------ deniz ve nehir orguleri
    static void Sular()
    {
        string yol = D + "Su.asset";
        AssetDatabase.DeleteAsset(yol);
        var m = new Mesh { name = "Deniz" };
        const int n = 24;
        var p = new List<Vector3>();
        var t = new List<int>();
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++) p.Add(new Vector3(-900 + 2800f * i / n, 0, -900 + 2560f * j / n));
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i;
                t.AddRange(new[] { a, a + n + 1, a + n + 2, a, a + n + 2, a + 1 });
            }
        m.SetVertices(p);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, yol);
        SuNesne("Deniz", m, veri.mDeniz);
        int no = 0;
        foreach (var r in DunyaUret.I.nehirler)
        {
            var q = NehirOrgu(DenizeUzat(r));
            q.name = "Nehir" + no++;
            AssetDatabase.AddObjectToAsset(q, m);
            SuNesne(q.name, q, veri.mNehir);
        }
    }

    static void SuNesne(string ad, Mesh m, Material mt)
    {
        var g = new GameObject(ad);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mt;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static Mesh NehirOrgu(List<Vector2> r)
    {
        var d = DunyaUret.I;
        var p = new List<Vector3>();
        var u = new List<Vector2>();
        var u1 = new List<Vector2>();
        var t = new List<int>();
        float boy = 0;
        Vector2 once = r[0];
        int sat = 0;
        for (int k = 0; k < r.Count - 1; k++)
        {
            Vector2 a = r[Mathf.Max(0, k - 1)], b = r[k], c = r[k + 1], e = r[Mathf.Min(r.Count - 1, k + 2)];
            for (int j = 0; j < 5; j++)
            {
                float s = j / 5f, s2 = s * s, s3 = s2 * s;
                var o = .5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - e) * s2 + (3 * b - a - 3 * c + e) * s3);
                var yn = (.5f * ((c - a) + 2 * (2 * a - 5 * b + 4 * c - e) * s + 3 * (3 * b - a - 3 * c + e) * s2)).normalized;
                var dk = new Vector2(yn.y, -yn.x);
                float tt = (k + s) / (r.Count - 1), g = NehirGen(tt) * 1.28f + 1.2f, su = d.NehirSu(o), son = d.NehirSu(o + yn * 3);
                boy += (o - once).magnitude;
                once = o;
                float hiz = Mathf.Clamp01((d.NehirSu(o - yn * 9) - d.NehirSu(o + yn * 9)) / 18 * 9), sol = Yum(-5, 5, DunyaUret.Kara(o.x, o.y)) * Yum(0, .02f, tt);
                for (int i = 0; i <= 6; i++)
                {
                    float y = i / 3f - 1;
                    var q = o + dk * (g * y);
                    p.Add(new Vector3(q.x, su, q.y));
                    u.Add(new Vector2(boy, y));
                    u1.Add(new Vector2(hiz, sol));
                }
                if (sat > 0)
                    for (int i = 0; i < 6; i++)
                    {
                        int q = sat * 7 + i;
                        t.AddRange(new[] { q - 7, q, q + 1, q - 7, q + 1, q - 6 });
                    }
                sat++;
            }
        }
        var m = new Mesh();
        m.SetVertices(p);
        m.SetUVs(0, u);
        m.SetUVs(1, u1);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }
}
