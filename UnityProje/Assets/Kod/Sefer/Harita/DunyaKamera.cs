using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Harita kamerasi: WASD/oklar/ekran kenari ve orta tusla kaydirma, tekerlekle yakinlasma (yaklastikca yatar), Q/E ya da sag tusla donus,
/// oyuncuyu izleme. Hareketler yumusatilir, kamera araziye girmez, harita disina cikmaz.
/// </summary>
public sealed class DunyaKamera
{
    public const float YAKIN = 17, UZAK = 820;
    readonly DunyaArazi arazi;
    readonly Transform t;
    readonly Camera kam;

    public Vector2 odak, odakH;                                  // bakilan nokta ve hedefi
    public float uzak = 95, uzakH = 95, yon, yonH;               // uzaklik ve donus (derece)
    float odakY;
    Vector3 tutulan;
    bool orta, sag;
    public bool sagSuruklendi;                                   // sag tus donus icin kullanildi (tiklama sayilmaz)
    Vector2 sagBas;
    public bool elle;                                            // bu kare elle kaydirildi: izleme birakilir

    public DunyaKamera(DunyaArazi a, Camera k) { arazi = a; kam = k; t = k.transform; }

    /// <summary>0 en yakin, 1 genel gorunum.</summary>
    public float Oran => Mathf.InverseLerp(Mathf.Log(YAKIN), Mathf.Log(UZAK), Mathf.Log(uzak));

    public float Egim(float u)
    {
        float o = Mathf.InverseLerp(Mathf.Log(YAKIN), Mathf.Log(UZAK), Mathf.Log(u));
        return Mathf.Lerp(27, 66, Mathf.Pow(o, .85f));
    }

    public void Git(Vector2 p, float yakinlik, bool hemen = false)
    {
        odakH = p;
        if (yakinlik > 0) uzakH = Mathf.Clamp(yakinlik, YAKIN, UZAK);
        if (!hemen) return;
        odak = p;
        uzak = uzakH;
        yon = yonH;
        odakY = Mathf.Max(0, arazi.Yuk(p.x, p.y));
    }

    public void Guncelle(float dt, bool girdi, bool fareSerbest)
    {
        elle = false;
        var k = Keyboard.current;
        var f = Mouse.current;
        float rad = yon * Mathf.Deg2Rad;
        Vector2 ileri = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)), yan = new Vector2(ileri.y, -ileri.x);
        if (girdi && k != null)
        {
            Vector2 v = Vector2.zero;
            if (TusAyar.Basili(Tus.Ileri) || k.upArrowKey.isPressed) v.y++;
            if (TusAyar.Basili(Tus.Geri) || k.downArrowKey.isPressed) v.y--;
            if (TusAyar.Basili(Tus.Sag) || k.rightArrowKey.isPressed) v.x++;
            if (TusAyar.Basili(Tus.Sol) || k.leftArrowKey.isPressed) v.x--;
            if (f != null && Application.isFocused && !Ayarlar.testte && fareSerbest && !orta && !sag)
            {
                var m = f.position.ReadValue();
                if (m.x >= 0 && m.y >= 0 && m.x <= Screen.width && m.y <= Screen.height)
                {
                    if (m.x < 3) v.x--;
                    if (m.x > Screen.width - 4) v.x++;
                    if (m.y < 3) v.y--;
                    if (m.y > Screen.height - 4) v.y++;
                }
            }
            if (v != Vector2.zero)
            {
                odakH += (ileri * v.y + yan * v.x).normalized * (uzak * .85f * dt * (TusAyar.Basili(Tus.Kos) ? 2 : 1));
                elle = true;
            }
            float d = (TusAyar.Basili(Tus.HaritaSagaDon) ? 1 : 0) - (TusAyar.Basili(Tus.HaritaSolaDon) ? 1 : 0);
            yonH += d * 95 * dt;
        }
        if (girdi && f != null) Fare(f, fareSerbest);
        odakH.x = Mathf.Clamp(odakH.x, 14, DunyaUret.En - 14);
        odakH.y = Mathf.Clamp(odakH.y, 10, DunyaUret.Boy - 20);
        float a = 1 - Mathf.Exp(-dt * 11);
        odak = Vector2.Lerp(odak, odakH, a);
        uzak = Mathf.Exp(Mathf.Lerp(Mathf.Log(uzak), Mathf.Log(uzakH), 1 - Mathf.Exp(-dt * 9)));
        yon = Mathf.Lerp(yon, yonH, a);
        odakY = Mathf.Lerp(odakY, Mathf.Max(0, arazi.Yuk(odak.x, odak.y)), 1 - Mathf.Exp(-dt * 5));
        Yerles();
    }

    void Fare(Mouse f, bool serbest)
    {
        var m = f.position.ReadValue();
        float s = f.scroll.ReadValue().y;
        if (serbest && Mathf.Abs(s) > .01f)
        {
            float once = uzakH;
            uzakH = Mathf.Clamp(uzakH * Mathf.Pow(.86f, Mathf.Clamp(s, -3, 3)), YAKIN, UZAK);
            // imlecin altindaki yere dogru yaklas
            if (s > 0 && arazi.Isin(kam.ScreenPointToRay(m), out var p))
            {
                odakH = Vector2.Lerp(odakH, new Vector2(p.x, p.z), (1 - uzakH / once) * .85f);
                if (Mathf.Abs(once - uzakH) > .01f && (new Vector2(p.x, p.z) - odakH).magnitude > uzakH * .12f) elle = true;
            }
        }
        if (f.middleButton.wasPressedThisFrame && serbest && arazi.Isin(kam.ScreenPointToRay(m), out tutulan)) orta = true;
        if (!f.middleButton.isPressed) orta = false;
        if (orta)
        {
            // tutulan nokta imlecin altinda kalsin
            var r = kam.ScreenPointToRay(m);
            if (r.direction.y < -.02f)
            {
                var q = r.GetPoint((tutulan.y - r.origin.y) / r.direction.y);
                var d = new Vector2(tutulan.x - q.x, tutulan.z - q.z);
                if (d.sqrMagnitude > .0001f)
                {
                    odakH = odak + Vector2.ClampMagnitude(d, uzak);
                    odak = odakH;
                    elle = true;
                }
            }
        }
        if (f.rightButton.wasPressedThisFrame && serbest) { sag = true; sagBas = m; sagSuruklendi = false; }
        if (sag && f.rightButton.isPressed)
        {
            if ((m - sagBas).magnitude > 6) sagSuruklendi = true;
            if (sagSuruklendi) yonH += f.delta.ReadValue().x * .16f;
        }
        if (!f.rightButton.isPressed) sag = false;
    }

    public void Yerles()
    {
        float e = Egim(uzak);
        var q = Quaternion.Euler(e, yon, 0);
        var o = new Vector3(odak.x, odakY + Mathf.Lerp(1.2f, 0, Oran), odak.y);
        var p = o - q * Vector3.forward * uzak;
        float y = Mathf.Max(0, arazi.Yuk(p.x, p.z)) + 2.6f;
        if (p.y < y) { p.y = y; q = Quaternion.LookRotation(o - p); }
        t.SetPositionAndRotation(p, q);
        kam.nearClipPlane = Mathf.Clamp(uzak * .06f, .6f, 20);
        kam.farClipPlane = uzak * 5 + 260;
    }
}
