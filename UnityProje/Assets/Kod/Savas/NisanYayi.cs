using UnityEngine;

/// <summary>Oyuncu yay gererken okun gidecegi kavisi ince bir cizgiyle gosterir; tam gerilince belirginlesir. Efsane zorlugunda gizlidir.</summary>
public class NisanYayi : MonoBehaviour
{
    const int Nokta = 26;
    const float Adim = .055f;
    const float AzamiYol = 48;

    LineRenderer cizgi;
    readonly Vector3[] p = new Vector3[Nokta];
    float saydam;

    void Awake()
    {
        cizgi = gameObject.AddComponent<LineRenderer>();
        cizgi.sharedMaterial = Varliklar.I.duzMat;
        cizgi.widthMultiplier = .022f;
        cizgi.numCapVertices = 0;
        cizgi.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cizgi.receiveShadows = false;
        cizgi.enabled = false;
    }

    /// <summary>Mermi hareketinin aynisini ileriye dogru hesaplar.</summary>
    public void Guncelle(Savasci s, bool goster, float dt)
    {
        bool acik = goster && s && s.Canli && s.eylem == Eylem.YayGer && s.ger > .45f && Savas.Zorluk < 2;
        saydam = Mathf.MoveTowards(saydam, acik ? Mathf.InverseLerp(.45f, 1, s.ger) * .5f : 0, dt * 3);
        cizgi.enabled = saydam > .01f && s;
        if (!cizgi.enabled) return;
        var t = s.Sil;
        Vector3 y = s.atisYon.normalized;
        Vector3 k = s.kGogus.position + y * .75f + Vector3.up * .18f;
        Vector3 v = y * (t.mermiHiz * Mathf.Lerp(.35f, 1, s.ger)) + (s.Atli ? s.binek.HizVek * .8f : s.hiz * .5f);
        int n = 0;
        float yol = 0;
        for (; n < Nokta; n++)
        {
            p[n] = k;
            v += Vector3.down * (9.81f * Adim);
            v *= 1 - .035f * Adim;
            Vector3 b = k + v * Adim;
            yol += (b - k).magnitude;
            bool carpti = yol > AzamiYol || Physics.Linecast(k, b, Savas.DuvarMaske);
            k = b;
            if (carpti)
            {
                n++;
                break;
            }
        }
        cizgi.positionCount = n;
        cizgi.SetPositions(p);
        cizgi.startColor = new Color(1, .95f, .8f, 0);
        cizgi.endColor = new Color(1, .85f, .5f, saydam);
    }
}
