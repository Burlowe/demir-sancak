using System;
using UnityEngine;

/// <summary>Nesne yok olunca bir is yapar (onizleme sahnesi, yerlesim goruntusu gibi kaynaklari birakmak icin).</summary>
public class YokOlunca : MonoBehaviour
{
    public Action is_;
    void OnDestroy() => is_?.Invoke();
}
