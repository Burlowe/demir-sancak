using UnityEngine;

/// <summary>Savunma karari: gelen vurusu gormek, yonunu okumak, dogru anda kapatmak; kalkan darbesi ve siyrilma.</summary>
public partial class AskerYZ
{
    float savT, savK;
    int sonSal = -1;
    Savasci sonTehdit;
    bool savunKarar, kusursuzNiyet;
    float sonEngel, kararliT;
    Yon savYon;

    void Tehdit(float d)
    {
        if (KarsiligaGec()) return;
        var v = TehditBul(d);
        if (v == null)
        {
            if (s.eylem != Eylem.Savun) savunKarar = false;
            return;
        }
        if (v != sonTehdit || v.saldiriNo != sonSal) KararVer(v);
        if (!savunKarar || savT >= 0) return;
        if (kusursuzNiyet && v.eylem != Eylem.Vur) return;
        if (s.eylem == Eylem.Vur || s.eylem == Eylem.Hazir && s.et < tutT + .05f && Random.value < .5f) return;
        s.g.savun = true;
        s.g.savunYon = savYon;
        savK = .22f;
        salT = Mathf.Min(salT, .18f);
        if (v != hedef) Bak(v.Konum);
    }

    /// <summary>Savundugu darbenin ardindan kararli asker, baska tehdit olsa da kendi vurusunu cikarir; yoksa kalabalik onu hep savunmada tutar.</summary>
    bool KarsiligaGec()
    {
        if (s.engellenen > sonEngel)
        {
            sonEngel = s.engellenen;
            if (Random.value < .30f + .45f * Bec)
            {
                kararliT = .9f;
                salT = 0;
            }
        }
        if (kararliT <= 0) return false;
        savunKarar = false;
        return true;
    }

    /// <summary>Once hedefim, sonra beni kalabaliklastiran digerleri.</summary>
    Savasci TehditBul(float d)
    {
        if (hedef.Saldiriyor && d < Menzil(hedef) + .9f && Geo.DuzCos(hedef.Ileri, s.Konum - hedef.Konum) > .64f) return hedef;
        if (s.saldiranSay < 2 || Random.value > .3f) return null;
        Savas.I.izgara.Ara(s.Konum, 3.2f, yak);
        for (int i = 0; i < yak.Count; i++)
        {
            var q = yak[i];
            if (q.takim != s.takim && q.eylem == Eylem.Vur && Geo.DuzCos(q.Ileri, s.Konum - q.Konum) > .76f) return q;
        }
        return null;
    }

    /// <summary>Her saldiri icin bir kez: savunulacak mi, hangi yonde, ne kadar gec?</summary>
    void KararVer(Savasci v)
    {
        sonTehdit = v;
        sonSal = v.saldiriNo;
        float p = Mathf.Lerp(.40f, .93f, Bec) * (s.KalkanElde ? 1.06f : .92f);
        if (s.dayan < 15) p *= .6f;
        if (s.denge < 25) p *= .8f;
        savunKarar = Random.value < p;
        savT = Random.Range(.05f, .24f) * (1.35f - Bec);
        savYon = KarsiYon(v.saldiriYon);
        if (Random.value > Mathf.Lerp(.55f, .96f, Bec)) savYon = (Yon)Random.Range(0, 4);
        kusursuzNiyet = Random.value < Bec * .28f;
        if (savunKarar) SiyrilDene(v);
        KarsiKesDene(v);
    }

    /// <summary>Agir silahtan kalkansiz savunmak yerine bazen yana siyrilir.</summary>
    void SiyrilDene(Savasci v)
    {
        if (s.KalkanElde || v.Sil.denge < 1.4f || s.dayan < 45 || Random.value > .22f * Bec) return;
        if (s.eylem != Eylem.Yok && s.eylem != Eylem.Savun) return;
        Vector3 y = Geo.Duz(v.Konum - s.Konum).normalized;
        s.g.hareket = Vector3.Cross(Vector3.up, y) * (v.saldiriYon == Yon.Sag ? 1 : -1) - y * .3f;
        s.g.siyril = true;
        savunKarar = false;
    }

    /// <summary>Cok usta asker nadiren ayni yonden vurup darbeyi keser.</summary>
    void KarsiKesDene(Savasci v)
    {
        if (Bec < .72f || v.eylem != Eylem.Vur || s.eylem != Eylem.Yok || v.Atli || Random.value > .12f * Bec) return;
        s.g.yon = v.saldiriYon;
        s.g.saldir = true;
        tutT = 0;
        savunKarar = false;
    }

    /// <summary>Kalkanli, savunurken hazirlanan rakibi kalkaniyla iter.</summary>
    void KalkanDarbesi(Savasci h, float d)
    {
        if (!s.KalkanElde || s.eylem != Eylem.Savun || d > 1.45f || s.dayan < 40 || tepT > 0) return;
        if (h.eylem != Eylem.Hazirla && h.eylem != Eylem.Hazir) return;
        tepT = Random.Range(2.5f, 6f);
        if (Random.value < .30f * Bec) s.g.tekme = true;
    }
}
