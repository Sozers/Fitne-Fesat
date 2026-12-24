using System;
using System.Linq;
using NUnit.Framework;

namespace FitneFesat.Core.Tests
{
    // Yalnızca test projesinde çalışır. Kural motoruna, telefonun sunduğu seçimlerden giriş verir.
    public class RoundTests
    {
        [Test]
        public void Tam_turlarda_gizli_bilgiler_ve_sonuclar_tutarli([Range(6, 15)] int count)
        {
            var names = Enumerable.Range(1, count).Select(i => $"Kişi {i}").ToArray();
            for (int seed = 0; seed < 30; seed++)
            {
                var game = Game.Create(names, seed);
                var random = new Random(seed * 100 + count);
                string scenario = $"{count} kişi, deneme {seed}";
                int maxRounds = (count + 1) * game.Balance.NoDeathRoundsForDraw;
                int maxSteps = maxRounds * (6 + 3 * game.Balance.MaxTrialsPerDay);
                while (game.Phase != Phase.GameOver && maxSteps-- > 0)
                {
                    foreach (var player in game.Players)
                    {
                        var view = game.BuildView(player.Id);
                        if (view.over || view.winners.Count != 0 || view.finalRoles.Count != 0 ||
                            view.outcome != Outcome.Pending || view.myRole != (int)player.Role)
                            Assert.Fail($"Erken sonuç veya yanlış rol, {scenario}");
                        foreach (var entry in view.players)
                        {
                            var other = game.P(entry.id);
                            bool visible = player.Id == entry.id || !other.Alive || other.Revealed ||
                                           (player.IsKumpas && other.IsKumpas);
                            if (entry.role != (visible ? RoleInfo.Name(other.Role) : ""))
                                Assert.Fail($"Rol görünürlüğü yanlış, {scenario}, {game.Phase}");
                        }
                        if (!player.Alive && (view.canJudge || view.canJail || view.canReveal ||
                            view.voteOptions.Count > 0 || view.options.Count > 0))
                            Assert.Fail($"Ölen oyuncuya seçim sunuldu, {scenario}");
                    }
                    Step(game, random);
                }

                Assert.AreEqual(Phase.GameOver, game.Phase, scenario);
                Assert.AreNotEqual(Outcome.Pending, game.Result, scenario);
                var expected = game.Winners.Select(i => names[i]).ToList();
                foreach (var player in game.Players)
                {
                    var end = game.BuildView(player.Id);
                    Assert.True(end.over, scenario);
                    Assert.AreEqual(game.Result, end.outcome, scenario);
                    Assert.AreEqual(count, end.finalRoles.Count, scenario);
                    CollectionAssert.AreEqual(expected, end.winners, scenario);
                }
            }
        }

        internal static void Step(Game game, Random rng)
        {
            switch (game.Phase)
            {
                case Phase.Discussion:
                    if (game.IsFirstDay) { game.EndFirstDay(); return; }
                    foreach (var player in game.Players)
                    {
                        var view = game.BuildView(player.Id);
                        if (view.canJail && view.jailOptions.Count > 0)
                            game.SetJail(player.Id, view.jailOptions[rng.Next(view.jailOptions.Count)]);
                        if (view.canReveal && rng.Next(2) == 0) game.RevealAga(player.Id);
                    }
                    game.BeginVoting();
                    break;

                case Phase.Night:
                    foreach (var player in game.Players.Where(p => p.Alive))
                    {
                        var view = game.BuildView(player.Id);
                        if (view.options.Count > 0)
                            Assert.True(game.SetNightTarget(player.Id, view.options[rng.Next(view.options.Count)]));
                        if (view.promptMode == PromptModes.Claim)
                            Assert.True(game.SetClaim(player.Id, rng.Next(view.choices2.Count)));
                        if (view.promptMode == PromptModes.Execute)
                            game.SetExecute(player.Id, rng.Next(2) == 1);
                        Assert.True(game.Confirm(player.Id));
                    }
                    Assert.True(game.NightReady());
                    game.ResolveNight();
                    break;

                case Phase.Morning: game.BeginDiscussion(); break;
                case Phase.Voting:
                    var alive = game.Players.Where(p => p.Alive).ToList();
                    var accused = alive[rng.Next(alive.Count)];
                    foreach (var voter in alive)
                    {
                        if (game.Phase != Phase.Voting) break;
                        if (voter != accused && rng.Next(4) != 0) Assert.True(game.Vote(voter.Id, accused.Id));
                    }
                    if (game.Phase == Phase.Voting) game.ResolveVoting();
                    break;

                case Phase.Defense: game.BeginJudgement(); break;
                case Phase.Judgement:
                    foreach (var voter in game.Players.Where(p => p.Alive && p.Id != game.Accused))
                        Assert.True(game.Judge(voter.Id, rng.Next(-1, 2)));
                    game.ResolveJudgement();
                    break;
                case Phase.LastWords: game.EndLastWords(); break;
                case Phase.Execution: game.EndExecution(); break;
                default: Assert.Fail("Beklenmeyen aşama " + game.Phase); break;
            }
        }
    }
}
