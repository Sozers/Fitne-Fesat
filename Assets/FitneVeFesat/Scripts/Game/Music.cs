using UnityEngine;

namespace FitneFesat.Game
{
    // Arka plan müziği (TASARIM.md 13. bölüm, Müzik):
    // - Menüde "Muzip" (Nihavend, kanun ve bendir), gündüz kanun, gece bendirle Düyek usulü çalar.
    //   Oyun sonunda müzik susar.
    // - Oyun sırasında ve lobide yalnız oda sahibinin telefonunda çalar; aşama sesleri gibi
    //   tek telefon odayı doldurur, on telefon aynı parçayı kaymış çalmaz.
    // - Parça değişince eski parça kısılarak kaybolur, yenisi yükselerek gelir.
    // - Aşama sesi çalarken müzik kısa süre kısılır.
    // Kayıtlar Resources/Muzik altındadır; künye Ayarlar > Künye ekranındadır.
    public enum MusicTrack { None, Menu, Day, Night }

    public sealed class Music : MonoBehaviour
    {
        const string PrefOn = "muzik_acik";
        const string PrefLevel = "muzik_seviyesi";
        const float FadeSeconds = 1.5f;
        const float DuckLevel = 0.35f;

        // Muzip ve Düyek döngü olarak hazırlandı; arasız çalar. Kanun kaydı kısa (44 sn); her tekrarın
        // arasında kısa bir sessizlik bırakılır, kulak yorulmaz.
        static readonly string[] Files = { null, "Muzip", "Kanun", "Duyek" };
        static readonly float[] Gaps = { 0f, 0f, 6f, 0f };

        public static readonly string[] LevelNames = { "Kısık", "Orta", "Yüksek" };
        static readonly float[] LevelVolumes = { 0.15f, 0.3f, 0.5f };

        static Music instance;

        AudioSource current, fading;
        string currentFile;
        float gap;
        float restartAt = -1f;
        float duckUntil;
        MusicTrack wanted;

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefOn, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefOn, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // 0 kısık, 1 orta, 2 yüksek.
        public static int Level
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PrefLevel, 1), 0, LevelVolumes.Length - 1);
            set
            {
                PlayerPrefs.SetInt(PrefLevel, Mathf.Clamp(value, 0, LevelVolumes.Length - 1));
                PlayerPrefs.Save();
            }
        }

        public static void Init(GameObject owner)
        {
            if (instance == null) instance = owner.AddComponent<Music>();
        }

        // Her karede çağrılabilir: istenen parça aynıysa hiçbir şey değişmez.
        public static void Want(MusicTrack track)
        {
            if (instance != null) instance.wanted = track;
        }

        // Aşama sesi çalarken müziği kısar.
        public static void Duck(float seconds)
        {
            if (instance != null) instance.duckUntil = Mathf.Max(instance.duckUntil, Time.unscaledTime + seconds);
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void Awake()
        {
            current = NewSource();
            fading = NewSource();
        }

        void Update()
        {
            var track = Enabled ? wanted : MusicTrack.None;
            string file = Files[(int)track];

            // Parça değişince eski parça kısılır, yenisi baştan başlar.
            if (file != currentFile)
            {
                var old = current;
                current = fading;
                fading = old;
                currentFile = file;
                gap = Gaps[(int)track];
                restartAt = -1f;
                current.Stop();
                current.clip = file == null ? null : Resources.Load<AudioClip>("Muzik/" + file);
                current.loop = gap <= 0f;
                current.volume = 0f;
                if (current.clip != null) current.Play();
            }

            // Aralıklı tekrar: kayıt bitince bekle, sonra baştan çal.
            if (current.clip != null && !current.loop && !current.isPlaying)
            {
                if (restartAt < 0f) restartAt = Time.unscaledTime + gap;
                else if (Time.unscaledTime >= restartAt)
                {
                    restartAt = -1f;
                    current.Play();
                }
            }

            // Ses seviyesi: parça değişiminde yavaş, aşama sesinde hızlı kısılır.
            float full = LevelVolumes[Level];
            bool ducked = Time.unscaledTime < duckUntil;
            float target = current.clip != null ? full * (ducked ? DuckLevel : 1f) : 0f;
            float dt = Time.unscaledDeltaTime;
            current.volume = Mathf.MoveTowards(current.volume, target, full / (ducked ? 0.3f : FadeSeconds) * dt);
            if (fading.isPlaying)
            {
                fading.volume = Mathf.MoveTowards(fading.volume, 0f, full / FadeSeconds * dt);
                if (fading.volume <= 0f)
                {
                    fading.Stop();
                    fading.clip = null;
                }
            }
        }
    }
}
