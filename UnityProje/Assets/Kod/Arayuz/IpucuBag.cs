using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Ipucu icerigi: baslik, alt baslik, govde ve istenirse karsilastirma sutunu.</summary>
public class IpucuVeri
{
    public string baslik, alt, metin, dip;
    public Color renk = UI.Altin;
    public IpucuVeri kiyas;   // yaninda gosterilecek ikinci kart (kusanilan esya gibi)

    public IpucuVeri() { }
    public IpucuVeri(string b, string m, string a = null) { baslik = b; metin = m; alt = a; }
}

/// <summary>Bir arayuz parcasina ipucu baglar; imlec ustundeyken gosterilir.</summary>
public class IpucuBag : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Func<IpucuVeri> veri;
    bool acik;

    public static void Bagla(GameObject g, Func<string> metin) => Bagla(g, () => { var m = metin(); return string.IsNullOrEmpty(m) ? null : new IpucuVeri(null, m); });
    public static void Bagla(GameObject g, string baslik, Func<string> metin) => Bagla(g, () => new IpucuVeri(baslik, metin()));

    public static void Bagla(GameObject g, Func<IpucuVeri> v)
    {
        if (!g.TryGetComponent<IpucuBag>(out var b)) b = g.AddComponent<IpucuBag>();
        b.veri = v;
        var c = g.GetComponent<UnityEngine.UI.Graphic>();
        if (c) c.raycastTarget = true;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        acik = true;
        Ipucu.Goster(veri?.Invoke(), this);
    }

    public void OnPointerExit(PointerEventData e) => Birak();
    void OnDisable() => Birak();

    void Birak()
    {
        if (!acik) return;
        acik = false;
        Ipucu.Gizle(this);
    }
}
