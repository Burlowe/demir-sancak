using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Ekrandaki yazilari ve dugmeleri otomatik denetler: kutudan tasma, ekran disi, ust uste binme, cok kucuk yazi, eksik harf.</summary>
public static class ArayuzDenetim
{
    static readonly Vector3[] k = new Vector3[4];

    /// <summary>Parcanin ekrandaki dikdortgeni (piksel).</summary>
    public static Rect Ekran(RectTransform r)
    {
        r.GetWorldCorners(k);
        return Rect.MinMaxRect(Mathf.Min(k[0].x, k[2].x), Mathf.Min(k[0].y, k[2].y), Mathf.Max(k[0].x, k[2].x), Mathf.Max(k[0].y, k[2].y));
    }

    /// <summary>Verilen noktada en ustteki tiklanabilir parca.</summary>
    public static GameObject Ustteki(Vector2 e)
    {
        var l = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = e }, l);
        return l.Count > 0 ? l[0].gameObject : null;
    }

    static Rect YaziKutu(TextMeshProUGUI t)
    {
        var b = t.textBounds;
        var a = t.rectTransform.TransformPoint(b.min);
        var c = t.rectTransform.TransformPoint(b.max);
        return Rect.MinMaxRect(a.x, a.y, c.x, c.y);
    }

    static bool Gizli(Component c)
    {
        foreach (var g in c.GetComponentsInParent<CanvasGroup>()) if (g.alpha < .3f) return true;
        foreach (var q in c.GetComponentsInParent<Canvas>()) if (!q.enabled) return true;
        return false;
    }

    static readonly string[] kok = { "pencere", "yerlesim", "ipucu", "mesaj", "ogretici", "ana", "hizli", "hazirlik", "yenisefer", "sayfa", "bildirimler", "sayi" };

    /// <summary>Ayni gorsel katmandaki yazilar karsilastirilir; acik pencerenin arkasindakiler sayilmaz.</summary>
    static Transform Katman(Transform t)
    {
        while (t.parent)
        {
            foreach (var a in kok) if (t.name.StartsWith(a)) return t;
            t = t.parent;
        }
        return t;
    }

    static string Kisa(string s) { s = s.Replace('\n', ' '); return s.Length > 46 ? s.Substring(0, 46) + "…" : s; }

    public static List<string> Bak()
    {
        Canvas.ForceUpdateCanvases();
        var r = new List<string>();
        var ek = new Rect(-1, -1, Screen.width + 2, Screen.height + 2);
        var l = new List<(TextMeshProUGUI t, Rect k, Transform kat)>();
        foreach (var t in Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
        {
            if (!t.enabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < .05f || Gizli(t)) continue;
            t.ForceMeshUpdate();
            float o = t.canvas.scaleFactor;
            var kt = YaziKutu(t);
            var m = t.GetComponentInParent<RectMask2D>();
            if (m)
            {
                var mr = Ekran((RectTransform)m.transform);
                if (!mr.Overlaps(kt)) continue;
                if (kt.yMin < mr.yMin - 1 || kt.yMax > mr.yMax + 1) continue;   // kaydirma siniri: yarim gorunen satir
            }
            var kr = Ekran(t.rectTransform);
            bool giris = t.GetComponentInParent<TMP_InputField>();
            if (!giris)
            {
                if (kt.width > kr.width + 3 * o) r.Add($"yazi enden tasiyor ({(kt.width - kr.width) / o:0} birim): \"{Kisa(t.text)}\"");
                else if (kt.height > kr.height + 5 * o) r.Add($"yazi boydan tasiyor ({(kt.height - kr.height) / o:0} birim): \"{Kisa(t.text)}\"");
                if (t.isTextTruncated) r.Add($"yazi kesik: \"{Kisa(t.text)}\"");
            }
            if (kt.xMin < ek.xMin || kt.yMin < ek.yMin || kt.xMax > ek.xMax || kt.yMax > ek.yMax) r.Add($"yazi ekran disinda: \"{Kisa(t.text)}\"");
            if (t.fontSize < 12.5f) r.Add($"yazi cok kucuk ({t.fontSize:0.0}): \"{Kisa(t.text)}\"");
            foreach (char c in t.GetParsedText()) if (c > 32 && c != 0x200B && c != 0xA0 && !t.font.HasCharacter(c, true, true)) { r.Add($"harf yok '{c}' (U+{(int)c:X4}): \"{Kisa(t.text)}\""); break; }
            l.Add((t, kt, Katman(t.transform)));
        }
        for (int i = 0; i < l.Count; i++)
            for (int j = i + 1; j < l.Count; j++)
            {
                if (l[i].kat != l[j].kat) continue;
                var a = l[i].k;
                var b = l[j].k;
                float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                float s = l[i].t.canvas.scaleFactor;
                if (ox > 3 * s && oy > 5 * s) r.Add($"yazilar ust uste: \"{Kisa(l[i].t.text)}\" ve \"{Kisa(l[j].t.text)}\"");
            }
        var d = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID).Where(b => !Gizli(b) && !b.GetComponentInParent<RectMask2D>()).ToList();
        foreach (var b in d)
        {
            var q = Ekran((RectTransform)b.transform);
            if (q.xMin < ek.xMin - 2 || q.yMin < ek.yMin - 2 || q.xMax > ek.xMax + 2 || q.yMax > ek.yMax + 2) r.Add($"dugme ekran disinda: {b.name}");
        }
        return r.Distinct().ToList();
    }
}
