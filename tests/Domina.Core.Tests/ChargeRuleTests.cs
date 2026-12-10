using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// The charge's price on the way and its reward at the end, on men who stand where the rule needs them
/// (docs/GDD.md §4).
/// </summary>
public class ChargeRuleTests
{
    /// <summary>One side always runs, from the first decision on; the target never meets the run.</summary>
    private static CombatTuning Runs(bool player) => RuleFixtures.OneRule with
    {
        ChargeChanceAtZeroAggression = 1,
        ChargeChanceAtMaxAggression = 1,
        PlayerChargeAppetite = player ? 1 : 0,
        EnemyChargeAppetite = player ? 0 : 1,
        ChargeWindupSeconds = 0,
        ChargeTargetCounterChance = 0,
    };

    /// <summary>
    /// Every enemy whose range the runner passes through gets <b>one</b> free hit, and gets it for certain:
    /// the die is the target's alone.
    /// </summary>
    [Fact]
    public void AManTheChargePassesStrikesExactlyOnce()
    {
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)],
            [
                TestBuilders.Warrior(101, "Target", weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(102, "Passed", weapon: RuleFixtures.Raised),
            ])
        {
            // Distance does not count, so he runs at the first man and not at the nearer one.
            Tuning = Runs(player: true) with { TargetDistanceWeight = 0 },
        };

        var battle = new Battle(
            setup,
            new FixedRandom(0),
            new PlacedGround(new ArenaPoint(200, 200), new ArenaPoint(1400, 200), new ArenaPoint(800, 250))
            {
                Walks = true,
            });

        RuleFixtures.StepUntil(battle, b => b.Events.OfType<ChargeConnected>().Any());

        Assert.Equal(new WarriorId(101), battle.Events.OfType<ChargeConnected>().First().Target);
        OpportunityAttack passing = Assert.Single(battle.Events.OfType<OpportunityAttack>());
        Assert.Equal(new WarriorId(102), passing.Attacker);
        Assert.Contains(battle.Events.OfType<AttackLanded>(), e => e.Attacker == new WarriorId(102));
    }

    /// <summary>
    /// The momentum is not spent on a man who has started to flee: he takes the plain blow.
    /// </summary>
    [Fact]
    public void AFleeingTargetTakesNoMomentum()
    {
        double plain = ArrivalBlow(flees: true, chargeDamage: 0);
        double fled = ArrivalBlow(flees: true, chargeDamage: 1);
        double stood = ArrivalBlow(flees: false, chargeDamage: 1);

        Assert.True(stood > plain, $"The run carried nothing: {stood:F2} against {plain:F2}.");
        Assert.Equal(plain, fled, precision: 6);
    }

    /// <summary>
    /// The blow of an enemy whose charge has just reached a man, who pulls out on that very tick or stands.
    /// </summary>
    private static double ArrivalBlow(bool flees, double chargeDamage)
    {
        WarriorId target = new(1);
        WarriorId runner = new(101);
        var setup = new BattleSetup(
            [
                TestBuilders.Warrior(1, "Target", health: 4000, aggression: 0, weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(2, "First blood", health: 4000, aggression: 100, weapon: RuleFixtures.Blade()),
            ],
            [
                // The longer weapon arrives before the target can answer it, so the target is still idle and
                // the command runs at once.
                TestBuilders.Warrior(
                    101, "Runner", health: 4000, weapon: RuleFixtures.Blade() with { TwoHanded = true }),
                TestBuilders.Warrior(102, "Bled", health: 4000, weapon: RuleFixtures.Raised),
            ])
        {
            Tuning = Runs(player: false) with
            {
                ChargeDamageAtFullSpeed = chargeDamage,
                FlankDamageMultiplier = 1,
            },
        };

        var battle = new Battle(
            setup,
            new FixedRandom(0),
            new PlacedGround(
                new ArenaPoint(500, 0),
                new ArenaPoint(500, 1000),
                new ArenaPoint(1400, 0),
                new ArenaPoint(560, 1000))
            {
                Walks = true,
            });

        RuleFixtures.StepUntil(
            battle, b => b.Events.OfType<ChargeConnected>().Any(e => e.Warrior == runner));

        if (flees)
        {
            Assert.True(battle.CommandRetreat());
            Assert.Equal(CombatState.Retreating, battle.SnapshotOf(target).State);
        }

        RuleFixtures.StepUntil(battle, b => b.Events.OfType<AttackLanded>().Any(IsTheBlow));
        return battle.Events.OfType<AttackLanded>().First(IsTheBlow).Damage;

        bool IsTheBlow(AttackLanded e) => e.Attacker == runner && e.Defender == target;
    }
}
