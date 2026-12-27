using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Parcalari dort kademeli tek orguye birlestirir ve onbellege alir. Renkler koseye yazilmaz: her asker palet dokusunda
/// bir satir kullanir (SetShaderUserValue), boylece ayni kiyafetli askerler ayni orguyu paylasir.
/// </summary>
public static class KarakterKur
{
    public const int Kademe = 4;
    const int PaletSatir = 1024;
    /// <summary>Asker tipi basina farkli kiyafet sayisi (orgu bellegini sinirlar, renkler yine kisiye ozeldir).</summary>
    public const int Cesit = 7;
    const uint GovdeBiti = 1u << 31;

    /// <summary>Al() ile dondurulen dizinin kimligi: hangi parcalar, hangi palet satiri.</summary>
    public class Kimlik { public ParcaKutuphanesi lib; public string anahtar; public int palet; }

    [StructLayout(LayoutKind.Sequential)] struct Akis0 { public Vector3 p, n; public Vector4 t; }
    [StructLayout(LayoutKind.Sequential)] struct Akis1 { public Color32 c; public Vector2 uv; public Color32 ek; }
    [StructLayout(LayoutKind.Sequential)] struct Akis2 { public Color32 agirlik, kemik; }
    static readonly VertexAttributeDescriptor[] duzen = {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
        new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 0),
        new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4, 0),
        new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4, 1),
        new VertexAttributeDescriptor(VertexAttribute.BlendWeight, VertexAttributeFormat.UNorm8, 4, 2),
        new VertexAttributeDescriptor(VertexAttribute.BlendIndices, VertexAttributeFormat.UInt8, 4, 2) };

    static readonly Dictionary<string, Mesh[]> orguler = new Dictionary<string, Mesh[]>();
    static readonly Dictionary<string, Mesh> uzaklar = new Dictionary<string, Mesh>();
    static readonly Dictionary<int, int> satirlar = new Dictionary<int, int>();
    static ConditionalWeakTable<Mesh[], Kimlik> kimlikler = new ConditionalWeakTable<Mesh[], Kimlik>();
    static Texture2D palet;
    static bool paletKirli, bagli;
    static readonly int pPalet = Shader.PropertyToID("_DS_PaletDoku");

    public static void Bosalt()
    {
        foreach (var m in orguler.Values) foreach (var x in m) if (x) Object.Destroy(x);
        foreach (var m in uzaklar.Values) if (m) Object.Destroy(m);
        orguler.Clear();
        uzaklar.Clear();
        satirlar.Clear();
        kimlikler = new ConditionalWeakTable<Mesh[], Kimlik>();
        KarakterGorunum.Temizle();
    }

    // ---------------------------------------------------------------- palet
    static void PaletHazirla()
    {
        if (!palet)
        {
            palet = new Texture2D(Palet.Sutun, PaletSatir, TextureFormat.RGBAHalf, false, true) { name = "Palet", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            satirlar.Clear();
        }
        if (satirlar.Count == 0)
        {
            // satir 0-3: krallik renkleri (yerdeki silahlar, oklar)
            for (int k = 0; k < Tanimlar.KulturSayisi; k++) SatirYaz(k, Palet.Krallik(k));
            for (int k = 0; k < Tanimlar.KulturSayisi; k++) satirlar[-1 - k] = k;
        }
        if (!bagli)
        {
            bagli = true;
            RenderPipelineManager.beginContextRendering += (c, k) => PaletGonder();
            // goruntu testi: -kar 0.8 -islak 1
            var kultur = System.Globalization.CultureInfo.InvariantCulture;
            if (OtoTest.Acik && OtoTest.P("kar", out var kr)) Shader.SetGlobalFloat("_DS_Kar", float.Parse(kr, kultur));
            if (OtoTest.Acik && OtoTest.P("islak", out var isl)) Shader.SetGlobalFloat("_DS_Islak", float.Parse(isl, kultur));
        }
    }
    static void SatirYaz(int s, Palet p)
    {
        for (int i = 0; i < Palet.Sutun; i++) palet.SetPixel(i, s, p.Al(i));
        paletKirli = true;
    }
    static void PaletGonder()
    {
        if (!paletKirli || !palet) return;
        paletKirli = false;
        palet.Apply(false);
        Shader.SetGlobalTexture(pPalet, palet);
    }
    /// <summary>Paletin doku satiri; ayni renkler ayni satiri paylasir.</summary>
    public static int PaletSatiri(Palet p)
    {
        PaletHazirla();
        int h = p.GetHashCode() & int.MaxValue;
        if (satirlar.TryGetValue(h, out int s)) return s;
        s = satirlar.Count;
        if (s >= PaletSatir) return s % PaletSatir;
        satirlar[h] = s;
        SatirYaz(s, p);
        return s;
    }

    // ---------------------------------------------------------------- orgu
    /// <summary>Parca listesinin dort kademeli orgusu. Dizi cagriya ozeldir, icindeki orguler paylasilir.</summary>
    public static Mesh[] Al(ParcaKutuphanesi lib, IList<string> parcalar, Palet pal)
    {
        parcalar = Uyarla(lib, parcalar);
        string an = lib.name + ":" + string.Join("+", parcalar);
        if (!orguler.TryGetValue(an, out var ort) || !ort[0])
        {
            ort = new Mesh[Kademe];
            for (int l = 0; l < Kademe; l++) ort[l] = Birlestir(lib, parcalar, l, null);
            orguler[an] = ort;
        }
        var r = (Mesh[])ort.Clone();
        kimlikler.Add(r, new Kimlik { lib = lib, anahtar = an, palet = PaletSatiri(pal) });
        return r;
    }
    /// <summary>Birbirine bagli parcalar: ortulu atin yelesi ortunun ustune tasar.</summary>
    static IList<string> Uyarla(ParcaKutuphanesi lib, IList<string> p)
    {
        int y = p.IndexOf("at_yele");
        if (y < 0 || !(p.Contains("ortu_a") || p.Contains("ortu_c")) || lib.Bul("at_yele_o") == null) return p;
        var l = new List<string>(p);
        l[y] = "at_yele_o";
        return l;
    }
    public static Kimlik KimlikAl(Mesh[] m) => m != null && kimlikler.TryGetValue(m, out var k) ? k : null;

    /// <summary>Elde tasinan esyayi uzak kademelerde govdeyle ayni cizime katar.</summary>
    public struct Esya { public string mesh; public int kemik; public Matrix4x4 yer; }

    /// <summary>Kademe 2-3 icin silah ve kalkani icinde olan orgu (tek cizim cagrisi).</summary>
    public static Mesh Uzak(Mesh[] m, int kademe, Esya silah, Esya kalkan, string durum)
    {
        var k = KimlikAl(m);
        if (k == null) return m[kademe];
        string an = k.anahtar + "|" + kademe + "|" + silah.mesh + "|" + kalkan.mesh + "|" + durum;
        if (uzaklar.TryGetValue(an, out var r) && r) return r;
        esyalar.Clear();
        if (!string.IsNullOrEmpty(silah.mesh)) esyalar.Add(silah);
        if (!string.IsNullOrEmpty(kalkan.mesh)) esyalar.Add(kalkan);
        int i = k.anahtar.IndexOf(':');
        return uzaklar[an] = Birlestir(k.lib, k.anahtar.Substring(i + 1).Split('+'), kademe, esyalar);
    }
    static readonly List<Esya> esyalar = new List<Esya>();

    static readonly List<Akis0> A0 = new List<Akis0>();
    static readonly List<Akis1> A1 = new List<Akis1>();
    static readonly List<Akis2> A2 = new List<Akis2>();
    static readonly List<int> ix = new List<int>();
    static readonly List<Vector3> tv = new List<Vector3>(), tn = new List<Vector3>();
    static readonly List<Vector4> tt = new List<Vector4>(), te = new List<Vector4>();
    static readonly List<Color32> tc = new List<Color32>();
    static readonly List<Vector2> tu = new List<Vector2>();
    static readonly List<BoneWeight> tb = new List<BoneWeight>();
    static readonly List<int> ti = new List<int>();
    static int[] yeni = new int[0];

    static bool BasiOrter(string p)
    {
        switch (p)
        {
            case "mig_ketil": case "mig_burunluk": case "mig_buyuk": case "mig_bascinet": case "mig_kral": case "mig_kukuleta":
            case "mig_c_konik": case "mig_c_kral": case "mig_h_ortu": return true;
            default: return false;
        }
    }
    static Mesh Birlestir(ParcaKutuphanesi lib, IList<string> parcalar, int lod, List<Esya> esya)
    {
        A0.Clear(); A1.Clear(); A2.Clear(); ix.Clear();
        bool ortulu = false, sacli = false;
        for (int i = 0; i < parcalar.Count; i++)
        {
            ortulu |= BasiOrter(parcalar[i]);
            sacli |= parcalar[i] != null && parcalar[i].StartsWith("sac_") && parcalar[i] != "sac_alt";
        }
        for (int i = 0; i < parcalar.Count; i++)
        {
            if (string.IsNullOrEmpty(parcalar[i])) continue;
            var p = lib.Bul(parcalar[i]);
            if (p == null) { Debug.LogError("Parca yok: " + parcalar[i]); continue; }
            if (p.lod[lod]) Ekle(p.lod[lod], ortulu, sacli, lod >= 2, -1, default);
        }
        if (esya != null)
            foreach (var e in esya)
            {
                var m = SilahKademe(e.mesh, lod);
                if (m) Ekle(m, false, false, false, e.kemik, lib.bindpose[e.kemik].inverse * e.yer);
            }
        var r = new Mesh { name = "Birlesik" + lod };
        r.SetVertexBufferParams(A0.Count, duzen);
        const MeshUpdateFlags F = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        r.SetVertexBufferData(A0, 0, 0, A0.Count, 0, F);
        r.SetVertexBufferData(A1, 0, 0, A1.Count, 1, F);
        r.SetVertexBufferData(A2, 0, 0, A2.Count, 2, F);
        r.indexFormat = A0.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        r.SetTriangles(ix, 0, false);
        r.bindposes = lib.bindpose;
        r.bounds = lib == Varliklar.I.at ? sinirAt : sinirInsan;
        r.UploadMeshData(true);
        return r;
    }
    static void Ekle(Mesh m, bool basOrtulu, bool sacli, bool bacakOrtulu, int kemik, Matrix4x4 M)
    {
        m.GetVertices(tv);
        m.GetNormals(tn);
        m.GetTangents(tt);
        m.GetColors(tc);
        m.GetUVs(0, tu);
        m.GetUVs(1, te);
        m.GetTriangles(ti, 0);
        if (kemik < 0) m.GetBoneWeights(tb);
        int n = tv.Count;
        if (yeni.Length < n) yeni = new int[n * 2];
        for (int i = 0; i < n; i++) yeni[i] = -1;
        // Blender'daki ek_veri bolgeleri: 1 migfer altindaki bas, 2 etek altindaki bacak, 3 sac altindaki kafatasi
        bool Gizli(int z) => z == 1 && basOrtulu || z == 2 && bacakOrtulu || z == 3 && (basOrtulu || sacli);
        for (int i = 0; i < ti.Count; i += 3)
        {
            int a = ti[i], b = ti[i + 1], c = ti[i + 2];
            if (Gizli(Bolge(a)) && Gizli(Bolge(b)) && Gizli(Bolge(c))) continue;
            ix.Add(Kose(a, kemik, M));
            ix.Add(Kose(b, kemik, M));
            ix.Add(Kose(c, kemik, M));
        }
    }
    static int Bolge(int i) => (int)(te[i].w * 255 + .5f);
    static byte B8(float x) => (byte)Mathf.Clamp((int)(x * 255 + .5f), 0, 255);
    static int Kose(int i, int kemik, Matrix4x4 M)
    {
        if (yeni[i] >= 0) return yeni[i];
        int y = yeni[i] = A0.Count;
        var t = tt[i];
        var e = te[i];
        if (kemik < 0)
        {
            A0.Add(new Akis0 { p = tv[i], n = tn[i], t = t });
            var w = tb[i];
            int w1 = B8(w.weight1), w2 = B8(w.weight2), w3 = B8(w.weight3);
            A2.Add(new Akis2 { agirlik = new Color32((byte)Mathf.Max(0, 255 - w1 - w2 - w3), (byte)w1, (byte)w2, (byte)w3), kemik = new Color32((byte)w.boneIndex0, (byte)w.boneIndex1, (byte)w.boneIndex2, (byte)w.boneIndex3) });
        }
        else
        {
            var d = M.MultiplyVector(t);
            A0.Add(new Akis0 { p = M.MultiplyPoint3x4(tv[i]), n = M.MultiplyVector(tn[i]), t = new Vector4(d.x, d.y, d.z, t.w) });
            A2.Add(new Akis2 { agirlik = new Color32(255, 0, 0, 0), kemik = new Color32((byte)kemik, 0, 0, 0) });
        }
        A1.Add(new Akis1 { c = tc[i], uv = tu[i], ek = new Color32(B8(e.x), B8(e.y), B8(e.z), B8(e.w)) });
        return y;
    }
    /// <summary>Silah orgusunun kademesi; "ad#1", "ad#2", "ad#3" adiyla kayitlidir.</summary>
    static readonly Dictionary<(string, int), Mesh> silahKademe = new Dictionary<(string, int), Mesh>();
    public static Mesh SilahKademe(string ad, int l)
    {
        if (string.IsNullOrEmpty(ad)) return null;
        var v = Varliklar.I;
        if (l < 1) return v.Silah(ad);
        if (silahKademe.TryGetValue((ad, l), out var m) && m) return m;
        m = v.Silah(ad + "#" + l);
        if (!m && Tanimlar.Yedek.TryGetValue(ad, out var y)) m = v.Silah(y + "#" + l);
        return silahKademe[(ad, l)] = m ? m : v.Silah(ad);
    }

    // ---------------------------------------------------------------- asker cesitliligi
    static T Sec<T>(T[] a, System.Random r) => a == null || a.Length == 0 ? default : a[r.Next(a.Length)];
    static bool KapaliMigfer(string m) => m == "mig_buyuk" || m == "mig_bascinet" || m == "mig_kral" || m == "mig_maske";
    public static List<string> BirimParcalari(BirimT b, int tohum)
    {
        int cesit = (int)((uint)(tohum * 2654435761) % Cesit);
        var r = new System.Random(cesit * 7919 + b.kr * 131 + (int)b.sinif * 17 + 5);
        var l = new List<string>();
        string mig = Sec(b.mig, r);
        if (!KapaliMigfer(mig))
        {
            l.Add(Sec(b.kafa, r));
            l.Add(Sec(b.sakal, r));
            if (string.IsNullOrEmpty(mig))
            {
                var s = Sec(b.sac, r);
                l.Add(string.IsNullOrEmpty(s) ? "sac_kisa" : s);
            }
        }
        else if (mig == "mig_maske") l.Add(Sec(b.kafa, r));
        if ((mig == "mig_kurk" || mig == "mig_takke") && Varliklar.I.insan.Bul("sac_alt") != null) l.Add("sac_alt");
        l.Add(mig);
        l.Add(Sec(b.gov, r));
        l.Add(Sec(b.bac, r));
        l.Add(b.el);
        l.Add(b.ek);
        l.RemoveAll(string.IsNullOrEmpty);
        Yilbasi.AtkiEkle(l, tohum);
        return l;
    }

    static Color Rn(float r, float g, float b) => new Color(r, g, b);
    /// <summary>Sac/sakal renkleri (DonanimSecimi.sacRenk).</summary>
    public static readonly Color[] SacRenkleri = { Rn(.34f, .23f, .15f), Rn(.20f, .14f, .10f), Rn(.52f, .36f, .20f), Rn(.45f, .22f, .12f), Rn(.55f, .53f, .50f), Rn(.68f, .52f, .30f), Rn(.10f, .085f, .08f), Rn(.78f, .76f, .73f) };
    /// <summary>Ten renkleri (DonanimSecimi.tenRenk).</summary>
    public static readonly Color[] TenRenkleri = { Rn(.95f, .77f, .66f), Rn(.90f, .71f, .58f), Rn(.83f, .63f, .47f), Rn(.74f, .53f, .38f), Rn(.58f, .40f, .28f), Rn(.42f, .28f, .20f) };
    static readonly Color[] kumas = { Rn(.74f, .66f, .52f), Rn(.56f, .47f, .36f), Rn(.62f, .60f, .54f), Rn(.50f, .42f, .30f), Rn(.44f, .40f, .34f) };

    public static Palet BirimPalet(int kr, int tohum)
    {
        var p = Palet.Krallik(kr);
        var r = new System.Random(tohum * 31 + 7);
        p.h = kr == 0 ? SacRenkleri[r.Next(5)] : Color.Lerp(p.h, SacRenkleri[r.Next(6)], r.Next(3) == 0 ? .6f : .12f);
        p.n = kumas[r.Next(kumas.Length)];
        float t = .90f + .18f * (float)r.NextDouble();
        p.a = Rn(p.a.r * t, p.a.g * t, p.a.b * t);
        float s = .88f + .16f * (float)r.NextDouble();
        p.s = Rn(p.s.r * s, p.s.g * s * .99f, p.s.b * s * .98f);
        p.tohum = (float)r.NextDouble();
        p.kir = Mathf.Clamp01(p.kir * (.5f + (float)r.NextDouble()));
        p.yipranma = Mathf.Clamp01(p.yipranma * (.4f + 1.2f * (float)r.NextDouble()));
        return p;
    }
    /// <summary>Tarafin sancak renkleriyle boyanmis palet (karisik kulturlu ordu tek renk giyer).</summary>
    public static Palet BirimPalet(int kr, int tohum, Color a, Color b)
    {
        var p = BirimPalet(kr, tohum);
        float t = .92f + .16f * p.tohum;
        p.a = Rn(a.r * t, a.g * t, a.b * t);
        p.b = b;
        return p;
    }
    /// <summary>Oyuncunun sectigi sac ve ten rengini uygular (-1: kulturun rengi kalir).</summary>
    public static Palet OyuncuPalet(Palet p, DonanimSecimi d)
    {
        if (d == null) return p;
        if (d.sacRenk >= 0) p.h = SacRenkleri[d.sacRenk % SacRenkleri.Length];
        if (d.tenRenk >= 0) p.s = TenRenkleri[d.tenRenk % TenRenkleri.Length];
        p.kir = Mathf.Min(p.kir, .15f);
        p.yipranma = Mathf.Min(p.yipranma, .08f);
        return p;
    }

    static readonly Color[] don = { Rn(.50f, .30f, .18f), Rn(.36f, .20f, .12f), Rn(.22f, .17f, .15f), Rn(.62f, .42f, .24f), Rn(.78f, .74f, .70f), Rn(.52f, .50f, .49f), Rn(.70f, .56f, .38f) };
    public static Palet AtPalet(int kr, int tohum)
    {
        var p = Palet.Krallik(kr);
        var r = new System.Random(tohum * 13 + 5);
        int i = r.Next(don.Length);
        p.k = don[i];
        p.h = i >= 4 ? (i == 6 ? Rn(.22f, .17f, .13f) : Rn(.60f, .58f, .56f)) : (i == 3 ? Rn(.66f, .48f, .28f) : Rn(.14f, .11f, .10f));
        p.tohum = (float)r.NextDouble();
        p.isaret = new Vector4(r.Next(3) == 0 ? 0 : .35f + .65f * (float)r.NextDouble(), r.Next(16) / 15f, i == 5 || i == 4 ? .8f : 0, 1);
        return p;
    }

    // ---------------------------------------------------------------- sahneye koyma
    static readonly Bounds sinirInsan = new Bounds(new Vector3(0, .9f, 0), new Vector3(3.2f, 3.2f, 3.2f));
    static readonly Bounds sinirAt = new Bounds(new Vector3(0, 1, 0), new Vector3(3.4f, 3.4f, 4.4f));
    public static SkinnedMeshRenderer Kur(GameObject prefab, Mesh[] m, Transform ebeveyn, out Animator an, out Transform[] kem)
    {
        var g = Object.Instantiate(prefab, ebeveyn, false);
        g.name = "Model";
        var s = g.GetComponentInChildren<SkinnedMeshRenderer>();
        s.localBounds = prefab == Varliklar.I.insanIskelet ? sinirInsan : sinirAt;
        s.updateWhenOffscreen = false;
        an = g.GetComponentInChildren<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        kem = s.bones;
        g.AddComponent<KarakterGorunum>().Kur(s, m, KimlikAl(m)?.palet ?? 0);
        return s;
    }
    /// <summary>Renderer'a palet satiri ve asker verisi yazar.</summary>
    public static void Boya(Renderer r, uint deger)
    {
        if (r is MeshRenderer m) m.SetShaderUserValue(deger);
        else if (r is SkinnedMeshRenderer s) s.SetShaderUserValue(deger);
    }
    /// <summary>Kabza, golge ve arma icin kullanilan veri: palet + savas kiri + hiz + hasar.</summary>
    public static uint Deger(int palet, float kir, float hiz, float hasar, bool govde) =>
        (uint)(palet & 4095) | (uint)(Mathf.Clamp01(kir) * 31) << 12 | (uint)(Mathf.Clamp01(hiz) * 31) << 17 | (uint)(Mathf.Clamp01(hasar) * 31) << 22 | (govde ? GovdeBiti : 0);
}
