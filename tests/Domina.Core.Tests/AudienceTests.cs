using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// The artificial crowd (docs/GDD.md §9). The decisions protected: it reads the four signals a chat would and
/// nothing else, it never leaves the chat's own band, the fight does not feel it, and it reaches the books by the
/// journal, where a replay takes it as written.
/// </summary>
public class AudienceTests
{
    private static readonly WarriorId _ours = new(1);
    private static readonly WarriorId _mate = new(2);
    private static readonly WarriorId _theirs = new(900);
    private static readonly WarriorId _other = new(901);

    private static Warrior Man(WarriorId id) => new(id, $"Man {id.Value}", WarriorStats.Recruit());

    /// <summary>Three a side, close enough to meet at once.</summary>
    private static BattleSetup Brawl() => new(
        [TestBuilders.Warrior(1), TestBuilders.Warrior(2), TestBuilders.Warrior(3)],
        [TestBuilders.Warrior(901), TestBuilders.Warrior(902), TestBuilders.Warrior(903)])
        { Tuning = TestBuilders.PointBlank, CollectEvents = true };

    private static BattleSetup Duel() => new([Man(_ours)], [Man(_theirs)]);

    private static AudienceReading Read(BattleSetup setup, params BattleEvent[] events)
    {
        Audience audience = new(setup);
        audience.Watch(events);
        return audience.Reading;
    }

    private static BattleEvent[] Times(int count, BattleEvent happened) => [.. Enumerable.Repeat(happened, count)];

    private static AttackLanded Hit(WarriorId by, WarriorId on, double damage = 10) => new(1, by, on, damage, 50);

    private static AttackMissed Miss(WarriorId by, WarriorId on) => new(1, by, on);

    /// <summary>As many blows from either side, ours the heavier: what each test below changes one thing of.</summary>
    private static BattleEvent[] Even() =>
    [
        .. Times(6, Hit(_ours, _theirs)), .. Times(4, Miss(_ours, _theirs)),
        .. Times(6, Hit(_theirs, _ours, 3)), .. Times(4, Miss(_theirs, _ours)),
    ];

    [Fact]
    public void WithNoBlowStruckThereIsNoOpinion()
    {
        AudienceReading reading = Read(Duel(), new BattleStarted(0), new AttackStarted(1, _ours, _theirs));

        Assert.False(reading.HasOpinion);
        Assert.Equal((0.5, 0.0, 1.0), (reading.BushiRatio, reading.HonorDelta, reading.RewardMultiplier));
        Assert.Null(new Audience(Duel()).Judge(new BattleResult(BattleOutcome.PlayerVictory, 5, [])));
    }

    [Fact]
    public void TheFourSignalsAreReadOffTheStream()
    {
        AudienceSignals signals = Read(
            Duel(), [.. Even(), Hit(_ours, _theirs, 60), new WarriorStunned(2, _ours, _theirs, 1)]).Signals;

        Assert.Equal(7.0 / 11, signals.Accuracy, 9);
        Assert.Equal(11.0 / 21, signals.Aggression, 9);
        Assert.Equal(120.0 / 138, signals.Damage, 9);
        Assert.Equal(0.5, signals.Show, 9);
    }

    /// <summary>One thing changed at a time, and the ratio goes the way a chat would.</summary>
    [Fact]
    public void EachSignalMovesTheRatioItsOwnWay()
    {
        double even = Read(Duel(), Even()).BushiRatio;
        double With(params BattleEvent[] more) => Read(Duel(), [.. Even(), .. more]).BushiRatio;

        // The hit rate alone: the same blows and the same damage, four of them wide instead of landed for nothing.
        double wide = Read(Duel(), [.. Even(), .. Times(4, Miss(_ours, _theirs))]).BushiRatio;
        double landed = Read(Duel(), [.. Even(), .. Times(4, Hit(_ours, _theirs, 0))]).BushiRatio;
        Assert.True(landed > wide, $"{landed} {wide}");

        // Damage alone: poison has no blow behind it.
        Assert.True(With(new PoisonTicked(2, _theirs, 40, 1)) > even);
        Assert.True(With(new PoisonTicked(2, _ours, 40, 1)) < even);
        Assert.True(With(new EscapeMishap(2, _ours, 40, 1)) < even);

        // The show alone, and only our own.
        Assert.True(With(new ChargeConnected(2, _ours, _theirs)) > even);
        Assert.True(With(new WarriorDismembered(2, _theirs, BodyPart.SwordArm)) > even);
        Assert.True(With(new WeaponDropped(2, _theirs, "Katana", _ours)) > even);
        Assert.Equal(even, With(new ChargeConnected(2, _theirs, _ours)));
        Assert.Equal(even, With(new WarriorDismembered(2, _ours, BodyPart.SwordArm)));
        Assert.Equal(even, With(new WeaponDropped(2, _ours, "Katana", null)));

        // Aggression alone: a back turned, however it came to be turned, and once for each man.
        double left = With(new RetreatStarted(2, _ours));
        Assert.True(left < even);
        Assert.Equal(left, With(new WarriorPanicked(2, _ours, 10)));
        Assert.Equal(left, With(new WarriorYielded(2, _ours)));
        Assert.Equal(left, With(new WarriorPanicked(2, _ours, 10), new RetreatStarted(2, _ours)));
        Assert.Equal(even, With(new WarriorYielded(2, _theirs)));
    }

    /// <summary>Two men who strike as often as the one they face are half as eager as he is.</summary>
    [Fact]
    public void AggressionIsAManAgainstAMan()
    {
        BattleSetup two = new([Man(_ours), Man(_mate)], [Man(_theirs)]);
        BattleSetup outnumbered = new([Man(_ours)], [Man(_theirs), Man(_other)]);

        Assert.Equal(0.5, Read(Duel(), Even()).Signals.Aggression, 9);
        Assert.Equal(1.0 / 3, Read(two, Even()).Signals.Aggression, 9);
        Assert.Equal(2.0 / 3, Read(outnumbered, Even()).Signals.Aggression, 9);
    }

    /// <summary>However the fight goes, the fee stays in the chat's band and the honour in the chat's swing.</summary>
    [Fact]
    public void TheBestAndTheWorstFightStayInsideTheBand()
    {
        AudienceReading best = Read(
            Duel(), [.. Times(500, Hit(_ours, _theirs)), .. Times(500, new WarriorStunned(1, _ours, _theirs, 1))]);
        AudienceReading worst = Read(
            Duel(), [.. Times(500, Miss(_ours, _theirs)), .. Times(500, Hit(_theirs, _ours)), new RetreatStarted(2, _ours)]);

        Assert.InRange(best.RewardMultiplier, 1.15, 1.25);
        Assert.InRange(best.HonorDelta, 9, 12);
        Assert.Equal(AudienceMood.Delighted, best.Mood);
        Assert.InRange(worst.RewardMultiplier, 0.75, 0.80);
        Assert.InRange(worst.HonorDelta, -12, -9);
        Assert.Equal(AudienceMood.Scornful, worst.Mood);
    }

    /// <summary>The same ratio is worth what a chat's would be: one formula, two crowds.</summary>
    [Fact]
    public void ItsRatioIsWorthWhatAChatsIs()
    {
        AudienceReading reading = Read(Duel(), Even());
        HonorEngine engine = new(HonorTuning.Watched);
        CrowdVerdict votes = new((int)Math.Round(reading.BushiRatio * 1000), 1000 - (int)Math.Round(reading.BushiRatio * 1000));

        Assert.NotEqual(0.5, reading.BushiRatio);
        Assert.Equal(engine.LiveVoteDelta(votes), reading.HonorDelta, 3);
        Assert.Equal(votes.RewardMultiplier(HonorTuning.Watched), reading.RewardMultiplier, 3);
    }

    /// <summary>One blow is not a performance; the same exchange kept up is.</summary>
    [Fact]
    public void TheCrowdWarmsUp()
    {
        double first = Read(Duel(), Hit(_theirs, _ours)).BushiRatio;
        double tenth = Read(Duel(), Times(10, Hit(_theirs, _ours))).BushiRatio;

        Assert.True(tenth < first && first < 0.5, $"{first} {tenth}");
    }

    /// <summary>Read a tick at a time by a screen or all at once by the sim, the fight and the ratio are the same.</summary>
    [Fact]
    public void WatchingLiveAndReadingAfterwardsAgreeAndTheFightDoesNotFeelIt()
    {
        HashSet<double> ratios = [];

        for (ulong seed = 1; seed <= 25; seed++)
        {
            BattleSetup setup = Brawl();
            BattleResult alone = new Battle(setup, new SeededRandom(seed)).Run();

            Audience live = new(setup);
            var watched = new Battle(setup, new SeededRandom(seed));
            while (watched.Step())
            {
                live.Watch(watched.Events);
                Assert.InRange(live.Reading.RewardMultiplier, 0.75, 1.25);
            }

            AudienceReading? judged = live.Judge(watched.Result!);
            Assert.Equal(new Audience(setup).Judge(alone), judged);
            Assert.Equal(alone.Events, watched.Result!.Events);
            ratios.Add(judged!.Value.BushiRatio);
        }

        Assert.True(ratios.Count > 15, $"{ratios.Count} different ratios in 25 fights");
    }

    [Fact]
    public void AStalledFightGivesNothing()
    {
        BattleResult stalled = new(BattleOutcome.Stalled, 900, []) { Events = Even() };

        Assert.Null(new Audience(Duel()).Judge(stalled));
        Assert.NotNull(new Audience(Duel()).Judge(stalled with { Outcome = BattleOutcome.PlayerWipe }));
    }

    // ----------------------------------------------------------------- the books

    /// <summary>A first day's fight, judged and settled.</summary>
    private static (DojoState Dojo, ExpeditionResult Home, AudienceReading? Said) Play(ulong seed, bool judged)
    {
        DojoState dojo = NewGame.Create(seed);
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
        BattleSetup setup = Expedition.Prepare(dojo, offer, party, collectEvents: true);
        BattleResult result = RunnerUnderTest.Instance.Fight(setup, new SeededRandom(seed));
        AudienceReading? said = judged ? new Audience(setup).Judge(result) : null;

        if (said is AudienceReading reading)
        {
            Assert.True(dojo.HearCrowd(reading.BushiRatio, reading.HonorDelta, reading.RewardMultiplier));
        }

        return (dojo, new Expedition(fighter: RunnerUnderTest.Instance).Settle(dojo, setup, result, offer, seed), said);
    }

    [Fact]
    public void ItsWordReachesTheFeeAndTheHonour()
    {
        int moved = 0;

        for (ulong seed = 1; seed <= 30; seed++)
        {
            ExpeditionResult quiet = Play(seed, judged: false).Home;
            (_, ExpeditionResult home, AudienceReading? said) = Play(seed, judged: true);
            AudienceReading reading = said!.Value;

            Assert.InRange(home.Reward - (quiet.Reward * reading.RewardMultiplier), -1, 1);
            Assert.All(
                home.Aftermath.Warriors.Where(man => man is { Died: false, PulledBack: false }),
                man => Assert.Equal(reading.HonorDelta, man.CrowdHonor));
            moved += home.Reward != quiet.Reward ? 1 : 0;
        }

        Assert.True(moved > 5, $"{moved} fees moved");
    }

    /// <summary>The line says whose word it was, has a ratio and no votes, and replays to the same dojo.</summary>
    [Fact]
    public void TheJournalNamesItAndReplaysIt()
    {
        (DojoState dojo, _, AudienceReading? said) = Play(7, judged: true);
        Move line = Assert.Single(dojo.Journal.Moves, m => m.Kind == MoveKind.CrowdSpoke);

        Assert.Equal("audience", line.Text("by"));
        Assert.Equal(said!.Value.BushiRatio, line.Measure("ratio"));
        Assert.Null(line.Text("bushi"));
        Assert.Null(line.Text("ronin"));

        // Without the engine its fight cannot be fought again; tests/Domina.Game.Tests hands it one.
        ReplayReport report = MoveReplay.Run(
            MoveJournal.Parse(dojo.Journal.ToJsonl()), engine: RunnerUnderTest.Instance);
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>
    /// The numbers it was written with stand, whatever the crowd would say of that fight today: tuning it must not
    /// change a term already played.
    /// </summary>
    [Fact]
    public void AReplayTakesWhatWasWrittenAndAsksNobodyAgain()
    {
        DojoState dojo = NewGame.Create(7);
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
        BattleSetup setup = Expedition.Prepare(dojo, offer, party, collectEvents: true);
        BattleResult result = RunnerUnderTest.Instance.Fight(setup, new SeededRandom(7));
        dojo.HearCrowd(0.017, -11.5, 0.76);
        new Expedition(fighter: RunnerUnderTest.Instance).Settle(dojo, setup, result, offer, 7ul);

        ReplayReport report = MoveReplay.Run(
            MoveJournal.Parse(dojo.Journal.ToJsonl()), engine: RunnerUnderTest.Instance);

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    [Theory]
    [InlineData(double.NaN, 1, 1)]
    [InlineData(1.2, 1, 1)]
    [InlineData(-0.1, 1, 1)]
    [InlineData(0.5, double.NaN, 1)]
    [InlineData(0.5, 1, double.PositiveInfinity)]
    [InlineData(0.5, 1, -1)]
    public void NumbersThatMeanNothingAreRefused(double ratio, double honour, double fee)
    {
        DojoState dojo = NewGame.Create(7);

        Assert.False(dojo.HearCrowd(ratio, honour, fee));
        Assert.False(Assert.Single(dojo.Journal.Moves, m => m.Kind == MoveKind.CrowdSpoke).Ok);
    }
}
