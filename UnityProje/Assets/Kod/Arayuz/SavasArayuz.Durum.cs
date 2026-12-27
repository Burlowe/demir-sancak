using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Savas arayuzu: oyuncunun cani, dayanikliligi, durusu, ati; silah, muhimmat, kalkan; nara ve kar topu.</summary>
public partial class SavasArayuz
{
    class SilahKart { public Image z, im; public TextMeshProUGUI mermi; public int son = -1; public bool sec; }

    RectTransform durumR, atR, silahR;
    Image canI, canGec, dayanI, dengeI, atI, naraI, naraH, karI, kalkanI;
    TextMeshProUGUI canY;
    int canSon = -1;
    float canGecV = 1;
    readonly List<SilahKart> silah = new List<SilahKart>();
    Savasci silahS;
    int silahN = -1;
    RectTransform naraR;
    TextMeshProUGUI naraY;

    void DurumKur()
    {
        durumR = UI.AltTuval(hud, "durum");
        var r = UI.R(durumR, "can", SA, new Vector2(28, 26), new Vector2(430, 128));
        UI.Resim(UI.Dolu(r, "zemin", -66, -58, -66, -58), "hud_zemin", null, true);
        // can: once gec azalan soluk cubuk, ustunde gercek can
        UI.Simge(r, "ik_can", 0, 50, 30, UI.Renk2("D8493A"));
        canI = UI.Cubuk(r, SU, new Vector2(40, -50), new Vector2(370, 30), UI.Renk2("C23A2C"), out var ck);
        canGec = UI.Resim(UI.Dolu(canI.transform.parent, "gec"), "cubuk_dolu", new Color(.95f, .78f, .52f, .75f));
        canGec.rectTransform.pivot = new Vector2(0, .5f);
        canGec.transform.SetAsFirstSibling();
        canY = UI.Y(ck, "", 19, 10, 0, 350, 28, TextAlignmentOptions.Center, UI.Krem, true);
        UI.Golge(canY);
        UI.Simge(r, "ik_nefes", 5, 86, 21, UI.Renk2("E6BE5C"));
        dayanI = UI.Cubuk(r, SU, new Vector2(40, -87), new Vector2(330, 16), UI.Renk2("DDB04A"), out _);
        UI.Simge(r, "ik_denge", 6, 108, 19, UI.Mavi);
        dengeI = UI.Cubuk(r, SU, new Vector2(40, -110), new Vector2(290, 12), UI.Renk2("8FB2D8"), out _);
        atI = UI.Cubuk(r, SU, new Vector2(40, -20), new Vector2(250, 16), UI.Renk2("A9793F"), out atR);
        UI.Simge(atR, "ik_at", -40, -5, 28, UI.Renk2("D9A868"));

        // nara
        naraR = UI.R(durumR, "nara", SA, new Vector2(464, 34), new Vector2(76, 96));
        naraI = UI.Resim(UI.K(naraR, "zemin", 6, 0, 64, 64), "daire", new Color(.05f, .04f, .03f, .82f));
        naraH = UI.Resim(UI.K(naraR, "halka", 4, -2, 68, 68), "halka", UI.Altin);
        Dairesel(naraH);
        UI.Simge(naraR, "ik_nara", 21, 14, 36, UI.Krem).name = "nara simge";
        naraY = UI.Y(naraR, TusAyar.Yazi(Tus.Nara), 18, 0, 68, 76, 26, TextAlignmentOptions.Center, UI.Altin, true);
        UI.Golge(naraY);

        silahR = UI.R(durumR, "silahlar", SGA, new Vector2(-28, 26), new Vector2(760, 104));
    }

    static void Dairesel(Image i)
    {
        i.type = Image.Type.Filled;
        i.fillMethod = Image.FillMethod.Radial360;
        i.fillOrigin = (int)Image.Origin360.Top;
        i.fillClockwise = true;
    }

    void SilahKur(Savasci p)
    {
        UI.Temizle(silahR);
        silah.Clear();
        silahS = p;
        silahN = p.silahlar.Length;
        kalkanI = null;
        karI = null;
        float x = 0;
        if (SavasVeri.KarTopuVar(sv))
        {
            var r = UI.R(silahR, "kartopu", SGA, new Vector2(-x, 0), new Vector2(76, 100));
            UI.Resim(UI.K(r, "zemin", 6, 6, 64, 64), "daire", new Color(.05f, .04f, .03f, .82f));
            karI = UI.Resim(UI.K(r, "halka", 4, 4, 68, 68), "halka", UI.Mavi);
            Dairesel(karI);
            UI.Simge(r, "ik_kar_topu", 18, 18, 40, UI.Renk2("EAF2FA"));
            UI.Golge(UI.Y(r, TusAyar.Yazi(Tus.KarTopu), 18, 0, 73, 76, 26, TextAlignmentOptions.Center, UI.Altin, true));
            x += 88;
        }
        if (SavasVeri.KarTopuMod(sv)) return;
        for (int i = p.silahlar.Length - 1; i >= 0; i--)
        {
            var t = p.silahlar[i];
            var z = UI.Resim(UI.R(silahR, t.ad, SGA, new Vector2(-x, 0), new Vector2(136, 84)), "kart", null, true);
            UI.Resim(UI.Dolu(z.transform, "isik", 6, 6, 6, 6), "parilti", new Color(1, .90f, .70f, .16f));
            var im = UI.Resim(UI.Dolu(z.transform, "simge", 12, 16, 12, 12), "i_" + t.mesh);
            if (!im.sprite && Tanimlar.Yedek.TryGetValue(t.mesh, out var y)) im.sprite = UI.S("i_" + y);
            im.enabled = im.sprite;
            im.preserveAspect = true;
            UI.Golge(UI.Y(z.transform, TusAyar.Yazi(Tus.Silah1 + i), 17, 9, 5, 30, 24, TextAlignmentOptions.TopLeft, UI.Altin, true));
            var m = UI.Y(z.transform, "", 20, 60, 54, 68, 26, TextAlignmentOptions.Right, UI.Krem, true);
            UI.Golge(m);
            silah.Add(new SilahKart { z = z, im = im, mermi = m });
            x += 142;
        }
        silah.Reverse();
        if (p.kalkan == null) return;
        var kz = UI.Resim(UI.R(silahR, p.kalkan.ad, SGA, new Vector2(-x - 4, 0), new Vector2(84, 84)), "kart", null, true);
        var ki = UI.Resim(UI.Dolu(kz.transform, "simge", 14, 20, 14, 8), "i_" + p.kalkan.mesh);
        if (!ki.sprite) { ki.sprite = UI.S("ik_kalkan"); ki.color = UI.Altin; }
        ki.preserveAspect = true;
        kalkanI = UI.Cubuk(kz.transform, SA, new Vector2(8, 7), new Vector2(68, 11), UI.Yesil, out _);
    }

    void DurumTazele(Savasci p, bool canli)
    {
        if (durumR.gameObject.activeSelf != canli) durumR.gameObject.SetActive(canli);
        if (!canli) return;
        float o = p.can / Mathf.Max(1, p.canMax);
        UI.Doldur(canI, o);
        canGecV = o > canGecV ? o : Mathf.MoveTowards(canGecV, o, Time.unscaledDeltaTime * .35f);
        UI.Doldur(canGec, canGecV);
        int c = Mathf.CeilToInt(p.can);
        if (c != canSon) { canSon = c; canY.SetText("{0}", c); }
        UI.Doldur(dayanI, p.dayan / 100);
        UI.Doldur(dengeI, SavasVeri.Denge(p));
        bool at = p.binek;
        if (atR.gameObject.activeSelf != at) atR.gameObject.SetActive(at);
        if (at) UI.Doldur(atI, p.binek.can / Mathf.Max(1, p.binek.canMax));
        float n = 1 - Mathf.Clamp01(k.naraBekle / 45);
        if (Mathf.Abs(naraH.fillAmount - n) > .004f || n >= 1 && naraH.fillAmount < 1)
        {
            naraH.fillAmount = n;
            naraH.color = n >= 1 ? UI.Altin : UI.Soluk;
        }
        if (silahS != p || silahN != p.silahlar.Length) SilahKur(p);
        for (int i = 0; i < silah.Count; i++)
        {
            var s = silah[i];
            bool sec = i == p.elde;
            if (s.sec != sec || s.son == -1)
            {
                s.sec = sec;
                s.z.sprite = UI.S(sec ? "kart_secili" : "kart");
                s.z.color = new Color(1, 1, 1, sec ? 1 : .86f);
                s.im.color = sec ? Color.white : new Color(.86f, .84f, .80f, .75f);
            }
            int m = p.silahlar[i].adet > 0 ? p.mermi[i] : -2;
            if (m == s.son) continue;
            s.son = m;
            if (m < 0) s.mermi.text = "";
            else { s.mermi.SetText("{0}", m); s.mermi.color = m < 5 ? UI.Kirmizi : UI.Krem; }
        }
        if (kalkanI)
        {
            float q = p.kalkanCan / Mathf.Max(1, p.kalkanMax);
            UI.Doldur(kalkanI, q);
            var r = q > .55f ? UI.Yesil : q > .25f ? UI.Altin : UI.Kirmizi;
            if (kalkanI.color != r) kalkanI.color = r;
        }
        if (karI)
        {
            float q = 1 - SavasVeri.KarTopuBekle(k);
            if (Mathf.Abs(karI.fillAmount - q) > .004f) { karI.fillAmount = q; karI.color = q >= 1 ? UI.Mavi : UI.Soluk; }
        }
    }
}
