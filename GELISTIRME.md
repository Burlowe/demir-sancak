# Geliştirme notları

## Klasörler
- `UnityProje/Assets/Kod`: bütün oyun kodu
  - `Savas`: dövüş, yapay zekâ, kuşatma, moral
  - `Sefer/Cekirdek`: harita kuralları (Unity'den bağımsız C#), `Sefer/Harita`: 3B harita, `Sefer/Arayuz`: ekranlar, `Sefer/Kopru`: harita-savaş geçişi, `Sefer/Sinematik`: kuruluş sahnesi
  - `Harita`: çevre, çim, ağaç, hava · `Sistem`: ses, ayar, kayıt, yılbaşı · `Arayuz`: menü ve savaş göstergeleri · `Veri`: birim, silah ve zırh tabloları
- `UnityProje/Assets/Editor`: varlıkları ve sahneleri kuran betikler
- `Blender`: modellerin ve animasyonların düzenlenebilir `.blend` dosyaları, `Blender/dokular` doku kaynakları. Bir modeli değiştirince FBX olarak `UnityProje/Assets/Modeller` içine aktar.
- `Araclar`: doku, ses ve arayüz üretimi, testler
- `BuyukDosyalar`: GitHub'ın 100 MB sınırına takılan dokuların parçaları. İlk kurulum bunları kendisi birleştirir.

Üretilen dosyalar (`UnityProje/Assets/Uretilen` ve savaş sahneleri) depoda yoktur; ilk kurulum bunları oluşturur. Yeniden kurmak için: **Demir Sancak > Varlıkları ve sahneleri kur**.

## Nereden başlamalı?
- Birim, silah, zırh değerleri: `Kod/Veri/Tanimlar.cs`. Sefer askerleri: `Kod/Sefer/Cekirdek/Askerler.cs`.
- Haritadaki şehir, kale, köy: `Kod/Sefer/Cekirdek/DunyaUret.cs`. Değişince `DunyaKur.Tam` çalıştır.
- Ekonomi ve görevler: `Kod/Sefer/Cekirdek/SeferMotoru.*.cs`.

## Testler (Windows, Git Bash)
Önce `Derle.Win` ile sürümü derle. Betikler Unity'yi `C:/Program Files/Unity/Hub/Editor/6000.7.1f1` altında arar.
```
bash Araclar/savas_testler.sh             # savaş kuralları, sanal klavye ve fare, tam savaşlar
bash Araclar/savas_sefer.sh               # haritadan savaşa geçiş
bash Araclar/sefertest.sh birim           # sefer kuralları
bash Araclar/senaryo.sh 1 deneme -hiz 4   # yeni oyundan krallığa
bash Araclar/senaryo.sh 2 deneme -hiz 4   # kayıttan devam ve kale savunması
```
Test kayıtları ayrı bir klasöre yazılır, kendi kayıtlarına dokunmaz.
