using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// A fight whose key was pressed, fought again from the seconds it was pressed at. The promise protected is
/// the move journal's: <b>the seed and the presses are the whole fight</b>, to the tick and the blow.
/// </summary>
/// <remarks>
/// The key falls between two steps. The replay used to be asked for its press inside the next one, a tick
/// late and after some of the men had moved, and a press refused before first blood waited there and pulled
/// the party out as the blood was drawn. Runs on both resolvers: <c>tests/Domina.Game.Tests</c> links this file.
/// </remarks>
public class ScriptedRetreatTests
{
    private const int Seeds = 200;

    private static BattleSetup Bout() => new(
        [TestBuilders.Warrior(1, health: 300), TestBuilders.Warrior(2, health: 300, weapon: Weapon.Yari())],
        [TestBuilders.Warrior(101, health: 300), TestBuilders.Warrior(102, health: 300, weapon: Weapon.Tetsubo())]);

    /// <summary>Steps the fight as the arena does, pressing the key after each step the rule names.</summary>
    private static Battle Watch(ulong seed, Func<Battle, int, bool> presses, BattleSetup? setup = null)
    {
        var battle = new Battle(setup ?? Bout(), new SeededRandom(seed));
        int steps = 0;
        do
        {
            if (presses(battle, steps++))
            {
                battle.CommandRetreat();
            }
        }
        while (battle.Step());

        return battle;
    }

    private static Battle Replay(ulong seed, IEnumerable<double> seconds)
    {
        var battle = new Battle(Bout() with { RetreatPolicy = new ScriptedRetreat(seconds) }, new SeededRandom(seed));
        battle.Run();
        return battle;
    }

    /// <summary>The seconds as the journal's file keeps them: three places.</summary>
    private static IEnumerable<double> Written(BattleResult result) =>
        result.RetreatPresses.Select(t => Math.Round(t, 3));

    private static void SameFight(ulong seed, Battle watched, Battle again)
    {
        Assert.True(watched.Result!.Outcome == again.Result!.Outcome, $"seed {seed}: the outcome parted");
        Assert.True(
            watched.Result.Summaries.SequenceEqual(again.Result.Summaries),
            $"seed {seed}: the men's books parted");
        Assert.True(watched.Events.SequenceEqual(again.Events), $"seed {seed}: the streams parted");
        Assert.Equal(watched.Result.RetreatPresses, again.Result.RetreatPresses);
        Assert.Equal(watched.RefusedRetreatPresses, again.RefusedRetreatPresses);
    }

    /// <summary>The key on the very step first blood is drawn: the earliest press that is accepted.</summary>
    [Fact]
    public void APressAtFirstBloodReplaysToTheBlow()
    {
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            bool pressed = false;
            Battle watched = Watch(seed, (b, _) => b.ContactMade && !pressed && (pressed = true));

            Assert.True(pressed);
            SameFight(seed, watched, Replay(seed, Written(watched.Result!)));
        }
    }

    /// <summary>A press later in the fight, at a second that differs from seed to seed.</summary>
    [Fact]
    public void APressInTheMiddleReplaysToTheBlow()
    {
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            int at = 60 + (int)(seed * 7 % 240);
            Battle watched = Watch(seed, (_, step) => step == at);

            SameFight(seed, watched, Replay(seed, Written(watched.Result!)));
        }
    }

    /// <summary>
    /// An impatient player: refused before the fight begins and twice more on the way in, then heard. The
    /// refused presses are refused again and pull nobody out.
    /// </summary>
    [Fact]
    public void RefusedPressesAreRefusedAgain()
    {
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            int contact = -1;
            Battle watched = Watch(seed, (b, step) =>
            {
                if (b.ContactMade && contact < 0)
                {
                    contact = step;
                }

                return step is 0 or 5 or 6 || (contact >= 0 && step == contact + 30);
            });

            Assert.True(watched.RefusedRetreatPresses >= 3);
            SameFight(seed, watched, Replay(seed, Written(watched.Result!)));
        }
    }

    /// <summary>The script keeps no cursor, so one setup can be fought twice — the stall report does.</summary>
    [Fact]
    public void OneScriptServesTwoFights()
    {
        bool pressed = false;
        Battle watched = Watch(3, (b, _) => b.ContactMade && !pressed && (pressed = true));
        BattleSetup setup = Bout() with { RetreatPolicy = new ScriptedRetreat(Written(watched.Result!)) };

        var first = new Battle(setup, new SeededRandom(3));
        var second = new Battle(setup, new SeededRandom(3));
        first.Run();
        second.Run();

        SameFight(3, watched, first);
        SameFight(3, watched, second);
    }

    /// <summary>
    /// A press after the end used to call the survivors off a field nobody contests any more, and to write
    /// itself into the books of a fight that was already settled.
    /// </summary>
    [Fact]
    public void APressAfterTheEndIsNotAnOrder()
    {
        int won = 0;
        for (ulong seed = 0; seed < 20; seed++)
        {
            Battle battle = Watch(seed, (_, _) => false);
            Assert.True(battle.IsFinished);
            won += battle.Snapshots().Any(s => s.Team == Battle.PlayerTeam && s.IsActive) ? 1 : 0;

            int events = battle.Events.Count;
            Assert.False(battle.CommandRetreat());
            Assert.Equal(events, battle.Events.Count);
            Assert.Empty(battle.RetreatPresses);
        }

        Assert.True(won > 0, "no seed left a man standing for the order to reach");
    }
}
