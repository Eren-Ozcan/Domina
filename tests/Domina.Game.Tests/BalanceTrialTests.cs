using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;
using Domina.Game.Combat;

namespace Domina.Game.Tests;

/// <summary>
/// The balance trial's three rules of the fight (<see cref="TrialRules"/>, No. 2, 3 and 4;
/// docs/engine-bed/2026-12-balance-trial/), and a trial term's journal walked again.
/// </summary>
/// <remarks>Every rule is read twice, with its flag and without it: the second reading is today's game.</remarks>
public class BalanceTrialTests
{
    private static readonly WarriorId One = new(1);
    private static readonly WarriorId Enemy = new(101);

    /// <summary>A two-handed weapon; its block quality is the whole 1.0.</summary>
    private static Weapon Haft { get; } = RuleFixtures.Blade() with { Name = "Test haft", TwoHanded = true };

    // ------------------------------------------------------------------ off is today's game

    /// <summary>
    /// The reference resolver has none of the rules, and with the flags off the engine's fight is still that one:
    /// here on men with everything the rules look at, an eye and an arm gone and the heavy plates on.
    /// </summary>
    [Fact]
    public void WithTheFlagsOffItIsTheOldFight()
    {
        int moved = 0;
        for (ulong seed = 1; seed <= 100; seed++)
        {
            BattleResult reference = new Domina.Core.Combat.Battle(Maimed(), new SeededRandom(seed)).Run();
            BattleResult off = new EngineFight(
                Maimed(), new SeededRandom(seed), GodotFightRunner.GroundFor(CombatTuning.Default), ResolverFixes.None).Run();

            Assert.Equal(reference.Events, off.Events);
            Assert.Equal(reference.Summaries, off.Summaries);

            BattleResult on = new EngineFight(
                Maimed() with { Trial = TrialRulesText.InTheFight },
                new SeededRandom(seed),
                GodotFightRunner.GroundFor(CombatTuning.Default),
                ResolverFixes.None).Run();
            moved += on.Events.SequenceEqual(reference.Events) ? 0 : 1;
        }

        Assert.True(moved > 50, $"The rules moved only {moved} fights of 100: the reading proves nothing.");
    }

    /// <summary>A rule touches nothing but its own subject: whole men in plain kit fight the old fight under No. 2 and 3.</summary>
    [Theory]
    [InlineData(TrialRules.ShoulderBlock)]
    [InlineData(TrialRules.EyeHitRate)]
    public void ARuleWithNothingToActOnChangesNothing(TrialRules rule)
    {
        // No limb comes off here, so no eye is lost in the fight either.
        BattleSetup setup = Melee(Armor.Medium()) with { Tuning = CombatTuning.Default with { BaseDismembermentChance = 0 } };
        for (ulong seed = 1; seed <= 60; seed++)
        {
            Assert.Equal(
                new Battle(setup, new SeededRandom(seed)).Run().Events,
                new Battle(setup with { Trial = rule }, new SeededRandom(seed)).Run().Events);
        }
    }

    private static BattleSetup Melee(Armor armor) => new(
        [.. Enumerable.Range(1, 3).Select(i => TestBuilders.Warrior(i, defense: 40, evasion: 20, weapon: Weapon.Katana(), armor: armor))],
        [.. Enumerable.Range(101, 3).Select(i => TestBuilders.Warrior(i, defense: 40, evasion: 20, weapon: Haft, armor: armor))]);

    private static BattleSetup Maimed()
    {
        BattleSetup setup = Melee(Armor.Heavy());
        setup.PlayerSide[0].AddDisability(BodyPart.Eye);
        setup.PlayerSide[1].AddDisability(BodyPart.OffArm);
        setup.EnemySide[0].AddDisability(BodyPart.LeftLeg);
        return setup;
    }

    // ------------------------------------------------------------------ No. 2, the shoulder plates

    /// <summary>A pair of heavy arm pieces adds its share to a block, one of them half of it, and lesser ones nothing.</summary>
    [Fact]
    public void TheShoulderPlatesCarryAShareOfTheBlock()
    {
        double held = CombatTuning.Default.BlockDamageReduction;
        double bonus = CombatTuning.Default.ShoulderBlockBonus;
        double bare = Blocked(TrialRules.ShoulderBlock, Armor.None());
        Armor pair = Plates(ArmorPiece.HeavyKote, ArmorPiece.HeavyKote);

        Assert.Equal((1 - (held * (1 + bonus))) / (1 - held), Blocked(TrialRules.ShoulderBlock, pair) / bare, 6);
        Assert.Equal(
            (1 - (held * (1 + (bonus / 2)))) / (1 - held),
            Blocked(TrialRules.ShoulderBlock, Plates(ArmorPiece.HeavyKote, ArmorPiece.Kote)) / bare,
            6);
        Assert.Equal(bare, Blocked(TrialRules.ShoulderBlock, Plates(ArmorPiece.Kote, ArmorPiece.Kote)), 6);

        Assert.Equal(bare, Blocked(TrialRules.All & ~TrialRules.ShoulderBlock, pair), 6);
    }

    /// <summary>A plate that has broken holds nothing.</summary>
    [Fact]
    public void ABrokenPlateCarriesNothing()
    {
        Warrior man = TestBuilders.Warrior(1, armor: Armor.Heavy());
        Armour worn = new(man, CombatTuning.Default);
        Assert.Equal(1, worn.Shoulders);

        Assert.True(worn.Absorb(HitLocation.OffArm, 1e6));

        Assert.Equal(0.5, worn.Shoulders);
    }

    /// <summary>However large the share is asked to be, a block holds the blow and no more: a point still gets by, as ever.</summary>
    [Fact]
    public void ABlockHoldsAtMostTheWholeBlow() =>
        Assert.Equal(1, Blocked(TrialRules.ShoulderBlock, Plates(ArmorPiece.HeavyKote, ArmorPiece.HeavyKote), bonus: 1));

    private static Armor Plates(ArmorPiece sword, ArmorPiece off) => Armor.None() with { SwordArm = sword, OffArm = off };

    /// <summary>What the first blow met in the stance still does.</summary>
    private static double Blocked(TrialRules trial, Armor armor, double? bonus = null)
    {
        CombatTuning tuning = RuleFixtures.OneRule with
        {
            StartOffsetX = 30,
            MaxBlockChance = 1,
            ShoulderBlockBonus = bonus ?? CombatTuning.Default.ShoulderBlockBonus,
        };
        BattleSetup setup = new(
            [TestBuilders.Warrior(1, health: 4000, aggression: 0, defense: 100, armor: armor, weapon: Haft)],
            [TestBuilders.Warrior(101, health: 4000, aggression: 100, weapon: RuleFixtures.Blade())])
        {
            Tuning = tuning,
            Trial = trial,
        };

        var fight = new Battle(setup, new FixedRandom(0));
        RuleFixtures.StepUntil(fight, f => f.Events.OfType<AttackBlocked>().Any());
        AttackBlocked met = fight.Events.OfType<AttackBlocked>().First();
        Assert.Equal(One, met.Defender);
        return met.Damage;
    }

    // ------------------------------------------------------------------ No. 3, the eye

    /// <summary>One eye leaves three quarters of the hit chance itself; without the rule nearly all of it.</summary>
    [Fact]
    public void ALostEyeTakesAQuarterOfTheHitRate()
    {
        CombatTuning t = CombatTuning.Default;
        double whole = t.BaseHitChance + (60 * t.AccuracyHitBonus);

        Assert.Equal(0.75 * whole, HitChance(TrialRules.EyeHitRate, BodyPart.Eye), 3);
        Assert.Equal(t.BaseHitChance + (45 * t.AccuracyHitBonus), HitChance(TrialRules.All & ~TrialRules.EyeHitRate, BodyPart.Eye), 3);
        Assert.Equal(whole, HitChance(TrialRules.EyeHitRate, null), 3);
    }

    /// <summary>The chance of the first blow, found by handing the fight ever smaller dice until it lands.</summary>
    private static double HitChance(TrialRules trial, BodyPart? lost)
    {
        BattleSetup Setup()
        {
            BattleSetup setup = Duel(RuleFixtures.OneRule, RuleFixtures.Raised) with { Trial = trial };
            if (lost is BodyPart part)
            {
                setup.PlayerSide[0].AddDisability(part);
            }

            return setup;
        }

        return Threshold(Setup, e => e is AttackLanded, e => e is AttackMissed, () => new PlacedGround(new(940, 210), new(980, 210)));
    }

    private static double Threshold(
        Func<BattleSetup> setup, Predicate<BattleEvent> hit, Predicate<BattleEvent> miss, Func<PlacedGround> ground)
    {
        double lands = 0;
        double misses = 1;
        while (misses - lands > 1e-5)
        {
            double die = (lands + misses) / 2;
            var fight = new Battle(setup(), new FixedRandom(die), ground());
            RuleFixtures.StepUntil(fight, f => f.Events.Any(e => hit(e) || miss(e)));
            if (hit(fight.Events.First(e => hit(e) || miss(e))))
            {
                lands = die;
            }
            else
            {
                misses = die;
            }
        }

        return lands;
    }

    /// <summary>A throw is a hit die too.</summary>
    [Fact]
    public void ALostEyeTakesAQuarterOfAThrowToo()
    {
        Losses whole = OneMan(TrialRules.EyeHitRate);
        Losses oneEyed = OneMan(TrialRules.EyeHitRate, BodyPart.Eye);

        Assert.Equal(whole.HitAccuracy, oneEyed.HitAccuracy, 9);
        Assert.Equal(0.75, oneEyed.HitShare);
        Assert.Equal(0.75 * ThrowChance(whole), ThrowChance(oneEyed), 3);
    }

    /// <summary>The chance of the first throw in the fight itself, found as the blow's is.</summary>
    [Theory]
    [InlineData(TrialRules.EyeHitRate, 0.75)]
    [InlineData(TrialRules.None, 0.90)]
    public void AOneEyedMansThrowInTheFight(TrialRules trial, double shareAtMost)
    {
        double share = FirstThrow(trial, BodyPart.Eye) / FirstThrow(trial, null);
        Assert.InRange(share, shareAtMost == 0.75 ? 0.749 : 0.85, shareAtMost == 0.75 ? 0.751 : 0.99);
    }

    private static double FirstThrow(TrialRules trial, BodyPart? lost) => Threshold(
        () =>
        {
            Warrior thrower = TestBuilders.Warrior(1, health: 4000, thrown: ThrownWeapon.Shuriken());
            if (lost is BodyPart part)
            {
                thrower.AddDisability(part);
            }

            return new BattleSetup([thrower], [TestBuilders.Warrior(101, health: 4000, weapon: RuleFixtures.Raised)])
            {
                Tuning = RuleFixtures.OneRule,
                Trial = trial,
            };
        },
        e => e is ProjectileHit,
        e => e is ProjectileMissed,
        () => new PlacedGround(new(800, 210), new(1100, 210)));

    private static double ThrowChance(Losses thrower)
    {
        Throwing hand = new(
            TestBuilders.Warrior(1, thrown: ThrownWeapon.Shuriken()),
            CombatTuning.Default,
            FieldRules.Of(new BattleSetup([], [])));
        return Enumerable.Range(1, 9999)
            .Select(i => i / 10000.0)
            .Last(die => hand.Lands(ThrownWeapon.Shuriken(), thrower.HitAccuracy, 200, true, new FixedRandom(die), thrower.HitShare));
    }

    /// <summary>The catch reads Accuracy, and the table speaks of the hit rate alone: his hook is as it was.</summary>
    [Fact]
    public void TheCatchStillReadsTheLoweredAccuracy() =>
        Assert.Equal(OneMan(TrialRules.None, BodyPart.Eye).Stats.Accuracy, OneMan(TrialRules.EyeHitRate, BodyPart.Eye).Stats.Accuracy);

    private static Losses OneMan(TrialRules trial, BodyPart? lost = null)
    {
        Warrior man = TestBuilders.Warrior(1);
        if (lost is BodyPart part)
        {
            man.AddDisability(part);
        }

        return new Losses(man.EffectiveStats, man.Disabilities, trial);
    }

    // ------------------------------------------------------------------ No. 4, a limb at once

    /// <summary>A part lost in the fight costs at once what the next fight would have taken for it.</summary>
    [Theory]
    [InlineData(BodyPart.SwordArm, TrialRules.LimbAtOnce)]
    [InlineData(BodyPart.OffArm, TrialRules.LimbAtOnce)]
    [InlineData(BodyPart.LeftLeg, TrialRules.LimbAtOnce)]
    [InlineData(BodyPart.Eye, TrialRules.LimbAtOnce)]
    [InlineData(BodyPart.Eye, TrialRules.LimbAtOnce | TrialRules.EyeHitRate)]
    public void APartLostNowIsThePartMissingNextTime(BodyPart part, TrialRules trial)
    {
        Losses next = OneMan(trial, part);
        Losses now = OneMan(trial);
        Losses without = OneMan(trial & ~TrialRules.LimbAtOnce);
        WarriorStats before = now.Stats;

        Assert.True(now.Suffer(part));
        Assert.Equal(next.Stats, now.Stats);
        Assert.Equal(next.HitShare, now.HitShare);
        Assert.Equal(next.HitAccuracy, now.HitAccuracy);
        Assert.NotEqual(before, now.Stats);

        Assert.False(without.Suffer(part));
        Assert.Equal(before, without.Stats);
    }

    /// <summary>In the fight itself: after the arm goes his blows are the weaker ones.</summary>
    [Fact]
    public void AManWhoLosesHisSwordArmStrikesWeakerFromThatMomentOn()
    {
        CombatTuning t = CombatTuning.Default;
        double whole = 1 + (0.40 * t.StrengthDamageBonusAtMax);
        double maimed = 1 + (0.40 * 0.65 * t.StrengthDamageBonusAtMax);

        Assert.Equal(maimed / whole, AfterOverBefore(TrialRules.LimbAtOnce), 6);
        Assert.Equal(1, AfterOverBefore(TrialRules.All & ~TrialRules.LimbAtOnce), 6);
    }

    /// <summary>His blow after the sword arm went, over his blow before it.</summary>
    private static double AfterOverBefore(TrialRules trial)
    {
        (EngineFight fight, double at) = ALostArm(trial, RuleFixtures.Blade(), BodyPart.SwordArm);
        List<AttackLanded> his = [.. fight.Events.OfType<AttackLanded>().Where(e => e.Attacker == Enemy)];

        return his.First(e => e.AtSeconds > at).Damage / his.Last(e => e.AtSeconds < at).Damage;
    }

    /// <summary>A lost arm takes a two-handed weapon out of his hands; a one-handed one he keeps.</summary>
    [Fact]
    public void AManWhoLosesAnArmCannotHoldATwoHander()
    {
        Assert.True(Disarmed(TrialRules.LimbAtOnce, Haft));
        Assert.False(Disarmed(TrialRules.All & ~TrialRules.LimbAtOnce, Haft));
        Assert.False(Disarmed(TrialRules.LimbAtOnce, RuleFixtures.Blade()));

        static bool Disarmed(TrialRules trial, Weapon weapon) =>
            ALostArm(trial, weapon, BodyPart.OffArm).Fight.SnapshotOf(Enemy).Disarmed;
    }

    /// <summary>A fight in which the enemy has struck, lost this arm and struck again.</summary>
    private static (EngineFight Fight, double At) ALostArm(TrialRules trial, Weapon weapon, BodyPart arm)
    {
        CombatTuning tuning = RuleFixtures.OneRule with { BaseDismembermentChance = 0.3, GrievousSeverityThreshold = 0 };
        for (ulong seed = 1; seed <= 2000; seed++)
        {
            BattleSetup setup = Duel(tuning, weapon) with { Trial = trial };
            var fight = new EngineFight(setup, new SeededRandom(seed), new PlacedGround(new(940, 210), new(980, 210)));
            while (fight.ElapsedSeconds < 12 && fight.Step())
            {
            }

            WarriorDismembered? lost = fight.Events.OfType<WarriorDismembered>().FirstOrDefault();
            if (lost is null || lost.Warrior != Enemy || lost.Part != arm || fight.IsFinished
                || fight.Events.OfType<WarriorDismembered>().Count() > 1)
            {
                continue;
            }

            List<AttackLanded> his = [.. fight.Events.OfType<AttackLanded>().Where(e => e.Attacker == Enemy)];
            if (his.Exists(e => e.AtSeconds < lost.AtSeconds) && his.Exists(e => e.AtSeconds > lost.AtSeconds))
            {
                return (fight, lost.AtSeconds);
            }
        }

        throw new InvalidOperationException("No such fight.");
    }

    private static BattleSetup Duel(CombatTuning tuning, Weapon enemyWeapon) => new(
        [TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Blade(damage: 60))],
        [TestBuilders.Warrior(101, health: 4000, weapon: enemyWeapon)])
    {
        Tuning = tuning with { StartOffsetX = 30, MaxBlockChance = 0 },
    };

    // ------------------------------------------------------------------ the reference resolver

    /// <summary>The frozen resolver refuses a fight under a rule it does not have, rather than fight another one.</summary>
    [Fact]
    public void TheReferenceResolverRefusesTheTrial() =>
        Assert.Throws<ArgumentException>(() => CoreFightRunner.Instance.Fight(
            Melee(Armor.None()) with { Trial = TrialRules.LimbAtOnce }, new SeededRandom(1)));

    // ------------------------------------------------------------------ a trial term, walked again

    /// <summary>
    /// A term under the whole trial, with fights off the open field, is walked again faithfully from its journal;
    /// and with the fight's line silenced it comes out another fight, which is what shows the line is read.
    /// </summary>
    [Fact]
    public void ATrialTermsJournalIsWalkedAgain()
    {
        int offTheOpenField = 0;
        int parted = 0;

        for (ulong seed = 1; seed <= 25; seed++)
        {
            DojoState dojo = NewGame.Create(seed, trial: TrialRules.All);
            EncounterOffer offer = Fight(dojo, seed);
            string written = dojo.Journal.ToJsonl();
            MoveJournal journal = MoveJournal.Parse(written);
            Move line = journal.Moves.Single(m => m.Kind == MoveKind.Fight);

            Assert.Equal(TrialRules.All, journal.Trial);
            Assert.Equal("1,2,3,4,12a,12b,18", line.Text(MoveReplay.TrialArg));
            Assert.Equal(offer.Field == FieldFeature.Open ? null : offer.Field.ToString(), line.Text(MoveReplay.FieldArg));

            ReplayReport report = MoveReplay.Run(journal, engine: EngineFightRunner.Instance);
            Assert.True(report.Faithful, report.Describe());
            Assert.Empty(report.Skipped);

            if (offer.Field != FieldFeature.Open)
            {
                offTheOpenField++;
                string silenced = written.Replace($"\"field\":\"{offer.Field}\"", "\"field\":null", StringComparison.Ordinal);
                Assert.NotEqual(written, silenced);
                parted += MoveReplay.Run(MoveJournal.Parse(silenced), engine: EngineFightRunner.Instance).Faithful ? 0 : 1;
            }
        }

        Assert.True(offTheOpenField >= 4, $"Only {offTheOpenField} of 25 jobs were off the open field.");
        Assert.True(parted > 0, "Without the field's word the replays still agree.");
    }

    /// <summary>A replay fights every line under the rules and on the ground the line names, a contract's too.</summary>
    [Fact]
    public void AReplayedFightIsHandedItsLinesRules()
    {
        DojoState dojo = NewGame.Create(3, trial: TrialRules.All);
        Fight(dojo, 3);
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(3)];
        new Expedition(fighter: EngineFightRunner.Instance).SendToBounty(dojo, dojo.Bounty!, party, 90ul);
        string written = dojo.Journal.ToJsonl();

        Assert.Equal([TrialRulesText.InTheFight, TrialRulesText.InTheFight], Replayed(written));
        Assert.Equal(
            [TrialRules.None, TrialRules.None],
            Replayed(written.Replace("\"trial\":\"1,2,3,4,12a,12b,18\"", "\"trial\":null", StringComparison.Ordinal)));

        static List<TrialRules> Replayed(string journal)
        {
            Keeper runner = new();
            MoveReplay.Run(MoveJournal.Parse(journal), engine: runner);
            return runner.Seen;
        }
    }

    private sealed class Keeper : IFightRunner
    {
        public List<TrialRules> Seen { get; } = [];

        public BattleResult Fight(BattleSetup setup, IRandomSource random)
        {
            Seen.Add(setup.Trial);
            return EngineFightRunner.Instance.Fight(setup, random);
        }
    }

    /// <summary>A run from before the trial, played on under it: the days before the change replay under none.</summary>
    [Fact]
    public void ATermThatWentOverToTheTrialIsWalkedAgain()
    {
        for (ulong seed = 1; seed <= 15; seed++)
        {
            DojoState dojo = NewGame.Create(seed);
            Fight(dojo, seed);
            Assert.DoesNotContain("trial\":\"", dojo.Journal.ToJsonl(), StringComparison.Ordinal);

            dojo.SetTrial(TrialRules.All);
            dojo.SetTrial(TrialRules.All);
            dojo.Decline();

            MoveJournal journal = MoveJournal.Parse(dojo.Journal.ToJsonl());
            Assert.Equal(TrialRules.None, journal.Trial);
            Assert.Single(journal.Moves, m => m.Kind == MoveKind.SetTrial);

            ReplayReport report = MoveReplay.Run(journal, engine: EngineFightRunner.Instance);
            Assert.True(report.Faithful, report.Describe());
            Assert.Equal(TrialRules.All, report.Dojo.Trial);
        }
    }

    private static EncounterOffer Fight(DojoState dojo, ulong seed)
    {
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 3)];
        BattleSetup setup = Expedition.Prepare(dojo, offer, party);
        Assert.Equal(offer.Field, setup.Field);
        Assert.Equal(dojo.Trial & TrialRulesText.InTheFight, setup.Trial);
        new Expedition(fighter: EngineFightRunner.Instance).Send(dojo, offer, party, seed + 70);
        return offer;
    }

    /// <summary>The eye, whose number the GDD gives, and the two rules the user approved; no other.</summary>
    [Fact]
    public void TheGameIsPlayedUnderTheRulesTheGddHoldsAndNoOther() =>
        Assert.Equal(TrialRules.EyeHitRate | TrialRules.StrandedCloses | TrialRules.UnpaidLeave, BalanceTrial.Played);
}
