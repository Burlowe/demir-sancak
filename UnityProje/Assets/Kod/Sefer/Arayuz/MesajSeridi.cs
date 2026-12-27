using TMPro;
using UnityEngine;

/// <summary>Eylemlerin kisa sonucu ("12 asker katıldı"): ekranlarin da ustunde, altta ortada belirir.</summary>
public class MesajSeridi
{
    readonly Canvas c;
    readonly CanvasGroup g;
    readonly RectTransform r;
    readonly TextMeshProUGUI t;
    float kalan;

    public MesajSeridi()
    {
        c = UI.Tuval("MesajTuval", 210);
        Object.Destroy(c.GetComponent<UnityEngine.UI.GraphicRaycaster>());
        r = UI.R(c.transform, "mesaj", new Vector2(.5f, 0), new Vector2(0, 92), new Vector2(620, 56));
        g = r.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0;
        g.blocksRaycasts = false;
        UI.Resim(UI.Dolu(r, "golge", -20, -22, -20, -18), "golge", null, true);
        UI.Resim(UI.Dolu(r, "zemin"), "ipucu", null, true);
        t = UI.Yazi(r, "", 22, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 50), TextAlignmentOptions.Center, UI.Krem, true);
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    public void Goster(string m, Color renk)
    {
        if (!c) return;
        if (renk == UI.Kirmizi) Ses.Cal2("hata", .6f);
        t.text = m;
        t.color = renk;
        r.sizeDelta = new Vector2(Mathf.Clamp(t.GetPreferredValues(m).x + 60, 260, 1200), 56);
        kalan = 1.8f + m.Length * .028f;
    }

    public void Adim(float dt)
    {
        if (!c) return;
        kalan -= dt;
        float h = kalan > 0 ? 1 : 0;
        if (g.alpha != h) g.alpha = Mathf.MoveTowards(g.alpha, h, dt * 6);
    }

    public void Yok() { if (c) Object.Destroy(c.gameObject); }
}
