using UnityEngine;
using UnityEngine.UI;

/// <summary>Menude tek orguyle cizilen kar yagisi (tane basina nesne yok, ayirma yok).</summary>
public class KarYagisi : MaskableGraphic
{
    struct Tane { public Vector2 p; public float hiz, boy, salin, faz, a; }
    Tane[] t = new Tane[0];
    Sprite sp;

    public override Texture mainTexture => sp ? sp.texture : base.mainTexture;

    public void Kur(int adet)
    {
        sp = UI.S("yb_kar");
        raycastTarget = false;
        color = Color.white;
        t = new Tane[adet];
        for (int i = 0; i < adet; i++)
        {
            float d = Random.value;
            t[i] = new Tane { p = new Vector2(Random.value, Random.value), hiz = Mathf.Lerp(.022f, .062f, d), boy = Mathf.Lerp(3.5f, 11, d * d), salin = Random.Range(6f, 26f), faz = Random.value * 6.28f, a = Mathf.Lerp(.35f, .85f, d) };
        }
        SetMaterialDirty();
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        for (int i = 0; i < t.Length; i++)
        {
            var q = t[i];
            q.p.y -= q.hiz * dt;
            q.p.x += dt * .006f;
            if (q.p.y < -.02f) { q.p.y = 1.02f; q.p.x = Random.value; }
            if (q.p.x > 1.02f) q.p.x = -.02f;
            t[i] = q;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!sp) return;
        var r = rectTransform.rect;
        float z = Time.unscaledTime;
        for (int i = 0; i < t.Length; i++)
        {
            var q = t[i];
            float x = r.xMin + q.p.x * r.width + Mathf.Sin(z * .6f + q.faz) * q.salin, y = r.yMin + q.p.y * r.height, b = q.boy;
            Color32 c = new Color(1, 1, 1, q.a);
            int o = i * 4;
            vh.AddVert(new Vector3(x - b, y - b), c, new Vector4(0, 0));
            vh.AddVert(new Vector3(x - b, y + b), c, new Vector4(0, 1));
            vh.AddVert(new Vector3(x + b, y + b), c, new Vector4(1, 1));
            vh.AddVert(new Vector3(x + b, y - b), c, new Vector4(1, 0));
            vh.AddTriangle(o, o + 1, o + 2);
            vh.AddTriangle(o, o + 2, o + 3);
        }
    }
}
