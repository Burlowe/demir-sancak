using UnityEngine;

/// <summary>Goletteki patenciler: elips ve sekiz cizen kucuk figurler, viraja yatar, ara sira kendi cevresinde doner.</summary>
public class YilbasiPatenci : MonoBehaviour
{
    const int N = 7;
    readonly Transform[] t = new Transform[N];
    readonly float[] faz = new float[N], don = new float[N];
    Vector3 c;

    public void Kur(Vector3 merkez, Transform kok)
    {
        c = merkez;
        string[] ad = { "mini_kayakci_a", "mini_kayakci_b", "mini_kayakci_c" };
        for (int i = 0; i < N; i++)
        {
            var g = YilbasiSus.Koy(ad[i % 3], c, 0, i % 3 == 1 ? .82f : 1.02f, kok);
            if (!g) return;
            t[i] = g.transform;
            faz[i] = i * 2.4f;
        }
    }

    Vector3 Yer(int i, float f)
    {
        if (i == N - 1) return c + new Vector3(Mathf.Sin(f) * .7f, 0, Mathf.Cos(f) * .5f);   // ortada donen
        float ra = 1.75f + i * .56f, rb = ra * .78f, dal = 1 + .06f * Mathf.Sin(f * 3 + i * 2);
        return c + new Vector3(Mathf.Sin(f) * ra * dal, 0, Mathf.Cos(f) * rb * dal);          // herkes ayni yone, kendi kulvarinda
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < N; i++)
        {
            if (!t[i]) continue;
            faz[i] += dt * (1.25f - i * .13f);
            var p = Yer(i, faz[i]);
            var h = Yer(i, faz[i] + .05f) - p;
            var h2 = Yer(i, faz[i] + .10f) - Yer(i, faz[i] + .05f);
            float vir = Vector3.SignedAngle(h, h2, Vector3.up);
            float don_ = Mathf.Repeat(faz[i] * .21f + i * .37f, 1);
            don[i] = (don_ > .92f && i % 2 == 0 || i == N - 1 && don_ > .3f) ? don[i] + dt * 620 : Mathf.MoveTowardsAngle(don[i] % 360, 0, dt * 500);
            float itme = Mathf.Sin(faz[i] * 6);
            t[i].SetPositionAndRotation(p, Quaternion.LookRotation(h) * Quaternion.Euler(4 + itme * 3, don[i], -Mathf.Clamp(vir * 2.2f, -16, 16) + itme * 4));
        }
    }
}
