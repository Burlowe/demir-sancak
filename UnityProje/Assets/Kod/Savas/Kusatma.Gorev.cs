using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kusatmada gorev dagitimi. Saldiran: dalgalar, kocbasi ekibi, en az kalabalik merdiven, surda temizlik, kapinin icerden acilmasi, avlu.
/// Savunan: surda okcular, tehdit edilen merdiven basina en yakin yedekler, kirilan kapinin arkasinda hat, sikisinca avlu.
/// </summary>
public partial class Kusatma
{
    readonly Dictionary<Savasci, int> dalga = new Dictionary<Savasci, int>();
    readonly List<Savasci> serbestL = new List<Savasci>(128);
    readonly List<Savasci> surda = new List<Savasci>(64);
    readonly int[] merdivenYuk = new int[32];
    int acikDalga, dalgaBas0, dalgaBas1;

    static bool Ok(Savasci s) => s.birim.sinif == Sinif.Okcu || s.birim.sinif == Sinif.AtliOkcu;

    static bool Onder(Savasci s) => s.birim.sinif == Sinif.Sancaktar || s.birim.sinif == Sinif.Komutan;

    /// <summary>Emri yapay zekadan alan asker: oyuncunun ozel emir verdigi birlikler haric.</summary>
    static bool Serbest(Savasci s) => s && s.Canli && !s.oyuncu && s.yz != null && !s.yz.kaciyor && s.birlik != null && !s.birlik.ozelYol;

    bool MerdivenAcik(int i) => acikDalga >= 1 || i % 2 == 0;

    void GorevDagit()
    {
        OzelEmirliler(Sa);
        OzelEmirliler(Sv);
        DalgaBak();
        Saldir();
        Savun();
    }

    static void OzelEmirliler(Ordu o)
    {
        foreach (var b in o.birlikler)
        {
            if (!b.ozelYol) continue;
            foreach (var s in b.uye)
            {
                if (s.yz == null || s.yz.gorev == Gorev.Yok) continue;
                s.yz.gorev = Gorev.Yok;
                if (s.eylem == Eylem.It) s.ItBit();
            }
        }
    }

    // ---------------------------------------------------------------- dalgalar
    void DalgaKur()
    {
        var l = new List<Savasci>();
        foreach (var s in Sa.hepsi)
        {
            if (s.yz != null) l.Add(s);
        }
        l.Sort((a, b) => (a.tohum * 7919 % 101).CompareTo(b.tohum * 7919 % 101));
        for (int i = 0; i < l.Count; i++)
        {
            float o = i / (float)l.Count;
            int d = Onder(l[i]) ? 2 : o < .42f ? 0 : o < .73f ? 1 : 2;
            dalga[l[i]] = d;
            if (d == 0) dalgaBas0++;
            if (d <= 1) dalgaBas1++;
        }
    }

    int DalgaNo(Savasci s) => dalga.TryGetValue(s, out int d) ? d : 0;   // takviye hemen ileri gider

    void DalgaBak()
    {
        if (acikDalga >= 2) return;
        int k = 0;
        foreach (var d in dalga)
        {
            if (d.Value <= acikDalga && d.Key.Canli) k++;
        }
        bool ac = acikDalga == 0 ? sv.sure > 130 || k < dalgaBas0 * .30f || Acik : sv.sure > 250 || k < dalgaBas1 * .28f || Acik && sv.sure > 60;
        if (!ac) return;
        acikDalga++;
        string m = saldiran == 0
            ? acikDalga == 1 ? "İkinci dalgamız hücuma kalktı!" : "Son dalga! Bütün ordu kaleye!"
            : acikDalga == 1 ? "Düşmanın ikinci dalgası geliyor!" : "Düşman bütün gücüyle geliyor!";
        sv.Bildir(m, saldiran == 0 ? 0 : 1);
        Ses.Cal(saldiran == 0 ? "boru_kusatma" : "boru_dusman", h.us0.position + ic * 20, 1);
    }

    static Vector3 Yere(Vector3 p) => SavasZemin.Zemin(p + Vector3.up * 10, 30, out var z) ? z : p;

    static void NoktaVer(Savasci s, Vector3 p, float leash, bool kos, float yon)
    {
        var y = s.yz;
        y.gorev = Gorev.Nokta;
        y.gorevNokta = p;
        y.gorevLeash = leash;
        y.gorevKos = kos;
        y.gorevYon = yon;
    }

    // ---------------------------------------------------------------- saldiran
    void Saldir()
    {
        surda.Clear();
        foreach (var s in Sv.hepsi)
        {
            if (s.Canli && Yukarida(s.Konum)) surda.Add(s);
        }
        serbestL.Clear();
        int bekleyen = 0;
        int okcu = 0;
        float yon = Birlik.Aci(ic);
        foreach (var s in Sa.hepsi)
        {
            if (!Serbest(s)) continue;
            if (Ok(s)) OkcuYeri(s, okcu++, yon);
            else if (DalgaNo(s) > acikDalga)
            {
                Vector3 p = h.us0.position + ic * (16 - bekleyen / 14 * 1.8f) + yanY * ((bekleyen % 14 - 6.5f) * 1.5f);
                NoktaVer(s, Yere(p), 6, false, yon);
                bekleyen++;
            }
            else serbestL.Add(s);
        }
        KocEkibi();
        System.Array.Clear(merdivenYuk, 0, merdivenYuk.Length);
        for (int i = 0; i < serbestL.Count; i++) SaldiranGorevi(serbestL[i], i, yon);
        for (int i = 0; i < merdivenler.Count; i++) merdivenler[i].sira = merdivenYuk[i];
    }

    /// <summary>Okcular surun karsisinda iki sira; kapi acilinca bir kismi avluya girer.</summary>
    void OkcuYeri(Savasci s, int i, float yon)
    {
        Vector3 p = Acik && sv.sure > 120 && i % 2 == 0
            ? h.avlu.position - ic * 12 + yanY * ((i % 5 - 2) * 2)
            : h.kocSon.position - ic * (38 + i % 2 * 3) + yanY * (((i + 1) / 2) * (i % 2 == 0 ? 1 : -1) * 2.4f);
        NoktaVer(s, Yere(p), 3, false, yon);
    }

    void KocEkibi()
    {
        var m = koc.murettebat;
        for (int i = m.Count - 1; i >= 0; i--)
        {
            if (!Serbest(m[i])) m.RemoveAt(i);
        }
        if (Acik)
        {
            foreach (var s in m)
            {
                s.ItBit();
                s.yz.gorev = Gorev.Yok;
            }
            m.Clear();
            return;
        }
        while (m.Count < 8)
        {
            Savasci e = null;
            float en = 1e9f;
            foreach (var s in serbestL)
            {
                if (Onder(s) || Yukarida(s.Konum) || Derinlik(s.Konum) > 1 || m.Contains(s) || s.Mesgul) continue;
                float d = Geo.DuzKare(s.Konum, koc.transform.position);
                if (d >= en) continue;
                en = d;
                e = s;
            }
            if (e == null) break;
            m.Add(e);
        }
    }

    void SaldiranGorevi(Savasci s, int i, float yon)
    {
        if (koc.murettebat.Contains(s)) return;
        Vector3 k = s.Konum;
        if (Onder(s))
        {
            NoktaVer(s, Yere(Acik ? h.avlu.position - ic * 6 : h.kocSon.position - ic * 24), 3, false, yon);
            return;
        }
        if (Yukarida(k))
        {
            SurdaGorev(s, i, yon);
            return;
        }
        if (Acik || Derinlik(k) > 2)
        {
            Vector3 p = !Acik ? KapiIci : h.avlu.position + Geo.Yonden(i * 47) * (2 + i % 5 * 1.6f);
            NoktaVer(s, p, 9, true, yon);
            return;
        }
        MerdivenVer(s);
    }

    /// <summary>Sura cikan once cevresini temizler, sonra kapiyi icerden acmaya iner.</summary>
    void SurdaGorev(Savasci s, int i, float yon)
    {
        Savasci e = null;
        float en = Acik && i % 3 != 0 ? 100 : 26 * 26;
        foreach (var q in surda)
        {
            float d = (q.Konum - s.Konum).sqrMagnitude;
            if (d >= en) continue;
            en = d;
            e = q;
        }
        if (e != null) NoktaVer(s, e.Konum, 9, true, yon);
        else if (!Acik) NoktaVer(s, KapiIci + yanY * ((i % 3 - 1) * 1.4f), 8, true, yon);
        else NoktaVer(s, h.avlu.position + Geo.Yonden(i * 47) * (2 + i % 5 * 1.6f), 9, true, yon);
    }

    /// <summary>Uzaklik ve kuyruga gore en uygun acik merdiven; secim kararli kalsin diye eski merdivene oncelik verilir.</summary>
    void MerdivenVer(Savasci s)
    {
        int e = -1;
        float en = 1e9f;
        for (int i = 0; i < merdivenler.Count; i++)
        {
            if (!MerdivenAcik(i)) continue;
            var m = merdivenler[i];
            float p = Geo.DuzMesafe(m.alt, s.Konum) + merdivenYuk[i] * 3.2f - (m.kurulu ? 6 : 0) - (s.yz.gorevMer == m ? 7 : 0);
            if (p >= en) continue;
            en = p;
            e = i;
        }
        if (e < 0) return;
        merdivenYuk[e]++;
        s.yz.gorevMer = merdivenler[e];
        s.yz.gorev = Gorev.Merdiven;
    }

    // ---------------------------------------------------------------- savunan
    void Savun()
    {
        serbestL.Clear();
        int no = 0;
        float yon = Birlik.Aci(-ic);
        foreach (var s in Sv.hepsi)
        {
            if (!Serbest(s)) continue;
            if (!yuva.TryGetValue(s, out var y)) yuva[s] = y = h.icYuva[no % h.icYuva.Length];
            no++;
            if (Ok(s)) NoktaVer(s, y.position, 3, true, y.eulerAngles.y);
            else if (Onder(s)) NoktaVer(s, h.avlu.position, 5, true, yon);
            else serbestL.Add(s);
        }
        int kalan = serbestL.Count;
        bool avluTehlike = icSald > 0 && (icSald >= icSav || ele > .15f);
        if (avluTehlike) kalan -= Gonder(h.avlu.position, Mathf.CeilToInt(serbestL.Count * .75f), 11, 6, yon);
        if (Acik && kalan > 0) kalan -= Gonder(KapiIci + ic * 3, Mathf.CeilToInt(kalan * .7f), 8, 3.5f, yon);
        else if (koc.Vardi || h.kapi.can < h.kapi.canMax * .6f) kalan -= Gonder(KapiIci + ic * 4, Mathf.CeilToInt(kalan * .35f), 6, 3, yon);
        for (int i = 0; i < merdivenler.Count && kalan > 0; i++)
        {
            int tehdit = MerdivenTehdidi(merdivenler[i]);
            if (tehdit > 0) kalan -= Gonder(merdivenler[i].Ust, Mathf.Min(kalan, tehdit), 6, 1.6f, yon);
        }
        for (int i = 0; i < serbestL.Count; i++)
        {
            var s = serbestL[i];
            NoktaVer(s, yuva[s].position, 7, true, yuva[s].eulerAngles.y);
        }
    }

    /// <summary>Bu merdivenin basina kac savunmaci gerek?</summary>
    int MerdivenTehdidi(Merdiven m)
    {
        if (!m.kurulu && m.kurulum < .1f) return 0;
        int cikan = m.tirmanan.Count;
        int ustte = 0;
        for (int i = 0; i < sv.izgara.n; i++)
        {
            ref var k = ref sv.izgara.hep[i];
            if (k.takim != saldiran || k.y < h.avlu.position.y + 3.5f) continue;
            float x = k.x - m.ust.x;
            float z = k.z - m.ust.z;
            if (x * x + z * z < 49) ustte++;
        }
        return 2 + cikan + ustte * 2;
    }

    /// <summary>Noktaya en yakin n serbest savunmaciyi gonderir ve listeden duser. Gonderilen sayisini dondurur.</summary>
    int Gonder(Vector3 p, int n, float leash, float yay, float yon)
    {
        int g = 0;
        while (g < n && serbestL.Count > 0)
        {
            int e = -1;
            float en = 1e9f;
            for (int i = 0; i < serbestL.Count; i++)
            {
                float d = (serbestL[i].Konum - p).sqrMagnitude;
                if (d >= en) continue;
                en = d;
                e = i;
            }
            var s = serbestL[e];
            serbestL.RemoveAt(e);
            Vector3 yan = yanY * ((g % 5 - 2) * yay * .5f) + ic * (g / 5 * 1.3f);
            NoktaVer(s, p + yan, leash, true, yon);
            g++;
        }
        return g;
    }
}
