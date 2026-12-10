using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;
using Domina.Game.Combat;

namespace Domina.Game.Tests;

/// <summary>
/// The five rules the engine's fight keeps and the reference resolver breaks (<see cref="ResolverFixes"/>,
/// docs/engine-bed/2026-12-resolver-fixes/), and the proof that they are the only difference between the two.
/// </summary>
/// <remarks>
/// Every rule is read twice, with its fix and without it: the second reading is what shows the test would
/// fail if the fix went away.
/// </remarks>
public class ResolverFixesTests
{
    private static readonly WarriorId First = new(1);
    private static readonly WarriorId Second = new(2);
    private static readonly WarriorId Enemy = new(101);
    private static readonly WarriorId OtherEnemy = new(102);

    private static EngineFight Fight(BattleSetup setup, IRandomSource random, ResolverFixes fixes) =>
        new(setup, random, GodotFightRunner.GroundFor(setup.Tuning), fixes);

    // ------------------------------------------------------------------ parity

    /// <summary>With the fixes off the engine's fight is the reference resolver, event for event.</summary>
    [Theory]
    [InlineData(ArenaGround.Slide)]
    [InlineData(ArenaGround.Kinematic)]
    public void WithoutTheFixesItIsTheReferenceResolver(ArenaGround ground)
    {
        for (ulong seed = 1; seed <= 150; seed++)
        {
            foreach (bool match in new[] { false, true })
            {
                BattleSetup setup = Melee(ground) with { Match = match };
                BattleResult reference = new Domina.Core.Combat.Battle(setup, new SeededRandom(seed)).Run();
                BattleResult engine = Fight(setup, new SeededRandom(seed), ResolverFixes.None).Run();

                Assert.Equal(reference.Outcome, engine.Outcome);
                Assert.Equal(reference.Events, engine.Events);
                Assert.Equal(reference.Summaries, engine.Summaries);
            }
        }
    }

    /// <summary>Nobody has to ask for the fixes: a fight built without a word of them has all five.</summary>
    [Fact]
    public void AFightHasEveryFixUnlessTheBedSaysOtherwise()
    {
        for (ulong seed = 1; seed <= 50; seed++)
        {
            BattleSetup setup = Melee();
            var plain = new EngineFight(setup, new SeededRandom(seed), GodotFightRunner.GroundFor(setup.Tuning));

            Assert.Equal(Fight(setup, new SeededRandom(seed), ResolverFixes.All).Run().Events, plain.Run().Events);
        }
    }

    /// <summary>The runner takes the ground the tuning names, as the resolver does.</summary>
    [Fact]
    public void TheGroundIsTheTunings()
    {
        Assert.IsType<SlideArenaSpace>(GodotFightRunner.GroundFor(CombatTuning.Default));
        Assert.IsType<KinematicArenaSpace>(
            GodotFightRunner.GroundFor(CombatTuning.Default with { Ground = ArenaGround.Kinematic }));
    }

    // ------------------------------------------------------------------ 1. the bind

    /// <summary>A caught man is bound for the lock's whole length, and cannot slip the counter.</summary>
    [Fact]
    public void ACaughtManStaysBound()
    {
        double bound = SecondsBound(ResolverFixes.Bind);

        Assert.InRange(bound, CatchOnly.CatchBindSeconds - 0.051, CatchOnly.CatchBindSeconds + 0.051);
        Assert.Equal(0, SecondsBound(ResolverFixes.None));
    }

    /// <summary>How long the caught man was seen bound after the fight's first catch.</summary>
    private static double SecondsBound(ResolverFixes fixes)
    {
        EngineFight fight = Fight(CatchBout(), new FixedRandom(0.0), fixes);
        StepUntil(fight, () => fight.Events.OfType<AttackCaught>().Any());

        int ticks = 0;
        while (fight.SnapshotOf(Enemy).State is CombatState.WeaponBound)
        {
            ticks++;
            fight.Step();
        }

        return ticks * CatchOnly.TickSeconds;
    }

    /// <summary>The counter inside the lock lands on a man who slips every blow he is allowed to slip.</summary>
    [Fact]
    public void ACaughtManCannotSlipTheCounter()
    {
        Assert.True(Counters(ResolverFixes.Bind) is { Landed: > 0, Slipped: 0 });
        Assert.True(Counters(ResolverFixes.None) is { Landed: 0, Slipped: > 0 });
    }

    private static (int Landed, int Slipped) Counters(ResolverFixes fixes)
    {
        EngineFight fight = Fight(CatchBout(), new FixedRandom(0.0), fixes);
        StepUntil(fight, () => fight.ElapsedSeconds > 10);

        List<double> catches = [.. fight.Events.OfType<AttackCaught>().Select(c => c.AtSeconds)];
        bool insideTheLock(double at) => catches.Exists(c => at > c && at < c + CatchOnly.CatchBindSeconds - 0.01);

        return (
            fight.Events.OfType<AttackLanded>().Count(e => e.Defender == Enemy && insideTheLock(e.AtSeconds)),
            fight.Events.OfType<AttackDodged>().Count(e => e.Defender == Enemy && insideTheLock(e.AtSeconds)));
    }

    // ------------------------------------------------------------------ 2. free hits

    /// <summary>A stunned man does not strike the man who turns his back on him.</summary>
    [Fact]
    public void AStunnedManTakesNoFreeHitAtAFleer()
    {
        Assert.Equal(0, FreeHitsAtAFleer(StunBout(), CombatState.Stunned, ResolverFixes.All));
        Assert.Equal(1, FreeHitsAtAFleer(StunBout(), CombatState.Stunned, ResolverFixes.All & ~ResolverFixes.FreeHits));
    }

    /// <summary>Nor does a man whose weapon is caught.</summary>
    [Fact]
    public void ABoundManTakesNoFreeHitAtAFleer()
    {
        Assert.Equal(0, FreeHitsAtAFleer(CatchBout(), CombatState.WeaponBound, ResolverFixes.All));
        Assert.Equal(1, FreeHitsAtAFleer(CatchBout(), CombatState.WeaponBound, ResolverFixes.All & ~ResolverFixes.FreeHits));
    }

    /// <summary>A man who is on his feet still takes his hit: the price of fleeing stands (docs/GDD.md §5).</summary>
    [Fact]
    public void AStandingManStillTakesHisFreeHit() =>
        Assert.Equal(1, FreeHitsAtAFleer(StunBout() with { Tuning = CatchOnly }, null, ResolverFixes.All));

    /// <summary>Over many fights no frozen man strikes for free, at a fleer or at a charging man.</summary>
    [Fact]
    public void NoFrozenManEverTakesAFreeHit()
    {
        (int atFleers, int atChargers) = FrozenFreeHits(ResolverFixes.All);
        Assert.Equal((0, 0), (atFleers, atChargers));

        (atFleers, atChargers) = FrozenFreeHits(ResolverFixes.All & ~ResolverFixes.FreeHits);
        Assert.True(atFleers > 0 && atChargers > 0, $"{atFleers} at fleers, {atChargers} at charging men");
    }

    /// <summary>Pulls the player out while the enemy is in <paramref name="state"/>; counts his free hits.</summary>
    private static int FreeHitsAtAFleer(BattleSetup setup, CombatState? state, ResolverFixes fixes)
    {
        EngineFight fight = Fight(setup, new FixedRandom(0.0), fixes);
        StepUntil(fight, () => fight.ContactMade
            && fight.SnapshotOf(First).CanCancel
            && (state is null || fight.SnapshotOf(Enemy).State == state));

        Assert.True(fight.CommandRetreat());
        return fight.Events.OfType<OpportunityAttack>().Count();
    }

    private static (int AtFleers, int AtChargers) FrozenFreeHits(ResolverFixes fixes)
    {
        int atFleers = 0;
        int atChargers = 0;

        for (ulong seed = 1; seed <= 400; seed++)
        {
            var frozenUntil = new Dictionary<WarriorId, double>();
            var fleeing = new HashSet<WarriorId>();

            foreach (BattleEvent e in Fight(Melee(), new SeededRandom(seed), fixes).Run().Events)
            {
                switch (e)
                {
                    case WarriorStunned s:
                        frozenUntil[s.Defender] = s.AtSeconds + s.Seconds;
                        break;
                    case AttackCaught c:
                        frozenUntil[c.Attacker] = c.AtSeconds + c.BindSeconds;
                        break;
                    case RetreatStarted r:
                        fleeing.Add(r.Warrior);
                        break;

                    // The last tick is left out: he may have come to himself earlier in it than the hit.
                    case OpportunityAttack o when frozenUntil.TryGetValue(o.Attacker, out double until)
                                                  && o.AtSeconds < until - 0.06:
                        if (fleeing.Contains(o.Defender))
                        {
                            atFleers++;
                        }
                        else
                        {
                            atChargers++;
                        }

                        break;
                }
            }
        }

        return (atFleers, atChargers);
    }

    // ------------------------------------------------------------------ 3. the crowd

    /// <summary>A dead man is on nobody: his comrade is free to take the enemy he was on.</summary>
    [Fact]
    public void ADeadComradeCrowdsNobody()
    {
        Assert.Equal(Enemy, TargetAfterTheComradeFalls(ResolverFixes.Crowd));
        Assert.Equal(OtherEnemy, TargetAfterTheComradeFalls(ResolverFixes.None));
    }

    /// <remarks>
    /// Only the crowd weighs, and a tie goes to the first enemy: the first man takes the first enemy, the
    /// second is turned to the other one, and when the first man falls nothing keeps the second away.
    /// </remarks>
    private static WarriorId? TargetAfterTheComradeFalls(ResolverFixes fixes)
    {
        BattleSetup setup = new(
            [
                TestBuilders.Warrior(1, health: 1),
                TestBuilders.Warrior(2, health: 100000, accuracy: 0, strength: 0),
            ],
            [TestBuilders.Warrior(101, health: 100000), TestBuilders.Warrior(102, health: 100000)])
        {
            Tuning = TestBuilders.PointBlank with
            {
                TargetDistanceWeight = 0,
                TargetWoundedWeight = 0,
                TargetExposedWeight = 0,
                TargetStickiness = 0,
                BaseDismembermentChance = 0,
                BaseStunChance = 0,
            },
        };

        EngineFight fight = Fight(setup, new SeededRandom(3), fixes);
        StepUntil(fight, () => fight.SnapshotOf(First).State is CombatState.Dead);
        Assert.Equal(OtherEnemy, fight.SnapshotOf(Second).TargetId);

        double fell = fight.ElapsedSeconds;
        StepUntil(fight, () => fight.ElapsedSeconds > fell + 6);
        return fight.SnapshotOf(Second).TargetId;
    }

    // ------------------------------------------------------------------ 4. the yield

    /// <summary>A side whose last man yielded is alive: a withdrawal, not a rout.</summary>
    [Fact]
    public void AMatchYieldedIsAWithdrawal()
    {
        Assert.Equal(BattleOutcome.PlayerWithdrawal, Yielding(ResolverFixes.Yield).Outcome);
        Assert.Equal(BattleOutcome.PlayerWipe, Yielding(ResolverFixes.None).Outcome);
    }

    /// <summary>A match in which every man fell is still a rout.</summary>
    [Fact]
    public void AMatchDiedInIsStillARout()
    {
        BattleResult result = Yielding(ResolverFixes.All, nerve: false);

        Assert.All(result.Summaries.Where(s => s.Team == EngineFight.PlayerTeam), s => Assert.True(s.Died));
        Assert.Equal(BattleOutcome.PlayerWipe, result.Outcome);
    }

    private static BattleResult Yielding(ResolverFixes fixes, bool nerve = true)
    {
        BattleSetup setup = new(
            [TestBuilders.Warrior(1, health: 30, aggression: 20)],
            [TestBuilders.Warrior(101, health: 400, accuracy: 90, strength: 60)])
        {
            Tuning = TestBuilders.PointBlank with
            {
                BasePanicChance = nerve ? 1 : 0,
                PanicHealthShare = 1,
                WillPanicResistance = 0,
            },
            Match = true,
        };

        BattleResult result = Fight(setup, new SeededRandom(7), fixes).Run();
        Assert.Equal(nerve, result.SummaryFor(First).FinalState is CombatState.Yielded);
        return result;
    }

    // ------------------------------------------------------------------ 5. the charge's count

    /// <summary>The charge's price counts the free hits on the run, and none of the retreat's.</summary>
    [Fact]
    public void TheChargeCountLeavesTheRetreatOut()
    {
        (int counted, int onTheRun, int onTheWayOut) = FreeHitCount(ResolverFixes.All);
        Assert.True(onTheRun > 0 && onTheWayOut > 0);
        Assert.Equal(onTheRun, counted);

        (counted, onTheRun, onTheWayOut) = FreeHitCount(ResolverFixes.All & ~ResolverFixes.ChargeCount);
        Assert.Equal(onTheRun + onTheWayOut, counted);
    }

    private static (int Counted, int OnTheRun, int OnTheWayOut) FreeHitCount(ResolverFixes fixes)
    {
        int counted = 0;
        int onTheRun = 0;
        int onTheWayOut = 0;

        for (ulong seed = 1; seed <= 100; seed++)
        {
            BattleResult result = Fight(Melee(), new SeededRandom(seed), fixes).Run();
            counted += result.Summaries.Sum(s => s.ChargeOpportunitiesTaken);

            var fleeing = new HashSet<WarriorId>();
            foreach (BattleEvent e in result.Events)
            {
                if (e is RetreatStarted r)
                {
                    fleeing.Add(r.Warrior);
                }
                else if (e is OpportunityAttack o)
                {
                    _ = fleeing.Contains(o.Defender) ? onTheWayOut++ : onTheRun++;
                }
            }
        }

        return (counted, onTheRun, onTheWayOut);
    }

    // ------------------------------------------------------------------ beds

    /// <summary>The catch always holds and binds; the other branches of a blow are off.</summary>
    private static CombatTuning CatchOnly { get; } = TestBuilders.PointBlank with
    {
        BaseCatchChance = 1.0,
        BaseDismembermentChance = 0,
        BaseStunChance = 0,
        CatchDisarmChance = 0,
    };

    /// <summary>A catching man against one who swings at once and would slip every counter he may.</summary>
    private static BattleSetup CatchBout() => new(
        [
            TestBuilders.Warrior(
                1,
                health: 4000,
                stamina: 10000,
                weapon: new Weapon("Test-Jitte", WeaponClass.Blunt, 4, TwoHanded: false, AttackSeconds: 0.5) { CatchSkill = 1 },
                klass: WarriorClass.Torite),
        ],
        [
            TestBuilders.Warrior(
                101,
                health: 4000,
                aggression: 100,
                evasion: 100,
                stamina: 10000,
                weapon: new Weapon("Test-Katana", WeaponClass.Cutting, 30, TwoHanded: false, AttackSeconds: 1.0)),
        ])
    {
        Tuning = CatchOnly,
    };

    /// <summary>A club that stuns on every blow against a man who outlives it.</summary>
    private static BattleSetup StunBout() => new(
        [
            TestBuilders.Warrior(
                1,
                health: 4000,
                aggression: 100,
                weapon: new Weapon("Test-Tetsubo", WeaponClass.Blunt, 60, TwoHanded: false, AttackSeconds: 1.0)),
        ],
        [TestBuilders.Warrior(101, health: 400, aggression: 0)])
    {
        Tuning = CatchOnly with { BaseStunChance = 1, StunSeverityThreshold = 0, StunDisarmChance = 0 },
    };

    /// <summary>Four men a side with clubs, a hook and a throw: every rule here comes up in it.</summary>
    private static BattleSetup Melee(ArenaGround ground = ArenaGround.Slide) => new(
        [
            TestBuilders.Warrior(1, weapon: Weapon.Tetsubo(), aggression: 90, evasion: 30),
            TestBuilders.Warrior(2, weapon: Weapon.Jitte(), aggression: 60, evasion: 20, klass: WarriorClass.Torite),
            TestBuilders.Warrior(3, weapon: Weapon.Katana(), aggression: 100, speed: 80),
            TestBuilders.Warrior(4, weapon: Weapon.Yari(), aggression: 100, speed: 70),
        ],
        [
            TestBuilders.Warrior(101, weapon: Weapon.Tetsubo(), aggression: 90, evasion: 30),
            TestBuilders.Warrior(102, weapon: Weapon.Jitte(), aggression: 60, evasion: 20, klass: WarriorClass.Torite),
            TestBuilders.Warrior(103, weapon: Weapon.Katana(), aggression: 100, speed: 80),
            TestBuilders.Warrior(104, weapon: Weapon.Nodachi(), aggression: 100, speed: 70),
        ])
    {
        Tuning = CombatTuning.Default with { Ground = ground },
    };

    private static void StepUntil(EngineFight fight, Func<bool> reached)
    {
        while (!reached())
        {
            Assert.True(fight.Step(), "The fight ended before the moment the test waits for.");
        }
    }
}
