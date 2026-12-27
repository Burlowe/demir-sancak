using System;
using UnityEngine;

/// <summary>Pencere acilis/kapanis canlandirmasi: kisa solma ve hafif buyume. Bitince kendini durdurur.</summary>
public class Acilis : MonoBehaviour
{
    CanvasGroup g;
    Transform govde;
    float t;
    bool kapaniyor;
    Action bitti;
    const float SURE = .15f;

    public static Acilis Ekle(GameObject o, Transform govde)
    {
        var a = o.AddComponent<Acilis>();
        a.g = o.AddComponent<CanvasGroup>();
        a.govde = govde;
        a.Uygula(0);
        return a;
    }

    public void Kapat(Action son)
    {
        if (kapaniyor) return;
        kapaniyor = true;
        bitti = son;
        t = SURE;
        g.interactable = false;
        g.blocksRaycasts = false;
        enabled = true;
    }

    void Update()
    {
        t += Mathf.Min(Time.unscaledDeltaTime, .05f) * (kapaniyor ? -1.4f : 1);
        Uygula(Mathf.Clamp01(t / SURE));
        if (kapaniyor && t <= 0) { enabled = false; bitti?.Invoke(); }
        else if (!kapaniyor && t >= SURE) enabled = false;
    }

    void Uygula(float o)
    {
        float y = 1 - (1 - o) * (1 - o);
        g.alpha = y;
        if (govde) govde.localScale = Vector3.one * Mathf.Lerp(.972f, 1, y);
    }
}
