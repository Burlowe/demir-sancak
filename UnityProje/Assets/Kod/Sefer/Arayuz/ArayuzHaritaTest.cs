using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// -arayuztest harita3b -gercek 1: gercek 3B harita sahnesi ile arayuzu birlikte sinar.
/// Haritaya tiklamak emir verir, arayuze tiklamak vermez; tekerlek liste ustunde haritayi yakinlastirmaz; ipucu imleci izler; yerlesim ekrani canli goruntulu acilir; pencere acikken zaman durur.
/// </summary>
public static class ArayuzHaritaTest
{
    static ArayuzTest T;
    static int gecti, kaldi;
    static SeferMotoru S => SeferMotoru.I;
    static DunyaGorunum H => DunyaGorunum.I;
    static SeferArayuz A => SeferArayuz.I;

    static void Kontrol(string ad, bool ok, string ek = "")
    {
        if (ok) gecti++;
        else kaldi++;
        Debug.Log($"TEST {(ok ? "GECTI" : "KALDI")} harita3b: {ad}{(ek == "" ? "" : "  [" + ek + "]")}");
    }

    static IEnumerator Bekle(float sn) { float t = Time.realtimeSinceStartup + sn; while (Time.realtimeSinceStartup < t) yield return null; }

    static string Emir() { var g = S.OyuncuGrup; return $"{g.durum} {g.hedefTur} {g.hedefId} {(g.yol != null ? g.yol.Count : 0)}"; }

    static void Durdur() { S.Dur(); DunyaGorunum.dur = true; }

    static Vector2 Ekran(Vector2 p) => H.kam.WorldToScreenPoint(H.Konum3(p));

    /// <summary>Haritada arayuzle ortulmeyen, gecilebilir ve altinda hedef olmayan bir nokta.</summary>
    static IEnumerator BosNokta(System.Action<Vector2> sonuc)
    {
        for (int i = 0; i < 60; i++)
        {
            var e = new Vector2(Screen.width * (.30f + .05f * (i % 9)), Screen.height * (.35f + .06f * (i / 9)));
            yield return T.FareGit(e);
            yield return T.FareGit(e);
            yield return null;
            if (!SavasArayuz.FareArayuzde && H.ustKara && H.ustGrup < 0 && H.ustKamp < 0 && H.ustYerlesim < 0) { sonuc(e); yield break; }
        }
        sonuc(Vector2.zero);
    }

    static IEnumerator Tiklama(string ad, Vector2 e)
    {
        Durdur();
        yield return Bekle(.1f);
        string once = Emir();
        yield return T.Tikla(e);
        yield return Bekle(.15f);
        Kontrol($"'{ad}' tiklamasi orduya emir vermiyor", once == Emir(), once + " -> " + Emir());
    }

    public static IEnumerator Calis(ArayuzTest t, System.Func<string, IEnumerator> kare)
    {
        T = t;
        new SeferMotoru(GercekDurum.Kur(true));
        foreach (var d in new[] { "hareket", "asker", "erzak", "puan", "yarali", "gelistir", "krallik" }) S.d.bayrak["ders_" + d] = 1;
        DunyaGorunum.dur = true;
        Oyun.Dunya();
        for (int i = 0; i < 1200 && !(A && H && H.kamera != null); i++) yield return null;
        while (GameObject.Find("Yukleme")) yield return null;
        yield return Bekle(1.5f);
        Kontrol("harita sahnesi ve arayuz birlikte kuruldu", A && H && H.kamera != null);
        if (!A || !H) yield break;
        yield return kare("harita3b_acilis");

        // ---- haritaya tiklama
        Vector2 bos = Vector2.zero;
        yield return BosNokta(v => bos = v);
        Kontrol("bos harita noktasi bulundu", bos != Vector2.zero);
        Durdur();
        string once = Emir();
        yield return T.Tikla(bos);
        yield return Bekle(.2f);
        Kontrol("haritaya tiklamak yuruyus emri veriyor", once != Emir() && !DunyaGorunum.dur, once + " -> " + Emir());
        double s0 = S.d.saat;
        yield return Bekle(.6f);
        Kontrol("emirden sonra zaman akiyor", S.d.saat > s0, $"{s0:0.00} -> {S.d.saat:0.00}");

        // ---- arayuz haritaya gecmiyor
        Durdur();
        foreach (var ad in new[] { "zaman", "minimap", "ustcubuk", "altmenu" })
        {
            var g = GameObject.Find(ad);
            if (!g) continue;
            yield return Tiklama(ad, ArayuzDenetim.Ekran((RectTransform)g.transform).center);
            Kutu.HepsiniKapat();
            A.Kapat();
            yield return Bekle(.3f);
        }
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(q => q.interactable).ToList())
        {
            if (!b) continue;
            yield return Tiklama(b.name, ArayuzDenetim.Ekran((RectTransform)b.transform).center);
            if (b && b.name == "dugme Envanter") yield return kare("harita3b_envanter");
            Kutu.HepsiniKapat();
            if (A.ekran != null) A.Kapat();
            yield return Bekle(.3f);
        }

        // ---- tekerlek
        Durdur();
        yield return BosNokta(v => bos = v);
        float uz = H.kamera.uzakH;
        yield return T.Tekerlek(bos, -1);
        yield return Bekle(.1f);
        Kontrol("tekerlek haritada uzaklastiriyor", H.kamera.uzakH > uz + .5f, $"{uz:0.0} -> {H.kamera.uzakH:0.0}");
        A.Ac(new HaberEkran());
        yield return Bekle(.5f);
        uz = H.kamera.uzakH;
        var orta = new Vector2(Screen.width / 2f, Screen.height / 2f);
        var sr = Object.FindAnyObjectByType<ScrollRect>();
        float sy = sr ? sr.content.anchoredPosition.y : 0;
        for (int i = 0; i < 4; i++) yield return T.Tekerlek(orta, -1);
        yield return Bekle(.2f);
        Kontrol("liste ustunde tekerlek haritayi yakinlastirmiyor", Mathf.Abs(H.kamera.uzakH - uz) < .01f, $"{uz:0.0} -> {H.kamera.uzakH:0.0}");
        Kontrol("liste ustunde tekerlek listeyi kaydiriyor", sr && Mathf.Abs(sr.content.anchoredPosition.y - sy) > 5, sr ? $"{sy:0} -> {sr.content.anchoredPosition.y:0}" : "liste yok");

        // ---- pencere acikken zaman durur, tuslar kamerayi oynatmaz
        DunyaGorunum.dur = false;
        s0 = S.d.saat;
        var od = H.kamera.odakH;
        yield return Bekle(.5f);
        Kontrol("pencere acikken zaman duruyor", S.d.saat == s0 && DunyaGorunum.kilit);
        A.Kapat();
        yield return Bekle(.4f);
        Kontrol("pencere kapaninca zaman suruyor", S.d.saat > s0 && !DunyaGorunum.kilit);
        Durdur();

        // ---- ipucu imlecin altindakini izler
        var aldenhal = S.Yer(0);
        A.Odakla(aldenhal.konum);
        yield return Bekle(1.6f);
        yield return T.FareGit(Ekran(aldenhal.konum));
        yield return Bekle(.7f);
        yield return T.FareGit(Ekran(aldenhal.konum));
        yield return Bekle(.4f);
        Kontrol("imlec sehrin ustunde", H.ustYerlesim == 0, $"yer {H.ustYerlesim} grup {H.ustGrup} kamp {H.ustKamp}");
        Kontrol("ipucu sehri gosteriyor", IpucuMetni().Contains(aldenhal.ad), IpucuMetni());
        yield return kare("harita3b_ipucu_sehir");
        // oyuncuya en yakin, haritada gorunen lord ordusu (figurun kendi yeri kullanilir)
        var lord = S.d.gruplar.Where(g => g.tur == GrupTur.Lord && !g.silindi && g.yerlesim < 0 && H.gruplar.Bul(g.id) != null).OrderBy(g => (g.konum - S.OyuncuGrup.konum).sqrMagnitude).FirstOrDefault();
        Kontrol("yakinda gorunen lord ordusu var", lord != null);
        if (lord != null)
        {
            A.Odakla(H.gruplar.Bul(lord.id).p);
            yield return Bekle(1.8f);
            for (int i = 0; i < 8 && H.ustGrup != lord.id; i++)
            {
                yield return T.FareGit(Ekran(H.gruplar.Bul(lord.id).p) + new Vector2((i % 3 - 1) * 10, i * 5) * UI.Olcek);
                yield return Bekle(.15f);
            }
            yield return Bekle(.5f);
            Kontrol("imlec lord ordusunun ustunde", H.ustGrup == lord.id, $"grup {H.ustGrup}, beklenen {lord.id}");
            Kontrol("ipucu lordu gosteriyor", IpucuMetni().Contains(lord.ad), IpucuMetni());
            yield return kare("harita3b_ipucu_lord");
        }
        // sehir bilgisi disaridan ve iceriden ayni savunma gucunu gosterir
        GercekDurum.Git(0);
        float dis = MotorKapi.M.SavunmaGucu(0);
        GercekDurum.Gir(0);
        Kontrol("savunma gucu iceride ve disarida ayni", Mathf.Abs(dis - MotorKapi.M.SavunmaGucu(0)) < .5f, $"{dis:0} / {MotorKapi.M.SavunmaGucu(0):0}");
        S.YerlesimdenCik();
        S.olaylar.Clear();
        A.Kapat();
        yield return Bekle(.4f);
        yield return T.FareGit(new Vector2(4, 4));

        // ---- yerlesim ekrani: canli 3B goruntu
        foreach (var (yer, ad) in new[] { (0, "sehir"), (3, "kale"), (11, "koy") })
        {
            GercekDurum.Gir(yer);
            for (int i = 0; i < 120 && !(A.ekran is YerlesimEkran); i++) yield return null;
            yield return Bekle(1.4f);
            var ri = Object.FindObjectsByType<RawImage>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(q => q.name == "arka");
            Kontrol($"{ad}: yerlesim ekrani kendiliginden acildi", A.ekran is YerlesimEkran);
            Kontrol($"{ad}: arkada canli 3B goruntu var", ri && ri.texture is RenderTexture, ri ? ri.texture ? $"{ri.texture.GetType().Name} {ri.texture.width}x{ri.texture.height}" : "doku yok" : "arka yok");
            yield return kare("harita3b_yer_" + ad);
            yield return T.Bas(UnityEngine.InputSystem.Key.Escape);
            yield return Bekle(.5f);
            Kontrol($"{ad}: Esc ile cikildi, yakin goruntu kapandi", A.ekran == null && S.OyuncuGrup.yerlesim < 0 && !DunyaGorunum.kilit);
        }

        // ---- karsilasma haritada kendiliginden acilir
        GercekDurum.Karsilas(GercekDurum.Haydut);
        yield return Bekle(.8f);
        Kontrol("karsilasma penceresi acildi", A.ekran is KarsilasmaEkran);
        yield return kare("harita3b_karsilasma");
        Debug.Log($"TEST ARAYUZ gecen {gecti} kalan {kaldi} harita3b");
    }

    static string IpucuMetni()
    {
        string s = "";
        foreach (var t in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var k = t.transform;
            while (k && !k.name.StartsWith("ipucu")) k = k.parent;
            if (k && t.color.a > .1f) s += t.GetParsedText().Replace('\n', ' ') + " | ";
        }
        return s.Length > 160 ? s.Substring(0, 160) : s;
    }

    public static int Kalan => kaldi;
}
