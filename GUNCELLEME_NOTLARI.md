# DEMİR SANCAK 2.0: "KRALLIK VE SEFER" GÜNCELLEME NOTLARI

## Büyük yenilik: Sefer modu
- **Yaşayan harita:** Üç krallık, haydutlar, 3 şehir, 7 kale, 12 köy, 5 haydut kampı, dağlar, ormanlar, nehirler ve köprüler. Bütün minyatürler bu oyun için Blender'da yapıldı. Gece gündüz döner; yağmur, sis ve kar yağar.
- **Kendi komutanın:** Ad, kültür, yüz, saç, geçmiş, sancak ve başlangıç donanımı seçilir. 12 askerle, topraksız başlarsın.
- **Asker yetiştirme:** 52 asker türü, her kültüre ayrı gelişim ağacı. Deneyim, terfi, maaş, erzak, yaralılar ve kalıcı ölüm.
- **Harita ile savaş birbirine bağlı:** Haritadaki karşılaşma gerçek üç boyutlu savaşa dönüşür. Kayıplar, yaralılar, deneyim ve ganimet haritaya geri döner. Savaş alanını, havayı ve saati bulunduğun yer belirler.
- **Ekonomi:** Pazar, eşya kalitesi, ganimet, mal ticareti, vergi, 7 tür görev, üç turlu turnuva.
- **Kuşatma ve fetih:** Hazırlık, hücum, savunma. Kalelerde 5 yapı yükseltilir: sur, kapı, okçu kulesi, kışla, ambar.
- **Krallık kurma:** Ad, sancak ve başkent seçilir; özel bir kuruluş sahnesi oynar.
- **Dinamik krallıklar:** Aldermark savunmacı, Boran saldırgan, Skarnvik tüccar davranır. Kendi aralarında savaşır, barışır, kale alıp verirler. Biri aşırı güçlenirse diğerleri dengeler.
- **Karakter gelişimi:** 6 yetenek: yakın dövüş, okçuluk, binicilik, liderlik, ticaret, dayanıklılık.
- **Kayıt:** Elle yuvalar, günlük otomatik kayıt, savaş öncesi kayıt, yedekli ve güvenli yazma.

## Savaş
- Duruş sistemi, kusursuz savunma ve karşı vuruş, zincir vuruşlar, tekme ve kalkan darbesi.
- Kırılan ve çatlayan kalkanlar. Silahların ayrı kimliği var: balta kalkanı, çekiç zırhı yener; mızrak atlıyı durdurur.
- Çalışan moral sistemi: yandan baskın, sancağın düşmesi ve kayıplar birlikleri bozar; bozulan birlik toparlanabilir.
- Düşman komutanının savaş planları var: tepe savunması, yandan sarma, oyalama, kalkan duvarı.
- Düşünce savaş bitmez, bir askerinin yerine geçebilirsin.
- 8 savaş haritası ve 3 kale (V1'de 2 harita ve 1 kale vardı).

## Görüntü, animasyon, ses
- Yeniden yapılan yüzler, saçlar, zırhlar, kumaşlar, atlar ve silahlar. Kuzeyliler ve haydutlar için yeni setler. Zırhta kir, çizik, kar ve ıslaklık.
- Yeni ağaçlar, çim, araziler, dağlar, hacimli görünen bulutlar, gece gökyüzü, kale ve köy modelleri.
- Yeni ve ağırlaştırılmış animasyonlar: darbe tepkileri, zafer, bekleme ve hazırlık hareketleri, ayakların zemine oturması.
- 683 yeni ses: silaha ve zırha göre vuruşlar, zemine göre adımlar, savaşın şiddetine göre yoğunlaşan müzik.

## Arayüz
- Baştan tasarlanan menü, savaş göstergeleri ve 60'tan fazla ekran. 1080p, 1440p ve 4K'da denendi.
- **Ordu komutları paneli:** Emir tuşları savaşta küçük bir panelde durur. Tuşu değiştirirsen panel de değişir, istersen kapatılır.
- Bütün klavye tuşları değiştirilebilir. Oyun içi rehber ve ilk günler için yol gösterici var.

## Yılbaşı özel
- Karla kaplanan dünya, süslü çamlar, fenerler, çelenkler, kızak, buz pateni göleti, kardan adamlar.
- Savaşta kar topu (**G**) ve ayrı bir **Kar Topu Savaşı** modu. Oklar kardan adamlara saplanır.
- Ayarlar > Oynanış'tan tek tuşla kapanır.

## Performans
100'e 100 savaş, 3840x2160, "Yüksek", RTX 4080 + Ryzen 9 5900X. İki sürüm de ordular çarpışırken ve başka hiçbir şey çalışmazken ölçüldü:

| | 1.0 | 2.0 |
|---|---|---|
| Ortalama kare | 14,2 ms (71 FPS) | 4,7 ms (211 FPS) |
| En yavaş %5 | 21,7 ms (46 FPS) | 6,7 ms (150 FPS) |
| En yavaş %1 | 24,9 ms (40 FPS) | 7,8 ms (129 FPS) |
| 150'ye 150 ortalama | ölçülmedi | 5,3 ms (190 FPS) |

**Nasıl:** Askerler dört ayrıntı düzeyiyle çiziliyor, gölgeyi hafif bir vekil model düşürüyor, renkler asker başına ayrı model yerine ortak dokudan geliyor, çim ve ağaçlar tek çağrıda çiziliyor, yapay zekâ kararları karelere yayılıyor ve savaş sırasında neredeyse hiç bellek ayrılmıyor.

## V1'de bulunup düzeltilenler
- Kalabalıkta FPS düşüşü.
- Uzak tepelerin soluk, ağaçların topak, zeminin bulanık görünmesi.
- Binlerce gereksiz bellek ayırma yüzünden oluşan küçük takılmalar.

## Birleştirme sırasında bulunup düzeltilenler
- Karlı haritada donmuş derenin iki orduyu ayırıp savaşı kilitlemesi. Artık her harita kurulurken kopuk yer denetiminden geçiyor, takılan asker de yolunu yeniden arıyor.
- Tepeden vuruşun, kaldırılmış kalkanı yok sayması.
- Bazı askerlerin savaşa ev çatısında ya da çadır tepesinde başlaması.
- Kendi kalesi kuşatılan oyuncuya ne yapabileceğinin söylenmemesi. Artık "Savunmayı bekle" ve "Kuşatanlara saldır" seçenekleri var.
- Sonucu belli savaşların son birkaç atlı yüzünden dakikalarca uzaması.
- Savaştan çekilince artçı kaybının iki kez düşülmesi.
- Kuzeyli orduların aynı maliyette fazla güçlü olması.

## Yaratıcı kararlar
- Harita gerçekçi bir uydu görüntüsü yerine **masa üstü minyatür** havasında: uzaktan okunaklı, yakından ayrıntılı.
- İlk kale bilerek haydutların elinde. Böylece oyuncu ilk fethinde bir krallığa savaş açmak zorunda kalmıyor.
- Yenilgi oyunu bitirmiyor, geriye götürüyor.
- Kan ve vahşet düşük tutuldu.
- Yılbaşı süsleri Orta Çağ'a uygun seçildi: çam dalı, kurdele, saman yıldız, kurutulmuş portakal, fener. Elektrikli ışık yok.
