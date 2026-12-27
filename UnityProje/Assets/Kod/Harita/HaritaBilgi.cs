using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Sahnedeki harita verileri: baslangic noktalari, yurunebilir alan, bitki yerlesimi, iklim, kusatma noktalari.</summary>
public class HaritaBilgi : MonoBehaviour
{
    /// <summary>Bir bitki turunun yerlesimi: xyz + olcek (donus konumdan turetilir).</summary>
    [Serializable] public class BitkiGrup { public string ad; public Vector4[] yer; }

    /// <summary>Zemin turleri (bkz. ZeminAl): arazi doku katmanlariyla ayni sira.</summary>
    public enum Zemin { Cimen, KuruOt, OrmanTabani, Toprak, Kaya, Yol, Camur, Arnavut, Kar, Bozkir, Cakil, Tarla }

    public string ad;
    public Transform us0, us1, merkezT;
    public float yaricap = 150;
    public Color tozRenk = new Color(.58f, .50f, .38f, .5f);
    public string ortamSes = "ortam_ova";
    public NavMeshData nav, navAcik;
    public Terrain arazi;
    public List<BitkiGrup> bitkiler = new List<BitkiGrup>();
    public float otYogun = 1;
    public Transform[] cephane = new Transform[0];
    public Transform[] atesler = new Transform[0];
    [Tooltip("Aksam ve gece yanan mesaleler")] public Transform[] mesaleler = new Transform[0];
    public Transform tanitimKamera;
    public Vector3 merkez => merkezT ? merkezT.position : Vector3.zero;

    [Header("Cevre")]
    public CevreSeti set;
    public Texture2D renk, cimTur;
    [Tooltip("Baskin zemin katmani, zeminBoy x zeminBoy")] public byte[] zemin;
    public int zeminBoy = 256;
    public OrtamAyar ortam = new OrtamAyar();
    public float cimBoy = .30f, cimEn = .0075f;
    [Tooltip("Isik huzmeleri: xyz yer, w genislik (orman haritalari)")] public Vector4[] huzmeler = new Vector4[0];

    [Header("Kusatma")]
    public Kapi kapi;
    public Transform[] merdivenAlt = new Transform[0], merdivenUst = new Transform[0];
    public Transform[] surYuva = new Transform[0], mancinik = new Transform[0], icYuva = new Transform[0];
    public Transform avlu, kocBas, kocSon;

    NavMeshDataInstance navOrnek;
    Light[] atesIsik, mesaleIsik;
    float atesT;

    void Start()
    {
        atesIsik = IsikKur(atesler, 11, .9f);
        mesaleIsik = IsikKur(mesaleler, 15, 2.35f);
    }

    static Light[] IsikKur(Transform[] yer, float menzil, float yukseklik)
    {
        var l = new Light[yer.Length];
        for (int i = 0; i < l.Length; i++)
        {
            var g = new GameObject("isik");
            g.transform.SetParent(yer[i], false);
            g.transform.localPosition = Vector3.up * yukseklik;
            l[i] = g.AddComponent<Light>();
            l[i].type = LightType.Point;
            l[i].range = menzil;
            l[i].color = new Color(1, .56f, .24f);
            l[i].shadows = LightShadows.None;
        }
        return l;
    }

    void OnEnable() => NavAc(false);
    void OnDisable() => navOrnek.Remove();

    /// <summary>Kapi kirilinca acik yuruyus alanina gecer.</summary>
    public void NavAc(bool acik)
    {
        navOrnek.Remove();
        var d = acik && navAcik ? navAcik : nav;
        if (d) navOrnek = NavMesh.AddNavMeshData(d);
    }

    /// <summary>Verilen noktadaki baskin zemin (ayak sesi, toz rengi). Yapi ustunde degil, arazide gecerlidir.</summary>
    public Zemin ZeminAl(Vector3 p)
    {
        if (zemin == null || zemin.Length == 0 || !arazi) return Zemin.Cimen;
        var o = arazi.transform.position;
        float b = arazi.terrainData.size.x;
        int x = (int)((p.x - o.x) / b * zeminBoy), z = (int)((p.z - o.z) / b * zeminBoy);
        if (x < 0 || z < 0 || x >= zeminBoy || z >= zeminBoy) return Zemin.Cimen;
        return (Zemin)zemin[z * zeminBoy + x];
    }

    void Update()
    {
        if (atesIsik == null) return;
        float gece = Ortam.karanlik;
        for (int i = 0; i < atesIsik.Length; i++) atesIsik[i].intensity = (3.2f + 4.6f * gece) * Titre(i);
        for (int i = 0; i < mesaleIsik.Length; i++)
        {
            bool yanar = gece > .12f;
            if (mesaleIsik[i].enabled != yanar) mesaleIsik[i].enabled = yanar;
            if (yanar) mesaleIsik[i].intensity = 13f * Mathf.Clamp01(gece * 1.6f) * Titre(i + 31);
        }
        atesT += Time.deltaTime;
        if (atesT < .06f) return;
        atesT = 0;
        if (!KameraTakip.Dinleyici(out var k)) return;
        foreach (var a in atesler)
        {
            if (!a || (k - a.position).sqrMagnitude > 9000) continue;
            Efekt.Ates(a.position + Vector3.up * .22f, 1);
            if (UnityEngine.Random.value < .16f) Efekt.Duman(a.position + Vector3.up * 1.3f, .8f, new Color(.30f, .28f, .27f, .30f));
            if (UnityEngine.Random.value < .10f) Efekt.Kor(a.position + Vector3.up * .5f);
        }
        if (gece < .12f) return;
        foreach (var a in mesaleler)
            if (a && (k - a.position).sqrMagnitude < 5000) Efekt.Ates(a.position + Vector3.up * 2.12f, .42f);
    }

    static float Titre(int i) => .72f + .45f * Mathf.PerlinNoise(Time.time * 7, i * 9.1f);
}
