using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

/// <summary>Oyuncusuz dunya: cok tohumlu uzun simulasyon; sahiplik, savas, ordu buyuklugu, haydut, performans.</summary>
public static class DunyaTest
{
    public static SeferMotoru Kur(int tohum, int zorluk = 1, int kultur = 0)
    {
        var d = SeferMotoru.YeniSefer(new YeniSeferSecim { tohum = tohum, zorluk = zorluk, kultur = kultur, ad = "Alp" });
        return new SeferMotoru(d);
    }

    /// <summary>Oyuncuyu dunyadan soyutlar: kenarda, dokunulmaz.</summary>
    static void Soyutla(SeferMotoru m)
    {
        var g = m.OyuncuGrup;
        g.yerlesim = 10;
        g.konum = m.Yer(10).konum;
        g.durum = GrupDurum.Yerlesimde;
        g.erzak = 1e6f;
        m.d.oyuncu.altin = 100000000;
        m.d.dokunulmaz = 1e9;
    }

    public static string Denetle(SeferMotoru m)
    {
        foreach (var g in m.d.gruplar)
        {
            if (!DunyaUret.I.Gecilir(g.konum)) return $"{g.ad} gecilmez yerde {g.konum}";
            foreach (var a in g.askerler) if (a.saglam < 0 || a.yarali < 0 || Askerler.Bul(a.tip) == null || float.IsNaN(a.xp)
                || a.xp < -1) return $"{g.ad} bozuk yigin {a.tip} {a.saglam}/{a.yarali} xp {a.xp}";
            if (g.id != 0 && SeferMotoru.SayTum(g.askerler) == 0) return g.ad + " bos grup " + g.tur + " " + g.durum;
            if (g.durum == GrupDurum.Savasta && g.id != 0) { bool v = false; foreach (var s in m.d.savaslar) if (s.saldiran.Contains(g.id) || s.savunan.Contains(g.id)) v = true;
                if (!v) return g.ad + " savassiz savasta"; }
            if (g.durum == GrupDurum.Kusat && m.Yer(g.hedefId).kusatan < 0) return g.ad + " kusatmasiz kusatici";
            if (g.durum == GrupDurum.Yerlesimde && g.yerlesim < 0) return g.ad + " yerlesimsiz yerlesimde";
        }
        foreach (var y in m.d.yerlesimler)
        {
            if (y.kusatan >= 0 && (m.GrupBul(y.kusatan) == null)) return y.ad + " kusatani yok";
            if (float.IsNaN(y.nufus) || y.nufus < 0 || y.zenginlik < 0 || y.zenginlik > 100 || y.sadakat < 0 || y.sadakat > 100) return y.ad + " bozuk deger";
            if (y.bagli >= 0 && m.Yer(y.bagli).devlet != y.devlet) return y.ad + " bagli oldugu kaleden ayri";
            foreach (var a in y.garnizon) if (a.saglam < 0 || a.yarali < 0) return y.ad + " bozuk garnizon";
        }
        for (int i = 0; i < 4; i++) foreach (int o in m.d.devletler[i].savasta) if (!m.d.devletler[o].savasta.Contains(i)) return "tek yonlu savas " + i + "-" + o;
        return null;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(IntPtr is_parcacigi, out ulong cevrim);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();

    static ulong Cevrim() { QueryThreadCycleTime(GetCurrentThread(), out ulong c); return c; }

    /// <summary>Islemcinin mikrosaniyedeki cevrim sayisi (en iyi olcum: kesintisiz kosu).</summary>
    static double CevrimHizi()
    {
        double en = 0;
        for (int d = 0; d < 40; d++)
        {
            ulong c = Cevrim();
            long t = Stopwatch.GetTimestamp(), son = t + Stopwatch.Frequency / 200;
            while (Stopwatch.GetTimestamp() < son) { }
            en = Math.Max(en, (Cevrim() - c) / ((Stopwatch.GetTimestamp() - t) * 1e6 / Stopwatch.Frequency));
        }
        return en;
    }

    /// <summary>
    /// Kare basi maliyet, is parcaciginin kendi islemci cevrimleriyle olculur (baska programlarin araya girmesi sayilmaz);
    /// duvar saati bilgi olarak yazilir. 60 FPS'te 1x, 2x ve 4x hizda sure ve GC ayirmasi.</summary>
    public static int Performans(int tohumSayisi, int gun)
    {
        T.Sifirla();
        double hiz = CevrimHizi();
        foreach (var (ad, dt) in new[] { ("1x", .01f), ("2x", .02f), ("4x", .04f) })
        {
            var sure = new List<double>();
            var duvar = new List<double>();
            long bayt = 0; int bos = 0;
            for (int t = 0; t < tohumSayisi; t++)
            {
                var m = Kur(900 + t);
                Soyutla(m);
                for (int i = 0; i < 200; i++) m.Adim(.1f);                                  // isinma
                int n = (int)(gun * 24 / dt);
                for (int i = 0; i < n; i++)
                {
                    long a = GC.GetAllocatedBytesForCurrentThread(), b = Stopwatch.GetTimestamp();
                    ulong c = Cevrim();
                    m.Adim(dt);
                    sure.Add((Cevrim() - c) / hiz);
                    duvar.Add((Stopwatch.GetTimestamp() - b) * 1e6 / Stopwatch.Frequency);
                    a = GC.GetAllocatedBytesForCurrentThread() - a;
                    bayt += a;
                    if (a == 0) bos++;
                    m.olaylar.Clear();
                }
            }
            sure.Sort();
            duvar.Sort();
            double top = 0; foreach (var s in sure) top += s;
            Console.WriteLine($"{ad}: kare basi ort {top / sure.Count:0.0} us, %99 {sure[(int)(sure.Count * .99)]:0} us, %99.9 {sure[(int)(sure.Count * .999)]:0} us, en uzun {sure[sure.Count - 1] / 1000:0.0} ms (duvar saati %99.9 {duvar[(int)(duvar.Count * .999)]:0} us, en uzun {duvar[duvar.Count - 1] / 1000:0.0} ms); GC {bayt / (double)sure.Count:0} bayt/kare, ayirmasiz kare %{bos * 100.0 / sure.Count:0.0}");
            T.Ok(top / sure.Count < 100, ad + " ortalama < 0.1 ms");
            T.Ok(sure[(int)(sure.Count * .999)] < 3000, ad + " %99.9 < 3 ms");
            T.Ok(bos > sure.Count * .8, ad + " karelerin cogu ayirmasiz");
        }
        return T.Bitir("performans");
    }

    /// <summary>Bir tohumun haber defterini yazar (metin denetimi).</summary>
    public static void HaberYaz(int tohum, int gun)
    {
        var m = Kur(tohum);
        Soyutla(m);
        double son = -1;
        for (int g = 0; g < gun * 24; g++)
        {
            m.Adim(1);
            foreach (var h in m.d.haberler) if (h.saat > son) Console.WriteLine($"gun {(int)(h.saat / 24) + 1,3} {h.saat % 24:00}:00 {h.tur,-8} {h.metin}");
            son = m.d.saat;
        }
        foreach (var y in m.d.yerlesimler) foreach (var q in y.teklifler) Console.WriteLine($"{y.ad}: {q.tur} | {q.baslik} | {q.aciklama} | {q.odulAltin} altin {q.odulXp} xp {q.sure} saat");
    }

    public static int Calistir(int tohumSayisi, int gun, int zorluk)
    {
        T.Sifirla();
        Console.WriteLine($"dunya: {tohumSayisi} tohum, {gun} gun, zorluk {zorluk}. Kale sayilari A/B/S/H (10 kale), son sutun koy dahil en buyuk pay");
        int buyuk = 0, erkenYikim = 0, elDegistiren = 0, yikilan = 0;
        double msToplam = 0;
        float lordTop = 0; int lordN = 0;
        for (int t = 1; t <= tohumSayisi; t++)
        {
            var m = Kur(t * 101, zorluk);
            Soyutla(m);
            var satir = new StringBuilder();
            int savas = 0, fetih = 0, baris = 0, ilan = 0, kusatma = 0, puskurtme = 0, isyan = 0, yagma = 0, ilkYikim = -1;
            double enUzun = 0; float enBuyukPay = 0; float haydut = 0; int ornek = 0; float ortLord = 0; int sonHaber = 0, sonSavas = 0; string bozuk = null;
            var sw = Stopwatch.StartNew();
            var hs = new HashSet<int>();
            float[] hazine = new float[3];
            for (int g = 1; g <= gun; g++)
            {
                for (int i = 0; i < 480; i++)
                {
                    long b = Stopwatch.GetTimestamp();
                    m.Adim(.05f);
                    enUzun = Math.Max(enUzun, (Stopwatch.GetTimestamp() - b) * 1000.0 / Stopwatch.Frequency);
                    foreach (var s in m.d.savaslar) if (hs.Add(s.id)) savas++;
                    if (m.karsilasma != null) { bozuk = "karsilasma acildi " + m.karsilasma.tur; m.karsilasma = null; m.d.acikKarsilasma = null; }
                }
                bozuk = bozuk ?? Denetle(m);
                foreach (var h in m.d.haberler) if (h.saat > (g - 1) * 24 + 8 && h.saat <= g * 24 + 8)
                    {
                        if (h.metin.Contains("ele geçirdi")) fetih++;
                        else if (h.metin.Contains("ateşkes")) baris++;
                        else if (h.metin.Contains("savaş açtı")) ilan++;
                        else if (h.metin.Contains(" kuşattı")) kusatma++;
                        else if (h.metin.Contains("püskürtüldü")) puskurtme++;
                        else if (h.metin.Contains("ayaklandı")) isyan++;
                        else if (h.metin.Contains("yağmaladı")) yagma++;
                    }
                float hd = 0; int ln = 0; float ls = 0;
                foreach (var q in m.d.gruplar) { if (q.tur == GrupTur.Haydut) hd++; if (q.tur == GrupTur.Lord) { ln++; ls += SeferMotoru.SayTum(q.askerler); } }
                haydut += hd; ornek++; ortLord += ln > 0 ? ls / ln : 0; lordTop += ls; lordN += ln;
                int[] k = new int[5]; int[] tum = new int[5];
                foreach (var y in m.d.yerlesimler) { tum[y.devlet]++; if (y.tur != YerTur.Koy) k[y.devlet]++; }
                for (int i = 0; i < 3; i++) { enBuyukPay = Mathf.Max(enBuyukPay, tum[i] / 22f); if (k[i] == 0 && ilkYikim < 0) ilkYikim = g; }
                if (g % (gun / 5) == 0) satir.Append($" {k[0]}/{k[1]}/{k[2]}/{k[4]}");
            }
            sw.Stop();
            for (int i = 0; i < 3; i++) hazine[i] = m.d.devletler[i].hazine;
            msToplam += sw.Elapsed.TotalMilliseconds;
            if (enBuyukPay > .601f) buyuk++;
            if (ilkYikim >= 0) yikilan++;
            if (ilkYikim >= 0 && ilkYikim < 40) erkenYikim++;
            if (fetih > 0) elDegistiren++;
            Console.WriteLine($"#{t,2}{satir} | pay %{enBuyukPay * 100:0} yikim {(ilkYikim < 0 ? "-" : ilkYikim.ToString()),3} | savas {savas} kusatma {kusatma} fetih {fetih} puskurtme {puskurtme} isyan {isyan} yagma {yagma} | ilan {ilan} baris {baris} | lord ort {ortLord / ornek:0} haydut {haydut / ornek:0.0} | hazine {hazine[0]:0}/{hazine[1]:0}/{hazine[2]:0} | {sw.Elapsed.TotalMilliseconds / gun:0.0} ms/gun, en uzun adim {enUzun:0.0} ms");
            T.Ok(bozuk == null, $"tohum {t} tutarlilik", bozuk);
        }
        Console.WriteLine($"ozet: >%60 olan {buyuk}/{tohumSayisi}, 40. gunden once yikilan {erkenYikim}, toplam yikilan {yikilan}, el degistiren {elDegistiren}, lord ortalamasi {lordTop / lordN:0.0}, {msToplam / tohumSayisi / gun:0.00} ms/gun");
        T.Ok(buyuk <= tohumSayisi * .2f, "kartopu yok (en cok %20 tohumda pay > %60)", buyuk.ToString());
        T.Ok(erkenYikim == 0, "40. gunden once kimse yikilmaz", erkenYikim.ToString());
        T.Ok(elDegistiren >= tohumSayisi * .8f, "kaleler el degistirir", elDegistiren.ToString());
        T.Ok(lordTop / lordN > 25 && lordTop / lordN < 70, "lord birlikleri 25-70");
        T.Ok(msToplam / tohumSayisi / gun < 30, "performans < 30 ms/gun");
        return T.Bitir("dunya");
    }
}
