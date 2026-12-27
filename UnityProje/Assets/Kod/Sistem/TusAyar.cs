using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Tus
{
    // savas
    Ileri, Geri, Sol, Sag, Kos, Yavas, Zipla, Etkilesim, Tekme, AtCagir, Nara, Omuz, Silah1, Silah2, Silah3, Silah4,
    Takip, Hucum, Koru, Ilerle, Cekil, Ates, Birlik1, Birlik2, Birlik3, Birlik4, Birlik5, BirlikHepsi,
    DuzenSaf, DuzenKalkan, DuzenKama, DuzenGenis, Komuta, Istatistik, KarTopu,
    // harita
    HaritaDur, Hiz1, Hiz2, Hiz3, Envanter, Ordu, Karakter, Gorevler, Krallik, HizliKayit,
    // harita kamerasi (sona eklendi: eski kayitli tus dizileri bozulmaz)
    HaritaSolaDon, HaritaSagaDon, HaritaOdak
}

/// <summary>Degistirilebilir tuslar. Oyun kodu klavyeyi dogrudan degil bu sinif uzerinden okur. Esc ve Enter sabittir.</summary>
public static class TusAyar
{
    /// <summary>Harita baglaminin ilk isi: bundan oncekiler savasa aittir. Iki baglam ayni tusu kullanabilir.</summary>
    public const int HARITA_BAS = (int)Tus.HaritaDur;

    static readonly Key[] ilk =
    {
        Key.W, Key.S, Key.A, Key.D, Key.LeftShift, Key.LeftCtrl, Key.Space, Key.E, Key.F, Key.R, Key.V, Key.T, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
        Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0,
        Key.Z, Key.X, Key.C, Key.B, Key.Q, Key.Tab, Key.G,
        Key.Space, Key.Digit1, Key.Digit2, Key.Digit3, Key.I, Key.P, Key.K, Key.J, Key.L, Key.F5,
        Key.Q, Key.E, Key.F
    };

    public static readonly string[] Ad =
    {
        "İleri", "Geri", "Sol", "Sağ", "Koş / dörtnal", "Yavaş yürü", "Zıpla", "Etkileşim", "Tekme", "Atını çağır", "Nara", "Kamera omzu", "Silah 1", "Silah 2", "Silah 3", "Silah 4",
        "Emir: Takip", "Emir: Hücum", "Emir: Koru", "Emir: İlerle (basılı)", "Emir: Çekil", "Ateş serbest / kes", "Hafif piyade", "Ağır piyade", "Mızraklılar", "Okçular", "Atlılar", "Bütün ordu",
        "Saf düzeni", "Kalkan duvarı", "Kama", "Geniş aralık", "Komuta ekranı (basılı)", "İstatistik (basılı)", "Kar topu at",
        "Harita: dur / devam", "Harita: 1x", "Harita: 2x", "Harita: 4x", "Envanter", "Ordu", "Karakter", "Görevler", "Krallık", "Hızlı kayıt",
        "Harita: sola döndür", "Harita: sağa döndür", "Harita: orduma dön"
    };

    static readonly CultureInfo tr = new CultureInfo("tr-TR");
    static Key[] k;

    /// <summary>Her atamada artar: tus yazan arayuzler bunu izleyip kendini yeniler.</summary>
    public static int Surum { get; private set; }

    static Key[] K
    {
        get
        {
            if (k != null) return k;
            k = (Key[])ilk.Clone();
            if (Ayarlar.testte) return k;
            var p = PlayerPrefs.GetString("tuslar", "").Split(',');
            for (int i = 0; i < p.Length && i < k.Length; i++)
                if (int.TryParse(p[i], out int v) && v > 0 && Enum.IsDefined(typeof(Key), v)) k[i] = (Key)v;
            return k;
        }
    }

    public static Key Al(Tus t) => K[(int)t];
    public static Key Varsayilan(Tus t) => ilk[(int)t];
    public static void Koy(Tus t, Key y) { K[(int)t] = y; Yaz(); }

    /// <summary>Iki isin tuslarini degistirir (cakisma cozumunde kullanilir).</summary>
    public static void Takas(Tus a, Tus b)
    {
        (K[(int)a], K[(int)b]) = (K[(int)b], K[(int)a]);
        Yaz();
    }

    public static void Sifirla() { k = (Key[])ilk.Clone(); Yaz(); }

    static void Yaz()
    {
        Surum++;
        if (Ayarlar.testte) return;
        PlayerPrefs.SetString("tuslar", string.Join(",", Array.ConvertAll(K, x => ((int)x).ToString())));
        PlayerPrefs.Save();
    }

    public static bool Basili(Tus t) => Keyboard.current != null && Keyboard.current[Al(t)].isPressed;
    public static bool Basildi(Tus t) => Keyboard.current != null && Keyboard.current[Al(t)].wasPressedThisFrame;
    public static bool Birakildi(Tus t) => Keyboard.current != null && Keyboard.current[Al(t)].wasReleasedThisFrame;

    /// <summary>Oyuncunun atayabilecegi tus mu (Esc, Enter ve sistem tuslari ayrilmistir).</summary>
    public static bool Atanabilir(Key y) => y != Key.None && y != Key.Escape && y != Key.Enter && y != Key.NumpadEnter && y != Key.LeftMeta && y != Key.RightMeta && y != Key.ContextMenu && y != Key.PrintScreen;

    /// <summary>Ekranda gosterilecek tus adi (klavye duzenine gore).</summary>
    public static string Yazi(Tus t) => Yazi(Al(t));

    public static string Yazi(Key y)
    {
        switch (y)
        {
            case Key.Space: return "Boşluk";
            case Key.LeftShift: return "Shift";
            case Key.RightShift: return "Sağ Shift";
            case Key.LeftCtrl: return "Ctrl";
            case Key.RightCtrl: return "Sağ Ctrl";
            case Key.LeftAlt: return "Alt";
            case Key.RightAlt: return "AltGr";
            case Key.Tab: return "Tab";
            case Key.CapsLock: return "Caps Lock";
            case Key.Backspace: return "Geri sil";
            case Key.Delete: return "Delete";
            case Key.Insert: return "Insert";
            case Key.Home: return "Home";
            case Key.End: return "End";
            case Key.PageUp: return "Page Up";
            case Key.PageDown: return "Page Down";
            case Key.UpArrow: return "Yukarı ok";
            case Key.DownArrow: return "Aşağı ok";
            case Key.LeftArrow: return "Sol ok";
            case Key.RightArrow: return "Sağ ok";
        }
        string s = Keyboard.current != null ? Keyboard.current[y].displayName : null;
        if (string.IsNullOrEmpty(s)) s = y.ToString().Replace("Digit", "").Replace("Numpad", "Numpad ");
        if (s.StartsWith("Numpad", StringComparison.OrdinalIgnoreCase)) return "Num " + s.Substring(6).Trim().ToUpper(tr);
        return s.ToUpper(tr);
    }

    /// <summary>Ayni baglamda (savas ya da harita) baska bir ise atanmissa onu dondurur.</summary>
    public static Tus? Cakisan(Tus t, Key y)
    {
        bool savas = (int)t < HARITA_BAS;
        int a = savas ? 0 : HARITA_BAS, b = savas ? HARITA_BAS : ilk.Length;
        for (int i = a; i < b; i++) if (i != (int)t && K[i] == y) return (Tus)i;
        return null;
    }
}
