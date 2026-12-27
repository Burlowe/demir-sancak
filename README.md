# Demir Sancak

**Üçüncü şahıs Orta Çağ savaş, ordu ve krallık oyunu.** 12 askerle yola çık, ordu kur, kale al, kendi krallığını ilan et ve onu savun.

Yapımcı: **Pronalt** · [youtube.com/@Pronalt](https://www.youtube.com/@Pronalt)

![Ana menü](gorseller/menu.jpg)

| | |
|---|---|
| ![Savaş](gorseller/savas.jpg) | ![Sefer haritası](gorseller/harita.jpg) |
| ![Kale](gorseller/kale.jpg) | ![Krallık kuruluşu](gorseller/krallik.jpg) |

## Oyunu oyna
Sağdaki **[Releases](../../releases)** bölümünden `DemirSancak-2.0-Windows.zip` dosyasını indir, boş bir klasöre çıkar ve `DemirSancak.exe`'yi aç. Kurulum gerekmez.

Windows ilk açılışta "Windows bilgisayarınızı korudu" diyebilir, çünkü oyunun ücretli bir imza sertifikası yok. **Ek bilgi > Yine de çalıştır** ile açılır.

**Gereken:** Windows 10/11 64 bit, DirectX 12 ya da 11 destekli ekran kartı, 8 GB bellek, 2 GB boş alan. Oyun yalnız RTX 4080'li bir bilgisayarda denendi. Zayıf bir bilgisayarda *Ayarlar > Görüntü* altından grafik kalitesini ve görüntü ölçeğini düşür.

Kontroller ve oynanış: [OYNANIS_REHBERI.md](OYNANIS_REHBERI.md)

## Kaynak kodu
Unity **6000.7.1f1** (URP) ve Blender 5.3.1 ile yapıldı. Modeller, animasyonlar, dokular, sesler, müzik ve arayüz bu proje için üretildi; hazır oyun varlığı kullanılmadı.

1. Depoyu indir (yaklaşık 1,5 GB) ve Unity Hub'da **Add > UnityProje** ile ekle.
2. İlk açılışta Unity, "İlk kurulum" penceresini gösterir. **Kur** dersen büyük dokular birleştirilir, bütün malzemeler ve sahneler üretilir. Bilgisayara göre 10-30 dakika sürer ve yalnız bir kez yapılır.
3. `Assets/Sahneler/Menu.unity` sahnesini aç ve Play'e bas.

Windows sürümü: menüden **Demir Sancak > Windows sürümünü derle**. Klasörler ve testler: [GELISTIRME.md](GELISTIRME.md)

## Lisans: özgürce geliştir, ama satma
- **Kod:** [PolyForm Noncommercial 1.0.0](LICENSE.md)
- **Modeller, dokular, sesler, müzik, görseller:** [CC BY-NC-SA 4.0](LICENSE-VARLIKLAR.md)
- **Üçüncü taraf parçalar:** [UCUNCU_TARAF.md](UCUNCU_TARAF.md)

| Yapabilirsin | Yapamazsın |
|---|---|
| İndir, oyna, kodu incele, öğren | Oyunu ya da değiştirilmiş hâlini satma |
| Değiştir, yeni şeyler ekle, ücretsiz paylaş | Ücretli bir üründe ya da hizmette kullanma |
| Videosunu, yayınını çek, reklam geliri al ([izin](VIDEO_IZNI.md)) | Pronalt adını silme ya da kendi yapmış gibi gösterme |

Paylaşırken **Pronalt** adını ve kanal bağlantısını görünür biçimde yaz, neyi değiştirdiğini belirt:

> Demir Sancak, yapımcı: Pronalt (https://www.youtube.com/@Pronalt)

Bu depo "kaynağı açık, ticari kullanımı yasak" bir projedir; OSI tanımıyla "open source" değildir.

---

### In English
**Demir Sancak ("Iron Banner")** is a third-person medieval battle and kingdom game by **[Pronalt](https://www.youtube.com/@Pronalt)**, made with Unity 6 and Blender. The game is in Turkish. Download the Windows build from **Releases**, or open `UnityProje` with Unity 6000.7.1f1 and accept the first-time setup.
Code is under PolyForm Noncommercial 1.0.0 and assets are under CC BY-NC-SA 4.0: you may study, modify and share it for free with credit to Pronalt, but you may not sell it. Videos and streams, including monetised ones, are allowed with visible credit.
