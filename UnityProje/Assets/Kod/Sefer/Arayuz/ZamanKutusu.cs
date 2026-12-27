using UnityEngine;
using UnityEngine.UI;

/// <summary>Zaman dugmeleri: dur, 1x, 2x, 4x. DunyaGorunum.dur ve hiz alanlarini yazar.</summary>
public class ZamanKutusu
{
    readonly Image[] im = new Image[4];
    int son = -1;
    static readonly string[] simge = { "ik_dur", "ik_hiz1", "ik_hiz2", "ik_hiz3" };
    static readonly Tus[] tus = { Tus.HaritaDur, Tus.Hiz1, Tus.Hiz2, Tus.Hiz3 };
    static readonly string[] ad = { "Durdur / devam et", "Normal hız", "İki kat hız", "Dört kat hız" };

    public ZamanKutusu(RectTransform e)
    {
        var r = UI.R(e, "zaman", Vector2.one, new Vector2(-14, -76), new Vector2(232, 58));
        UI.Engel(r);
        for (int i = 0; i < 4; i++)
        {
            int q = i;
            var b = UI.D(r, "", i * 58, 0, 54, 50, () => { if (q == 0) Dur(); else Hiz(q - 1); }, DTur.Normal, 0, simge[i]);
            im[i] = (Image)b.targetGraphic;
            IpucuBag.Bagla(b.gameObject, () => $"{ad[q]}  {UI.B(TusAyar.Yazi(tus[q]), UI.Altin)}");
        }
    }

    public void Dur() { DunyaGorunum.dur = !DunyaGorunum.dur; Ses.Cal2("tik", .5f); Tazele(); }
    public void Hiz(int h) { DunyaGorunum.hiz = h; DunyaGorunum.dur = false; Ses.Cal2("tik", .5f); Tazele(); }

    public void Tazele()
    {
        int s = DunyaGorunum.dur ? 0 : DunyaGorunum.hiz + 1;
        if (s == son) return;
        son = s;
        for (int i = 0; i < 4; i++) UI.Secili(im[i].GetComponent<Button>(), i == s);
    }
}
