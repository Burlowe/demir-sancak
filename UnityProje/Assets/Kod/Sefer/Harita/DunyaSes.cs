using UnityEngine;

/// <summary>Harita ortam sesi: genel ruzgar/kus zemini + yaklastikca deniz ve sehir ugultusu. Klipleri "ses" gorevi uretir; yoksa sessiz kalir.</summary>
public sealed class DunyaSes
{
    readonly DunyaGorunum d;
    readonly AudioSource deniz, sehir;

    public DunyaSes(DunyaGorunum g)
    {
        d = g;
        Ses.Ortam("ortam_dunya", .45f);
        Ses.Muzik("muzik_dunya", .5f);                             // tema surumunu Ses kendisi secer
        deniz = Kaynak("dunya_deniz");
        sehir = Kaynak("dunya_sehir");
    }

    AudioSource Kaynak(string ad)
    {
        var c = Varliklar.I.Ses(ad);
        if (!c) return null;
        var a = d.gameObject.AddComponent<AudioSource>();
        a.clip = c;
        a.loop = true;
        a.spatialBlend = 0;
        a.volume = 0;
        a.playOnAwake = false;
        a.Play();
        return a;
    }

    public void Guncelle(float dt)
    {
        var p = d.kamera.odak;
        float yakin = 1 - Mathf.InverseLerp(60, 260, d.kamera.uzak);
        if (deniz) deniz.volume = Mathf.MoveTowards(deniz.volume, Mathf.InverseLerp(45, -5, DunyaUret.Kara(p.x, p.y)) * (.25f + .55f * yakin) * Ayarlar.sesEfekt, dt * .5f);
        if (!sehir) return;
        int y = d.YakinYer(p, out float u);
        float g = y < 0 ? 0 : Mathf.InverseLerp(d.veri.yaricap[y] * 2.6f, d.veri.yaricap[y] * .6f, u) * yakin * (DunyaUret.Yerler[y].tur == YerTur.Sehir ? .7f : .4f) * (1 - d.isik.gece * .6f);
        sehir.volume = Mathf.MoveTowards(sehir.volume, g * Ayarlar.sesEfekt, dt * .5f);
    }
}
