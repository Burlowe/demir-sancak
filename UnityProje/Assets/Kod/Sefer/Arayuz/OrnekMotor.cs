using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Yalniz arayuz testi icin motor taklidi: her cagriyi deftere yazar ve OrnekDurum uzerinde gorunur bir degisiklik yapar.</summary>
public class OrnekMotor : MotorKapi
{
    public readonly List<string> defter = new List<string>();
    void Y(string m) => defter.Add(m);
    Yerlesim Yer(int id) => D.yerlesimler[id];
    static AskerYigin Bul(List<AskerYigin> l, string t) => l.Find(a => a.tip == t);

    static void Ekle(List<AskerYigin> l, string t, int n)
    {
        var a = Bul(l, t);
        if (a == null) l.Add(new AskerYigin(t, n));
        else a.saglam += n;
    }

    bool Ode(int n) { if (O.altin < n) return false; O.altin -= n; return true; }

    // ---------------------------------------------------------------- sorgular
    public override float Hiz(Grup g) => g.id == 0 ? 6.4f : 5 + g.id % 4;
    public override string HizAciklama(Grup g) => "Yol +%30\n48 asker −%12\nSüvari oranı +%6\nYük −%4";
    public override int AzamiAsker() => 40 + 3 * O.seviye + 7 * O.yetenek[3];
    public override string AzamiAskerAciklama() => $"Temel 40\nSeviye +{3 * O.seviye}\nLiderlik +{7 * O.yetenek[3]}";
    static float Maas(List<AskerYigin> l) => l.Sum(a => a.Toplam * (Askerler.Bul(a.tip)?.maas ?? 0));
    public override float GunlukMaas(Grup g) => Maas(g.askerler);
    public override float GarnizonMaasi(int dv) => D.yerlesimler.Where(y => y.devlet == dv).Sum(y => Maas(y.garnizon) * .5f);
    public override float GunlukErzak(Grup g) => (g.askerler.Sum(a => a.Toplam) + 1) / 10f;
    public override float ErzakGun(Grup g) => g.erzak / Mathf.Max(.1f, GunlukErzak(g));
    public override float GunlukGelir(int dv) => D.yerlesimler.Where(y => y.devlet == dv).Sum(y => VergiGeliri(y.id));
    public override float GunlukGider(int dv) => GarnizonMaasi(dv) + (dv == OYUNCU ? GunlukMaas(G) : D.gruplar.Where(g => g.devlet == dv).Sum(g => GunlukMaas(g)));
    public override float VergiGeliri(int yer) => Yer(yer).nufus * .06f * (.5f + Yer(yer).zenginlik / 100);
    public override float SavunmaGucu(int yer) => SeferMotoru.Guc(Yer(yer).garnizon) * (1.4f + .15f * Yer(yer).yapi[0]);
    public override string MoralAciklama(Grup g) => "Temel 50\nZafer +8\nErzak bol +6\nLiderlik +6\nYaralılar −4";
    public override float SeviyeXp(int s) => 90 + 65 * (s - 1) + 12 * (s - 1) * (s - 1);
    public override string YetenekAciklama(Yetenek y, int v) => y switch
    {
        Yetenek.YakinDovus => $"Yakın dövüş hasarı +%{3 * v}, vuruş hızı +%{1.5f * v:0.#}",
        Yetenek.Okculuk => $"Ok sapması -%{6 * v}, ok hasarı +%{2.5f * v:0.#}, yay germe +%{3 * v}, görüş +%{1.5f * v:0.#}",
        Yetenek.Binicilik => $"At hızı +%{1.5f * v:0.#}, manevra +%{3 * v}, hücum hasarı +%{4 * v}, harita hızı +%{2 * v}",
        Yetenek.Liderlik => $"Asker sınırı +{7 * v}, moral +{2 * v}, asker ücreti -%{1.5f * v:0.#}, talim hızı artar",
        Yetenek.Ticaret => $"Alış fiyatı -%{2 * v}, satış fiyatı +%{3 * v}, vergi +%{2 * v}",
        _ => $"Can +{8 * v}, dayanıklılık yenilenmesi +%{4 * v}, yaralılar +%{6 * v} daha çabuk iyileşir"
    };
    public override bool Dusman(int a, int b) => a != b && (a == HAYDUT || b == HAYDUT || D.devletler[a].savasta.Contains(b) || D.devletler[b].savasta.Contains(a));
    public override int GarnizonSiniri(int yer) => 40 + 25 * Yer(yer).yapi[3];
    public override string ZeminAd(Vector2 p) => DunyaUret.I.Tur(p).ToString();

    // ---------------------------------------------------------------- ordu
    public override int IseAlimFiyat(int yer, string tip) => Askerler.Bul(tip).ucret;
    public override Cevap AskerTopla(int yer, string tip, int n)
    {
        Y($"AskerTopla {yer} {tip} {n}");
        var a = Bul(Yer(yer).havuz, tip);
        if (a == null || a.saglam < n) return Cevap.Hayir("Bu kadar gönüllü yok.");
        if (G.askerler.Sum(x => x.Toplam) + n > AzamiAsker()) return Cevap.Hayir("Asker sınırını aşıyorsun.");
        if (!Ode(IseAlimFiyat(yer, tip) * n)) return Cevap.Hayir("Altının yetmiyor.");
        a.saglam -= n;
        if (a.saglam <= 0) Yer(yer).havuz.Remove(a);
        Ekle(G.askerler, tip, n);
        return Cevap.Tamam($"{n} {Askerler.Bul(tip).ad} sancağına katıldı.");
    }
    public override int Gelistirilebilir(string tip, string hedef) => Gelistirilebilir(tip);
    public override int Gelistirilebilir(string tip)
    {
        var a = Bul(G.askerler, tip);
        var t = Askerler.Bul(tip);
        return a == null || t.yukselt.Length == 0 ? 0 : Mathf.Min(a.saglam, Mathf.FloorToInt(a.xp / Mathf.Max(1, t.xpGerek)), O.altin / Mathf.Max(1, Askerler.Bul(t.yukselt[0]).gelisim));
    }
    public override Cevap AskerGelistir(string tip, string hedef, int n)
    {
        Y($"AskerGelistir {tip} {hedef} {n}");
        var a = Bul(G.askerler, tip);
        if (n <= 0 || n > Gelistirilebilir(tip)) return Cevap.Hayir("Deneyim ya da altın yetmiyor.");
        Ode(Askerler.Bul(hedef).gelisim * n);
        a.saglam -= n;
        a.xp -= n * Askerler.Bul(tip).xpGerek;
        if (a.Toplam <= 0) G.askerler.Remove(a);
        Ekle(G.askerler, hedef, n);
        return Cevap.Tamam($"{n} asker {Askerler.Bul(hedef).ad} oldu.");
    }
    public override Cevap AskerBirak(string tip, int n) { Y($"AskerBirak {tip} {n}"); var a = Bul(G.askerler, tip); a.saglam -= Mathf.Min(n, a.saglam); if (a.Toplam <= 0) G.askerler.Remove(a); return Cevap.Tamam($"{n} asker terhis edildi."); }
    public override Cevap GarnizonaVer(int yer, string tip, int n)
    {
        Y($"GarnizonaVer {yer} {tip} {n}");
        var a = Bul(G.askerler, tip);
        a.saglam -= n;
        if (a.Toplam <= 0) G.askerler.Remove(a);
        Ekle(Yer(yer).garnizon, tip, n);
        return Cevap.Tamam($"{n} asker garnizona katıldı.");
    }
    public override Cevap GarnizondanAl(int yer, string tip, int n)
    {
        Y($"GarnizondanAl {yer} {tip} {n}");
        var a = Bul(Yer(yer).garnizon, tip);
        a.saglam -= n;
        if (a.Toplam <= 0) Yer(yer).garnizon.Remove(a);
        Ekle(G.askerler, tip, n);
        return Cevap.Tamam($"{n} asker orduna katıldı.");
    }
    public override void AskerSirala(int e, int y) { Y($"AskerSirala {e} {y}"); var a = G.askerler[e]; G.askerler.RemoveAt(e); G.askerler.Insert(y, a); }

    // ---------------------------------------------------------------- pazar
    public override int AlisFiyat(int yer, Esya e) => Mathf.RoundToInt(Esyalar.Fiyat(e) * 1.08f);
    public override int SatisFiyat(int yer, Esya e) => Esyalar.Fiyat(e) / 2;
    public override Cevap SatinAl(int yer, int s, int n)
    {
        Y($"SatinAl {yer} {s} {n}");
        var e = Yer(yer).dukkan[s];
        if (!Ode(AlisFiyat(yer, e))) return Cevap.Hayir("Altının yetmiyor.");
        Yer(yer).dukkan.RemoveAt(s);
        O.envanter.Add(e);
        return Cevap.Tamam($"{Esyalar.Ad(e)} satın alındı.");
    }
    public override Cevap Sat(int yer, int s, int n) { Y($"Sat {yer} {s} {n}"); var e = O.envanter[s]; O.altin += SatisFiyat(yer, e) * n; e.adet -= n; if (e.adet <= 0) O.envanter.RemoveAt(s); return Cevap.Tamam($"{Esyalar.Ad(e)} satıldı."); }
    public override int MalFiyat(int yer, string mal, bool alis)
    {
        var t = Esyalar.Bul(mal.StartsWith("mal:") ? mal : "mal:" + mal);
        float k = Yer(yer).uretim == t.id.Substring(4) ? .62f : 1 + (((yer * 7 + t.id.Length * 13) % 9) - 3) * .08f;
        return Mathf.Max(1, Mathf.RoundToInt(t.fiyat * k * (alis ? 1.05f : .92f)));
    }
    public override Cevap MalAl(int yer, string mal, int n)
    {
        Y($"MalAl {yer} {mal} {n}");
        string id = "mal:" + mal.Replace("mal:", "");
        if (!Ode(MalFiyat(yer, mal, true) * n)) return Cevap.Hayir("Altının yetmiyor.");
        var e = O.envanter.Find(x => x.id == id);
        if (e == null) O.envanter.Add(new Esya(id, 1, n)); else e.adet += n;
        return Cevap.Tamam($"{n} {Esyalar.Bul(id).ad} alındı.");
    }
    public override Cevap MalSat(int yer, string mal, int n)
    {
        Y($"MalSat {yer} {mal} {n}");
        string id = "mal:" + mal.Replace("mal:", "");
        var e = O.envanter.Find(x => x.id == id);
        if (e == null) return Cevap.Hayir("Elinde yok.");
        O.altin += MalFiyat(yer, mal, false) * n;
        e.adet -= n;
        if (e.adet <= 0) O.envanter.Remove(e);
        return Cevap.Tamam($"{n} {Esyalar.Bul(id).ad} satıldı.");
    }
    public override int ErzakFiyat(int yer) => Yer(yer).tur == YerTur.Koy ? 7 : 10;
    public override Cevap ErzakAl(int yer, int n) { Y($"ErzakAl {yer} {n}"); if (!Ode(ErzakFiyat(yer) * n)) return Cevap.Hayir("Altının yetmiyor."); G.erzak += n; return Cevap.Tamam($"{n} erzak yüklendi."); }
    public override bool YuvayaUyar(Esya e, int y)
    {
        var t = Esyalar.Bul(e.id);
        return t != null && (y < 4 ? t.tur == EsyaTur.Silah || t.tur == EsyaTur.Kalkan : (int)t.tur == y - 2);
    }
    public override Cevap Kusan(int s, int y) { Y($"Kusan {s} {y}"); var e = O.envanter[s]; if (!YuvayaUyar(e, y)) return Cevap.Hayir("Bu yuvaya uymaz."); O.envanter.RemoveAt(s); if (O.kusanilan[y] != null) O.envanter.Insert(s, O.kusanilan[y]); O.kusanilan[y] = e; return Cevap.Tamam(); }
    public override Cevap Cikar(int y) { Y($"Cikar {y}"); if (O.kusanilan[y] == null) return Cevap.Hayir("Yuva boş."); O.envanter.Add(O.kusanilan[y]); O.kusanilan[y] = null; return Cevap.Tamam(); }

    // ---------------------------------------------------------------- yerlesim, gorev
    public override void YerlesimdenCik() { Y("YerlesimdenCik"); G.yerlesim = -1; }
    public override Cevap Dinlen(int yer, float saat) { Y($"Dinlen {yer} {saat}"); D.saat += saat; O.can = Mathf.Min(1, O.can + .3f); return Cevap.Tamam($"{saat:0} saat dinlendiniz."); }
    public override int DinlenBedeli(int yer, float saat) => Yer(yer).devlet == OYUNCU ? 0 : Mathf.CeilToInt(saat * 1.8f);
    public override Cevap YapiKur(int yer, Yapi y)
    {
        Y($"YapiKur {yer} {y}");
        if (!Ode(YapiFiyat(yer, y))) return Cevap.Hayir("Altının yetmiyor.");
        Yer(yer).insaat = (int)y;
        Yer(yer).insaatBiter = D.saat + YapiSure(yer, y);
        return Cevap.Tamam("İnşaat başladı.");
    }
    public override int YapiFiyat(int yer, Yapi y) => 400 * (Yer(yer).yapi[(int)y] + 1) + (int)y * 60;
    public override float YapiSure(int yer, Yapi y) => 24 * (1 + Yer(yer).yapi[(int)y]);
    public override string YapiAciklama(Yapi y, int v) => new[] { $"Surlar ok ve darbeye karşı +%{20 * v} dayanır.", $"Kapı canı +%{35 * v}.", $"Kulelerde {4 * v} okçu yuvası.", $"Garnizon sınırı +{25 * v}, gönüllüler daha sık gelir.", $"Kuşatmada {2 * v} gün daha dayanır." }[(int)y];
    public override bool YapiUygun(int yer, Yapi y) => Yer(yer).tur != YerTur.Koy || y >= Yapi.Kisla;
    public override Cevap KoyYagmala(int yer) { Y($"KoyYagmala {yer}"); O.altin += 180; G.yerlesim = -1; return Cevap.Tamam("Yağma: 180 altın, 12 erzak."); }
    public override bool Girilir(int yer) => Yer(yer).devlet == OYUNCU || !Dusman(OYUNCU, Yer(yer).devlet);
    public override Cevap GorevAl(int yer, int s) { Y($"GorevAl {yer} {s}"); var g = Yer(yer).teklifler[s]; Yer(yer).teklifler.RemoveAt(s); g.durum = GorevDurum.Aktif; D.gorevler.Add(g); return Cevap.Tamam("Görev kabul edildi: " + g.baslik); }
    public override Cevap GorevBirak(int id) { Y($"GorevBirak {id}"); D.gorevler.RemoveAll(g => g.id == id); return Cevap.Tamam("Görev bırakıldı."); }
    public override Vector2? GorevHedefi(GorevT g) => g.hedefYer >= 0 ? Yer(g.hedefYer).konum : g.hedefKamp >= 0 ? D.kamplar[g.hedefKamp].konum : (Vector2?)null;
    public override bool TurnuvaVar(int yer) => Yer(yer).tur == YerTur.Sehir;
    public override Cevap TurnuvaGir(int yer, int b) { Y($"TurnuvaGir {yer} {b}"); return Ode(b) ? Cevap.Tamam("Turnuvaya yazıldın.") : Cevap.Hayir("Altının yetmiyor."); }

    // ---------------------------------------------------------------- krallik ve savas
    public override Cevap SavasIlan(int dv) { Y($"SavasIlan {dv}"); D.devletler[OYUNCU].savasta.Add(dv); D.devletler[dv].savasta.Add(OYUNCU); return Cevap.Tamam($"{D.devletler[dv].ad} ile savaştasın."); }
    public override int BarisBedeli(int dv) => 600 + dv * 150;
    public override Cevap BarisTeklif(int dv, int a) { Y($"BarisTeklif {dv} {a}"); if (a < BarisBedeli(dv)) return Cevap.Hayir("Teklifi az buldular."); Ode(a); D.devletler[OYUNCU].savasta.Remove(dv); D.devletler[dv].savasta.Remove(OYUNCU); return Cevap.Tamam("Barış imzalandı."); }
    public override Cevap KusatmaBaslat(int yer) { Y($"KusatmaBaslat {yer}"); G.durum = GrupDurum.Kusat; G.hedefId = yer; G.hedefTur = HedefTur.Yerlesim; Yer(yer).kusatan = 0; return Cevap.Tamam("Kuşatma başladı."); }
    public override Cevap KusatmaHucum() { Y("KusatmaHucum"); return Cevap.Tamam(); }
    public override void KusatmaBirak() { Y("KusatmaBirak"); if (G.hedefId >= 0) Yer(G.hedefId).kusatan = -1; G.durum = GrupDurum.Bekle; G.hedefId = -1; }
    public override string KusatmaDurumu() => "Hücuma hazırsınız. Mancınıklar: 6 saat\nKaledeki erzak: yaklaşık 2 gün\nSavunan: 46 asker, savunma gücü 78";
    public override float KusatmaHazirlik() => .72f;
    public override bool KrallikKurulabilir() => !D.devletler[OYUNCU].kurulu && D.yerlesimler.Any(y => y.devlet == OYUNCU && y.tur != YerTur.Koy);
    public override Cevap KrallikKur(string ad, Sancak s, int b) { Y($"KrallikKur {ad} {b}"); var d = D.devletler[OYUNCU]; d.ad = ad; d.kisa = ad; d.sancak = s; d.baskent = b; d.kurulu = true; return Cevap.Tamam($"{ad} kuruldu!"); }
    public override Cevap BaskentYap(int yer) { Y($"BaskentYap {yer}"); D.devletler[OYUNCU].baskent = yer; return Cevap.Tamam($"Yeni başkent: {Yer(yer).ad}"); }
    public override Cevap YetenekArtir(Yetenek y) { Y($"YetenekArtir {y}"); if (O.puan <= 0) return Cevap.Hayir("Yetenek puanın yok."); O.puan--; O.yetenek[(int)y]++; return Cevap.Tamam(); }

    public override SavasGirdi KarsilasmaSec(KarsilasmaSecim s)
    {
        Y($"KarsilasmaSec {s}");
        SeferMotoru.I.karsilasma = null;
        if (s == KarsilasmaSecim.Otomatik) SeferMotoru.I.sonOzet = OrnekDurum.Ozet(D);
        return null;
    }
    public override void GanimetAl(SavasOzet o, List<Esya> l) { Y($"GanimetAl {(l == null ? "hepsi" : l.Count.ToString())}"); O.envanter.AddRange(l ?? o.ganimet); }

    // ---------------------------------------------------------------- kayit
    public List<KayitBilgi> kayitlar = OrnekDurum.Kayitlar();
    public override SeferDurum YeniSefer(YeniSeferSecim s) { Y($"YeniSefer {s.ad} {s.kayitAd} zorluk {s.zorluk} kultur {s.kultur} gecmis {s.gecmis} set {s.baslangicSeti} sancak {s.sancak.desen}/{s.sancak.arma}"); return OrnekDurum.Kur(); }
    public override List<KayitBilgi> Kayitlar() => kayitlar;
    public override string SonKayit() => kayitlar.Count > 0 ? kayitlar[0].dosya : null;
    public override Cevap KayitYaz(string dosya)
    {
        Y($"KayitYaz {dosya}");
        kayitlar.RemoveAll(k => k.dosya == dosya);
        kayitlar.Insert(0, new KayitBilgi { dosya = dosya, ad = D.kayitAd, tarih = "27.12.2026 14:05", karakter = O.ad, ozet = "Demirkapı yakınında", oynanan = 5400, gun = D.Gun, seviye = O.seviye, altin = O.altin, surum = 1 });
        return Cevap.Tamam("Kaydedildi.");
    }
    public override SeferDurum KayitOku(string dosya, out string hata) { Y($"KayitOku {dosya}"); hata = ""; return OrnekDurum.Kur(); }
    public override Cevap KayitSil(string dosya) { Y($"KayitSil {dosya}"); kayitlar.RemoveAll(k => k.dosya == dosya); return Cevap.Tamam("Kayıt silindi."); }
    public override void SefereGir(SeferDurum d) => Y("SefereGir");
    public override void SavasaGir(SavasGirdi g) => Y("SavasaGir");
}
