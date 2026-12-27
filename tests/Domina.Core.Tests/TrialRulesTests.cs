using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;

namespace Domina.Core.Tests;

/// <summary>
/// The balance trial's rules of the dojo (<see cref="TrialRules"/>, No. 17, 24, 27, 28 and 29;
/// docs/engine-bed/2026-12-balance-trial/, docs/engine-bed/2026-12-decisions/), and how a set is written down.
/// </summary>
/// <remarks>Every rule is read twice, with its flag and without it: the second reading is today's game.</remarks>
public class TrialRulesTests
{
    // ------------------------------------------------------------------ the set's own words

    [Theory]
    [InlineData("none", TrialRules.None, "none")]
    [InlineData("ALL", TrialRules.All, "1,2,3,4,5,12a,12b,17,18,19,24,27,28,29")]
    [InlineData("12b, 1,12a", TrialRules.BindThenRecovery | TrialRules.NoWindupDodge | TrialRules.DropDistance, "1,12a,12b")]
    [InlineData("24,18", TrialRules.BridgePanic | TrialRules.SurrenderJudged, "18,24")]
    [InlineData("27, 2,3", TrialRules.ShoulderBlock | TrialRules.EyeHitRate | TrialRules.StrandedCloses, "2,3,27")]
    [InlineData("28", TrialRules.UnpaidLeave, "28")]
    [InlineData("29,19,5", TrialRules.UnarmedNoCharge | TrialRules.BridgeHealthFirst | TrialRules.QuietMindNine, "5,19,29")]
    public void ASetIsReadAndWrittenByTheReportsNumbers(string asked, TrialRules set, string written)
    {
        Assert.True(TrialRulesText.TryParse(asked, out TrialRules read));
        Assert.Equal(set, read);
        Assert.Equal(written, TrialRulesText.Format(read));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("6")]
    [InlineData("2,6")]
    [InlineData("12")]
    [InlineData("2,,3")]
    [InlineData("EyeHitRate")]
    public void AnUnknownRuleIsRefused(string? asked) => Assert.False(TrialRulesText.TryParse(asked, out _));

    [Fact]
    public void NobodyIsUnderTheTrialUnlessHeAsks()
    {
        Assert.Equal(TrialRules.None, new DojoState().Trial);
        Assert.Equal(TrialRules.None, NewGame.Create(3).Trial);
        Assert.Equal(TrialRules.None, new BattleSetup([], []).Trial);
    }

    // ------------------------------------------------------------------ No. 29, the size of Quiet mind

    /// <summary>Nine points of will under the rule, six without it, at the same price.</summary>
    [Theory]
    [InlineData(TrialRules.QuietMindNine, 9)]
    [InlineData(TrialRules.None, 6)]
    [InlineData(TrialRules.All & ~TrialRules.QuietMindNine, 6)]
    public void QuietMindIsWorthWhatTheTermsRulesSay(TrialRules trial, double points)
    {
        DojoState dojo = WithACharm(trial);
        Assert.Equal(points, Blessing(dojo), 6);
        Assert.Equal(30, dojo.PriceOf(OmamoriKind.QuietMind));

        // The size is not in the save; the set is, and it brings the size back with it.
        LoadResult loaded = DojoSaveFile.Load(DojoSaveFile.Write(dojo));
        Assert.Equal(points, Blessing(loaded.State!), 6);

        // The other four are the same under every set.
        foreach (OmamoriCharm charm in Omamori.All.Where(c => c.Kind != OmamoriKind.QuietMind))
        {
            Assert.Same(charm, Omamori.Under(trial, charm.Kind));
        }
    }

    /// <summary>
    /// A term from before the rule goes over to it with the charm already worn, and its journal is walked again to the
    /// same men: the days before the change were drilled with six points, the days after with nine.
    /// </summary>
    [Fact]
    public void ACharmWornBeforeTheRuleIsWalkedAgain()
    {
        DojoState dojo = WithACharm(TrialRules.None);
        Drill(dojo);
        Assert.Equal(6, Blessing(dojo), 6);
        dojo.SetTrial(TrialRules.QuietMindNine);
        Assert.Equal(9, Blessing(dojo), 6);
        Drill(dojo);

        string written = dojo.Journal.ToJsonl();
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(written));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));

        // Had the change not been written down, the men would have come out of the drills other men.
        string silenced = written.Replace("\"trial\":\"29\"", "\"trial\":null", StringComparison.Ordinal);
        Assert.NotEqual(written, silenced);
        DojoState other = MoveReplay.Run(MoveJournal.Parse(silenced)).Dojo;
        Assert.NotEqual(
            dojo.Roster.Entries.First().Warrior.BaseStats, other.Roster.Entries.First().Warrior.BaseStats);

        static void Drill(DojoState dojo)
        {
            for (int day = 0; day < 5; day++)
            {
                Assert.True(dojo.SetDrill(dojo.Roster.Entries.First().Id, Domina.Core.Dojo.Drill.Strikes));
                dojo.AdvanceDay();
            }
        }
    }

    /// <summary>A dojo whose first man wears the charm.</summary>
    private static DojoState WithACharm(TrialRules trial)
    {
        DojoState dojo = NewGame.Create(3, trial: trial);
        dojo.SetPurse(new Resources(Gold: 5000, Food: 400, Water: 400));
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Shrine));
        for (int day = 0; day < 40 && !dojo.BuyCharm(OmamoriKind.QuietMind); day++)
        {
            dojo.AdvanceDay();
        }

        Assert.True(dojo.FitCharm(dojo.Roster.Entries.First().Id, OmamoriKind.QuietMind));
        return dojo;
    }

    private static double Blessing(DojoState dojo)
    {
        Warrior man = dojo.Roster.Entries.First().Warrior;
        return man.EffectiveStats.Willpower - man.UnblessedStats.Willpower;
    }

    // ------------------------------------------------------------------ No. 17, the board's fields

    private const int Seeds = 60;

    /// <summary>About a third of the jobs, the five fields in equal shares, and nothing else about them moved.</summary>
    [Fact]
    public void AThirdOfTheJobsAreOffTheOpenField()
    {
        Dictionary<FieldFeature, int> dealt = [];
        for (ulong seed = 1; seed <= Seeds; seed++)
        {
            DojoState on = new(seed: seed) { Trial = TrialRules.BoardFields };
            DojoState off = new(seed: seed) { Trial = TrialRules.All & ~TrialRules.BoardFields & ~TrialRules.StrandedCloses };
            for (int day = 1; day <= 100; day++)
            {
                EncounterOffer job = on.Offer;
                dealt[job.Field] = dealt.GetValueOrDefault(job.Field) + 1;

                Assert.Equal(FieldFeature.Open, off.Offer.Field);
                Assert.Equal(off.Offer.Sighting, job.Sighting);
                Assert.Equal(off.Offer.EnemyHealth, job.EnemyHealth);

                on.AdvanceDay();
                off.AdvanceDay();
            }
        }

        double jobs = Seeds * 100;
        Assert.InRange(1 - (dealt[FieldFeature.Open] / jobs), 0.31, 0.36);
        foreach (FieldFeature field in Enum.GetValues<FieldFeature>().Where(f => f != FieldFeature.Open))
        {
            Assert.InRange(dealt[field] / jobs, 0.055, 0.079);
        }
    }

    /// <summary>The ground belongs to the posting: the same on the board, as the day's offer, tomorrow and after a load.</summary>
    [Fact]
    public void APostingKeepsItsGround()
    {
        int seen = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            DojoState dojo = new(seed: seed) { Trial = TrialRules.BoardFields };
            Dictionary<int, FieldFeature> posted = [];
            for (int day = 1; day <= 30; day++)
            {
                posted[dojo.Day] = dojo.Offer.Field;
                foreach (EncounterOffer standing in dojo.Board)
                {
                    Assert.Equal(posted[standing.Day], standing.Field);
                    Assert.Equal(FieldDraw.Of(seed, standing.Day), standing.Field);
                    seen += standing.Field == FieldFeature.Open ? 0 : 1;
                }

                dojo.AdvanceDay();
            }

            DojoState loaded = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
            Assert.Equal(TrialRules.BoardFields, loaded.Trial);
            Assert.Equal(dojo.Board.Select(o => (o.Day, o.Field)), loaded.Board.Select(o => (o.Day, o.Field)));
        }

        Assert.True(seen > 100);
    }

    /// <summary>The ground is handed to the fight; a contract's and the last night's stay open.</summary>
    [Fact]
    public void TheFightIsHandedTheGround()
    {
        DojoState dojo = DojoWithAFieldJob(out EncounterOffer job);
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(job.RequiredPartySize ?? 2)];

        BattleSetup setup = Expedition.Prepare(dojo, job, party);
        Assert.Equal(job.Field, setup.Field);
        Assert.Equal(TrialRulesText.InTheFight, setup.Trial);
        Assert.Equal(FieldFeature.Open, dojo.Bounty!.AsOffer(dojo.Day).Field);
    }

    private static DojoState DojoWithAFieldJob(out EncounterOffer job)
    {
        for (ulong seed = 1; ; seed++)
        {
            DojoState dojo = NewGame.Create(seed, trial: TrialRules.All);
            job = dojo.Offer;
            if (job.Field != FieldFeature.Open)
            {
                return dojo;
            }
        }
    }

    // ------------------------------------------------------------------ No. 27, the stranded dojo

    /// <summary>One wounded man, no gold, no food: the season closes on the day it happens, and not without the rule.</summary>
    [Fact]
    public void ADojoThatCanDoNothingCloses()
    {
        DojoState closing = Stranded(TrialRules.StrandedCloses);
        Assert.True(closing.Stranded);
        closing.AdvanceDay();
        Assert.Equal(SeasonPhase.Closed, closing.Season.Phase);
        Assert.Equal(2, closing.Day);

        DojoState old = Stranded(TrialRules.All & ~TrialRules.StrandedCloses);
        while (old.Day < 180)
        {
            old.AdvanceDay();
        }

        // Nothing changed in the whole term: it could not recover.
        Assert.Equal(SeasonPhase.Running, old.Season.Phase);
        Assert.Equal(14, old.Roster.Living.Single().RecoveryDaysRemaining);
        Assert.False(old.Roster.FitForCampaign.Any());
    }

    /// <summary>Any one thing left keeps the doors open.</summary>
    [Theory]
    [InlineData("gold")]
    [InlineData("rations")]
    [InlineData("a charm in the store")]
    [InlineData("a charm on the man")]
    [InlineData("a man on his feet")]
    public void ADojoThatCouldStillRecoverStaysOpen(string left)
    {
        DojoState dojo = Stranded(TrialRules.StrandedCloses);
        switch (left)
        {
            case "gold":
                dojo.SetPurse(new Resources(Gold: 2));
                break;
            case "rations":
                dojo.SetPurse(new Resources(Food: 1, Water: 1));
                break;
            case "a charm in the store":
                dojo.SetPurse(new Resources(Gold: 5000));
                Assert.True(dojo.BuySchoolNode(SchoolNodeId.Shrine));
                Assert.True(dojo.BuyCharm(OmamoriKind.IronGate));
                dojo.SetPurse(default);
                break;
            case "a charm on the man":
                dojo.Roster.Living.Single().Warrior.Wear(OmamoriKind.IronGate);
                break;
            default:
                dojo.Roster.Recruit("Kenji");
                break;
        }

        Assert.False(dojo.Stranded, left);
    }

    /// <summary>A single measure of gold too few is too few: food without water feeds nobody.</summary>
    [Theory]
    [InlineData(1, 0, 0, true)]
    [InlineData(0, 1, 0, true)]
    [InlineData(1, 1, 0, false)]
    [InlineData(1, 0, 1, false)]
    public void TheLineIsOneMansDay(int gold, int food, int water, bool stranded)
    {
        DojoState dojo = Stranded(TrialRules.StrandedCloses);
        dojo.SetPurse(new Resources(Gold: gold, Food: food, Water: water));
        Assert.Equal(stranded, dojo.Stranded);
    }

    /// <summary>With the gate open, a man whose wound is short enough still has the last night in front of him.</summary>
    [Fact]
    public void TheLastNightIsWaitedFor()
    {
        DojoState dojo = Stranded(TrialRules.StrandedCloses, heads: true);
        Assert.True(dojo.Season.GateOpen);
        Assert.True(dojo.Stranded, "Fourteen days are too long a wound for the bell.");

        int shortEnough = dojo.Season.Tuning.NightMaxWoundDays;
        Assert.False(Stranded(TrialRules.StrandedCloses, heads: true, wound: shortEnough).Stranded);
        Assert.True(Stranded(TrialRules.StrandedCloses, heads: false, wound: shortEnough).Stranded);
    }

    private static DojoState Stranded(TrialRules trial, bool heads = false, int wound = 14)
    {
        DojoState dojo = new(
            events: new EventTuning { ChancePerDay = 0 },
            school: new SchoolTuning { BuildDaysFactor = 0 })
        {
            Trial = trial,
        };
        if (heads)
        {
            while (!dojo.Season.GateOpen)
            {
                dojo.Season.RecordHead();
            }
        }

        dojo.Roster.Recruit("Sora").Injure(wound);
        return dojo;
    }

    // ------------------------------------------------------------------ No. 28, the unpaid leave

    /// <summary>Five gold against wages of six and four: the four is paid and stays, the six leaves, one is kept.</summary>
    [Fact]
    public void WhoeverIsPaidStays()
    {
        (DojoState dojo, UpkeepReport day) = Payday(TrialRules.UnpaidLeave, gold: 5);
        Assert.Equal([StaffRole.Physician], day.Walked);
        Assert.Equal([StaffRole.Cook], dojo.Staff.Hired);
        Assert.Equal(4, day.Wages);
        Assert.Equal(1, dojo.Resources.Gold);

        (DojoState old, UpkeepReport before) = Payday(TrialRules.All & ~TrialRules.UnpaidLeave, gold: 5);
        Assert.Equal([StaffRole.Physician, StaffRole.Cook], before.Walked!.Order());
        Assert.Empty(old.Staff.Hired);
        Assert.Equal(5, before.Wages);
        Assert.Equal(0, old.Resources.Gold);
    }

    /// <summary>The order is the posts' own, not the order they were taken on in; and a full purse pays them all.</summary>
    [Fact]
    public void TheOrderIsThePostsOwn()
    {
        Assert.Equal([StaffRole.Cook], Payday(TrialRules.UnpaidLeave, gold: 6).Day.Walked);
        Assert.Equal([StaffRole.Cook], Payday(TrialRules.UnpaidLeave, gold: 6, cookFirst: true).Day.Walked);
        Assert.Empty(Payday(TrialRules.UnpaidLeave, gold: 10).Day.Walked!);
        Assert.Equal(2, Payday(TrialRules.UnpaidLeave, gold: 0).Day.Walked!.Count);
    }

    private static (DojoState Dojo, UpkeepReport Day) Payday(TrialRules trial, int gold, bool cookFirst = false)
    {
        DojoState dojo = new(
            events: new EventTuning { ChancePerDay = 0 },
            school: new SchoolTuning { BuildDaysFactor = 0 },
            staff: new StaffTuning { BranchWagePerDay = 6, SituationalWagePerDay = 4 })
        {
            Trial = trial,
        };
        dojo.SetPurse(new Resources(Gold: 5000));
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Infirmary));
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Kitchen));
        foreach (StaffRole role in cookFirst ? [StaffRole.Cook, StaffRole.Physician] : (StaffRole[])[StaffRole.Physician, StaffRole.Cook])
        {
            Assert.True(dojo.Hire(role));
        }

        Assert.Equal(10, dojo.Staff.DailyWage(dojo.StaffTuning));
        dojo.SetPurse(new Resources(Gold: gold, Food: 50, Water: 50, Medicine: 5));
        return (dojo, dojo.AdvanceDay().Upkeep);
    }

    /// <summary>Three wounded, one ration: one dose is drawn, and two stay in the store.</summary>
    [Fact]
    public void MedicineIsNotDrawnForAManWhoGoesHungry()
    {
        Assert.Equal((1, 2, 1), Doses(TrialRules.UnpaidLeave));
        Assert.Equal((3, 0, 1), Doses(TrialRules.All & ~TrialRules.UnpaidLeave));

        static (int Drawn, int Left, int Treated) Doses(TrialRules trial)
        {
            DojoState dojo = new(events: new EventTuning { ChancePerDay = 0 }) { Trial = trial };
            for (int i = 0; i < 3; i++)
            {
                dojo.Roster.Recruit($"Man {i}").Injure(9);
            }

            dojo.SetPurse(new Resources(Food: 1, Water: 1, Medicine: 3));
            UpkeepReport day = dojo.AdvanceDay().Upkeep;
            Assert.Equal(2, day.Hungry.Count);
            return (day.Medicine, dojo.Resources.Medicine, day.Medicated.Count);
        }
    }

    // ------------------------------------------------------------------ off is today's game, and what is written

    /// <summary>
    /// The whole trial's dojo half on a term where nothing calls for it leaves the term as it was: the rules act
    /// on their own subjects only.
    /// </summary>
    [Fact]
    public void AWellRunDojoLivesTheSameTerm()
    {
        DojoState on = Term(TrialRules.StrandedCloses | TrialRules.UnpaidLeave);
        DojoState off = Term(TrialRules.None);
        Assert.Equal(DojoSaveFile.Write(off), DojoSaveFile.Write(on).Replace("\"27,28\"", "null", StringComparison.Ordinal));

        static DojoState Term(TrialRules trial)
        {
            DojoState dojo = NewGame.Create(11, trial: trial);
            dojo.SetPurse(new Resources(Gold: 9000));
            for (int day = 0; day < 60; day++)
            {
                dojo.AdvanceDay();
            }

            return dojo;
        }
    }

    /// <summary>A save and a journal from before the trial have no word of it, and are played under none.</summary>
    [Fact]
    public void AnOldSaveAndAnOldJournalHaveNoTrial()
    {
        DojoState dojo = NewGame.Create(5);
        dojo.AdvanceDay();

        string save = DojoSaveFile.Write(dojo);
        string old = System.Text.RegularExpressions.Regex.Replace(save, ",\\s*\"[Tt]rial\":\\s*null", string.Empty);
        Assert.DoesNotContain("trial", old, StringComparison.OrdinalIgnoreCase);
        LoadResult loaded = DojoSaveFile.Load(old);
        Assert.Empty(loaded.Warnings);
        Assert.Equal(TrialRules.None, loaded.State!.Trial);

        string journal = dojo.Journal.ToJsonl();
        Assert.DoesNotContain("trial", journal, StringComparison.OrdinalIgnoreCase);
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(journal));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(TrialRules.None, report.Dojo.Trial);
    }

    /// <summary>A save naming a rule this build lacks still loads, under none, and says so.</summary>
    [Fact]
    public void AnUnknownSetInASaveIsSaidAndDropped()
    {
        string save = DojoSaveFile.Write(NewGame.Create(5, trial: TrialRules.UnpaidLeave));
        LoadResult loaded = DojoSaveFile.Load(save.Replace("\"28\"", "\"28,99\"", StringComparison.Ordinal));

        Assert.Equal(TrialRules.None, loaded.State!.Trial);
        Assert.Contains(loaded.Warnings, w => w is { Trouble: LoadTrouble.UnknownTrial, Name: "28,99" });
    }

    // ------------------------------------------------------------------ No. 24, the crowd and the man who fled

    /// <summary>Nobody is at risk while half the crowd is with him; the whole of it against him leaves nine in ten.</summary>
    [Theory]
    [InlineData(0.0, 0.90)]
    [InlineData(0.25, 0.95)]
    [InlineData(0.5, 1.0)]
    [InlineData(1.0, 1.0)]
    public void TheRatioIsAChanceToLive(double ratio, double chance) =>
        Assert.Equal(chance, Honor.HonorTuning.Default.SurrenderMercyAt(ratio), 9);

    /// <summary>A man who fled may be condemned; nobody is without the rule, without a crowd, or by one that shrugs.</summary>
    [Fact]
    public void ACrowdMayCondemnAManWhoFled()
    {
        (int judged, int condemned) = Fled(TrialRules.SurrenderJudged, 0.0, CombatState.Escaped);
        Assert.Equal(400, judged);
        Assert.InRange(condemned, 20, 65);

        Assert.Equal((0, 0), Fled(TrialRules.All & ~TrialRules.SurrenderJudged, 0.0, CombatState.Escaped));
        Assert.Equal((0, 0), Fled(TrialRules.SurrenderJudged, null, CombatState.Escaped));
        Assert.Equal((400, 0), Fled(TrialRules.SurrenderJudged, 0.5, CombatState.Escaped));
    }

    /// <summary>§4: a man who yields is out of the bout alive, and one who held the field is not asked about.</summary>
    [Theory]
    [InlineData(CombatState.Yielded)]
    [InlineData(CombatState.Idle)]
    public void OnlyAManWhoLeftTheFieldIsJudged(CombatState state) =>
        Assert.Equal((0, 0), Fled(TrialRules.SurrenderJudged, 0.0, state));

    /// <summary>The books of a condemned man are a dead man's, and the same day asked again gives the same answer.</summary>
    [Fact]
    public void ACondemnedManIsDeadInTheBooks()
    {
        (ulong seed, WarriorAftermath books, DojoState dojo) = Enumerable.Range(1, 200)
            .Select(s => ((ulong)s, Home((ulong)s, TrialRules.SurrenderJudged, 0.0, CombatState.Escaped, out DojoState d), d))
            .First(t => t.Item2.Condemned);

        Assert.True(books.Died);
        Assert.Equal(0.9, books.MercyChance);
        Assert.DoesNotContain(dojo.Roster.Living, m => m.Id == books.Id);

        Assert.Equal(
            (true, true),
            (Home(seed, TrialRules.SurrenderJudged, 0.0, CombatState.Escaped, out _).Condemned, books.Condemned));
    }

    /// <summary>The crowd's line carries the chance, and a term without the rule carries none.</summary>
    [Fact]
    public void TheCrowdsLineCarriesTheChance()
    {
        Assert.Equal(0.95, Said(TrialRules.SurrenderJudged).Measure(MoveReplay.MercyArg));
        Assert.Null(Said(TrialRules.None).Measure(MoveReplay.MercyArg));

        static Move Said(TrialRules trial)
        {
            DojoState dojo = NewGame.Create(4, trial: trial);
            Assert.True(dojo.HearCrowd(0.25, -5, 0.9));
            return dojo.Journal.Moves.Single(m => m.Kind == MoveKind.CrowdSpoke);
        }
    }

    private static (int Judged, int Condemned) Fled(TrialRules trial, double? ratio, CombatState state)
    {
        List<WarriorAftermath> books =
            [.. Enumerable.Range(1, 400).Select(s => Home((ulong)s, trial, ratio, state, out _))];
        return (books.Count(b => b.MercyChance is not null), books.Count(b => b.Condemned));
    }

    /// <summary>One man's books after a fight he came out of in <paramref name="state"/>.</summary>
    private static WarriorAftermath Home(
        ulong seed, TrialRules trial, double? ratio, CombatState state, out DojoState dojo)
    {
        dojo = NewGame.Create(seed, trial: trial);
        RosterEntry man = dojo.Roster.Living.First();
        if (ratio is double said)
        {
            Assert.True(dojo.HearCrowd(said, 0, 1));
        }

        WarriorBattleSummary summary = new(man.Id, man.Warrior.Name, 0, state, 80, 1, 1, 1, 0, 10, 20, LostLimb: false);
        return new BattleAftermath()
            .Apply(dojo, new BattleResult(BattleOutcome.PlayerWithdrawal, 20, [summary]))
            .Warriors.Single();
    }

    /// <summary>A journal naming one is not replayed under other rules in silence.</summary>
    [Fact]
    public void AnUnknownSetInAJournalStopsTheReplay()
    {
        string journal = NewGame.Create(5, trial: TrialRules.UnpaidLeave).Journal.ToJsonl();
        MoveJournal later = MoveJournal.Parse(journal.Replace("\"28\"", "\"99\"", StringComparison.Ordinal));

        Assert.Throws<InvalidOperationException>(() => MoveReplay.Run(later));
    }

    /// <summary>The trial's own days replay under it: the staff who stayed, the season that closed.</summary>
    [Fact]
    public void ATrialTermReplaysUnderItsRules()
    {
        DojoState dojo = NewGame.Create(9, trial: TrialRules.All);
        dojo.SetPurse(default);
        foreach (RosterEntry man in dojo.Roster.Living)
        {
            man.Warrior.Honor = 60;
        }

        dojo.AdvanceDay();
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(TrialRules.All, report.Dojo.Trial);
    }
}
