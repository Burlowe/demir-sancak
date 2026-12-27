using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tiklanan ya da surklenen noktayi alan icinde 0-1 koordinatla bildirir (kucuk harita icin).</summary>
public class TiklamaAlani : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public Action<Vector2> tik;
    public void OnPointerDown(PointerEventData e) => Git(e);
    public void OnDrag(PointerEventData e) => Git(e);

    void Git(PointerEventData e)
    {
        var r = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(r, e.position, e.pressEventCamera, out var p)) return;
        var b = r.rect;
        tik?.Invoke(new Vector2(Mathf.Clamp01((p.x - b.xMin) / b.width), Mathf.Clamp01((p.y - b.yMin) / b.height)));
    }
}
