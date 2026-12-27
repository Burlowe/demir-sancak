using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Oyuncu dusunce: dost askerleri izleme ve birinin yerine gecerek savasa devam. Ayrica testlerin otomatik oyuncusu.</summary>
public partial class OyuncuKontrol
{
    float olduT;
    AskerYZ oto;
    Birlik otoB;

    public void OyuncuOldu()
    {
        olduT = 0;
        izlenen = null;
        nisan = false;
        yay.Guncelle(null, false, 1);
    }

    void Izle(Mouse f, float dt)
    {
        olduT += dt;
        if (sv.DuelloMu || sv.KarTopuMu && sv.ordular[0].Kalan == 0 || olduT < 1.6f) return;
        if (izlenen == null || !izlenen.Canli) izlenen = Sonraki(null, 0);
        if (izlenen == null) return;
        if (!komutaEkrani && f.leftButton.wasPressedThisFrame) izlenen = Sonraki(izlenen, 1);
        if (!komutaEkrani && f.rightButton.wasPressedThisFrame) izlenen = Sonraki(izlenen, -1);
        etkilesim = $"{izlenen.ad} olarak savaşa devam et";
        if (TusAyar.Basildi(Tus.Etkilesim)) Devral(izlenen);
    }

    static bool Devralinir(Savasci s) => s && s.Canli && !s.Mesgul && !(s.yz != null && s.yz.kaciyor);

    /// <summary>adim 0: dusen yere en yakin dost; aksi halde listede ileri/geri.</summary>
    Savasci Sonraki(Savasci s, int adim)
    {
        var l = sv.ordular[0].hepsi;
        if (adim == 0)
        {
            Savasci e = null;
            float en = 1e9f;
            Vector3 k = p ? p.Konum : Vector3.zero;
            for (int i = 0; i < l.Count; i++)
            {
                if (!Devralinir(l[i])) continue;
                float d = (l[i].Konum - k).sqrMagnitude;
                if (d >= en) continue;
                en = d;
                e = l[i];
            }
            return e;
        }
        int bas = l.IndexOf(s);
        for (int i = 1; i <= l.Count; i++)
        {
            var q = l[((bas + adim * i) % l.Count + l.Count) % l.Count];
            if (Devralinir(q)) return q;
        }
        return s;
    }

    public void Devral(Savasci s)
    {
        if (s == null || !s.Canli) return;
        var eski = p;
        if (eski) eski.oyuncu = false;
        p = s;
        sv.oyuncu = s;
        if (s.birlik != null)
        {
            s.birlik.uye.Remove(s);
            s.birlik.Diz();
            s.birlik = null;
        }
        s.yz = null;
        s.g = default;
        s.g.sapma = s.sapma;
        if (s.eylem == Eylem.It) s.ItBit();
        s.OyuncuYap(true);
        s.can = Mathf.Max(s.can, s.canMax * .75f);
        s.canMax *= 1.15f;
        sv.ordular[0].komutan = s;
        kSapma = s.sapma;
        izlenen = null;
        sv.Bildir($"Komuta artık sende: {s.ad}", 0);
        Ses.Cal2("boru_takip", .7f);
        if (eski) IstatistikAktar(eski, s);
    }

    static void IstatistikAktar(Savasci a, Savasci b)
    {
        b.oldurme += a.oldurme;
        b.verilenHasar += a.verilenHasar;
        b.isabet += a.isabet;
        b.atis += a.atis;
        b.engellenen += a.engellenen;
        b.alinanHasar += a.alinanHasar;
    }

    // ---------------------------------------------------------------- otomatik test oyuncusu (askerlerle ayni karar)
    void OtoOyna(float dt)
    {
        if (oto == null || oto.s != p)
        {
            otoB = new Birlik { ordu = sv.ordular[0], sinif = p.Atli ? Sinif.Suvari : Sinif.AgirPiyade, emir = Emir.Hucum, atliBirlik = p.Atli, ad = "oyuncu", bas = 1 };
            otoB.uye.Add(p);
            otoB.capa = p.Konum;
            otoB.EmirVer(Emir.Hucum);
            oto = new AskerYZ(p, otoB);
        }
        if (sv.asama == Savas.Asama.Savas)
        {
            p.moral = Mathf.Max(p.moral, 75);
            otoB.merkez = p.Konum;
            otoB.Adim(dt);
            p.yz = oto;
            oto.Adim(dt);
            p.yz = null;
        }
        kSapma = Mathf.LerpAngle(kSapma, p.g.sapma, dt * 5);
        kEgim = Mathf.Lerp(kEgim, 10, dt * 3);
        if (p.Sil.Menzilli) nisanNokta = p.Konum + p.atisYon * 40;
    }
}
