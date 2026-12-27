using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Dunya haritasinin pisirilmis varliklari (Editor/DunyaKur uretir): dokular, malzemeler, minyatur orguler, serpinti.</summary>
public class DunyaVeri : ScriptableObject
{
    /// <summary>Dokularin kapladigi alan: oynanan 1000x760 + dort yanda 200 birim pay.</summary>
    public const float X0 = -200, Z0 = -200, EN = 1400, BOY = 1160;

    [Serializable] public class AdliOrgu { public string ad; public Mesh orgu; }

    /// <summary>Minyatur uzerindeki takma noktasi: baca, bayrak, ates, kanat, cark, suru.</summary>
    [Serializable] public class Nokta { public string sahip, ad; public Vector3 p; public float yon, boy; }

    /// <summary>Harita ustune konmus tek parca (iskele, kesif noktasi, gemi...). </summary>
    [Serializable] public class Parca { public string orgu, ad; public Vector3 p; public float yon, olcek = 1; }

    /// <summary>Kopru: tabliye orta noktasi, yon (derece), yarim boy, kultur (0-1 kemerli, 2 ahsap).</summary>
    [Serializable] public class Kopru { public Vector2 p; public float yon, yarim, y; public int kr; }

    [Serializable] public class Rota { public Vector2[] n; public string orgu; }

    [Header("Dokular")]
    public Texture2D yuk;
    public Texture2D nor, mes, biyom, tarla, gurultu, su, bulut, duman;
    public Texture2DArray araziA, araziN, minyaturA, minyaturN;

    [Header("Malzemeler")]
    public Material mArazi;
    public Material mDeniz, mNehir, mMinyatur, mAgac, mKaya, mCim, mFigur, mKus, mIsaret, mDuman, mAlev, mBulut, mYagis;

    [Header("Orguler ve yerlesim")]
    public List<AdliOrgu> orguler = new List<AdliOrgu>();
    public List<Nokta> noktalar = new List<Nokta>();
    public float[] yaricap = new float[0];
    public List<Rota> gemiRota = new List<Rota>();
    public List<Kopru> kopruler = new List<Kopru>();
    public List<Parca> kesif = new List<Parca>();
    public Vector4[] ort = new Vector4[8];                    // arazi katmanlarinin ortalama rengi (dogrusal)
    public TextAsset serpinti;
    [HideInInspector] public byte[] bolge;                    // DunyaSinir: hucre -> en yakin yerlesim

    Dictionary<string, Mesh> sozluk;

    public Mesh Orgu(string ad)
    {
        if (sozluk == null)
        {
            sozluk = new Dictionary<string, Mesh>();
            foreach (var o in orguler) sozluk[o.ad] = o.orgu;
        }
        return sozluk.TryGetValue(ad, out var m) ? m : null;
    }

    public Nokta NoktaBul(string sahip, string ad)
    {
        foreach (var n in noktalar)
            if (n.sahip == sahip && n.ad == ad) return n;
        return null;
    }
}
