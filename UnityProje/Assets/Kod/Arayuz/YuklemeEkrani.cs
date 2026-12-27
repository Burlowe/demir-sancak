using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Sahne acilirken gosterilen gravur sayfa: yer adi, ipucu ve ilerleme.</summary>
public class YuklemeEkrani : MonoBehaviour
{
    static readonly string[] Savas =
    {
        "Rakibin vuruşunu tam zamanında karşılarsan karşı saldırın hızlanır.", "Mızraklılar duran safta süvariyi durdurur; onları okçularının önüne koy.", "Sancaktarın düşerse ordunun morali sarsılır. Onu ön safa sürme.",
        "Komuta tuşunu basılı tut: zaman yavaşlar, birlikleri fareyle yerleştirirsin.", "Balta kalkanı, çekiç ağır zırhı kırar.", "Tekme, savunmada bekleyen rakibin duruşunu bozar.", "Kargıyı dörtnala koşarken sol tuşu basılı tutarak indir.",
        "Yüksek arazideki okçular daha uzağa, daha rahat atar.", "Nara, dağılmak üzere olan safı toparlar.", "Kalkan duvarı yavaş yürür ama ok yağmuruna dayanır."
    };
    static readonly string[] Sefer =
    {
        "Köylerde erzak ucuzdur. Uzun yola çıkmadan ambarını doldur.", "Yaralılar bir yerleşimde dinlenince çok daha çabuk iyileşir.", "Boş bırakılan kale davetiyedir: aldığın yere garnizon koy.", "Yolda yürümek ormandan geçmekten iki kat hızlıdır.",
        "Kargayuva'nın surları yıkık, garnizonu disiplinsizdir. İlk kalen orası olabilir.", "Bir mal üretildiği yerde ucuzdur; uzağa götürdükçe değeri artar.", "Süvarisi çok olan ordu haritada daha hızlı yürür."
    };
    CanvasGroup g;

    public static void Ac(string sahne, string baslik)
    {
        var o = new GameObject("Yukleme");
        DontDestroyOnLoad(o);
        var y = o.AddComponent<YuklemeEkrani>();
        y.StartCoroutine(y.Is(sahne, baslik));
    }

    static string Resim(string s) => MacAyar.I.mod == Mod.KarTopu && MacAyar.I.sefer == null && s != "Dunya" && s != "Menu" || s == "Kar" || s == "KaleKuzey" && Yilbasi.Acik ? "yukleme_kar" : s == "Talim" ? "yukleme_duello" : s == "Dunya" || s == "Menu" ? "yukleme_harita" : s.StartsWith("Kale") ? "yukleme_kale" : s == "Gecit" || s == "Orman" || s == "Dag" ? "yukleme_orman" : "yukleme_savas";

    /// <summary>Sayfayi kurar. Test icin ayri: ilerleme cubugunu dondurur.</summary>
    public static Image Kur(Transform e, string sahne, string baslik)
    {
        var z = UI.Dolu(e, "sayfa");
        UI.Resim(z, null, new Color(.06f, .045f, .03f), false, true);
        var r = UI.Dolu(z, "resim");
        UI.Resim(r, Resim(sahne));
        r.gameObject.AddComponent<Kapla>().oran = 16f / 9;
        UI.Resim(UI.Dolu(z, "vinyet"), "vinyet", new Color(.05f, .03f, .015f, .75f));

        // alttaki levha
        var l = UI.R(z, "levha", new Vector2(.5f, 0), new Vector2(0, 54), new Vector2(1180, 226));
        UI.Resim(UI.Dolu(l, "golge", -36, -36, -36, -36), "golge", null, true).fillCenter = false;
        UI.Doku(UI.Dolu(l, "mese", 3, 3, 3, 3), "doku_mese");
        UI.Resim(UI.Dolu(l, "cerceve"), "cerceve_pencere", null, true).fillCenter = false;
        var t = UI.Y(l, UI.Buyuk(baslik), 46, 90, 26, 1000, 64, TextAlignmentOptions.Center, UI.Altin, true);
        t.characterSpacing = 4;
        UI.Ayrac(l, 330, 94, 520);
        var ip = sahne == "Dunya" ? Sefer : Savas;
        string m = Yilbasi.Acik && sahne != "Dunya" && Random.value < .3f ? $"{TusAyar.Yazi(Tus.KarTopu)} ile kar topu at: canı yakmaz ama rakibin hazırlığını bozar." : ip[Random.Range(0, ip.Length)];
        UI.Y(l, m, 22, 90, 120, 1000, 40, TextAlignmentOptions.Center, UI.Krem);
        var c = UI.Cubuk(l, 340, 172, 500, 16, UI.Altin, 0);
        ArayuzSus.Celenk(l, new Vector2(.5f, 1), new Vector2(0, 38), 118);
        ArayuzSus.Dal(l, new Vector2(0, 1), new Vector2(44, -44), 138);
        ArayuzSus.Dal(l, new Vector2(1, 1), new Vector2(-44, -44), 138, true);
        return c;
    }

    IEnumerator Is(string sahne, string baslik)
    {
        var c = UI.Tuval("YuklemeTuval", 500);
        c.transform.SetParent(transform);
        g = c.gameObject.AddComponent<CanvasGroup>();
        var cubuk = Kur(c.transform, sahne, baslik);
        yield return null;
        yield return null;
        var o = SceneManager.LoadSceneAsync(sahne);
        o.allowSceneActivation = false;
        while (o.progress < .9f) { UI.Doldur(cubuk, o.progress * .85f); yield return null; }
        UI.Doldur(cubuk, .92f);
        yield return null;
        o.allowSceneActivation = true;
        while (!o.isDone) yield return null;
        UI.Doldur(cubuk, 1);
        yield return null;
        yield return null;
        float t = 1;
        while (t > 0)
        {
            t -= Mathf.Min(Time.unscaledDeltaTime, .05f) * 2.6f;
            g.alpha = t;
            yield return null;
        }
        Destroy(gameObject);
    }
}
