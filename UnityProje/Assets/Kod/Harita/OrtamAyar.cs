using System;
using UnityEngine;

/// <summary>Bir haritanin kendi iklimi ve isik karakteri (SahneKur yazar, Ortam okur).</summary>
[Serializable]
public class OrtamAyar
{
    public enum Iklim { Iliman, Orman, Bozkir, Kar, Dag }
    public Iklim iklim = Iklim.Iliman;
    [Tooltip("Sahnenin kendi saati ve havasi (hizli savas)")] public float saat = 10.5f;
    public int hava;
    [Tooltip("Gunes yolunun kuzeye gore donusu; sahne isigi guzel yandan gelsin diye")] public float yon;
    [Tooltip("Sahnenin kendi kar ortusu 0-1")] public float kar;
    [Tooltip("Acik havada mesafe sisi")] public float sis = .0016f;
    [Tooltip("Vadi/yer sisi")] public float yerSisi;
    public float yerSisiKotu;
    [Tooltip("Renk duzeltme: sicaklik -100..100, doygunluk, karsitlik")] public Vector3 renk = new Vector3(4, 0, 6);
    public float bulut = .46f;
}
