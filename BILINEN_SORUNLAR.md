# DEMİR SANCAK 2.0: BİLİNEN SORUNLAR VE DENENMEYENLER

## Bilinen kusurlar
- **Çadırların arasında oyalanan askerler:** Yapay komutan orduyu kendi kampına çekerse birkaç asker çadırların arasında kısa süre takılabilir. Savaşı kilitlemez.
- **Kalabalığa karşı yapay komutan:** Taktik kuran komutan eşit sayıda üstün gelir, ama 1,4 kat kalabalık orduya karşı çoğunlukla kaybeder.
- **Otomatik savaş ile gerçek savaş tam aynı değil:** Bozulan düşman üç boyutlu savaşta daha çok kaçar, otomatikte daha çok ölür. Kazanma oranları yakındır, düşman kaybı farklıdır.
- **Kargayuva:** Haritadaki minyatürü yıkık bir kale, savaş sahnesi ise sağlam surlu Aldermark kalesi.
- **Atlı savurma:** At üstünden sola savrulan kılıç, kol boyu yakındaki hedefi çok nadir ıskalayabilir (testte yaklaşık 30 denemede 1).
- **Tek takılma:** Bazı savaşlarda bir kereye mahsus çok kısa (60-70 ms) bir takılma oluyor. Nedeni bulunamadı.
- **Ayrıntı geçişi:** Ağaçlar yaklaşırken ayrıntı düzeyi değişince çok kısa bir noktalı geçiş görülebilir.
- **Kaftan ve kürk yakasında** çok yakından bakınca küçük bir zırh parçası kumaşın içinden görünebilir (yalnız at üstünde).
- **"Düşük" grafik** RTX 4080'de "Yüksek"ten hızlı ölçülmedi. Zayıf ekran kartlarında yararı denenmedi.

## Nasıl denendi, neler denenmedi
- Oyun yalnız **tek bir bilgisayarda** denendi: Ryzen 9 5900X, 32 GB RAM, RTX 4080, 4K ekran. Zayıf bir bilgisayarda, AMD ya da Intel ekran kartında denenmedi.
- Denemeler **otomatik testlerle** yapıldı: sanal fare ve klavye gerçek oyunu oynadı. Bir insanın eli değmedi; vuruş hissi, zorluk ve tempo oyuncuların yorumunu bekliyor.
- 16 adımlık senaryoda zaman kazanmak için oyuncuya **asker, altın ve erzak yardımı** yapıldı. Yardımsız ilerleme hızı üç boyutlu oyunda değil, kuralları oynayan bir benzetimle ölçüldü: ilk savaş hep ilk 5 dakikada, krallık ortalama 33. dakikada.
- **Sesler** kulakla dinlenmedi. Patlama, kırpılma ve düzey sorunu olmadığı ölçümle doğrulandı; hoşa gidip gitmediğini ölçüm söyleyemez.
- Tuş değiştirme penceresinde **gerçek bir tuşa basarak** atama ve envanterde **sürükle bırak** elle denenmedi. Tıklayarak kuşanma denendi.
- Oyun kumandası desteği yok.
- Zamansal kenar yumuşatma (TAA/STP) hareketli askerlerde iz bırakabilir; yalnız durağan görüntülerde bakıldı. Varsayılan ayar bunu kullanmaz.

## Bilerek eklenmeyenler
Evlilik ve hanedan, çok oyunculu mod, deniz savaşı, ayrıntılı diplomasi.
