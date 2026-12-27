using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Seferdeki savasin kesin muhasebesi. Her asker turu icin: giren = olen + yarali + kacan + saglam.
/// Bir tarafin dusenleri, karsi tarafin devirdiklerine (askerler, oyuncu, komutan gibi turu olmayanlar, kaza) esittir.
/// </summary>
public class SavasKayit
{
    /// <summary>Dusenlerin bu orani olur, kalani yaralidir.</summary>
    public const float OlumOrani = .6f;

    public readonly Dictionary<string, KayipT>[] tip = { new Dictionary<string, KayipT>(), new Dictionary<string, KayipT>() };
    /// <summary>Turu olmayanlar (oyuncu, lord, sancaktar, kule okcusu): dusenler ve devirenler (oyuncunun devirdikleri ayri). sahipsiz: vurani belli olmayan dususler.</summary>
    public readonly int[] tipsizDusen = new int[2], tipsizDeviren = new int[2], sahipsizDusen = new int[2];
    public int oyuncuDevirdigi;

    readonly float[] olumPay = new float[2];
    bool kapandi;

    public SavasKayit()
    {
        olumPay[0] = Random.value;
        olumPay[1] = Random.value;
    }

    KayipT Al(Savasci s) => Al(s.takim, s.seferTip);

    KayipT Al(int t, string id)
    {
        if (!tip[t].TryGetValue(id, out var k)) tip[t][id] = k = new KayipT();
        return k;
    }

    public void Girdi(Savasci s) => Al(s).giren++;

    /// <summary>Savas bitince defter kapanir; sonraki dususler sayilmaz.</summary>
    public void Kapat() => kapandi = true;

    public void Dustu(Savasci s, Savasci v)
    {
        if (kapandi) return;
        if (s.seferTip != null) Dusur(s);
        else tipsizDusen[s.takim]++;
        if (!v || v.takim == s.takim)
        {
            sahipsizDusen[s.takim]++;
            return;
        }
        if (v.oyuncu) oyuncuDevirdigi++;
        else if (v.seferTip != null) Al(v).devirdigi++;
        else tipsizDeviren[v.takim]++;
    }

    void Dusur(Savasci s)
    {
        var k = Al(s);
        olumPay[s.takim] += OlumOrani;
        if (olumPay[s.takim] >= 1)
        {
            olumPay[s.takim] -= 1;
            k.olen++;
        }
        else k.yarali++;
    }

    public void Kacti(Savasci s)
    {
        if (!kapandi && s.seferTip != null) Al(s).kacan++;
    }

    public int Dusen(int t)
    {
        int n = 0;
        foreach (var k in tip[t].Values) n += k.olen + k.yarali;
        return n;
    }

    public int Deviren(int t)
    {
        int n = 0;
        foreach (var k in tip[t].Values) n += k.devirdigi;
        return n;
    }
}
