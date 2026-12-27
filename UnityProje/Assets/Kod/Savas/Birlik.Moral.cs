using UnityEngine;

/// <summary>
/// Birligin morali. Yarim saniyede bir bir hedef moral hesaplanir (cesaret, sancak, komutan, kayip, sayi ustunlugu, kusatilma, yukseklik)
/// ve askerler ona dogru kayar; ani olaylar SavasMoral'dan gelir. Dusuk moral: once sarsilma, sonra bozgun, sonra toparlanma ya da dagilma.
/// </summary>
public partial class Birlik
{
    public const float SarsikSinir = 38, SarsikCikis = 45, BozgunSinir = 23, ToparSinir = 46;

    /// <summary>Askerlerin ortalama morali (0-100).</summary>
    public float moralOrt = 70;
    /// <summary>Moral sarsildi: saldirganlik ve saf disiplini duser.</summary>
    [System.NonSerialized] public bool sarsik;
    /// <summary>Birlik bozuldu, kaciyor.</summary>
    [System.NonSerialized] public bool bozgun;
    /// <summary>Artik toparlanamaz, sahayi terk ediyor.</summary>
    [System.NonSerialized] public bool dagildi;
    /// <summary>Son hesaplanan hedef moral ve en agir etkenin adi (test ve arayuz icin).</summary>
    [System.NonSerialized] public float moralHedef = 70;

    float moralT, bozgunT;
    int bozulma;

    void MoralAdim(float dt)
    {
        if (Savas.I.DuelloMu || Savas.I.KarTopuMu) return;
        bozgunT += dt;
        moralT -= dt;
        if (moralT > 0) return;
        moralT = .5f;
        moralHedef = MoralHedefi();
        float t = 0;
        for (int i = 0; i < uye.Count; i++)
        {
            var u = uye[i];
            float h = moralHedef + (u.birim.cesaret - 60) * .15f + (Mathf.Abs(u.tohum) % 9 - 4) * .9f;
            if (u.naraEtki > 0) h += 9;
            u.moral = Mathf.Clamp(Mathf.MoveTowards(u.moral, h, u.moral > h ? 1.5f : 1.1f), 0, 100);
            t += u.moral;
        }
        moralOrt = t / uye.Count;
        DurumBak();
    }

    void DurumBak()
    {
        if (!sarsik && moralOrt < SarsikSinir) sarsik = true;
        else if (sarsik && moralOrt > SarsikCikis) sarsik = false;
        if (bozgun)
        {
            if (!dagildi && bozgunT > 7 && moralOrt > ToparSinir) Toparlan();
            return;
        }
        if (moralOrt < BozgunSinir && uye.Count > 0) Boz();
    }

    /// <summary>Butun birlik kacmaya baslar. Ucuncu bozulmada ya da cok az kalinca geri donus yoktur.</summary>
    public void Boz(bool kalici = false)
    {
        if (bozgun)
        {
            if (!kalici) return;
            dagildi = true;
            for (int i = 0; i < uye.Count; i++) uye[i].yz?.KacmayaBasla();
            return;
        }
        bozgun = true;
        bozgunT = 0;
        bozulma++;
        serbest = false;
        dagildi = kalici || bozulma > 2 || uye.Count < 3 || uye.Count < bas * .15f;
        for (int i = 0; i < uye.Count; i++) uye[i].yz?.KacmayaBasla();
        SavasMoral.BirlikBozuldu(this);
        Savas.I.BirlikBozuldu(this);
    }

    /// <summary>Yok olmus birlik takviyeyle yeniden kuruluyor.</summary>
    public void Yenile()
    {
        bas = 0;
        bozulma = 0;
        bozgun = sarsik = dagildi = serbest = false;
        moralOrt = moralHedef = 65;
        if (ordu.takim == 0) return;
        emir = Emir.Koru;
    }

    void Toparlan()
    {
        bozgun = false;
        sarsik = false;
        capa = hedef = Ort();
        hedefYon = karsi != null ? Aci(karsi.merkez - merkez) : yon;
        for (int i = 0; i < uye.Count; i++) uye[i].yz?.KacmayiBirak();
        Diz(true);
        Savas.I.BirlikToparlandi(this);
    }

    // ---------------------------------------------------------------- hedef moral
    float MoralHedefi()
    {
        float ces = 0;
        for (int i = 0; i < uye.Count; i++) ces += uye[i].birim.cesaret;
        ces /= uye.Count;
        float m = 40 + ces * .40f + (ordu.moralTemel - 60) * .35f + ordu.moralEk;
        m += SancakVeKomutan();
        m -= 58 * Mathf.Pow(Mathf.Clamp01(1 - uye.Count / (float)Mathf.Max(1, bas)), 1.25f);
        m += CevreEtkisi();
        m += OrduDurumu();
        if (duzen == Duzen.Kalkan) m += 4;
        if (!serbest && !bozgun && temas) m += 5;                // omuz omuza duran saf kolay cozulmez
        if (Time.time - sonOk < 4) m -= 3;
        if (Savas.I.kusatma) m += Savas.I.kusatma.MoralEk(ordu.takim);
        if (bozgun && dusmanYakin > 26) m += 14;
        return m;
    }

    float SancakVeKomutan()
    {
        float m = 0;
        var s = ordu.sancaktar;
        if (s && s.Canli) m += Geo.DuzKare(s.Konum, merkez) < 1800 ? 7 : 2;
        else if (ordu.sancakIlk) m -= 7;
        var k = ordu.komutan;
        if (k && k.Canli) m += Geo.DuzKare(k.Konum, merkez) < 1100 ? 6 : 1;
        else if (ordu.komutanIlk) m -= 8;
        return m;
    }

    /// <summary>Yakin cevredeki sayi dengesi, sarilma ve yukseklik.</summary>
    float CevreEtkisi()
    {
        if (dusmanYakin > 34) return 0;
        var iz = Savas.I.izgara;
        float dost = iz.Guc(merkez, 26, ordu.takim);
        float dusman = 0;
        int d = 1 - ordu.takim;
        var l = iz.taraf[d];
        Vector3 ile = Ileri;
        int on = 0;
        int arka = 0;
        int sol = 0;
        int sag = 0;
        for (int i = 0; i < iz.say[d]; i++)
        {
            float x = l[i].x - merkez.x;
            float z = l[i].z - merkez.z;
            if (x * x + z * z > 676) continue;
            var yz = l[i].s.yz;
            if (yz != null && yz.kaciyor) continue;
            dusman += l[i].guc;
            float f = x * ile.x + z * ile.z;
            float y = x * ile.z - z * ile.x;
            if (Mathf.Abs(f) > Mathf.Abs(y))
            {
                if (f > 0) on++;
                else arka++;
            }
            else if (y > 0) sag++;
            else sol++;
        }
        int top = on + arka + sol + sag;
        if (top == 0) return 0;
        float m = Mathf.Clamp(Mathf.Log((dost + 3f) / (dusman + 3f), 2) * 9, -13, 8);
        int yan = (arka > 2 ? 1 : 0) + (sol > 2 ? 1 : 0) + (sag > 2 ? 1 : 0);
        if (temas)
        {
            float acik = (arka + .7f * (sol + sag)) / top;       // yuzunu donmedigi dusmanlarin payi
            m -= 20 * acik;
            if (arka > 2) m -= 6;
            if (yan >= 2) m -= 6;
            if (uye.Count > 3 && !Savas.I.KusatmaMi) YanBaskini(on, arka, top);
        }
        if (karsi != null) m += Mathf.Clamp((merkez.y - karsi.merkez.y) * 1.2f, -3, 5);
        return m;
    }

    float baskinZ = -99;

    /// <summary>Yandan ya da arkadan ilk temas butun birligi bir anda sarsar: manevranin asil odulu budur.</summary>
    void YanBaskini(int on, int arka, int top)
    {
        if (top < 4 || on > top * .25f || Time.time - baskinZ < 60) return;
        baskinZ = Time.time;
        SavasMoral.YanBaskini(this, arka * 2 > top);
        Savas.I.YanBaskini(this);
    }

    float OrduDurumu()
    {
        float biz = ordu.KalanOran;
        float onlar = ordu.dusman.KalanOran;
        float m = Mathf.Clamp((biz - onlar) * 24, -12, 8);
        if (ordu.yedek > 0) m += 3;
        return m;
    }
}
