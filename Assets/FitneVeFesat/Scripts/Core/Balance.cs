using System;

namespace FitneFesat.Core
{
    // Denge ayarları: TASARIM.md 10. bölüm. Bütün değerler tek yerde tutulur.
    [Serializable]
    public class Balance
    {
        // En az 3 kişiyle oyun kurulabilir; 6 ve üstü önerilir. Daha az kişiyle lobi uyarır.
        public int MinPlayers = 3;
        public int RecommendedPlayers = 6;
        public int MaxPlayers = 15;

        public int AgaVotePower = 2;
        public int KadiExecutions = 2;
        public int KabadayiShots = 2;
        public int HekimSelfHeals = 1;
        public int NoDeathRoundsForDraw = 3;

        // Döngü (TASARIM.md 5. bölüm). Varsayılanlar "Klasik" önayarıdır; oda sahibi lobide
        // değiştirebilir (RoomSettings.ApplyTo).
        public float FirstDaySeconds = 30f;
        public float NightSeconds = 35f;
        public float MorningSeconds = 8f;
        public float DiscussionSeconds = 45f;
        public float VotingSeconds = 30f;
        public float DefenseSeconds = 20f;
        public float JudgementSeconds = 20f;
        public float LastWordsSeconds = 7f;
        public float ExecutionSeconds = 5f;

        // Beraatten sonra oylama kalan süresiyle sürer, ama en az bu kadar.
        public float VotingResumeMinSeconds = 10f;
        public int MaxTrialsPerDay = 3;
    }
}
