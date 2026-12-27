using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Yerdeki isaretler: secim halkalari, oyuncunun yol cizgisi ve hedefi, gorev hedefleri.</summary>
public sealed class DunyaIsaretler
{
    readonly DunyaGorunum d;
    readonly Mesh disk;
    readonly Mesh yol;
    readonly Material mHalka, mOyuncu, mYol, mHedef, mGorev;
    readonly List<Vector3> kose = new List<Vector3>(2048);
    readonly List<Vector2> uv = new List<Vector2>(2048);
    readonly List<int> ix = new List<int>(6144);
    readonly List<Vector2> nokta = new List<Vector2>(512);
    static readonly Color IYI = new Color(1, .84f, .46f, .95f), KOTU = new Color(1, .36f, .24f, .95f), NOTR = new Color(.93f, .90f, .80f, .9f);

    public DunyaIsaretler(DunyaGorunum g, Material m)
    {
        d = g;
        disk = Disk(28);
        yol = new Mesh { name = "Yol", indexFormat = IndexFormat.UInt32 };
        yol.MarkDynamic();
        Material M(float tur, float kal, float yuk) { var r = new Material(m); r.SetFloat("_Tur", tur); r.SetFloat("_Kal", kal); r.SetFloat("_Yuk", yuk); return r; }
        mHalka = M(0, .035f, .16f);
        mOyuncu = M(0, .045f, .14f);
        mYol = M(1, 0, .16f);
        mHedef = M(2, 0, .18f);
        mGorev = M(0, .05f, .16f);
    }

    public void Birak()
    {
        Object.Destroy(disk);
        Object.Destroy(yol);
        foreach (var m in new[] { mHalka, mOyuncu, mYol, mHedef, mGorev }) Object.Destroy(m);
    }

    static Mesh Disk(int n)
    {
        var p = new Vector3[(n + 1) * (n + 1)];
        var u = new Vector2[p.Length];
        var t = new int[n * n * 6];
        int k = 0;
        for (int y = 0; y <= n; y++)
            for (int x = 0; x <= n; x++)
            {
                int i = y * (n + 1) + x;
                u[i] = new Vector2(x / (float)n, y / (float)n);
                p[i] = new Vector3(u[i].x * 2 - 1, 0, u[i].y * 2 - 1);
                if (x == n || y == n) continue;
                t[k++] = i; t[k++] = i + n + 1; t[k++] = i + n + 2; t[k++] = i; t[k++] = i + n + 2; t[k++] = i + 1;
            }
        return new Mesh { name = "Disk", vertices = p, uv = u, triangles = t, bounds = new Bounds(Vector3.zero, new Vector3(2, 60, 2)) };
    }

    void Ciz(Mesh m, Material mt, Matrix4x4 M)
    {
        var rp = new RenderParams(mt) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = DunyaCizim.Dunya };
        Graphics.RenderMesh(rp, m, 0, M);
    }

    void Halka(Material m, Vector2 p, float r, Color c)
    {
        m.SetColor("_Renk", c);
        m.SetFloat("_Kal", Mathf.Lerp(.10f, .75f, d.kamera.Oran) / r);
        Ciz(disk, m, Matrix4x4.TRS(new Vector3(p.x, 0, p.y), Quaternion.identity, new Vector3(r, 1, r)));
    }

    public void Guncelle()
    {
        var m = d.motor;
        var o = m.OyuncuGrup;
        var v = d.gruplar.Bul(o.id);
        if (v != null && v.gorun > .3f) Halka(mOyuncu, v.p - new Vector2(Mathf.Sin(v.yon * Mathf.Deg2Rad), Mathf.Cos(v.yon * Mathf.Deg2Rad)) * .8f, 3.1f * d.FigurBuyut, new Color(1, .86f, .50f, .72f));
        // imlec altindaki
        if (d.ustGrup >= 0)
        {
            var g = d.gruplar.Bul(d.ustGrup);
            if (g != null) Halka(mHalka, g.p - new Vector2(Mathf.Sin(g.yon * Mathf.Deg2Rad), Mathf.Cos(g.yon * Mathf.Deg2Rad)) * .8f, 3.2f * d.FigurBuyut, d.OyuncuyaDusman(g.g.devlet) ? KOTU : NOTR);
        }
        else if (d.ustYerlesim >= 0) Halka(mHalka, DunyaUret.Yerler[d.ustYerlesim].p, d.veri.yaricap[d.ustYerlesim] * 1.22f, d.OyuncuyaDusman(m.Yer(d.ustYerlesim).devlet) ? KOTU : IYI);
        else if (d.ustKamp >= 0) Halka(mHalka, DunyaUret.Kamplar[d.ustKamp].p, 7.6f, KOTU);
        Yol(o);
        foreach (var g in m.d.gorevler)
        {
            if (g.durum != GorevDurum.Aktif || !g.izlenen) continue;
            var h = m.GorevHedefi(g);
            if (!h.HasValue) continue;
            // hedef birlikse cizilen (yumusatilmis) yerini izle
            var hg = g.hedefGrup >= 0 ? d.gruplar.Bul(g.hedefGrup) : null;
            float nabiz = Mathf.Sin(Time.time * 2.4f) * .5f;
            Halka(mGorev, hg != null ? hg.p : h.Value, (hg != null ? 3.6f * d.FigurBuyut : g.hedefYer >= 0 && g.hedefKamp < 0 ? d.veri.yaricap[g.hedefYer] * 1.2f : 7.4f) + nabiz, new Color(1, .80f, .26f, .85f));
        }
    }

    void Yol(Grup o)
    {
        if (o.yerlesim >= 0 || o.hedefTur == HedefTur.Yok || o.durum == GrupDurum.Bekle && o.yol == null) return;
        var v = d.gruplar.Bul(o.id);
        if (v == null) return;
        nokta.Clear();
        nokta.Add(v.p);
        if (o.yol != null && o.yol.Count > 0) for (int i = Mathf.Clamp(o.yolI, 0, o.yol.Count - 1); i < o.yol.Count; i++) { if (i == 0 && o.yol.Count > 1) continue; nokta.Add(o.yol[i]); }
        else nokta.Add(o.hedef);
        if (nokta.Count < 2) return;
        bool dusman = o.hedefTur == HedefTur.Kamp || o.hedefTur == HedefTur.Grup && d.OyuncuyaDusman(d.motor.GrupBul(o.hedefId)?.devlet ?? -1) || o.hedefTur == HedefTur.Yerlesim && d.OyuncuyaDusman(d.motor.Yer(o.hedefId)?.devlet ?? -1);
        var c = dusman ? KOTU : IYI;
        float en = Mathf.Lerp(.26f, 1.7f, d.kamera.Oran), top = 0;
        for (int i = 1; i < nokta.Count; i++) top += (nokta[i] - nokta[i - 1]).magnitude;
        kose.Clear();
        uv.Clear();
        ix.Clear();
        // koseleri yumusat: iki kez Chaikin
        for (int t = 0; t < 2 && nokta.Count > 2 && nokta.Count < 200; t++)
        {
            int n = nokta.Count;
            for (int i = 0; i < n - 1; i++)
            {
                nokta.Add(Vector2.Lerp(nokta[i], nokta[i + 1], i == 0 ? 0 : .25f));
                nokta.Add(Vector2.Lerp(nokta[i], nokta[i + 1], i == n - 2 ? 1 : .75f));
            }
            nokta.RemoveRange(0, n);
        }
        float s = -top, adim = Mathf.Max(.9f, top / 480);                 // seritler hedefe gore sabit dursun
        for (int i = 1; i < nokta.Count; i++)
        {
            Vector2 a = nokta[i - 1], b = nokta[i], y = b - a;
            float L = y.magnitude;
            if (L < .01f) continue;
            y /= L;
            var yan = new Vector2(y.y, -y.x) * en;
            int n = Mathf.Max(1, Mathf.CeilToInt(L / adim));
            for (int k = i == 1 ? 0 : 1; k <= n; k++)
            {
                var p = a + y * (L * k / n);
                float u = (s + L * k / n) / (en * 3.4f);
                Vector2 p0 = p - yan, p1 = p + yan;
                float h = d.Konum3(p).y;
                kose.Add(new Vector3(p0.x, Mathf.Max(h, d.ZeminY(p0)), p0.y));
                kose.Add(new Vector3(p1.x, Mathf.Max(h, d.ZeminY(p1)), p1.y));
                uv.Add(new Vector2(u, -1));
                uv.Add(new Vector2(u, 1));
                int q = kose.Count;
                if (q < 4) continue;
                ix.Add(q - 4); ix.Add(q - 2); ix.Add(q - 1); ix.Add(q - 4); ix.Add(q - 1); ix.Add(q - 3);
            }
            s += L;
        }
        yol.Clear();
        yol.SetVertices(kose);
        yol.SetUVs(0, uv);
        yol.SetTriangles(ix, 0, false);
        yol.bounds = DunyaCizim.Dunya;
        mYol.SetColor("_Renk", c);
        Ciz(yol, mYol, Matrix4x4.identity);
        if (o.hedefTur == HedefTur.Nokta)
        {
            var h = nokta[nokta.Count - 1];
            float r = Mathf.Lerp(1.5f, 7, d.kamera.Oran);
            mHedef.SetColor("_Renk", c);
            Ciz(disk, mHedef, Matrix4x4.TRS(new Vector3(h.x, 0, h.y), Quaternion.identity, new Vector3(r, 1, r)));
        }
    }
}
