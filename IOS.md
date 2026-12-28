# Fitne&Fesat — iOS derlemesi (Mac'siz)

Yapımcının Mac'i yok. iPhone uygulaması bulutta, Mac'li bir sunucuda derlenir ve iPhone'lara TestFlight ile kurulur.

## Seçilen yol: Unity Build Automation

- Unity'nin ücretsiz (Personal) hesabında her ay 100 Mac derleme dakikası vardır (2026 Mart'tan beri). Bir iOS derlemesi bu sürenin bir kısmını kullanır; aşan dakikalar ücretlidir.
- Codemagic, bulutta Unity derlemesi için Unity Plus ya da Pro lisansı ister; bu yüzden seçilmedi.
- Derleme ayarları depoda değil, Unity Cloud panelinde (cloud.unity.com) tutulur.

## Projede hazır olanlar

- iOS oyuncu ayarları (`ProjectSetup.ConfigurePlayer`): paket kimliği `com.fitnefesat.oyun`, yalnız iPhone, en düşük iOS 15.0, IL2CPP, Wi-Fi sürekli açık.
- Info.plist (`IosBuildSettings`): yerel ağ izni metni (`NSLocalNetworkUsageDescription`), izleme izni metni (`NSUserTrackingUsageDescription`), Türkçe bölge, "şifreleme yok" bildirimi (TestFlight her yüklemede ihracat uyumu sormasın diye). İzleme izni çerçevesi (`AppTrackingTransparency`) projeye zayıf bağlanır.
- Sürüm 1.0.0. Yapı numarasını bulutta `CloudBuildHooks.PreExport` derleme sayacından verir; TestFlight her yüklemede daha büyük bir sayı ister.
- Google reklam kütüphanesi (Google Mobile Ads 13.13 ve onay aracı UMP 3.1) Xcode projesine Swift Package Manager ile eklenir; CocoaPods gerekmez. Info.plist'e AdMob kimliği ve 50 SKAdNetwork kimliğini reklam eklentisi kendisi yazar.
- `Araclar/ios_testflight_yukle.sh`: bulut derlemesinden çıkan `.ipa` dosyasını App Store Connect'e (TestFlight) yükler.
- App Store metinleri, gizlilik beyanı, yaş derecesi ve inceleme notu: [Magaza/AppStore.md](Magaza/AppStore.md).
- **Fitne ve Fesat → iOS Xcode Projesi Çıkar** komutu (`ProjectSetup.BuildIos`): Windows'ta da Xcode projesi çıkarır, ayarları denetlemek için. Yapı numarası `-iosYapiNo <sayı>` ile verilebilir.

## Yapımcının adımları (Apple geliştirici hesabı açıldıktan sonra)

Sırayla. Gizli dosyalar (`.key`, `.p12`, `.mobileprovision`, `.p8`) **depoya konmaz**; `.gitignore` bunları dışarıda tutar. Depo kökündeki `Imza/` klasörü bu dosyalar için ayrılmıştır ve depoya girmez.

1. **Uygulama kimliği.** developer.apple.com → Certificates, Identifiers & Profiles → Identifiers → **+** → App IDs → App. Bundle ID: `com.fitnefesat.oyun` (Explicit).
2. **Dağıtım sertifikası.** Mac'te Anahtar Zinciri ile yapılan adım Windows'ta OpenSSL ile yapılır (Git for Windows içinde gelir):
   ```
   openssl genrsa -out Imza/dagitim.key 2048
   openssl req -new -key Imza/dagitim.key -out Imza/dagitim.csr -subj "/CN=Fitne Fesat/C=TR"
   ```
   developer.apple.com → Certificates → **+** → **Apple Distribution** → `Imza/dagitim.csr` yüklenir, inen `distribution.cer` `Imza/` klasörüne konur. Sonra:
   ```
   openssl x509 -inform DER -in Imza/distribution.cer -out Imza/dagitim.pem
   openssl pkcs12 -export -legacy -inkey Imza/dagitim.key -in Imza/dagitim.pem -out Imza/dagitim.p12
   ```
   Son komut bir şifre sorar; bu şifre Unity'ye `.p12` ile birlikte verilir. (`-legacy`: eski şifreleme biçimi; bazı araçlar OpenSSL 3'ün yeni biçimini okuyamaz.)
3. **Provisioning profile.** Profiles → **+** → **App Store Connect** → App ID `com.fitnefesat.oyun` → 2. adımdaki sertifika → indirilen `.mobileprovision` `Imza/` klasörüne konur.
4. **App Store Connect'te uygulama kaydı.** appstoreconnect.apple.com → Apps → **+** → New App: platform iOS, ad "Fitne&Fesat" (alınmışsa yakın bir ad), dil Türkçe, Bundle ID `com.fitnefesat.oyun`.
5. **App Store Connect API anahtarı** (yüklemeyi bulut yapsın diye). Yalnız hesap sahibi açabilir: appstoreconnect.apple.com → Users and Access → Integrations → App Store Connect API → Team Keys → **+**, rol **App Manager**. `AuthKey_<kimlik>.p8` dosyası **bir kez** indirilir, `Imza/` klasörüne konur. Sayfadaki **Key ID** ve **Issuer ID** not edilir. Anahtarın Base64 hali (PowerShell):
   ```
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("Imza\AuthKey_XXXX.p8"))
   ```
6. **Unity Cloud.** cloud.unity.com'da proje oluşturulur ve GitHub deposu (`Sozers/Fitne-Fesat`) bağlanır. Build Automation → yeni hedef:
   - Platform iOS, dal `FitneFesat`, Unity sürümü 6000.6.9f1, Xcode: sunulan en yeni sürüm (Apple yüklemelerde güncel iOS SDK'sını ister).
   - İmza: `Imza/dagitim.p12`, şifresi ve `Imza/*.mobileprovision` (App Store türünde profil; geliştirme ya da Ad Hoc profiliyle yükleme reddedilir).
   - Advanced Settings → **Pre-export method name:** `FitneFesat.EditorTools.CloudBuildHooks.PreExport`
   - Advanced Settings → **Post-build script:** `Araclar/ios_testflight_yukle.sh`
   - Environment variables: `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_BASE64` (5. adımdaki değerler). Bunlar yalnız Unity panelinde durur, depoya yazılmaz.
7. **TestFlight.** Derleme bitince betik `.ipa`'yı yükler; App Store Connect birkaç dakikada işler. TestFlight sekmesinde yapı görünür, "Internal Testing" grubuna eklenen kişiler iPhone'daki TestFlight uygulamasından kurar. İlk yüklemede ihracat uyumu sorulmaz (Info.plist'te bildirildi).
8. **Mağazaya gönderme.** App Store Connect'te sürüm sayfası [Magaza/AppStore.md](Magaza/AppStore.md)'deki bilgilerle doldurulur, TestFlight'taki yapı seçilir ve incelemeye gönderilir.

## Reklam ve izleme izni (AdMob paneli)

- AdMob'da iOS uygulaması açılır; uygulama kimliği `ProjectSetup.AdMobIosAppId`'ye, lobi şeridinin reklam birimi kimliği `Ads.cs` içindeki `AdIds`'e yazılır. Şu an Google'ın deneme kimlikleri var; mağazaya deneme kimlikleriyle gönderilmez.
- Privacy & messaging → **European regulations** (GDPR) mesajı ve iOS için **IDFA explainer** mesajı oluşturulup yayımlanır. Oyun açılışta Google'ın onay aracını çağırır; IDFA mesajı açıksa önce açıklama, ardından iPhone'un izleme izni penceresi çıkar. Panelde mesaj yoksa izin penceresi hiç çıkmaz ve reklam kimliği gönderilmez.
- İzin penceresi bir telefonda bir kez çıkar; yeniden görmek için uygulamayı silip yeniden kurmak gerekir.

## iPhone'a özgü sınırlar

- iPhone, uygulama yerel ağa ilk eriştiğinde izin sorar. İzin verilmezse odalar bulunamaz ve odaya bağlanılamaz; Ayarlar → Fitne&Fesat → Yerel Ağ'dan sonradan açılabilir.
- Oda sahibi `_fitnefesat._tcp.` servisini yayınlar. iOS [Bonjour](https://developer.apple.com/documentation/bundleresources/information-property-list/nsbonjourservices), Android [NSD](https://developer.android.com/develop/connectivity/wifi/use-nsd) kullanır. iPhone'da UDP yayını kullanılmaz. Android ve Windows eski UDP yolunu da destekler.
- `Assets/Plugins/iOS/RoomServices.mm` oda listesini ve ilanı ayrı yönetir. `IosBuildSettings.cs`, Info.plist içindeki `NSBonjourServices` dizisine servis adını ekler. Telefonlar IPv4 adresi ve oyunun açtığı TCP bağlantı noktası üzerinden bağlanır.
- Otomatik keşif başarısızsa **Oyna → IP adresiyle katıl** yoluyla oda sahibinin ekranındaki adresi, varsa sonundaki bağlantı noktasıyla birlikte girin. Örnek olarak `192.168.1.16:47779` girilebilir.
- İki yönde de iPhone ve Android arasında oda aramayı, izin reddini ve yeniden bağlanmayı [telefon deneme listesiyle](DENEME.md) sınayın. Windows'ta Xcode projesi çıkarmak iPhone denemesinin yerini tutmaz.
