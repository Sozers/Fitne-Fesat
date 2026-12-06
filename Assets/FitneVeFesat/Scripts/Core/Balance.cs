using System;

namespace FitneFesat.Core
{
    // Denge ayarları: TASARIM.md 10. bölüm. Bütün değerler tek yerde tutulur.
    [Serializable]
    public class Balance
    {
        public int MinPlayers = 6;
        public int MaxPlayers = 15;

        public int AgaVotePower = 2;
        public int KadiExecutions = 2;
        public int KabadayiShots = 2;
        public int HekimSelfHeals = 1;
        public int NoDeathRoundsForDraw = 3;

        // Döngü (TASARIM.md 5. bölüm)
        public float FirstDaySeconds = 60f;
        public float NightSeconds = 45f;
        public float MorningSeconds = 10f;
        public float DiscussionSeconds = 110f;
        public float VotingSeconds = 45f;
        public float DefenseSeconds = 25f;
        public float JudgementSeconds = 20f;
        public float LastWordsSeconds = 15f;
        public float ExecutionSeconds = 6f;

        // Beraatten sonra oylama kalan süresiyle sürer, ama en az bu kadar.
        public float VotingResumeMinSeconds = 10f;
        public int MaxTrialsPerDay = 3;
    }

    public static class Questions
    {
        // Müneccim'in hazır soruları. Yanıt her zaman bir oyuncu; son soruda ayrıca Masum/Şüpheli.
        public static readonly string[] All =
        {
            "Seni kim öldürdü sence?",
            "En çok kimden şüpheleniyordun?",
            "Kime güveniyordun?",
            "Öldüğün gece ne öğrendin?"
        };

        public static bool WantsVerdict(int questionIndex)
        {
            return questionIndex == 3;
        }
    }
}
