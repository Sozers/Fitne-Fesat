# Fitne&Fesat — görseller

Bütün görseller yapımcının özgün çizimleridir. PNG ve JPG dosyaları Git LFS ile tutulur (`.gitattributes`); depoyu çekenlerde `git lfs` kurulu olmalıdır.

Unity projesi deponun kökünde kurulacağı için görseller şimdiden `Assets/FitneVeFesat/` altına konmuştur.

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

## Tezhip simgeleri

`Assets/FitneVeFesat/UI/Tezhip/`: `Kaynak/Tezhip_Ikon_Seti.png` sayfasından "Projeyi Hazırla" komutu keser (beyaz zemin şeffaflaşır, kenarlar yumuşar, simge kendi boyutuna kırpılır). Hilal ve yıldız alınmaz (amblem kullanılmaz kararı).

| Dosya | Kullanım |
| --- | --- |
| `ates` | Kasaba sekmesi; ilk gün ve tartışma ekranı |
| `mektup` | Günlük sekmesi; sabahki "Yalnız sana" kutusu |
| `halka` | Roller sekmesi |
| `hancer` | Sabah haberlerinde ölüm olduğunda |
| `kapi` | Odadan ya da oyundan çıkış onayı |

Rolüm sekmesinin simgesi atlastaki anahtardır (`icon_keys`).

## Yazı tipleri

`Assets/FitneVeFesat/Fonts/`: **El Messiri** (başlıklar, kalın yazılar) ve **Alegreya** (gövde metni), Google Fonts deposundan; ikisi de SIL Open Font License 1.1, lisans metinleri `OFL_ElMessiri.txt` ve `OFL_Alegreya.txt`. Değişken yazı tipleridir; Unity varsayılan (normal) kalınlığı kullanır, kalın yazı Unity'nin kalınlaştırmasıyla yapılır.

## Stüdyo logosu

`Assets/FitneVeFesat/UI/Giris/mysterious_cengaver.jpg` (1024×1280): Mysterious Cengaver Studios logosu, Realmbreaker'daki açılış kartıyla aynı görsel. Açılışta beyaz, köşeleri yuvarlak kartın içinde gösterilir (`TASARIM.md` 13. bölüm, Açılış).

## Eksikler ve notlar

- **Ana menü arka planı ve çerçevesi yatay** (1672 × 941). Oyun dikey ekranda oynanacağı için dikey bir ana menü görseli gerekecek ya da bu görsel dikey ekrana kırpılarak kullanılacak.
- Portreler RGB'dir (şeffaflık yok); kart içinde çerçeveli kare olarak kullanılır. Mobil için Unity'de en büyük boyut 512 ya da 1024 ile içe aktarılmalı.
- Alternatif portreler (yapımcının `02_Alternatif_Portreler` klasörü) depoya alınmadı.
