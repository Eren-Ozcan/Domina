using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests;

/// <summary>A blow met on the guard is told, for either side, and never as a blow that did nothing.</summary>
public class FightLogTests
{
    private static readonly WarriorId _kenji = new(1);
    private static readonly WarriorId _headman = new(101);

    private static FightLine? Tell(BattleEvent happening) => FightLog.Tell(
        happening,
        new Dictionary<WarriorId, string> { [_kenji] = "Kenji", [_headman] = "Headman" },
        new HashSet<WarriorId> { _kenji });

    [Fact]
    public void ABlowOnOurMansGuardIsToldAsHisOwn()
    {
        FightLine line = Tell(new AttackBlocked(1, _headman, _kenji, 4))!.Value;

        Assert.Equal("Kenji takes a blow on his guard.", line.Text);
        Assert.Equal(FightVoice.Ours, line.Voice);
        Assert.False(line.Lost);
    }

    /// <summary>It is why a blow of ours did little, though a blow that lands on him is not told.</summary>
    [Fact]
    public void ABlowOnTheOtherSidesGuardIsToldQuietly()
    {
        FightLine line = Tell(new AttackBlocked(1, _kenji, _headman, 4))!.Value;

        Assert.Equal($"{Names.Enemy("Headman")} takes a blow on his guard.", line.Text);
        Assert.Equal(FightVoice.Quiet, line.Voice);
        Assert.Null(Tell(new AttackLanded(1, _kenji, _headman, 4, 50)));
    }

    /// <summary>Counted man by man, and apart from the blows that came past the guard.</summary>
    [Fact]
    public void BlowsOnTheGuardAreCountedInOneLine()
    {
        FightTelling telling = new(room: 4);
        foreach (BattleEvent happening in new BattleEvent[]
        {
            new AttackBlocked(1, _headman, _kenji, 4),
            new AttackLanded(2, _headman, _kenji, 12, 60),
            new AttackBlocked(3, _kenji, _headman, 4),
            new AttackBlocked(4, _headman, _kenji, 4),
            new AttackBlocked(5, _headman, _kenji, 4),
        })
        {
            telling.Tell(Tell(happening)!.Value);
        }

        Assert.Equal(
            [
                "Kenji takes 3 blows on his guard.",
                "Kenji takes a blow and does not step back.",
                $"{Names.Enemy("Headman")} takes a blow on his guard.",
            ],
            telling.Lines.Select(line => line.Text));
    }
}
