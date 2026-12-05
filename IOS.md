# Fitne&Fesat — iOS derlemesi (Mac'siz)

Yapımcının Mac'i yok. iPhone uygulaması bulutta, Mac'li bir sunucuda derlenir ve iPhone'lara TestFlight ile kurulur.

## Seçilen yol: Unity Build Automation

- Unity'nin ücretsiz (Personal) hesabında her ay 100 Mac derleme dakikası vardır (2026 Mart'tan beri). Bir iOS derlemesi bu sürenin bir kısmını kullanır; aşan dakikalar ücretlidir.
- Codemagic, bulutta Unity derlemesi için Unity Plus ya da Pro lisansı ister; bu yüzden seçilmedi.
- Derleme ayarları depoda değil, Unity Cloud panelinde (cloud.unity.com) tutulur.

## Projede hazır olanlar

- iOS oyuncu ayarları (`ProjectSetup.ConfigurePlayer`): paket kimliği `com.fitnefesat.oyun`, yalnız iPhone, en düşük iOS 15.0, IL2CPP, Wi-Fi sürekli açık.
- Info.plist (`IosBuildSettings`): yerel ağ izni metni (`NSLocalNetworkUsageDescription`), Türkçe bölge, "şifreleme yok" bildirimi (TestFlight her yüklemede ihracat uyumu sormasın diye).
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
5. **Unity Cloud.** cloud.unity.com'da proje oluşturulur ve GitHub deposu (`Sozers/Fitne-Fesat`) bağlanır. Build Automation → yeni hedef:
   - Platform iOS, dal `FitneFesat`, Unity sürümü 6000.6.9f1.
   - İmza: `Imza/dagitim.p12`, şifresi ve `Imza/*.mobileprovision`.
6. **TestFlight.** Derlenen uygulamanın TestFlight'a nasıl yükleneceği (Unity'nin kendi yüklemesi ya da ayrı bir araç) hesap açılınca netleştirilecek.

## iPhone'a özgü sınırlar

- iPhone, uygulama yerel ağa ilk eriştiğinde izin sorar. İzin verilmezse odalar bulunamaz ve odaya bağlanılamaz; Ayarlar → Fitne&Fesat → Yerel Ağ'dan sonradan açılabilir.
- iOS, UDP yayınını (odaları bulma yolu) Apple'dan ayrıca alınan çoklu yayın yetkisi olmadan engeller. Bu yüzden şimdilik iPhone'da oda listesi boş kalabilir; oda sahibinin adresini yazarak katılmak çalışmalıdır. Kalıcı çözüm: Bonjour (iOS) ve NSD (Android) ile oda bulma (`PLAN.md`).
