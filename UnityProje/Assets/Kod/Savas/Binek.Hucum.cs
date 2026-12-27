using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Atin hucumu: yayalari ezme zinciri, dikili mizrakta sahlanma, yara ve olum.</summary>
public partial class Binek
{
    struct Ezilen
    {
        public Savasci s;
        public float t;
    }

    static readonly List<Savasci> yakin = new List<Savasci>(32);
    readonly List<Ezilen> ezilen = new List<Ezilen>(8);

    /// <summary>Bu hucumda pes pese devrilen yaya sayisi (yavaslayinca sifirlanir).</summary>
    [System.NonSerialized] public int zincir;

    void Ez()
    {
        if (hizi < 5) zincir = 0;
        Savas.I.izgara.Ara(konum + ileri * .9f, 1.35f, yakin);
        for (int i = 0; i < yakin.Count && Canli; i++)
        {
            var h = yakin[i];
            if (!h.Canli || h == binici || h.Atli || h.eylem == Eylem.Yerde || h.eylem == Eylem.Tirman) continue;
            if (h.takim == takim)
            {
                float yan = Vector3.Dot(h.Konum - konum, new Vector3(ileri.z, 0, -ileri.x)) >= 0 ? 1 : -1;
                h.itme += new Vector3(ileri.z, 0, -ileri.x) * (yan * .22f);
                continue;
            }
            if (YeniEzildi(h)) continue;
            if (MizrakKarsiladi(h)) return;
            Devir(h);
            if (hizi < 3.5f) return;
        }
    }

    bool YeniEzildi(Savasci h)
    {
        float simdi = Time.time;
        for (int i = ezilen.Count - 1; i >= 0; i--)
        {
            if (simdi - ezilen[i].t > 1.6f) ezilen.RemoveAt(i);
            else if (ezilen[i].s == h) return true;
        }
        ezilen.Add(new Ezilen { s = h, t = simdi });
        return false;
    }

    /// <summary>Ata donuk mizrakli hucumu durdurur; mizragi yere dikmisse at sahlanir ve binici coguna yakin duser.</summary>
    bool MizrakKarsiladi(Savasci h)
    {
        if (h.Sil.tip != SilahTip.Mizrak || h.Acikta || hizi <= 5 || Geo.DuzCos(h.Ileri, -ileri) < .6f) return false;
        bool dikili = h.MizrakDikili;
        float d = (26 + hizi * 6.5f) * (dikili ? 1.7f : .9f);
        Vector3 p = kGog.position;
        HasarAl(d, h, p, -ileri);
        h.isabet++;
        Ses.Cal("et", p, .9f);
        Efekt.Darbe(p, -ileri, false);
        if (Canli)
        {
            Sahlan();
            if (binici && Random.value < (dikili ? .75f : .35f)) binici.AttanDus(-ileri * 2);
        }
        if (dikili) h.itme += ileri * .35f;
        else h.Sendele(ileri * 2.5f);
        zincir = 0;
        return true;
    }

    /// <summary>Hiz kutleyle carpilir: ilk adamlar savrulur, her biri ati yavaslatir; kalkan duvari hizi cabuk yer.</summary>
    void Devir(Savasci h)
    {
        float v = hizi;
        Vector3 yon = (ileri + (h.Konum - konum).normalized * .5f).normalized;
        float hasar = v * (1.9f + t.agirlik * .03f) * etki.hucumHasar;
        h.HasarAl(hasar, binici, Bolge.Govde, h.kGogus.position, yon, HasarTur.Ezici, 0);
        bool duvar = h.birlik != null && h.birlik.duzen == Duzen.Kalkan && h.eylem == Eylem.Savun;
        if (h.Canli)
        {
            float esik = (duvar ? 8 : 5.5f) + h.yuk * .09f;   // agir piyade kolay devrilmez
            if (v > esik) h.Devril(yon * v * .55f);
            else h.Sendele(yon * v * .5f);
        }
        if (binici && binici.oyuncu) Savas.I.OyuncuVurdu(v * 2, false);
        Ses.Cal("ezme", h.Konum + Vector3.up, .9f);
        zincir++;
        SavasMoral.Ezildi(h, v);
        hizi *= duvar ? .55f : Mathf.Clamp(.90f - h.yuk * .009f, .62f, .90f);
    }

    // ---------------------------------------------------------------- yara ve olum
    public void HasarAl(float d, Savasci vuran, Vector3 p, Vector3 yon)
    {
        if (!Canli) return;
        d *= 100 / (100 + t.zirh * 1.6f);
        if (binici && vuran) d *= Mathf.Lerp(1, Savas.HasarCarpan(vuran, binici), binici.oyuncu ? 1 : .5f);
        can -= d;
        if (vuran) vuran.verilenHasar += d;
        if (binici && binici.oyuncu) Savas.I.AtYaralandi();
        if (can <= 0)
        {
            Ol(vuran);
            return;
        }
        if (kilit > 0 || d <= 14) return;
        if (d > 34 && hizi > 3 && Random.value < .4f)
        {
            Sahlan();
            return;
        }
        kilitZ = .4f;
        durum = 0;
        Oyna("at_vur", .06f);
        hizi *= .75f;
        if (uzaklik < 40) Ses.Cal("at_aci", kBas.position, .8f);
    }

    void Ol(Savasci vuran)
    {
        can = 0;
        Ses.Cal("at_aci", kBas.position, 1, .85f);
        if (cc)
        {
            Destroy(cc);
            cc = null;
        }
        durum = 0;
        Oyna("at_dus", .08f);
        var b = binici;
        if (b)
        {
            b.AttanDus(HizVek * .3f + Vector3.up);
            if (b.Canli && b.oyuncu) Savas.I.Bildir("Atın düştü!", 1);
        }
        binici = null;
        Savas.I.AtOldu(this, vuran);
        StartCoroutine(Kay());
    }

    IEnumerator Kay()
    {
        float v = hizi;
        for (float s = 0; s < 1.4f; s += Time.deltaTime)
        {
            v = Mathf.MoveTowards(v, 0, 9 * Time.deltaTime);
            Vector3 q = konum + ileri * (v * Time.deltaTime);
            if (SavasZemin.Zemin(q + Vector3.up * 1.5f, 4, out var z)) q.y = z.y;
            konum = q;
            tr.position = q;
            yield return null;
        }
        Efekt.Toz(konum, 14, 1.6f);
        Ses.Cal("dusus", konum, 1, .75f);
        yield return new WaitForSeconds(1.5f);
        an.enabled = false;
    }
}
