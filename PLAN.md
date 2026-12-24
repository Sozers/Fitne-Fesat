# Fitne&Fesat — yol haritası

24 Aralık 2026 tarihinde güncellendi.

## Şu anki durum

Oda sahibinin telefonu oyunu yönetir. 6–15 kişi aynı ortamda kendi telefonlarıyla oynar. Windows denemelerinde hem 6 hem 15 istemciyle birer oyun tamamlandı. Sıradaki öncelik [gerçek telefonlarda oda bulma ve oynanış denemesi](DENEME.md).

Ana dal `FitneFesat`. [8 numaralı çekme isteği](https://github.com/Sozers/Fitne-Fesat/pull/8) birleşti. Aşağıdaki tamamlanmış işler `codex/gorsel-paketi` dalındaki eklemeleri de kapsıyor. Bu dalın ana dala alınması inceleme bekliyor.

**Yapımcı** hesapları, yayın kararlarını ve cihaz denemelerini üstlenir. **Yardımcı** uygulamayı, otomatik testleri ve belgeleri günceller.

## Yapılanlar

### Temel ve kararlar
- [x] Depo ve [ortak çalışma kuralları](AGENTS.md) hazır. Realmbreaker ayrı dalda tutuluyor.
- [x] Android ve iOS için Unity 6000.6.9f1 projesi hazır. Oyun 2D, URP ve dikey ekran kullanıyor.
- [x] Yalnız gerçek oyuncular yüz yüze oynuyor. Telefonlar yerel ağ üzerinden bağlanıyor. Bot veya anlatıcı gerekmiyor.
- [x] Roller rastgele dağıtılıyor. Subaşı her oyunda var. İki Fedai çıkabiliyor. Kadı'nın sorgusu otomatik. Rol sayısı 15'e indirildi.
- [x] Oyun ücretsiz olacak. Yapımcı reklamların **yalnızca oyun sonunda** gösterilmesine karar verdi. Reklam ağı seçimi açık.

### Kurallar ve tasarım
- [x] [Oyun tasarımı](TASARIM.md) sekiz Kasaba, üç Kumpas ve dört Tarafsız rolünü, kazanma koşullarını, gece sırasını, etkileşimleri ve dağılımları içeriyor.
- [x] Saf C# kurallar çekirdeği, ilk gün tanışma, gece, sabah haberleri, tartışma ve gündüz yargılaması tamamlandı. Divan, savunma, hüküm, son sözler ve idam aşamalarının süreleri ayarlandı.

### Ağ
- [x] Yerel ağda oda kurma, yakındaki odalara katılma ve bağlantısı kesilen oyuncunun aynı adla dönmesi eklendi.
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

### Derleme ve doğrulama
- [x] [Otomatik testlerde](Tests/FitneFesat.Core.Tests/) oyun kuralları, adres girişi ve oyun sonu reklam koşulları için 53 test geçti.
- [x] Windows deneme sürümü derlendi. Dikey pencerelerde otomatik oda keşfiyle 6 ve 15 istemcili oyunlar tamamlandı. Her oyunda tüm istemciler aynı sonucu aldı. Elle denemek için `Araclar/deneme.bat` kullanılabilir.
- [x] Android APK ve deneme imzalı AAB derlendi. Her ikisinde IL2CPP, ARM64, imza ve NSD kodu kontrol edildi. [Mağaza AAB komutu](Magaza/README.md) özel imza bilgilerini denetliyor.
- [x] Windows'tan iOS Xcode projesi çıkarıldı. Bonjour kaydı, yerel ağ izin metni ve `RoomServices.mm` kaynak dosyasının projeye alındığı doğrulandı. Derleme ve cihaz adımları [iOS belgesinde](IOS.md).

### Reklam ve mağaza hazırlığı
- [x] Reklam gösterimi için yalnız kesinleşmiş sonuç ekranında, tur başına en fazla bir kez çalışan kontrol eklendi. Bu sürümde reklam sağlayıcısı bulunmuyor ve reklam gösterilmiyor.
- [x] [Türkçe mağaza metni ve yayın kontrol listesi](Magaza/README.md), [yedi dikey ekran görüntüsü](Magaza/Ekranlar/) ve reklamsız deneme sürümü için [gizlilik taslağı](Magaza/gizlilik.html) hazır.

## Yapılacaklar

### Öncelikli denemeler
- [ ] Bu dalın çekme isteğini inceleyip `FitneFesat` dalına birleştirmek **(Yapımcı)**
- [ ] Windows'ta kuralları, süreleri ve ekranları elle değerlendirip geri bildirim vermek **(Yapımcı)**
- [ ] [Telefon denemesinde](DENEME.md) en az iki Android ile aynı Wi-Fi ve kişisel erişim noktasında oda bulmayı, adresle katılmayı ve yeniden bağlanmayı doğrulamak **(Yapımcı)**
- [ ] 6–15 gerçek oyuncuyla tam tur oynayıp rol gizliliğini, sesleri, süreleri ve dengeyi değerlendirmek **(Yapımcı)**
- [ ] Bildirilen hataları düzeltmek ve oyun sonuçlarına göre denge ayarlarını gözden geçirmek **(Yardımcı)**

### Reklam
- [ ] Reklam ağını seçmek. Unity LevelPlay ve Google AdMob seçenekleri açık **(Yapımcı)**
- [ ] Seçilen ağın SDK'sını bağlamak ve yalnızca oyun sonunda test reklamıyla doğrulamak **(Yardımcı)**
- [ ] Sağlayıcının veri kullanımına ve dağıtım bölgelerine göre onay akışını, gerekiyorsa iOS izleme iznini uygulamak **(Yapımcı, Yardımcı)**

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
