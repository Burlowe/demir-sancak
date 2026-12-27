using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Karakter denetim goruntuleri (batchmode, GFX=1): sira halinde birlikler, yuzler, atlar. Cikti: Loglar/resim/kg_*.png</summary>
public static class KarakterGorsel
{
    static Camera k;
    static void Bak(Vector3 p, Vector3 hedef, float fov, string ad, int w = 2000, int h = 1000)
    {
        k.transform.position = p;
        k.transform.LookAt(hedef);
        k.fieldOfView = fov;
        Gorsel.Cek(k, "../Loglar/resim/kg_" + ad + ".png", w, h);
    }
    static readonly string[] ust = { "D_kk", "D_kk", "D_mz", "yay_ger", "kargi_hucum", "yay_ger", "D_snc", "D_kk" };

    /// <summary>Dort kulturun yaya birlikleri yan yana.</summary>
    public static void Birlikler()
    {
        k = Gorsel.Sahne();
        for (int kr = 0; kr < 4; kr++)
        {
            float x = -4.2f;
            foreach (int s in new[] { 0, 0, 1, 1, 2, 3, 6 })
            {
                string u = s == 3 && kr == 0 ? "arb_nisan" : ust[s];
                Gorsel.Asker(kr, (Sinif)s, 500 + (int)(x * 10) * 7 + kr * 31, new Vector3(x, 0, kr * 30), 172, "Hareket", .3f, u, .8f, s == 3 ? 1 : 0);
                x += 1.4f;
            }
            Bak(new Vector3(0, 1.5f, kr * 30 - 9.5f), new Vector3(0, .98f, kr * 30), 28, "birlik" + kr);
            Bak(new Vector3(-2.9f, 1.70f, kr * 30 - 3.3f), new Vector3(-2.9f, 1.42f, kr * 30), 34, "yakin" + kr);
        }
        EditorApplication.Exit(0);
    }
    /// <summary>Alti yuz, dort sac, onden ve yandan.</summary>
    public static void Yuzler()
    {
        k = Gorsel.Sahne();
        var v = Varliklar.I;
        string[] kafa = { "kafa_a", "kafa_b", "kafa_c", "kafa_d", "kafa_e", "kafa_f" }, sac = { "sac_kisa", "sac_kisa", "sac_topuz", "sac_kisa", "sac_uzun", "sac_orgu" }, sakal = { "sakal_kisa", "sakal_gur", "sakal_pala", "", "", "sakal_orgu" };
        for (int i = 0; i < 6; i++)
            for (int j = 0; j < 2; j++)
            {
                var pal = KarakterKur.BirimPalet(i == 2 ? 1 : i == 5 ? 2 : 0, i * 5 + 1);
                var m = KarakterKur.Al(v.insan, new List<string> { kafa[i], sac[i], sakal[i], "gov_tunik", "bac_cizme", "el_ciplak" }, pal);
                var g = new GameObject(kafa[i]);
                g.transform.SetPositionAndRotation(new Vector3(i * .48f, -j * 5, 0), Quaternion.Euler(0, j == 0 ? 180 : 232, 0));
                KarakterKur.Kur(v.insanIskelet, m, g.transform, out var an, out _);
                an.Play("Hareket", 0, 0);
                an.Update(0);
                an.Update(.001f);
            }
        for (int j = 0; j < 2; j++) Bak(new Vector3(1.2f, 1.68f - j * 5, -2.6f), new Vector3(1.2f, 1.62f - j * 5, 0), 24, "yuz" + j, 2200, 780);
        EditorApplication.Exit(0);
    }
    /// <summary>Butun binekler, binicileriyle.</summary>
    public static void Atlar()
    {
        k = Gorsel.Sahne();
        int i = 0;
        foreach (var (kr, s) in new[] { (0, Sinif.Suvari), (0, Sinif.AtliOkcu), (1, Sinif.Suvari), (1, Sinif.AtliOkcu), (2, Sinif.Suvari), (2, Sinif.AtliOkcu) })
        {
            Gorsel.Asker(kr, s, 5 + i * 9, new Vector3(i % 3 * 3.4f, 0, i / 3 * 40), 222, i % 2 == 0 ? "bin_dortnal" : "bin_yuru", .35f, s == Sinif.Suvari ? "kargi_hucum" : "yay_ger", .9f, 1);
            i++;
        }
        for (int j = 0; j < 2; j++) Bak(new Vector3(3.4f, 2f, j * 40 - 11), new Vector3(3.4f, 1.25f, j * 40), 34, "at" + j, 2200, 900);
        EditorApplication.Exit(0);
    }
    /// <summary>Kar ve yagmur golgelendirmesi.</summary>
    public static void Hava()
    {
        k = Gorsel.Sahne();
        float x = -2.8f;
        foreach (var (kr, s) in new[] { (0, 1), (2, 1), (1, 1), (2, 0), (3, 0) })
        {
            Gorsel.Asker(kr, (Sinif)s, 40 + s + kr * 3, new Vector3(x, 0, 0), 172, "Hareket", .3f, "D_kk", .8f);
            x += 1.4f;
        }
        Gorsel.Asker(0, Sinif.Suvari, 5, new Vector3(6.2f, 0, .5f), 222, "bin_dur", .3f, "D_kk", .8f);
        foreach (var (kar, islak) in new[] { (.8f, 0f), (0f, 1f) })
        {
            Shader.SetGlobalFloat("_DS_Kar", kar);
            Shader.SetGlobalFloat("_DS_Islak", islak);
            Bak(new Vector3(1.6f, 2.0f, -9), new Vector3(1.6f, 1.1f, 0), 34, kar > 0 ? "kar" : "islak", 2200, 1000);
        }
        EditorApplication.Exit(0);
    }
}
