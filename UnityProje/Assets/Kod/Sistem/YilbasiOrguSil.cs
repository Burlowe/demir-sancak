using UnityEngine;

/// <summary>Calisma aninda uretilen girland orgulerini nesneyle birlikte siler (bellek sizmasin).</summary>
public class YilbasiOrguSil : MonoBehaviour
{
    [System.NonSerialized] public Mesh[] orgu;

    void OnDestroy()
    {
        if (orgu == null) return;
        foreach (var m in orgu) if (m) Destroy(m);
    }
}
