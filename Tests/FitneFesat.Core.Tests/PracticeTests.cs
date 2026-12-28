using System.Linq;
using FitneFesat.Core;
using FitneFesat.Game;
using NUnit.Framework;

namespace FitneFesat.Tests
{
    public class PracticeTests
    {
        [Test]
        public void ExampleUsesRealRulesAndStopsAtFirstVerdict(
            [Values(1, 2)] int investigate, [Values(1, 2)] int vote, [Values(0, 1)] int guilty)
        {
            var lesson = new PracticeRound();
            Assert.That(lesson.View.myRole, Is.EqualTo((int)Role.Subasi));
            Assert.That(lesson.View.players.Skip(1).All(p => p.role == ""), Is.True);
            Assert.That(lesson.Advance(), Is.True);
            Assert.That(lesson.Phase, Is.EqualTo(Phase.Night));
            Assert.That(lesson.Advance(0), Is.False);
            Assert.That(lesson.Advance(investigate), Is.True);
            Assert.That(lesson.Phase, Is.EqualTo(Phase.Morning));
            Assert.That(lesson.View.morningPrivate.Single().kind,
                Is.EqualTo(investigate == 1 ? NoticeKind.Suspicious : NoticeKind.Innocent));
            Assert.That(lesson.View.players.Single(p => !p.alive).name, Is.EqualTo("Osman"));
            lesson.Advance();
            Assert.That(lesson.View.votesNeeded, Is.EqualTo(3));
            Assert.That(lesson.View.players.Count(p => p.votes == 2), Is.EqualTo(2));
            Assert.That(lesson.Advance(5), Is.False);
            lesson.Advance(vote);
            Assert.That(lesson.Phase, Is.EqualTo(Phase.Defense));
            Assert.That(lesson.View.accused, Is.EqualTo(vote));
            lesson.Advance();
            Assert.That(lesson.View.canJudge, Is.True);
            Assert.That(lesson.Advance(3), Is.False);
            lesson.Advance(guilty);
            Assert.That(lesson.Finished, Is.True);
            Assert.That(lesson.Defendant, Is.EqualTo(vote));
            Assert.That(lesson.View.players[vote].role, Is.EqualTo(guilty == 0 ? "" : vote == 1 ? "Fedai" : "Ahali"));
            Assert.That(lesson.View.dayNotice, Is.Not.Empty);
            Assert.That(lesson.Advance(), Is.False);
            Assert.That(new PracticeRound().Phase, Is.EqualTo(Phase.Discussion));
        }
    }
}
