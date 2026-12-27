using UnityEngine;

/// <summary>Meydan savasina eklenen hedef (kamp, koy, kar topu). Arayuz Ad ve Oran'i cubuk olarak gosterebilir.</summary>
public abstract class SavasHedef
{
    protected Savas sv;
    /// <summary>Cubugun adi, dolulugu (0-1) ve dolmasi oyuncunun yararina mi.</summary>
    public string Ad = "", Soz = "Savaş başladı!";
    public float Oran;
    public bool Iyi = true;
    public Vector3 Merkez;
    public float Yaricap = 14;

    public virtual void Kur(Savas s) => sv = s;
    public abstract void Adim(float dt);
    public abstract bool Sonuc(out bool kazandi, out string neden);

    protected int Say(int takim) => sv.izgara.Say(Merkez, Yaricap, takim);
}

/// <summary>Haydut kampi baskini: hazirliksiz yakalanan cete dagiliyken basla, kampin ortasini tutarsan cete cozulur.</summary>
public class KampHedef : SavasHedef
{
    const float TutmaSure = 32;
    bool cozuldu;

    public override void Kur(Savas s)
    {
        base.Kur(s);
        Ad = "Kampın kontrolü";
        Soz = "Kampı bas! Toparlanmadan üstlerine çök.";
        Merkez = s.harita.avlu ? s.harita.avlu.position : s.ordular[1].us;
        Dagit(s.ordular[1]);
    }

    /// <summary>Cete ates baslarinda ve cadirlarda daginik baslar; saf tutmasi zaman alir.</summary>
    void Dagit(Ordu o)
    {
        for (int i = 0; i < o.hepsi.Count; i++)
        {
            var a = o.hepsi[i];
            if (a.Atli) continue;
            Vector2 r = Random.insideUnitCircle * Yaricap * 1.3f;
            Vector3 p = Merkez + new Vector3(r.x, 0, r.y);
            if (UnityEngine.AI.NavMesh.SamplePosition(p, out var nh, 5, UnityEngine.AI.NavMesh.AllAreas)) p = nh.position;
            if (SavasZemin.Zemin(p + Vector3.up * 3, 10, out var z)) p = z;
            a.Isinla(p, Random.Range(0f, 360f));
        }
    }

    public override void Adim(float dt)
    {
        if (sv.asama != Savas.Asama.Savas) return;
        int biz = Say(0);
        int onlar = Say(1);
        if (biz > onlar + 1)
        {
            if (Oran == 0) sv.Bildir("Kampın ortasını tutuyoruz!", 0);
            Oran = Mathf.Min(1, Oran + dt / TutmaSure * Mathf.Clamp((biz - onlar) / 5f, .5f, 1.6f));
        }
        else if (onlar > biz) Oran = Mathf.Max(0, Oran - dt / 25);
        if (Oran < 1 || cozuldu) return;
        cozuldu = true;
        sv.Bildir("Kamp elimizde! Haydutlar dağılıyor.", 0);
        foreach (var b in sv.ordular[1].birlikler)
        {
            if (b.Sayi > 0) b.Boz(true);
        }
    }

    public override bool Sonuc(out bool kazandi, out string neden)
    {
        kazandi = true;
        neden = "Haydut kampı dağıtıldı.";
        return cozuldu && sv.ordular[1].Savasan == 0;
    }
}

/// <summary>Koy savunmasi: yagmacilar koyun ortasinda bos kalirsa evleri yakar; yagma dolarsa koy kaybedilir.</summary>
public class KoyHedef : SavasHedef
{
    const float YagmaSure = 60;
    float haberT;

    public override void Kur(Savas s)
    {
        base.Kur(s);
        Ad = "Köyün yağmalanması";
        Soz = "Yağmacılar geliyor! Köyü koru.";
        Iyi = false;
        Yaricap = 16;
        Merkez = s.harita.avlu ? s.harita.avlu.position : s.ordular[0].us;
        if (s.ordular[1].yz != null) s.ordular[1].yz.yagmaYeri = Merkez;
    }

    public override void Adim(float dt)
    {
        if (sv.asama != Savas.Asama.Savas) return;
        var yz = sv.ordular[1].yz;
        if (yz != null && !yz.yagmaYeri.HasValue) yz.yagmaYeri = Merkez;
        haberT -= dt;
        int biz = Say(0);
        int onlar = Say(1);
        if (onlar > biz)
        {
            Oran = Mathf.Min(1, Oran + dt / YagmaSure * Mathf.Clamp((onlar - biz) / 5f, .5f, 1.6f));
            if (haberT < 0)
            {
                haberT = 20;
                sv.Bildir("Yağmacılar köyde! Evleri yakıyorlar.", 1);
            }
            if (Random.value < dt * 3)
            {
                Vector2 r = Random.insideUnitCircle * Yaricap;
                Efekt.Duman(Merkez + new Vector3(r.x, 1.5f, r.y), 2.2f, new Color(.25f, .23f, .22f, .5f));
            }
        }
        else if (biz > 0) Oran = Mathf.Max(0, Oran - dt / 90);
    }

    public override bool Sonuc(out bool kazandi, out string neden)
    {
        kazandi = false;
        neden = "Köy yağmalandı.";
        return Oran >= 1;
    }
}

/// <summary>Kar Topu Savasi: son ayakta kalan takim ya da uc dakika sonunda kalabalik kalan kazanir.</summary>
public class KarTopuHedef : SavasHedef
{
    public const float Sure = 180;

    public override void Kur(Savas s)
    {
        base.Kur(s);
        Ad = "Kalan süre";
        Soz = "Kar topu savaşı başladı!";
    }

    public override void Adim(float dt) => Oran = Mathf.Clamp01(1 - sv.sure / Sure);

    public override bool Sonuc(out bool kazandi, out string neden)
    {
        int a = sv.ordular[0].Kalan;
        int b = sv.ordular[1].Kalan;
        kazandi = b == 0 || a > b;
        neden = "";
        if (b == 0) neden = "Karşı takımın hepsi saf dışı!";
        else if (a == 0) neden = "Takımın tamamı saf dışı kaldı.";
        else if (sv.sure < Sure) return false;
        else if (a == b)
        {
            // esitlikte isabeti cok olan takim onde sayilir
            kazandi = Isabet(0) >= Isabet(1);
            neden = "Süre doldu: sayılar eşit, isabetler konuştu.";
        }
        else neden = kazandi ? $"Süre doldu: {a} kişiye {b} kişi kaldı." : $"Süre doldu: karşı takımda {b}, bizde {a} kişi kaldı.";
        return true;
    }

    int Isabet(int t)
    {
        int n = 0;
        foreach (var s in sv.ordular[t].hepsi) n += s.isabet;
        return n;
    }
}
