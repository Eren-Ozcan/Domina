using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// The dose's clock, and what a full dose does to the hand and the feet of the man who carries it
/// (docs/GDD.md §7).
/// </summary>
public class PoisonRuleTests
{
    private static readonly WarriorId _dosed = new(1);

    /// <summary>
    /// A dose eats health once a second, and a new one stacks without holding the next bite back.
    /// </summary>
    /// <remarks>
    /// The blade lands oftener than the poison bites. If each dose restarted the second, the first bite would
    /// wait for the blade to stop.
    /// </remarks>
    [Fact]
    public void ANewDoseDoesNotDelayTheNextBite()
    {
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)],
            [
                TestBuilders.Warrior(
                    101,
                    aggression: 100,
                    stamina: 1000,
                    weapon: RuleFixtures.Blade(attackSeconds: 0.4) with { Poison = 1 },
                    klass: WarriorClass.Dokushi),
            ])
        {
            // The poisoner does not step back at a full dose: he has to keep striking.
            Tuning = RuleFixtures.OneRule with { PoisonBackstepSeconds = 0 },
        };

        var battle = new Battle(
            setup, new FixedRandom(0), new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(560, 200)));
        RuleFixtures.StepTo(battle, 6);

        double[] doses = [.. battle.Events.OfType<WarriorPoisoned>().Select(e => e.AtSeconds)];
        double[] bites = [.. battle.Events.OfType<PoisonTicked>().Select(e => e.AtSeconds)];
        Assert.All(doses.Zip(doses.Skip(1)), pair => Assert.True(pair.Second - pair.First < 1));

        Assert.True(bites.Length >= 4, $"Only {bites.Length} bites in the time for four.");
        for (int i = 0; i < bites.Length; i++)
        {
            Assert.InRange(bites[i], doses[0] + i + 0.89, doses[0] + i + 1.11);
        }
    }

    /// <summary>The sickness spoils the aim: the dosed man misses the blow he would have landed clean.</summary>
    [Fact]
    public void ADoseSpoilsTheAim()
    {
        Assert.IsType<AttackLanded>(FirstSwing(poison: 0));
        Assert.IsType<AttackMissed>(FirstSwing(poison: 1));

        static BattleEvent FirstSwing(double poison)
        {
            // At the full share only the base chance is left of a perfect aim; the die lies between the two.
            CombatTuning tuning = RuleFixtures.OneRule with
            {
                PoisonAccuracyPenaltyAtMaxDose = 1,
                PoisonMaxDose = 1,
            };

            Battle battle = Dosed(poison, tuning, die: 0.7, weapon: RuleFixtures.Blade(attackSeconds: 2));
            RuleFixtures.StepUntil(battle, b => b.Events.Any(IsHis));
            return battle.Events.First(IsHis);
        }

        static bool IsHis(BattleEvent e) =>
            e is AttackLanded landed ? landed.Attacker == _dosed : e is AttackMissed missed && missed.Attacker == _dosed;
    }

    /// <summary>The sickness spoils the evasion: the dosed man takes the blow he would have slipped.</summary>
    [Fact]
    public void ADoseSpoilsTheEvasion()
    {
        Assert.IsType<AttackDodged>(SecondEnemysBlow(poison: 0));
        Assert.IsType<AttackLanded>(SecondEnemysBlow(poison: 1));

        static BattleEvent SecondEnemysBlow(double poison)
        {
            CombatTuning tuning = RuleFixtures.OneRule with
            {
                PoisonEvasionPenaltyAtMaxDose = 1,
                PoisonMaxDose = 1,
            };

            Battle battle = Dosed(poison, tuning, die: 0.3, weapon: RuleFixtures.Raised);
            RuleFixtures.StepUntil(battle, b => b.Events.Any(IsHis));
            return battle.Events.First(IsHis);
        }

        static bool IsHis(BattleEvent e) => e switch
        {
            AttackLanded landed => landed.Attacker == new WarriorId(101),
            AttackDodged dodged => dodged.Attacker == new WarriorId(101),
            _ => false,
        };
    }

    /// <summary>
    /// A man struck from behind by a blade that is poisoned or clean, before anything else happens to him:
    /// from behind, so that his evasion has no word on whether the dose goes in.
    /// </summary>
    private static Battle Dosed(double poison, CombatTuning tuning, double die, Weapon weapon)
    {
        Weapon knife = RuleFixtures.Blade(attackSeconds: 0.5) with { Poison = poison };
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, health: 4000, aggression: 100, evasion: 100, accuracy: 100, weapon: weapon)],
            [
                TestBuilders.Warrior(
                    101, "In front", health: 4000, aggression: 100, accuracy: 100, weapon: RuleFixtures.Blade(2)),
                TestBuilders.Warrior(
                    102, "Behind", aggression: 100, accuracy: 100, weapon: knife, klass: WarriorClass.Dokushi),
            ])
        {
            Tuning = tuning,
        };

        var battle = new Battle(
            setup,
            new FixedRandom(die),
            new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(560, 200), new ArenaPoint(440, 200)));

        // The knife has landed, and neither slow blade has come down.
        RuleFixtures.StepUntil(battle, b => b.Events.OfType<AttackLanded>().Any());
        Assert.Equal(new WarriorId(102), Assert.Single(battle.Events.OfType<AttackLanded>()).Attacker);
        Assert.Equal(poison > 0, battle.SnapshotOf(_dosed).Poisoned);
        return battle;
    }
}
