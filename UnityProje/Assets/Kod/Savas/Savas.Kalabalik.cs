using UnityEngine;

/// <summary>Kalabalik: bedenlerin birbirini itmesi ve bir hedefin cevresindeki saldiran halkasi.</summary>
public partial class Savas
{
    const float YayaR = .43f, DusmanPay = .10f, AtYaricap = .54f, AtUzun = .72f;

    float halkaT;

    // ---------------------------------------------------------------- saldiran halkasi
    /// <summary>
    /// Kim kimi hedefliyor? Hedefe en yakinlar halkada ilk siralari alir ve dovusur; geri kalanlar ikinci sirada bekler ya da baska hedef arar.
    /// </summary>
    void HalkaKur()
    {
        halkaT = .22f;
        for (int i = 0; i < izgara.n; i++) izgara.hep[i].s.saldiranSay = 0;
        for (int i = 0; i < izgara.n; i++)
        {
            var s = izgara.hep[i].s;
            var y = s.yz;
            if (y == null) continue;
            y.halkaSira = 0;
            var h = y.hedef;
            if (h == null || !h.Canli) continue;
            float d = Geo.DuzKare(h.Konum, s.Konum);
            if (d > 30) continue;
            h.saldiranSay++;
            y.halkaD = d;
        }
        for (int i = 0; i < izgara.n; i++) SiraVer(izgara.hep[i].s);
    }

    /// <summary>Ayni hedefe benden yakin kac kisi var?</summary>
    void SiraVer(Savasci s)
    {
        var y = s.yz;
        if (y == null || y.hedef == null || y.hedef.saldiranSay < 3) return;
        Vector3 k = y.hedef.Konum;
        int cx0 = izgara.HucreX(k.x - 3);
        int cx1 = izgara.HucreX(k.x + 3);
        int cz0 = izgara.HucreZ(k.z - 3);
        int cz1 = izgara.HucreZ(k.z + 3);
        int n = 0;
        for (int cz = cz0; cz <= cz1; cz++)
        {
            for (int cx = cx0; cx <= cx1; cx++)
            {
                for (int i = izgara.HucreBas(cx, cz); i >= 0; i = izgara.Sonraki(i))
                {
                    var q = izgara.hep[i].s.yz;
                    if (q != null && q != y && q.hedef == y.hedef && q.halkaD < y.halkaD) n++;
                }
            }
        }
        y.halkaSira = n;
    }

    // ---------------------------------------------------------------- itme
    /// <summary>Her cift bir kez ele alinir; agir olan az, hafif olan cok kayar.</summary>
    void Itis()
    {
        for (int i = 0; i < izgara.n; i++)
        {
            ref var a = ref izgara.hep[i];
            if (!ItilirMi(a.s)) continue;
            bool at = a.s.Atli;
            float r = at ? 2.9f : 1.45f;
            int cx0 = izgara.HucreX(a.x - r);
            int cx1 = izgara.HucreX(a.x + r);
            int cz0 = izgara.HucreZ(a.z - r);
            int cz1 = izgara.HucreZ(a.z + r);
            for (int cz = cz0; cz <= cz1; cz++)
            {
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    for (int j = izgara.HucreBas(cx, cz); j >= 0; j = izgara.Sonraki(j))
                    {
                        if (j == i) continue;
                        ref var b = ref izgara.hep[j];
                        bool bAt = b.s.Atli;
                        // yaya-yaya ve at-at ciftleri bir kez; yaya-at cifti yayanin gozunden
                        if (at == bAt && j > i || at && !bAt) continue;
                        if (!ItilirMi(b.s)) continue;
                        if (at) AtAtItis(a.s.binek, b.s.binek);
                        else if (bAt) YayaAtItis(ref a, b.s.binek);
                        else YayaYayaItis(ref a, ref b);
                    }
                }
            }
        }
    }

    static bool ItilirMi(Savasci s)
    {
        var e = s.eylem;
        return e != Eylem.Yerde && e != Eylem.Tirman && e != Eylem.Bin && e != Eylem.In && e != Eylem.Olu;
    }

    static void YayaYayaItis(ref Izgara.Kayit a, ref Izgara.Kayit b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        float r = YayaR * 2 + (a.takim != b.takim ? DusmanPay : 0);
        float d2 = x * x + z * z;
        if (d2 >= r * r || Mathf.Abs(a.y - b.y) > 1.6f) return;
        float d = Mathf.Sqrt(d2);
        if (d < .02f)
        {
            x = .01f;
            z = .01f * ((a.s.tohum & 1) == 0 ? 1 : -1);
            d = .0141f;
        }
        float ma = a.s.yuk + 60;
        float mb = b.s.yuk + 60;
        float k = (r - d) * .5f * 1.3f / d / (ma + mb);
        a.s.itme += new Vector3(x * k * mb, 0, z * k * mb);
        b.s.itme -= new Vector3(x * k * ma, 0, z * k * ma);
    }

    static void YayaAtItis(ref Izgara.Kayit a, Binek at)
    {
        Vector3 p = at.Konum;
        Vector3 ile = at.Ileri;
        float dx = a.x - p.x;
        float dz = a.z - p.z;
        float boy = dx * ile.x + dz * ile.z;
        float yan = dx * ile.z - dz * ile.x;
        float ax = .62f - Mathf.Abs(yan);
        if (ax <= 0 || Mathf.Abs(boy) >= 1.25f || Mathf.Abs(a.y - p.y) >= 1.8f || at.hizi >= 4) return;
        float g = Mathf.Min(ax, .25f) * .6f * (yan >= 0 ? 1 : -1);
        a.s.itme += new Vector3(ile.z * g, 0, -ile.x * g);
    }

    static void AtAtItis(Binek a, Binek b)
    {
        Vector3 d0 = Geo.Duz(a.Konum - b.Konum);
        if (d0.sqrMagnitude > 8.5f) return;
        float eb = 0;
        Vector3 ey = default;
        for (int u = -1; u <= 1; u += 2)
        {
            for (int w = -1; w <= 1; w += 2)
            {
                Vector3 d = d0 + a.Ileri * (u * AtUzun) - b.Ileri * (w * AtUzun);
                float m = d.magnitude;
                float r = AtYaricap * 2 - m;
                if (r <= eb) continue;
                eb = r;
                ey = d / Mathf.Max(m, .01f);
            }
        }
        if (eb <= 0) return;
        a.itme += ey * (eb * .6f);
        b.itme -= ey * (eb * .6f);
    }
}
