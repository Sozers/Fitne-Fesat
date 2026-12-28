# Fitne&Fesat

Osmanlı temalı, gizli rollere dayanan bir sosyal çıkarım oyunu (mobil, Unity).

Oyuncular gizli rollerle bir kasabada yaşar: geceleri roller gizlice eylem yapar, gündüzleri herkes tartışır ve şüpheliyi oylar. Fesatçılar kasabayı içten çökertmeye, sadıklar onları bulup ortaya çıkarmaya çalışır.

## Durum

İlk oynanabilir prototip: kurallar çekirdeği, yerel ağ (LAN) bağlantısı ve dikey ekran arayüzü. Tasarım `TASARIM.md`, görseller `GORSELLER.md`, yol haritası `PLAN.md` içinde.

## Proje yapısı

- Unity projesi deponun kökündedir (Unity 6000.6.9f1, 2D URP). Git LFS gerekir.
- `Assets/FitneVeFesat/Scripts/Core`: kurallar çekirdeği; saf C#, Unity'ye ve ağa bağlı değil.
- `Assets/FitneVeFesat/Scripts/Net` yerel ağ bağlantısını yönetir. Oda kuran telefon TCP sunucusudur. iPhone Bonjour, Android NSD kullanır. Android ve Windows ayrıca UDP ile oda bulur.
- `Assets/FitneVeFesat/Scripts/Game`: Unity tarafı: oda yönetimi, süreler, ekranlar (arayüz koddan kurulur).
- `Assets/FitneVeFesat/Editor/ProjectSetup.cs` proje ayarlarını, 15 rol portresini ve [arayüz paketini](GORSELLER.md) bağlar. Windows, Android ve iOS için derleme komutlarını içerir.
- `Tests/FitneFesat.Core.Tests` oyun kurallarını, oyuncu kayıtlarını ve oda bağlantısıyla ilgili kontrolleri sınar.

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

Menü ekranlarını oda kurmadan kaydetmek için Windows deneme sürümünü `-menu-deneme -ekran-goruntusu <klasör>` seçenekleriyle başlatın. Pencere boyutunu `-screen-width 405 -screen-height 900` gibi değerlerle seçebilirsiniz. `-gorsel-genislik 1080` seçeneği görüntüyü pencerenin oranını koruyarak 1080 piksel genişliğinde kaydeder. Bu sınama ana menüyü, Oyna, Ayarlar, Nasıl oynanır ve Roller ekranlarını kaydedip kapanır.

İlk açılışta Windows Güvenlik Duvarı ağ izni sorabilir; yerel ağda oynamak için izin verin.

Pencereler elle de açılabilir: `FitneFesat.exe -ad Ali -oda-kur`, `FitneFesat.exe -ad Gevher -katil kesif` (ağda ilk bulunan odaya katılır) ya da `-katil 127.0.0.1` (adrese katılır). Ayrı bilgisayarlar aynı ağdaysa oda listede görünür ya da oda sahibinin adresi yazılır.

## Telefonlarda oynama (yerel ağ)

- Bütün telefonlarda aynı oyun sürümü kurulu olmalı. Oda ayarları ve dönüş bileti (oyun modu dahil) birlikte ağ protokolü 8'i kullanıyor. Önceki sürümler bu odalara katılamaz.
- Aynı Wi-Fi ağına veya bir telefonun paylaştığı ağa bağlanın. **Oyna** bölümünde adınızı yazın.
- Bir oyuncu **Oda kur**'a basar. Oyunu bu telefon yönetir.
- Diğer oyuncular **Yakındaki odalar** listesinden odanın adına dokunur.
- Oda görünmezse **IP adresiyle katıl** düğmesine basın. Oda sahibinin ekranında yazan adresi girin ve **Bağlan**'a dokunun. Bazı misafir ağlarında telefonlar birbirini göremeyebilir.
- Android'de oda bulmak için uygulama Wi-Fi çoklu yayın kilidi alır (`CHANGE_WIFI_MULTICAST_STATE` izni; kullanıcıya sorulmaz).

Oda sahibi adresin yanında bir bağlantı noktası görüyorsa onu da yazın. Örneğin `192.168.43.1:47779`. Kayıtlı ad, son adres ve dönüş bileti Ayarlar'dan silinebilir.

### Oyun sürerken bağlantı kesilirse

Aynı cihazda **Oyna** bölümünü açın. Lobide görünen adınızı koruyun ve aynı odayı seçin. İki oyuncu aynı adı yazmışsa sonraki oyuncunun adına otomatik bir sayı eklenir. Odanın verdiği bilet, kendi rolünüze ve güncel aşamaya dönmenizi sağlar. Başka birinin adını yazmak o kişinin rolünü açmaz.

Bilet son katıldığınız oda adresine ve adınıza bağlıdır. Telefonda önbelleğe kaydedilir. Önbellek silinirse uygulama yeniden açıldığında devam eden oyuna dönemeyebilirsiniz. Windows denemesinde yalnızca açık pencerenin belleğinde tutulur. Oda sahibi çıkarsa oda kapanır. Oyun trafiği şifrelenmediği için güvendiğiniz yerel ağı kullanın.

## Deneme ve mağaza hazırlığı

[Telefon kontrol listesi](DENEME.md) iki cihazla bağlantıyı ve 6–15 kişilik bir turu ayrı ele alır. [Mağaza hazırlığı](Magaza/README.md) Android APK, deneme AAB'si ve mağaza imzası adımlarını içerir. [Gizlilik](docs/gizlilik.html) ve [destek](docs/destek.html) sayfaları `docs/` klasöründen GitHub Pages ile yayımlanır.

## iOS

Mac olmadan bulutta derlenir ve TestFlight ile kurulur; adımlar ve iPhone'a özgü sınırlar `IOS.md` içinde.

## Birlikte çalışma

Depoda hem Claude hem ChatGPT çalışır. Ortak kurallar `AGENTS.md` içindedir.
