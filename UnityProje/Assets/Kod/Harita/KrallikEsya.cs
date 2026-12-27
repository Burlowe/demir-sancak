using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cadir, tezgah ve sancak gibi esyalar savastaki tarafin kulturune ve sancak renklerine burunur.
/// taraf: 0 = us0 (guney), 1 = us1 (kuzey).
/// </summary>
public class KrallikEsya : MonoBehaviour
{
    public int taraf;
    [Tooltip("Esya adi (ek almadan): cadir, cadir_buyuk, tezgah")] public string mesh;
    [Tooltip("Orgu yerine SancakUret bezi")] public bool bayrak;
    public float en = 1.6f, boy = 2.4f;

    /// <summary>Verilirse butun esyalar bu sancagi tasir (krallik kurulus sahnesi).</summary>
    public static Sancak zorla;
    public static int zorlaKultur;

    static readonly Dictionary<string, Mesh> boyali = new Dictionary<string, Mesh>();
    /// <summary>Hizli savasta kulturlerin kendi sancaklari.</summary>
    static readonly Sancak[] varsayilan =
    {
        new Sancak(0, 0, "2B4580", "D6D8DC"),
        new Sancak(0, 1, "8C241F", "DEA645"),
        new Sancak(0, 2, "21543D", "DBDED1"),
        new Sancak(0, 3, "2A2522", "85382A"),
    };

    void Start()
    {
        Kimlik(out int kultur, out var sancak);
        if (bayrak)
        {
            SancakUret.Bez(sancak, en, boy, transform);
            return;
        }
        var m = Boyali(KulturAdi(mesh, kultur), sancak);
        if (!m) return;
        GetComponent<MeshFilter>().sharedMesh = m;
        if (TryGetComponent<MeshCollider>(out var c)) c.sharedMesh = m;
    }

    void Kimlik(out int kultur, out Sancak sancak)
    {
        if (zorla != null)
        {
            kultur = Mathf.Clamp(zorlaKultur, 0, 3);
            sancak = zorla;
            return;
        }
        var a = MacAyar.I;
        bool menu = gameObject.scene.name == "Menu";
        int t = taraf;
        if (!menu && a.mod == Mod.Kusatma && !a.oyuncuSaldiran) t = 1 - t;
        if (a.sefer != null && !menu)
        {
            var g = a.sefer.taraf[t];
            kultur = Mathf.Clamp(g.kultur, 0, 3);
            sancak = g.sancak ?? varsayilan[kultur];
            return;
        }
        kultur = Mathf.Clamp(menu ? a.kr[0] : a.kr[t], 0, 3);
        sancak = varsayilan[kultur];
    }

    /// <summary>Cadirlar kulture gore bicim degistirir; digerleri yalniz renk.</summary>
    static string KulturAdi(string ad, int kultur)
    {
        if (!ad.StartsWith("cadir")) return ad;
        string ek = ad.EndsWith("_buyuk") ? "_buyuk" : "";
        switch (kultur)
        {
            case 1: return "yurt" + ek;
            case 2: return "direk_cadir" + ek;
            case 3: return "haydut_cadir" + ek;
            default: return ad;
        }
    }

    static Mesh Boyali(string ad, Sancak s)
    {
        string k = ad + s.renkA + s.renkB;
        if (boyali.TryGetValue(k, out var m) && m) return m;
        var kaynak = Varliklar.I.Esya(ad + "_A");
        if (!kaynak) return Varliklar.I.Esya(ad);
        if (s.renkA == varsayilan[0].renkA && s.renkB == varsayilan[0].renkB) return kaynak;
        m = Instantiate(kaynak);
        m.name = k;
        var c = kaynak.colors;
        var u = kaynak.uv2;
        Color a0 = SancakUret.Renk(varsayilan[0].renkA), b0 = SancakUret.Renk(varsayilan[0].renkB), a1 = SancakUret.Renk(s.renkA), b1 = SancakUret.Renk(s.renkB);
        for (int i = 0; i < c.Length; i++)
        {
            if (u[i].y < .5f || u[i].y > 2.5f) continue;
            Color e = u[i].y < 1.5f ? a0 : b0, y = u[i].y < 1.5f ? a1 : b1;
            c[i] = new Color(c[i].r / e.r * y.r, c[i].g / e.g * y.g, c[i].b / e.b * y.b, c[i].a);
        }
        m.colors = c;
        boyali[k] = m;
        return m;
    }
}
