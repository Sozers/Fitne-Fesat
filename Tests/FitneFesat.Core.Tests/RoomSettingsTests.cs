using System;
using System.Collections.Generic;
using System.Linq;
using FitneFesat.Core;
using NUnit.Framework;

namespace FitneFesat.Core.Tests
{
    // Oda ayarları: süre önayarları, rol açma/kapama ve kurallar (TASARIM.md 5. ve 14. bölüm).
    public class RoomSettingsTests
    {
        [Test]
        public void VarsayilanKlasikOnayaridir()
        {
            var s = RoomSettings.Default();
            Assert.AreEqual(RoomSettings.DefaultPreset, s.PresetIndex());
            Assert.AreEqual("Klasik", s.PresetName());
            Assert.AreEqual(45, s.Seconds(RoomSettings.Timer.Tartisma));
            Assert.AreEqual(30, s.Seconds(RoomSettings.Timer.Oylama));
            Assert.AreEqual(RoomSettings.OptionalRoles.Length, s.OptionalOnCount);
            Assert.IsTrue(s.RulesAreDefault);

            // Denge ayarlarının varsayılanı da Klasik önayarla aynı.
            var fresh = new Balance();
            var applied = new Balance();
            s.ApplyTo(applied);
            Assert.AreEqual(fresh.DiscussionSeconds, applied.DiscussionSeconds);
            Assert.AreEqual(fresh.NightSeconds, applied.NightSeconds);
            Assert.AreEqual(fresh.FirstDaySeconds, applied.FirstDaySeconds);
            Assert.AreEqual(fresh.KadiExecutions, applied.KadiExecutions);
            Assert.AreEqual(fresh.MaxTrialsPerDay, applied.MaxTrialsPerDay);
        }

        [Test]
        public void SureDegisinceOzelOlurVeSinirlardaKalir()
        {
            var s = RoomSettings.Default();
            s.StepSeconds(RoomSettings.Timer.Tartisma, 1);
            Assert.AreEqual(60, s.Seconds(RoomSettings.Timer.Tartisma));
            Assert.AreEqual(-1, s.PresetIndex());
            Assert.AreEqual("Özel", s.PresetName());

            for (int i = 0; i < 100; i++) s.StepSeconds(RoomSettings.Timer.Gece, -1);
            Assert.AreEqual(15, s.Seconds(RoomSettings.Timer.Gece));
            Assert.IsFalse(s.CanStep(RoomSettings.Timer.Gece, -1));

            s.UsePreset(0);
            Assert.AreEqual("Hızlı", s.PresetName());
        }

        [Test]
        public void AyarlarDengeyeYazilir()
        {
            var s = RoomSettings.Default();
            s.UsePreset(2);
            s.StepRule(RoomSettings.Rule.KadiInfaz, 1);
            s.StepRule(RoomSettings.Rule.Yargilama, -1);
            var b = new Balance();
            s.ApplyTo(b);
            Assert.AreEqual(90f, b.DiscussionSeconds);
            Assert.AreEqual(3, b.KadiExecutions);
            Assert.AreEqual(2, b.MaxTrialsPerDay);

            var g = Game.Create(Enumerable.Range(1, 8).Select(i => "O" + i).ToList(), 7, b, s);
            foreach (var p in g.Players.Where(p => p.Role == Role.Kadi)) Assert.AreEqual(3, p.Executions);
            Assert.AreEqual(2, g.TrialsLeft);
        }

        [Test]
        public void BozukAyarVarsayilanaDonerTasanDegerKirpilir()
        {
            var s = new RoomSettings { seconds = new[] { 1, 2 }, rules = null, offRoles = null };
            var clean = s.Sanitized();
            Assert.AreEqual(RoomSettings.DefaultPreset, clean.PresetIndex());
            Assert.IsTrue(clean.RulesAreDefault);
            Assert.AreEqual(RoomSettings.OptionalRoles.Length, clean.OptionalOnCount);

            var wild = RoomSettings.Default();
            wild.seconds[(int)RoomSettings.Timer.Tartisma] = 9999;
            wild.rules[(int)RoomSettings.Rule.AgaOyu] = 50;
            wild.offRoles.Add((int)Role.Subasi);   // Subaşı kapatılamaz.
            var fixedUp = wild.Sanitized();
            Assert.AreEqual(300, fixedUp.Seconds(RoomSettings.Timer.Tartisma));
            Assert.AreEqual(3, fixedUp.Value(RoomSettings.Rule.AgaOyu));
            Assert.IsTrue(fixedUp.IsOn(Role.Subasi));
        }

        [Test]
        public void KapaliRollerHicCikmaz()
        {
            var s = RoomSettings.Default();
            foreach (var r in new[] { Role.Aga, Role.Cengi, Role.Zorba, Role.Yamyam, Role.Maskara }) s.SetOn(r, false);
            var rng = new Random(3);
            for (int players = 3; players <= 15; players++)
            {
                Distribution.TryGetCounts(players, out _, out int kumpas, out int tarafsiz);
                for (int n = 0; n < 200; n++)
                {
                    var roles = Distribution.Draw(players, rng, s);
                    Assert.AreEqual(players, roles.Count);
                    Assert.IsFalse(roles.Any(r => !s.IsOn(r)), string.Join(",", roles));
                    Assert.AreEqual(1, roles.Count(r => r == Role.Subasi));
                    Assert.AreEqual(kumpas, roles.Count(r => RoleInfo.FactionOf(r) == Faction.Kumpas));
                    Assert.AreEqual(tarafsiz, roles.Count(r => RoleInfo.FactionOf(r) == Faction.Tarafsiz));
                    Assert.IsTrue(roles.Contains(Role.Fedai));   // Zorba kapalıyken saldırgan hep Fedai.
                }
            }
        }

        [Test]
        public void KapaliTarafsizlarinYeriKasabayaGecer()
        {
            var s = RoomSettings.Default();
            foreach (var r in new[] { Role.Dervis, Role.Yamyam, Role.Kanli }) s.SetOn(r, false);
            foreach (var r in new[] { Role.Aga, Role.Kadi, Role.Kabadayi, Role.Hekim, Role.Gozcu, Role.Cengi, Role.Mufteri })
                s.SetOn(r, false);
            var rng = new Random(5);
            for (int n = 0; n < 100; n++)
            {
                var roles = Distribution.Draw(15, rng, s);   // 15 kişi: 10 Kasaba, 3 Kumpas, 2 Tarafsız
                Assert.AreEqual(1, roles.Count(r => r == Role.Maskara));
                Assert.AreEqual(11, roles.Count(r => RoleInfo.FactionOf(r) == Faction.Kasaba));
                Assert.AreEqual(10, roles.Count(r => r == Role.Ahali));
                Assert.IsTrue(roles.Where(r => RoleInfo.FactionOf(r) == Faction.Kumpas).All(r => r == Role.Zorba || r == Role.Fedai));
            }

            s.SetOn(Role.Maskara, false);
            var none = Distribution.Draw(13, rng, s);
            Assert.AreEqual(0, none.Count(r => RoleInfo.FactionOf(r) == Faction.Tarafsiz));
            Assert.AreEqual(10, none.Count(r => RoleInfo.FactionOf(r) == Faction.Kasaba));
        }

        [Test]
        public void BasitModdaYalnizAhaliVeKatilVar()
        {
            var s = RoomSettings.Default();
            s.mode = (int)RoomSettings.Mode.Basit;
            var rng = new Random(9);
            for (int players = 3; players <= 15; players++)
            {
                var roles = Distribution.Draw(players, rng, s);
                int expected = players >= 10 ? 3 : players >= 6 ? 2 : 1;
                Assert.AreEqual(players, roles.Count);
                Assert.AreEqual(expected, roles.Count(r => r == Role.Fedai), players + " kişi");
                Assert.AreEqual(players - expected, roles.Count(r => r == Role.Ahali), players + " kişi");
            }
        }

        [Test]
        public void BasitModdaKatilSayisiAyarlanirAmaYariyaUlasmaz()
        {
            var s = RoomSettings.Default();
            s.mode = (int)RoomSettings.Mode.Basit;
            s.StepKillers(1);
            Assert.AreEqual(1, s.killers);
            Assert.AreEqual(1, Distribution.Draw(12, new Random(1), s).Count(r => r == Role.Fedai));
            for (int i = 0; i < 10; i++) s.StepKillers(1);
            Assert.AreEqual(RoomSettings.MaxKillers, s.killers);
            Assert.AreEqual(4, Distribution.SimpleKillers(15, s.killers));
            Assert.AreEqual(2, Distribution.SimpleKillers(6, s.killers));
            Assert.AreEqual(3, Distribution.SimpleKillers(8, s.killers));
            Assert.AreEqual(1, Distribution.SimpleKillers(3, s.killers));
            Assert.AreEqual(1, Distribution.SimpleKillers(4, s.killers));
            Assert.AreEqual(2, Distribution.SimpleKillers(5, s.killers));
            Assert.AreEqual(3, Distribution.SimpleKillers(7, s.killers));
            Assert.AreEqual("Otomatik", RoomSettings.Default().KillersText());

            var bad = new RoomSettings { mode = 7, killers = 99 }.Sanitized();
            Assert.IsFalse(bad.IsSimple);
            Assert.AreEqual(RoomSettings.MaxKillers, bad.killers);
        }

        [Test]
        public void BasitModdaYalnizYargilamaVeBeraberlikKurallariGosterilir()
        {
            var shown = Enum.GetValues(typeof(RoomSettings.Rule)).Cast<RoomSettings.Rule>()
                .Where(r => RoomSettings.RuleApplies(r, true)).ToList();
            CollectionAssert.AreEquivalent(new[] { RoomSettings.Rule.Yargilama, RoomSettings.Rule.Beraberlik }, shown);
            Assert.AreEqual(6, Enum.GetValues(typeof(RoomSettings.Rule)).Cast<RoomSettings.Rule>().Count(r => RoomSettings.RuleApplies(r, false)));
        }

        // Basit modda her grup büyüklüğü için 20 tam oyun: oyun biter, kazanan Kasaba ya da Kumpas
        // (ya da beraberlik), roller yalnız Ahali ve Fedai.
        [Test]
        public void BasitModdaOyunlarSonaErer([Range(3, 15)] int count)
        {
            var s = RoomSettings.Default();
            s.mode = (int)RoomSettings.Mode.Basit;
            var names = Enumerable.Range(1, count).Select(i => "Kişi " + i).ToList();
            for (int seed = 0; seed < 20; seed++)
            {
                var game = Game.Create(names, seed, new Balance(), s);
                Assert.IsTrue(game.Players.All(p => p.Role == Role.Ahali || p.Role == Role.Fedai));
                var rng = new Random(seed * 31 + count);
                int steps = 2000;
                while (game.Phase != Phase.GameOver && steps-- > 0) RoundTests.Step(game, rng);
                Assert.AreEqual(Phase.GameOver, game.Phase, count + " kişi, deneme " + seed);
                Assert.IsTrue(game.Result == Outcome.Town || game.Result == Outcome.Plot || game.Result == Outcome.Draw,
                    count + " kişi, deneme " + seed + ": " + game.Result);
            }
        }

        [Test]
        public void TumRollerKapaliykenOyunKurulabilir()
        {
            var s = RoomSettings.Default();
            foreach (var r in RoomSettings.OptionalRoles) s.SetOn(r, false);
            var g = Game.Create(Enumerable.Range(1, 15).Select(i => "O" + i).ToList(), 11, new Balance(), s);
            Assert.AreEqual(1, g.Players.Count(p => p.Role == Role.Subasi));
            Assert.AreEqual(3, g.Players.Count(p => p.Role == Role.Fedai));
            Assert.AreEqual(11, g.Players.Count(p => p.Role == Role.Ahali));
        }
    }
}
