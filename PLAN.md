# Fitne&Fesat — yol haritası

29 Aralık 2026 tarihinde güncellendi.

## Şu anki durum

- [x] Gündüz ve gece oyuncu etiketlerinin kontrastı artırıldı. Nasıl oynanır ekranına ve lobiye rol rehberi ile oyun modlarının açıklamaları eklendi.

**Oyun telefon denemesine hazır. Mağaza yayını için doğrulamalar sürüyor.** 6–15 kişi aynı ortamda kendi telefonlarıyla oynar. Oda sahibinin telefonu oyunu yönetir. Sıradaki öncelik [gerçek telefonlarda oda bulma ve oynanış denemesi](DENEME.md). Kapalı test ve mağaza kaydı henüz doğrulanmadı.

Ana dal `FitneFesat`. Her yardımcı kendi dalında çalışır ve ana dala çekme isteği açar. [Odaya dönüş ve oylama düzeltmeleri](https://github.com/Sozers/Fitne-Fesat/pull/11) ile [lobi ayarları](https://github.com/Sozers/Fitne-Fesat/pull/12) birlikte ağ protokolünü kullanıyor; Basit mod ile protokol 8'e çıktı.

**Yapımcı** hesapları, yayın kararlarını ve cihaz denemelerini üstlenir. **Yardımcı** uygulamayı, otomatik testleri ve belgeleri günceller.

## Yapılanlar

### Temel ve kararlar
- [x] Depo ve [ortak çalışma kuralları](AGENTS.md) hazır. Realmbreaker ayrı dalda tutuluyor.
- [x] Android ve iOS için Unity 6000.6.9f1 projesi hazır. Oyun 2D, URP ve dikey ekran kullanıyor.
- [x] Yalnız gerçek oyuncular yüz yüze oynuyor. Telefonlar yerel ağ üzerinden bağlanıyor. Bot veya anlatıcı gerekmiyor.
- [x] Roller rastgele dağıtılıyor. Subaşı her oyunda var. İki Fedai çıkabiliyor. Kadı'nın sorgusu otomatik. Rol sayısı 15'e indirildi.
- [x] Oyun ücretsiz ve reklamlı. Reklam ağı Google AdMob. Yapımcının 24 Aralık kararı: reklam yalnız lobide, üstte küçük şerit. Reklamdan yapımcının isteğiyle Claude sorumlu; oyun sonu tam ekran reklamı şimdilik yok.
- [x] Süreler türdeki benzer oyunlara göre ayarlandı ("Klasik": tartışma 45, oylama 30, gece 35 sn). Oda sahibi lobide süreleri (Hızlı, Klasik, Rahat ya da tek tek), oyunda çıkabilecek rolleri ve bazı kuralları değiştirebiliyor (`TASARIM.md` 14. bölüm).
- [x] Oyun modu: Normal ve Basit. Basit modda yalnız Ahali ve katiller (Fedai) var; katil sayısı otomatik ya da 1–4.

### Kurallar ve tasarım
- [x] [Oyun tasarımı](TASARIM.md) sekiz Kasaba, üç Kumpas ve dört Tarafsız rolünü, kazanma koşullarını, gece sırasını, etkileşimleri ve dağılımları içeriyor.
- [x] Saf C# kurallar çekirdeği, ilk gün tanışma, gece, sabah haberleri, tartışma ve gündüz yargılaması tamamlandı. Divan, savunma, hüküm, son sözler ve idam aşamalarının süreleri ayarlandı.

### Ağ
- [x] Yerel ağda oda kurma ve yakındaki odalara katılma eklendi. Bağlantı denenirken ekran kullanılabilir. Geri düğmesi bekleyen denemeyi iptal eder.
- [x] Oda içinde aynı adı seçenler ayırt ediliyor. Oyuncunun kendi rolüne dönmesi için aynı oda adresi, lobideki ad ve telefonda otomatik tutulan geçici bilet gerekiyor. Oyun sürerken ad tek başına yeterli değil. Oda ayarlarını ve dönüş biletini birlikte kullanabilmek için tüm cihazlarda ağ protokolü 8 gerekli.
- [x] Windows ve Android'de UDP ile alt ağda oda arama çalışıyor. Android'de çoklu yayın izni ve kilidi eklendi.
- [x] Android için NSD ve iOS için Bonjour ile oda ilanı ve arama eklendi. İki platform aynı `_fitnefesat._tcp` hizmetini kullanıyor. Cihaz sonuçları [deneme listesine](DENEME.md) işlenecek.
- [x] Oda adresi elle girilebiliyor. Varsayılan bağlantı noktası doluysa kullanılan bağlantı noktası da gösteriliyor ve kaydediliyor.

### Arayüz, görseller ve ses
- [x] Dikey ana menüde yazı alanı yok. Oyuncu adı ve adres **Oyna** bölümünde. **Ayarlar** bölümünden kayıtlı ad ve adres silinebiliyor.
- [x] Lobi, basılı tutunca açılan rol kartı, gece eylemi, sabah sonuçları, tartışma sayacı, oylama ve oyun sonu ekranları hazır.
- [x] Kasaba, Rolüm, Günlük ve Roller sekmeleri, sabit eylem çubuğu, ortak oyuncu ızgarası, özel notlar, güvenli alan, geri tuşu ve onay pencereleri eklendi.
- [x] Rol ansiklopedisi, ekran geçişleri, düğme animasyonu, ölüm efekti, El Messiri ve Alegreya yazı tipleri ile tezhip simgeleri eklendi.
- [x] 15 rol portresi ve 76 parçalık [görsel paket](GORSELLER.md) oyuna bağlandı. [Görsel üretim metinleri](GORSEL_PROMPTLARI.md) üçüncü sürümde.
- [x] Ana menüde gündüz köy meydanı, tartışan roller ve martılar kullanılıyor. Başlık, düğmeler ve tezhip çerçevesi telefonun güvenli alanında yer alıyor. Gece, sabah, gündüz ve dört oyun sonu arka planı ayrı tutuluyor.
- [x] Uygulama simgesi, Android uyarlanabilir simgesinin iki katmanı ve dikey açılış ekranı eklendi.
- [x] Dört sekme simgesi, gece ve gündüz simgeleri, küçük düğme, alt çubuk, onay penceresi, seçim çerçevesi, oy mührü, not şeridi ve zindan parmaklığı tamamlandı. Bu 13 parça ve 35 simge [telefon atlasına](Assets/FitneVeFesat/UI/Arayuz/Telefon.spriteatlasv2) alındı. Esneyen parçaların dokuz dilim sınırları ayarlandı.
- [x] Başlangıç, gece, sabah, oylama, divan, idam ve oyun sonu için [yedi ses kaydı](Assets/Resources/Sesler/) eklendi. Aşama sesleri yalnız oda sahibinden çalıyor. Dokunma sesi yok. Ses ve titreşim kapatılabiliyor.
- [x] Müzik eklendi: menüde "Muzip" (Nihavend, gerçek kanun ve bendir notalarıyla bestelendi, kesintisiz döngü), gündüz kanun, gece bendirle Düyek usulü ([kayıtlar](Assets/Resources/Muzik/), telifsiz, Wikimedia Commons). Oyunda ve lobide yalnız oda sahibinden çalıyor, aşama sesinde kısılıyor. Ayarlar'da aç/kapa, üç ses seviyesi ve Künye ekranı var (Claude, 29 Aralık).
- [x] En az oyuncu sayısı 3 oldu, 6–15 önerilen sayı. 3–5 kişide lobi uyarır ve oda sahibinden başlatma onayı ister. Oyundaki metinler gözden geçirildi; şapkalı a kullanılmaz (Claude, 30 Aralık).
- [x] Divan, Hüküm, Son sözler ve İdam ekranlarında portre büyüdü; oyuncunun adı portrenin altındaki kartuşta, yönergeler alttaki meydanın üstünde ve şeritte (Claude, 28 Aralık).
- [x] Açılışta Mysterious Cengaver Studios kartından doğrudan ana menüye geçilir.

### Derleme ve doğrulama
- [x] [98 otomatik testin](Tests/FitneFesat.Core.Tests/) tamamı geçti. Testler oda ayarlarını, Basit modu (her grup büyüklüğü için 20 tam oyun), dönüş biletini, önceki protokollerin reddini, oyun kurallarını, adres girişini ve oyun sonu reklam koşullarını kapsıyor. Her oyuncu sayısı için 30'ar oyun olmak üzere 6–15 kişilik toplam 300 senaryoda rol görünürlüğü, oylama ve sonuçlar denetleniyor.
- [x] Oylama sırasında Ağa kimliğini açıkladığında mevcut oyuyla çoğunluk oluşuyorsa divan hemen başlıyor. Oy geri çekildiyse yeniden sayılmıyor. Oda ayarlarındaki 2 ve 3 oy gücü için sınanıyor.
- [x] Windows deneme sürümünde 6 ve 15 istemcili oyunlar otomatik oda keşfiyle tamamlandı. Her oyunda tüm istemciler aynı sonucu aldı. Aynı isimli iki katılımcıdan biri bağlantısını kapatıp doğru rol ve kalan süreyle döndü. Elle denemek için `Araclar/deneme.bat` kullanılabilir.
- [x] Android APK ve deneme imzalı AAB derlendi. Her ikisinde IL2CPP, ARM64, imza ve NSD kodu kontrol edildi. [Mağaza AAB komutu](Magaza/README.md) özel imza bilgilerini denetliyor.
- [x] Windows'tan iOS Xcode projesi çıkarıldı. Bonjour kaydı, yerel ağ izin metni ve `RoomServices.mm` kaynak dosyasının projeye alındığı doğrulandı. Derleme ve cihaz adımları [iOS belgesinde](IOS.md).

### Reklam ve mağaza hazırlığı
- [x] Oyun sonu reklamı için yalnız kesinleşmiş sonuç ekranında, tur başına en fazla bir kez çalışan denetim eklendi (`EndOfGameAds`); ona bağlı reklam şimdilik yok.
- [x] [Türkçe mağaza metni ve yayın kontrol listesi](Magaza/README.md), [yedi dikey ekran görüntüsü](Magaza/Ekranlar/) ve [gizlilik sayfası](docs/gizlilik.html) hazır.

## Yapılacaklar

### Öncelikli denemeler
- [ ] Windows'ta kuralları, süreleri ve ekranları elle değerlendirip geri bildirim vermek **(Yapımcı)**
- [ ] [Telefon denemesinde](DENEME.md) en az iki Android ile aynı Wi-Fi ve kişisel erişim noktasında oda bulmayı, adresle katılmayı ve yeniden bağlanmayı doğrulamak **(Yapımcı)**
- [ ] 6–15 gerçek oyuncuyla tam tur oynayıp rol gizliliğini, sesleri, süreleri ve dengeyi değerlendirmek **(Yapımcı)**
- [ ] Bildirilen hataları düzeltmek ve oyun sonuçlarına göre denge ayarlarını gözden geçirmek **(Yardımcı)**

### Reklam
- [x] Reklam ağı: Google AdMob; ilk yer lobide üstte küçük şerit **(Yapımcı)**
- [x] Lobi şeridi, Google onay penceresi, Ayarlar'da gizlilik seçenekleri; şimdilik deneme kimlikleri (`TASARIM.md` 13. bölüm)
- [x] İlk mağaza sürümü (1.0.0) reklamsız: `Ads.Enabled` false, ATT sorulmaz, gizlilik sayfası ve App Store beyanı buna göre (yapımcının kararı, Claude, 31 Aralık)
- [ ] AdMob hesabı; uygulama ve reklam birimi kimliklerinin oyuna yazılması **(Yapımcı, Yardımcı)**; ardından `Ads.Enabled` true yapılır
- [ ] AdMob panelinde Avrupa onay mesajının (GDPR) açılması **(Yapımcı)**
- [x] Oyun sonu tam ekran reklamı: şimdilik yok (Claude'un kararı; telefon denemeleri ve gelirden sonra yeniden bakılacak, denetimi hazır: `EndOfGameAds`)
- [x] iOS'ta izleme izni (ATT): Info.plist metni ve çerçeve hazır; pencereyi Google'ın onay aracı gösterir. AdMob panelinde IDFA açıklama mesajının açılması **(Yapımcı)** ([IOS.md](IOS.md))

### iOS
- [ ] Apple geliştirici hesabı: bireysel üyelik başvurusu yapıldı, Apple'ın onayı bekleniyor. Dağıtım sertifikası isteği (CSR) ve özel anahtar yerelde `Imza/` klasöründe hazır (depoya girmez). Onaydan sonra App ID, sertifika, profil ve App Store Connect kaydı **(Yapımcı, Yardımcı)**
- [x] iPhone yayın hazırlığı: sürüm 1.0.0, bulutta yapı numarası, TestFlight'a otomatik yükleme betiği, [App Store bilgileri](Magaza/AppStore.md), 1320 × 2868 iPhone görüntüleri (Claude, 28 Aralık)
- [ ] [iOS adımlarını](IOS.md) izleyerek Mac veya Unity Build Automation üzerinde Xcode derlemesi almak ve TestFlight'a yüklemek **(Yapımcı, Yardımcı)**
- [ ] İki iPhone arasında ve Android ile iPhone arasında iki yönde oda bulma, katılma ve yerel ağ iznini denemek **(Yapımcı)**

### Mağazaya çıkış
- [x] Google Play hazırlığı: [Play Console bilgileri](Magaza/GooglePlay.md) (veri güvenliği, içerik derecelendirmesi, hedef kitle, inceleme notu), 512 simge ve 1024 × 500 tanıtım görseli, 8 güncel Android görüntüsü, parolayı gizli soran mağaza AAB betiği (Claude, 28 Aralık)
- [ ] Google Play geliştirici hesabını hazırlamak; yeni kişisel hesapta 12 test kullanıcısıyla 14 günlük kapalı test **(Yapımcı)**
- [ ] Android yükleme anahtarını depo dışında güvenle saklamak ve mağaza için imzalı AAB üretmek **(Yapımcı, Yardımcı)**
- [x] İletişim adresi (MysteriousCengaver@outlook.com), [destek](docs/destek.html) ve [gizlilik](docs/gizlilik.html) sayfaları GitHub Pages'te yayında: https://sozers.github.io/Fitne-Fesat/ (Claude, 28 Aralık)
- [ ] Mağaza gizlilik beyanlarını son veri akışına göre doldurmak ([App Store için hazır eşleme](Magaza/AppStore.md)) **(Yapımcı)**
- [ ] AdMob `app-ads.txt` için alan adı kökünde bir site (kendi alan adı ya da `sozers.github.io` kullanıcı sitesi); yayın için zorunlu değil **(Yapımcı, Yardımcı)**
- [x] iPhone (1320 × 2868) ve Android (1080 × 1920, 8 görüntü) mağaza görüntüleri son arayüzle alındı (Claude, 28 Aralık)
- [ ] Mağaza metnini ve görüntüleri gerçek cihazda son sürümle doğrulamak, yaş derecelendirme anketlerini tamamlamak **(Yapımcı)**
- [ ] Play kapalı testi ve TestFlight denemesinden sonra mağazalarda yayımlamak **(Yapımcı)**
