using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;
using Domina.Game.Combat;

namespace Domina.Game.Tests;

/// <summary>
/// The five fields of docs/GDD.md §4 as rules of the engine's fight (<see cref="FieldFeature"/>,
/// docs/engine-bed/2026-12-field-features/).
/// </summary>
/// <remarks>
/// One rule a test, on fixed dice, and read twice: on the field and on the open one, or with the field's number
/// at its neutral value. The second reading is what shows the test would fail if the rule went away.
/// </remarks>
public class FieldFeatureTests
{
    private const double MiddleX = 960;
    private const double MiddleY = 210;

    private static readonly WarriorId First = new(1);
    private static readonly WarriorId Second = new(2);
    private static readonly WarriorId Enemy = new(101);
    private static readonly WarriorId OtherEnemy = new(102);

    private static ArenaPoint At(double x, double y = MiddleY) => new(x, y);

    // ------------------------------------------------------------------ the open field

    /// <summary>
    /// With its numbers at their neutral values a field is the open one, event for event: the rules are factors
    /// and nothing beside them.
    /// </summary>
    [Theory]
    [InlineData(FieldFeature.Fog)]
    [InlineData(FieldFeature.Mud)]
    [InlineData(FieldFeature.Night)]
    [InlineData(FieldFeature.Tate)]
    public void AFieldWithNeutralNumbersIsTheOpenOne(FieldFeature field)
    {
        CombatTuning neutral = CombatTuning.Default with
        {
            FogSight = 1,
            MudSpeed = 1,
            MudArmorPenaltyAtFullWeight = 0,
            MudCharge = 1,
            NightAccuracy = 1,
            NightFirstBlow = 1,
            TateProtection = 0,
        };

        int changedByTheField = 0;
        for (ulong seed = 1; seed <= 60; seed++)
        {
            BattleSetup open = Melee();
            IReadOnlyList<BattleEvent> expected = new Battle(open, new SeededRandom(seed)).Run().Events;

            Assert.Equal(expected, new Battle(open with { Field = field, Tuning = neutral }, new SeededRandom(seed)).Run().Events);
            changedByTheField += new Battle(open with { Field = field }, new SeededRandom(seed)).Run().Events.SequenceEqual(expected) ? 0 : 1;
        }

        Assert.True(changedByTheField > 0, "The field's own numbers change nothing either: the reading proves nothing.");
    }

    /// <summary>The same seed gives the same fight on every field.</summary>
    [Theory]
    [InlineData(FieldFeature.Fog)]
    [InlineData(FieldFeature.Mud)]
    [InlineData(FieldFeature.Bridge)]
    [InlineData(FieldFeature.Night)]
    [InlineData(FieldFeature.Tate)]
    public void AFieldsFightIsDeterministic(FieldFeature field)
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            BattleSetup setup = Melee() with { Field = field };
            Assert.Equal(
                new Battle(setup, new SeededRandom(seed)).Run().Events,
                new Battle(setup, new SeededRandom(seed)).Run().Events);
        }
    }

    // ------------------------------------------------------------------ fog

    /// <summary>In fog a throw is not let go at a man out of sight, and comes when he is near enough.</summary>
    [Fact]
    public void FogShortensAThrow()
    {
        ThrownWeapon star = ThrownWeapon.Shuriken();
        double between = star.Range - 100;

        Assert.Equal(star.Ammo, Throws(FieldFeature.Open, between));
        Assert.Equal(0, Throws(FieldFeature.Fog, between));
        Assert.Equal(star.Ammo, Throws(FieldFeature.Fog, (star.Range * CombatTuning.Default.FogSight) - 10));
    }

    private static int Throws(FieldFeature field, double between)
    {
        var fight = new Battle(
            OneThrower(field),
            new FixedRandom(0.999),
            new PlacedGround(At(MiddleX - (between / 2)), At(MiddleX + (between / 2))));
        RuleFixtures.StepTo(fight, 8);
        return fight.Events.OfType<ProjectileLaunched>().Count();
    }

    /// <summary>
    /// In fog a throw at the same distance is a worse one: the fall-off is reckoned over the shorter sight.
    /// </summary>
    [Fact]
    public void FogMakesAThrowLessSure()
    {
        // 300 of 700 on the open field, 300 of 350 in the fog; the die lies between the two chances.
        Assert.Equal((4, 0), HitsAndMisses(FieldFeature.Open));
        Assert.Equal((0, 4), HitsAndMisses(FieldFeature.Fog));
    }

    private static (int Hits, int Misses) HitsAndMisses(FieldFeature field)
    {
        CombatTuning t = CombatTuning.Default;
        double sure = t.BaseThrowHitChance + (60 * t.AccuracyHitBonus);
        double open = sure * (1 - (300.0 / 700 * t.ThrowFalloffAtMaxRange));
        double fog = sure * (1 - (300.0 / 350 * t.ThrowFalloffAtMaxRange));

        var fight = new Battle(
            OneThrower(field),
            new FixedRandom((open + fog) / 2),
            new PlacedGround(At(MiddleX - 150), At(MiddleX + 150)));
        RuleFixtures.StepTo(fight, 8);
        return (fight.Events.OfType<ProjectileHit>().Count(), fight.Events.OfType<ProjectileMissed>().Count());
    }

    /// <summary>In fog a man does not see that the enemy a little further off is nearly done.</summary>
    [Fact]
    public void FogHidesAWoundInTheDistance()
    {
        Assert.Equal(OtherEnemy, TargetWithAWoundedManFurtherOff(FieldFeature.Open));
        Assert.Equal(Enemy, TargetWithAWoundedManFurtherOff(FieldFeature.Fog));
    }

    /// <summary>
    /// The second man has a hale enemy in reach and one 150 beyond his reach whom his comrade is cutting down:
    /// whom is he on once that one has lost half his health?
    /// </summary>
    private static WarriorId? TargetWithAWoundedManFurtherOff(FieldFeature field)
    {
        BattleSetup setup = new(
            [
                TestBuilders.Warrior(1, stamina: 10000, weapon: RuleFixtures.Blade(damage: 100)),
                TestBuilders.Warrior(2, stamina: 10000, weapon: RuleFixtures.Blade()),
            ],
            [
                TestBuilders.Warrior(101, health: 1000000, weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(102, health: 1000, weapon: RuleFixtures.Raised),
            ])
        {
            // Distance and wound only, so that the wound's window decides.
            Tuning = RuleFixtures.OneRule with
            {
                TargetDistanceWeight = 0.0001,
                TargetWoundedWeight = 1,
                TargetExposedWeight = 0,
                TargetCrowdPenalty = 0,
                TargetStickiness = 0,
            },
            Field = field,
        };

        var fight = new Battle(
            setup,
            new FixedRandom(0.0),
            new PlacedGround(At(MiddleX + 330), At(MiddleX), At(MiddleX + 80), At(MiddleX + 250)));
        RuleFixtures.StepUntil(fight, f => f.SnapshotOf(OtherEnemy).HealthFraction < 0.5);
        RuleFixtures.StepTo(fight, fight.ElapsedSeconds + 1.2);
        return fight.SnapshotOf(Second).TargetId;
    }

    // ------------------------------------------------------------------ mud

    /// <summary>Mud slows a bare man by its own number, and a heavily armoured one by more than that.</summary>
    [Fact]
    public void MudSlowsTheWalkAndHeavyKitTwice()
    {
        CombatTuning t = CombatTuning.Default;
        double bare = Walked(FieldFeature.Mud, Armor.None()) / Walked(FieldFeature.Open, Armor.None());
        double heavy = Walked(FieldFeature.Mud, Armor.Heavy()) / Walked(FieldFeature.Open, Armor.Heavy());

        Assert.Equal(t.MudSpeed, bare, precision: 6);
        Assert.True(heavy < bare * 0.75, $"bare {bare:F3}, heavy {heavy:F3}");
        Assert.Equal(
            bare,
            Walked(FieldFeature.Mud, Armor.Heavy(), t with { MudArmorPenaltyAtFullWeight = 0 })
            / Walked(FieldFeature.Open, Armor.Heavy()),
            precision: 6);
    }

    /// <summary>How far he walks in the second after the start.</summary>
    private static double Walked(FieldFeature field, Armor armor, CombatTuning? tuning = null)
    {
        var fight = new Battle(
            Bout(field, TestBuilders.Warrior(1, armor: armor, weapon: RuleFixtures.Blade()), Dummy(), tuning),
            new FixedRandom(0.999));
        RuleFixtures.StepTo(fight, 0.5);
        double from = fight.SnapshotOf(First).Position.X;
        RuleFixtures.StepTo(fight, 1.5);
        return fight.SnapshotOf(First).Position.X - from;
    }

    /// <summary>The heavy kit's second price: he strikes more slowly too, and a bare man does not.</summary>
    [Fact]
    public void MudSlowsTheBlowsOfHeavyKitOnly()
    {
        Assert.Equal(Blows(FieldFeature.Open, Armor.None()), Blows(FieldFeature.Mud, Armor.None()));
        Assert.True(Blows(FieldFeature.Mud, Armor.Heavy()) < Blows(FieldFeature.Open, Armor.Heavy()));
    }

    private static int Blows(FieldFeature field, Armor armor)
    {
        var fight = new Battle(
            Bout(field, TestBuilders.Warrior(1, armor: armor, aggression: 100, stamina: 10000, weapon: RuleFixtures.Blade()), Dummy()),
            new FixedRandom(0.0),
            new PlacedGround(At(MiddleX - 40), At(MiddleX + 40)));
        RuleFixtures.StepTo(fight, 19);
        return fight.Events.OfType<AttackLanded>().Count(e => e.Attacker == First);
    }

    /// <summary>A die that starts a charge on firm ground does not start it in the mud.</summary>
    [Fact]
    public void MudKeepsMenFromCharging()
    {
        CombatTuning charges = RuleFixtures.OneRule with
        {
            ChargeChanceAtZeroAggression = 0.8,
            ChargeChanceAtMaxAggression = 0.8,
            PlayerChargeAppetite = 1,
        };

        Assert.True(Charges(FieldFeature.Open, charges));
        Assert.False(Charges(FieldFeature.Mud, charges));
        Assert.True(Charges(FieldFeature.Mud, charges with { MudCharge = 1 }));
    }

    private static bool Charges(FieldFeature field, CombatTuning tuning)
    {
        // 0.8 x MudCharge = 0.4 < the die < 0.8.
        var fight = new Battle(
            Bout(field, TestBuilders.Warrior(1, weapon: RuleFixtures.Blade()), Dummy(), tuning),
            new FixedRandom(0.6));
        RuleFixtures.StepTo(fight, 8);
        return fight.Events.OfType<ChargeStarted>().Any(e => e.Warrior == First);
    }

    // ------------------------------------------------------------------ the bridge

    /// <summary>
    /// Nobody gets past an enemy who is still standing in his way, so nobody is ever struck from behind; and
    /// no fight locks up on it.
    /// </summary>
    [Fact]
    public void NobodyIsSurroundedOnTheBridge()
    {
        (int passed, int offTheBridge, int stalled) = Passing(FieldFeature.Bridge);
        Assert.Equal((0, 0, 0), (passed, offTheBridge, stalled));

        (passed, offTheBridge, _) = Passing(FieldFeature.Open);
        Assert.True(passed > 0 && offTheBridge > 0, $"open field: {passed} passed, {offTheBridge} off the strip");
    }

    /// <summary>One man against three, over many fights and tick by tick.</summary>
    private static (int Passed, int OffTheBridge, int Stalled) Passing(FieldFeature field)
    {
        int passed = 0;
        int off = 0;
        int stalled = 0;
        double half = CombatTuning.Default.BridgeWidth / 2;

        for (ulong seed = 1; seed <= 150; seed++)
        {
            var fight = new Battle(Ambush(field), new SeededRandom(seed));
            while (fight.Step())
            {
                CombatantSnapshot one = fight.SnapshotOf(First);
                foreach (CombatantSnapshot s in fight.Snapshots())
                {
                    // A man running for the exit is let through, on every field (docs/GDD.md §5).
                    if (!s.IsActive || s.State is CombatState.Retreating || one.State is CombatState.Retreating)
                    {
                        continue;
                    }

                    off += Math.Abs(s.Position.Y - MiddleY) > half + 1e-9 ? 1 : 0;
                    passed += s.Team == EngineFight.EnemyTeam && s.Position.X < one.Position.X ? 1 : 0;
                }
            }

            stalled += fight.Result!.Outcome is BattleOutcome.Stalled ? 1 : 0;
        }

        return (passed, off, stalled);
    }

    /// <summary>At the start the men of a side stand one behind the other, the roster's first man in front.</summary>
    [Fact]
    public void TheBridgeIsFoughtInFile()
    {
        var fight = new Battle(Ambush(FieldFeature.Bridge), new FixedRandom(0.999));

        double[] file = [.. fight.Snapshots().Where(s => s.Team == EngineFight.EnemyTeam).Select(s => s.Position.X)];
        Assert.Equal(file.Order(), file);
        Assert.All(file.Zip(file.Skip(1)), pair => Assert.True(pair.Second - pair.First >= CombatTuning.Default.PersonalSpace));
    }

    /// <summary>
    /// Two empty-handed men at the heads of their files strike with their fists: the weapon behind a comrade's
    /// back is out of reach. The demo's seed 8227 stood still for fifteen minutes before that was so.
    /// </summary>
    [Fact]
    public void ABarredWeaponIsNotWaitedFor()
    {
        // A blow on plate costs the striker his weapon, and it falls behind the man struck: with both heads
        // disarmed, the nearest weapon of each lies among his own comrades.
        CombatTuning tuning = CombatTuning.Default with { BaseDisarmChance = 1, BasePanicChance = 0 };
        Warrior man(int id) => TestBuilders.Warrior(id, health: 200, aggression: 80, armor: Armor.Medium());

        BattleSetup setup = new([man(1), man(2), man(3)], [man(101), man(102), man(103)])
        {
            Tuning = tuning,
            Field = FieldFeature.Bridge,
        };

        for (ulong seed = 1; seed <= 60; seed++)
        {
            Assert.NotEqual(BattleOutcome.Stalled, new Battle(setup, new SeededRandom(seed)).Run().Outcome);
        }
    }

    /// <summary>In a file nobody runs at his own comrade's back: only the man at the head charges.</summary>
    [Fact]
    public void OnlyTheHeadOfTheFileCharges()
    {
        (int charges, int fromBehind) = ChargesOnTheBridge();
        Assert.True(charges > 0);
        Assert.Equal(0, fromBehind);
    }

    private static (int Charges, int FromBehind) ChargesOnTheBridge()
    {
        int charges = 0;
        int fromBehind = 0;
        for (ulong seed = 1; seed <= 60; seed++)
        {
            var fight = new Battle(Ambush(FieldFeature.Bridge), new SeededRandom(seed));
            int read = 0;
            IReadOnlyList<CombatantSnapshot> before = fight.Snapshots();
            while (fight.Step())
            {
                for (; read < fight.Events.Count; read++)
                {
                    if (fight.Events[read] is not ChargeStarted started || started.Warrior == First)
                    {
                        continue;
                    }

                    double x = before.Single(s => s.Id == started.Warrior).Position.X;
                    charges++;
                    fromBehind += before.Any(s => s.Team == EngineFight.EnemyTeam && s.IsActive && s.Position.X < x) ? 1 : 0;
                }

                before = fight.Snapshots();
            }
        }

        return (charges, fromBehind);
    }

    /// <summary>The outnumbered man wins more often on the bridge than in the open: the odds melt.</summary>
    [Fact]
    public void TheBridgeHelpsTheOutnumbered()
    {
        int onTheBridge = Wins(FieldFeature.Bridge);
        int inTheOpen = Wins(FieldFeature.Open);
        Assert.True(onTheBridge > inTheOpen * 1.3, $"bridge {onTheBridge}, open {inTheOpen}");
    }

    private static int Wins(FieldFeature field) => Enumerable
        .Range(1, 400)
        .Count(seed => new Battle(Ambush(field), new SeededRandom((ulong)seed)).Run().Outcome is BattleOutcome.PlayerVictory);

    /// <summary>The push-out ground has no edges to narrow, and says so instead of fighting in the open.</summary>
    [Fact]
    public void ThePushOutGroundRefusesABridge()
    {
        BattleSetup setup = Ambush(FieldFeature.Bridge);
        setup = setup with { Tuning = setup.Tuning with { Ground = ArenaGround.Kinematic } };
        Assert.Throws<NotSupportedException>(() => new Battle(setup, new SeededRandom(1)));
    }

    // ------------------------------------------------------------------ night

    /// <summary>A die that lands a blow in daylight misses in the dark.</summary>
    [Fact]
    public void NightMakesMenMiss()
    {
        CombatTuning t = CombatTuning.Default;
        double day = t.BaseHitChance + (100 * t.AccuracyHitBonus);
        double night = t.BaseHitChance + (100 * t.NightAccuracy * t.AccuracyHitBonus);
        double die = (day + night) / 2;

        Assert.NotEmpty(Landed(FieldFeature.Open, die));
        Assert.Empty(Landed(FieldFeature.Night, die));
        Assert.NotEmpty(Landed(FieldFeature.Night, die, RuleFixtures.OneRule with { NightAccuracy = 1 }));
    }

    /// <summary>At night the first blow to land on a man is heavier, and only the first.</summary>
    [Fact]
    public void NightMakesTheFirstBlowHeavier()
    {
        List<double> day = Landed(FieldFeature.Open, 0.0);
        List<double> night = Landed(FieldFeature.Night, 0.0);

        Assert.True(night.Count > 1);
        Assert.True(night[0] > day[0] * 1.2, $"day {day[0]}, night {night[0]}");
        Assert.Equal(day.Skip(1).Take(3), night.Skip(1).Take(3));
        Assert.Equal(day[0], Landed(FieldFeature.Night, 0.0, RuleFixtures.OneRule with { NightFirstBlow = 1 })[0]);
    }

    private static List<double> Landed(FieldFeature field, double die, CombatTuning? tuning = null)
    {
        var fight = new Battle(
            Bout(field, TestBuilders.Warrior(1, accuracy: 100, aggression: 100, stamina: 10000, weapon: RuleFixtures.Blade()), Dummy(), tuning),
            new FixedRandom(die),
            new PlacedGround(At(MiddleX - 40), At(MiddleX + 40)));
        RuleFixtures.StepTo(fight, 15);
        return [.. fight.Events.OfType<AttackLanded>().Where(e => e.Attacker == First).Select(e => e.Damage)];
    }

    // ------------------------------------------------------------------ the tate

    /// <summary>A throw at the man behind the shield does not reach him; in the open every one does.</summary>
    [Fact]
    public void TheShieldStopsAThrow()
    {
        Assert.Equal((4, 0), ThrownAcross(FieldFeature.Open, 260, 100));
        Assert.Equal((0, 4), ThrownAcross(FieldFeature.Tate, 260, 100));
        Assert.Equal((4, 0), ThrownAcross(FieldFeature.Tate, 260, 100, RuleFixtures.OneRule with { TateProtection = 0 }));
    }

    /// <summary>It is planted: it does not cover a man far behind it, one beside its end, or one before it.</summary>
    [Fact]
    public void TheShieldCoversOnlyTheManBehindIt()
    {
        double cover = CombatTuning.Default.TateCover;
        double end = MiddleY + (CombatTuning.Default.TateWidth / 2);

        Assert.Equal((4, 0), ThrownAcross(FieldFeature.Tate, 260, cover + 10));
        Assert.Equal((0, 4), ThrownAcross(FieldFeature.Tate, 260, cover - 10));
        Assert.Equal((4, 0), ThrownAcross(FieldFeature.Tate, 260, 100, y: end + 10));
        Assert.Equal((4, 0), ThrownAcross(FieldFeature.Tate, 400, -100));
    }

    private static (int Hits, int Misses) ThrownAcross(
        FieldFeature field, double before, double behind, CombatTuning? tuning = null, double y = MiddleY)
    {
        var fight = new Battle(
            OneThrower(field, tuning),
            new FixedRandom(0.0),
            new PlacedGround(At(MiddleX - before, y), At(MiddleX + behind, y)));
        RuleFixtures.StepTo(fight, 8);
        return (fight.Events.OfType<ProjectileHit>().Count(), fight.Events.OfType<ProjectileMissed>().Count());
    }

    /// <summary>The wood is no help against a blade: a fight without throws is the open field's, event for event.</summary>
    [Fact]
    public void TheShieldDoesNothingToAMelee()
    {
        for (ulong seed = 1; seed <= 30; seed++)
        {
            BattleSetup setup = Ambush(FieldFeature.Open);
            Assert.Equal(
                new Battle(setup, new SeededRandom(seed)).Run().Events,
                new Battle(setup with { Field = FieldFeature.Tate }, new SeededRandom(seed)).Run().Events);
        }
    }

    // ------------------------------------------------------------------ beds

    /// <summary>A man nothing kills, who raises his blade and never brings it down.</summary>
    private static Warrior Dummy() => TestBuilders.Warrior(101, health: 100000, weapon: RuleFixtures.Raised);

    private static BattleSetup Bout(FieldFeature field, Warrior man, Warrior enemy, CombatTuning? tuning = null) =>
        new([man], [enemy]) { Tuning = tuning ?? RuleFixtures.OneRule, Field = field };

    private static BattleSetup OneThrower(FieldFeature field, CombatTuning? tuning = null) => Bout(
        field,
        TestBuilders.Warrior(1, thrown: ThrownWeapon.Shuriken(), weapon: RuleFixtures.Raised, klass: WarriorClass.Kyudo),
        Dummy(),
        tuning);

    private static BattleSetup Ambush(FieldFeature field) => new(
        [TestBuilders.Warrior(1, health: 170, evasion: 30, strength: 60, armor: Armor.Medium())],
        [
            TestBuilders.Warrior(101, health: 60),
            TestBuilders.Warrior(102, health: 60, speed: 70),
            TestBuilders.Warrior(103, health: 60, speed: 80),
        ])
    {
        Tuning = CombatTuning.Default with { BasePanicChance = 0 },
        Field = field,
    };

    private static BattleSetup Melee() => new(
        [
            TestBuilders.Warrior(1, weapon: Weapon.Tetsubo(), aggression: 90, evasion: 30, armor: Armor.Heavy()),
            TestBuilders.Warrior(2, weapon: Weapon.Katana(), aggression: 60, thrown: ThrownWeapon.Shuriken()),
            TestBuilders.Warrior(3, weapon: Weapon.Yari(), aggression: 100, speed: 80, armor: Armor.Light()),
        ],
        [
            TestBuilders.Warrior(101, weapon: Weapon.Nodachi(), aggression: 90, evasion: 30, armor: Armor.Medium()),
            TestBuilders.Warrior(102, weapon: Weapon.Katana(), aggression: 60, thrown: ThrownWeapon.Yumi(), klass: WarriorClass.Kyudo),
            TestBuilders.Warrior(103, weapon: Weapon.Tetsubo(), aggression: 100, speed: 70),
        ]);
}
