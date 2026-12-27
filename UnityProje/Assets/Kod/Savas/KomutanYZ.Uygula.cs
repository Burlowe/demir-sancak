using System.Collections.Generic;
using UnityEngine;

/// <summary>Doktrinlerin asama asama uygulanmasi: bekleme, yuruyus, hucum, suvari kanadi, sahte ricat, savasi birakma.</summary>
public partial class KomutanYZ
{
    Vector3 yuru;
    bool yuruBas;
    int ricatAsama;
    float kovalama0, temasT;
    readonly Dictionary<Birlik, int> kf = new Dictionary<Birlik, int>();
    readonly Dictionary<Birlik, float> kt = new Dictionary<Birlik, float>();

    // ---------------------------------------------------------------- plan secimi
    void PlanSec()
    {
        int kalan = o.Kalan;
        if (CekilmeliMi(kalan))
        {
            Degis(Plan.Cekilme);
            return;
        }
        bool sikisik = oran < .42f && kalan > 5 && moral < 46 && uzak < 60 && planT > 14;
        if (plan != Plan.GeriCekilme && sikisik && !dendi.Contains("Düşman geri çekilip toparlanıyor!"))
        {
            Degis(Plan.GeriCekilme);
            return;
        }
        switch (plan)
        {
            case Plan.GeriCekilme:
                if (planT > 18 || uzak < 22 && planT > 7) Degis(Plan.Hucum);
                break;
            case Plan.Kurulum:
                if (planT > KurulumSure) Degis(IlkPlan());
                break;
            case Plan.Savunma:
            case Plan.OkDuellosu:
                BeklemeBak();
                break;
            case Plan.Ilerleme:
                if (uzak < 32 || temas) Degis(doktrin == Doktrin.SahteRicat && ricatAsama == 0 ? Plan.Hucum : Plan.Hucum);
                break;
            case Plan.Hucum:
                if (doktrin == Doktrin.SahteRicat && ricatAsama == 0 && planT > 11 && oran > .55f) RicatBasla();
                break;
            case Plan.SahteRicat:
                RicatBak();
                break;
        }
    }

    float KurulumSure => doktrin == Doktrin.Topyekun || doktrin == Doktrin.Yagma ? 2 : 5;

    Plan IlkPlan()
    {
        switch (doktrin)
        {
            case Doktrin.TepeSavunmasi:
            case Doktrin.KampSavunmasi: return Plan.Savunma;
            case Doktrin.OkDuellosu: return Plan.OkDuellosu;
            default: return Plan.Ilerleme;
        }
    }

    /// <summary>Savunmada sabir: dusman gelirse karsi hucum, ok yiyorsak ya da rakip de bekliyorsa yuruyus.</summary>
    void BeklemeBak()
    {
        bool okYiyor = kayipO > Mathf.Max(3, o.bas * .06f) && !temas;
        if (doktrin == Doktrin.KampSavunmasi)
        {
            if (uzak < 34 || temas || okYiyor) Degis(Plan.Hucum);
            return;
        }
        if (temas && CiddiTemasVar() || uzak < 19)
        {
            // once saf karsilar; dusman yorulup sarsilinca karsi hucum gelir
            temasT += komutansiz ? 2.2f : .8f;
            bool kirildi = D.moralOrt < 47 || moral > D.moralOrt + 14 || oran > 1.35f;
            if (kirildi && temasT > 6 || temasT > 50) Degis(Plan.Hucum);
            return;
        }
        if (okYiyor && okOnlar >= okBiz * .8f) Degis(Plan.Ilerleme);
        else if (plan == Plan.OkDuellosu && OkKalan() < 10) Degis(Plan.Ilerleme);
        else if (planT > (plan == Plan.OkDuellosu ? 65 : 55) + mizac * 25 || oran > 1.7f) Degis(Plan.Ilerleme);
    }

    bool CiddiTemasVar()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi > 0 && b.temas && !b.atliBirlik && CiddiTemas(b)) return true;
        }
        return false;
    }

    int OkKalan()
    {
        int n = 0;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.sinif != Sinif.Okcu && b.sinif != Sinif.AtliOkcu) continue;
            for (int k = 0; k < b.uye.Count; k++)
            {
                int y = b.uye[k].IlkMenzilli();
                if (y >= 0) n += b.uye[k].mermi[y];
            }
        }
        return n;
    }

    // ---------------------------------------------------------------- uygulama
    void Uygula()
    {
        bool kalkanli = okOnlar > .12f && uzak > 34;
        var agir = doktrin == Doktrin.KalkanDuvari || kalkanli ? Duzen.Kalkan : Duzen.Saf;
        switch (plan)
        {
            case Plan.Kurulum:
                yuruBas = false;
                Hat(mevzi, Geo.Duz(onlar - mevzi).normalized, Duzen.Saf);
                break;
            case Plan.Savunma:
            case Plan.OkDuellosu:
                yuruBas = false;
                Hat(mevzi, Geo.Duz(onlar - mevzi).normalized, okOnlar > .12f || uzak < 46 ? Duzen.Kalkan : Duzen.Saf);
                AtliOkcuSal();
                if (doktrin == Doktrin.TepeSavunmasi && temas) SuvariKanat();
                break;
            case Plan.Ilerleme:
                Yuru(agir);
                break;
            case Plan.Hucum:
                HucumUygula();
                break;
            case Plan.SahteRicat:
                break;
            case Plan.GeriCekilme:
                GeriCek();
                break;
        }
    }

    /// <summary>Hat, en agir birligi bekleyerek adim adim ilerler; yagmacilar koye, digerleri orduya yurur.</summary>
    void Yuru(Duzen agir)
    {
        if (!yuruBas)
        {
            yuruBas = true;
            yuru = biz;
            gucluKanat = Pay(D, Sinif.Mizrakli) > .15f && D.Bul(Sinif.Mizrakli) is Birlik m && Vector3.Dot(m.merkez - onlar, sag) > 0 ? -1 : 1;
        }
        var ag = o.Bul(Sinif.AgirPiyade) ?? o.Bul(Sinif.HafifPiyade) ?? o.Bul(Sinif.Mizrakli);
        Vector3 ref_ = ag != null ? ag.merkez : biz;
        if (Geo.DuzKare(yuru, ref_) < 144) yuru += ile * (agir == Duzen.Kalkan ? 9 : 14);
        Hat(yuru, ile, agir);
        AtliOkcuSal();
        if (doktrin == Doktrin.Yagma) YagmaSal();
        if (uzak < 95) SuvariKanat();
    }

    /// <summary>Hizli birlikler dogrudan koyun ortasina kosar.</summary>
    void YagmaSal()
    {
        if (!yagmaYeri.HasValue) return;
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            bool hizli = b.sinif == Sinif.Suvari || b.sinif == Sinif.HafifPiyade && Kanat(b) < 0;
            if (!hizli || b.Sayi == 0 || Kilitli(b)) continue;
            if (b.dusmanYakin < 12)
            {
                HucumVer(b, Duzen.Saf);
                Kilitle(b, 10);
                continue;
            }
            Ver(b, Emir.Ilerle, yagmaYeri.Value, Birlik.Aci(yagmaYeri.Value - b.merkez), Duzen.Genis);
            De("Yağmacıların bir kolu doğruca köye koşuyor!", 1);
        }
    }

    void HucumUygula()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || Kilitli(b) || b.sinif == Sinif.Suvari) continue;
            if (b.sinif == Sinif.Okcu)
            {
                HucumVer(b, Duzen.Genis);
                continue;
            }
            bool agir = b.sinif == Sinif.AgirPiyade;
            var d = agir && doktrin == Doktrin.KalkanDuvari ? Duzen.Kalkan : agir && oran > 1.2f ? Duzen.Kama : Duzen.Saf;
            // egik hatta zayif kanat, guclu kanat carpisana dek bekler
            if (doktrin == Doktrin.EgikHat && planT < 14 && !b.temas && b.dusmanYakin > 14 && Vector3.Dot(b.merkez - biz, sag) * gucluKanat < -4) continue;
            HucumVer(b, d);
        }
        if (doktrin == Doktrin.OrsCekic && planT < 6 && !SuvariYolda()) return;
        SuvariKanat();
    }

    bool SuvariYolda()
    {
        foreach (var f in kf.Values)
        {
            if (f > 0) return true;
        }
        return kt.Count > 0;
    }

    void AtliOkcuSal()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.sinif != Sinif.AtliOkcu || b.Sayi == 0 || b.emir == Emir.Hucum || Kilitli(b)) continue;
            b.EmirVer(Emir.Hucum);
            De("Atlı okçuları çevremizde dönüyor!", 1);
        }
    }

    void GeriCek()
    {
        Vector3 g = Birlik.Sinirla(biz + o.usYon * 40);
        float aci = Birlik.Aci(ile);
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0) continue;
            if (b.sinif == Sinif.AtliOkcu) HucumVer(b, Duzen.Genis);
            else Ver(b, Emir.Ilerle, g + sag * (((int)b.sinif - 2) * 6), aci, b.sinif == Sinif.AgirPiyade ? Duzen.Kalkan : Duzen.Saf);
        }
    }

    // ---------------------------------------------------------------- suvari kanadi
    /// <summary>Suvari once yana acilir, sonra okculara ya da mesgul piyadenin arkasina dalgalar halinde hucum eder.</summary>
    void SuvariKanat()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.sinif != Sinif.Suvari || b.Sayi == 0 || Kilitli(b)) continue;
            kf.TryGetValue(b, out int f);
            kt.TryGetValue(b, out float bas);
            Vector3 yan = sag * Kanat(b);
            if (f == 0) KanadaAcil(b, yan, bas);
            else if (f == 1) KanattanVur(b, yan, bas);
            else if (Time.time - bas > 11)
            {
                kf[b] = 1;
                kt[b] = Time.time;
            }
        }
    }

    void KanadaAcil(Birlik b, Vector3 yan, float bas)
    {
        Vector3 h = Birlik.Sinirla(onlar + yan * 58 - ile * 6);
        if (b.emir != Emir.Ilerle || Geo.DuzKare(b.hedef, h) > 625)
        {
            b.DuzenVer(Duzen.Saf);
            b.EmirVer(Emir.Ilerle, h, Birlik.Aci(onlar - h));
        }
        if (!kt.ContainsKey(b))
        {
            kt[b] = bas = Time.time;
            De(Vector3.Dot(yan, Savas.I.OyuncuSag) > 0 ? "Düşman süvarisi sağ kanadımıza yöneldi!" : "Düşman süvarisi sol kanadımıza yöneldi!", 1);
        }
        float sure = Time.time - bas;
        if (!b.Vardi && sure < 24 && !(temas && sure > 7) && Geo.DuzKare(b.merkez, onlar) > 34 * 34) return;
        kf[b] = 1;
        kt[b] = Time.time;
    }

    void KanattanVur(Birlik b, Vector3 yan, float bas)
    {
        if (b.emir != Emir.Hucum)
        {
            b.DuzenVer(Duzen.Saf);
            b.EmirVer(Emir.Hucum);
            De(D.Bul(Sinif.Okcu) != null ? "Süvariler okçularımıza saldırıyor!" : "Süvariler kanattan hücum ediyor!", 1);
        }
        if (Time.time - bas < 26 || b.Can() > .6f || b.Sayi < 3 || !dendi.Add("cekil" + b.ad)) return;
        kf[b] = 2;
        kt[b] = Time.time;
        b.EmirVer(Emir.Ilerle, Birlik.Sinirla(biz + yan * 40 + o.usYon * 15), Birlik.Aci(ile));
        De("Düşman süvarisi toparlanmak için geri çekildi.", 0);
    }

    // ---------------------------------------------------------------- sahte ricat
    void RicatBasla()
    {
        ricatAsama = 1;
        Degis(Plan.SahteRicat);
        kovalama0 = Vector3.Dot(onlar, o.usYon);
        Ses.Cal("boru_cekil", biz, .8f);
        Vector3 g = Birlik.Sinirla(biz + o.usYon * 46);
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.bozgun || b.sinif == Sinif.AtliOkcu) continue;
            if (b.atliBirlik)
            {
                Vector3 kan = Birlik.Sinirla(biz + sag * (Kanat(b) * 52) + o.usYon * 12);
                b.EmirVer(Emir.Ilerle, kan, Birlik.Aci(-sag * Kanat(b)));
                continue;
            }
            b.EmirVer(Emir.Cekil, g + sag * (((int)b.sinif - 2) * 8));
        }
    }

    /// <summary>Rakip saflarini bozup kovaladiysa don ve cembere al; kovalamadiysa duzgun hucuma gec.</summary>
    void RicatBak()
    {
        float kovaladi = Vector3.Dot(onlar, o.usYon) - kovalama0;
        bool yem = kovaladi > 12 && planT > 6;
        if (!yem && planT < 15) return;
        ricatAsama = 2;
        if (yem) De("Kaçış numarasıydı! Düşman geri dönüp bizi çembere alıyor!", 1);
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.bozgun) continue;
            if (b.atliBirlik) kf[b] = 1;
            b.EmirVer(Emir.Hucum);
        }
        Degis(yem ? Plan.Hucum : Plan.Ilerleme);
    }

    // ---------------------------------------------------------------- savasi birakma
    /// <summary>Kazanilamayacak meydan savasinda akilli komutan ordusunun kalanini kurtarir. Haydutlar ve yagmacilar beklemez, zaten bozulur.</summary>
    bool CekilmeliMi(int kalan)
    {
        if (o.takim == 0 || komutansiz || o.kr == 3 || o.yedek > 0 || Savas.I.sure < 60) return false;
        return oran < .34f && kalan > 5 && kalan < o.bas * .5f && moral < 58;
    }

    void CekilmeAdim()
    {
        for (int i = 0; i < o.birlikler.Count; i++)
        {
            var b = o.birlikler[i];
            if (b.Sayi == 0 || b.bozgun) continue;
            if (b.emir != Emir.Cekil)
            {
                b.DuzenVer(Duzen.Saf);
                b.EmirVer(Emir.Cekil, Savas.SinirIci(b.merkez + o.usYon * 400, 3));
            }
            // artci: yetisilen birlik doner ve dovusur, digerleri kenara ulasinca cikar
            for (int k = b.uye.Count - 1; k >= 0; k--)
            {
                var u = b.uye[k];
                if (Savas.SinirDisi(u.Konum + o.usYon * 7)) Savas.I.Kacti(u);
            }
        }
        if (planT > 45)
        {
            for (int i = 0; i < o.birlikler.Count; i++)
            {
                if (o.birlikler[i].Sayi > 0) o.birlikler[i].Boz(true);
            }
        }
    }
}
