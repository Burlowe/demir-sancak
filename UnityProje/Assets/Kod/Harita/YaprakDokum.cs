using UnityEngine;

/// <summary>Orman haritalarinda kameranin cevresine seyrek sonbahar yapragi birakir.</summary>
public class YaprakDokum : MonoBehaviour
{
    ParticleSystem p;
    float t;
    static readonly Color[] renkler = { new Color(.72f, .46f, .16f), new Color(.60f, .30f, .12f), new Color(.66f, .56f, .20f), new Color(.40f, .46f, .18f) };

    public void Kur(ParticleSystem s) => p = s;

    void Update()
    {
        t += Time.deltaTime;
        if (t < .12f || !KameraTakip.Dinleyici(out var k)) return;
        t = 0;
        var c = renkler[Random.Range(0, renkler.Length)];
        var e = new ParticleSystem.EmitParams
        {
            position = k + new Vector3(Random.Range(-16f, 16f), Random.Range(3f, 8f), Random.Range(-16f, 16f)),
            velocity = new Vector3(.8f, -.55f, .5f) * Random.Range(.7f, 1.3f),
            startLifetime = Random.Range(5f, 9f),
            startSize = Random.Range(.045f, .085f),
            startColor = new Color(c.r, c.g, c.b, 1),
            rotation3D = new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)),
        };
        p.Emit(e, 1);
    }
}
