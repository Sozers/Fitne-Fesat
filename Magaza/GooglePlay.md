# Google Play hazırlığı

Play Console'a girilecek bilgiler, hazır görseller ve mağaza paketi (AAB) adımları. Mağaza metni (kısa ve uzun açıklama) [README.md](README.md) içindedir. App Store bilgileri [AppStore.md](AppStore.md) içindedir.

**1.0.0 reklamsız çıkar** (`Ads.Enabled = false`). Aşağıdaki beyanlar buna göredir; reklam açılınca "reklamlı sürüm" satırları geçerli olur ve Play Console'daki beyanlar aynı güncellemede değiştirilir.

## Hesap ve yayın sırası

1. [play.google.com/console](https://play.google.com/console) adresinde **kişisel** geliştirici hesabı açılır. Ücret bir kez ödenir (25 dolar). Kimlik doğrulaması gerekir. Hesap, AdMob'daki Google hesabıyla açılır.
2. Geliştirici e-postası: `MysteriousCengaver@outlook.com`. Web sitesi: https://sozers.github.io/Fitne-Fesat/
3. **Yeni kişisel hesap kuralı:** Üretime (herkese açık yayına) başvurmadan önce en az **12 test kullanıcısı** kapalı testte **14 gün kesintisiz** kalmalıdır. Oyun 6 kişiyle oynandığı için iki oyun grubu yeterlidir.
4. Sıra şöyledir: **dahili test** (incelemesiz, hemen), ardından **kapalı test** (12+ kişi, 14 gün), ardından **üretim erişimi başvurusu**, en son **yayın**.

## Uygulama oluşturma

| Alan | Değer |
|---|---|
| Uygulama adı | Fitne&Fesat |
| Varsayılan dil | Türkçe (tr-TR) |
| Uygulama veya oyun | Oyun |
| Ücretsiz veya ücretli | Ücretsiz |
| Paket adı | `com.fitnefesat.oyun` (ilk AAB yüklenince sabitlenir, sonra değişmez) |

## Mağaza sayfası

| Alan | Değer |
|---|---|
| Kısa açıklama (en çok 80) | Arkadaşlarınla aynı odada gizli roller, gece planları ve divanda yüzleşme. |
| Tam açıklama | [README.md](README.md) içindeki "Açıklama" metni olduğu gibi. Reklamlı sürümde sonuna şu cümle eklenir: "Oyun lobide küçük bir reklam şeridi gösterir. Gece, tartışma ve oylama sırasında reklam yoktur." |
| Uygulama simgesi | [GooglePlay/simge-512.png](GooglePlay/simge-512.png): 512 × 512, 32 bit PNG |
| Tanıtım görseli | [GooglePlay/tanitim-1024x500.png](GooglePlay/tanitim-1024x500.png): 1024 × 500, saydamlık yok |
| Telefon ekran görüntüleri | [Ekranlar/](Ekranlar/) klasöründeki 8 görüntü, 1080 × 1920, sırasıyla |
| Kategori | Oyun, Masa oyunu (Board) |
| Etiketler | Play'in listesinden en çok 5 tane; çok oyunculu, parti ve gizem/çıkarım türü etiketler seçilir |
| İletişim | E-posta ve web sitesi (yukarıda) |
| Gizlilik politikası | https://sozers.github.io/Fitne-Fesat/gizlilik.html |

Görseller oyunun kendi resimlerinden üretilir: `powershell -ExecutionPolicy Bypass -File Araclar\google_play_gorselleri.ps1`. Uygulama simgesi değişirse betik yeniden çalıştırılır.

## Uygulama içeriği (App content)

### Gizlilik politikası
https://sozers.github.io/Fitne-Fesat/gizlilik.html

### Uygulama erişimi
**Tüm işlevler özel erişim gerekmeden kullanılabilir** seçilir. Hesap ve giriş yoktur. İnceleyici için açıklama alanına şu not yazılır:

> Fitne&Fesat is a face-to-face party game for 6–15 players. Each player uses their own phone on the same Wi-Fi network or hotspot. One player taps Oyna → Oda kur to host; others tap Oyna and join the room from the list (or with "IP adresiyle katıl"). No account or login is needed. The game is in Turkish.

### Reklamlar
**1.0.0 için: Hayır, uygulamam reklam içermiyor.**

Reklamlı sürüm için: Evet. Reklam yalnızca lobide, üstte küçük şerittir (Google AdMob).

### Reklam kimliği (Advertising ID)
**1.0.0 için: Hayır, kullanmıyor.** Reklamlar kapalıyken `AndroidAdPermissions` derleme adımı reklam kimliği izinlerini paketten çıkarır; beyan ile paket aynı olur.

Reklamlı sürüm için: Evet. Amaçlar: reklam veya pazarlama, analiz, sahtekarlık önleme. İzni Google Mobile Ads SDK kendisi ekler (`com.google.android.gms.permission.AD_ID`).

### İçerik derecelendirmesi (IARC anketi)
- Kategori: **Oyun**.
- **Şiddet:** Var, ama kurgusal ve stilize. Rol gereği gece saldırısı, divanda yargılama ve idam metinle anlatılır. Ekranda stilize hançer simgesi ve portreye çizilen kızıl örtü görünür. Kan, yara ya da gerçekçi şiddet yoktur.
- **Cinsellik, çıplaklık, küfür, uyuşturucu, alkol, tütün, kumar:** Yok.
- **Korku:** Yok. Karanlık tema hafiftir (gece, kumpas).
- **Kullanıcı etkileşimi:** Uygulamada sesli ya da yazılı sohbet ve görsel paylaşımı yoktur. Oyuncuların seçtiği takma ad yalnız aynı ağdaki oyunculara görünür. Konum paylaşımı yoktur.
- **Dijital satın alma:** Yok.
- Kesin dereceyi anket belirler. Şiddet cevabına göre PEGI 7 ile 12 arasında bir sonuç beklenir.

### Hedef kitle ve içerik
- Yaş grupları: **13–15, 16–17, 18 ve üzeri**. 13 yaş altı seçilmez. Seçilirse Google'ın Aileler politikası ve AdMob'un çocuklara yönelik reklam kısıtlamaları devreye girer.
- "Uygulama istemeden çocukların ilgisini çekebilir mi?": **Hayır**. Konu gizli kumpas, yargılama ve idamdır; yüz yüze grup oyunudur.

### Veri güvenliği (Data safety)
**1.0.0 için:** "Uygulamanız gerekli kullanıcı verisi türlerinden herhangi birini topluyor veya paylaşıyor mu?" sorusuna **Hayır**. Reklam kitaplığı başlatılmaz; oyun hiçbir veriyi geliştiriciye ya da bir sunucuya göndermez.

**Reklamlı sürüm için** (AdMob açılınca form bununla güncellenir):

Oyunun kendisi geliştiriciye ya da bir sunucuya veri göndermez. Oyun bilgileri (takma ad, seçimler, oylar) yalnız aynı ağdaki oyuncuların telefonları arasında dolaşır ve kalıcı olarak saklanmaz. Formdaki veriyi lobideki reklamı sunan Google Mobile Ads SDK toplar. Google'ın [Play veri beyanı sayfasına](https://developers.google.com/admob/android/privacy/play-data-disclosure) göre SDK şunları otomatik olarak toplar ve paylaşır; amaçlar reklam, analiz ve sahtekarlık önlemedir.

| Play'deki sınıf | Veri türü | Toplanıyor | Paylaşılıyor | Amaç |
|---|---|---|---|---|
| Konum | Yaklaşık konum (IP adresinden) | Evet | Evet | Reklam veya pazarlama; Analiz; Sahtekarlık önleme, güvenlik ve uyumluluk |
| Uygulama etkinliği | Uygulama etkileşimleri | Evet | Evet | Aynı |
| Uygulama bilgileri ve performansı | Kilitlenme günlükleri; Teşhis | Evet | Evet | Aynı |
| Cihaz veya diğer kimlikler | Cihaz veya diğer kimlikler (reklam kimliği, app set ID) | Evet | Evet | Aynı |

- **Veri aktarımda şifreleniyor mu:** Evet (Google: SDK verisi TLS ile gönderilir).
- **Kullanıcılar veri silme isteyebilir mi:** Hesap olmadığı için uygulamada silme isteği yolu yoktur. Kullanıcı reklam kimliğini Android ayarlarından sıfırlayabilir veya silebilir. Gizlilik sayfası bunu anlatır.
- **Zorunlu mu:** Reklam kimliği isteğe bağlıdır (kullanıcı silebilir). Diğerleri reklam gösterildiğinde otomatik toplanır.
- **Takma ad:** Beyan edilmez. Takma ad yalnız oyuncuların telefonları arasında gider; geliştiriciye ya da üçüncü tarafa aktarılmaz ve saklanmaz. Bu, Play'in "toplama" tanımına göre yapılmış bir yorumdur. Form doldurulurken Play'in [veri türleri rehberiyle](https://support.google.com/googleplay/android-developer/answer/10787469) karşılaştırılmalıdır.
- AdMob'da ek özellik (ör. gelişmiş raporlama) açılırsa beyan yeniden gözden geçirilir.

### Diğer beyanlar
Devlet uygulaması, finans özellikleri, sağlık, haber uygulaması: **Hayır**.

## Mağaza paketi (AAB)

1. **Yükleme anahtarı** bir kez oluşturulur. Komutu yapımcı çalıştırır ve parolayı kendisi seçer. Anahtar `Imza\` klasöründe durur (depoya girmez). Dosyanın ve parolanın yedeği alınmalıdır.
   ```powershell
   & "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore "C:\Dev\FitneFesat\Imza\yukleme.keystore" -alias fitnefesat -keyalg RSA -keysize 2048 -validity 10000
   ```
2. **Derleme:** Unity Editör kapalıyken aşağıdaki komut çalıştırılır. Parola ekranda görünmeden sorulur ve hiçbir dosyaya yazılmaz. Paket `Builds\Android\FitneFesat-Magaza.aab` olarak çıkar.
   ```powershell
   powershell -ExecutionPolicy Bypass -File Araclar\android_magaza_aab.ps1 -SurumKodu 1
   ```
3. **Sürüm kodu:** Her yüklemede bir öncekinden büyük olmalıdır (1, 2, 3...). Kullanılan son kod aşağıdaki tabloya yazılır. Kullanıcıya görünen sürüm adı (`1.0.0`) ayrıdır.

| Sürüm kodu | Sürüm | Nereye | Tarih |
|---|---|---|---|
| 1 | 1.0.0 | Dahili test | |

4. Play Console'da **Play Uygulama İmzalama** açık kalır. Google, uygulamayı kendi anahtarıyla imzalar. Yükleme anahtarı kaybolursa Play Console'dan sıfırlama istenebilir.

## Yayından sonra
- AdMob'da Android uygulaması Play mağaza sayfasına bağlanır.
- `app-ads.txt` için alan adı kökünde bir site gerekir ([AppStore.md](AppStore.md) notu).
