using UnityEngine;

/// <summary>Atin ayrinti kademesi ve golgesi (Savas.Gorunum sirayla cagirir).</summary>
public partial class Binek
{
    KarakterGorunum gor;

    public void Gorunum(float uz, float lk)
    {
        uzaklik = uz;
        if (!gor) gor = smr.GetComponentInParent<KarakterGorunum>();
        lodS = gor.Sec(uz, lk, Canli);
        gor.Durum(1 - Mathf.Clamp01(can / canMax), Canli ? Mathf.Clamp01(hizi / 14) : 0);
    }
}
