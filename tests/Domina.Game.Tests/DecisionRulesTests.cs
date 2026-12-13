using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;
using Domina.Game.Combat;

namespace Domina.Game.Tests;

/// <summary>
/// The rules of the fight the user decided on 2026-12-23 (<see cref="TrialRules"/>, No. 1, 12 and 18;
/// docs/engine-bed/2026-12-decisions/), the order on the bridge, and the disarmed man as he behaves today.
/// </summary>
/// <remarks>Every rule is read twice, with its flag and without it: the second reading is the older game.</remarks>
public class DecisionRulesTests
{
    private const double MiddleX = 960;
    private const double MiddleY = 210;

    private static readonly WarriorId One = new(1);
    private static readonly WarriorId Enemy = new(101);

    private static ArenaPoint At(double x) => new(x, MiddleY);

    private static EngineFight Fight(BattleSetup setup, IRandomSource random, params ArenaPoint[] places) =>
        new(setup, random, places.Length == 0 ? GodotFightRunner.GroundFor(setup.Tuning) : new PlacedGround(places));

    private static void StepUntil(EngineFight fight, Func<bool> happened)
    {
        for (int i = 0; i < 2400 && !happened() && fight.Step(); i++)
        {
        }

        Assert.True(happened(), "It never happened.");
    }

    // ------------------------------------------------------------------ No. 1, the bind and the recovery

    /// <summary>A caught man serves the bind, and then the recovery of the swing that was caught.</summary>
    [Fact]
    public void ACaughtManServesHisRecoveryAfterTheBind()
    {
        CombatTuning t = CombatTuning.Default;
        double recovery = 1.0 * (1 - t.WindupFraction);

        (CombatState after, double seconds) = AfterTheBind(TrialRules.BindThenRecovery);
        Assert.Equal(CombatState.AttackRecovery, after);
        Assert.InRange(seconds, recovery - (2 * t.TickSeconds), recovery + (2 * t.TickSeconds));

        Assert.Equal(CombatState.Idle, AfterTheBind(TrialRules.None).State);
        Assert.Equal(CombatState.Idle, AfterTheBind(TrialRules.All & ~TrialRules.BindThenRecovery).State);
    }

    /// <summary>What the first caught man goes into when the bind lets go, and for how long.</summary>
    private static (CombatState State, double Seconds) AfterTheBind(TrialRules trial)
    {
        BattleSetup setup = new(
            [
                TestBuilders.Warrior(
                    1,
                    health: 4000,
                    stamina: 10_000,
                    weapon: RuleFixtures.Raised with { CatchSkill = 1 },
                    klass: WarriorClass.Torite),
            ],
            [TestBuilders.Warrior(101, health: 4000, stamina: 10_000, weapon: RuleFixtures.Blade(attackSeconds: 1.0))])
        {
            Tuning = RuleFixtures.OneRule with { BaseCatchChance = 1, MaxBlockChance = 0, StallGuardSeconds = 60 },
            Trial = trial,
        };

        EngineFight fight = Fight(setup, new FixedRandom(0.0), At(MiddleX - 40), At(MiddleX + 40));
        CombatState state() => fight.SnapshotOf(Enemy).State;

        StepUntil(fight, () => state() is CombatState.WeaponBound);
        StepUntil(fight, () => state() is not CombatState.WeaponBound);

        CombatState after = state();
        double from = fight.ElapsedSeconds;
        StepUntil(fight, () => state() != after);
        return (after, fight.ElapsedSeconds - from);
    }

    // ------------------------------------------------------------------ No. 12, the wind-up and the drop

    /// <summary>A man gathering for a charge slips nothing; without the rule the same blow is slipped.</summary>
    /// <remarks>
    /// The enemy is stood beside him by hand once he has begun. Left to walk he would not have got there: a man
    /// only gathers when nobody can reach him before he is done.
    /// </remarks>
    [Fact]
    public void NobodySlipsABlowWhileHeGathers()
    {
        Assert.False(SlipsWhileGathering(TrialRules.NoWindupDodge));
        Assert.True(SlipsWhileGathering(TrialRules.None));
        Assert.True(SlipsWhileGathering(TrialRules.All & ~TrialRules.NoWindupDodge));
    }

    private static bool SlipsWhileGathering(TrialRules trial)
    {
        BattleSetup setup = new(
            [TestBuilders.Warrior(1, health: 4000, aggression: 100, evasion: 100, weapon: RuleFixtures.Blade())],
            [TestBuilders.Warrior(101, health: 4000, aggression: 0, weapon: RuleFixtures.Blade())])
        {
            Tuning = RuleFixtures.OneRule with
            {
                ChargeChanceAtMaxAggression = 1,
                ChargeWindupSeconds = 2,
                MaxBlockChance = 0,
            },
            Trial = trial,
        };

        var ground = new PlacedGround(At(MiddleX - 700), At(MiddleX + 700));
        var fight = new EngineFight(setup, new FixedRandom(0.0), ground);
        StepUntil(fight, () => fight.SnapshotOf(One).State is CombatState.ChargeWindup);

        double began = fight.ElapsedSeconds;
        ground.Place(1, At(MiddleX - 640));
        while (fight.ElapsedSeconds < began + 10
            && !fight.Events.Any(e => e is AttackDodged { Defender.Value: 1 } or AttackLanded { Defender.Value: 1 })
            && fight.Step())
        {
        }

        return fight.Events.First(e => e is AttackDodged { Defender.Value: 1 } or AttackLanded { Defender.Value: 1 }) is AttackDodged;
    }

    /// <summary>A man on the run keeps slipping blows at his normal rate, with the rule as without it.</summary>
    [Fact]
    public void AManOnTheRunStillSlips() => Assert.True(Slipped(TrialRules.NoWindupDodge).Running > 0);

    private static (int Gathering, int Running) Slipped(TrialRules trial)
    {
        Warrior man(int id) => TestBuilders.Warrior(
            id, health: 300, aggression: 100, evasion: 100, stamina: 1000, speed: 70, weapon: id % 2 == 0 ? Weapon.Yari() : Weapon.Katana());
        BattleSetup setup = new([man(1), man(2), man(3), man(4)], [man(101), man(102), man(103), man(104)])
        {
            Tuning = CombatTuning.Default with { BasePanicChance = 0 },
            Trial = trial,
        };

        int gathering = 0;
        int running = 0;
        for (ulong seed = 1; seed <= 150; seed++)
        {
            Dictionary<WarriorId, bool> charging = [];
            foreach (BattleEvent e in Fight(setup, new SeededRandom(seed)).Run().Events)
            {
                switch (e)
                {
                    case ChargeStarted c:
                        charging[c.Warrior] = false;
                        break;
                    case ChargeLaunched c:
                        charging[c.Warrior] = true;
                        break;
                    case ChargeBroken c:
                        charging.Remove(c.Warrior);
                        break;
                    case ChargeConnected c:
                        charging.Remove(c.Warrior);
                        break;
                    case ChargeMissed c:
                        charging.Remove(c.Warrior);
                        break;
                    case WarriorStunned s:
                        charging.Remove(s.Defender);
                        break;
                    case AttackDodged d when charging.TryGetValue(d.Defender, out bool ran):
                        gathering += ran ? 0 : 1;
                        running += ran ? 1 : 0;
                        break;
                }
            }
        }

        return (gathering, running);
    }

    /// <summary>A dropped weapon lies 250 behind the man struck; without the rule, 220.</summary>
    /// <remarks>Read by where a man has to stand to pick it up: his radius is 5 here.</remarks>
    [Theory]
    [InlineData(TrialRules.DropDistance, 250, true)]
    [InlineData(TrialRules.DropDistance, 220, false)]
    [InlineData(TrialRules.None, 220, true)]
    [InlineData(TrialRules.None, 250, false)]
    public void ADroppedWeaponLandsAsFarOffAsTheBookSays(TrialRules trial, double behind, bool there)
    {
        Armor plate = Armor.Uniform("Test plate", new ArmorPiece("Test piece", 0, 1.0, Weight: 0));
        BattleSetup setup = new(
            [
                TestBuilders.Warrior(1, health: 4000, aggression: 0, weapon: RuleFixtures.Raised, armor: plate),
                TestBuilders.Warrior(2, health: 4000, aggression: 0, weapon: Weapon.Fists()),
            ],
            [TestBuilders.Warrior(101, health: 4000, aggression: 100, weapon: RuleFixtures.Blade())])
        {
            Tuning = RuleFixtures.OneRule with { BaseDisarmChance = 1, MaxBlockChance = 0, WeaponPickupRadius = 5 },
            Trial = trial,
        };

        // The enemy strikes from the right, so his blade flies left, past the man he struck.
        EngineFight fight = Fight(setup, new FixedRandom(0.0), At(MiddleX), At(MiddleX - behind), At(MiddleX + 60));
        StepUntil(fight, () => fight.Events.OfType<WeaponDropped>().Any(d => d.Warrior == Enemy));
        for (int i = 0; i < 5; i++)
        {
            fight.Step();
        }

        Assert.Equal(there, fight.Events.OfType<WeaponPickedUp>().Any(p => p.Warrior == new WarriorId(2)));
    }

    // ------------------------------------------------------------------ No. 18, panic on the bridge

    /// <summary>On the bridge the enemies behind the first one frighten nobody; in the open they do.</summary>
    [Fact]
    public void OnTheBridgeOnlyWhoCanReachHimFrightensHim()
    {
        double inReach = MiddleX + 60;
        double outOfReach = MiddleX + 400;

        Assert.False(Breaks(FieldFeature.Bridge, TrialRules.BridgePanic, inReach, outOfReach));
        Assert.True(Breaks(FieldFeature.Bridge, TrialRules.None, inReach, outOfReach));

        // Two who reach him are two, and off the bridge the rule says nothing.
        Assert.True(Breaks(FieldFeature.Bridge, TrialRules.BridgePanic, inReach, inReach + 20));
        Assert.True(Breaks(FieldFeature.Open, TrialRules.BridgePanic, inReach, outOfReach));
    }

    /// <summary>A man with something to throw reaches him from behind his comrade's back.</summary>
    [Fact]
    public void AThrowerInTheFileCounts() =>
        Assert.True(Breaks(FieldFeature.Bridge, TrialRules.BridgePanic, MiddleX + 60, MiddleX + 250, ThrownWeapon.Shuriken()));

    private static bool Breaks(FieldFeature field, TrialRules trial, double first, double second, ThrownWeapon? thrown = null)
    {
        BattleSetup setup = new(
            [TestBuilders.Warrior(1, health: 4000, weapon: RuleFixtures.Raised)],
            [
                TestBuilders.Warrior(101, health: 4000, weapon: RuleFixtures.Raised),
                TestBuilders.Warrior(102, health: 4000, weapon: RuleFixtures.Raised, thrown: thrown),
            ])
        {
            Tuning = RuleFixtures.OneRule with { BasePanicChance = 1 },
            Field = field,
            Trial = trial,
        };

        EngineFight fight = Fight(setup, new FixedRandom(0.0), At(MiddleX), At(first), At(second));
        while (fight.ElapsedSeconds < 4 && fight.Step())
        {
        }

        return fight.Events.OfType<WarriorPanicked>().Any(p => p.Warrior == One);
    }

    // ------------------------------------------------------------------ No. 19, who stands first

    /// <summary>The bed's orders put the man they name at the head; nobody asks for one, and the roster's stands.</summary>
    [Theory]
    [InlineData(BridgeOrder.Roster, new[] { 1, 2, 3 })]
    [InlineData(BridgeOrder.Strongest, new[] { 2, 3, 1 })]
    [InlineData(BridgeOrder.Weakest, new[] { 1, 3, 2 })]
    [InlineData(BridgeOrder.Healthiest, new[] { 2, 1, 3 })]
    [InlineData(BridgeOrder.Armoured, new[] { 3, 1, 2 })]
    [InlineData(BridgeOrder.ShortestReach, new[] { 2, 3, 1 })]
    public void TheOrderOnTheBridgeIsTheOneAskedFor(BridgeOrder order, int[] file)
    {
        BattleSetup setup = new(
            [
                TestBuilders.Warrior(1, health: 100, strength: 10, weapon: Weapon.Katana(), thrown: ThrownWeapon.Shuriken()),
                TestBuilders.Warrior(2, health: 160, strength: 50, weapon: Weapon.Katana()),
                TestBuilders.Warrior(3, health: 90, strength: 90, weapon: Weapon.Yari(), armor: Armor.Heavy()),
            ],
            [TestBuilders.Warrior(101)])
        {
            Tuning = CombatTuning.Default with { BridgeOrder = order },
            Field = FieldFeature.Bridge,
        };

        Assert.Equal(BridgeOrder.Roster, CombatTuning.Default.BridgeOrder);
        Assert.Equal(
            file,
            Fight(setup, new SeededRandom(1)).Snapshots()
                .Where(s => s.Team == EngineFight.PlayerTeam)
                .OrderByDescending(s => s.Position.X)
                .Select(s => s.Id.Value));

        // Off the bridge nobody's place moves.
        BattleSetup open = setup with { Field = FieldFeature.Open };
        Assert.Equal(
            Fight(open with { Tuning = CombatTuning.Default }, new SeededRandom(3)).Run().Events,
            Fight(open, new SeededRandom(3)).Run().Events);
    }

    // ------------------------------------------------------------------ No. 24, the crowd and the man who fled

    /// <summary>A term in which a crowd condemned a man who got away is walked again to the same death.</summary>
    [Fact]
    public void ACondemnedMansTermIsWalkedAgain()
    {
        int condemned = 0;
        for (ulong seed = 1; seed <= 40; seed++)
        {
            DojoState dojo = NewGame.Create(seed, trial: TrialRules.All);
            List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(dojo.Offer.RequiredPartySize ?? 3)];
            BattleSetup setup = Expedition.Prepare(dojo, dojo.Offer, party);
            EncounterOffer offer = dojo.Offer;

            // The player's own key, a second after the first blow: the journal keeps the press.
            EngineFight fight = Fight(setup, new SeededRandom(seed));
            StepUntil(fight, () => fight.ContactMade);
            double contact = fight.ElapsedSeconds;
            while (fight.ElapsedSeconds < contact + 1 && fight.Step())
            {
            }

            fight.CommandRetreat();
            BattleResult result = fight.Run();

            // A harsher word than any ratio gives, so that forty terms are enough to see it.
            Assert.True(dojo.HearCrowd(0.0, -12, 0.75, mercy: 0.4));
            ExpeditionResult home = new Expedition(fighter: EngineFightRunner.Instance).Settle(dojo, setup, result, offer, seed);
            condemned += home.Aftermath.Warriors.Count(w => w.Condemned);

            ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()), engine: EngineFightRunner.Instance);
            Assert.True(report.Faithful, report.Describe());
            Assert.Equal(
                Domina.Core.Dojo.Save.DojoSaveFile.Write(dojo), Domina.Core.Dojo.Save.DojoSaveFile.Write(report.Dojo));
        }

        Assert.True(condemned > 5, $"Only {condemned} condemned: the reading proves nothing.");
    }

    // ------------------------------------------------------------------ the disarmed man, as he is

    /// <summary>
    /// What a disarmed man does today, written down and not decided here: he goes for a weapon on the ground,
    /// strikes with his fists when an enemy is within their reach, and throws what he carries.
    /// </summary>
    [Fact]
    public void ADisarmedManWalksPunchesAndThrows()
    {
        int punches = 0;
        int throws = 0;
        int fetched = 0;
        for (ulong seed = 1; seed <= 200; seed++)
        {
            Warrior man(int id) => TestBuilders.Warrior(
                id, health: 200, weapon: Weapon.Katana(), armor: Armor.Medium(), thrown: ThrownWeapon.Shuriken());
            BattleSetup setup = new([man(1), man(2)], [man(101), man(102)])
            {
                Tuning = CombatTuning.Default with { BaseDisarmChance = 1, BasePanicChance = 0 },
                Trial = TrialRules.All,
            };

            HashSet<WarriorId> empty = [];
            foreach (BattleEvent e in Fight(setup, new SeededRandom(seed)).Run().Events)
            {
                switch (e)
                {
                    case WeaponDropped d:
                        empty.Add(d.Warrior);
                        break;
                    case WeaponPickedUp p:
                        empty.Remove(p.Warrior);
                        fetched++;
                        break;
                    case ProjectileLaunched l when empty.Contains(l.Attacker):
                        throws++;
                        break;
                    case AttackLanded l when empty.Contains(l.Attacker):
                        punches++;
                        break;
                }
            }
        }

        Assert.True(punches > 0 && throws > 0 && fetched > 0, $"{punches} punches, {throws} throws, {fetched} fetched");
    }
}
