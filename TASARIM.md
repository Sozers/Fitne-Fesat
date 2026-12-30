# Fitne&Fesat — oyun tasarımı

Durum: ilk sürüm. Kaynak: yapımcının roller ve mekanikler belgesi; boşluklar "Ayrıntı kararları" bölümünde kapatıldı. Değerler oyun testlerinden sonra değişebilir.

## 1. Özet

- Tür: gizli roller ve sosyal çıkarım. Gece roller gizlice eylem yapar, gündüz herkes tartışır ve oylar.
- Oynanış: yalnız gerçek oyuncular oynar; bot yoktur. Arkadaşlar aynı ortamda, yüz yüze oynar. Her oyuncunun kendi telefonu vardır, telefonlar yerel ağ (LAN) üzerinden bağlanır.
- Neden yerel ağ: sunucu masrafı olmasın diye. Oyunu oda kuran telefon yönetir; oyunun kendisi internet istemez. Oyuncuların telefonlarında internet vardır (Wi-Fi ya da mobil veri); reklamlar onunla gelir.
- Telefon ile yüz yüze olanın ayrımı: gece eylemleri, sonuçlar ve oylama telefondan yapılır; konuşma ve tartışma yüz yüze yapılır.
- Yönetim: oyun kendi kendini yönetir. Aşamaları, süreleri, gece çözümünü ve açıklamaları uygulama yürütür; anlatıcı ya da yönetici oyuncu gerekmez.
- Platform: Android ve iOS. Ekran: yalnız mobil, dikey.
- Oyuncu sayısı: 6–15 önerilir. Oyun en az 3 kişiyle başlar; 6 kişiden azsa lobi uyarır ve oda sahibinden onay ister.
- Oyun ücretsizdir, reklamlıdır. Reklam ağı Google AdMob. Yapımcının 24 Aralık kararı: reklam yalnız lobide, ekranın üstünde küçük şerit (13. bölüm, Reklam). Gece, tartışma, oylama, oyun sonu ve öteki oyun ekranlarında reklam gösterilmez. Reklamın ayrıntılarından yapımcının isteğiyle Claude sorumludur.
- İlke: derinlik karmaşık kurallardan değil, roller arasındaki etkileşimlerden ve oyuncuların birbirine söylediği yalanlardan gelir. Saldırı ve savunma seviyeleri, karmaşık bağışıklıklar ve ölüm sonrası saldırılar şimdilik yoktur.

## 2. Taraflar ve kazanma koşulları

Oyunda 3 taraf ve 15 rol vardır: Kasaba 8, Kumpas 3, Tarafsız 4.

| Taraf | Kazanma koşulu |
| --- | --- |
| Kasaba | Yaşayan Kumpas üyesi ve Yamyam kalmadığında kazanır. |
| Kumpas | Yaşayan Kasaba üyesi ve Yamyam kalmadığında kazanır. |
| Yamyam | Yaşayan Kasaba ve Kumpas üyesi kalmadığında kazanır. |
| Derviş, Kanlı, Maskara | Kişisel zaferleri vardır (bkz. roller); ana oyunun sonucunu belirlemezler. |

Kumpas üyeleri birbirini tanır. Grup olarak her gece yalnız bir ortak saldırı yapabilir.

**Oyun sonu**
- Kasaba, Kumpas ve Yamyam birbirinin düşmanıdır. Bunlardan yalnız biri hayatta kaldığında oyun biter ve o kazanır. Yanında yaşayan Derviş, Kanlı ya da Maskara bulunabilir.
- Üçünden hiçbiri hayatta kalmazsa (örneğin son Kasaba üyesi ile Yamyam aynı gece birbirini öldürürse) oyun berabere biter.
- Arka arkaya belirli sayıda tur kimse ölmezse oyun berabere biter (sayı: denge ayarlarında).
- Oyun bittiğinde Derviş hayattaysa o da kazanır. Hedefini idam ettirmiş Kanlı ve idam edilmiş Maskara da kazananlar arasında gösterilir.

## 3. Roller

### Kasaba

**Ağa** — Kasaba, yönetim
- Gündüz kimliğini bütün kasabaya açıklayabilir. Açıkladıktan sonra oyu 2 oy değerindedir.
- Açıklanan kimlik tekrar gizlenemez. Kimliği açıklanmış Ağa'yı Hekim koruyamaz; herkesin bildiği bir hedef olur.
- Hak: 1 kez kimlik açıklama.

**Kadı** — Kasaba, kontrol
- Gündüz bir oyuncu seçer; o oyuncu gece zindana atılır.
- Hapsedilen oyuncu o gece yeteneğini kullanamaz ve dışarıdan gelen saldırılardan korunur.
- Hapsedilen oyuncu hapsedildiğini öğrenir.
- Sorgu otomatiktir: hapsedilen oyuncu gece telefonda oyunun bütün rolleri arasından (oyunda olmayanlar dahil) birini seçerek "rolüm bu" der; doğruyu da söyleyebilir, yalan da. Kadı bu yanıtı görür. Yanıt vermezse Kadı "yanıt vermedi" görür.
- Kadı, sorgunun yanıtına göre hapsettiği oyuncuyu gece infaz edebilir. İnfazı hiçbir koruma önleyemez.
- Hak: her gece hapsetme, oyun boyunca 2 infaz.
- Bir Kasaba üyesini infaz ederse infaz yeteneğini kaybeder.

**Subaşı** — Kasaba, araştırma
- Her gece bir oyuncuyu araştırır ve "Masum" ya da "Şüpheli" sonucunu öğrenir. Tam rolü göremez.
- Zorba masum görünür. Müfteri'nin o gece sahte delil oluşturduğu oyuncu şüpheli görünür.
- Hak: sınırsız.

**Kabadayı** — Kasaba, saldırı
- Gece seçtiği bir oyuncuyu öldürmeye çalışır.
- İlk gece saldıramaz.
- Bir Kasaba üyesini öldürürse suçluluktan sonraki gece intihar eder.
- Hak: 2 saldırı.

**Hekim** — Kasaba, koruma
- Her gece seçtiği bir oyuncuyu ölümcül saldırılardan korur.
- Koruduğu oyuncunun saldırıya uğrayıp uğramadığını öğrenir. Korunan oyuncu da saldırıdan kurtarıldığını öğrenir.
- Kimliğini açıklamış Ağa'yı koruyamaz.
- Kadı'nın infazını ve Kabadayı'nın intiharını önleyemez.
- Hak: sınırsız; kendini koruma oyun boyunca 1 kez.

**Gözcü** — Kasaba, araştırma
- Her gece bir oyuncuyu gözetler. O oyuncuyu ziyaret edenlerin adlarını öğrenir; ziyaret amacını ve rollerini öğrenemez.
- Hak: sınırsız.

**Çengi** — Kasaba, engelleme
- Her gece bir oyuncunun dikkatini dağıtır; o oyuncu o gece yeteneğini kullanamaz.
- Kumpas saldırısını, araştırmaları, korumayı, sahte delili ve gözetlemeyi engelleyebilir. Kadı'yı engelleyemez (hapis gündüz seçilir).
- Yamyam'ı engelleyemez: onu ziyaret ederse Yamyam tarafından öldürülür. Hapisteki Yamyam onu öldüremez.
- Kendisi engellenemez. Kendini seçemez. Aynı oyuncuyu üst üste gecelerde de engelleyebilir.
- Hedefini ziyaret ettiği için Gözcü onu hedefin yanında görür.
- Engellediği oyuncu "biri seni oyaladı, yeteneğini kullanamadın" bildirimini alır.
- Hak: sınırsız.

**Ahali** — Kasaba, sivil
- Özel yeteneği yoktur. Tartışma, çıkarım ve oylamayla Kasaba'ya yardım eder.
- Gece telefonda geceyi onaylar; böylece öteki oyuncular onun yeteneği olmadığını anlayamaz.
- Kasaba'da birden fazla oyuncuya verilebilen tek roldür.

### Kumpas

**Zorba** — Kumpas, lider
- Her gece Kumpas'ın öldüreceği oyuncuyu belirler. Kumpas kendi üyesini hedef seçemez.
- Subaşı'nın araştırmasında masum görünür.
- Fedai hayatta değilse saldırıyı kendisi yapar.
- Hak: sınırsız.

**Fedai** — Kumpas, saldırı
- Zorba'nın belirlediği hedefe saldırır.
- Zorba ölünce hedef seçme yetkisini devralır.
- Bir oyunda birden fazla Fedai olabilir. Kumpas'ın gecelik tek saldırısını kıdemli Fedai yapar (oyun başında rastgele belirlenir); öteki Fedai yedektir, kıdemli ölünce onun yerine geçer.
- Gözcü onu saldırdığı yerde görebilir.
- Hak: sınırsız.

**Müfteri** — Kumpas, yanıltma
- Her gece bir oyuncu hakkında sahte delil oluşturur. Subaşı o gece bu oyuncuyu araştırırsa şüpheli sonucunu alır.
- Sahte delil yalnız oluşturulduğu gece geçerlidir.
- Son kalan Kumpas üyesi olursa iftira yeteneğini kaybeder, saldırı yeteneği kazanır.
- Subaşı her oyunda bulunduğu için yeteneği hep işe yarar.
- Hak: sınırsız.

### Tarafsız

**Derviş** — Tarafsız, hayatta kalma
- Hiçbir tarafa üye değildir; kimin kazandığıyla ilgilenmez.
- Aktif yeteneği yoktur; gece telefonda geceyi onaylar. Taraflarla iş birliği yapabilir, taraf değiştirebilir; rolü değişmez.
- Zafer: oyun sona erdiğinde hayatta olmak.

**Yamyam** — Tarafsız, saldırı
- Her gece istediği bir oyuncuya saldırabilir. Kasaba'nın ve Kumpas'ın ortak düşmanıdır.
- Subaşı'nın araştırmasında şüpheli görünür.
- Engellenemez: Çengi onu ziyaret ederse Yamyam Çengi'yi öldürür ve kendi hedefine de saldırır.
- Hak: sınırsız.
- Zafer: yaşayan Kasaba ve Kumpas üyesi kalmaması.

**Kanlı** — Tarafsız, intikam
- Oyun başında kendisine rastgele bir Kasaba üyesi (Ağa ve Kadı dışında) hedef olarak atanır. Hedefi suçlayıp gündüz oylamasında idam ettirmeye çalışır.
- Hedefi gündüz idamı dışında bir yolla ölürse (örneğin gece öldürülürse) Maskara'ya dönüşür.
- Zafer: hedefin gündüz oylamasıyla idam edilmesi.

**Maskara** — Tarafsız, aldatmaca
- Kendini şüpheli gösterip oyuncuları kendi aleyhine oy vermeye ikna etmeye çalışır.
- Gece öldürülürse kaybeder.
- Zafer: gündüz oylamasıyla idam edilmek. Maskara kazandığında öteki oyuncuların oyunu sürer.

## 4. Subaşı araştırma sonuçları

Araştırma yalnız iki sonuç verir; gerçek rol hiçbir zaman doğrudan öğrenilmez. Bu, blöfü güçlendirir.

| Rol | Sonuç |
| --- | --- |
| Ağa, Kadı, Subaşı, Kabadayı, Hekim, Gözcü, Çengi, Ahali | Masum |
| Zorba | Masum |
| Fedai, Müfteri | Şüpheli |
| Derviş, Kanlı, Maskara | Masum |
| Yamyam | Şüpheli |
| Müfteri'nin o gece sahte delil oluşturduğu oyuncu | Şüpheli |

## 5. Oyun döngüsü

Yapımcının kararı: türün yerleşik döngüsü (gündüz yargılama ile). Oyun ilk gün ile başlar; sonra gece ve gündüz sırayla gelir.

| Aşama | Süre | Ne olur |
| --- | --- | --- |
| 1. Gün — Tanışma | 30 sn | Yalnız ilk gün. Oyuncular yüz yüze konuşur; oylama, kimlik açıklama ve zindan seçimi yoktur. |
| Gece | 35 sn | Gizli rol yetenekleri kullanılır. Herkes onaylarsa erken biter. |
| Sabah | 8 sn | Ölümler, rolleri ve kişisel sonuçlar açıklanır. |
| Tartışma | 45 sn | Oyuncular yüz yüze tartışır. |
| Oylama | 30 sn | Oyuncular divana çıkarılacak kişiyi seçer. Biri salt çoğunluğa ulaştığı an yargılama başlar; oylamanın süresi durur. |
| Savunma | 20 sn | Divana çıkarılan oyuncu yüz yüze kendini savunur. |
| Hüküm | 20 sn | Öteki yaşayanlar gizlice Suçlu ya da Masum der (ya da çekimser kalır). |
| Son sözler | 7 sn | Yalnız suçlu bulunursa: oyuncu son sözlerini söyler. |
| İdam | 5 sn | Oyuncu idam edilir, rolü herkese açıklanır; ardından gece çöker. |

**Süreler (yapımcının 24 Aralık isteği: türdeki benzer oyunlar gibi).** Tablodaki süreler "Klasik" önayardır. Türün bilinen çevrim içi oyunlarında tartışma 45, oylama 30, savunma 20, hüküm 20 sn kadardır; gece yarım dakikayı biraz geçer. Yüz yüze oynandığı için ilk gün, herkesin rolünü gizlice öğrenmesine ve tanışmaya yetsin diye 30 sn'dir. Oylama sırasında da konuşulabildiği için gündüz toplam konuşma süresi yaklaşık 75 sn'dir. Oda sahibi lobide başka bir önayar seçebilir ya da her süreyi tek tek değiştirebilir (14. bölüm).

| Aşama | Hızlı | Klasik | Rahat |
| --- | --- | --- | --- |
| 1. Gün — Tanışma | 20 | 30 | 60 |
| Gece | 25 | 35 | 45 |
| Sabah | 6 | 8 | 10 |
| Tartışma | 30 | 45 | 90 |
| Oylama | 20 | 30 | 45 |
| Savunma | 15 | 20 | 25 |
| Hüküm | 15 | 20 | 20 |
| Son sözler | 5 | 7 | 10 |
| İdam | 4 | 5 | 6 |

**Yargılama**
- Oylamada bir oyuncunun aldığı oy gücü, yaşayanların toplam oy gücünün yarısını geçince o oyuncu divana çıkar. Ağa kimliğini açıklarsa verdiği oy yeni gücüyle hemen sayılır. Çoğunluk oluşursa başka oy beklenmez.
- Hüküm: Suçlu oy gücü Masum oy gücünden fazlaysa suçlu bulunur; eşitlikte ya da azsa beraat eder. Sanık hüküm veremez. Açıklanmış Ağa'nın oyu hükümde de iki sayılır.
- Beraat edilirse oylama, kalan süresiyle (en az 10 sn; oylama süresi 10 sn'den kısaysa o kadar) kaldığı yerden sürer; oylar sıfırlanır. Bir günde en çok 3 yargılama yapılır (oda ayarı); üçüncüsü de beraatle biterse gün biter.
- Suçlu bulunan idam edilince gün biter, gece başlar. Oylama süresi yargılamasız biterse de gün biter.
- Hükümde kimin ne dediği gizlidir; sonuçta yalnız Suçlu ve Masum toplamları açıklanır.

## 6. Gece işlem sırası

Bütün oyuncular kararlarını aynı gece süresinde verir; oyun motoru kararları aşağıdaki sırayla çözer.

| Öncelik | Rol | İşlem |
| --- | --- | --- |
| 1 | Kadı | Hapsetme |
| 2 | Çengi | Yetenek engelleme |
| 3 | Müfteri | Sahte delil |
| 4 | Hekim | Koruma |
| 5 | Subaşı | Araştırma |
| 6 | Zorba | Saldırı emrinin işlenmesi |
| 7 | Fedai, Kabadayı, Yamyam, Kadı | Saldırı ve infaz |
| 8 | Gözcü | Ziyaretlerin tespiti |
| 9 | Sistem | Ölümlerin ve kişisel sonuçların açıklanması |

Saldırılar aynı anda gerçekleşmiş sayılır. Örneğin Kabadayı ile Yamyam birbirine saldırırsa ikisi de ölebilir.

## 7. Önemli rol etkileşimleri

| Etkileşim | Sonuç |
| --- | --- |
| Hekim → Fedai'nin hedefi | Hedef hayatta kalır. |
| Hekim → Yamyam'ın hedefi | Hedef hayatta kalır. |
| Müfteri → Ahali, Subaşı → Ahali | Ahali şüpheli görünür. |
| Subaşı → Zorba | Zorba masum görünür. |
| Çengi → Hekim | Hekim koruma yapamaz. |
| Çengi → Fedai | Kumpas saldırısı engellenir. |
| Kadı → Yamyam | Yamyam o gece saldıramaz. |
| Kadı → Hekim | Hekim o gece koruyamaz. |
| Kadı bir Kasaba üyesini infaz eder | Kadı infaz hakkını kaybeder. |
| Kabadayı bir Kasaba üyesini öldürür | Kabadayı sonraki gece intihar eder. |
| Gözcü → Fedai'nin hedefi | Gözcü Fedai'nin ziyaretini öğrenir. |
| Maskara gündüz idam edilir | Maskara kişisel zafer kazanır. |
| Kanlı'nın hedefi idam dışında ölür | Kanlı Maskara'ya dönüşür. |
| Çengi → Yamyam | Çengi ölür; Yamyam engellenmez ve kendi hedefine de saldırır. |
| Hekim → Çengi, Çengi → Yamyam | Çengi hayatta kalır; Yamyam yine engellenmez. |
| Hekim → kimliği açıklanmış Ağa | Koruma işlemez. |
| Hekim → Kadı'nın infaz ettiği oyuncu | Koruma işlemez; infaz gerçekleşir. |
| Hekim, Kabadayı'nın hedefini korur | Hedef hayatta kalır; Kabadayı hakkını yine harcamış olur. |
| Kumpas → Kumpas üyesi | Yapılamaz; Kumpas kendi üyesini hedef seçemez. |
| Saldırıdan kurtulan oyuncu | Saldırıya uğradığını ve kurtarıldığını öğrenir. |
| Çengi'nin ya da Kadı'nın hedefi | Engellendiğini ya da hapsedildiğini öğrenir. |
| Çengi → Gözcü | Gözcü o gece kimseyi göremez. |

## 8. Oyuncu dağılımları

| Oyuncu | Kasaba | Kumpas | Tarafsız |
| --- | --- | --- | --- |
| 3 | 2 | 1 | 0 |
| 4 | 3 | 1 | 0 |
| 5 | 4 | 1 | 0 |
| 6 | 4 | 2 | 0 |
| 7 | 5 | 2 | 0 |
| 8 | 5 | 2 | 1 |
| 9 | 6 | 2 | 1 |
| 10 | 6 | 3 | 1 |
| 11 | 7 | 3 | 1 |
| 12 | 8 | 3 | 1 |
| 13 | 8 | 3 | 2 |
| 14 | 9 | 3 | 2 |
| 15 | 10 | 3 | 2 |

Kumpas en çok 3 kişidir. 3–5 kişilik oyunlar önerilen sayının altındadır: roller az olur, oyun çabuk biter. Lobi bunu yazar, oda sahibi başlatırken onaylar. Yalnız Ahali ve Fedai birden fazla çıkabilir; öteki roller bir oyunda en çok bir kez bulunur.

**Rol seçimi: rastgele.** Taraf sayıları yukarıdaki tablodan gelir; her taraftaki roller rastgele seçilir.
- Kasaba: Subaşı her oyunda bulunur. Kalan her yer için 6 özel rol (Ağa, Kadı, Kabadayı, Hekim, Gözcü, Çengi) ile Ahali arasından rastgele seçilir. Özel roller birer kez çıkabilir, Ahali birden fazla çıkabilir.
- Kumpas: her yer için Zorba, Fedai ve Müfteri arasından rastgele seçilir. Zorba ve Müfteri birer kez çıkabilir, Fedai birden fazla çıkabilir. Kumpas'ta en az bir saldırgan (Zorba ya da Fedai) hep bulunur; Müfteri her oyunda olmayabilir.
- Tarafsız: 4 rolden rastgele, birbirinden farklı seçilir.
- Oyun başında oyunda hangi rollerin bulunduğu herkese gösterilir.

## 9. Genel kurallar

- Roller oyun başında rastgele dağıtılır.
- Gece her yaşayan oyuncu telefonda ya yeteneğini kullanır ya da geceyi onaylar. Yeteneği olmayan rollere (Ahali, Derviş, Kanlı, Maskara) de bir gece ekranı ve onay düğmesi gösterilir; böylece kimin rolü olduğu telefon hareketlerinden anlaşılmaz. Herkes onaylarsa gece süresi dolmadan biter.
- Her oyuncu kendi rolünü bilir. Kumpas üyeleri birbirini tanır.
- Oyuncular oyunda hangi rollerin bulunduğunu bilir, kime dağıtıldığını bilmez.
- Ölen oyuncunun rolü herkese açıklanır.
- Ölen oyuncu yetenek kullanamaz, tartışmaya ve oylamaya katılamaz.
- Oyuncular çekimser kalabilir.
- İdam yargılamayla olur: oylamada salt çoğunluğu alan divana çıkar, savunma ve hükümden sonra Suçlu oyları Masum oylarını geçerse idam edilir (5. bölüm).
- Tarafsızların kişisel zaferleri ana oyunu bitirmez.

## 10. Denge ayarları (başlangıç önerisi)

Oyun testlerinden sonra değişebilir. Kodda bu değerler tek bir ayar yerinde tutulmalı. Yargılama sayısı, Ağa'nın oy gücü, Kadı'nın infaz hakkı, Kabadayı'nın saldırı hakkı, Hekim'in kendini koruma hakkı ve beraberlik tur sayısını oda sahibi lobide değiştirebilir (14. bölüm); aşağıdakiler varsayılanlardır.

| Mekanik | Değer |
| --- | --- |
| Ağa'nın oy gücü (açıklamadan sonra) | 2 |
| Kadı'nın infaz hakkı | 2 |
| Kabadayı'nın saldırı hakkı | 2 |
| Hekim'in kendini koruma hakkı | 1 |
| Çengi'nin aynı hedefi üst üste engellemesi | Serbest |
| Zorba'nın gece saldırılarına bağışıklığı | Yok |
| Yamyam'ın gece saldırılarına bağışıklığı | Yok |
| Derviş'in kişisel koruması | Yok |
| Maskara'nın ölüm sonrası intikamı | Yok |
| Kanlı'nın hedefi idam dışında ölürse | Maskara'ya dönüşür |
| Divana çıkarmak için gereken oy | Yaşayan oyuncuların oy gücünün salt çoğunluğu |
| İdam için hüküm | Suçlu oy gücü > Masum oy gücü (eşitlikte beraat) |
| Bir günde en çok yargılama | 3 |
| Kimse ölmeden geçen tur sayısı (beraberlik) | 3 |
| Kabadayı'nın ilk gece saldırması | Yasak |
| Yamyam'ı ziyaret eden Çengi | Ölür |
| Hekim'in kimliği açıklanmış Ağa'yı koruması | Yasak |

## 11. Ayrıntı kararları

Yapımcının isteğiyle türün yerleşik kurallarına göre kararlaştırıldı; oyun testlerinden sonra değişebilir.

**Akış ve zamanlama**
1. Oyun ilk gün (tanışma) ile başlar; ilk gün oylama, Ağa kimlik açıklaması ve Kadı zindan seçimi yoktur. Bu yüzden ilk gece Kadı hapsedemez; öteki roller yeteneklerini kullanabilir.
2. Kadı hapis hedefini ve Ağa kimlik açıklamasını gündüz (tartışma, oylama, savunma, hüküm ve son sözler sırasında) telefondan yapar. Kadı'nın seçimi gündüz bitene kadar değişebilir.
3. Oyuncu kendine oy veremez. Oy, yargılama başlayana ya da oylama süresi bitene kadar değiştirilebilir ya da geri çekilebilir. Hüküm oyu da hüküm süresi bitene kadar değiştirilebilir.
4. Ölen oyuncu telefonda oyunun akışını (aşamalar, ölümler, açıklanan roller) izler; yaşayanların gizli rollerini ve gece sonuçlarını göremez. Yüz yüze tartışmada susar.

**Yüz yüze oyuna özgü**
5. Kumpas gece telefonda birbirinin hedef önerisini görür; son kararı Zorba verir. Zorba yoksa ya da seçim yapmazsa kıdemli Fedai'nin seçimi geçerlidir.
6. Kadı ile hapsedilen arasında yazışma yoktur. Sorgu otomatiktir: hapsedilen, oyunun bütün rolleri arasından birini seçip söyler (yalan olabilir); Kadı yanıtı görüp infaz kararını verir.

**Rol etkileşimleri**
7. Çengi Zorba'yı engellerse ve Fedai yaşıyorsa kıdemli Fedai kendi seçtiği hedefe saldırır; seçim yapmamışsa o gece Kumpas saldırısı olmaz. Çengi kıdemli Fedai'yi engellerse ya da Kadı onu hapsederse saldırıyı yedek Fedai yapmaz; o gece Kumpas saldırısı olmaz.
8. Kadı engellenemez; hapis gündüz seçildiği için Çengi'den önce işler. Yamyam da engellenemez ve kendisini ziyaret eden Çengi'yi öldürür; ancak hapisteki Yamyam kimseyi öldüremez.
9. Hapis yalnız hapsedilenin yeteneğini ve ona yapılan saldırıları durdurur. Hapsedileni araştırma, koruma, gözetleme ve sahte delil normal işler.
10. Kabadayı'nın intiharını Hekim önleyemez.
11. Saldırıyı kim yaparsa Gözcü onu hedefin yanında görür: Fedai varsa kıdemli Fedai, yoksa Zorba (ya da son kalan Müfteri).
12. Kanlı'nın hedefi Ağa ya da Kadı olamaz. Hedef gündüz idamı dışında herhangi bir yolla ölürse Kanlı Maskara'ya dönüşür.
13. Kanlı hedefini idam ettirince kazanır ve oyunda kalmaya devam eder; sonradan ölse de zaferi geçerlidir. Hedef idam edildiğinde Kanlı'nın hayatta olması gerekir.
14. Ölümler sabah, nedeniyle birlikte açıklanır: "Kumpas tarafından öldürüldü", "Kabadayı'nın kurşunuyla öldü", "Yamyam tarafından parçalandı", "Kadı tarafından infaz edildi", "vicdan azabıyla canına kıydı".
15. Oylamada oylar herkese açıktır: her oyuncunun aldığı oy gücü canlı görünür, kimin kime oy verdiği görünmez. Hükümde ise yalnız sonuçtaki Suçlu ve Masum toplamları açıklanır.


## 12. Arayüz

- Renkler: zemin koyu lacivert (#0B1021), panolar parşömen (#F4EBD0), çerçeve ve vurgular Osmanlı altını (#D4AF37). Taraf renkleri: Kasaba zeytin yeşili (#4A5D23), Kumpas Osmanlı kızılı (#800000), Tarafsız mürdüm (#4A148C).
- Geçişler: sayfa ya da aşama değişince ekran kısa bir süre kararır, yeni ekran aydınlanarak gelir. Düğmeye basılınca düğme hafifçe küçülür. Pencereler (not, onay, zindan seçimi, lobideki ansiklopedi) belirerek açılır.
- Roller ansiklopedisi: lobide pencere olarak, oyunda Roller sekmesinde açılır. Bütün roller taraflarına göre portre, ad ve yetenekle listelenir; oyun sırasında bu oyunda bulunan roller işaretlenir. "Anladım" ile kapanır.
- Kasaba halkı ızgarası (sabah ve tartışma): rolü bilinmeyen herkes Ahali portresiyle görünür. Oyuncu kendi rolünü, Kumpas üyeleri birbirini, herkes kimliğini açıklamış Ağa'yı görür.
- Ölüm: ölenin gerçek rol portresi açılır. Düz gri kullanılmaz: portre sepyaya döner, üstüne yarı saydam kızıl örtü ve çapraz iki hançer gelir, adının üstü çizilir. Ölüm o telefonda ilk kez gösterilirken canlandırılır.
- Divan ekranları: savunma, hüküm ve son sözlerde sanığın büyük portresi (rolü bilinmiyorsa Ahali) gösterilir; kasaba ızgarasında sanığın portresi kızıl çerçevelidir. Hükümde "Suçlu" ve "Masum" düğmeleri vardır; seçim yeniden basılınca geri alınır. İdam ekranında idam edilenin gerçek rol portresi ölüm efektiyle açılır.
- İlk gün ekranı oylama içermez; oyun Rolüm sekmesiyle açılır, oyuncu rolünü basılı tutarak görür.

## 13. Telefon arayüzü

- Nasıl oynanır ekranından ve lobiden Roller ile Oyun modları açılır. Rol rehberinde tarafların hedefleri, portreler ve yetenekler yer alır. Oyun içindeki Roller sekmesi o maçta bulunan rolleri işaretler.
- Oyun modları sayfası Basit ve Normal modlarını karşılaştırır. Hızlı, Klasik ve Rahat seçenekleri iki modda da kullanılabilen süre ayarlarıdır.
- Oyuncu adları gündüz açık, gece koyu bir şerit üzerinde okunur. Rol veya seçim bilgisi varsa şerit ikinci satırı da kapsar.
- Yönergeler, notlar, sabah haberleri, günlük satırları ve lobideki oda adresi, arka plan resminin üstünde kenarları yumuşak bir şeritte durur (gündüz krem, gece koyu). Yazı okunur, şeridin dışında resim görünür. Gündüz resminin üstündeki krem örtü hafiftir, resim soluk görünmez.
- Tek portreli ekranlarda (Divan, Hüküm, Son sözler, İdam) portre ve ad üstte kalır; yönerge, not ve verilen hüküm ekranın altına, arka plandaki meydanın üstüne iner. Ekran dolarsa yazılar portrenin hemen altından akar. Oyuncunun adı portre resminin altındaki boş kartuşa, ortalanmış olarak yazılır; bilinen rolü ve notu portrenin altında bir şeritte durur. Kartuşa rol değil ad yazılır: rolü bilinmeyen oyuncu Ahali resmiyle görünür, kartuştaki rol adı yanıltıcı olurdu; ekrandaki asıl bilgi divandaki kişinin kim olduğudur.

**Ana menü ve oda arama**

- Dikey menüde altı rol Boğaz kıyısında ateş başında oturur. Üstte oyun adı, altta kitap simgesiyle açılan Nasıl oynanır, Oyna ve dişli simgesiyle açılan Ayarlar bulunur. Menüde yazı alanı yoktur.
- Oyuncu adını Oyna ekranında girer. Burada oda kurabilir, aynı ağdaki odaları görebilir veya IP adresiyle katılabilir. Yakındaki oda araması bu ekrandan çıkınca durur.
- Lobi aynı adla gelen oyuncuları adlarının sonuna sayı ekleyerek ayırır. Oda sahibi her katılımcıya ayrı bir dönüş bileti gönderir. Oyun sırasında aynı cihazdaki oyuncu, son oda adresi ve lobideki adıyla döndüğünde bu bilet denetlenir. Bilet geçerliyse bağlantı yenilenir, rol ve seçimler korunur. Diğer oyuncuların biletleri gönderilmez.
- Ayarlar ekranı desteklenen dili (Türkçe) gösterir. Aşama sesi, müzik (aç/kapa ve Kısık, Orta, Yüksek seviyesi), titreşim ve ekranın açık kalması tercihleri telefona kaydedilir. Künye düğmesi müziğin ve yazı tiplerinin kaynaklarını gösterir. Oyuncu kayıtlı adını, son oda adresini ve dönüş biletini buradan silebilir.
- Sabah ve günlükteki bildirimler olay türünün simgesiyle gösterilir. Özel bilgi ve simgesi yalnızca ilgili oyuncuya iletilir. Oyun sonu arka planı Kasaba, Kumpas, Yamyam veya beraberlik sonucuna göre belirlenir.

**Ekran düzeni (oyun boyunca aynı)**
- Üst şerit güneş veya dolunay simgesi, aşamanın adı, kalan süre ve süre çubuğunu gösterir. Alt sekmelerin simgeleri ve adları birlikte görünür. Eylem ve sekme düğmeleri, altın süslemenin altında kalan mavi alanın içine yerleşir.
- Ortada kaydırılan içerik: önce ne yapılacağını söyleyen tek, büyük bir yönerge; altında oyuncu ızgarası.
- Altta, başparmağın eriştiği yerde, sabit **eylem çubuğu**: aşamanın asıl düğmesi ("Geceyi onayla", "Oyumu geri çek", "Suçlu" / "Masum", "Yeni oyun") ve role özgü gündüz eylemi (Ağa'nın açıklaması, Kadı'nın zindan seçimi). Kaydırmadan hep görünür.
- En altta **sekmeler**: Kasaba (oyun), Rolüm, Günlük, Roller. Aşama değişince Kasaba sekmesine dönülür.
- Ekran telefonun güvenli alanına sığar: çentik, kamera deliği ve alttaki ev çubuğu bölgeleri boş kalır.

**Oyuncu ızgarası**
- Bütün aşamalarda seçim aynı biçimde yapılır: oyuncunun portresine dokunulur (gece hedefi, divan oyu, Kadı'nın zindan seçimi). Seçilen portrenin altın çerçevesi ve altında "seçimin" yazısı görünür. Kadı'nın zindan seçimi parmaklıkla işaretlenir. Oy verirken yeniden dokununca oy geri alınır.
- Seçilemeyen oyuncular soluk görünür. Oylamada her karonun köşesinde aldığı oy sayısı yazar. Divandaki oyuncu kızıl çerçevelidir; ölüler sepya ve çapraz hançerle gösterilir.
- Altı oyuncu üç sütunda, daha kalabalık odalar dört sütunda gösterilir. Satırlar, yönergeden ve eylem çubuğundan kalan alana göre boyutlanır. Uzun metinler için sayfa kaydırılabilir.

**Gizlilik (yüz yüze oyun için)**
- Rol kartı kapalı durur; **basılı tutulduğu sürece** açılır, parmak kalkınca kapanır. Yanındakiler göremez. Oyunun ilk ekranı Rolüm sekmesidir.
- Kumpas arkadaşları, Kanlı'nın hedefi gibi gizli bilgiler de kartın içindedir.

**Oyuncu notları**
- Bir oyuncunun portresine uzun basınca (seçim yokken dokununca da) not penceresi açılır: "Şüpheli", "Güvenilir", "Kumpas olabilir", "Yalan söylüyor" ya da söylediği rol ("Hekim?").
- Not portrenin üstündeki şeritte görünür. Yalnızca o telefonda tutulur. Lobiye dönünce veya odadan çıkınca temizlenir.

**Onay ve geri tuşu**
- Geri alınamayan işlemler onay ister: Ağa'nın kimliğini açıklaması, odadan ya da oyundan çıkmak.
- Android geri tuşu: açık pencereyi kapatır, sonra Kasaba sekmesine döner, oyunda ve lobide çıkış onayı sorar, menüde uygulamayı kapatır.

**Lobi**
- Oyuncular iki sütunda; "Oyunu başlat" (oda sahibinde) ve "Odadan çık" altta sabit. Oyuncu yetmezse başlat düğmesinde kaç kişi daha gerektiği yazar.

**Yazı tipleri**
- Büyük başlıklarda **El Messiri Bold**, gövde metninde **Alegreya**, dar oyuncu ızgarasındaki adlarda Unity'nin yerleşik yazı tipi kullanılır. OFL metinleri yazı tipleriyle birlikte saklanır.

**Sesler**
- Aşama sesleri yalnız **oda sahibinin telefonunda** çalar: yüz yüze oyunda tek telefon anlatıcı olur, on telefon aynı anda ses çıkarmaz. Oyun başı ve sabah çan, gece gong, oylama iki davul vuruşu, divan davul gümbürtüsü, idam davul ve derin gong, oyun sonu çan dizisi.
- **Dokunma sesi yoktur**: gece kimin kaç kez dokunduğu duyulursa rolü ele verir.
- Ses Ayarlar'dan açılıp kapatılır. Oda sahibi lobiden ve Günlük sekmesinden de değiştirebilir. Tercih telefonda saklanır.
- Yedi kayıt `Assets/Resources/Sesler/` klasöründedir. Bir dosya eksikse o aşamada önceki kodla üretilen ses kullanılır. Titreşim her telefonda ayrı yönetilir.

**Müzik**
- Menüde "Muzip" çalar: Nihavend makamında, kıvrak Sofyan usulünde şen ve muzip bir kanun ve bendir parçası (ihanet oyununa göz kırpar, ama arka planda kalır). Gündüz (sabah, tartışma, oylama, divan, hüküm, idam) kanun, gece bendirle Düyek usulü çalar. Oyun sonunda müzik susar, oyun sonu çanları duyulur. Oryantalist "egzotik" parçalar yerine Osmanlı ve Türk makam müziğinin gerçek sazları ve usulleri seçildi. Cızırtılı eski plak kayıtları kullanılmaz.
- Menüde (Ana menü, Oyna, Ayarlar) her telefon kendi müziğini çalar. Lobide ve oyunda müzik yalnız **oda sahibinin telefonunda** çalar: aşama seslerinde olduğu gibi tek telefon odayı doldurur.
- Parça değişince eski parça kısılarak kaybolur, yenisi yükselerek gelir. Aşama sesi çalarken müzik kısa süre kısılır.
- Muzip 37 saniyelik kesintisiz bir döngüdür: sonu başa bağlanır, yankı kuyruğu başa katlanır. Kanun kaydı 44 saniyedir; tekrarlar arasında 6 saniye sessizlik bırakılır. Düyek döngüsü arasız tekrar eder.
- Müzik Ayarlar'dan açılıp kapatılır, Kısık, Orta veya Yüksek seviye seçilir. Oda sahibi lobiden ve Günlük sekmesinden de değiştirebilir.
- Kayıtlar `Assets/Resources/Muzik/` klasöründedir. `Muzip.wav` Fitne&Fesat için bestelendi; Freesound'taki gerçek kanun notaları (Barış Bozkurt, CompMusic, CC0) ve bendir vuruşlarıyla (Eren Ergen, CC0) `Araclar/MenuMuzigi/` programıyla üretilir. Öteki ikisi Wikimedia Commons'tandır: `Kanun.ogg` ("Turkish Kanun Sample", Ariel Qassis, CC BY-SA 2.5, künye zorunlu) ve `Duyek.ogg` ("Düyek (60 bpm)", Anomyq, CC0). Künye Ayarlar > Künye ekranındadır.

**Açılış**
- Açılışta yaklaşık 1,7 saniye boyunca Mysterious Cengaver Studios kartı ve "SUNAR" yazısı görünür. Kart doğrudan ana menüye geçer. Dokunarak atlanabilir.

**Reklam**
- Ağ: Google AdMob. Yer: lobi, ekranın üstünde, güvenli alanın hemen altında 320×50 şerit; lobi içeriği şeridin altına kayar. Oyun ekranlarında (gece, tartışma, oylama, yargılama) reklam yoktur.
- Oyun sonunda tam ekran reklam gösterilmez (karar: Claude, 24 Aralık). Oyun sonu, grubun bir sonraki oyunu konuştuğu andır ve oda sahibi "Yeni oyun" dediğinde herkes lobiye döner; orada şerit zaten görünür. Gerçek telefon denemelerinden ve AdMob gelirinden sonra yeniden değerlendirilebilir. Bunun için hazır bir denetim vardır (`EndOfGameAds`: kesinleşmiş sonuçta, oyun başına en fazla bir kez).
- Oyun reklama bağlı değildir: internet yoksa, onay verilmezse ya da reklam gelmezse yer ayrılmaz, hiçbir şey beklenmez.
- Açılıştan sonra, gerekiyorsa (Avrupa) Google'ın onay penceresi gösterilir; Ayarlar'daki "Reklam gizlilik seçenekleri" düğmesiyle sonradan değiştirilebilir.
- Windows denemesinde reklam yoktur. Şimdilik Google'ın deneme kimlikleri kullanılır; gerçek kimlikler AdMob hesabı açılınca yazılır (`ProjectSetup.cs`, `Ads.cs`).
- **İlk mağaza sürümü (1.0.0) reklamsız çıkar** (yapımcının 31 Aralık kararı: deneme kimlikleriyle "Test Ad" görünür, gelir olmaz, Apple geri çevirebilir). `Ads.Enabled` false: reklam kitaplığı başlatılmaz, onay ve izleme (ATT) penceresi açılmaz, iOS Info.plist'e izleme izni metni yazılmaz. AdMob hesabı açılıp gerçek kimlikler yazılınca `Ads.Enabled` true yapılır; o sürümde App Store gizlilik beyanı ve gizlilik sayfası reklam verilerini sayar.

## 14. Oda ayarları

Yapımcının 24 Aralık isteği: süreler, roller ve bazı kurallar oyunun içinden ayarlanabilsin.

- **Oyun modu** (yapımcının 24 Aralık isteği): Normal ya da Basit. Ayrıntı aşağıda, "Basit mod".
- Lobide herkes ayarların özetini görür (oyun modu, süre önayarı, tartışma ve gece süresi, açık rol ya da katil sayısı, kuralların değişip değişmediği). "Oda ayarları" penceresini oda sahibi değiştirir; ötekiler yalnız görür ve değişiklikleri anında izler.
- Ayarlar yalnız lobide değişir; oyun başlarken o anki ayarlar kullanılır. Oda sahibinin telefonunda saklanır, bir sonraki odada da geçerlidir. "Varsayılanlara dön" hepsini Klasik önayara ve varsayılan kurallara döndürür.
- **Süreler:** Hızlı, Klasik (varsayılan) ve Rahat önayarları (5. bölüm) ya da her aşama için – / + ile tek tek. Tek tek değişince önayar "Özel" görünür. Sınırlar: tanışma 10–180, gece 15–120, sabah 5–20, tartışma 15–300, oylama 15–120, savunma 10–60, hüküm 10–45, son sözler 3–30, idam 3–10 sn.
- **Roller (Normal mod):** 12 özel rol tek tek kapatılabilir: Ağa, Kadı, Kabadayı, Hekim, Gözcü, Çengi (Kasaba), Zorba, Müfteri (Kumpas), Derviş, Yamyam, Kanlı, Maskara (Tarafsız). Subaşı her oyunda bulunur; Ahali ve Fedai boş kalan yerleri doldurur, kapatılamaz. Taraf sayıları 8. bölümdeki tablodan gelir; açık tarafsız rol sayısı tarafsız yerinden azsa kalan yerler Kasaba'ya geçer. Zorba kapalıysa Kumpas'ın saldırganı Fedai'dir.
- **Kurallar:** bir günde en çok yargılama (1–3), açıklanmış Ağa'nın oy gücü (2–3), Kadı'nın infaz hakkı (1–3), Kabadayı'nın saldırı hakkı (1–3), Hekim'in kendini koruma hakkı (0–2), beraberlik için kimse ölmeden geçen tur (2–5).
- Oda ayarları (oyun modu dahil) ile oyuncunun dönüş bileti ağ protokolü 8 ile birlikte iletilir. Eski sürümler bu odalara katılamaz.

**Basit mod**

Yeni oyuncular ve kısa oyunlar için: yalnız Ahali ve katiller.
- Roller: katiller Fedai'dir (Kumpas), geri kalan herkes Ahali'dir (Kasaba). Subaşı, öteki özel roller ve tarafsızlar çıkmaz.
- Katil sayısı oda sahibinin ayarıdır. "Otomatik"te 8. bölümdeki tablonun Kumpas sayısıdır: 3–5 kişide 1, 6–9 kişide 2, 10–15 kişide 3. Elle 1–4 seçilebilir. Katiller hiçbir zaman oyuncuların yarısına ulaşmaz: 3–4 kişide en çok 1, 5–6 kişide en çok 2, 7–8 kişide en çok 3.
- Gece: katiller birbirini tanır ve birbirlerinin seçimini öneri olarak görür. Zorba olmadığı için hedefi kıdemli Fedai belirler ve saldırıyı o yapar; kıdemli Fedai ölürse sıradaki geçer. Ahali'ye de aynı gece ekranı ve onay düğmesi gösterilir; kimin katil olduğu telefon hareketlerinden anlaşılmaz.
- Gündüz, yargılama, süreler ve kazanma koşulları Normal modla aynıdır: katillerin hepsi ölünce Kasaba, Ahali'nin hepsi ölünce Kumpas kazanır; kimse ölmeden geçen tur sınırında oyun berabere biter.
- Basit modda yalnız "bir günde en çok yargılama" ve "beraberlik" kuralları gösterilir; öteki kurallar özel rollerle ilgilidir.
