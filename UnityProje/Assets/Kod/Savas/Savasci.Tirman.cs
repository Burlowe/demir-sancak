using UnityEngine;

/// <summary>Kusatma: merdivene tirmanma ve kocbasi itme.</summary>
public partial class Savasci
{
    float tirY;
    public float TirmanY => tirY;

    public void TirmanBasla(Merdiven m)
    {
        if (TamGovde || Atli) return;
        KarTopuGizle();
        merdiven = m;
        EylemKoy(Eylem.Tirman);
        if (cc) cc.enabled = false;
        sapma = g.sapma = m.Sapma;
        ileri = Geo.Yonden(sapma);
        KonumYaz(m.Nokta(0), Quaternion.Euler(0, sapma, 0));
        Taban("tirman", .15f);
        if (silahObj) silahObj.SetActive(false);
        m.tirmanan.Add(this);
        tirY = 0;
    }

    void TirmanAdim(float dt)
    {
        if (merdiven == null || !merdiven.gameObject.activeInHierarchy)
        {
            TirmanBit(false);
            return;
        }
        float v = oyuncu ? Mathf.Clamp(Vector3.Dot(g.hareket, merdiven.Ileri) * 1.5f, -1.5f, 1.5f) : 1.35f;
        if (v > 0 && OnumDolu()) v = 0;
        tirY += v * dt;
        faz = Mathf.Repeat(faz + v * dt / 1.2f, 1);
        an.SetFloat(pFaz, faz);
        if (tirY >= merdiven.Boy)
        {
            TirmanBit(true);
            return;
        }
        if (tirY < 0 || oyuncu && g.zipla)
        {
            TirmanBit(false);
            return;
        }
        KonumYaz(merdiven.Nokta(tirY / merdiven.Boy), Quaternion.Euler(0, merdiven.Sapma, 0));
    }

    bool OnumDolu()
    {
        var l = merdiven.tirmanan;
        for (int i = 0; i < l.Count; i++)
        {
            var s = l[i];
            if (s != this && s.Canli && s.tirY > tirY && s.tirY - tirY < 1.7f) return true;
        }
        return false;
    }

    void TirmanBit(bool ust)
    {
        var m = merdiven;
        merdiven = null;
        if (m) m.tirmanan.Remove(this);
        EylemKoy(Eylem.Yok);
        if (silahObj) silahObj.SetActive(true);
        if (ust && m) KonumYaz(m.Ust);
        dusBas = konum.y;
        yerde = ust;
        dusey = 0;
        havaY = 0;
        tabanDurum = 0;
        Taban("Hareket", .15f);
        UstDurus(.1f);
        if (cc) cc.enabled = true;
        hiz = ust && m ? m.Ileri * 1.5f : Vector3.zero;
    }

    // ---------------------------------------------------------------- kocbasi
    public void ItBasla()
    {
        if (TamGovde) return;
        KarTopuGizle();
        EylemKoy(Eylem.It);
        Taban("it", .2f);
        if (silahObj) silahObj.SetActive(false);
    }

    public void ItBit()
    {
        if (eylem != Eylem.It) return;
        EylemKoy(Eylem.Yok);
        if (silahObj) silahObj.SetActive(true);
        Taban("Hareket", .2f);
        UstDurus();
    }

    public void ItYuru(Vector3 p, float sap, float v, float dt)
    {
        if (SavasZemin.Zemin(p + Vector3.up * 1.2f, 3, out var z)) p = z;
        sapma = sap;
        ileri = Geo.Yonden(sap);
        KonumYaz(Vector3.MoveTowards(konum, p, 5 * dt), Quaternion.Euler(0, sap, 0));
        faz = Mathf.Repeat(faz + v / 1.05f * dt, 1);
        an.SetFloat(pFaz, faz);
        hiz = Vector3.zero;
    }
}
