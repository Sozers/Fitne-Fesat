# Ana menü müziği: "Muzip"

`Assets/Resources/Muzik/Muzip.wav` bu programla üretilir. Nihavend makamında, kıvrak Sofyan usulünde, 104 vuruşluk, 16 ölçülük (36,9 sn) kesintisiz bir döngüdür. Ezgi `Program.cs` içinde nota adlarıyla yazılıdır.

Sesler gerçek kayıtlardır (ikisi de Freesound, CC0):

- Kanunun bütün notaları tek tek: [Barış Bozkurt, CompMusic](https://freesound.org/people/barisbozkurt/sounds/211133/)
- Bendir düm ve tek vuruşları, çalan Eren Ergen: [CompMusic](https://freesound.org/people/barisbozkurt/sounds/140291/)

`notalar.tsv` kanun kaydındaki her notanın başlangıcını ve ölçülmüş perdesini tutar; program her notayı tam perdesine getirir.

Yeniden üretmek için:

1. İki kaydı indirip `kanun_kromatik.wav` ve `bendir_dum_tek.wav` adlarıyla WAV olarak bir klasöre koyun. `notalar.tsv` dosyasını da aynı klasöre kopyalayın.
2. `dotnet run -c Release -- <klasör> <çıktı.wav> 104 5` (son iki değer tempo ve rastgelelik tohumu).
3. Çıkan `<çıktı>_mono.wav` dosyasını `Assets/Resources/Muzik/Muzip.wav` yapın.
