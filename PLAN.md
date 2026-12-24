# Fitne&Fesat — yol haritası

24 Aralık 2026 tarihinde güncellendi.

## Şu anki durum

**Oyun telefon denemesine hazır. Mağaza yayını için doğrulamalar sürüyor.** 6–15 kişi aynı ortamda kendi telefonlarıyla oynar. Oda sahibinin telefonu oyunu yönetir. Sıradaki öncelik [gerçek telefonlarda oda bulma ve oynanış denemesi](DENEME.md). Kapalı test ve mağaza kaydı henüz doğrulanmadı.

Ana dal `FitneFesat`. [8](https://github.com/Sozers/Fitne-Fesat/pull/8), [9](https://github.com/Sozers/Fitne-Fesat/pull/9) ve [10](https://github.com/Sozers/Fitne-Fesat/pull/10) numaralı çekme istekleri birleşti. Her yardımcı kendi dalında çalışır ve ana dala çekme isteği açar.

**Yapımcı** hesapları, yayın kararlarını ve cihaz denemelerini üstlenir. **Yardımcı** uygulamayı, otomatik testleri ve belgeleri günceller.

## Yapılanlar

### Temel ve kararlar
- [x] Depo ve [ortak çalışma kuralları](AGENTS.md) hazır. Realmbreaker ayrı dalda tutuluyor.
- [x] Android ve iOS için Unity 6000.6.9f1 projesi hazır. Oyun 2D, URP ve dikey ekran kullanıyor.
- [x] Yalnız gerçek oyuncular yüz yüze oynuyor. Telefonlar yerel ağ üzerinden bağlanıyor. Bot veya anlatıcı gerekmiyor.
- [x] Roller rastgele dağıtılıyor. Subaşı her oyunda var. İki Fedai çıkabiliyor. Kadı'nın sorgusu otomatik. Rol sayısı 15'e indirildi.
- [x] Oyun ücretsiz ve reklamlı. Reklam ağı Google AdMob. Yapımcının 24 Aralık kararı: reklam şimdilik yalnız lobide, üstte küçük şerit. (Codex'in notunda daha önceki "yalnız oyun sonunda" kararı geçiyordu; oyun sonu reklamı ayrıca karar bekliyor.)

### Kurallar ve tasarım
- [x] [Oyun tasarımı](TASARIM.md) sekiz Kasaba, üç Kumpas ve dört Tarafsız rolünü, kazanma koşullarını, gece sırasını, etkileşimleri ve dağılımları içeriyor.
- [x] Saf C# kurallar çekirdeği, ilk gün tanışma, gece, sabah haberleri, tartışma ve gündüz yargılaması tamamlandı. Divan, savunma, hüküm, son sözler ve idam aşamalarının süreleri ayarlandı.

### Ağ
- [x] Yerel ağda oda kurma ve yakındaki odalara katılma eklendi. Bağlantı denenirken ekran kullanılabilir. Geri düğmesi bekleyen denemeyi iptal eder.
- [x] Oda içinde aynı adı seçenler ayırt ediliyor. Oyuncunun kendi rolüne dönmesi için aynı oda adresi, lobideki ad ve telefonda otomatik tutulan geçici bilet gerekiyor. Oyun sürerken ad tek başına yeterli değil. Tüm cihazlarda ağ protokolü 5 kullanılmalı.
- [x] Windows ve Android'de UDP ile alt ağda oda arama çalışıyor. Android'de çoklu yayın izni ve kilidi eklendi.
- [x] Android için NSD ve iOS için Bonjour ile oda ilanı ve arama eklendi. İki platform aynı `_fitnefesat._tcp` hizmetini kullanıyor. Cihaz sonuçları [deneme listesine](DENEME.md) işlenecek.
- [x] Oda adresi elle girilebiliyor. Varsayılan bağlantı noktası doluysa kullanılan bağlantı noktası da gösteriliyor ve kaydediliyor.

### Arayüz, görseller ve ses
- [x] Dikey ana menüde yazı alanı yok. Oyuncu adı ve adres **Oyna** bölümünde. **Ayarlar** bölümünden kayıtlı ad ve adres silinebiliyor.
- [x] Lobi, basılı tutunca açılan rol kartı, gece eylemi, sabah sonuçları, tartışma sayacı, oylama ve oyun sonu ekranları hazır.
- [x] Kasaba, Rolüm, Günlük ve Roller sekmeleri, sabit eylem çubuğu, ortak oyuncu ızgarası, özel notlar, güvenli alan, geri tuşu ve onay pencereleri eklendi.
- [x] Rol ansiklopedisi, ekran geçişleri, düğme animasyonu, ölüm efekti, El Messiri ve Alegreya yazı tipleri ile tezhip simgeleri eklendi.
- [x] 15 rol portresi ve 76 parçalık [görsel paket](GORSELLER.md) oyuna bağlandı. [Görsel üretim metinleri](GORSEL_PROMPTLARI.md) üçüncü sürümde.
- [x] Boğaz kıyısında ateş başındaki rollerin bulunduğu ana menü, gece, sabah, gündüz ve dört oyun sonu arka planı eklendi.
- [x] Uygulama simgesi, Android uyarlanabilir simgesinin iki katmanı ve dikey açılış ekranı eklendi.
- [x] Dört sekme simgesi, gece ve gündüz simgeleri, küçük düğme, alt çubuk, onay penceresi, seçim çerçevesi, oy mührü, not şeridi ve zindan parmaklığı tamamlandı. Bu 13 parça ve 35 simge [telefon atlasına](Assets/FitneVeFesat/UI/Arayuz/Telefon.spriteatlasv2) alındı. Esneyen parçaların dokuz dilim sınırları ayarlandı.
- [x] Başlangıç, gece, sabah, oylama, divan, idam ve oyun sonu için [yedi ses kaydı](Assets/Resources/Sesler/) eklendi. Aşama sesleri yalnız oda sahibinden çalıyor. Dokunma sesi yok. Ses ve titreşim kapatılabiliyor.
- [x] Açılış: Unity'nin açılış ekranı yerine önce Mysterious Cengaver Studios kartı (Realmbreaker'daki gibi beyaz kart, altında "SUNAR"), sonra oyunun amblemi.

### Derleme ve doğrulama
- [x] [75 otomatik test](Tests/FitneFesat.Core.Tests/) geçti. Bunların içinde 6–15 kişilik her grup büyüklüğü için 30'ar tam oyun, toplam 300 senaryo var. Rol görünürlüğü, oylama, oyun sonu ve kazananlar kontrol edildi. Bunlar insanlarla denge denemesinin yerini tutmaz.
- [x] Oylama sırasında Ağa kimliğini açıkladığında mevcut oyuyla çoğunluk oluşuyorsa divan hemen başlıyor. Oy geri çekildiyse yeniden sayılmıyor.
- [x] Windows deneme sürümünde 6 ve 15 istemcili oyunlar otomatik oda keşfiyle tamamlandı. İki oyunda da bütün istemciler kendi odalarındaki sonuçta anlaştı. Ayrı bir denemede aynı isimli iki katılımcıdan biri bağlantısını kapatıp doğru rol ve kalan süreyle döndü. Elle denemek için `Araclar/deneme.bat` kullanılabilir.
- [x] Android APK ve deneme imzalı AAB derlendi. Her ikisinde IL2CPP, ARM64, imza ve NSD kodu kontrol edildi. [Mağaza AAB komutu](Magaza/README.md) özel imza bilgilerini denetliyor.
- [x] Windows'tan iOS Xcode projesi çıkarıldı. Bonjour kaydı, yerel ağ izin metni ve `RoomServices.mm` kaynak dosyasının projeye alındığı doğrulandı. Derleme ve cihaz adımları [iOS belgesinde](IOS.md).

### Reklam ve mağaza hazırlığı
- [x] Oyun sonu reklamı için yalnız kesinleşmiş sonuç ekranında, tur başına en fazla bir kez çalışan denetim eklendi (`EndOfGameAds`); ona bağlı reklam şimdilik yok.
- [x] [Türkçe mağaza metni ve yayın kontrol listesi](Magaza/README.md), [yedi dikey ekran görüntüsü](Magaza/Ekranlar/) ve [gizlilik taslağı](Magaza/gizlilik.html) hazır.

## Yapılacaklar

### Öncelikli denemeler
- [ ] Windows'ta kuralları, süreleri ve ekranları elle değerlendirip geri bildirim vermek **(Yapımcı)**
- [ ] [Telefon denemesinde](DENEME.md) en az iki Android ile aynı Wi-Fi ve kişisel erişim noktasında oda bulmayı, adresle katılmayı ve yeniden bağlanmayı doğrulamak **(Yapımcı)**
- [ ] 6–15 gerçek oyuncuyla tam tur oynayıp rol gizliliğini, sesleri, süreleri ve dengeyi değerlendirmek **(Yapımcı)**
- [ ] Bildirilen hataları düzeltmek ve oyun sonuçlarına göre denge ayarlarını gözden geçirmek **(Yardımcı)**

### Reklam
- [x] Reklam ağı: Google AdMob; ilk yer lobide üstte küçük şerit **(Yapımcı)**
- [x] Lobi şeridi, Google onay penceresi, Ayarlar'da gizlilik seçenekleri; şimdilik deneme kimlikleri (`TASARIM.md` 13. bölüm)
- [ ] AdMob hesabı; uygulama ve reklam birimi kimliklerinin oyuna yazılması **(Yapımcı, Yardımcı)**
- [ ] AdMob panelinde Avrupa onay mesajının (GDPR) açılması **(Yapımcı)**
- [ ] Oyun sonunda tam ekran reklam da olsun mu, karar (denetimi hazır: `EndOfGameAds`) **(Yapımcı)**
- [ ] iOS'ta izleme izni (ATT) penceresi **(Yardımcı)**

### iOS
- [ ] Apple geliştirici hesabını ve imza bilgilerini hazırlamak **(Yapımcı)**
- [ ] [iOS adımlarını](IOS.md) izleyerek Mac veya Unity Build Automation üzerinde Xcode derlemesi almak ve TestFlight'a yüklemek **(Yapımcı, Yardımcı)**
- [ ] İki iPhone arasında ve Android ile iPhone arasında iki yönde oda bulma, katılma ve yerel ağ iznini denemek **(Yapımcı)**

### Mağazaya çıkış
- [ ] Google Play geliştirici hesabını hazırlamak **(Yapımcı)**
- [ ] Android yükleme anahtarını depo dışında güvenle saklamak ve mağaza için imzalı AAB üretmek **(Yapımcı, Yardımcı)**
- [ ] Yayıncı ve iletişim bilgilerini tamamlamak, son veri akışına göre gizlilik metnini güncelleyip yayımlamak ve mağaza beyanlarını doldurmak **(Yapımcı, Yardımcı)**
- [ ] Mağaza metnini ve gerçek cihaz görüntülerini son sürümle doğrulamak, iPhone görüntülerini almak ve yaş derecelendirme anketlerini tamamlamak **(Yapımcı, Yardımcı)**
- [ ] Play kapalı testi ve TestFlight denemesinden sonra mağazalarda yayımlamak **(Yapımcı)**
