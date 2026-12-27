using UnityEngine;
using UnityEngine.UI;

/// <summary>Boyu ne olursa olsun dokuyu ayni olcekte doseyen zemin (2 piksel = 1 birim).</summary>
public class DokuZemin : RawImage
{
    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        Olc();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Olc();
    }

    void Olc()
    {
        if (!texture) return;
        var b = rectTransform.rect.size;
        uvRect = new Rect(0, 1 - b.y * UI.DilimK / texture.height, b.x * UI.DilimK / texture.width, b.y * UI.DilimK / texture.height);
    }
}
