using UnityEngine;

/// <summary>Soguk havada kameraya yakin askerlerin agzindan ritmik buhar cikarir.</summary>
public class NefesSurucu : MonoBehaviour
{
    int sira;
    float t;

    void Update()
    {
        if (!Ortam.soguk || !Savas.I || Ayarlar.efekt == 0) return;
        t += Time.deltaTime;
        if (t < .04f) return;
        t = 0;
        var l = Savas.I.hepsi;
        if (l.Count == 0 || !KameraTakip.Dinleyici(out var k)) return;
        int n = Mathf.Min(6, l.Count);
        for (int i = 0; i < n; i++)
        {
            sira = (sira + 1) % l.Count;
            var s = l[sira];
            if (!s || !s.Canli || !s.kBas || (s.Konum - k).sqrMagnitude > 196) continue;
            // her askerin kendi soluk ritmi
            float faz = Mathf.Repeat(Time.time * (s.hiz.sqrMagnitude > 9 ? .55f : .30f) + sira * .37f, 1);
            if (faz < .16f) Efekt.Nefes(s.kBas.position + s.Ileri * .13f + Vector3.up * .05f, s.Ileri);
        }
    }
}
