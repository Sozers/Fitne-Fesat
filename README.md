# Fitne&Fesat

Osmanlı temalı, gizli rollere dayanan bir sosyal çıkarım oyunu (mobil, Unity).

Oyuncular gizli rollerle bir kasabada yaşar: geceleri roller gizlice eylem yapar, gündüzleri herkes tartışır ve şüpheliyi oylar. Fesatçılar kasabayı içten çökertmeye, sadıklar onları bulup ortaya çıkarmaya çalışır.

## Durum

İlk oynanabilir prototip: kurallar çekirdeği, yerel ağ (LAN) bağlantısı ve dikey ekran arayüzü. Tasarım `TASARIM.md`, görseller `GORSELLER.md`, yol haritası `PLAN.md` içinde.

## Proje yapısı

- Unity projesi deponun kökündedir (Unity 6000.6.9f1, 2D URP). Git LFS gerekir.
- `Assets/FitneVeFesat/Scripts/Core`: kurallar çekirdeği; saf C#, Unity'ye ve ağa bağlı değil.
- `Assets/FitneVeFesat/Scripts/Net`: yerel ağ: oda kuran telefon sunucudur (TCP), odalar UDP yayınıyla bulunur.
- `Assets/FitneVeFesat/Scripts/Game`: Unity tarafı: oda yönetimi, süreler, ekranlar (arayüz koddan kurulur).
- `Assets/FitneVeFesat/Editor/ProjectSetup.cs`: projeyi hazırlar ve Windows deneme sürümünü derler.
- `Tests/FitneFesat.Core.Tests`: kurallar çekirdeğinin testleri.

## Kurallar testleri

```
dotnet test Tests/FitneFesat.Core.Tests
```

## Bilgisayarda telefon gibi deneme (Windows)

1. Unity'de projeyi açın, **Fitne ve Fesat → Projeyi Hazırla**, sonra **Fitne ve Fesat → Windows Denemesi Derle**. Ya da komut satırından:
   ```
   Unity.exe -batchmode -projectPath . -executeMethod FitneFesat.EditorTools.ProjectSetup.SetupAndBuildWindows -quit -logFile Logs/kurulum.log
   ```
2. `Araclar/deneme.bat` dosyasını çalıştırın. Ekranda 6 dikey pencere açılır; her biri bir telefondur. İlki odayı kurar, ötekiler telefondaki gibi odayı yerel ağda bulup kendiliğinden katılır. Oyuncu sayısı için: `Araclar\deneme.bat 8`.
3. Ali'nin penceresinde (oda sahibi) **Oyunu başlat**'a basın.

İlk açılışta Windows Güvenlik Duvarı ağ izni sorabilir; yerel ağda oynamak için izin verin.

Pencereler elle de açılabilir: `FitneFesat.exe -ad Ali -oda-kur`, `FitneFesat.exe -ad Ayse -katil kesif` (ağda ilk bulunan odaya katılır) ya da `-katil 127.0.0.1` (adrese katılır). Ayrı bilgisayarlar aynı ağdaysa oda listede görünür ya da oda sahibinin adresi yazılır.

## Telefonlarda oynama (yerel ağ)

- Bütün telefonlar aynı Wi-Fi ağına bağlanır. Bir telefonun paylaşılan bağlantısı (hotspot) da olur.
- Bir oyuncu **Oda kur**'a basar. Oyunu bu telefon yönetir, öteki telefonlar ona bağlanır.
- Ötekilerin menüsünde oda birkaç saniye içinde **Yakındaki odalar** listesinde görünür; dokununca katılınır.
- Oda listede görünmezse oda sahibinin ekranında yazan adres (ör. `192.168.1.20`) **Adrese bağlan** kutusuna yazılır. Misafir ağları ve bazı işyeri ağları telefonların birbirini görmesini engeller; o zaman hotspot kullanılır.
- Android'de oda bulmak için uygulama Wi-Fi çoklu yayın kilidi alır (`CHANGE_WIFI_MULTICAST_STATE` izni; kullanıcıya sorulmaz).

## iOS

Mac olmadan bulutta derlenir ve TestFlight ile kurulur; adımlar ve iPhone'a özgü sınırlar `IOS.md` içinde.

## Birlikte çalışma

Depoda hem Claude hem ChatGPT çalışır. Ortak kurallar `AGENTS.md` içindedir.
