using System.Collections.Generic;
using UnityEngine;

/// <summary>Oyuncunun savas oncesi secimi ve mac ayarlari.</summary>
[System.Serializable]
public class DonanimSecimi
{
    public string kafa = "kafa_a", sac = "sac_kisa", sakal = "sakal_kisa", migfer = "burunluk", govde = "surkot", bacak = "zincir", eldiven = "deri", pelerin = "ek_pelerin", binek = "ova"; public string[] silahlar = { "kilic_a", "kalkan_a", "yay_a", "kargi_a" };
    /// <summary>Esya kalitesi, Karakter.kusanilan yuva sirasiyla (0-3 silah, 4 migfer, 5 govde, 6 bacak, 7 eldiven, 8 pelerin, 9 binek). 1 = siradan.</summary>
    public int[] kalite = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }; public int sacRenk = -1, tenRenk = -1; float Kz(int y) => kalite != null && kalite.Length > y ? Tanimlar.KaliteZirh[Mathf.Clamp(kalite[y], 0, 4)] : 1;
    ZirhT M => Tanimlar.Zirh(Tanimlar.Migferler, migfer); ZirhT G => Tanimlar.Zirh(Tanimlar.Govdeler, govde); ZirhT B => Tanimlar.Zirh(Tanimlar.Bacaklar, bacak); ZirhT E => Tanimlar.Zirh(Tanimlar.Eldivenler, eldiven);
    public float Kafa => M.kafa * Kz(4) + 2; public float Govde => M.govde * Kz(4) + G.govde * Kz(5); public float Kol => G.kol * Kz(5) + E.kol * Kz(7); public float Bacak => G.bacak * Kz(5) + B.bacak * Kz(6); public float Agirlik => M.agirlik + G.agirlik + B.agirlik + E.agirlik; public float ToplamAgirlik { get { float a = Agirlik; foreach (var s in silahlar) { var t = Tanimlar.Silah(s); if (t != null) a += t.agirlik; } return a; } }
    public List<string> Parcalar(BirimT b)
    {
        var l = new List<string>(); string m = M.parca.Length > 0 ? M.parca[0] : ""; bool kapali = m == "mig_buyuk" || m == "mig_bascinet" || m == "mig_kral"; bool tac = m == "mig_tac"; if (!kapali) { l.Add(kafa); if (m != "mig_maske") l.Add(sakal); if (m == "" || tac) l.Add(sac); } l.Add(m); l.AddRange(G.parca); l.AddRange(B.parca); l.AddRange(E.parca); l.Add(pelerin); foreach (var s in silahlar) { var t = Tanimlar.Silah(s); if (t != null && (t.tip == SilahTip.Yay || t.tip == SilahTip.Arbalet)) { l.Add("ek_okluk"); if (l.Contains("ek_pelerin")) l.Remove("ek_pelerin"); break; } } l.RemoveAll(string.IsNullOrEmpty); return l;
    }
    public static DonanimSecimi Varsayilan(int kr) => kr == 0 ? new DonanimSecimi() : kr == 2 ? new DonanimSecimi { kafa = "kafa_b", sac = "sac_orgu", sakal = "sakal_orgu", migfer = "c_gozluk", govde = "c_kurklu", bacak = "c_demir", eldiven = "deri", binek = "kuzey", silahlar = new[] { "balta_c", "kalkan_c", "yay_c", "kargi_c" } } : new DonanimSecimi { kafa = "kafa_c", sac = "sac_topuz", sakal = "sakal_pala", migfer = "sivri_lam", govde = "lamel", bacak = "pul", eldiven = "deri", binek = "bozkir", silahlar = new[] { "kilic_b", "kalkan_b", "yay_b", "kargi_b" } };
    public DonanimSecimi Kopya() => JsonUtility.FromJson<DonanimSecimi>(JsonUtility.ToJson(this));
}
