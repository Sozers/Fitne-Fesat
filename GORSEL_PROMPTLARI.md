# Fitne&Fesat — arayüz görselleri için DALL·E prompt'ları (3. sürüm)

Var olan görsellerin (rol portreleri, `FitneFesat_UI_Atlas.png`, `main_menu_background.png`) üslubunu korumak için yazıldı. Üretilen dosyalar ve Unity bağlantıları [görsel kılavuzunda](GORSELLER.md) yer alır.

**1. sürümden farklar (yapımcının denemesinden sonra):**
- Bayrak, sancak, flama yok.
- Hilal ve kültürel motifler (tezhip, çini, lale, kandil, kubbe gibi) kullanılabilir; gece gökyüzündeki hilal de kalır (yapımcı kararı, 25 Aralık 2026).
- Her mesajda tek görsel; çoklu sayfa (simge sayfası, durum sayfası) kaldırıldı.
- Prompt'lar kısaldı; minyatür perspektifi ve düz boya açıkça isteniyor, gravür taraması yasak.

**3. sürümde eklenen:** telefon arayüzünün (`TASARIM.md` 13. bölüm) ihtiyacı olan parçalar; bölüm 6.

## Nasıl kullanılır

1. ChatGPT'de yeni bir sohbet aç, `main_menu_background.png`'yi ve bir rol portresini yükle, şunu yaz:
   *"Use these two images as the style reference for every image in this chat: Ottoman miniature, flat colors, ink outlines, flat perspective, gold tezhip borders. Generate exactly one single image per message, never a collage, grid or multiple panels."*
2. **Her mesajda yalnız bir prompt gönder.** Birden çok prompt'u aynı mesaja koyarsan DALL·E hepsini tek görselde şeritler hâlinde çizer.
3. Mesaj = **Olumlu** blok + bir boşluk + **Olumsuz** blok. İkisini birlikte yapıştır; DALL·E'nin ayrı olumsuz kutusu yok, `Avoid:` cümlesini okur.
4. Görsel beklediğin gibi değilse aynı sohbette kısa düzeltme yaz ("less detail", "flatter, no perspective", "remove the people" gibi); baştan prompt yazmaktan daha iyi sonuç verir.
5. Şeffaf zemin gelmezse "on a plain flat black background" ekleyip yeniden iste; zemini sonra keseriz.
6. Görsellerde yazı olmayacak; yazılar oyunda yazı tipiyle eklenir.

---

## 1. Arka planlar (dikey 1024×1792)

Üstlerine arayüz panoları binecek: orta kısım sade ve düşük kontrastlı, süsler yalnız kenarda.

Bütün arka planların olumsuz bloğu aynıdır:

```
Avoid: flags, banners, pennants, standards, crescent-and-star emblems, national symbols; text, letters, numbers; collage, grid, split panels, multiple images, comic strip layout; realistic linear perspective, vanishing point, cross-hatching, engraving or etching texture, heavy shading, painterly brush strokes, photorealism, 3D; busy detailed center; horizontal composition.
```

### 1.1 Ana menü — `bg_menu.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. Six Ottoman townsfolk sit around a small campfire on a grassy hill at night: an old scholar with a white turban, a strongman with a red headscarf, a stout notable in a crimson kaftan, a dancer with a tambourine, a masked man in a dark cloak, an old dervish in a patched cloak. Behind them, a calm sea and a small Istanbul skyline of domes and minarets. The top third is plain deep blue night sky with small gold stars and a gold crescent moon, left empty for a logo. Thin gold tezhip frame with tulip corners.
```

### 1.2 Gece — `bg_night.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. An empty Ottoman neighbourhood at midnight shown flat like a miniature: rows of wooden houses with latticed windows stacked up the page, one small glowing lantern, a cypress tree, a dome and a minaret at the top. Deep indigo sky with tiny gold stars and a thin crescent moon. Dark, calm, secretive; the middle of the image is a large plain dark area. Thin gold tezhip frame with tulip corners.
```

### 1.3 Sabah — `bg_morning.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. An empty Ottoman town square at dawn: a small marble fountain at the bottom, plane tree branches at the sides, rooftops, domes and minarets at the top. Flat sky in soft rose and pale gold. Quiet and uneasy, shutters closed, nobody outside. The middle is a large plain light area of pavement. Thin gold tezhip frame with tulip corners.
```

### 1.4 Gündüz (tartışma ve oylama) — `bg_day.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. An Ottoman meeting place at midday: a large plane tree on one side, colourful carpets and cushions laid in a circle on the ground, low houses and a dome with a minaret at the top, flat turquoise sky with stylised Chinese cloud bands. No people. The middle is a large plain light area. Thin gold tezhip frame with tulip corners.
```

### 1.5 Oyun sonu — Kasaba kazandı — `bg_end_town.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. A joyful festival in an Ottoman town square in warm daylight: strings of small paper lanterns between houses, red tulip petals floating in the air, small townsfolk playing drums and zurna only along the bottom edge, domes and minarets at the top, bright blue sky. The middle is a large plain light area for a result panel. Thin gold tezhip frame with tulip corners.
```

### 1.6 Oyun sonu — Kumpas kazandı — `bg_end_plot.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. An Ottoman town at dusk taken over by conspirators: three small cloaked figures with black face masks standing on the rooftops along the top edge, all lanterns put out, shutters closed, long flat shadows, sky in deep red-orange fading to dark blue. Ominous but not violent. The middle is a large plain dark area for a result panel. Thin gold tezhip frame with tulip corners.
```

### 1.7 Oyun sonu — Yamyam kazandı — `bg_end_cannibal.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. An abandoned Ottoman town square at night: an overturned wooden cart, scattered baskets, an unlit lantern, empty streets, a large dark red full moon in a black-blue sky, one tiny hunched silhouette on a far rooftop. Eerie and silent, no blood. The middle is a large plain dark area for a result panel. Thin gold tezhip frame with tulip corners.
```

### 1.8 Oyun sonu — Berabere — `bg_end_draw.png`
```
One single vertical image, 1024x1792, full-frame mobile game background in Ottoman miniature painting style: flat colors, fine dark ink outlines, flat stacked perspective with no vanishing point, no shading. A silent, empty Ottoman town square at grey dawn: a lone fountain, bare plane tree branches, a few fallen leaves, domes and minarets faint in mist at the top. Muted blue-grey colours with small gold accents. Melancholic and still. The middle is a large plain area for a result panel. Thin gold tezhip frame with tulip corners.
```

---

## 2. Arayüz parçaları (her biri tek görsel)

Bütün arayüz parçalarının olumsuz bloğu aynıdır:

```
Avoid: flags, banners, crescent emblems, national symbols; text, letters, numbers; scenery, people, faces; multiple copies, sheet, grid; perspective, tilt, 3D bevel, glossy shine, drop shadow; ornaments inside the empty center.
```

Esneyecek parçalarda (plaka, düğme, pano) uzun kenarların ortası düz kalmalı; oyunda 9 dilimli kullanılır.

### 2.1 Oyuncu plakası — `ui_player_plate.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, centered with space around it, flat front view, Ottoman tezhip illumination style with ink outlines and gold leaf. A long horizontal name plate (about 4 times wider than tall): empty flat cream parchment center, gold outer line, thin cobalt blue band, pointed ogee tips at both short ends with a small red tulip on each tip, a small empty round cream medallion on the left end. The long top and bottom edges are plain straight lines.
```

### 2.2 Oyuncu plakası — ölü — `ui_player_plate_dead.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, flat front view, Ottoman tezhip style. The same long horizontal name plate with pointed ogee tips and a small round medallion on the left, but faded: grey-brown desaturated colours, dull gold, pale cracked parchment center left empty, tulips on the tips wilted. Long edges plain and straight.
```

### 2.3 Oyuncu plakası — hapiste — `ui_player_plate_jailed.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, flat front view, Ottoman tezhip style. The long horizontal name plate with pointed ogee tips, cream center, gold frame and cobalt band, with four dark iron vertical prison bars drawn over the front and an iron padlock hanging from the middle bar.
```
Seçili ve Kumpas arkadaşı durumları oyunda renk ve parıltı ile yapılabilir; ayrı görsel gerekmez.

### 2.4 Taraf rozeti — Kasaba — `badge_town.png` (1024×1024)
```
One single game badge on a transparent background, 1024x1024, centered, flat front view, Ottoman tezhip style with ink outlines and gold leaf. An Ottoman shield shape (flat top with small pointed shoulders, pointed bottom) with a thick gold rim of tiny rumi scrolls. Deep cobalt blue field with one upright gold tulip and two green leaves in the center.
```

### 2.5 Taraf rozeti — Kumpas — `badge_plot.png` (1024×1024)
```
One single game badge on a transparent background, 1024x1024, centered, flat front view, Ottoman tezhip style with ink outlines and gold leaf. The same Ottoman shield shape with a thick gold rim of tiny rumi scrolls. Deep black-crimson field with a black half face mask and a thin gold dagger crossed behind it, small dark red carnations around.
```

### 2.6 Taraf rozeti — Tarafsız — `badge_neutral.png` (1024×1024)
```
One single game badge on a transparent background, 1024x1024, centered, flat front view, Ottoman tezhip style with ink outlines and gold leaf. The same Ottoman shield shape with a thick gold rim of tiny rumi scrolls. Sage green field with a gold eight-pointed star made of two overlapping squares, a small white blossom in its middle.
```

### 2.7 Rol kartı arka yüzü — `ui_card_back.png` (1024×1792)
```
One single vertical playing card back on a transparent background, 1024x1792, filling most of the canvas, rounded corners, flat front view, Ottoman tezhip illumination style. Deep cobalt blue field, one large central gold medallion of interlaced rumi scrolls and hatayi blossoms, matching gold quarter medallions in the four corners, a turquoise and gold border with a small red tulip in the middle of each side. Perfectly symmetrical.
```

### 2.8 Rol kartı ön yüz çerçevesi — `ui_card_front.png` (1024×1792)
```
One single vertical card frame on a transparent background, 1024x1792, rounded corners, flat front view, Ottoman tezhip style. Cobalt blue and gold border with tulip corners. Inside, from top to bottom: a large square window with an arched top, completely empty; below it a horizontal cream cartouche with pointed tips, empty; at the bottom a cream parchment text box with a thin gold line, empty.
```

### 2.9 Düğme — normal — `btn_normal.png` (1792×1024)
```
One single wide game button on a transparent background, 1792x1024, centered, flat front view, Ottoman tezhip style. A long horizontal button about 4 times wider than tall: flat cream parchment center left empty, thin gold frame with a thin cobalt inner line, small pointed ogee tips at both short ends with a tiny red tulip on each. Long edges plain and straight.
```
Aynı prompt'un renk türevleri (cümlenin "flat cream parchment center" kısmını değiştir):
- `btn_confirm.png`: `flat emerald green center`
- `btn_danger.png`: `flat deep crimson center`
- `btn_pressed.png`: `flat slightly darker warm cream center, frame a little thinner`

### 2.10 Yuvarlak düğme — `btn_round.png` (1024×1024)
```
One single round game button on a transparent background, 1024x1024, centered, flat front view, Ottoman tezhip style. A flat deep cobalt blue disc with a thick gold ring of tiny rumi scrolls and eight small gold tulip buds around it. The center of the disc is plain and empty.
```

### 2.11 Parşömen panosu — `ui_scroll_panel.png` (1024×1792)
```
One single vertical parchment scroll on a transparent background, 1024x1792, flat front view, Ottoman miniature style. Gold rods with small finials and red tassels at the top and bottom, a long flat cream parchment body completely empty, a thin cobalt and gold border down both long sides. Long sides straight.
```

### 2.12 Sayaç halkası — `ui_timer_ring.png` (1024×1024)
```
One single circular frame on a transparent background, 1024x1024, centered, flat front view, Ottoman tezhip style. A wide ring: cobalt blue band between two gold lines, twelve small evenly spaced gold tulips on the band like clock marks, a small red tulip at the top center. The inside of the ring is empty and transparent.
```

### 2.13 Logo çerçevesi — `ui_logo_frame.png` (1792×1024)
```
One single wide ornate title cartouche on a transparent background, 1792x1024, centered, flat front view, Ottoman tezhip illumination style. A large empty flat cream center surrounded by a rich gold frame with cobalt and turquoise cloud bands, red tulips and carnations; on the top center a small crest of a red tulip crossed by a thin gold dagger; gold rumi scroll wings on both sides. Symmetrical.
```

---

## 3. Simgeler (her biri tek görsel, 1024×1024)

Her simgeyi ayrı üret. Aşağıdaki kalıpta `[NESNE]` yerine listedeki tanımı yaz.

**Olumlu kalıp**
```
One single game icon on a transparent background, 1024x1024, centered, filling about 70% of the canvas, flat front view. Ottoman miniature object illustration: fine dark ink outline, flat colors, gold, cobalt and crimson accents, small floral details. Simple, bold, readable at very small size. The object: [NESNE].
```

**Olumsuz (bütün simgeler)**
```
Avoid: text, letters, numbers; more than one object; background, circle or square behind the icon, frame; flags, crescent emblems; perspective, 3D, glossy shine, drop shadow; gore, skulls; modern objects.
```

Var olan atlasta bulunanlar (hançer, şişe, terazi, dürbün, sepet, mektup, def, anahtarlar) yeniden üretilmez.

| Dosya | Anlamı | `[NESNE]` |
| --- | --- | --- |
| `ic_death_plot` | Kumpas öldürdü | a black-bladed curved dagger with a crimson silk tassel |
| `ic_death_shot` | Kabadayı vurdu | an ornate Ottoman flintlock pistol with a small puff of grey smoke |
| `ic_death_cannibal` | Yamyam parçaladı | a torn crimson cloth with three dark claw tears |
| `ic_death_execute` | Kadı infaz etti | a curved executioner's sword lying across a small gold balance scale |
| `ic_death_remorse` | Vicdan azabı | a broken clay water jug with a wilted red tulip |
| `ic_death` | Genel ölüm | a folded white shroud tied with a gold ribbon |
| `ic_innocent` | Masum | a round red wax seal pressed with a white tulip |
| `ic_suspicious` | Şüpheli | a round black wax seal pressed with a small dagger, cracked across |
| `ic_visitor` | Ziyaretçi | a pair of bare footprints on a small patch of sand |
| `ic_protected` | Korundu | a gold shield with a red carnation in the middle |
| `ic_distracted` | Oyalandı | a tambourine with small motion lines |
| `ic_jailed` | Hapsedildi | dark iron prison bars with a heavy iron padlock |
| `ic_vote` | Oy | a hand dropping a white pebble into a turquoise clay urn |
| `ic_vote_double` | Ağa'nın 2 oyu | two white pebbles above a small gold turban ornament |
| `ic_abstain` | Çekimser | a turquoise clay urn with its mouth covered by a tied cloth |
| `ic_time` | Süre | a gold and cobalt hourglass with red sand |
| `ic_sentence` | İdam kararı | a dark wooden judge's gavel with gold bands on a red cushion |
| `ic_tie` | Eşitlik | a small gold balance scale, perfectly level |
| `ic_owner` | Oda sahibi | a small gold turban crown with a red jewel and a white plume |
| `ic_you` | Sen | a cream felt cap with a small gold tulip pin |
| `ic_ready` | Hazır | a lit brass oil lamp with a warm flame |
| `ic_not_ready` | Hazır değil | an unlit brass oil lamp |
| `ic_join` | Odaya katıl | a wooden door slightly open with warm light inside |
| `ic_lobby` | Lobi | three cushions on a small carpet |
| `ic_back` | Geri | a gold curved arrow pointing left with a tulip at its tail |
| `ic_settings` | Ayarlar | a gold gear made of interlocking rumi scrolls |
| `ic_sound_on` | Ses açık | a tambourine with three curved sound lines |
| `ic_sound_off` | Ses kapalı | a tambourine with a thin crimson slash across it |
| `ic_net_on` | Bağlı | three gold arcs radiating upward from a small dot |
| `ic_net_off` | Bağlantı koptu | three gold arcs broken in the middle with a crimson crack |
| `ic_howto` | Nasıl oynanır | an open red book with gold floral covers |
| `ic_rules` | Kurallar | a rolled parchment scroll tied with a red cord |
| `ic_host` | Oda kur | a gold key with a tulip-shaped bow |
| `ic_name` | Ad gir | a quill pen in an inkwell |
| `ic_exit` | Çıkış | an open arched doorway with a step leading out |

---

## 4. Uygulama simgesi ve açılış

Olumsuz blok (bu bölümün hepsi için):
```
Avoid: text, letters; flags, crescent emblems, national symbols; thin tiny details; busy background; photorealism, 3D, gradients; rounded corner mask; multiple images.
```

### 4.1 Uygulama simgesi — `app_icon.png` (1024×1024)
```
One single mobile app icon, 1024x1024, artwork fills the whole square edge to edge. Ottoman miniature style, flat colors, crisp ink outlines. Deep cobalt blue background with a few tiny gold stars. In the center, large and bold: a black half face mask with a red tulip tucked behind it and a thin gold dagger crossing diagonally, inside a thick gold tezhip ring. Few large shapes, strong silhouette.
```

### 4.2 Android ön plan — `app_icon_fg.png` (1024×1024)
```
One single image on a transparent background, 1024x1024. Only the motif: a black half face mask with a red tulip behind it and a thin gold dagger crossing diagonally, crisp ink outlines, flat colors, centered and occupying only the middle 60% of the canvas.
```

### 4.3 Android arka plan — `app_icon_bg.png` (1024×1024)
```
One single square image, 1024x1024, full bleed: flat deep cobalt blue with a very subtle fine gold floral pattern and a few tiny gold stars. No central object.
```

### 4.4 Açılış ekranı — `splash.png` (1024×1792)
```
One single vertical image, 1024x1792. Flat deep cobalt blue with a very subtle gold floral pattern. Exactly in the center a medium-sized emblem: a black half face mask with a red tulip behind it and a thin gold dagger crossing it, inside a gold tezhip ring. Empty space below the emblem. Thin gold frame line around the edges.
```

---

## 5. Yazı tipleri (DALL·E ile değil, hazır)

Google Fonts adayları Türkçe harflerle (ç ğ ı İ ö ş ü â î û ve &) tek tek denetlendi; önerilenlerin hepsi SIL Open Font License (OFL): ücretsiz, reklamlı oyunda kullanılabilir, oyunla dağıtılabilir.

| Amaç | Öneri | Neden |
| --- | --- | --- |
| Başlık, logo, şeritler | **El Messiri** (4 kalınlık) | Arap harflerinden esinlenmiş Latin harfler; Osmanlı havası, büyük boyda okunaklı. |
| Başlık (daha eğlenceli) | **Marhey** (5 kalınlık) | Yuvarlak, oyunsu; düğmelerde iyi durur. |
| Gövde metni, rol açıklamaları | **Alegreya** (6 kalınlık, italik) | Kalem izli, sıcak, küçük boyda okunaklı. |
| Gövde (sade seçenek) | **Philosopher** | Daha modern, telefonda net. |

Türkçe harfleri eksik, kullanılmamalı: Aref Ruqaa, Almendra Display, Jomhuria, Rakkas.

---

## 6. Telefon arayüzü için ek parçalar

Telefon düzeni (`TASARIM.md` 13. bölüm) şu parçaları kullanır: alt sekmeler, sabit eylem çubuğu, ortak oyuncu ızgarası, basılı tutunca açılan rol kartı, oyuncu notları ve onay pencereleri. Bu bölüm o düzende şimdilik geçici çözümle duran yerler içindir.

- Arayüz parçalarının (6.2–6.8) olumsuz bloğu **bölüm 2'ninkiyle aynıdır**; simgeler (6.1, 6.9) **bölüm 3'ün kalıbını ve olumsuz bloğunu** kullanır.
- Esneyecek parçalarda (küçük düğme, alt şerit, onay penceresi, seçim çerçevesi, not şeridi) süsler yalnız köşelerde olmalı, kenarların ortası düz kalmalı; oyunda 9 dilimli kullanılır.
- Bitince PNG'leri (şeffaf zeminli) bir klasöre koy; atlasa ekleme ve 9 dilim sınırlarını oyun tarafında yaparız.

Zaten bu dosyada olup telefon düzeninde hemen kullanılacaklar:
- `ui_card_back.png` (2.7): "Rolünü görmek için basılı tut" kapağı olur.
- `ic_suspicious.png` ve `ic_innocent.png` (bölüm 3): oyuncu notlarında "Şüpheli" ve "Güvenilir" yazısının yerine küçük mühür.
- `ui_timer_ring.png` (2.12): ileride düz süre çubuğunun yerine geçebilir; şart değil.

### 6.1 Sekme simgeleri (bölüm 3 kalıbı, 1024×1024)

Alt sekme çubuğunda yazının üstünde durur; telefonda yaklaşık 64 piksele küçülür. Bu yüzden tek, kalın, kolay seçilen bir biçim olmalı.

| Dosya | Sekme | `[NESNE]` |
| --- | --- | --- |
| `tab_town` | Kasaba | three small Ottoman wooden houses with red tiled roofs standing side by side, a small dome behind the middle one |
| `tab_role` | Rolüm | a single upright card seen from the back, cobalt blue with one gold tezhip medallion in the middle |
| `tab_log` | Günlük | a rolled parchment scroll tied with a red cord, slightly unrolled at the bottom |
| `tab_codex` | Roller | an open red book with gold floral covers and two blank cream pages |

### 6.2 Küçük düğme / sekme çerçevesi — `btn_small.png` (1024×1024)
```
One single game UI element on a transparent background, 1024x1024, centered with space around it, flat front view, Ottoman tezhip style with ink outlines and gold leaf. A small button about 1.4 times wider than tall: flat cream parchment center left empty, thin gold frame with a thin cobalt inner line, tiny gold flourishes only in the four corners. All four edges between the corners are plain straight lines.
```
Seçili sekme oyunda renk tonuyla gösterilir; ayrı görsel gerekmez.

### 6.3 Alt çubuk şeridi — `ui_bottom_bar.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, flat front view, Ottoman tezhip style. A long horizontal band about 6 times wider than tall: flat deep cobalt blue center left empty, a thin gold line along the top edge with a narrow border of tiny repeating gold tulips above it, the bottom edge a plain thin gold line. Both short ends plain and square.
```
Sekmelerin ve eylem çubuğunun zemini olur; tulip sırası yatayda tekrarlandığı için uzayınca bozulmaz.

### 6.4 Onay penceresi — `ui_dialog.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, centered with space around it, flat front view, Ottoman tezhip style with ink outlines and gold leaf. A horizontal ornate panel about 1.6 times wider than tall: large empty flat cream parchment center, cobalt and gold tezhip border with a small red tulip in each corner and a small gold medallion at the top center. The long edges between the corners are plain straight bands.
```
"Ağa olduğumu açıkla", "Oyundan çık" gibi kısa sorular için; şu an boy boyu dikey pano açılıyor.

### 6.5 Seçim çerçevesi — `ui_select_frame.png` (1024×1024)
```
One single game UI element on a transparent background, 1024x1024, flat front view, Ottoman tezhip style. Only a square frame with slightly rounded corners: a thick bright gold border with a soft warm golden glow on its outer edge and a small red tulip bud at each of the four corners. The whole inside of the frame is empty and fully transparent. The four edges between the corners are plain straight gold bands.
```
Oyuncu ızgarasında seçilen portrenin çevresine konur.

### 6.6 Oy mührü — `ui_vote_seal.png` (1024×1024)
```
One single game UI element on a transparent background, 1024x1024, centered, filling about 70% of the canvas, flat front view, Ottoman miniature style with ink outlines. A round deep crimson wax seal with soft irregular melted edges and a thin gold ring inside the edge. The middle of the seal is flat and completely plain, with no symbol and no letters.
```
Oylamada portrenin köşesine konur; oy sayısı oyunda üstüne yazılır.

### 6.7 Not şeridi — `ui_note_tag.png` (1792×1024)
```
One single game UI element on a transparent background, 1792x1024, centered with space around it, flat front view, Ottoman miniature style. A small horizontal cream parchment ribbon label about 4 times wider than tall, with forked swallow-tail cuts at both short ends and a thin crimson line along both long edges. The center is plain and empty. Long edges straight.
```
Oyuncunun kendi notu ("Şüpheli", "Hekim?") portrenin üstünde bu şeritte yazar.

### 6.8 Zindan parmaklığı — `ui_jail_bars.png` (1024×1024)
```
One single game UI element on a fully transparent background, 1024x1024, flat front view, Ottoman miniature style with ink outlines. Only dark iron prison bars: five vertical iron bars evenly spaced across the whole square, two horizontal iron bands across them, and a heavy iron padlock hanging from the middle bar. Nothing behind the bars; the gaps between the bars are fully transparent.
```
Bir portrenin üstüne bindirilir: Kadı'nın zindan seçiminde ve hapsedilen oyuncunun kendi ekranında.

### 6.9 Gece ve gündüz simgeleri (bölüm 3 kalıbı, 1024×1024)

Üst şeritte aşamanın adının yanında durur.

| Dosya | Anlamı | `[NESNE]` |
| --- | --- | --- |
| `ic_phase_night` | Gece | a full round gold moon above three tiny gold stars and a low silhouette of Ottoman rooftops with one small dome |
| `ic_phase_day` | Gündüz | a gold sun with short wavy rays and a small red tulip at its center |

Gece simgesindeki ay şimdilik dolunaydır; hilal de kullanılabilir.
