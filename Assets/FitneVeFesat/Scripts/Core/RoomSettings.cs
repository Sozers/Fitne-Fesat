using System;
using System.Collections.Generic;
using System.Linq;

namespace FitneFesat.Core
{
    // Oda sahibinin lobide değiştirebildiği ayarlar: aşama süreleri, oyunda çıkabilecek roller ve bazı kurallar.
    // TASARIM.md 5. ve 14. bölüm. Oda sahibinin telefonunda saklanır, lobide herkese gösterilir.
    [Serializable]
    public class RoomSettings
    {
        // ------------------------------------------------------------ Oyun modu

        // Normal: bütün roller. Basit: yalnız Ahali ve katiller (Fedai); özel rol, Subaşı ve tarafsız yok.
        public enum Mode { Normal, Basit }

        public static readonly string[] ModeNames = { "Normal", "Basit" };
        public static readonly string[] ModeHints =
        {
            "Bütün roller: Kasaba'nın özel rolleri, Kumpas ve tarafsızlar.",
            "Yalnız Ahali ve katiller. Katiller (Fedai) her gece birini öldürür; Ahali gündüz tartışıp oylamayla katilleri bulmaya çalışır. Yeni oyuncular için.",
        };

        public int mode;
        // Basit modda katil sayısı; 0: oyuncu sayısına göre (6–9 kişide 2, 10–15 kişide 3).
        public int killers;
        public const int MaxKillers = 4;

        public bool IsSimple => mode == (int)Mode.Basit;

        public void StepKillers(int dir) => killers = Math.Max(0, Math.Min(MaxKillers, killers + dir));

        public bool CanStepKillers(int dir) => dir > 0 ? killers < MaxKillers : killers > 0;

        public string KillersText() => killers == 0 ? "Otomatik" : killers.ToString();

        // ------------------------------------------------------------ Süreler

        public enum Timer { Tanisma, Gece, Sabah, Tartisma, Oylama, Savunma, Hukum, SonSozler, Idam }

        public static readonly string[] TimerNames =
            { "1. gün tanışma", "Gece", "Sabah haberleri", "Tartışma", "Oylama", "Savunma", "Hüküm", "Son sözler", "İdam" };
        static readonly int[] TimerMin = { 10, 15, 5, 15, 15, 10, 10, 3, 3 };
        static readonly int[] TimerMax = { 180, 120, 20, 300, 120, 60, 45, 30, 10 };
        static readonly int[] TimerStep = { 5, 5, 1, 15, 5, 5, 5, 1, 1 };

        // Önayarlar. "Klasik", türün yerleşik çevrim içi oyunlarındaki sürelere göre seçildi
        // (tartışma 45, oylama 30, savunma 20, hüküm 20 sn; gece yarım dakikayı biraz geçer).
        // Yüz yüze oynandığı için ilk gün rolü öğrenmeye ve tanışmaya yetecek kadar uzundur.
        public static readonly string[] PresetNames = { "Hızlı", "Klasik", "Rahat" };
        static readonly int[][] Presets =
        {
            //          Tanışma Gece Sabah Tartışma Oylama Savunma Hüküm SonSöz İdam
            new[] { 20, 25, 6, 30, 20, 15, 15, 5, 4 },
            new[] { 30, 35, 8, 45, 30, 20, 20, 7, 5 },
            new[] { 60, 45, 10, 90, 45, 25, 20, 10, 6 },
        };
        public const int DefaultPreset = 1;

        public int[] seconds = (int[])Presets[DefaultPreset].Clone();

        public int Seconds(Timer t) => seconds[(int)t];

        public void SetSeconds(Timer t, int value)
        {
            int i = (int)t;
            seconds[i] = Math.Max(TimerMin[i], Math.Min(TimerMax[i], value));
        }

        // Süreyi bir adım artırır ya da azaltır (dir: +1 / -1).
        public void StepSeconds(Timer t, int dir) => SetSeconds(t, Seconds(t) + dir * TimerStep[(int)t]);

        public bool CanStep(Timer t, int dir)
        {
            int i = (int)t;
            return dir > 0 ? seconds[i] < TimerMax[i] : seconds[i] > TimerMin[i];
        }

        public void UsePreset(int preset) => seconds = (int[])Presets[preset].Clone();

        // Süreler bir önayarla birebir aynıysa onun sırası, değilse -1 (Özel).
        public int PresetIndex()
        {
            for (int p = 0; p < Presets.Length; p++)
                if (Presets[p].SequenceEqual(seconds)) return p;
            return -1;
        }

        public string PresetName()
        {
            int p = PresetIndex();
            return p >= 0 ? PresetNames[p] : "Özel";
        }

        // ------------------------------------------------------------ Roller

        // Kapatılabilen roller. Subaşı ve Ahali (Kasaba) ile Fedai (Kumpas) her zaman çıkabilir:
        // Subaşı her oyunda bulunur, Ahali ve Fedai boş kalan yerleri doldurur.
        public static readonly Role[] OptionalRoles =
        {
            Role.Aga, Role.Kadi, Role.Kabadayi, Role.Hekim, Role.Gozcu, Role.Cengi,
            Role.Zorba, Role.Mufteri,
            Role.Dervis, Role.Yamyam, Role.Kanli, Role.Maskara,
        };

        public static readonly Role[] FixedRoles = { Role.Subasi, Role.Ahali, Role.Fedai };

        public List<int> offRoles = new List<int>();

        public bool IsOn(Role r) => !offRoles.Contains((int)r);

        public void SetOn(Role r, bool on)
        {
            offRoles.Remove((int)r);
            if (!on) offRoles.Add((int)r);
            offRoles.Sort();
        }

        public int OptionalOnCount => OptionalRoles.Count(IsOn);

        // ------------------------------------------------------------ Kurallar

        public enum Rule { Yargilama, AgaOyu, KadiInfaz, KabadayiSaldiri, HekimKendini, Beraberlik }

        public static readonly string[] RuleNames =
        {
            "Bir günde en çok yargılama", "Açıklanmış Ağa'nın oy gücü", "Kadı'nın infaz hakkı",
            "Kabadayı'nın saldırı hakkı", "Hekim'in kendini koruma hakkı", "Beraberlik: kimse ölmeden geçen tur",
        };
        static readonly int[] RuleMin = { 1, 2, 1, 1, 0, 2 };
        static readonly int[] RuleMax = { 3, 3, 3, 3, 2, 5 };
        static readonly int[] RuleDefault = { 3, 2, 2, 2, 1, 3 };

        public int[] rules = (int[])RuleDefault.Clone();

        public int Value(Rule r) => rules[(int)r];

        public void StepRule(Rule r, int dir)
        {
            int i = (int)r;
            rules[i] = Math.Max(RuleMin[i], Math.Min(RuleMax[i], rules[i] + dir));
        }

        public bool CanStep(Rule r, int dir)
        {
            int i = (int)r;
            return dir > 0 ? rules[i] < RuleMax[i] : rules[i] > RuleMin[i];
        }

        public bool RulesAreDefault => rules.SequenceEqual(RuleDefault);

        // Basit modda yalnız yargılama ve beraberlik kuralları geçerlidir (özel rol yok).
        public static bool RuleApplies(Rule r, bool simple) => !simple || r == Rule.Yargilama || r == Rule.Beraberlik;

        // ------------------------------------------------------------ Genel

        public static RoomSettings Default() => new RoomSettings();

        // Ağdan ya da kayıttan gelen ayarı geçerli aralığa çeker; bozuksa varsayılana döner.
        public RoomSettings Sanitized()
        {
            var s = new RoomSettings();
            s.mode = mode == (int)Mode.Basit ? mode : (int)Mode.Normal;
            s.killers = Math.Max(0, Math.Min(MaxKillers, killers));
            if (seconds != null && seconds.Length == s.seconds.Length)
                for (int i = 0; i < seconds.Length; i++) s.SetSeconds((Timer)i, seconds[i]);
            if (rules != null && rules.Length == s.rules.Length)
                for (int i = 0; i < rules.Length; i++)
                    s.rules[i] = Math.Max(RuleMin[i], Math.Min(RuleMax[i], rules[i]));
            if (offRoles != null)
                foreach (var r in OptionalRoles)
                    if (offRoles.Contains((int)r)) s.SetOn(r, false);
            return s;
        }

        public RoomSettings Copy() => Sanitized();

        // Süreleri ve kuralları oyunun denge ayarlarına yazar.
        public void ApplyTo(Balance b)
        {
            b.FirstDaySeconds = Seconds(Timer.Tanisma);
            b.NightSeconds = Seconds(Timer.Gece);
            b.MorningSeconds = Seconds(Timer.Sabah);
            b.DiscussionSeconds = Seconds(Timer.Tartisma);
            b.VotingSeconds = Seconds(Timer.Oylama);
            b.DefenseSeconds = Seconds(Timer.Savunma);
            b.JudgementSeconds = Seconds(Timer.Hukum);
            b.LastWordsSeconds = Seconds(Timer.SonSozler);
            b.ExecutionSeconds = Seconds(Timer.Idam);
            b.VotingResumeMinSeconds = Math.Min(10f, b.VotingSeconds);

            b.MaxTrialsPerDay = Value(Rule.Yargilama);
            b.AgaVotePower = Value(Rule.AgaOyu);
            b.KadiExecutions = Value(Rule.KadiInfaz);
            b.KabadayiShots = Value(Rule.KabadayiSaldiri);
            b.HekimSelfHeals = Value(Rule.HekimKendini);
            b.NoDeathRoundsForDraw = Value(Rule.Beraberlik);
        }
    }
}
