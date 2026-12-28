# Fitne&Fesat — App Store (iPhone) bilgileri

App Store Connect'te uygulama sayfası açılırken girilecek bilgiler. Genel mağaza metni ve görseller [mağaza hazırlığı](README.md) sayfasındadır; burada yalnız App Store'a özgü alanlar var. Karakter sınırları Apple'ındır; aşağıdaki metinler sınırların içinde.

## Uygulama bilgileri

| Alan | Değer |
| --- | --- |
| Ad (en çok 30) | Fitne&Fesat |
| Altyazı (en çok 30) | Osmanlı’da gizli rol oyunu |
| Paket kimliği | `com.fitnefesat.oyun` |
| SKU | `fitnefesat-ios` (yalnız sizin görebileceğiniz bir kod; değiştirilebilir) |
| Birincil dil | Türkçe |
| Birincil kategori | Oyunlar → Masa Oyunu (Board) |
| İkincil kategori | Eğlence |
| Fiyat | Ücretsiz; uygulama içi satın alma yok |
| Sürüm | 1.0.0 (yapı numarası her bulut derlemesinde otomatik artar) |
| Telif | 2026 ve hak sahibinin adı. Bireysel yayın öncesinde doğrulayın. |

**Tanıtım metni** (en çok 170; sürüm göndermeden değiştirilebilir)

6–15 arkadaş aynı odada, herkes kendi telefonuyla: gece planlar kurulur, sabah haberler yayılır, divanda hüküm verilir. Hesap açmak gerekmez.

**Anahtar kelimeler** (en çok 100, virgülle, boşluksuz)

`gizli rol,parti oyunu,arkadaş,grup oyunu,sosyal çıkarım,katil,kasaba,osmanlı,yüz yüze,wifi,mafya`

Başka oyunların adları anahtar kelimeye yazılmaz; Apple bunu reddeder.

**Açıklama:** [mağaza hazırlığı](README.md) sayfasındaki "Açıklama" metni olduğu gibi kullanılır. Ardına şu paragraf eklenir:

> Oyun lobide küçük bir reklam şeridi gösterir. Gece, tartışma ve oylama sırasında reklam yoktur.

**Web adresleri** (depodaki `docs/` klasörü GitHub Pages ile yayımlanır):

- Destek adresi (Support URL): https://sozers.github.io/Fitne-Fesat/destek.html
- Gizlilik adresi (Privacy Policy URL): https://sozers.github.io/Fitne-Fesat/gizlilik.html
- Tanıtım adresi (Marketing URL, isteğe bağlı): https://sozers.github.io/Fitne-Fesat/
- İletişim e-postası: MysteriousCengaver@outlook.com

## Ekran görüntüleri

- iPhone 6,9 inç: 1320 × 2868 piksel, dikey. Apple küçük iPhone'lar için bu görüntüleri kendisi küçültür; başka boyut gerekmez. Uygulama yalnız iPhone için olduğundan iPad görüntüsü istenmez.
- `Magaza/Ekranlar-iPhone/` klasöründeki görüntüler bu boyutta, Windows deneme sürümünün aynı arayüzünden alındı. Gerçek bir iPhone'da son sürümle karşılaştırılmalı. Oyuncu adları deneme verisidir.
- En çok 10 görüntü; saydamlık olmamalı (PNG'ler RGB).

## Gizlilik beyanı (App Privacy)

Oyunun kendisi hiçbir veriyi geliştiriciye ya da bir sunucuya göndermez. Oyun bilgileri yalnız aynı ağdaki telefonlar arasında dolaşır; Apple'ın tanımına göre bu "toplama" sayılmaz. Veriyi toplayan, lobideki reklamı sunan Google Mobile Ads SDK'sıdır. Google'ın [iOS veri beyanı sayfası](https://developers.google.com/admob/ios/privacy/data-disclosure) (SDK 13.12 ve sonrası) şunları sayar; Apple'ın sınıflarına eşlenmiş hali:

| Apple sınıfı | Veri | Amaç |
| --- | --- | --- |
| Konum | Yaklaşık konum (IP adresinden) | Üçüncü taraf reklam, Analiz |
| Tanımlayıcılar | Cihaz kimliği (reklam kimliği ya da uygulamaya bağlı kimlik) | Üçüncü taraf reklam, Analiz |
| Kullanım verileri | Ürün etkileşimi (uygulamayı açma, dokunmalar) | Üçüncü taraf reklam, Analiz |
| Kullanım verileri | Reklam verileri (görülen reklamlar) | Üçüncü taraf reklam, Analiz |
| Tanılama | Kilitlenme verileri | Analiz, Uygulama işlevselliği |
| Tanılama | Performans verileri (açılış süresi, takılma, enerji) | Analiz, Üçüncü taraf reklam |

- **İzleme (tracking):** Cihaz kimliği, oyuncu izin verirse (ATT) reklam için uygulamalar arası kullanılır. Bu yüzden "Cihaz kimliği izleme için kullanılır" işaretlenir.
- **Kullanıcıya bağlı mı:** Google sayfası bunu satır satır söylemez. Oyunda hesap ve ad soyad olmadığı için geliştirici tarafında hiçbir veri bir kimliğe bağlanmaz. Göndermeden önce Google'ın güncel sayfasıyla karşılaştırın; sorumluluk geliştiricidedir.
- Oyuncu adı, notlar, oda bilgisi ve tercihler telefonda ya da yerel ağda kalır; beyana girmez.

## Yaş derecelendirmesi

Apple'ın anketinde önerilen cevaplar (dereceyi Apple belirler; büyük olasılıkla 9+):

- Çizgi film veya fantastik şiddet: **Seyrek / hafif.** Gece "saldırı", gündüz "idam" kurmacadır, kan ve ayrıntı yoktur; ölen oyuncunun portresi sepyaya döner, çapraz hançer simgesi çıkar.
- Gerçekçi şiddet, korku, cinsellik, çıplaklık, küfür, uyuşturucu, alkol, tütün, kumar: **Yok.**
- Tıbbi bilgi, iletişim veya sohbet, kullanıcı içeriği: **Yok.** Oyuncular yalnız bir ad yazar; bu ad yalnız aynı ağdaki telefonlarda görünür.
- Sınırsız web erişimi: **Yok.**
- Reklam: **Var** (lobide şerit).

## İnceleme notu (App Review Information → Notes)

Örnek turu içeren sürüm için İngilizce inceleme notu

> Fitne&Fesat is a local multiplayer social deduction game for 6–15 people in the same room. Each player uses their own iPhone or Android phone; phones connect over the same Wi-Fi network (or a personal hotspot). One player creates a room and the others join it. There are no accounts, no servers and no in-app purchases.
>
> On one device, tap the book at the lower left of the main menu or open the gear and choose “Nasıl oynanır?”. Tap “Örnek turu dene” to try a guided round without a local network. Tap “Geceye geç”, investigate Ali, read the private clue, then tap “Oylamaya geç”. Vote for Ali, read the defense, tap “Hükme geç” and choose “Suçlu” (guilty) or “Masum” (innocent). The example ends at the first verdict. Tap “Örnek turdan çık” to exit.
>
> For a live session, tap “Oyna”, enter a nickname and tap “Oda kur”. Five more players must join from separate devices on the same network before the host can start. On each device, enter a nickname under “Oyna” and select the advertised room. The host can change game modes under “Oda ayarları”.
>
> The app asks for Local Network permission to find rooms (Bonjour service _fitnefesat._tcp). Ads (Google AdMob) appear only as a small banner in the lobby. The app is in Turkish.

Örnek tur yalnızca ilk hükme kadar ilerler. Gerçek cihazlarla çekilen çok oyunculu oyun kaydı varsa bağlantısını inceleme notuna ekleyin.

## Yapımcıdan beklenenler

1. Apple Developer Program üyeliği (yıllık ücretli). Bireysel hesapta mağazada satıcı adı olarak hesap sahibinin adı görünür.
2. ~~Gizlilik ve destek sayfası, iletişim e-postası~~ hazır: [gizlilik](../docs/gizlilik.html), [destek](../docs/destek.html). AdMob'un `app-ads.txt` dosyası bir alan adının kökünde durmalı; `sozers.github.io/Fitne-Fesat` alt adres olduğu için ileride kendi alan adı ya da `sozers.github.io` kullanıcı sitesi gerekir (reklam geliri için önerilir, yayın için zorunlu değil).
3. AdMob'da iOS uygulaması, gerçek uygulama ve reklam birimi kimlikleri; "Gizlilik ve mesajlaşma" bölümünde Avrupa onay mesajı (GDPR) ve iOS için **IDFA açıklama mesajı**.
4. Demo videosu (önerilir).
5. [iOS derleme adımları](../IOS.md): sertifika, profil, App Store Connect kaydı, Unity Cloud ve API anahtarı.
