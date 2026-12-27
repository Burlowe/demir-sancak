using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir tarafin ordusu: birlikler, sancak, moral ozeti ve istatistik. Takviye kuyrugu Ordu.Yedek'te.</summary>
public partial class Ordu
{
    public int takim, kr;
    public Ordu dusman;
    public readonly List<Birlik> birlikler = new List<Birlik>();
    public readonly List<Savasci> hepsi = new List<Savasci>();
    public Savasci komutan, sancaktar;
    public Vector3 us, usYon;
    /// <summary>Savasa giren toplam (takviye geldikce artar).</summary>
    public int bas;
    public int olen, kacan;
    public int[] basS = new int[8], olenS = new int[8], oldurenS = new int[8];
    public KomutanYZ yz;
    public Vector3? sancakYer;
    public float verilen;
    public bool sancakVar = true;

    /// <summary>Kumas rengi ve bayrak. Seferde devletin, hizli savasta kulturun sancagi.</summary>
    public Sancak sancak;
    /// <summary>Tarafin adi (seferde devlet ya da cete adi).</summary>
    public string ad = "";
    /// <summary>Ordunun savasa girerkenki morali (0-100, maas ve erzaktan gelir) ve liderlik eki.</summary>
    public float moralTemel = 60, moralEk;
    /// <summary>Ayakta kalanlarin ortalama morali (0-100).</summary>
    public float moralOrt = 70;
    [System.NonSerialized] public bool sancakIlk, komutanIlk;

    float sancakT, ozetT;
    int kalanS, savasanS;

    static readonly Sancak[] kultur = {
        new Sancak(0, 0, "2B4580", "D6D8DC"),
        new Sancak(0, 1, "8C241F", "DEA645"),
        new Sancak(0, 2, "21543D", "DBDED1"),
        new Sancak(0, 3, "2A2522", "85382A") };

    public static Sancak KulturSancagi(int kr) => kultur[Mathf.Clamp(kr, 0, kultur.Length - 1)];

    public int Kalan
    {
        get
        {
            int n = 0;
            for (int i = 0; i < hepsi.Count; i++)
            {
                if (hepsi[i].Canli) n++;
            }
            return n;
        }
    }

    /// <summary>Hala dovusenler (kacanlar haric).</summary>
    public int Savasan
    {
        get
        {
            int n = 0;
            for (int i = 0; i < hepsi.Count; i++)
            {
                var s = hepsi[i];
                if (s.Canli && (s.yz == null || !s.yz.kaciyor)) n++;
            }
            return n;
        }
    }

    /// <summary>Sahadaki ve yedekteki dovusenlerin baslangica orani (yarim saniyede bir tazelenir).</summary>
    public float KalanOran => (savasanS + yedek) / Mathf.Max(1f, bas + yedek);

    public Birlik Bul(Sinif s)
    {
        for (int i = 0; i < birlikler.Count; i++)
        {
            if (birlikler[i].sinif == s && birlikler[i].Sayi > 0) return birlikler[i];
        }
        return null;
    }

    public Vector3 TakipOfs(Birlik b)
    {
        float yar = Mathf.Max(5, b.Sayi * .22f);
        int es = 0;
        for (int i = 0; i < birlikler.Count && birlikler[i] != b; i++)
        {
            if (birlikler[i].sinif == b.sinif && birlikler[i].Sayi > 0) es++;
        }
        float ek = es * 5;
        switch (b.sinif)
        {
            case Sinif.HafifPiyade: return new Vector3(-yar - 5, 0, -3 - ek);
            case Sinif.AgirPiyade: return new Vector3(0, 0, -6 - ek);
            case Sinif.Mizrakli: return new Vector3(yar + 5, 0, -3 - ek);
            case Sinif.Okcu: return new Vector3(0, 0, -13 - ek);
            case Sinif.Suvari: return new Vector3(yar + 14, 0, -10 - ek * 2);
            case Sinif.AtliOkcu: return new Vector3(-yar - 14, 0, -10 - ek * 2);
            default: return new Vector3(0, 0, -4);
        }
    }

    public Birlik EnYakinBirlik(Vector3 p, Birlik kim)
    {
        Birlik e = null;
        float ed = 1e9f;
        for (int i = 0; i < birlikler.Count; i++)
        {
            var b = birlikler[i];
            if (b.Sayi == 0) continue;
            float d = Vector3.Distance(b.merkez == Vector3.zero ? b.Ort() : b.merkez, p);
            if (b.dagildi) d += 60;
            if (kim != null) d += UygunlukPuani(kim, b);
            if (d >= ed) continue;
            ed = d;
            e = b;
        }
        return e;
    }

    static float UygunlukPuani(Birlik kim, Birlik b)
    {
        float d = 0;
        if (kim.sinif == Sinif.Suvari)
        {
            if (b.sinif == Sinif.Mizrakli) d += 40;
            else if (b.sinif == Sinif.Okcu) d -= 35;
            else if (b.sinif == Sinif.AtliOkcu) d += 25;
        }
        if (kim.sinif == Sinif.Mizrakli && b.atliBirlik) d -= 10;
        if (!kim.atliBirlik && b.sinif == Sinif.AtliOkcu) d += 45;
        return d;
    }

    // ---------------------------------------------------------------- adim
    public void Adim(float dt)
    {
        for (int i = 0; i < birlikler.Count; i++) birlikler[i].Adim(dt);
        ozetT -= dt;
        if (ozetT < 0)
        {
            ozetT = .5f;
            Ozetle();
        }
        YedekAdim(dt);
        SancakAdim(dt);
    }

    void Ozetle()
    {
        kalanS = 0;
        savasanS = 0;
        float m = 0;
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (!s.Canli) continue;
            kalanS++;
            m += s.moral;
            if (s.yz == null || !s.yz.kaciyor) savasanS++;
        }
        moralOrt = kalanS > 0 ? m / kalanS : 0;
        CokusBak();
    }

    /// <summary>Ezici ustunluk karsisinda kalan bir avuc asker tek tek avlanmayi beklemez: ordu topluca cozulur.</summary>
    void CokusBak()
    {
        // surlarin ardindaki garnizonun kacacak yeri yoktur: son birkac kisiye dek dayanir
        bool garnizon = Savas.I.kusatma && takim == Savas.I.kusatma.savunan;
        if (garnizon && savasanS > Mathf.Max(3, bas * .1f)) return;
        if (Savas.I.DuelloMu || Savas.I.KarTopuMu || yedek > 0 || Savas.I.sure < 45) return;
        if (savasanS == 0 || kalanS > bas * .38f || savasanS > bas * .25f || dusman.savasanS < savasanS * 2.4f || moralOrt > 52) return;
        bool boz = false;
        for (int i = 0; i < birlikler.Count; i++)
        {
            var b = birlikler[i];
            if (b.Sayi == 0 || b.dagildi) continue;
            b.Boz(true);
            boz = true;
        }
        if (boz) Savas.I.Bildir(takim == 0 ? "Ordumuz çözülüyor!" : "Düşman ordusu çözülüyor!", takim == 0 ? 1 : 0);
    }

    // ---------------------------------------------------------------- sancak
    void SancakAdim(float dt)
    {
        if (sancaktar && !sancaktar.Canli) sancaktar = null;
        if (sancaktar || !sancakYer.HasValue) return;
        sancakT -= dt;
        if (sancakT > 0) return;
        sancakT = 1.5f;
        var e = SancagiAlacak(sancakYer.Value);
        if (!e)
        {
            if (kalanS < 4) sancakYer = null;
            return;
        }
        if (!e.SancakAl()) return;
        sancaktar = e;
        sancakYer = null;
        sancakVar = true;
        for (int i = 0; i < hepsi.Count; i++) hepsi[i].moral = Mathf.Min(100, hepsi[i].moral + 7);
        Savas.I.Bildir(takim == 0 ? "Sancağımız yeniden yükseldi!" : "Düşman sancağını yeniden kaldırdı.", takim == 0 ? 0 : 2);
    }

    Savasci SancagiAlacak(Vector3 p)
    {
        Savasci e = null;
        float ed = 30;
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (!s.Canli || s.oyuncu || s.Atli || s.Mesgul || s.yz == null || s.yz.kaciyor || s.Sil.Menzilli || s == komutan) continue;
            float d = Vector3.Distance(s.Konum, p);
            if (d >= ed) continue;
            ed = d;
            e = s;
        }
        return e;
    }

    public void SancakDustu(Vector3 p)
    {
        sancakYer = p;
        sancakT = 7;
        sancaktar = null;
        sancakVar = false;
        SavasMoral.SancakDustu(this);
        Savas.I.Bildir(takim == 0 ? "Demir Sancağımız düştü! Moral sarsıldı." : "Düşman sancağı düştü!", takim == 0 ? 1 : 0);
    }
}
