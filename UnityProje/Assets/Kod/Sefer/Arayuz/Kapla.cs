using UnityEngine;

/// <summary>Resmi oranini bozmadan ebeveynini tamamen kaplayacak bicimde buyutur (tasan kenar kirpilir).</summary>
public class Kapla : MonoBehaviour
{
    public float oran = 16f / 9;
    Vector2 son;

    void LateUpdate()
    {
        var r = (RectTransform)transform;
        var b = ((RectTransform)r.parent).rect.size;
        if (b == son) return;
        son = b;
        float h = Mathf.Max(b.y, b.x / oran), w = h * oran;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(w, h);
    }
}
