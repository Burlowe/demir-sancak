using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Haritanin altindaki ekran dugmeleri (kisayollariyla).</summary>
public class AltMenu
{
    readonly GameObject puan;

    public AltMenu(RectTransform e, SeferArayuz a)
    {
        var l = new (string ad, string simge, Func<string> tus, Action f)[]
        {
            ("Envanter", "sl_5", () => TusAyar.Yazi(Tus.Envanter), () => a.Gecis(() => new EnvanterEkran())),
            ("Ordu", "ik_asker", () => TusAyar.Yazi(Tus.Ordu), () => a.Gecis(() => new OrduEkran())),
            ("Karakter", "ik_kunye", () => TusAyar.Yazi(Tus.Karakter), () => a.Gecis(() => new KarakterEkran())),
            ("Görevler", "olay_5", () => TusAyar.Yazi(Tus.Gorevler), () => a.Gecis(() => new GorevEkran())),
            ("Krallık", "s_komutan", () => TusAyar.Yazi(Tus.Krallik), () => a.Gecis(() => new KrallikEkran())),
            ("Haberler", "ik_harita", () => "", () => a.Gecis(() => new HaberEkran())),
            ("Rehber", "ik_kitap", () => "", () => a.Gecis(() => new RehberEkran())),
            ("Menü", "ik_ayar", () => "Esc", () => a.Ac(new DuraklatEkran()))
        };
        const float b = 62;
        var r = UI.R(e, "altmenu", new Vector2(.5f, 0), new Vector2(0, 12), new Vector2(l.Length * (b + 6) - 6, b));
        UI.Resim(UI.Dolu(r, "golge", -66, -58, -66, -58), "hud_zemin", null, true);
        UI.Engel(r, 10);
        for (int i = 0; i < l.Length; i++)
        {
            int q = i;
            var d = UI.D(r, "", i * (b + 6), 0, b, b, () => l[q].f(), DTur.Normal, 0, l[i].simge);
            d.name = "dugme " + l[i].ad;
            IpucuBag.Bagla(d.gameObject, () => { string t = l[q].tus(); return t == "" ? l[q].ad : $"{l[q].ad}  {UI.B(t, UI.Altin)}"; });
            if (l[i].ad == "Karakter") puan = UI.Resim(UI.K(d.transform, "puan", b - 20, 4, 15, 15), "daire", UI.Altin).gameObject;
        }
        Tazele();
    }

    public void Tazele() { bool v = MotorKapi.M.O.puan > 0; if (puan.activeSelf != v) puan.SetActive(v); }
}
