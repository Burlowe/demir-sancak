using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Fareyle surukleme miktarini bildirir (karakter dondurme) ve tekerlek hareketini iletir.</summary>
public class SurukleAlani : MonoBehaviour, IDragHandler, IScrollHandler
{
    public Action<Vector2> surukle;
    public Action<float> teker;
    public void OnDrag(PointerEventData e) => surukle?.Invoke(e.delta * (1080f / Mathf.Max(1, Screen.height)));
    public void OnScroll(PointerEventData e) => teker?.Invoke(e.scrollDelta.y);
}
