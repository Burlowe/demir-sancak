using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Surukle birakta hedef yuva.</summary>
public class Birak : MonoBehaviour, IDropHandler
{
    public Action<int> is_;
    public void OnDrop(PointerEventData e) { if (Tasi.Tasinan >= 0) { int s = Tasi.Tasinan; Tasi.Tasinan = -1; is_?.Invoke(s); } }
}
