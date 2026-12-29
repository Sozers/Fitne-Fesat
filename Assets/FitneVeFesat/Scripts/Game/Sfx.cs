using System;
using System.Collections.Generic;
using FitneFesat.Core;
using UnityEngine;

namespace FitneFesat.Game
{
    // Oyunun sesleri (TASARIM.md 13. bölüm):
    // - Aşama sesleri yalnız oda sahibinin telefonunda çalar; yüz yüze oyunda tek telefon anlatıcı olur,
    //   on telefon aynı anda ses çıkarmaz.
    // - Dokunma sesi yoktur: gece kimin kaç kez dokunduğu duyulursa rolü ele verir.
    // Resources/Sesler altındaki kayıtlar eksikse eski seslere dönülür.
    public static class Sfx
    {
        public enum Cue { GameStart, Night, Morning, Voting, Trial, Execution, GameOver }

        const int Rate = 44100;
        const string PrefKey = "ses_acik";

        static AudioSource source;
        static readonly Dictionary<Cue, AudioClip> clips = new Dictionary<Cue, AudioClip>();

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, PlayerPrefs.GetInt("ses", 1)) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value && source != null) source.Stop();
            }
        }

        public static void Init(GameObject owner)
        {
            if (source != null) return;
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.75f;
        }

        // Aşama değişince hangi ses çalacak (yoksa null).
        public static Cue? CueFor(int phase, int round)
        {
            switch ((Phase)phase)
            {
                case Phase.Discussion: return round == 1 ? Cue.GameStart : (Cue?)null;
                case Phase.Night: return Cue.Night;
                case Phase.Morning: return Cue.Morning;
                case Phase.Voting: return Cue.Voting;
                case Phase.Defense: return Cue.Trial;
                case Phase.Execution: return Cue.Execution;
                case Phase.GameOver: return Cue.GameOver;
                default: return null;
            }
        }

        public static void Play(Cue cue)
        {
            if (source == null || !Enabled) return;
            var clip = Clip(cue);
            Music.Duck(clip.length + 0.5f);
            source.PlayOneShot(clip);
        }

        static AudioClip Clip(Cue cue)
        {
            if (clips.TryGetValue(cue, out var c)) return c;
            c = Resources.Load<AudioClip>("Sesler/" + cue) ?? Synthesize(cue);
            clips[cue] = c;
            return c;
        }

        // ------------------------------------------------------------ Kodla üretilen sesler

        static AudioClip Synthesize(Cue cue)
        {
            switch (cue)
            {
                case Cue.Night: return Make("Gece", 3.2f, Gong(110f, 1.3f));
                case Cue.Morning: return Make("Sabah", 1.6f, Chimes(new[] { 880f, 1108f, 1320f }, 0.16f));
                case Cue.GameStart: return Make("Baslangic", 1.9f, Chimes(new[] { 660f, 880f, 1108f, 1320f }, 0.14f));
                case Cue.Voting: return Make("Oylama", 0.9f, Drums(new[] { 0f, 0.28f }, 1f));
                case Cue.Trial: return Make("Divan", 1.4f, Drums(new[] { 0f, 0.16f, 0.3f, 0.42f, 0.52f, 0.61f, 0.69f }, 0.6f));
                case Cue.Execution: return Make("Idam", 2.6f, t => Drums(new[] { 0f }, 1.3f)(t) + 0.6f * Gong(55f, 1.6f)(t));
                default: return Make("Son", 2.8f, Chimes(new[] { 440f, 554f, 660f, 880f }, 0.22f));
            }
        }

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                data[i] = wave(i / (float)Rate);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            // Tepe 0,8'e indirilir; sonunda yumuşak kapanış.
            float gain = 0.8f / peak;
            for (int i = 0; i < n; i++)
            {
                float tail = Mathf.Clamp01((n - i) / (Rate * 0.05f));
                data[i] *= gain * tail;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        const float TwoPi = Mathf.PI * 2f;

        static float Attack(float t, float seconds = 0.008f)
        {
            return Mathf.Clamp01(t / seconds);
        }

        // Derin gong: temel ton ve uyumsuz üst tonlar, ağır sönüm, hafif titreşim.
        static Func<float, float> Gong(float f, float decay)
        {
            return t =>
            {
                float env = Attack(t, 0.012f) * Mathf.Exp(-t * decay);
                float wob = 0.25f * Mathf.Sin(TwoPi * 0.6f * t);
                return env * (0.6f * Mathf.Sin(TwoPi * f * t + wob)
                              + 0.3f * Mathf.Sin(TwoPi * f * 2.01f * t)
                              + 0.18f * Mathf.Sin(TwoPi * f * 2.76f * t) * Mathf.Exp(-t * 2f)
                              + 0.1f * Mathf.Sin(TwoPi * f * 4.1f * t) * Mathf.Exp(-t * 4f));
            };
        }

        // Ardışık çan sesleri.
        static Func<float, float> Chimes(float[] notes, float gap)
        {
            return t =>
            {
                float s = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float u = t - k * gap;
                    if (u < 0f) break;
                    float env = Attack(u, 0.004f) * Mathf.Exp(-u * 3.2f);
                    s += env * (Mathf.Sin(TwoPi * notes[k] * u) + 0.35f * Mathf.Sin(TwoPi * notes[k] * 2.76f * u) * Mathf.Exp(-u * 6f));
                }
                return s * 0.6f;
            };
        }

        // Davul vuruşları: perdesi düşen alçak ton ve kısa gürültü.
        static Func<float, float> Drums(float[] hits, float strength)
        {
            return t =>
            {
                float s = 0f;
                foreach (float h in hits)
                {
                    float u = t - h;
                    if (u < 0f) continue;
                    float pitch = 62f + 70f * Mathf.Exp(-u * 28f);
                    s += strength * Mathf.Exp(-u * 11f) * Mathf.Sin(TwoPi * pitch * u);
                    s += strength * 0.25f * Mathf.Exp(-u * 45f) * Noise(t);
                }
                return s;
            };
        }

        // Tekrarlanabilir gürültü (zaman üzerinden karıştırma).
        static float Noise(float t)
        {
            int i = (int)(t * Rate);
            unchecked
            {
                uint x = (uint)i * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return (x / (float)uint.MaxValue) * 2f - 1f;
            }
        }
    }
}
