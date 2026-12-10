using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// A match our men yielded is filed as a withdrawal, because they are out of it alive (docs/GDD.md §5). The
/// words must not follow the file: nobody was pulled out.
/// </summary>
public class YieldTextTests
{
    private static WarriorBattleSummary Man(int id, int team, CombatState state) =>
        new(new WarriorId(id), $"Man{id}", team, state, 10, 0, 0, 0, 0, 0, 0, false);

    private static BattleResult Ended(BattleOutcome outcome, params CombatState[] ours) => new(
        outcome,
        15.24,
        [
            .. ours.Select((state, i) => Man(i + 1, Battle.PlayerTeam, state)),
            Man(101, Battle.EnemyTeam, CombatState.Idle),
        ]);

    [Theory]
    [InlineData("YIELDED", CombatState.Yielded, CombatState.Yielded)]
    [InlineData("YIELDED", CombatState.Yielded, CombatState.Dead)]
    [InlineData("WITHDREW", CombatState.Escaped, CombatState.Escaped)]
    [InlineData("WITHDREW", CombatState.Escaped, CombatState.Yielded)]
    public void TheStatusLineSaysWhichItWas(string word, CombatState first, CombatState second)
    {
        BattleResult result = Ended(BattleOutcome.PlayerWithdrawal, first, second);

        Assert.Equal($"seed 52  ·  15.2 s  ·  {word}", HudModel.DescribeStatus(52, 15.24, result));
    }

    /// <summary>A man of theirs on his knees, or one of ours in a bout that was won, is not our yield.</summary>
    [Fact]
    public void AWonBoutIsAVictoryWhoeverKnelt()
    {
        BattleResult result = Ended(BattleOutcome.PlayerVictory, CombatState.Yielded, CombatState.Idle);

        Assert.Equal("VICTORY", HudModel.DescribeOutcome(result));
    }

    [Fact]
    public void TheStreamClosesOnTheYieldAndNotOnAPullOut()
    {
        BattleEnded ended = new(15.24, BattleOutcome.PlayerWithdrawal);

        string withdrew = FightLog.Tell(ended, new Dictionary<WarriorId, string>(), new HashSet<WarriorId>())!.Value.Text;
        string yielded = FightLog.Tell(
            ended, new Dictionary<WarriorId, string>(), new HashSet<WarriorId>(), sideYielded: true)!.Value.Text;

        Assert.Equal("Your men are off the field.", withdrew);
        Assert.Equal("Your side has yielded. The bout is theirs.", yielded);
    }
}
