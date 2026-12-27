using TMPro;
using UnityEngine;

/// <summary>Rehber: sefer ve savas kurallarinin kisa anlatimi, konu listesi ve parsomen sayfa.</summary>
public class RehberEkran : SeferEkran
{
    int konu;
    public override string Ad => "Rehber";
    protected override Vector2 Boy => new Vector2(1440, 880);

    static string T(Tus t) => UI.B("[" + TusAyar.Yazi(t) + "]", UI.MurekkepKirmizi);

    static (string ad, string simge, string metin)[] Konular() => new[]
    {
        ("İlk günler", "ik_harita", $"Haritada bir yere tıkla, ordun oraya yürür. {T(Tus.HaritaDur)} zamanı durdurur, {T(Tus.Hiz1)} {T(Tus.Hiz2)} {T(Tus.Hiz3)} hızı ayarlar. Tekerlek yakınlaştırır, sağ tuşla sürüklemek çevirir, orta tuşla sürüklemek ya da {T(Tus.Ileri)} {T(Tus.Sol)} {T(Tus.Geri)} {T(Tus.Sag)} haritayı kaydırır. {T(Tus.HaritaSolaDon)} {T(Tus.HaritaSagaDon)} döndürür, {T(Tus.HaritaOdak)} ordunu ortalar.\n\nÖnce bir köye uğra: gönüllü topla, erzak al, bir iş üstlen. Küçük haydut çeteleri ilk ganimetin ve ilk deneyimin olacak.\n\nYirmi otuz askerin olunca kamplara, sonra haydutların elindeki Kargayuva Kalesi'ne göz dik. Bir kalen olduğunda kendi krallığını ilan edebilirsin."),
        ("Altın ve erzak", "altin", "Askerler her gün maaş alır ve yemek yer. Üst çubukta altının yanındaki sayı günlük dengendir: kırmızıysa kasan eriyor.\n\nErzak köylerde ucuzdur. Bitince moral hızla düşer, askerler kaçmaya başlar.\n\nGelir yolları: ganimet satmak, görevler, turnuvalar, ticaret ve kendi yerlerinden toplanan vergi."),
        ("Asker yetiştirmek", "ik_asker", $"Her kültürün kendi gelişim ağacı vardır. Askerler savaştıkça deneyim kazanır; {T(Tus.Ordu)} ekranında terfi ettirirsin.\n\nMızraklılar süvariyi durdurur. Okçular zırhsızı biçer, kalkan duvarına karşı zayıftır. Süvari kanattan vurur, mızrağa çarparsa erir. Ağır piyade hattı tutar.\n\nYaralılar savaşamaz. Bir yerleşimde dinlenmek onları çok daha çabuk ayağa kaldırır."),
        ("Savaşa girmek", "ik_guc", "Karşılaşmada güç çubuğu iki tarafı karşılaştırır. Savaşa kendin katılırsan sonucu sen belirlersin; otomatik savaşta komutanların yönetir.\n\nSana saldıran bir ordudan kaçmak hız ister. Geri çekilmek artçılarına mal olur.\n\nYakındaki dost lordlar savaşına katılır. Sen de süren bir savaşa girip taraf olabilirsin."),
        ("Dövüş", "yet_0", $"Sol tuşa basmadan hemen önce fareyi oynattığın yön, vuruşun yönüdür. Basılı tut: hazırla; bırak: vur. Sağ tuş savunur; rakibin vuruşunu geldiği yönde karşıla.\n\nTam zamanında savunursan karşı saldırın hızlanır. {T(Tus.Tekme)} tekme, bekleyen kalkanı açar.\n\nHer darbe duruşu yorar: duruşu biten sendeler. Balta kalkanı, çekiç zırhı kırar."),
        ("Orduya emir", "ik_nara", $"{T(Tus.Birlik1)} {T(Tus.Birlik2)} {T(Tus.Birlik3)} {T(Tus.Birlik4)} {T(Tus.Birlik5)} birlik seçer, {T(Tus.BirlikHepsi)} hepsini; {T(Tus.Yavas)} basılıyken seçime ekler. {T(Tus.Takip)} takip, {T(Tus.Hucum)} hücum, {T(Tus.Koru)} yerini koru, {T(Tus.Cekil)} çekil. {T(Tus.Ilerle)} basılıyken yeri göster, bırakınca ilerlerler.\n\n{T(Tus.Komuta)} basılıyken zaman yavaşlar; birlikleri fareyle seçip yerleştirirsin.\n\n{T(Tus.DuzenSaf)} saf, {T(Tus.DuzenKalkan)} kalkan duvarı, {T(Tus.DuzenKama)} kama, {T(Tus.DuzenGenis)} geniş aralık. {T(Tus.Nara)} nara çevrendekileri coşturur."),
        ("Kuşatma", "ik_kusatma", "Kaleye yaklaş ve kuşat. Koçbaşı ile merdivenler birkaç saatte hazır olur; beklersen mancınıklar da kurulur ve içerideki erzak azalır. Ama yardım ordusu gelebilir.\n\nHücumda kapıyı kır ya da surları aş, sonra avluyu ele geçir.\n\nAldığın kaleyi boş bırakma: garnizon koy, surları ve kapıyı güçlendir."),
        ("Krallık", "s_komutan", $"Bir kalen ya da şehrin olunca {T(Tus.Krallik)} ekranından krallığını ilan edersin: adı, sancağı ve başkenti sen seçersin.\n\nKomşular yeni kralı sınar; ilk saldırı uzun sürmez. Barış altınla alınabilir, savaş yorgunluğu fiyatı düşürür.\n\nKöyler bağlı oldukları kaleyle el değiştirir."),
        ("Ticaret", "ik_pazar", "Her malın üretildiği yer ucuzdur. Uzağa götürdükçe değeri artar; kıtlık çeken pazar daha çok verir.\n\nTicaret sekmesinde yeşil ucuz, kırmızı pahalı demektir.\n\nYük atları taşıma sınırını artırır, ağır yük seni yavaşlatır."),
        ("Yılbaşı", "ik_kar", $"Yılbaşı teması açıkken dünya karla örtülür, şehirler süslenir.\n\nSavaşta {T(Tus.KarTopu)} ile kar topu atarsın: hasarı yok denecek kadar azdır ama rakibin hazırlığını bozar.\n\nHızlı Savaş menüsündeki Kar Topu Savaşı'nda silah yok, yalnızca kar var. Temayı Ayarlar'dan kapatabilirsin.")
    };

    protected override void Kur()
    {
        var l = Konular();
        const float lw = 380;
        var sol = UI.P(ic, 0, 0, lw, H);
        float h = Mathf.Min(66, (H - 28) / l.Length);
        for (int i = 0; i < l.Length; i++)
        {
            int q = i;
            var k = UI.P(sol.transform, 14, 14 + i * h, lw - 28, h - 6, i == konu ? "kart_secili" : "kart");
            UI.Tikla(k, () => { konu = q; Yenile(); }, i == konu ? null : "kart_uzer", "sayfa");
            UI.Simge(k.transform, l[i].simge, 16, (h - 6 - 32) / 2, 32, l[i].simge == "altin" ? Color.white : UI.Altin);
            UI.Y(k.transform, l[i].ad, 21, 62, 0, lw - 110, h - 8, TextAlignmentOptions.Left, i == konu ? new Color(1, .96f, .86f) : UI.Krem, true);
        }
        float x = lw + 20, w = W - x;
        var y = UI.Yaprak(ic, x, 0, w, H);
        UI.Y(y, l[konu].ad, 36, 64, 44, w - 128, 50, TextAlignmentOptions.Center, UI.MurekkepKirmizi, true);
        UI.Ayrac(y, 90, 98, w - 180).color = new Color(.55f, .36f, .20f);
        var m = UI.Y(y, l[konu].metin, 23, 70, 136, w - 140, H - 200, TextAlignmentOptions.TopLeft, UI.Murekkep);
        m.lineSpacing = 12;
    }
}
