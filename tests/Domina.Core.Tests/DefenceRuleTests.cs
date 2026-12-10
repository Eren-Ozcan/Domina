using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// What a defence costs and when it is open: the pool it is paid from, the swing a guard waits for, the stun
/// that is not renewed (docs/GDD.md §5 and §7).
/// </summary>
public class DefenceRuleTests
{
    private static readonly WarriorId _defender = new(1);

    private static PlacedGround FaceToFace() => new(new ArenaPoint(500, 200), new ArenaPoint(560, 200));

    /// <summary>§4 and §5: evading a blow is paid from the pool.</summary>
    [Fact]
    public void AnEvasionIsPaidForInStamina() =>
        Assert.Equal(12, StaminaSpentOn<AttackDodged>(RuleFixtures.Raised, WarriorClass.None), precision: 6);

    /// <summary>§7: a catch costs 16.</summary>
    [Fact]
    public void ACatchIsPaidForInStamina() =>
        Assert.Equal(
            16,
            StaminaSpentOn<AttackCaught>(RuleFixtures.Raised with { CatchSkill = 1.0 }, WarriorClass.Torite),
            precision: 6);

    /// <summary>What the first defence of its kind took out of a man who does nothing else.</summary>
    private static double StaminaSpentOn<TDefence>(Weapon weapon, WarriorClass klass)
        where TDefence : BattleEvent
    {
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, evasion: 100, stamina: 100, weapon: weapon, klass: klass)],
            [TestBuilders.Warrior(101, weapon: RuleFixtures.Blade())])
        {
            Tuning = RuleFixtures.OneRule,
        };

        var battle = new Battle(setup, new FixedRandom(0), FaceToFace());
        RuleFixtures.StepUntil(battle, b => b.Events.OfType<TDefence>().Any());

        return 100 - battle.SnapshotOf(_defender).Stamina;
    }

    /// <summary>
    /// §5, block: the condition is not proximity but a <b>read move</b>. With no blade gathered against him a
    /// man who would always block strikes instead.
    /// </summary>
    [Fact]
    public void AGuardWaitsForASwingToRead()
    {
        Assert.False(RaisesAGuard(enemyAggression: 0), "He took the stance against a man standing idle.");
        Assert.True(RaisesAGuard(enemyAggression: 100), "He did not read the blade that had gone back.");

        // The enemy is in reach from the start. The slow one is still idle when the defender decides, the
        // quick one has his blade back.
        static bool RaisesAGuard(double enemyAggression)
        {
            var setup = new BattleSetup(
                [TestBuilders.Warrior(1, aggression: 50, defense: 100, weapon: RuleFixtures.Raised)],
                [TestBuilders.Warrior(101, aggression: enemyAggression, weapon: RuleFixtures.Raised)])
            {
                Tuning = RuleFixtures.OneRule,
            };

            var battle = new Battle(setup, new FixedRandom(0), FaceToFace());
            RuleFixtures.StepUntil(battle, b => b.SnapshotOf(_defender).State is not CombatState.Idle);
            return battle.SnapshotOf(_defender).State is CombatState.Blocking;
        }
    }

    /// <summary>§7: a stunned warrior is not stunned again, and the time he is frozen is not refreshed.</summary>
    [Fact]
    public void ASecondBlowDoesNotRenewTheStun()
    {
        Weapon club = new("Test club", WeaponClass.Blunt, 20, TwoHanded: false, AttackSeconds: 2.0);
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)],
            [
                TestBuilders.Warrior(101, aggression: 100, weapon: club),
                TestBuilders.Warrior(102, aggression: 100, weapon: club with { AttackSeconds = 2.5 }),
            ])
        {
            Tuning = RuleFixtures.OneRule with { BaseStunChance = 1, StunSeverityThreshold = 0 },
        };

        var battle = new Battle(
            setup,
            new FixedRandom(0),
            new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(560, 200), new ArenaPoint(560, 200)));

        RuleFixtures.StepUntil(battle, b => b.Events.OfType<WarriorStunned>().Any());
        double frozenAt = battle.ElapsedSeconds;
        double tick = setup.Tuning.TickSeconds;

        // The second club comes down while he is frozen, and he is let go when the first stun ends.
        RuleFixtures.StepTo(battle, frozenAt + setup.Tuning.StunSeconds - (2 * tick));
        Assert.Equal(CombatState.Stunned, battle.SnapshotOf(_defender).State);
        Assert.Equal(2, battle.Events.OfType<AttackLanded>().Count(e => e.Defender == _defender));

        RuleFixtures.StepTo(battle, frozenAt + setup.Tuning.StunSeconds + (2 * tick));
        Assert.NotEqual(CombatState.Stunned, battle.SnapshotOf(_defender).State);
        Assert.Single(battle.Events.OfType<WarriorStunned>());
    }
}
