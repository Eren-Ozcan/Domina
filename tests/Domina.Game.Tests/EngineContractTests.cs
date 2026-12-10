using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;

namespace Domina.Game.Tests;

/// <summary>
/// What the callers of a fight count on, read on the engine's fight. The core pins these through
/// <c>CoreFightRunner</c>; the journal's replay of the engine's fight is in <see cref="PlayedFightTests"/>.
/// </summary>
public class EngineContractTests
{
    private static BattleSetup Bout() => new(
        [TestBuilders.Warrior(1, health: 300), TestBuilders.Warrior(2, health: 300, weapon: Weapon.Yari())],
        [TestBuilders.Warrior(101, health: 300), TestBuilders.Warrior(102, health: 300, weapon: Weapon.Tetsubo())]);

    /// <summary>The stream comes back on the result when it is asked for, and only then.</summary>
    [Fact]
    public void TheStreamComesBackOnTheResultOnlyWhenItWasAskedFor()
    {
        BattleResult collected = RunnerUnderTest.Instance.Fight(Bout(), new SeededRandom(17));
        BattleResult silent = RunnerUnderTest.Instance.Fight(
            Bout() with { CollectEvents = false },
            new SeededRandom(17));

        Assert.IsType<BattleStarted>(collected.Events[0]);
        Assert.Empty(silent.Events);
    }

    /// <summary>
    /// The seconds the player pressed at come back on the result, and <see cref="ScriptedRetreat"/> pulls the
    /// party out of the same fight again from them.
    /// </summary>
    /// <remarks>
    /// The two are the same fight to the blow; <see cref="ScriptedRetreatTests"/> holds them to that. Here it is
    /// the promise a caller reads: the second on the result, and the press on that second again.
    /// </remarks>
    [Fact]
    public void APressIsWrittenDownAndPullsThePartyOutAgain()
    {
        for (ulong seed = 1; seed <= 40; seed++)
        {
            var watched = new Battle(Bout(), new SeededRandom(seed));
            while (watched.Step() && !watched.ContactMade)
            {
            }

            double pressedAt = watched.ElapsedSeconds;
            Assert.True(watched.CommandRetreat());
            BattleResult seen = watched.Run();
            Assert.Equal([pressedAt], seen.RetreatPresses);

            var replay = new Battle(
                Bout() with { RetreatPolicy = new ScriptedRetreat(seen.RetreatPresses) },
                new SeededRandom(seed));
            BattleResult again = replay.Run();

            Assert.Equal(seen.Outcome, again.Outcome);
            Assert.Equal(pressedAt, replay.Events.OfType<RetreatCommanded>().First().AtSeconds);
        }
    }
}
