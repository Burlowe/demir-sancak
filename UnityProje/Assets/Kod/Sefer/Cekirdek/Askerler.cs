using System.Collections.Generic;
using UnityEngine;

/// <summary>Seferdeki asker turu: gelisim agacinin bir dugumu.</summary>
public class AskerT
{
    public string id, ad; public int kultur, kademe; public Sinif sinif; public int ucret, gelisim; public float maas, xpGerek, guc; public string[] yukselt; public BirimT b;   // ucret: ise alma, gelisim: bu ture yukseltme bedeli, xpGerek: ust kademeye bir askerin gereken deneyimi
    public bool Atli => b.binek != null; public bool Menzilli => sinif == Sinif.Okcu || sinif == Sinif.AtliOkcu;
}

/// <summary>Uc kulturun ve haydutlarin asker gelisim agaclari (kademe 1-4).</summary>
public static class Askerler
{
    public static readonly List<AskerT> Hepsi = new List<AskerT>(); static readonly Dictionary<string, AskerT> h = new Dictionary<string, AskerT>();
    public static AskerT Bul(string id) => h.TryGetValue(id ?? "", out var r) ? r : null;
    public static string Acemi(int kultur) => new[] { "a_acemi", "b_acemi", "c_acemi", "h_serseri" }[Mathf.Clamp(kultur, 0, 3)];
    static readonly string[][] Kafa = { new[] { "kafa_a", "kafa_b", "kafa_d" }, new[] { "kafa_c", "kafa_d" }, new[] { "kafa_a", "kafa_b", "kafa_d" }, new[] { "kafa_a", "kafa_b", "kafa_c", "kafa_d" } }, Sac = { new[] { "sac_kisa", "sac_uzun", "" }, new[] { "sac_topuz", "sac_uzun" }, new[] { "sac_uzun", "sac_orgu", "sac_topuz" }, new[] { "sac_uzun", "sac_kisa", "" } }, Sakal = { new[] { "", "sakal_kisa", "sakal_biyik", "sakal_gur" }, new[] { "sakal_pala", "", "sakal_biyik" }, new[] { "sakal_gur", "sakal_orgu", "sakal_kisa" }, new[] { "sakal_gur", "sakal_kisa", "sakal_pala", "" } };
    static string[] V(string s) => s.Split(','); static string[][] W(string s) { var l = s.Split('|'); var r = new string[l.Length][]; for (int i = 0; i < l.Length; i++) r[i] = l[i].Split(','); return r; }
    static void E(string id, string ad, int kr, int kd, Sinif sn, string yuk, float can, float bec, float hiz, float ces, string zirh, string mig, string gov, string bac, string el, string silah, string binek, string ac, string ek = null)
    {
        var z = zirh.Split(','); var zz = new float[4]; for (int i = 0; i < 4; i++) zz[i] = float.Parse(z[i], System.Globalization.CultureInfo.InvariantCulture); bool atli = binek != null; var b = new BirimT { kr = kr, sinif = sn, ad = ad, aciklama = ac, can = can, beceri = bec, hiz = hiz, cesaret = ces, kafa = Kafa[kr], sac = Sac[kr], sakal = Sakal[kr], mig = V(mig), gov = V(gov), bac = V(bac), el = el, ek = ek ?? (sn == Sinif.Okcu || sn == Sinif.AtliOkcu ? "ek_okluk" : null), silah = W(silah), binek = binek, zirh = zz };
        float guc = (can / 90f) * (.55f + bec) * (1 + (zz[0] + zz[1] * 2 + zz[2] + zz[3]) / 260f) * (atli ? 1.45f : 1) * (sn == Sinif.Okcu ? 1.05f : 1); b.fiyat = Mathf.RoundToInt(guc * 62);
        var t = new AskerT { id = id, ad = ad, kultur = kr, kademe = kd, sinif = sn, b = b, guc = guc, ucret = new[] { 0, 22, 55, 120, 240 }[kd] * (atli ? 17 : 10) / 10, gelisim = new[] { 0, 0, 30, 75, 160 }[kd] * (atli ? 17 : 10) / 10, maas = new[] { 0, 1f, 2f, 4f, 7f }[kd] * (atli ? 1.6f : 1), xpGerek = new[] { 0, 34f, 80f, 170f, 0 }[kd], yukselt = string.IsNullOrEmpty(yuk) ? new string[0] : V(yuk) }; Hepsi.Add(t); h[id] = t;
    }
    static Askerler()
    {
        // ---- Aldermark: agir zirh, kalkan, arbalet
        E("a_acemi", "Köy Acemisi", 0, 1, Sinif.HafifPiyade, "a_piyade,a_mizrak,a_okcu,a_atli", 78, .30f, 1.03f, 42, "3,6,4,4", "mig_takke,,mig_kukuleta", "gov_tunik,gov_kaba", "bac_kumas", "el_ciplak", "balta_a,kalkan_a|mizrak_a", null, "Çapasını bırakıp baltayı almış köylü.");
        E("a_piyade", "Milis Piyadesi", 0, 2, Sinif.HafifPiyade, "a_agir,a_ciftel", 92, .44f, 1.0f, 54, "20,18,12,8", "mig_ketil,mig_kukuleta", "gov_gambeson", "bac_cizme", "el_eldiven", "kilic_a,kalkan_a,firlatma_balta|balta_a,kalkan_a,firlatma_balta", null, "Kapitone zırhlı, kalkanlı er. Temas öncesi balta fırlatır.");
        E("a_agir", "Zincirli Piyade", 0, 3, Sinif.AgirPiyade, "a_muhafiz", 110, .58f, .94f, 68, "34,33,22,20", "mig_burunluk", "gov_zincir", "bac_zincir,bac_cizme", "el_eldiven", "kilic_a,kalkan_a2|cekic,kalkan_a2", null, "Hattın omurgası.");
        E("a_muhafiz", "Kule Muhafızı", 0, 4, Sinif.AgirPiyade, "", 128, .76f, .90f, 88, "44,42,28,28", "mig_buyuk,mig_burunluk", "gov_surkot", "bac_zincir,bac_levha", "el_celik", "kilic_a,kalkan_a2|cekic,kalkan_a2|kilic_a,kalkan_a3", null, "Kalkan duvarında neredeyse aşılmaz seçkin muhafız.");
        E("a_ciftel", "Büyük Kılıçlı", 0, 3, Sinif.AgirPiyade, "a_celikel", 112, .60f, .98f, 72, "30,32,22,16", "mig_ketil,mig_burunluk", "gov_zincir", "bac_cizme,bac_zincir", "el_eldiven", "cift_kilic,kilic_a", null, "Kalkansız ama kılıcı iki kişiye birden değer.");
        E("a_celikel", "Çelik Eller", 0, 4, Sinif.AgirPiyade, "", 124, .78f, .95f, 86, "48,50,40,34", "mig_bascinet", "gov_levha", "bac_levha", "el_celik", "cift_kilic,kilic_a|cift_balta,kilic_a", null, "Levha zırhlı saf kırıcı.");
        E("a_mizrak", "Sınır Mızraklısı", 0, 2, Sinif.Mizrakli, "a_karg", 94, .44f, .99f, 56, "22,17,12,9", "mig_ketil", "gov_gambeson", "bac_cizme", "el_eldiven", "mizrak_a,kilic_a", null, "Mızrağını atlıya karşı yere diker.");
        E("a_karg", "Kapı Mızraklısı", 0, 3, Sinif.Mizrakli, "a_kapibey", 108, .58f, .95f, 70, "32,31,20,17", "mig_burunluk,mig_ketil", "gov_zincir", "bac_cizme,bac_zincir", "el_eldiven", "mizrak_a,kilic_a", null, "Zincir zırhlı süvari kıran.");
        E("a_kapibey", "Demirkapı Bekçisi", 0, 4, Sinif.Mizrakli, "", 122, .76f, .93f, 86, "42,40,28,26", "mig_bascinet,mig_burunluk", "gov_surkot", "bac_zincir", "el_celik", "mizrak_a,cekic", null, "Kuzey geçidini nesillerdir tutanlar.");
        E("a_okcu", "Avcı Okçu", 0, 2, Sinif.Okcu, "a_arbalet", 80, .44f, 1.02f, 46, "6,8,6,6", "mig_kukuleta,", "gov_kaba,gov_tunik", "bac_kumas,bac_cizme", "el_eldiven", "yay_a,kilic_a", null, "Uzun yaylı ormancı.");
        E("a_arbalet", "Arbaletçi", 0, 3, Sinif.Okcu, "a_nisanci", 92, .58f, .98f, 58, "24,17,12,10", "mig_ketil", "gov_gambeson", "bac_cizme", "el_eldiven", "arbalet,kilic_a", null, "Yavaş kurar ama zırh deler.");
        E("a_nisanci", "Kule Nişancısı", 0, 4, Sinif.Okcu, "", 104, .78f, .96f, 74, "34,32,20,16", "mig_ketil,mig_burunluk", "gov_zincir", "bac_cizme", "el_eldiven", "arbalet,cekic", null, "Surların en keskin gözü.");
        E("a_atli", "Haberci Atlı", 0, 2, Sinif.Suvari, "a_suvari,a_atliavci", 92, .46f, 1.0f, 56, "22,18,12,9", "mig_ketil,mig_kukuleta", "gov_gambeson", "bac_cizme", "el_eldiven", "kilic_a,kalkan_a", "ova", "Hızlı, hafif, keşfe yatkın.");
        E("a_suvari", "Ağır Süvari", 0, 3, Sinif.Suvari, "a_sovalye", 110, .60f, .92f, 72, "36,34,22,22", "mig_burunluk", "gov_zincir", "bac_zincir", "el_eldiven", "kargi_a,kilic_a,kalkan_a", "ova", "Kargısıyla hattı yarar.");
        E("a_sovalye", "Demir Şövalye", 0, 4, Sinif.Suvari, "", 130, .80f, .86f, 92, "52,52,42,38", "mig_bascinet,mig_buyuk", "gov_levha,gov_surkot", "bac_levha", "el_celik", "kargi_a,kilic_a,kalkan_a|kargi_a,cekic,kalkan_a", "sovalye", "Aldermark'ın zırhlı yumruğu.");
        E("a_atliavci", "Atlı Avcı", 0, 3, Sinif.AtliOkcu, "", 96, .56f, .98f, 62, "20,18,12,10", "mig_kukuleta,mig_ketil", "gov_gambeson", "bac_cizme", "el_eldiven", "yay_b,kilic_a", "ova", "Düşmanın çevresinde döner.");
        // ---- Boran: yay, at, ceviklik
        E("b_acemi", "Oba Genci", 1, 1, Sinif.HafifPiyade, "b_akinci,b_mizrak,b_okcu,b_atli", 76, .32f, 1.08f, 44, "3,6,4,5", ",mig_kurk", "gov_kaftan_n,gov_kaba", "bac_salvar,bac_kumas", "el_ciplak", "balta_b,kalkan_b2|yay_b,balta_b", null, "Atından önce yürümeyi öğrenmemiş genç.");
        E("b_akinci", "Akıncı", 1, 2, Sinif.HafifPiyade, "b_lamel", 88, .46f, 1.08f, 56, "10,16,9,8", "mig_kurk", "gov_deri,gov_kaftan", "bac_salvar", "el_eldiven", "kilic_b,kalkan_b2,cirit|balta_b,kalkan_b2,cirit", null, "Koşarak yaklaşır, cirit yağdırır.");
        E("b_lamel", "Lamel Muhafız", 1, 3, Sinif.AgirPiyade, "b_pullu", 106, .58f, .99f, 68, "32,31,20,16", "mig_sivri", "gov_lamel", "bac_cizme,bac_pul", "el_eldiven", "kilic_b,kalkan_b|topuz_b,kalkan_b", null, "Bozkırın zırhlı yayası.");
        E("b_pullu", "Pullu Muhafız", 1, 4, Sinif.AgirPiyade, "", 122, .75f, .97f, 84, "42,42,27,25", "mig_sivri_lam", "gov_pul", "bac_pul", "el_eldiven", "kilic_b,kalkan_b|topuz_b,kalkan_b", null, "Hanın otağını bekleyenler.");
        E("b_mizrak", "Tuğlu Mızraklı", 1, 2, Sinif.Mizrakli, "b_kargili", 90, .45f, 1.04f, 56, "16,17,10,9", "mig_kurk,mig_sivri", "gov_deri", "bac_cizme", "el_eldiven", "mizrak_b,balta_b", null, "Çevik mızrak hattı.");
        E("b_kargili", "Tuğ Muhafızı", 1, 3, Sinif.Mizrakli, "b_tugbey", 104, .59f, 1.0f, 70, "30,29,18,16", "mig_sivri", "gov_lamel", "bac_cizme", "el_eldiven", "mizrak_b,kilic_b", null, "Dokuz tuğun bekçisi.");
        E("b_tugbey", "Tuğ Beyi", 1, 4, Sinif.Mizrakli, "", 118, .76f, .99f, 84, "40,41,26,24", "mig_sivri_lam", "gov_pul", "bac_pul", "el_eldiven", "mizrak_b,topuz_b", null, "Mızrak hattının ustası.");
        E("b_okcu", "Bozkır Okçusu", 1, 2, Sinif.Okcu, "b_kemankes", 80, .50f, 1.06f, 48, "8,9,6,7", "mig_kurk", "gov_kaftan", "bac_salvar", "el_ciplak", "yay_b,balta_b", null, "Çok hızlı atar.");
        E("b_kemankes", "Kemankeş", 1, 3, Sinif.Okcu, "b_usta_keman", 90, .66f, 1.04f, 60, "16,20,12,9", "mig_kurk,mig_sivri", "gov_deri", "bac_salvar,bac_cizme", "el_eldiven", "yay_b,kilic_b", null, "Gerdiği yay boş dönmez.");
        E("b_usta_keman", "Han Kemankeşi", 1, 4, Sinif.Okcu, "", 102, .84f, 1.02f, 74, "30,32,20,14", "mig_sivri", "gov_lamel", "bac_cizme", "el_eldiven", "yay_b,kilic_b", null, "Üç yüz adımdan yüzük vurur.");
        E("b_atli", "Atlı Çoban", 1, 2, Sinif.AtliOkcu, "b_firtina,b_kurt", 84, .48f, 1.05f, 54, "9,10,7,7", "mig_kurk", "gov_kaftan", "bac_salvar", "el_ciplak", "yay_b,kilic_b", "bozkir", "Sürüsünü kurttan yayla korurdu.");
        E("b_firtina", "Fırtına Atlısı", 1, 3, Sinif.AtliOkcu, "b_simsek", 94, .66f, 1.05f, 66, "18,20,12,9", "mig_kurk,mig_sivri", "gov_deri", "bac_salvar", "el_eldiven", "yay_b,kilic_b", "bozkir", "Dörtnalda ok yağdırır.");
        E("b_simsek", "Şimşek Atlısı", 1, 4, Sinif.AtliOkcu, "", 108, .84f, 1.0f, 80, "34,36,22,18", "mig_sivri_lam", "gov_lamel", "bac_pul", "el_eldiven", "yay_b,kilic_b", "pullu", "Boran'ın gururu: zırhlı atlı okçu.");
        E("b_kurt", "Kurt Süvarisi", 1, 3, Sinif.Suvari, "b_altin", 106, .62f, .98f, 72, "32,32,20,18", "mig_sivri", "gov_lamel", "bac_cizme", "el_eldiven", "kargi_b,kilic_b,kalkan_b2", "bozkir", "Kanattan vurmayı sever.");
        E("b_altin", "Altın Maskeli", 1, 4, Sinif.Suvari, "", 122, .80f, .92f, 90, "48,46,30,28", "mig_maske", "gov_pul", "bac_pul", "el_eldiven", "kargi_b,kilic_b,kalkan_b2|kargi_b,topuz_b,kalkan_b2", "pullu", "Yüzünü gören olmadı.");
        // ---- Skarnvik: balta, moral, kalkan kiran
        E("c_acemi", "Fiyort Genci", 2, 1, Sinif.HafifPiyade, "c_piyade,c_mizrak,c_avci,c_atli", 82, .31f, 1.02f, 52, "3,8,5,5", ",mig_c_kurt", "gov_c_yun,gov_kaba", "bac_kumas,bac_c_kurk", "el_ciplak", "balta_c,kalkan_c|mizrak_c", null, "Kürekten baltaya geçmiş genç.");
        E("c_piyade", "Kıyı Baltacısı", 2, 2, Sinif.HafifPiyade, "c_kardes,c_uzunbalta", 94, .45f, 1.02f, 66, "14,15,10,9", "mig_c_kurt,mig_c_konik", "gov_c_yun", "bac_c_kurk", "el_eldiven", "balta_c,kalkan_c,firlatma_balta|kilic_c,kalkan_c,firlatma_balta", null, "Balta fırlatıp dalar.");
        E("c_kardes", "Kalkan Kardeşi", 2, 3, Sinif.AgirPiyade, "c_kuzgun", 114, .59f, .96f, 80, "34,32,20,16", "mig_c_konik", "gov_c_halka", "bac_c_kurk,bac_c_demir", "el_eldiven", "balta_c,kalkan_c|kilic_c,kalkan_c", null, "Safı yarılırsa kardeşi de düşer; yarılmaz.");
        E("c_kuzgun", "Kuzgun Muhafızı", 2, 4, Sinif.AgirPiyade, "", 132, .76f, .92f, 98, "44,43,28,28", "mig_c_gozluk", "gov_c_kurklu", "bac_c_demir", "el_celik", "balta_c,kalkan_c2|kilic_c,kalkan_c2", null, "Kralın sofrasında yer almış seçkinler.");
        E("c_uzunbalta", "Uzun Baltalı", 2, 3, Sinif.AgirPiyade, "c_ayi", 112, .60f, 1.0f, 82, "30,28,18,14", "mig_c_konik,mig_c_kurt", "gov_c_halka", "bac_c_kurk", "el_eldiven", "uzun_balta_c,kilic_c", null, "Kalkanı da taşıyanı da böler.");
        E("c_ayi", "Ayı Postlu", 2, 4, Sinif.AgirPiyade, "", 136, .78f, 1.02f, 110, "34,46,32,22", "mig_c_kurt,mig_c_gozluk", "gov_c_ayi", "bac_c_demir,bac_c_kurk", "el_eldiven", "uzun_balta_c,balta_c", null, "Geri çekilme emrini hiç duymamıştır.");
        E("c_mizrak", "Fiyort Mızraklısı", 2, 2, Sinif.Mizrakli, "c_geyik", 96, .44f, .99f, 64, "18,16,11,10", "mig_c_konik,mig_c_kurt", "gov_c_yun,gov_gambeson", "bac_c_kurk", "el_eldiven", "mizrak_c,balta_c", null, "Karda bekleyen sabırlı mızrak.");
        E("c_geyik", "Geyik Mızraklısı", 2, 3, Sinif.Mizrakli, "c_buz", 110, .58f, .96f, 76, "33,31,19,17", "mig_c_konik", "gov_c_halka", "bac_c_demir", "el_eldiven", "mizrak_c,kilic_c", null, "Süvariyi karşılamakta usta.");
        E("c_buz", "Buz Mızraklısı", 2, 4, Sinif.Mizrakli, "", 124, .75f, .94f, 90, "43,41,27,27", "mig_c_gozluk", "gov_c_kurklu", "bac_c_demir", "el_celik", "mizrak_c,balta_c", null, "Isvard surlarının sessiz bekçisi.");
        E("c_avci", "Kuzey Avcısı", 2, 2, Sinif.Okcu, "c_kurtavci", 84, .47f, 1.03f, 56, "8,10,7,8", "mig_c_kurt,mig_kukuleta", "gov_c_yun", "bac_c_kurk", "el_eldiven", "yay_c,balta_c", null, "Geyik izinden savaşa.");
        E("c_kurtavci", "Kurt Avcısı", 2, 3, Sinif.Okcu, "c_akgoz", 96, .62f, 1.01f, 68, "16,18,11,12", "mig_c_kurt", "gov_c_yun,gov_gambeson", "bac_c_kurk", "el_eldiven", "yay_c,balta_c", null, "Yakın menzilde keskin.");
        E("c_akgoz", "Ak Gözlü Nişancı", 2, 4, Sinif.Okcu, "", 108, .80f, 1.0f, 80, "32,31,19,15", "mig_c_konik", "gov_c_halka", "bac_c_kurk", "el_eldiven", "yay_c,balta_c", null, "Tipide bile hedefini bulur.");
        E("c_atli", "Midilli Süvarisi", 2, 2, Sinif.Suvari, "c_suvari", 94, .44f, .99f, 62, "18,16,11,10", "mig_c_konik,mig_c_kurt", "gov_c_yun", "bac_c_kurk", "el_eldiven", "balta_c,kalkan_c", "kuzey", "Karda batmayan küçük atlar.");
        E("c_suvari", "Kar Süvarisi", 2, 3, Sinif.Suvari, "c_kuzgunatli", 112, .58f, .95f, 76, "34,32,20,18", "mig_c_konik", "gov_c_halka", "bac_c_demir", "el_eldiven", "kargi_c,balta_c,kalkan_c", "kuzey", "Ağır, inatçı kuzey atlısı.");
        E("c_kuzgunatli", "Kuzgun Süvarisi", 2, 4, Sinif.Suvari, "", 130, .77f, .90f, 94, "46,46,30,29", "mig_c_gozluk", "gov_c_ayi,gov_c_kurklu", "bac_c_demir", "el_celik", "kargi_c,balta_c,kalkan_c", "kuzey_zirh", "Kürklü atların üstünde kara pelerinler.");
        // ---- Haydutlar
        E("h_serseri", "Serseri", 3, 1, Sinif.HafifPiyade, "", 74, .28f, 1.04f, 34, "2,6,4,3", ",mig_h_ortu,mig_takke", "gov_kaba,gov_h_yama", "bac_kumas", "el_ciplak", "sopa_civili|kama,kalkan_b2|balta_b", null, "Aç, öfkeli, düzensiz.");
        E("h_haydut", "Haydut", 3, 2, Sinif.HafifPiyade, "", 86, .40f, 1.03f, 44, "8,14,9,6", "mig_h_ortu,mig_kurk", "gov_h_yama", "bac_kumas,bac_cizme", "el_eldiven", "kilic_b,kalkan_b2|sopa_civili,kalkan_b2|balta_b,kalkan_b2", null, "Yolun eski kurdu.");
        E("h_pusucu", "Pusucu", 3, 2, Sinif.Okcu, "", 76, .42f, 1.05f, 38, "5,8,5,4", "mig_h_ortu,mig_kukuleta", "gov_kaba,gov_h_yama", "bac_kumas", "el_eldiven", "yay_c,kama", null, "Çalı ardından ok atar.");
        E("h_kazikli", "Kazıklı Haydut", 3, 2, Sinif.Mizrakli, "", 84, .38f, 1.0f, 42, "6,12,7,5", "mig_h_ortu,", "gov_h_yama", "bac_kumas", "el_ciplak", "mizrak_b,kama", null, "Çalınmış mızraklarla yol keser.");
        E("h_atli", "Atlı Yol Kesici", 3, 3, Sinif.Suvari, "", 96, .50f, 1.0f, 50, "10,17,10,8", "mig_h_ortu,mig_kurk", "gov_h_yama,gov_deri", "bac_cizme", "el_eldiven", "kilic_b,kalkan_b2", "bozkir", "Çalıntı atla vurup kaçar.");
        E("h_yamak", "Kara Yamak", 3, 3, Sinif.AgirPiyade, "", 112, .55f, .98f, 60, "24,25,14,11", "mig_ketil,mig_sivri,mig_h_ortu", "gov_h_yama,gov_zincir", "bac_cizme", "el_eldiven", "kilic_b,kalkan_b|cift_balta|sopa_civili,kalkan_b", null, "Yağma zırhı giymiş eski asker.");
    }
}
