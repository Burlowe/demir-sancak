using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir noktanin zemin turunu bulur (arazi katmani haritasi + nesne adi). Adim ve nal seslerini secer.</summary>
public static class SesYuzey
{
    public const int Ot = 0, Toprak = 1, Tas = 2, Kar = 3, Ahsap = 4, Su = 5;
    static readonly int KarKimlik = Shader.PropertyToID("_DS_Kar");
    static byte[] harita;
    static int en, boy;
    static Vector3 kok, olcu;
    static bool karOrtu;
    static readonly Dictionary<EntityId, byte> nesneler = new Dictionary<EntityId, byte>(256);

    /// <summary>Sahne acilinca bir kez: arazinin baskin katmanini kucuk bir haritaya cikarir (savasta bellek ayirmaz).</summary>
    public static void Hazirla()
    {
        harita = null;
        nesneler.Clear();
        KarTazele();
        var a = Terrain.activeTerrain;
        if (!a || !a.terrainData || a.terrainData.alphamapLayers == 0) return;
        var d = a.terrainData;
        var k = d.terrainLayers;
        var tur = new byte[d.alphamapLayers];
        for (int i = 0; i < tur.Length; i++) tur[i] = i < k.Length && k[i] ? KatmanTuru(k[i].name) : (byte)Toprak;
        en = d.alphamapWidth;
        boy = d.alphamapHeight;
        harita = new byte[en * boy];
        kok = a.transform.position;
        olcu = d.size;
        const int serit = 64;
        for (int y0 = 0; y0 < boy; y0 += serit)
        {
            var w = d.GetAlphamaps(0, y0, en, Mathf.Min(serit, boy - y0));
            for (int y = 0; y < w.GetLength(0); y++)
                for (int x = 0; x < en; x++)
                {
                    int enb = 0;
                    for (int i = 1; i < tur.Length; i++) if (w[y, x, i] > w[y, x, enb]) enb = i;
                    harita[(y0 + y) * en + x] = tur[enb];
                }
        }
    }

    /// <summary>Kar ortusu (yilbasi temasi, kar havasi) saniyede bir okunur.</summary>
    public static void KarTazele() => karOrtu = Shader.GetGlobalFloat(KarKimlik) > .45f;

    static byte KatmanTuru(string ad)
    {
        ad = ad.ToLowerInvariant();
        if (ad.Contains("snow") || ad.Contains("kar") || ad.Contains("ice") || ad.Contains("buz")) return Kar;
        if (ad.Contains("rock") || ad.Contains("cobble") || ad.Contains("tas") || ad.Contains("kaya")) return Tas;
        if (ad.Contains("grass") || ad.Contains("dry") || ad.Contains("forest") || ad.Contains("ot")) return Ot;
        return Toprak;
    }

    static byte NesneTuru(Collider c)
    {
        var k = c.GetEntityId();
        if (nesneler.TryGetValue(k, out byte t)) return t;       // .name bellek ayirir: nesne basina bir kez okunur
        string ad = c.name.ToLowerInvariant();
        bool ahsap = ad.Contains("kopru") || ad.Contains("tahta") || ad.Contains("merdiven") || ad.Contains("ahsap") || ad.Contains("iskele") || ad.Contains("kapi") || ad.Contains("araba") || ad.Contains("platform");
        t = ahsap ? (byte)Ahsap : ad.Contains("arazi") ? (byte)Toprak : (byte)Tas;
        nesneler[k] = t;
        return t;
    }

    /// <summary>p'nin altindaki zemin. Kar ortusu acikken ot ve toprak kar sayilir.</summary>
    public static int Bul(Vector3 p)
    {
        int t = Toprak;
        if (Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var h, 2.2f, Savas.DuvarMaske, QueryTriggerInteraction.Ignore) && h.collider.gameObject.layer == 9) t = NesneTuru(h.collider);
        else if (harita != null)
        {
            int x = (int)((p.x - kok.x) / olcu.x * en), y = (int)((p.z - kok.z) / olcu.z * boy);
            if (x >= 0 && y >= 0 && x < en && y < boy) t = harita[y * en + x];
        }
        return karOrtu && (t == Ot || t == Toprak) ? Kar : t;
    }

    /// <summary>Yuzey adindan tur; bilinmeyen ad toprak sayilir.</summary>
    public static int AdIle(string yuzey)
    {
        switch (yuzey)
        {
            case "ot": case "cim": return Ot;
            case "tas": case "kaya": return Tas;
            case "kar": case "buz": return Kar;
            case "ahsap": case "tahta": return Ahsap;
            case "su": case "camur": return Su;
            default: return Toprak;
        }
    }
}
