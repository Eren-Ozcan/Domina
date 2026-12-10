using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// The field a fight takes place on, on the engine-free side: the frozen resolver refuses every one but the open
/// field, and the ground knows how to be narrow (docs/engine-bed/2026-12-field-features/).
/// </summary>
/// <remarks>The rules themselves are the engine's fight's and are tested in Domina.Game.Tests.</remarks>
public class FieldFeatureRefusalTests
{
    private static BattleSetup On(FieldFeature field) =>
        new([TestBuilders.Warrior(1)], [TestBuilders.Warrior(101)]) { Field = field };

    [Theory]
    [InlineData(FieldFeature.Fog)]
    [InlineData(FieldFeature.Mud)]
    [InlineData(FieldFeature.Bridge)]
    [InlineData(FieldFeature.Night)]
    [InlineData(FieldFeature.Tate)]
    public void TheFrozenResolverRefusesAField(FieldFeature field)
    {
        var refused = Assert.Throws<ArgumentException>(() => new Battle(On(field), new SeededRandom(1)));
        Assert.Contains(field.ToString(), refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AFightIsOnTheOpenFieldUnlessItSaysOtherwise()
    {
        var setup = new BattleSetup([TestBuilders.Warrior(1)], [TestBuilders.Warrior(101)]);

        Assert.Equal(FieldFeature.Open, setup.Field);
        Assert.NotNull(new Battle(setup, new SeededRandom(1)).Run());
    }

    [Fact]
    public void ANarrowedGroundHoldsMenBetweenItsEdges()
    {
        CombatTuning t = CombatTuning.Default;
        var ground = new SlideArenaSpace(t);
        ground.Begin(1);
        ground.Narrow(200, 220);

        ground.Enter(0, new ArenaPoint(500, 210));
        Assert.Equal(220, ground.Settle(0, new ArenaPoint(505, 260), passing: false).Y);
        Assert.Equal(200, ground.Settle(0, new ArenaPoint(510, 100), passing: false).Y);

        // The next fight on the same ground has its whole depth again.
        ground.Begin(1);
        ground.Enter(0, new ArenaPoint(500, 210));
        Assert.Equal(260, ground.Settle(0, new ArenaPoint(505, 260), passing: false).Y);
    }

    [Fact]
    public void AGroundWithoutEdgesRefusesToBeNarrowed()
    {
        IArenaSpace ground = new KinematicArenaSpace(CombatTuning.Default);
        Assert.Throws<NotSupportedException>(() => ground.Narrow(200, 220));
    }
}
