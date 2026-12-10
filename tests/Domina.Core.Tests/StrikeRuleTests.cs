using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// What a blow is worth, one factor at a time: where it comes from, who swings it, who takes it
/// (docs/GDD.md §4, §5 and §7).
/// </summary>
/// <remarks>
/// A fixed die answers every roll with the same number, so it splits two chances that lie on either side of
/// it: the lower one misses, the higher one lands. That holds the rule without a batch of seeds.
/// </remarks>
public class StrikeRuleTests
{
    private static readonly WarriorId _struck = new(1);
    private static readonly WarriorId _striker = new(102);

    /// <summary>A hook that holds whatever it meets, in the hand of a man who never strikes with it.</summary>
    private static Weapon Hook { get; } = RuleFixtures.Raised with { CatchSkill = 1.0 };

    /// <summary>
    /// The striker's first blow at a man whose eyes are on somebody else, and what came of it.
    /// </summary>
    /// <remarks>
    /// The struck man faces a decoy who never strikes. The striker stands beside the decoy or behind the
    /// struck man, at the same distance: nothing but the side differs.
    /// </remarks>
    private static BattleEvent FirstBlow(
        double die,
        bool fromBehind = false,
        Warrior? struck = null,
        double strength = 40,
        double accuracy = 60,
        CombatTuning? tuning = null)
    {
        var setup = new BattleSetup(
            [struck ?? TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)],
            [
                TestBuilders.Warrior(101, "Decoy", weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(
                    102, "Striker", strength: strength, accuracy: accuracy, weapon: RuleFixtures.Blade()),
            ])
        {
            Tuning = tuning ?? RuleFixtures.OneRule,
        };

        var ground = new PlacedGround(
            new ArenaPoint(500, 200),
            new ArenaPoint(560, 200),
            new ArenaPoint(fromBehind ? 440 : 560, 200));

        var battle = new Battle(setup, new FixedRandom(die), ground);
        RuleFixtures.StepUntil(battle, b => b.Events.Any(IsOutcome));
        return battle.Events.First(IsOutcome);

        static bool IsOutcome(BattleEvent e) => e switch
        {
            AttackLanded landed => landed.Attacker == _striker,
            AttackMissed missed => missed.Attacker == _striker,
            AttackDodged dodged => dodged.Attacker == _striker,
            AttackCaught caught => caught.Attacker == _striker,
            _ => false,
        };
    }

    private static double Damage(BattleEvent blow) => Assert.IsType<AttackLanded>(blow).Damage;

    /// <summary>§4, encirclement: a blow from behind is more accurate.</summary>
    [Fact]
    public void ABlowFromBehindLandsWhereOneFromTheFrontMisses()
    {
        Assert.IsType<AttackMissed>(FirstBlow(die: 0.9));
        Assert.IsType<AttackLanded>(FirstBlow(die: 0.9, fromBehind: true));
    }

    /// <summary>§4, encirclement: a blow from behind is heavier.</summary>
    [Fact]
    public void ABlowFromBehindIsHeavier()
    {
        double front = Damage(FirstBlow(die: 0));
        double behind = Damage(FirstBlow(die: 0, fromBehind: true));

        Assert.True(behind > front, $"From behind {behind:F2}, from the front {front:F2}.");
        Assert.Equal(front * CombatTuning.Default.FlankDamageMultiplier, behind, precision: 6);
    }

    /// <summary>§4, encirclement: a blow from behind cannot be evaded.</summary>
    [Fact]
    public void ABlowFromBehindCannotBeEvaded()
    {
        Warrior nimble = TestBuilders.Warrior(1, health: 4000, evasion: 100, weapon: RuleFixtures.Raised);

        Assert.IsType<AttackDodged>(FirstBlow(die: 0, struck: nimble));
        Assert.IsType<AttackLanded>(FirstBlow(die: 0, fromBehind: true, struck: nimble));
    }

    /// <summary>§7: a weapon a man cannot see cannot be held.</summary>
    [Fact]
    public void ABlowFromBehindCannotBeCaught()
    {
        Warrior catcher = TestBuilders.Warrior(1, health: 4000, weapon: Hook, klass: WarriorClass.Torite);

        Assert.IsType<AttackCaught>(FirstBlow(die: 0, struck: catcher));
        Assert.IsType<AttackLanded>(FirstBlow(die: 0, fromBehind: true, struck: catcher));
    }

    /// <summary>§4, stats: Strength is the damage of a hit.</summary>
    [Fact]
    public void StrengthMakesTheBlowHeavier()
    {
        double weak = Damage(FirstBlow(die: 0, strength: 0));
        double strong = Damage(FirstBlow(die: 0, strength: 100));

        Assert.Equal(RuleFixtures.Blade().Damage, weak, precision: 6);
        Assert.Equal(weak * (1 + CombatTuning.Default.StrengthDamageBonusAtMax), strong, precision: 6);
    }

    /// <summary>§4, stats: Accuracy is the chance to hit.</summary>
    [Fact]
    public void AccuracyLandsTheBlowAClumsyManMisses()
    {
        Assert.IsType<AttackMissed>(FirstBlow(die: 0.7, accuracy: 0));
        Assert.IsType<AttackLanded>(FirstBlow(die: 0.7, accuracy: 100));
    }

    /// <summary>§4, stats and combat resolution: Defence reduces the damage taken.</summary>
    [Fact]
    public void DefenceTakesItsShareOfTheBlow()
    {
        // The other half of the stat, the guard, is off: the blow has to arrive open.
        CombatTuning noGuard = RuleFixtures.OneRule with { MaxBlockChance = 0 };
        Warrior hardened = TestBuilders.Warrior(1, health: 4000, defense: 100, weapon: RuleFixtures.Raised);

        double open = Damage(FirstBlow(die: 0, tuning: noGuard));
        double reduced = Damage(FirstBlow(die: 0, struck: hardened, tuning: noGuard));

        Assert.Equal(open * (1 - CombatTuning.Default.MaxDefenseReduction), reduced, precision: 6);
    }

    /// <summary>§5, the escape window: the opponent strikes a man who flees with increased accuracy.</summary>
    [Fact]
    public void AFleeingManIsEasierToHit()
    {
        // The player's own hand is sure, so that first blood opens the key; the enemy's lands only on a man
        // who has turned to go.
        var setup = new BattleSetup(
            [TestBuilders.Warrior(1, health: 4000, aggression: 0, accuracy: 100, weapon: RuleFixtures.Blade(2))],
            [TestBuilders.Warrior(101, health: 4000, aggression: 100, accuracy: 0, weapon: RuleFixtures.Blade())])
        {
            Tuning = RuleFixtures.OneRule,
        };

        var battle = new Battle(
            setup,
            new FixedRandom(0.7),
            new PlacedGround(new ArenaPoint(500, 200), new ArenaPoint(560, 200)));

        RuleFixtures.StepUntil(battle, b => b.ContactMade);
        Assert.Contains(battle.Events.OfType<AttackMissed>(), e => e.Defender == _struck);
        Assert.DoesNotContain(battle.Events.OfType<AttackLanded>(), e => e.Defender == _struck);

        // His blow has just come down, so he is in recovery and the command runs at once.
        Assert.True(battle.CommandRetreat());

        Assert.Single(battle.Events.OfType<OpportunityAttack>());
        Assert.Contains(battle.Events.OfType<AttackLanded>(), e => e.Defender == _struck);
    }
}
