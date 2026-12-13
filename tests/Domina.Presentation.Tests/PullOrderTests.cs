using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests;

/// <summary>
/// The one order the player has. The screen may not promise a life the rule does not, and an order given
/// to a fight that is over must not reach it.
/// </summary>
public class PullOrderTests
{
    [Fact]
    public void AnOrderAfterTheEndAddsNothingToTheFight()
    {
        Battle fight = new(DemoRoster.Setup(), new SeededRandom(4));
        fight.Run();
        int told = fight.Events.Count;

        Assert.False(HudModel.GivePull(fight));
        Assert.Equal(told, fight.Events.Count);
    }

    [Fact]
    public void AnOrderInTheFightReachesIt()
    {
        Battle fight = new(DemoRoster.Setup(), new SeededRandom(4));

        while (!fight.ContactMade)
        {
            fight.Step();
        }

        Assert.True(HudModel.GivePull(fight));
        fight.Step();
        Assert.Contains(fight.Snapshots(), man => man.RetreatRequested || man.State == CombatState.Retreating);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoLinePromisesThatTheyLive(bool lastNight)
    {
        string said = string.Join(" ", HudModel.PullCosts(lastNight).Select(cost => $"{cost.What} {cost.Clause}"));

        Assert.Contains("can kill him", said, StringComparison.Ordinal);
        Assert.DoesNotContain("they live", said, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("come home", said, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheLastNightLosesTheNightAndNotTheDay()
    {
        Assert.Contains(HudModel.PullCosts(lastNight: true), cost => cost.Label == "THE NIGHT");
        Assert.DoesNotContain(HudModel.PullCosts(lastNight: false), cost => cost.Label == "THE NIGHT");
    }

    /// <summary>The crowd's word on a man who fled is said before the order, and only where it has one.</summary>
    [Fact]
    public void TheCrowdsWordOnWhoFledIsSaidFirst()
    {
        Assert.Contains(
            HudModel.PullCosts(lastNight: false, judged: true),
            cost => cost.Clause.Contains("may still have to die", StringComparison.Ordinal));
        Assert.DoesNotContain(
            HudModel.PullCosts(lastNight: false),
            cost => cost.Clause.Contains("die", StringComparison.Ordinal) && cost.Label == "HONOUR");
    }

    [Fact]
    public void TheLiveLineCountsTheSameMenTheKeyDoes()
    {
        CombatantSnapshot[] men =
        [
            TestSnapshots.Of(1),
            TestSnapshots.Of(2, state: CombatState.AttackWindup, canCancel: false),
            TestSnapshots.Of(3, state: CombatState.Dead, health: 0),
            TestSnapshots.Of(4, state: CombatState.Retreating),
            TestSnapshots.Of(101, Battle.EnemyTeam),
        ];

        Assert.Equal("1 can leave now, 1 after his strike", HudModel.DescribePull(men));
        Assert.Equal("PULL THE PARTY (2) · 1 locked", HudModel.DescribeRetreat(men, contactMade: true).Text);
    }

    [Theory]
    [InlineData(3, 2, "3 can leave now, 2 after their strike")]
    [InlineData(3, 0, "3 can leave now")]
    [InlineData(0, 2, "2 can leave, after their strike")]
    [InlineData(0, 1, "1 can leave, after his strike")]
    public void TheLiveLineSaysWhoCanLeaveAndWhen(int now, int later, string said)
    {
        IEnumerable<CombatantSnapshot> free = Enumerable.Range(1, now).Select(id => TestSnapshots.Of(id));
        IEnumerable<CombatantSnapshot> held = Enumerable.Range(1, later)
            .Select(id => TestSnapshots.Of(50 + id, state: CombatState.AttackWindup, canCancel: false));

        Assert.Equal(said, HudModel.DescribePull([.. free, .. held]));
    }

    [Fact]
    public void SideCountsTheMenWhoGotOutApartFromTheDead()
    {
        CombatantSnapshot[] men =
        [
            TestSnapshots.Of(1, state: CombatState.Escaped),
            TestSnapshots.Of(2, state: CombatState.Dead, health: 0),
            TestSnapshots.Of(101, Battle.EnemyTeam),
        ];

        Assert.Equal("0 of 2 standing, 1 got out", HudModel.DescribeSide(men, ours: true));
        Assert.Equal("1 of 1 standing", HudModel.DescribeSide(men, ours: false));
    }

    [Theory]
    [InlineData("Hana", "Hana")]
    [InlineData("Matsudaira Shimosa-no-Kami", "Matsudaira")]
    [InlineData("Longviewername_of_twenty5", "Longviewer…")]
    public void TheMarkOverHisHeadCarriesAShortName(string name, string mark) =>
        Assert.Equal(mark, HudModel.CallName(name));
}
