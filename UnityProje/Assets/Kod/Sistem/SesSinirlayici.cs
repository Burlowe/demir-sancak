using UnityEngine;

/// <summary>Son karisim: mekan yankisini ekler, tepeleri sinirlar (kalabalik savasta toplanan sesler catlamasin). Dinleyicinin ustunde calisir.</summary>
public class SesSinirlayici : MonoBehaviour
{
    const float Tavan = .92f;
    float kazanc = 1;
    /// <summary>Son islenen parcanin tepe degeri ve uygulanan en dusuk kazanc (test icin).</summary>
    public volatile float tepe, enDusuk = 1;
    /// <summary>Kayit aciksa (-seskayit) son karisim buraya da verilir.</summary>
    public static SesKayit kayit;

    void OnAudioFilterRead(float[] veri, int kanal)
    {
        // Parcanin tepesine gore hedef kazanc; parca boyunca dogrusal gecis (tik yapmaz), kalan tasma yumusak doyumla tutulur.
        SesYanki.Isle(veri, kanal);
        float t = 0;
        for (int k = 0; k < veri.Length; k++)
        {
            float a = veri[k] < 0 ? -veri[k] : veri[k];
            if (a > t) t = a;
        }
        float hedef = t > Tavan ? Tavan / t : 1;
        float yeni = hedef < kazanc ? hedef : Mathf.Min(hedef, kazanc + .04f);
        int adet = veri.Length / kanal, gecis = Mathf.Min(adet, 128);
        for (int n = 0; n < adet; n++)
        {
            float g = n < gecis ? kazanc + (yeni - kazanc) * n / gecis : yeni;
            for (int c = 0; c < kanal; c++)
            {
                float x = veri[n * kanal + c] * g;
                if (x > Tavan) x = Tavan + (1 - Tavan) * (1 - 1 / (1 + (x - Tavan) / (1 - Tavan)));
                else if (x < -Tavan) x = -Tavan - (1 - Tavan) * (1 - 1 / (1 + (-x - Tavan) / (1 - Tavan)));
                veri[n * kanal + c] = x;
            }
        }
        kazanc = yeni;
        tepe = t;
        if (yeni < enDusuk) enDusuk = yeni;
        kayit?.Al(veri);
    }
}
