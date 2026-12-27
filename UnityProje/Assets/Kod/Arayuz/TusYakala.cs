using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Yeniden atama sirasinda basilan ilk tusu yakalar. Esc ya da fare tiklamasi vazgecirir (Key.None doner).</summary>
public class TusYakala : MonoBehaviour
{
    Action<Key> bitti;
    int kare;
    /// <summary>Tus beklenirken diger kisayollar (Esc dahil) calismamali.</summary>
    public static bool Bekliyor => Time.frameCount <= sonKare;
    static int sonKare = -1;

    public static void Bekle(GameObject g, Action<Key> f)
    {
        if (g.TryGetComponent<TusYakala>(out var e)) Destroy(e);
        var t = g.AddComponent<TusYakala>();
        t.bitti = f;
        t.kare = Time.frameCount;
    }

    void Update()
    {
        sonKare = Time.frameCount + 1;
        var k = Keyboard.current;
        if (k == null || Time.frameCount == kare) return;
        if (k.escapeKey.wasPressedThisFrame || Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) { Son(Key.None); return; }
        foreach (var t in k.allKeys)
        {
            if (t == null || !t.wasPressedThisFrame || !TusAyar.Atanabilir(t.keyCode)) continue;
            Son(t.keyCode);
            return;
        }
    }

    void Son(Key y)
    {
        var f = bitti;
        bitti = null;
        Destroy(this);
        f?.Invoke(y);
    }
}
