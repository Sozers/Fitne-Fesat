using FitneFesat.Core;

namespace FitneFesat.Game
{
    // Tek kişilik ders. Kayıtlı örnek hamleleri kurallar motoruna uygular.
    // Oda, oyuncu kaydı, süre veya ağ bağlantısı oluşturmaz.
    internal sealed class PracticeRound
    {
        const int Me = 0, Fedai = 1, Villager = 2, Leader = 3, Witness = 4, Victim = 5;
        readonly Core.Game game = Core.Game.CreateWithRoles(
            new[] { "Sen", "Ali", "Gevher", "Hasan", "Leyla", "Osman" },
            new[] { Role.Subasi, Role.Fedai, Role.Ahali, Role.Zorba, Role.Gozcu, Role.Ahali }, 1);

        public PlayerView View => game.BuildView(Me);
        public Phase Phase => game.Phase;
        public bool Finished { get; private set; }
        public int Defendant { get; private set; } = -1;
        public const int First = Fedai, Second = Villager;

        public bool Advance(int choice = -1)
        {
            if (Finished) return false;
            switch (Phase)
            {
                case Phase.Discussion when game.IsFirstDay:
                    game.EndFirstDay();
                    break;
                case Phase.Night:
                    if (!Candidate(choice) || !game.SetNightTarget(Me, choice)) return false;
                    game.Confirm(Me);
                    game.SetNightTarget(Leader, Victim);
                    game.ResolveNight();
                    break;
                case Phase.Morning:
                    game.BeginDiscussion();
                    game.BeginVoting();
                    // Beş kişi hayatta. İki adayın da ikişer oyu var.
                    game.Vote(Fedai, Villager);
                    game.Vote(Leader, Villager);
                    game.Vote(Villager, Fedai);
                    game.Vote(Witness, Fedai);
                    break;
                case Phase.Voting:
                    if (!Candidate(choice) || !game.Vote(Me, choice)) return false;
                    Defendant = game.Accused;
                    break;
                case Phase.Defense:
                    game.BeginJudgement();
                    break;
                case Phase.Judgement:
                    if ((choice != 0 && choice != 1) || !game.Judge(Me, choice)) return false;
                    game.Judge(Leader, 0);
                    game.Judge(Witness, 1);
                    // Dördüncü seçmen çekimser. Ders ilk hükümde sona erer.
                    game.ResolveJudgement();
                    if (game.Phase == Phase.LastWords) game.EndLastWords();
                    Finished = true;
                    break;
                default:
                    return false;
            }
            return true;
        }

        static bool Candidate(int id) => id == First || id == Second;
    }
}
