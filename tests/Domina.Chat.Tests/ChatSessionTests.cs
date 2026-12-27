using System.Diagnostics;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>
/// The layer between chat and the dojo. The decisions protected: what chat does reaches the dojo and the
/// journal, a replay of that journal gives the same dojo, and a chat that is off or silent leaves both alone.
/// </summary>
public class ChatSessionTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private ChatSession Session(
        DojoState? dojo, ChatTuning? tuning = null, UsernameFilter? filter = null, HeroScale? scale = null)
    {
        ChatSession session = new(
            _ => _chat = new FakeChatSource(_clock),
            new SeededRandom(1),
            _clock,
            tuning,
            filter,
            scale is null ? null : new Dictionary<ChatPlatform, HeroScale> { [ChatPlatform.Fake] = scale });
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        if (dojo is not null)
        {
            session.BeginTerm(dojo);
        }

        return session;
    }

    private static DojoState Dojo(ulong seed = 7)
    {
        DojoState dojo = NewGame.Create(seed);
        dojo.SetPurse(new Resources(Gold: 3000, Food: 200, Water: 200));
        return dojo;
    }

    private IReadOnlyList<ChatOutcome> Frame(ChatSession session)
    {
        _clock.Advance(TimeSpan.FromSeconds(1.0 / 60));
        return session.Process(_clock.GetUtcNow());
    }

    /// <summary>The day's fight as the arena plays it: watched, with the lines typed while it runs.</summary>
    private ExpeditionResult Watch(DojoState dojo, ChatSession? session, params string[] lines)
    {
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
        BattleSetup setup = Expedition.Prepare(dojo, offer, party);

        session?.BeginFight(party.Select(e => e.Id));
        for (int i = 0; i < lines.Length; i++)
        {
            _chat!.Say($"v{i}", lines[i]);
        }

        BattleResult result = new Battle(setup, new SeededRandom(31)).Run();
        session?.EndFight(result);
        return new Expedition().Settle(dojo, setup, result, offer, 31ul);
    }

    /// <summary>The first seed whose fight is won with both men back, so that every effect has somewhere to land.</summary>
    private ulong WonSeed()
    {
        for (ulong seed = 1; seed < 200; seed++)
        {
            ExpeditionResult plain = Watch(Dojo(seed), null);
            if (plain.Reward > 0 && plain.Aftermath.Warriors.All(w => w is { Died: false, PulledBack: false }))
            {
                return seed;
            }
        }

        throw new InvalidOperationException("No seed wins its first fight whole.");
    }

    /// <summary>An enemy the first blow finishes, so that the man facing him comes back.</summary>
    private static Warrior Straw() =>
        new(new WarriorId(900), "Straw", WarriorStats.Recruit() with { MaxHealth = 1, Aggression = 1 });

    /// <summary>Whatever the game makes of a level; what it is worth is not decided.</summary>
    private static RecruitOffer Trained { get; } =
        new("Kenji", WarriorStats.Recruit() with { Strength = 47.123456789 }, 1.0 / 3, 0);

    private static RosterEntry Disgrace(DojoState dojo)
    {
        RosterEntry man = dojo.Roster.Living.First();
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        Assert.Equal(man.Id, dojo.Tribunal.Standing?.Warrior);
        return man;
    }

    /// <summary>The journal goes through its file and is walked; the dojo it gives must be the one played.</summary>
    private static void AssertReplays(DojoState dojo)
    {
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    // ------------------------------------------------------------- live fight

    [Theory]
    [InlineData("!bushi", 12, 1.25)]
    [InlineData("!ronin", -12, 0.75)]
    public void AWatchedFightsCrowdReachesTheHonourAndTheReward(string line, double honour, double reward)
    {
        ulong seed = WonSeed();
        ExpeditionResult quiet = Watch(Dojo(seed), null);

        DojoState dojo = Dojo(seed);
        ExpeditionResult loud = Watch(dojo, Session(dojo), line, line);

        Assert.InRange(loud.Reward, (quiet.Reward * reward) - 1, (quiet.Reward * reward) + 1);
        Assert.All(
            loud.Aftermath.Warriors.Zip(quiet.Aftermath.Warriors),
            pair => Assert.Equal(pair.Second.HonorDelta + honour, pair.First.HonorDelta, 6));
        Assert.All(loud.Aftermath.Warriors, w => Assert.Equal(honour, w.CrowdHonor));
        AssertReplays(dojo);
    }

    /// <summary>Five voices to two give an honour change no three decimals can write.</summary>
    [Fact]
    public void AnUnevenRatioReplaysToTheLastDigit()
    {
        DojoState dojo = Dojo(WonSeed());
        Watch(dojo, Session(dojo), "!bushi", "!bushi", "!bushi", "!bushi", "!bushi", "!ronin", "!ronin");

        Assert.Contains(dojo.Journal.Moves, m => m.Kind == MoveKind.CrowdSpoke);
        AssertReplays(dojo);
    }

    [Fact]
    public void TheReactionIsPaidOnItsOwnFightOnly()
    {
        ulong seed = WonSeed();
        DojoState dojo = Dojo(seed);
        dojo.HearCrowd(new CrowdVerdict(1, 0), 12, 1.25);
        dojo.AdvanceDay();

        DojoState quiet = Dojo(seed);
        quiet.AdvanceDay();

        Assert.Equal(Watch(quiet, null).Reward, Watch(dojo, null).Reward);
        Assert.Equal(DojoSaveFile.Write(quiet), DojoSaveFile.Write(dojo));
    }

    /// <summary>The next bout of the last night closes no day, so the day cannot be what drops the reaction.</summary>
    [Fact]
    public void TheReactionIsTakenByTheFirstFightSettled()
    {
        DojoState dojo = Dojo();
        RosterEntry man = dojo.Roster.Living.First();
        BattleSetup setup = new([man.Warrior], [Straw()]);
        BattleResult result = new Battle(setup, new SeededRandom(3)).Run() with { Outcome = BattleOutcome.PlayerVictory };
        dojo.HearCrowd(new CrowdVerdict(1, 0), 12, 1.25);

        BattleAftermath books = new();
        Assert.Equal(12, books.Apply(dojo, result).Warriors[0].CrowdHonor);
        Assert.Equal(0, books.Apply(dojo, result).Warriors.Sum(w => w.CrowdHonor));
    }

    [Fact]
    public void AStalledFightTakesNothingFromItsCrowd()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        session.BeginFight([man.Id]);
        _chat!.Say("a", "!ronin");

        BattleResult stalled = new(BattleOutcome.Stalled, 900, []);

        Assert.Null(session.EndFight(stalled));
        Assert.DoesNotContain(dojo.Journal.Moves, m => m.Kind == MoveKind.CrowdSpoke);
    }

    /// <summary>The core holds the same rule on its own, for a journal or a caller that says otherwise.</summary>
    [Fact]
    public void TheBooksOfAStalledFightRefuseAReaction()
    {
        DojoState dojo = Dojo();
        RosterEntry man = dojo.Roster.Living.First();
        BattleSetup setup = new([man.Warrior], [Straw()]);
        BattleResult stalled = new Battle(setup, new SeededRandom(3)).Run() with { Outcome = BattleOutcome.Stalled };
        double before = man.Warrior.Honor;
        dojo.HearCrowd(new CrowdVerdict(0, 1), -12, 0.75);

        WarriorAftermath books = Assert.Single(new BattleAftermath().Apply(dojo, stalled).Warriors);

        Assert.False(books.Died);
        Assert.Equal(0, books.CrowdHonor);
        Assert.Equal(before, man.Warrior.Honor);
    }

    [Fact]
    public void AnUnwatchedFightHasNoCrowd()
    {
        DojoState dojo = Dojo();
        DojoState alone = Dojo();
        ChatSession session = Session(dojo);

        foreach (DojoState each in new[] { dojo, alone })
        {
            EncounterOffer offer = each.Offer;
            List<RosterEntry> party = [.. each.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
            _chat!.Say("a", "!ronin");
            Frame(session);
            new Expedition().Send(each, offer, party, 31ul);
        }

        Assert.Equal(alone.Journal.ToJsonl(), dojo.Journal.ToJsonl());
        Assert.Equal(DojoSaveFile.Write(alone), DojoSaveFile.Write(dojo));
    }

    [Fact]
    public void AnAbandonedFightDoesNotBlockTheNext()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        session.BeginFight([new WarriorId(1)]);
        _chat!.Say("a", "!ronin");
        Frame(session);

        session.BeginFight([new WarriorId(1)]);

        Assert.Equal(CrowdVerdict.Silent, session.Crowd!.Verdict);
    }

    // --------------------------------------------------------------- by name

    [Fact]
    public void ATargetedCommandMovesTheManAndReplays()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        RosterEntry other = dojo.Roster.Living.Last();
        double before = man.Warrior.Honor;
        double otherBefore = other.Warrior.Honor;

        _chat!.Say("a", $"!ronin-{man.Name}");
        _chat.Say("b", $"!ronin-{man.Name.ToUpperInvariant()}");
        _chat.Say("c", $"!bushi-{other.Name}");
        Frame(session);

        Assert.Equal(before - 0.8, man.Warrior.Honor, 6);
        Assert.Equal(otherBefore + 0.4, other.Warrior.Honor, 6);
        AssertReplays(dojo);
    }

    [Fact]
    public void AManNamedAndThenLostIsPassedOver()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        _chat!.Say("a", $"!ronin-{man.Name}");
        Frame(session);
        _chat.Say("b", $"!ronin-{man.Name}");
        Frame(session);
        dojo.Release(man.Id);
        _clock.Advance(TimeSpan.FromSeconds(2));
        Frame(session);

        Assert.Single(dojo.Journal.Moves, m => m.Kind == MoveKind.CrowdNamed);
        AssertReplays(dojo);
    }

    // ----------------------------------------------------------------- names

    [Fact]
    public void ANewRecruitIsNamedAfterAViewerAndReplays()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Say("Aoi_77", "hello");
        Frame(session);
        RosterEntry man = dojo.HireRecruit(0)!;

        Assert.Equal("Aoi_77", session.NameRecruit(man.Id));

        Assert.Equal("Aoi_77", man.Name);
        AssertReplays(dojo);
    }

    [Fact]
    public void WithNobodyInThePoolTheRecruitKeepsHisName()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.HireRecruit(0)!;
        string name = man.Name;
        int moves = dojo.Journal.Count;

        Assert.Null(session.NameRecruit(man.Id));

        Assert.Equal(name, man.Name);
        Assert.Equal(moves, dojo.Journal.Count);
    }

    /// <summary>
    /// Names that would break a line, a label or the reading order, one past the platforms' own length, one of
    /// signs only, one with half a character in it, and one the filter knows.
    /// </summary>
    [Theory]
    [InlineData("two\nlines")]
    [InlineData("[b]loud[/b]")]
    [InlineData("rev\u202Eersed")]
    [InlineData("zero\u200Bwidth")]
    [InlineData("half\uD800")]
    [InlineData("____")]
    [InlineData("abcdefghijklmnopqrstuvwxyz")]
    [InlineData("xx_shit_99")]
    public void AHostileNameNeverReachesAWarrior(string name)
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo, scale: new HeroScale(100));
        _chat!.Say(name, "hello");
        _chat.Donate(name, 100);
        RosterEntry man = dojo.HireRecruit(0)!;
        Frame(session);

        Assert.Null(session.NameRecruit(man.Id));
        Assert.Null(session.CallToGate());
        Assert.Null(Assert.Single(session.Heroes).Name);
    }

    /// <summary>The game's fonts do not hold every letter there is, and a man is not named in empty boxes.</summary>
    [Fact]
    public void ANameTheGameCannotPrintIsNotGivenToAnybody()
    {
        DojoState dojo = Dojo();
        ChatSession session = new(
            _ => _chat = new FakeChatSource(_clock), new SeededRandom(1), _clock, printable: name => name != "さくら");
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        session.BeginTerm(dojo);
        _chat!.Say("さくら", "hello");
        Frame(session);

        Assert.Null(session.CallToGate());
        Assert.Null(session.NameRecruit(dojo.HireRecruit(0)!.Id));

        _chat.Say("Aoi_77", "hello");
        Frame(session);
        Assert.Equal("Aoi_77", session.CallToGate());
    }

    [Theory]
    [InlineData("Aoi_77")]
    [InlineData("さくら")]
    [InlineData("Çağrı")]
    [InlineData("abcdefghijklmnopqrstuvwxy")]
    public void AnOrdinaryNameFits(string name) => Assert.True(ViewerName.Fits(name));

    [Fact]
    public void AnOverlongViewerAndLineAreNotHeld()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        _chat!.Say(new string('x', 100_000), "!join");
        _chat.Say("a", $"!ronin-{man.Name} " + new string('x', 100_000));

        TargetedHonor only = Assert.Single(
            Frame(session).Where(o => o is not NamedHonorSettled).Cast<TargetedHonor>());

        Assert.Equal(man.Id, only.Warrior);
    }

    /// <summary>Honour stops at 100: the voices are worth what the man gained, not what was shouted.</summary>
    [Fact]
    public void WhatTheVoicesCameToIsToldOnceTheyAreHeard()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        man.Warrior.Honor = 99.5;
        _chat!.Say("a", $"!bushi-{man.Name}");
        _chat.Say("b", $"!bushi-{man.Name}");

        NamedHonorSettled heard = Assert.Single(Frame(session).OfType<NamedHonorSettled>());

        Assert.Equal((man.Id, 2), (heard.Warrior, heard.Voices));
        Assert.Equal(0.5, heard.Change, 6);
        Assert.Equal(100, man.Warrior.Honor);
    }

    [Fact]
    public void AViewerIsStoodAtTheGateAndLetInWhole()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Say("Aoi", "hello");
        Frame(session);

        Assert.Equal("Aoi", session.CallToGate());
        RecruitOffer man = session.Gate.Next()!.Value.Man;
        Assert.Null(session.CallToGate());
        RosterEntry entry = session.LetIn()!;

        Assert.Equal("Aoi", entry.Name);
        Assert.Equal(man.Stats, entry.Warrior.BaseStats);
        Assert.Equal(man.Talent, entry.Warrior.Talent);
        Assert.Equal(0, session.Gate.Waiting);
        AssertReplays(dojo);
    }

    [Fact]
    public void WithoutABedHeGoesOnStanding()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Say("Aoi", "hello");
        Frame(session);
        session.CallToGate();
        for (int i = 0; dojo.HasRoomForAnother; i++)
        {
            dojo.HireRecruit(i);
        }

        Assert.Null(session.LetIn());
        Assert.Equal(1, session.Gate.Waiting);
        AssertReplays(dojo);
    }

    [Fact]
    public void NoTakesAViewersManFromTheGate()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Say("Aoi", "hello");
        Frame(session);
        session.CallToGate();

        _chat.Say("aoi", "!no");
        Frame(session);

        Assert.Equal(0, session.Gate.Waiting);
    }

    [Fact]
    public void NoOutlivesTheTerm()
    {
        ChatSession session = Session(Dojo());
        _chat!.Say("Aoi", "!no");
        Frame(session);

        DojoState next = Dojo(8);
        session.BeginTerm(next);
        _chat.Say("Aoi", "hello");
        Frame(session);

        Assert.Null(session.CallToGate());
    }

    // ---------------------------------------------------------------- heroes

    [Fact]
    public void ADonationBuysAPlaceUnderTheDonorsName()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo, scale: new HeroScale(100, 500, 1000));
        _chat!.Donate("Aoi", 700);
        Frame(session);
        HeroRequest paid = Assert.Single(session.Heroes);
        Assert.Equal(1, paid.Level);

        RosterEntry hero = session.TakeInHero(Trained)!;

        Assert.Equal("Aoi", hero.Name);
        Assert.Empty(session.Heroes);
        AssertReplays(dojo);
    }

    [Fact]
    public void APaidPlaceWaitsForABed()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo, scale: new HeroScale(100));
        _chat!.Donate("Aoi", 100);
        Frame(session);
        for (int i = 0; dojo.HasRoomForAnother; i++)
        {
            dojo.HireRecruit(i);
        }

        Assert.Null(session.TakeInHero(Trained));
        Assert.Single(session.Heroes);
        dojo.Release(dojo.Roster.Living.First().Id);
        Assert.Equal("Aoi", session.TakeInHero(Trained)!.Name);
    }

    [Fact]
    public void WithoutAScaleADonationSummonsNobodyAndIsReported()
    {
        ChatSession session = Session(Dojo());
        _chat!.Donate("Aoi", 5000);

        Assert.Equal(HeroRefusal.NoScale, Assert.IsType<HeroRefused>(Assert.Single(Frame(session))).Reason);
        Assert.Empty(session.Heroes);
    }

    // --------------------------------------------------------------- seppuku

    [Theory]
    [InlineData("!bushi", SeppukuOutcome.Pardoned)]
    [InlineData("!ronin", SeppukuOutcome.Seppuku)]
    public void ABareCommandBetweenFightsIsAVoteAtTheTribunal(string line, SeppukuOutcome expected)
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = Disgrace(dojo);
        Assert.True(session.OpenVote());

        _chat!.Say("a", line);
        _chat.Say("b", line);
        _chat.Say("B", line);
        IReadOnlyList<ChatOutcome> told = Frame(session);
        TribunalVerdict verdict = dojo.AdvanceDay().Tribunal!;

        Assert.Equal(2, told.OfType<SeppukuVoteCounted>().Count());
        Assert.Equal(IgnoredReason.AlreadySpoken, Assert.Single(told.OfType<CommandIgnored>()).Reason);
        Assert.Equal(expected, verdict.Outcome);
        Assert.Equal(2, verdict.Verdict.Total);
        Assert.False(verdict.DecidedByAudience);
        Assert.Equal(expected == SeppukuOutcome.Pardoned, man.Warrior.IsAlive);
        AssertReplays(dojo);
    }

    [Fact]
    public void DuringAFightTheSameWordsAreAboutTheFightAndNoVoteOpens()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = Disgrace(dojo);
        session.BeginFight(dojo.Roster.Living.Where(e => e.Id != man.Id).Take(1).Select(e => e.Id));

        Assert.False(session.OpenVote());
        _chat!.Say("a", "!ronin");
        Frame(session);

        Assert.Equal(0, dojo.Tribunal.Standing!.Tally.Total);
        Assert.Equal(1, session.Crowd!.Verdict.Ronin);
    }

    [Fact]
    public void TheNextManCanBeVotedOnByTheSameViewer()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        List<RosterEntry> men = [.. dojo.Roster.Living.Take(2)];
        men.ForEach(m => dojo.HearNamed(m.Id, -45));
        dojo.AdvanceDay();

        for (int day = 0; day < 2; day++)
        {
            Assert.True(session.OpenVote());
            _chat!.Say("a", "!bushi");
            Assert.IsType<SeppukuVoteCounted>(Assert.Single(Frame(session)));
            Assert.False(dojo.AdvanceDay().Tribunal!.DecidedByAudience);
        }

        AssertReplays(dojo);
    }

    /// <summary>
    /// The vote has no clock: hours pass and it is still open. What is said before it opens or after the player
    /// ends it is not a vote.
    /// </summary>
    [Fact]
    public void AVoteStaysOpenUntilItIsEndedAndOpensOnce()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);

        _chat!.Say("early", "!ronin");
        Assert.Equal(IgnoredReason.OutsideWindow, Assert.IsType<CommandIgnored>(Assert.Single(Frame(session))).Reason);
        Assert.Equal(ChatVoteStage.NotAsked, session.VoteStage);

        Assert.True(session.OpenVote());
        Assert.False(session.OpenVote());
        Assert.Equal(TimeSpan.Zero, session.Vote!.Ran);
        Assert.Equal(ChatVoteStage.Open, session.VoteStage);

        _clock.Advance(TimeSpan.FromHours(3));
        _chat.Say("a", "!bushi");
        Assert.IsType<SeppukuVoteCounted>(Assert.Single(Frame(session)));
        Assert.Equal(ChatVoteStage.Open, session.VoteStage);
        Assert.InRange(session.Vote!.Ran, TimeSpan.FromHours(3), TimeSpan.FromHours(3) + TimeSpan.FromSeconds(1));
        Assert.Equal(new CrowdVerdict(1, 0), session.Vote.Tally);

        // Typed before the button was pressed, and not read by any frame yet: it counts.
        _chat.Say("b", "!bushi");
        Assert.True(session.EndVote());
        Assert.False(session.EndVote());
        Assert.IsType<SeppukuVoteCounted>(Assert.Single(Frame(session)));
        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        Assert.Null(session.Vote);

        _chat.Say("late", "!ronin");
        Assert.Equal(IgnoredReason.OutsideWindow, Assert.IsType<CommandIgnored>(Assert.Single(Frame(session))).Reason);
        Assert.False(session.OpenVote());

        TribunalVerdict verdict = dojo.AdvanceDay().Tribunal!;
        Assert.Equal(2, verdict.Verdict.Total);
        Assert.False(verdict.DecidedByAudience);
        AssertReplays(dojo);
    }

    /// <summary>Typed before the vote opened and not read by any frame yet: it was not said about this man.</summary>
    [Fact]
    public void ALineWaitingWhenTheVoteOpensIsNotAVote()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        _chat!.Say("early", "!ronin");

        Assert.True(session.OpenVote());

        Assert.Equal(IgnoredReason.OutsideWindow, Assert.IsType<CommandIgnored>(Assert.Single(Frame(session))).Reason);
        Assert.Equal(0, session.Vote!.Tally.Total);
    }

    /// <summary>With no chat there is no vote, and the tribunal gives the verdict it always gave.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutAConnectedChatTheTribunalDecidesAlone(bool lost)
    {
        DojoState plain = Dojo();
        Disgrace(plain);
        TribunalVerdict expected = plain.AdvanceDay().Tribunal!;

        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        if (lost)
        {
            _chat!.StopAsync();
        }
        else
        {
            session.Disconnect();
        }

        Assert.False(session.OpenVote());
        Frame(session);

        Assert.Equal(ChatVoteStage.NotAsked, session.VoteStage);
        Assert.Equal(expected, dojo.AdvanceDay().Tribunal);
        Assert.True(expected.DecidedByAudience);
    }

    /// <summary>A chat that connects before the day has closed is still asked.</summary>
    [Fact]
    public void AChatThatComesLaterTheSameDayIsAsked()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        _chat!.StopAsync();
        Assert.False(session.OpenVote());

        _chat.StartAsync(CancellationToken.None);
        Assert.True(session.OpenVote());
    }

    /// <summary>Asked and silent is the zero-vote case, and that rule is the tribunal's own.</summary>
    [Fact]
    public void ASilentChatLeavesTheVerdictToTheTribunal()
    {
        DojoState plain = Dojo();
        Disgrace(plain);
        TribunalVerdict expected = plain.AdvanceDay().Tribunal!;

        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        session.OpenVote();
        _clock.Advance(TimeSpan.FromMinutes(2));
        Frame(session);
        Assert.Equal(ChatVoteStage.Open, session.VoteStage);
        session.EndVote();

        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        Assert.Equal(expected, dojo.AdvanceDay().Tribunal);
    }

    /// <summary>
    /// The connection drops with the vote open. It stays open however long that lasts, viewers who come back can
    /// speak, and the player can end it whether the chat is there or not.
    /// </summary>
    [Fact]
    public void AVoteOutlivesALostConnection()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        session.OpenVote();
        _chat!.Say("a", "!bushi");
        Frame(session);

        _chat.StopAsync();
        _clock.Advance(TimeSpan.FromMinutes(20));
        Frame(session);
        Assert.Equal(ChatVoteStage.Open, session.VoteStage);

        _chat.StartAsync(CancellationToken.None);
        _chat.Say("a", "!ronin");
        _chat.Say("b", "!bushi");
        Assert.Single(Frame(session).OfType<SeppukuVoteCounted>());

        _chat.StopAsync();
        Frame(session);
        Assert.True(session.EndVote());
        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        _chat.StartAsync(CancellationToken.None);
        Assert.False(session.OpenVote());

        TribunalVerdict verdict = dojo.AdvanceDay().Tribunal!;
        Assert.Equal(SeppukuOutcome.Pardoned, verdict.Outcome);
        Assert.Equal(2, verdict.Verdict.Bushi);
        Assert.Equal(0, verdict.Verdict.Ronin);
        AssertReplays(dojo);
    }

    /// <summary>The streamer turns chat off in the middle: nobody can speak any more, so nothing waits for it.</summary>
    [Fact]
    public void TurningChatOffEndsTheVoteAndKeepsItsVoices()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        session.OpenVote();
        _chat!.Say("a", "!ronin");
        Frame(session);

        session.Disconnect();
        Frame(session);

        Assert.Null(session.Vote);
        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        Assert.Equal(SeppukuOutcome.Seppuku, dojo.AdvanceDay().Tribunal!.Outcome);
    }

    /// <summary>The journal is a file on disk: a voter is told apart there and not named.</summary>
    [Fact]
    public void AVotersNameIsNotWrittenDown()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        Disgrace(dojo);
        session.OpenVote();
        _chat!.Say("Aoi_secret", "!bushi");
        _chat.Say("Aoi_secret", $"!ronin-{dojo.Roster.Living.Last().Name}");
        Frame(session);

        Assert.Equal(1, dojo.Tribunal.Standing!.Tally.Bushi);
        Assert.DoesNotContain("secret", dojo.Journal.ToJsonl(), StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------- off

    /// <summary>
    /// The same twenty days three times: with no session, with chat off and with a chat that only talks. The
    /// dojo and the journal must be the same to the last character, and hold none of the crowd's moves.
    /// </summary>
    [Fact]
    public void ChatOffOrIdleLeavesTheDojoAndItsJournalAsTheyWere()
    {
        ChatSession off = new(_ => throw new InvalidOperationException("Off means no source."), time: _clock);
        off.Connect(ChatSettings.Off);

        DojoState none = Term(null);
        DojoState quiet = Term(off);
        DojoState idle = Term(Session(null));

        Assert.False(off.IsOn);
        Assert.Null(off.Problem);
        Assert.Equal(none.Journal.ToJsonl(), quiet.Journal.ToJsonl());
        Assert.Equal(none.Journal.ToJsonl(), idle.Journal.ToJsonl());
        Assert.Equal(DojoSaveFile.Write(none), DojoSaveFile.Write(quiet));
        Assert.Equal(DojoSaveFile.Write(none), DojoSaveFile.Write(idle));
        Assert.DoesNotContain(
            none.Journal.Moves, m => m.Kind is MoveKind.CrowdSpoke or MoveKind.CrowdNamed or MoveKind.TakeIn);
        AssertReplays(none);
    }

    private DojoState Term(ChatSession? session)
    {
        DojoState dojo = Dojo(3);
        session?.BeginTerm(dojo);
        for (int day = 0; day < 20 && dojo.Roster.Living.Any(); day++)
        {
            if (session?.IsOn == true)
            {
                _chat!.Say("chatter", "what a day");
            }

            if (session is not null)
            {
                Frame(session);
            }

            if (day % 5 == 0 && dojo.HireRecruit(day % 3) is RosterEntry && session?.IsOn == false)
            {
                Assert.Null(session.NameRecruit(dojo.Roster.Living.Last().Id));
                Assert.Null(session.CallToGate());
            }

            if (day % 2 == 0 && dojo.Roster.FitForCampaign.Count() >= (dojo.Offer.RequiredPartySize ?? 2))
            {
                Watch(dojo, session);
            }
            else
            {
                dojo.AdvanceDay();
            }
        }

        return dojo;
    }

    /// <summary>A build from before the crowd's moves walks past them; this one does it with a move it has not heard of.</summary>
    [Fact]
    public void AMoveTheBuildDoesNotKnowIsWalkedPast()
    {
        DojoState dojo = Dojo();
        Session(dojo);
        dojo.HearNamed(dojo.Roster.Living.First().Id, -0.4);
        string later = dojo.Journal.ToJsonl().Replace("CrowdNamed", "FromALaterBuild", StringComparison.Ordinal);

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(later));

        Assert.Single(report.Skipped);
        Assert.Null(report.FirstDivergence);
    }

    // ------------------------------------------------------------ connection

    [Theory]
    [InlineData("")]
    [InlineData("two words")]
    public void AChannelThatCannotBeOneIsSaidAndNothingIsOpened(string channel)
    {
        using ChatSession session = new(_ => throw new InvalidOperationException("Not reached."), time: _clock);

        session.Connect(new ChatSettings { Enabled = true, Channel = channel });

        Assert.False(session.IsOn);
        Assert.NotNull(session.Problem);
    }

    [Fact]
    public void ASourceThatCannotStartLeavesTheGameRunning()
    {
        foreach (bool atOnce in new[] { true, false })
        {
            using ChatSession session = new(_ => new BrokenSource(atOnce), time: _clock);
            session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
            session.BeginTerm(Dojo());

            Assert.Empty(session.Process(_clock.GetUtcNow()));
            Assert.Equal(ChatTrouble.NotStarted, session.LastProblem);
            Assert.Equal(ChatConnectionState.Stopped, session.State);
        }
    }

    [Fact]
    public async Task TheNetworkFailsInTheMiddleOfATermAndComesBack()
    {
        TimerClock clock = new();
        System.Collections.Concurrent.ConcurrentQueue<ScriptedTransport> lines = new();
        ScriptedTransport Open()
        {
            ScriptedTransport line = new();
            lines.Enqueue(line);
            return line;
        }

        ChatSession session = new(
            channel => new TwitchChatSource(channel, Open, time: clock, random: static () => 0),
            new SeededRandom(1),
            clock);
        DojoState dojo = Dojo();
        session.BeginTerm(dojo);
        session.Connect(new ChatSettings { Enabled = true, Channel = "#Dojo" });

        ScriptedTransport first = await JoinAsync(lines, 0);
        await UntilAsync(() => session.State == ChatConnectionState.Connected);
        RosterEntry man = dojo.Roster.Living.First();
        double before = man.Warrior.Honor;
        first.Send(Said("Aoi", $"!ronin-{man.Name}"));
        await UntilAsync(() => session.Process(clock.GetUtcNow()).OfType<TargetedHonor>().Count() == 1);
        Assert.Equal(before - 0.4, man.Warrior.Honor, 6);

        first.Close();
        await UntilAsync(() => session.Problem is not null && clock.Waits(TimeSpan.FromSeconds(0.5)));
        Assert.Empty(session.Process(clock.GetUtcNow()));
        Assert.True(session.IsOn);
        Assert.Equal(ChatTrouble.ConnectionLost, session.LastProblem);
        dojo.AdvanceDay();

        clock.Advance(TimeSpan.FromSeconds(1));
        ScriptedTransport second = await JoinAsync(lines, 1);
        await UntilAsync(() => session.State == ChatConnectionState.Connected);
        Assert.Null(session.Problem);
        Assert.NotNull(session.LastProblem);
        before = man.Warrior.Honor;
        second.Send(Said("Ren", $"!ronin-{man.Name}"));
        await UntilAsync(() => session.Process(clock.GetUtcNow()).OfType<TargetedHonor>().Count() == 1);
        Assert.Equal(before - 0.4, man.Warrior.Honor, 6);

        await session.DisposeAsync();
        Assert.True(second.Disposed);
        Assert.Empty(session.Process(clock.GetUtcNow()));
        AssertReplays(dojo);
    }

    /// <summary>A line can still be on its way when the channel is changed.</summary>
    [Fact]
    public void TheChannelLeftBehindIsNotHeardAndTheNewOneIs()
    {
        List<LooseSource> opened = [];
        ChatSession session = new(
            _ =>
            {
                opened.Add(new LooseSource());
                return opened[^1];
            },
            time: _clock);
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        session.Connect(new ChatSettings { Enabled = true, Channel = "other" });

        opened[0].Say("a", "!join", _clock.GetUtcNow());
        Assert.Empty(Frame(session));
        opened[1].Say("a", "!join", _clock.GetUtcNow());
        Assert.Single(Frame(session));
    }

    /// <summary>A source whose stop never returns must not hold the frame the player turns chat off in.</summary>
    [Fact]
    public void TurningChatOffDoesNotWaitForTheNetwork()
    {
        ChatSession session = new(_ => new BrokenSource(atOnce: false), time: _clock);
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        Stopwatch watch = Stopwatch.StartNew();

        session.Dispose();

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2));
        Assert.False(session.IsOn);
    }

    // ----------------------------------------------------------------- flood

    [Fact]
    public void AFloodInOneFrameIsReadInTimeAndWritesOneLine()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        int moves = dojo.Journal.Count;
        for (int i = 0; i < 10_000; i++)
        {
            _chat!.Say($"troll{i}", $"!ronin-{man.Name}");
        }

        Stopwatch watch = Stopwatch.StartNew();
        int told = Frame(session).OfType<TargetedHonor>().Count();
        watch.Stop();

        // Generous for a loaded machine: it takes a few milliseconds.
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), watch.Elapsed.ToString());
        Assert.Equal(1000, told);
        Assert.Equal(9000, session.Dropped);
        Assert.Equal(moves + 1, dojo.Journal.Count);
        AssertReplays(dojo);
    }

    [Fact]
    public void ASustainedFloodWritesOneLineASecond()
    {
        DojoState dojo = Dojo();

        // The day's ceiling is lifted: at it nothing more is written, and what is asked here is how often.
        ChatSession session = Session(
            dojo, new ChatTuning { Honor = HonorTuning.Default with { NamedHonorADay = 1000 } });
        RosterEntry man = dojo.Roster.Living.First();
        int moves = dojo.Journal.Count;

        for (int frame = 0; frame < 600; frame++)
        {
            _chat!.Say($"troll{frame}", $"!ronin-{man.Name}");
            Frame(session);
        }

        Assert.InRange(dojo.Journal.Count - moves, 9, 11);
    }

    // --------------------------------------------------------------- helpers

    private static string Said(string user, string text) =>
        $"@display-name={user} :{user.ToLowerInvariant()}!x@x.tmi.twitch.tv PRIVMSG #dojo :{text}";

    private static async Task<ScriptedTransport> JoinAsync(
        System.Collections.Concurrent.ConcurrentQueue<ScriptedTransport> lines, int which)
    {
        await UntilAsync(() => lines.Count > which);
        ScriptedTransport line = lines.ElementAt(which);
        line.Send(":tmi.twitch.tv 001 justinfan10000 :Welcome");
        line.Send(":x.tmi.twitch.tv 366 justinfan10000 #dojo :End of /NAMES list");
        return line;
    }

    private static async Task UntilAsync(Func<bool> done)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!done())
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), "It did not happen in time.");
            await Task.Delay(5);
        }
    }

    /// <summary>A source that goes on talking after it was stopped.</summary>
    private sealed class LooseSource : IChatSource
    {
        public ChatPlatform Platform => ChatPlatform.Fake;

        public ChatConnectionState State => ChatConnectionState.Connected;

        public event Action<ChatEvent>? Received;

        public Task StartAsync(CancellationToken cancellation) => Task.CompletedTask;

        public Task StopAsync() => Task.CompletedTask;

        public void Say(string user, string text, DateTimeOffset at) =>
            Received?.Invoke(new ChatMessage(Platform, user, at, text));
    }

    /// <summary>A source that cannot start, and that never finishes stopping.</summary>
    private sealed class BrokenSource(bool atOnce) : IChatSource
    {
        public ChatPlatform Platform => ChatPlatform.Fake;

        public ChatConnectionState State => ChatConnectionState.Stopped;

        public event Action<ChatEvent>? Received
        {
            add { }
            remove { }
        }

        public Task StartAsync(CancellationToken cancellation) => atOnce
            ? throw new System.Net.Sockets.SocketException()
            : Task.FromException(new System.Net.Sockets.SocketException());

        public Task StopAsync() => new TaskCompletionSource().Task;
    }
}
