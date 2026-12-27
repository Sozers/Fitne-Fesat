# Fitne&Fesat — görseller

Rol portreleri ve mevcut arayüz atlası yapımcının özgün çizimleridir. Depoda PNG ve JPG dosyaları için Git LFS kullanılır (`.gitattributes`). Depoyu çekerken `git lfs` kurulu olmalıdır.

Unity, [arayüz paketini](Assets/FitneVeFesat/UI/Arayuz/) ve 15 rol portresini doğrudan `Assets/FitneVeFesat/` altından yükler. **Fitne ve Fesat → Projeyi Hazırla** komutu `ArtLibrary.asset` bağlantılarını, uygulama simgelerini ve açılış ekranını günceller.

## Dikey ekran için arayüz paketi

[`GORSEL_PROMPTLARI.md`](GORSEL_PROMPTLARI.md) belgesinin 2. sürümündeki 63 PNG'ye 3. sürümün 6. bölümünden 13 telefon parçası eklendi. Toplam 76 PNG vardır. Üslup için mevcut ana menü, Ağa portresi ve atlas örnekleri kullanıldı. Oyundaki yazılar Unity’de eklenir.

| Klasör | Adet | İçerik |
| --- | ---: | --- |
| [ArkaPlanlar](Assets/FitneVeFesat/UI/Arayuz/ArkaPlanlar/) | 8 | Ana menü, gece, sabah, gündüz ve dört oyun sonu. Her biri 1024 × 1792 piksel. |
| [Parcalar](Assets/FitneVeFesat/UI/Arayuz/Parcalar/) | 16 | Üç oyuncu plakası, üç taraf rozeti, kartın iki yüzü, dört yatay düğme, yuvarlak düğme, parşömen, sayaç halkası ve logo çerçevesi. |
| [Simgeler](Assets/FitneVeFesat/UI/Arayuz/Simgeler/) | 35 | Oyun olayları, durumlar ve menü işlemleri için 1024 × 1024 piksel simgeler. Mevcut atlasın sekiz eşya simgesi ayrıca kullanılabilir. |
| [Telefon](Assets/FitneVeFesat/UI/Arayuz/Telefon/) | 13 | Dört sekme, iki aşama simgesi, küçük düğme, alt şerit, onay penceresi, seçim çerçevesi, oy mührü, not şeridi ve zindan parmaklığı. |
| [Uygulama](Assets/FitneVeFesat/UI/Arayuz/Uygulama/) | 4 | Uygulama simgesi, Android için ön ve arka katmanlar ve dikey açılış ekranı. |

[`bg_menu.png`](Assets/FitneVeFesat/UI/Arayuz/ArkaPlanlar/bg_menu.png) görselinde altı rol Boğaz kıyısında ateşin çevresinde oturur. Uzun ekranlarda gökyüzü genişler. Gece, sabah, gündüz ve dört farklı oyun sonu kendi arka planlarıyla gösterilir.

`Editor/MobileArt.cs` geniş düğmelerle plakaların şeffaf kenarlarını sprite alanından çıkarır ve dokuz dilimli kenarları tanımlar. Simge kaynakları 1024 × 1024 piksel olarak korunur. Unity bu simgeleri en fazla 256 piksel olarak içe aktarır. Kartın ön yüzündeki kemerli pencere, rol portresini gösterir. Kart kapalıyken yalnız arka yüz görünür.

Başlıklarda [El Messiri Bold](https://github.com/googlefonts/El-Messiri/tree/553b98d8e374318694b50862849af666268fd278) kullanılır. [SIL Open Font License dosyası](Assets/FitneVeFesat/YaziTipleri/ElMessiri/OFL.txt) yazı tipiyle birlikte saklanır.

[Telefon.spriteatlasv2](Assets/FitneVeFesat/UI/Arayuz/Telefon.spriteatlasv2) hem Telefon hem Simgeler klasörünü içerir. `MobileArt`, telefon parçalarının içe aktarma sınırlarını piksellerin saydamlığına göre ayarlar. Küçük düğme, alt çubuk, seçim çerçevesi, onay penceresi ve not şeridi için dokuz dilim sınırları tanımlıdır. Büyük sahneler, kartlar ve uygulama simgeleri ayrı yüklenir.

## Rol portreleri

`Assets/FitneVeFesat/Portreler/<Taraf>/<Rol>.png` — 1254 × 1254, RGB, minyatür üslubunda, altta ad yazılacak boş bir kartuş ile.

| Taraf | Dosyalar |
| --- | --- |
| Kasaba | Aga, Kadi, Subasi, Kabadayi, Hekim, Gozcu, Cengi, Ahali |
| Kumpas | Zorba, Fedai, Mufteri |
| Tarafsiz | Dervis, Yamyam, Kanli, Maskara |

Dosya adları rolün koddaki kimliğidir (Türkçe karakter yok, numara yok). Maskara portresi kaynak klasördeki `15_Soytari.png` dosyasıdır; rol adı değişince yeniden adlandırıldı.

## Arayüz atlası

`Assets/FitneVeFesat/UI/`
- `FitneFesat_UI_Atlas.png` + `.json`: 2048 × 2048 RGBA atlas, 15 sprite (çerçeveler, düğmeler, pano, rozet, ilerleme çubuğu, 8 eşya simgesi).
- `Individual/`: aynı 15 sprite ayrı, şeffaf PNG olarak. Atlas ya da ayrı dosyalar kullanılır; ikisi birden gerekmez, kullanılmayan kopya build'den önce kaldırılabilir.
- `main_menu_background.png` önceki yatay menü için hazırlanmış 1672 × 941 piksel referans çizimidir.
- `Kaynak/Gizli_Meclis.png`: ana menü sahnesinin işlenmemiş hali (1672 × 941).
- `Kaynak/Tezhip_Ikon_Seti.png`: 6 simgelik tek sayfa (ateş, hilal ve yıldız, mektup, hançer, tezhip halkası, kapı); beş simge kesilip şeffaflaştırıldı.

**Projeyi Hazırla** komutu atlası JSON’a göre 15 parçaya böler. Oyunda atlasın başlık şeridi, süre çubuğu ve sekiz gece simgesi kullanılır. Terazi Ağa ile Kadı’yı, belge Subaşı ile Müfteri’yi, hançer saldırganları, ilaç Hekim’i, dürbün Gözcü’yü, def Çengi ile Maskara’yı, sepet Ahali ile Derviş’i temsil eder. Zindan sorgusunda anahtar gösterilir. Düğmeler ve taraf rozetleri dikey ekran paketinden gelir.

## Tezhip simgeleri

`Assets/FitneVeFesat/UI/Tezhip/`: `Kaynak/Tezhip_Ikon_Seti.png` sayfasından "Projeyi Hazırla" komutu keser (beyaz zemin şeffaflaşır, kenarlar yumuşar, simge kendi boyutuna kırpılır). Hilal ve yıldız şimdilik kesilmez, oyunda kullanılan bir yeri yok. Hilal ve kültürel motifler artık serbesttir (yapımcı kararı, 25 Aralık 2026); bayrak ve sancak kullanılmaz.

| Dosya | Kullanım |
| --- | --- |
| `ates` | Tanışma ve tartışma ekranları |
| `halka` | Oyun sonu başlığı |
| `kapi` | Odadan veya oyundan çıkış onayı |
| `mektup`, `hancer` | Kaynak sette saklanır. Sabah haberleri ve günlükte olaya özgü simgeler kullanılır. |

## Yazı tipleri

Başlıklarda [El Messiri Bold](Assets/FitneVeFesat/YaziTipleri/ElMessiri/), açıklamalarda [Alegreya](Assets/FitneVeFesat/Fonts/) kullanılır. Lisans metinleri yazı tiplerinin yanındadır.

## Stüdyo logosu

`Assets/FitneVeFesat/UI/Giris/mysterious_cengaver.jpg` (1024×1280): Mysterious Cengaver Studios logosu, Realmbreaker'daki açılış kartıyla aynı görsel. Açılışta beyaz, köşeleri yuvarlak kartın içinde gösterilir (`TASARIM.md` 13. bölüm, Açılış).

## Portrelerle ilgili notlar

- Portreler RGB'dir (şeffaflık yok); kart içinde çerçeveli kare olarak kullanılır. Mobil için Unity'de en büyük boyut 512 ya da 1024 ile içe aktarılmalı.
- Alternatif portreler (yapımcının `02_Alternatif_Portreler` klasörü) depoya alınmadı.
