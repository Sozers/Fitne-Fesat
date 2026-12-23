# Fitne&Fesat — yol haritası

Son güncelleme: 23 Aralık 2026.

## Şu anki durum

Oyun baştan sona oynanabiliyor: 6–15 kişi, telefonlar yerel ağda (LAN) bağlanıyor, oyunu oda kuran telefon yönetiyor. Windows'ta telefon gibi dikey pencerelerle denenebiliyor, Android için APK çıkıyor. Eksik olanlar çoğunlukla dış işler: gerçek telefon denemesi, görseller, ses dosyaları, reklam ve mağazalar.

Dallar: `FitneFesat` ana daldır. Şu işler birbirinin üstüne kurulu olarak `claude/yazi-simge-ses` dalında çekme isteği bekliyor: Müneccim'in kaldırılması, telefon arayüzü, görsel prompt'larının 3. sürümü, yazı tipleri, tezhip simgeleri ve ses sistemi.

Kim yapacak: **(Yapımcı)** yalnız yapımcının yapabileceği işler (hesap, karar, görsel üretimi, telefonla deneme); **(Yardımcı)** depoda çalışan yapay zekâ yardımcısının yapabileceği işler.

## Yapılanlar

### Temel ve kararlar
- [x] Depo, ortak çalışma kuralları (`AGENTS.md`); ana dal `FitneFesat`, Realmbreaker ayrı dalda
- [x] Yapımcının kararları
  - [x] Oynanış: yalnız gerçek oyuncular, aynı ortamda yüz yüze; telefonlar yerel ağ (LAN) üzerinden bağlı; bot yok
  - [x] Yönetim: oyun kendi kendini yönetir, anlatıcı ya da yönetici oyuncu gerekmez
  - [x] Oyuncu sayısı: 6–15
  - [x] Para kazanma: ücretsiz, reklamlı
  - [x] Platform: Android ve iOS (ikisi birden)
  - [x] Roller rastgele dağıtılır; Subaşı her oyunda vardır; aynı anda iki Fedai çıkabilir; Kadı'nın sorgusu otomatiktir; Müneccim oyundan çıkarıldı
- [x] Unity 6000.6.9f1 mobil projesi (2D, URP, dikey ekran)

### Kurallar ve tasarım
- [x] `TASARIM.md`: oyun döngüsü, taraflar, 15 rol (Kasaba 8, Kumpas 3, Tarafsız 4), kazanma koşulları, gece işlem sırası, rol etkileşimleri, dağılımlar, denge ayarları
- [x] Ağdan bağımsız, saf C# kurallar çekirdeği ve testleri (`Tests/FitneFesat.Core.Tests`, 32 test)
- [x] Oyun döngüsü: ilk gün tanışma, gece, sabah haberleri, tartışma, gündüz yargılaması (divan, savunma, hüküm, son sözler, idam), yeni süreler (`TASARIM.md` 5. bölüm)

### Ağ
- [x] Yerel ağ katmanı: oda kurma, odaları UDP ile bulma, adresle katılma, kopan oyuncunun aynı adla dönmesi
- [x] Telefonların birbirini bulması: Android çoklu yayın kilidi ve izni, alt ağ yayınıyla oda arama, Windows denemesinde keşifle katılma

### Arayüz
- [x] Mobil arayüz, ilk sürüm: menü, lobi, rol kartı, gece eylemi, sabah sonuçları, tartışma sayacı, oylama, oyun sonu
- [x] Arayüz atlası: tezhipli düğmeler, rol kartı panosu, taraf rozeti, süre çubuğu, gece simgeleri, gece arka planı; rol portreleri
- [x] Arayüz cilası, ilk adım: roller ansiklopedisi, ekran geçişleri, düğme animasyonu, kasaba halkı ızgarası, tematik ölüm efekti (`TASARIM.md` 12. bölüm)
- [x] Telefon arayüzü: sabit eylem çubuğu, alt sekmeler (Kasaba, Rolüm, Günlük, Roller), ortak oyuncu ızgarası, basılı tutunca açılan rol kartı, oyuncu notları, güvenli alan, geri tuşu, onay pencereleri (`TASARIM.md` 13. bölüm)
- [x] Yazı tipleri: El Messiri (başlıklar) ve Alegreya (metin), ikisi de OFL lisanslı
- [x] Tezhip simgeleri: ateş, mektup, halka, hançer, kapı (sekmelerde, sabah haberinde, onay pencerelerinde)
- [x] Ses sistemi: oda sahibinin telefonunda aşama sesleri (gong, çan, davul; şimdilik kodla üretiliyor), dokunma sesi yok, açma kapama düğmesi
- [x] `GORSELLER.md` (eldeki görseller) ve `GORSEL_PROMPTLARI.md` (üretilecek görsellerin prompt'ları, 3. sürüm)

### Derleme
- [x] Windows deneme sürümü: telefon gibi dikey pencereler (`Araclar/deneme.bat`)
- [x] Android derlemesi (APK, IL2CPP, ARM64)
- [x] iOS hazırlığı: Unity iOS modülü, iOS ayarları, Info.plist'e yerel ağ izni (`NSLocalNetworkUsageDescription`), Windows'ta Xcode projesi çıkarma; adımlar `IOS.md`

## Yapılacaklar

### Sıradaki adımlar
- [ ] `claude/yazi-simge-ses` çekme isteğinin açılıp `FitneFesat` dalına birleştirilmesi **(Yapımcı)**
- [ ] Windows'ta deneme ve geri bildirim: kurallar, süreler, ekranlar **(Yapımcı)**
- [ ] Gerçek telefonlarda LAN denemesi: en az iki Android telefon; aynı Wi-Fi ve hotspot **(Yapımcı)**
- [ ] Denemelerden çıkan hataların ve denge ayarlarının düzeltilmesi **(Yardımcı)**

### Görseller ve ses
- [ ] Telefon arayüzü parçaları: sekme simgeleri, küçük düğme, alt çubuk, onay penceresi, seçim çerçevesi, oy mührü, not şeridi, zindan parmaklığı, gece ve gündüz simgeleri (`GORSEL_PROMPTLARI.md` 6. bölüm) **(Yapımcı)**
- [ ] Dikey ana menü görseli ve öteki arka planlar: gece, sabah, gündüz, oyun sonları (`GORSEL_PROMPTLARI.md` 1. bölüm) **(Yapımcı)**
- [ ] Uygulama simgesi, Android uyarlanabilir simgesi ve açılış ekranı (`GORSEL_PROMPTLARI.md` 4. bölüm) **(Yapımcı)**
- [ ] Gelen görsellerin atlasa eklenmesi, 9 dilimli kesilmesi ve arayüze bağlanması **(Yardımcı)**
- [ ] Gerçek ses dosyaları (`Assets/Resources/Sesler/`); gelene kadar kodla üretilen sesler çalar **(Yapımcı, Yardımcı)**

### Reklam
- [ ] Reklam ağının seçimi: Unity LevelPlay ya da Google AdMob **(Yapımcı)**
- [ ] Reklamların nerede çıkacağının kararı (öneri: lobide ve oyun sonunda; gece, tartışma ve oylama sırasında değil) **(Yapımcı)**
- [ ] Reklam entegrasyonu **(Yardımcı)**
- [ ] Kişisel veri onayı: Avrupa için onay penceresi, iOS'ta izleme izni **(Yardımcı)**

### iOS
- [ ] Apple geliştirici hesabı (yıllık ücretli) **(Yapımcı)**
- [ ] Bulutta derleme: Unity Build Automation (Personal hesapta aylık 100 Mac dakikası) ve TestFlight; adımlar `IOS.md` **(Yapımcı, Yardımcı)**
- [ ] iPhone'da oda bulma: Bonjour (iOS) ve NSD (Android) eklentileri; ya da Apple'dan çoklu yayın yetkisi (`com.apple.developer.networking.multicast`) **(Yardımcı)**

### Mağazaya çıkış
- [ ] Google Play geliştirici hesabı (tek seferlik ücretli) **(Yapımcı)**
- [ ] Gizlilik politikası sayfası (reklam ağı nedeniyle gerekli) **(Yapımcı, Yardımcı)**
- [ ] İmzalı Android paketi (AAB) ve imza anahtarı; anahtar depoya konmaz **(Yapımcı, Yardımcı)**
- [ ] Mağaza sayfaları: açıklama, ekran görüntüleri, yaş derecelendirmesi **(Yapımcı, Yardımcı)**
- [ ] Kapalı deneme (Play kapalı test, TestFlight), sonra yayın **(Yapımcı)**
