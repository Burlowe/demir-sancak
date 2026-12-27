using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Surukle birak: envanterdeki esyayi yuvaya tasir. Suruklenirken imlecte esyanin resmi gezer.</summary>
public class Tasi : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public Func<int> sira;
    public Func<Sprite> resim;
    public static int Tasinan = -1;
    RectTransform hayalet;

    public void OnBeginDrag(PointerEventData e)
    {
        var s = resim?.Invoke();
        if (!s) return;
        Tasinan = sira();
        var c = GetComponentInParent<Canvas>().rootCanvas;
        hayalet = UI.R(c.transform, "tasinan", Vector2.zero, Vector2.zero, new Vector2(84, 84), new Vector2(.5f, .5f));
        var i = UI.Resim(hayalet, null, new Color(1, 1, 1, .85f));
        i.sprite = s;
        i.preserveAspect = true;
        OnDrag(e);
    }

    public void OnDrag(PointerEventData e) { if (hayalet) hayalet.position = e.position; }

    public void OnEndDrag(PointerEventData e)
    {
        if (hayalet) Destroy(hayalet.gameObject);
        Tasinan = -1;
    }

    void OnDisable() { if (hayalet) Destroy(hayalet.gameObject); }
}
