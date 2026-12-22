# Fitne&Fesat — görseller

Rol portreleri ve mevcut arayüz atlası yapımcının özgün çizimleridir. Depoda PNG ve JPG dosyaları için Git LFS kullanılır (`.gitattributes`). Depoyu çekerken `git lfs` kurulu olmalıdır.

Unity'nin kullandığı görseller `Assets/FitneVeFesat/` altındadır. Yeni arayüz paketi `Gorseller/Arayuz/` altında ayrı tutulur.

## Dikey ekran için arayüz paketi

[`GORSEL_PROMPTLARI.md`](GORSEL_PROMPTLARI.md) belgesinin 2. sürümüne göre ImageGen ile 63 ayrı PNG üretildi. Üslup için mevcut ana menü, Ağa portresi ve atlas örnekleri kullanıldı. Oyundaki yazılar Unity'de eklenecek.

| Klasör | Adet | İçerik |
| --- | ---: | --- |
| [ArkaPlanlar](Gorseller/Arayuz/ArkaPlanlar/) | 8 | Ana menü, gece, sabah, gündüz ve dört oyun sonu. Her biri 1024 × 1792 piksel. |
| [Parcalar](Gorseller/Arayuz/Parcalar/) | 16 | Üç oyuncu plakası, üç taraf rozeti, kartın iki yüzü, dört yatay düğme, yuvarlak düğme, parşömen, sayaç halkası ve logo çerçevesi. |
| [Simgeler](Gorseller/Arayuz/Simgeler/) | 35 | Oyun olayları, durumlar ve menü işlemleri için 1024 × 1024 piksel simgeler. Mevcut atlasın sekiz eşya simgesi ayrıca kullanılabilir. |
| [Uygulama](Gorseller/Arayuz/Uygulama/) | 4 | Uygulama simgesi, Android için ön ve arka katmanlar ve dikey açılış ekranı. |

[`bg_menu.png`](Gorseller/Arayuz/ArkaPlanlar/bg_menu.png) görselinde altı rol Boğaz kıyısında ateşin çevresinde oturur. Üstteki gece göğünde başlık ve menü için yer bırakıldı. Müneccim görsel listesinde yer almıyor.

Arayüz parçaları, simgeler ve Android ön planı şeffaf zeminlidir. `ui_card_front.png` içindeki kemerli pencere rol portresini, `ui_timer_ring.png` içindeki açıklık süreyi göstermek için şeffaf bırakıldı. Paket henüz Unity'ye aktarılmadı.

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
- `main_menu_background.png`: ana menü arka planı (1672 × 941).
- `Kaynak/Gizli_Meclis.png`: ana menü sahnesinin işlenmemiş hali (1672 × 941).
- `Kaynak/Tezhip_Ikon_Seti.png`: 6 simgelik tek sayfa (ateş, hilal ve yıldız, mektup, hançer, tezhip halkası, kapı); beyaz zeminli, henüz kesilip şeffaflaştırılmadı.

Oyunda kullanım (atlastan, "Projeyi Hazırla" komutu dilimler ve kenar dilimlerini tanımlar):
- `ui_button_wide`: bütün düğmeler ve yazı kutuları; 9 dilimli (kenar 100/90 px), seçili, onay ve tehlikeli işlem için tonlanır.
- `ui_panel_vertical`: rol kartı ve günlük panosu; 9 dilimli (kenar 80/215 px).
- `ui_progress_frame`: başlıktaki kalan süre çubuğu; 9 dilimli (yan kenarlar 80 px).
- `ui_title_banner`: menü başlığı, oda adı, "Sabah oldu", "Yüz yüze tartışın!", oyun sonucu.
- `ui_badge_shield`: rol kartında taraf rozeti.
- Simgeler: gece ekranında rolün eylemi (terazi: Ağa, Kadı; belge: Subaşı, Müfteri; hançer: saldıran roller; ilaç: Hekim; dürbün: Gözcü; def: Çengi, Maskara; sepet: Ahali, Derviş), zindan sorgusunda anahtar, infazda terazi.
- `ui_main_menu_frame` ve `ui_button_circle` henüz kullanılmıyor (çerçeve yatay).
- Gece, menü ve lobi arka planı: `main_menu_background` koyulaştırılarak.

`Assets/FitneVeFesat/Editor/FitneFesatAtlasImporter.cs`: Unity'de **Tools → Fitne ve Fesat → Import UI Atlas** komutu atlası JSON'a göre 15 sprite'a böler. 2D Sprite paketi gerekir. "Projeyi Hazırla" bu betiği çağırır, ardından 9-slice kenarlarını ve mobil sıkıştırmayı ekler (Unity 6000.6'da denendi). Düğme durumları ayrı sprite değil, renk tonuyla yapılır.

## Portrelerle ilgili notlar

- Portreler RGB'dir (şeffaflık yok); kart içinde çerçeveli kare olarak kullanılır. Mobil için Unity'de en büyük boyut 512 ya da 1024 ile içe aktarılmalı.
- Alternatif portreler (yapımcının `02_Alternatif_Portreler` klasörü) depoya alınmadı.
