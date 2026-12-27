using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Cevre cizicilerinin kullandigi uretilmis varliklar (Editor/CevreKur yazar, HaritaBilgi.set tasir).</summary>
public class CevreSeti : ScriptableObject
{
    [Serializable]
    public class Tur
    {
        public string ad;
        [Tooltip("LOD0, LOD1, LOD2. Ot ve cicek gibi kucuklerde tek eleman.")]
        public Mesh[] lod = new Mesh[0];
        public float boy = 1, yaricap = 1;
        [Tooltip("Uzak kart dizisindeki sira; -1: kart yok, uzakta kaybolur.")]
        public int kart = -1;
        public float kartBoy = 1;
        [Tooltip("x salinim, y titreme, z geciren isik, w renk oynamasi")]
        public Vector4 ayar = new Vector4(.35f, .03f, .6f, .35f);
        public Color ton = Color.white;
        public bool golge = true;
        [Tooltip("Kartsiz turlerin kaybolma mesafesi (m)")]
        public float son = 70;
    }

    public List<Tur> turler = new List<Tur>();
    public Material bitki, kart, cim, yagmur, karYagisi, sicrama, gok, arazi, araziUzak, su, kaya, huzme;
    public Shader bulutPisir, ezme;
    public Texture2D gurultu2;
    public Texture3D gurultu3;
    public Mesh kartMesh, yagisMesh;
    public Mesh[] cimMesh = new Mesh[0];
    [Tooltip("Yapi dizisinde ahsap kiris dilimi (kiymik efekti)")] public int kirisDilim;

    Dictionary<string, int> sira;

    public int Bul(string ad)
    {
        if (sira == null)
        {
            sira = new Dictionary<string, int>();
            for (int i = 0; i < turler.Count; i++) sira[turler[i].ad] = i;
        }
        return sira.TryGetValue(ad, out int k) ? k : -1;
    }
}
