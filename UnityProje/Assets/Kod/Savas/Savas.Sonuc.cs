using UnityEngine;

/// <summary>Savasin bitisi: bitis kosullari, cekilme ve artci kayiplari.</summary>
public partial class Savas
{
    /// <summary>Oyuncu savasi birakti ("Savaştan çekil").</summary>
    [System.NonSerialized] public bool cekildi;
    /// <summary>Kamp, koy, kar topu gibi ek hedefler. null: dusmani dagitmak yeter.</summary>
    [System.NonSerialized] public SavasHedef hedef;
    /// <summary>Meydan savasinin gun batimi siniri (saniye).</summary>
    public const float GunBatimi = 900;

    void HedefKur()
    {
        if (KarTopuMu) hedef = new KarTopuHedef();
        else if (ayar.sefer == null) return;
        else if (ayar.sefer.tur == SavasTur.KampBaskini) hedef = new KampHedef();
        else if (ayar.sefer.tur == SavasTur.KoySavunma) hedef = new KoyHedef();
        hedef?.Kur(this);
    }

    void SonucBak()
    {
        if (KusatmaMi)
        {
            if (kusatma.Sonuc(out bool kz, out string nd)) Bitir(kz, nd);
            return;
        }
        if (hedef != null && hedef.Sonuc(out bool hk, out string hn))
        {
            Bitir(hk, hn);
            return;
        }
        if (Time.frameCount % 15 != 0) return;
        int a = ordular[0].Savasan;
        int b = ordular[1].Savasan;
        if (DuelloMu)
        {
            if (!oyuncu.Canli) Bitir(false, "Rakibin seni yere serdi.");
            else if (b == 0) Bitir(true, "Rakibini yere serdin.");
            return;
        }
        if (KarTopuMu) return;
        ArtikKacsin(ordular[0], a, b);
        ArtikKacsin(ordular[1], b, a);
        if (b == 0 && ordular[1].yedek == 0) Bitir(true, "Düşman ordusu dağıldı.");
        else if (a == 0 && ordular[0].yedek == 0) Bitir(false, "Ordumuz dağıldı.");
        else if (sure > GunBatimi) Bitir(ordular[0].KalanOran > ordular[1].KalanOran, "Gün battı, savaş kesildi.");
    }

    /// <summary>Duraklatma menusundeki "Savaştan çekil": artci kayiplariyla geri cekilir.</summary>
    public void Cekil()
    {
        if (asama == Asama.Bitti) return;
        cekildi = true;
        ArtciKaybi();
        SonBitir(false, "Savaş alanını terk ettin.");
    }

    readonly float[] umutsuzT = { -1, -1 };

    /// <summary>
    /// Ezici cogunluga karsi kalan uc bes kisi savasi dakikalarca surdurmez, sahayi terk eder (ozellikle oyalayan atli okcular).
    /// Oyuncu ayaktaysa kendi tarafi icin karari o verir.
    /// </summary>
    void ArtikKacsin(Ordu o, int kalan, int karsi)
    {
        // savas uzadikca esik gevser: sonucu belli bir savasi birkac atli dakikalarca surdurmesin
        float gec = Mathf.InverseLerp(150, 300, sure);
        float sinir = Mathf.Lerp(Mathf.Max(3, o.hepsi.Count / 12f), Mathf.Max(6, o.hepsi.Count / 7f), gec);
        bool umutsuz = kalan > 0 && o.yedek == 0 && !KusatmaMi && kalan <= sinir && karsi >= kalan * Mathf.Lerp(5, 1.9f, gec);
        umutsuz |= KusatmaMi && kalan > 0 && o.yedek == 0 && kalan <= Mathf.Max(3, o.hepsi.Count / 12) && karsi >= kalan * 5;
        if (!umutsuz || o.takim == 0 && oyuncu && oyuncu.Canli)
        {
            umutsuzT[o.takim] = -1;
            return;
        }
        if (umutsuzT[o.takim] < 0) umutsuzT[o.takim] = sure;
        if (sure - umutsuzT[o.takim] < 20) return;
        for (int i = 0; i < o.birlikler.Count; i++) o.birlikler[i].Boz(true);
        umutsuzT[o.takim] = -1;
    }

    public void Bitir(bool k, string neden)
    {
        if (asama == Asama.Bitti) return;
        // V1 arayuzu cekilmeyi bu cumleyle bildirir
        if (!k && neden.StartsWith("Savaş alanını terk"))
        {
            Cekil();
            return;
        }
        SonBitir(k, neden);
    }

    void SonBitir(bool k, string neden)
    {
        asama = Asama.Bitti;
        kazandi = k;
        bitisNeden = neden;
        KacanlariYaz();
        kayit?.Kapat();
        Ses.Cal2(k ? "zafer" : "yenilgi", 1);
        int kazanan = k ? 0 : 1;
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (s.Canli && s.takim == kazanan && Random.value < .7f) s.Gosteri("sevinc");
        }
        if (k && !DuelloMu) Ses.Cal2("zafer_tezahurat", .8f);
    }

    /// <summary>Bitiste hala kacmakta olanlar kacmis sayilir.</summary>
    void KacanlariYaz()
    {
        if (kayit == null) return;
        for (int i = 0; i < hepsi.Count; i++)
        {
            var s = hepsi[i];
            if (s.Canli && s.yz != null && s.yz.kaciyor) kayit.Kacti(s);
        }
    }

    /// <summary>
    /// Cekilen ordunun arkada kalanlari: dusmanla ic ice olanlar ve yavaslar daha cok kayip verir, atlilar kolay siyrilir.
    /// </summary>
    void ArtciKaybi()
    {
        if (kayit == null) return;
        var o = ordular[0];
        float baski = Mathf.Clamp(ordular[1].Savasan / Mathf.Max(1f, o.Savasan), .4f, 2);
        if (ordular[1].Savasan == 0) return;
        for (int i = 0; i < o.hepsi.Count; i++)
        {
            var s = o.hepsi[i];
            if (!s.Canli || s.seferTip == null || s.yz != null && s.yz.kaciyor) continue;
            float d = izgara.EnYakin(s.Konum, 60, 0) is Savasci h && h ? Vector3.Distance(h.Konum, s.Konum) : 60;
            float p = d < 6 ? .15f : d < 20 ? .08f : .025f;
            if (s.Atli) p *= .35f;
            p *= baski * Mathf.Lerp(1.3f, .8f, s.moral / 100);
            if (Random.value >= p) continue;
            artci++;
            kayit.Dustu(s, null);
            s.seferTip = null;   // bir daha sayilmasin
        }
    }

    /// <summary>Cekilirken artcida dusen asker sayisi.</summary>
    [System.NonSerialized] public int artci;
}
