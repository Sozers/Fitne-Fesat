# Fitne&Fesat mağaza hazırlığı

## Mağaza metni

**Uygulama adı**

Fitne&Fesat

**Kısa açıklama**

Arkadaşlarınla aynı odada gizli roller, gece planları ve divanda yüzleşme.

**Açıklama**

Sabah kasabada bir haber yayılıyor. Dün gece kimi gördün? Kimin sözüne güveneceksin? Adını temize çıkarmak isteyenlerin savunmasını dinle, ipuçlarını birleştir ve divanda oyunu ver.

Fitne&Fesat, aynı ortamda bir araya gelen 6–15 kişi için Osmanlı temalı bir gizli rol oyunudur. Her oyuncu kendi telefonundan katılır. Biriniz oda kurar, diğerleri aynı Wi-Fi ağı veya kişisel erişim noktası üzerinden odaya girer. Oda sahibinin telefonu oyunu yönetir. Hepiniz oynayabilirsiniz.

- Kartına basılı tutarak gizli rolünü öğren. Parmağını kaldırınca kart kapanır.
- İlk gün kasabayla tanış. Gece olunca rolüne göre birini koru, araştır veya kendi planını uygula.
- Sabah haberlerini oku. Şüphelendiğin kişilerle ilgili özel notlar al, arkadaşlarınla yüz yüze tartış.
- Birini divana çağır, savunmasını dinle ve gizli oyunu ver.
- Kasaba, Kumpas ve Tarafsızlar arasındaki 15 farklı rolün yeteneklerini oyun içindeki ansiklopediden öğren.

Her oyuncunun telefonunda aynı oyun sürümü bulunmalı. Oyun Türkçedir.

## Görseller

[Ana menü](Ekranlar/01-Ana-menu.png) · [Rol kartı](Ekranlar/02-Rol-karti.png) · [Gece](Ekranlar/03-Gece.png) · [Sabah haberleri](Ekranlar/04-Sabah.png) · [Oylama](Ekranlar/05-Oylama.png) · [Hüküm](Ekranlar/06-Hukum.png) · [Roller](Ekranlar/07-Roller.png) · [Lobi](Ekranlar/08-Lobi.png)

Sekiz Android görüntüsü (Google Play'in telefon için üst sınırı) Windows deneme sürümünün aynı arayüzünden 1080 × 1920 piksel boyutunda alındı (1 Ocak 2027). iPhone seti aynı sırayla [Ekranlar-iPhone](Ekranlar-iPhone/) klasöründe, 1320 × 2868. Oyuncu adları deneme verisidir. Yayımlamadan önce ilgili telefonlarda son sürümle karşılaştırın.

Google Play simgesi (512 × 512) ve tanıtım görseli (1024 × 500): [GooglePlay/](GooglePlay/). Play Console'a girilecek bilgiler, veri güvenliği ve içerik derecelendirmesi cevapları: [GooglePlay.md](GooglePlay.md).

App Store'a özgü alanlar (altyazı, anahtar kelimeler, gizlilik beyanı, yaş derecesi, inceleme notu): [AppStore.md](AppStore.md).

## Yayın kontrolü

- [x] Destek ve gizlilik sayfaları herkese açık adreste: [destek](../docs/destek.html), [gizlilik](../docs/gizlilik.html) (`docs/` klasörü, GitHub Pages). İletişim: MysteriousCengaver@outlook.com.
- [ ] Mağaza gizlilik beyanları son paketteki veri akışına göre dolduruldu. Yerel bağlantıların, tercihler ile oda bilgilerinin ve varsa reklam sağlayıcısının etkisi incelendi.
- [ ] Yaş derecelendirme anketlerinde rol gereği aldatma, kurmaca öldürme, yargılama ve infaz, stilize silah simgeleri, yüz yüze oyuncu etkileşimi ve reklam durumu belirtildi. Dereceyi mağazalar belirler.
- [ ] İncelemeye, 6 kişilik bir turun nasıl başlatılacağı ve yerel ağ gereksinimi açıklandı.
- [ ] İmzalı sürümle kapalı deneme tamamlandı.

## Android paketleri

Unity'de **Fitne ve Fesat → Android APK Derle** kurulabilir test paketini oluşturur. **Android Deneme AAB Derle** deneme anahtarıyla `Builds/Android/FitneFesat-Deneme.aab` üretir. Bu dosya mağazaya gönderilmez.

Mağaza için yapımcının kendi yükleme anahtarı gerekir. Anahtarı proje dışında tutun ve güvenli bir yedek alın. Unity'nin Android Publishing Settings bölümünde özel anahtarı ve takma adını seçin. Parolaları yalnızca yerel ayarlara girin. Sürüm kodunu kontrol edip **Fitne ve Fesat → Android Mağaza AAB Derle** komutunu kullanın. Unity açmadan derlemek için `Araclar\android_magaza_aab.ps1 -SurumKodu N` parolayı gizli sorar ve hiçbir yere yazmaz ([GooglePlay.md](GooglePlay.md)). Bu komut özel imza bilgileri eksikse durur. Yerel imza ayarlarını ve anahtar dosyalarını Git'e göndermeyin.

[Android imza rehberi](https://developer.android.com/studio/publish/app-signing) yükleme anahtarı ile mağaza imzasını açıklar. [Apple gizlilik beyanları](https://developer.apple.com/app-store/app-privacy-details/) ve [ekran boyutları](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/) yayın incelemesine hazırlanırken kontrol edilmelidir.
