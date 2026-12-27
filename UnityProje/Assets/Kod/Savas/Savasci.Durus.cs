using UnityEngine;

/// <summary>Dayaniklilik, durus (denge), bitkinlik, akis (zincir primi) ve isabet duraklamasi.</summary>
public partial class Savasci
{
    /// <summary>Dayaniklilik sifira indi; toparlanana dek yavas ve zayif, ama hala dovusebilir.</summary>
    [System.NonSerialized] public bool bitkin;
    /// <summary>Pes pese farkli yonlerden vurusta biriken akis (0-3).</summary>
    [System.NonSerialized] public int akis;
    /// <summary>Depar halinde mi (hareket kodu yazar).</summary>
    [System.NonSerialized] public bool depar;
    float dayanBekle, dengeBekle, dengeKoruma, akisT, vurusDur;
    bool donuk;

    const float BitkinCikis = 28;

    void DurusAdim(float dt)
    {
        dayanBekle -= dt;
        dengeBekle -= dt;
        dengeKoruma -= dt;
        akisT -= dt;
        if (akisT < 0) akis = 0;
        float yen = DayanYenilenme();
        if (dayanBekle > 0) yen *= .25f;
        dayan = Mathf.Min(100, dayan + dt * yen * (1 - Mathf.Min(60, yuk) * .008f) * etki.dayanYen);
        if (dayan <= 0)
        {
            dayan = 0;
            bitkin = true;
        }
        else if (bitkin && dayan > BitkinCikis) bitkin = false;
        if (dengeBekle <= 0 && denge < 100)
        {
            float d = eylem == Eylem.Savun ? 7 : Saldiriyor ? 9 : 17;
            denge = Mathf.Min(100, denge + dt * d * (bitkin ? .6f : 1));
        }
    }

    /// <summary>Durmak ve yurumek dinlendirir, kosmak az, depar hic dinlendirmez.</summary>
    float DayanYenilenme()
    {
        if (eylem == Eylem.Savun) return 4;
        if (eylem == Eylem.Hazir) return 1;
        if (Atli) return 12;
        if (depar) return 0;
        float v = hiz.x * hiz.x + hiz.z * hiz.z;
        return v < .2f ? 15 : v < 5.3f ? 12.5f : 8;
    }

    /// <summary>Dayaniklilik harcar; harcadiktan sonra kisa sure yenilenme yavaslar.</summary>
    void Harca(float d)
    {
        dayan = Mathf.Max(0, dayan - d);
        dayanBekle = .45f;
        if (dayan <= 0) bitkin = true;
    }

    /// <summary>Durusu sarsar. Tukenirse savunma kirilir ve true doner.</summary>
    public bool DengeDus(float d, Vector3 yon, Savasci vuran)
    {
        if (!Canli || Acikta || dengeKoruma > 0) return false;
        denge -= d * DurusZayiflik;
        dengeBekle = .9f;
        if (denge > 0) return false;
        DengeKir(yon, vuran);
        return true;
    }

    /// <summary>Usta ve agir zirhli asker yerinde saglam durur; acemi ve bitkin kolay sarsilir.</summary>
    float DurusZayiflik => (1.18f - .42f * birim.beceri) * (1 - Mathf.Min(50, zGovde) * .004f) * (bitkin ? 1.25f : 1);

    void DengeKir(Vector3 yon, Savasci vuran)
    {
        denge = 60;
        dengeKoruma = 3.5f;   // ust uste kirilip hic vuramadan olmesin
        akis = 0;
        durusKirilan++;
        if (Atli) Sarsil(.75f);
        else if (!TamGovde) Sendele(Geo.Duz(yon).normalized * 2.4f, 1.15f);
        Savas.I.DengeKirildi(this, vuran);
    }

    /// <summary>Mizragini atliya karsi yere dikmis mi (yapay zeka karari; oyuncu savunarak ya da saplamayi tutarak diker).</summary>
    public bool MizrakDikili => Sil.tip == SilahTip.Mizrak && !Mesgul
        && (yz != null && yz.mizrakDik || oyuncu && (eylem == Eylem.Savun || eylem == Eylem.Hazir));

    // ---------------------------------------------------------------- isabet duraklamasi
    /// <summary>Birkac milisaniyelik duraklama: agir darbenin hissedilmesi icin yalniz ilgili iki kisi donar.</summary>
    public void VurusDur(float sn)
    {
        if (uzaklik > 14 || !Canli) return;
        vurusDur = Mathf.Max(vurusDur, sn);
        if (donuk) return;
        donuk = true;
        an.speed = .05f;
    }

    bool VurusDurAdim(float dt)
    {
        if (!donuk) return false;
        vurusDur -= dt;
        if (vurusDur > 0) return true;
        donuk = false;
        vurusDur = 0;
        an.speed = 1;
        return false;
    }
}
