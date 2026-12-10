using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// What happens between two men who are not in reach of each other: the throw that crosses the distance, and
/// the weapon that lies on the ground between them (docs/GDD.md §4, §5 and §7).
/// </summary>
public class ThrowAndPickupRuleTests
{
    /// <summary>A star that flies 700; the thrower is of the range class, so his hand is full.</summary>
    private static ThrownWeapon Star { get; } = ThrownWeapon.Shuriken();

    /// <summary>A throw loses its aim over the distance it crosses.</summary>
    /// <remarks>
    /// The rule is written on <see cref="CombatTuning.ThrowFalloffAtMaxRange"/>; docs/GDD.md does not state it.
    /// </remarks>
    [Fact]
    public void AThrowThatLandsUpCloseMissesFromAfar()
    {
        Assert.IsType<ProjectileHit>(FirstThrow(distance: 0.2 * Star.Range));
        Assert.IsType<ProjectileMissed>(FirstThrow(distance: Star.Range));

        static BattleEvent FirstThrow(double distance)
        {
            var battle = new Battle(
                Throw(TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)),
                new FixedRandom(0.45),
                new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(500 + distance, 200)));

            RuleFixtures.StepUntil(battle, b => b.Events.Any(IsArrival));
            return battle.Events.First(IsArrival);
        }
    }

    /// <summary>§5: a throw in the air finds nobody if the man got out of its range before it arrived.</summary>
    [Fact]
    public void AThrowMissesAManWhoGotOutOfItsRange()
    {
        Assert.IsType<ProjectileHit>(ThrowAtAManWhoEndsUpAt(690));
        Assert.IsType<ProjectileMissed>(ThrowAtAManWhoEndsUpAt(710));

        static BattleEvent ThrowAtAManWhoEndsUpAt(double distance)
        {
            var ground = new PlacedGround(new ArenaPoint(1000, 200), new ArenaPoint(1600, 200));
            var battle = new Battle(
                Throw(TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)),
                new FixedRandom(0),
                ground);

            RuleFixtures.StepUntil(battle, b => b.Events.OfType<ProjectileLaunched>().Any());
            ground.Place(0, new ArenaPoint(1600 - distance, 200));
            RuleFixtures.StepUntil(battle, b => b.Events.Any(IsArrival));
            return battle.Events.First(IsArrival);
        }
    }

    /// <summary>
    /// §5: a throw hits a fleeing man only if it arrives before he leaves the field, however near the exit is.
    /// </summary>
    [Fact]
    public void AThrowMissesAManWhoHasLeftTheField()
    {
        WarriorId gone = new(1);
        var setup = new BattleSetup(
            [
                TestBuilders.Warrior(1, "Gone", health: 4000, aggression: 0, weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(2, "First blood", health: 4000, aggression: 100, weapon: RuleFixtures.Blade()),
            ],
            [
                TestBuilders.Warrior(
                    101, "Thrower", aggression: 0, weapon: RuleFixtures.Raised, thrown: Star, klass: WarriorClass.Kyudo),
                TestBuilders.Warrior(102, "Bled", health: 4000, weapon: RuleFixtures.Raised),
            ])
        {
            Tuning = RuleFixtures.OneRule,
        };

        // He stands one step from the exit, and well inside the star's range when he is through it.
        var battle = new Battle(
            setup,
            new FixedRandom(0),
            new PlacedGround(
                new ArenaPoint(5 - setup.Tuning.ExitMargin, 0),
                new ArenaPoint(1000, 400),
                new ArenaPoint(605 - setup.Tuning.ExitMargin, 0),
                new ArenaPoint(1060, 400)));

        RuleFixtures.StepUntil(battle, b => b.Events.OfType<ProjectileLaunched>().Any());
        Assert.Equal(gone, battle.Events.OfType<ProjectileLaunched>().First().Defender);
        Assert.True(battle.CommandRetreat());

        RuleFixtures.StepUntil(battle, b => b.Events.Any(IsArrival));
        Assert.False(battle.IsFinished);
        Assert.Equal(CombatState.Escaped, battle.SnapshotOf(gone).State);
        Assert.IsType<ProjectileMissed>(battle.Events.First(IsArrival));
        Assert.Equal(4000, battle.SnapshotOf(gone).Health);
    }

    private static bool IsArrival(BattleEvent e) => e is ProjectileHit or ProjectileMissed;

    private static BattleSetup Throw(Warrior target) => new(
        [target],
        [
            TestBuilders.Warrior(
                101, "Thrower", weapon: RuleFixtures.Raised, thrown: Star, klass: WarriorClass.Kyudo),
        ])
    {
        Tuning = RuleFixtures.OneRule,
    };

    /// <summary>§7: a man who has lost an arm walks past a two-handed weapon on the ground.</summary>
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void AOneArmedManLeavesATwoHander(bool oneArmed, bool twoHanded, bool takesIt)
    {
        // The enemy's blow on his plate costs the enemy his weapon, and it falls at the feet of a man with
        // empty hands; the owner is too far from it to take it back.
        Armor plate = Armor.Uniform("Test plate", new ArmorPiece("Test piece", 0, 1.0, Weight: 0));
        Warrior unarmed = TestBuilders.Warrior(1, health: 4000, aggression: 0, weapon: Weapon.Fists(), armor: plate);
        if (oneArmed)
        {
            unarmed.AddDisability(BodyPart.OffArm);
        }

        var setup = new BattleSetup(
            [unarmed],
            [
                TestBuilders.Warrior(
                    101, health: 4000, aggression: 100, weapon: RuleFixtures.Blade() with { TwoHanded = twoHanded }),
            ])
        {
            Tuning = RuleFixtures.OneRule with { BaseDisarmChance = 1, WeaponDropDistance = 30 },
        };

        var battle = new Battle(
            setup, new FixedRandom(0), new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(560, 200)));

        RuleFixtures.StepUntil(battle, b => b.Events.OfType<WeaponDropped>().Any());
        RuleFixtures.StepTo(battle, battle.ElapsedSeconds + 3);

        Assert.Equal(
            takesIt, battle.Events.OfType<WeaponPickedUp>().Any(e => e.Warrior == new WarriorId(1)));
    }
}
