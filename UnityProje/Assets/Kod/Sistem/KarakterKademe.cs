using UnityEngine;

/// <summary>
/// Ayrinti kademesi bekcisi: kamera bir karede uzaga atlarsa (sinematik, asker degistirme) butun kademeleri ayni karede yeniler;
/// savas dongusunun yonetmedigi karakterleri (menu, seyirci) sirayla gunceller.
/// </summary>
[DefaultExecutionOrder(1000)]
public class KarakterKademe : MonoBehaviour
{
    const float Atlama = 6;
    static KarakterKademe i;
    Vector3 onceki;
    int sira;
    Camera kam;

    public static void Hazirla()
    {
        if (i || !Application.isPlaying) return;
        i = new GameObject("KarakterKademe").AddComponent<KarakterKademe>();
    }
    void LateUpdate()
    {
        if (!kam) kam = Camera.main;
        if (!kam) return;
        var p = kam.transform.position;
        var l = KarakterGorunum.hepsi;
        float lk = Ayarlar.LodK;
        if ((p - onceki).sqrMagnitude > Atlama * Atlama)
        {
            onceki = p;
            for (int k = 0; k < l.Count; k++) Yenile(l[k], p, lk);
            return;
        }
        onceki = p;
        int n = Mathf.Min(l.Count, 4);
        for (int k = 0; k < n; k++)
        {
            sira = (sira + 1) % l.Count;
            if (l[sira] && Time.frameCount - l[sira].sonKare > 90) Yenile(l[sira], p, lk);
        }
    }
    static void Yenile(KarakterGorunum k, Vector3 p, float lk)
    {
        if (k && k.isActiveAndEnabled) k.Sec(Vector3.Distance(k.transform.position, p), lk, !k.Olu);
    }
}
