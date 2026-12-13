using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>The whole path, from a line typed in a fake chat to what the game is told.</summary>
public class ChatEngineTests
{
    private readonly ManualClock _clock = new();
    private readonly ChatInbox _inbox = new();
    private readonly Roster _roster = new();
    private readonly FakeChatSource _chat;
    private readonly Warrior _kenji;
    private readonly Warrior _hana;

    public ChatEngineTests()
    {
        _chat = new FakeChatSource(_clock);
        _inbox.Attach(_chat);
        _chat.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
        _kenji = _roster.Recruit("Kenji").Warrior;
        _hana = _roster.Recruit("Hana").Warrior;
    }

    private ChatEngine Engine(ChatTuning? tuning = null, HeroScale? scale = null, UsernameFilter? filter = null) =>
        new(
            new SeededRandom(1),
            _clock,
            tuning,
            filter,
            scale is null ? null : new Dictionary<ChatPlatform, HeroScale> { [ChatPlatform.Fake] = scale },
            new StubCrowd(pardon: false));

    private ChatOutcome Say(ChatEngine engine, string user, string text)
    {
        _chat.Say(user, text);
        return Assert.Single(engine.Process(_inbox, _roster));
    }

    // ------------------------------------------------------------------ pool

    [Fact]
    public void ALineOfAnyKindPutsAViewerInAndNoTakesHimOut()
    {
        ChatEngine engine = Engine();
        _chat.Say("lurker", "hello");
        _chat.Say("asker", "!join");
        _chat.Say("shy", "hi");
        _chat.Say("shy", "!no");
        _chat.Say("shy", "still here");

        IReadOnlyList<ChatOutcome> outcomes = engine.Process(_inbox, _roster);

        Assert.Equal([new PoolJoined("asker"), new PoolLeft("shy")], outcomes);
        Assert.Equal(["asker", "lurker"], engine.Pool.Candidates(_clock.GetUtcNow()));
    }

    [Fact]
    public void ANewSessionHasForgottenEveryNo()
    {
        Say(Engine(), "shy", "!no");

        Assert.False(Engine().Pool.IsOptedOut("shy"));
    }

    // ------------------------------------------------------------ live fight

    [Fact]
    public void ALiveFightTurnsTheRatioIntoHonourAndReward()
    {
        ChatEngine engine = Engine();
        engine.BeginFight([_kenji.Id]);
        Assert.Equal(new LiveVoiceCounted("a", true), Say(engine, "a", "!bushi"));
        Say(engine, "b", "!bushi");
        Say(engine, "c", "!bushi");
        Say(engine, "d", "!ronin");

        LiveHonorResult result = engine.EndFight();

        Assert.Equal(new CrowdVerdict(3, 1), result.Verdict);
        Assert.Equal(6, result.HonorDelta, 6);
        Assert.Equal(1.125, result.RewardMultiplier, 6);
    }

    [Theory]
    [InlineData("!bushi", 12, 1.25)]
    [InlineData("!ronin", -12, 0.75)]
    [InlineData("nice", 0, 1.0)]
    public void TheEffectIsBoundedAndSilenceIsNeutral(string line, double honour, double reward)
    {
        ChatEngine engine = Engine();
        engine.BeginFight([_kenji.Id]);
        for (int i = 0; i < 50; i++)
        {
            _chat.Say($"v{i}", line);
        }

        engine.Process(_inbox, _roster);
        LiveHonorResult result = engine.EndFight();

        Assert.Equal(honour, result.HonorDelta, 6);
        Assert.Equal(reward, result.RewardMultiplier, 6);
    }

    [Theory]
    [InlineData(LiveVoicePolicy.OnePerUser, 1)]
    [InlineData(LiveVoicePolicy.EveryCommand, 3)]
    public void HowOftenOneViewerCountsIsTheTuningsCall(LiveVoicePolicy policy, int ronin)
    {
        ChatEngine engine = Engine(new ChatTuning { LiveVoices = policy });
        engine.BeginFight([_kenji.Id]);
        Say(engine, "troll", "!ronin");
        Say(engine, "Troll", "!ronin");
        Say(engine, "troll", "!ronin");

        Assert.Equal(ronin, engine.EndFight().Verdict.Ronin);
    }

    [Fact]
    public void ABareCommandWithNothingToJudgeDoesNothing()
    {
        ChatOutcome outcome = Say(Engine(), "aoi", "!ronin");

        Assert.Equal(IgnoredReason.NothingToJudge, Assert.IsType<CommandIgnored>(outcome).Reason);
    }

    [Fact]
    public void ALineTypedBeforeTheFightIsNotAboutIt()
    {
        ChatEngine engine = Engine();
        _chat.Say("aoi", "!ronin");
        _clock.Advance(TimeSpan.FromSeconds(1));
        engine.BeginFight([_kenji.Id]);

        ChatOutcome outcome = Assert.Single(engine.Process(_inbox, _roster));

        Assert.Equal(IgnoredReason.OutsideWindow, Assert.IsType<CommandIgnored>(outcome).Reason);
    }

    // -------------------------------------------------------------- targeted

    [Theory]
    [InlineData("!bushi-hana", 0.4)]
    [InlineData("!RONIN-Hana", -0.4)]
    [InlineData("!ronin-Hana you know why", -0.4)]
    public void ATargetedCommandIsSmall(string text, double delta) =>
        Assert.Equal(new TargetedHonor("aoi", _hana.Id, delta), Say(Engine(), "aoi", text));

    [Fact]
    public void ATargetedCommandFindsANameWithASpaceInIt()
    {
        Warrior ito = _roster.Recruit("Ito Jiro").Warrior;

        Assert.Equal(new TargetedHonor("aoi", ito.Id, 0.4), Say(Engine(), "aoi", "!bushi-ito jiro"));
    }

    [Fact]
    public void AnUnknownOrDeadTargetChangesNothing()
    {
        ChatEngine engine = Engine();
        _roster.Kill(_hana.Id);

        foreach (string name in new[] { "Hana", "Nobody" })
        {
            ChatOutcome outcome = Say(engine, "aoi", $"!ronin-{name}");
            Assert.Equal(IgnoredReason.TargetNotFound, Assert.IsType<CommandIgnored>(outcome).Reason);
        }
    }

    [Fact]
    public void ATargetedCommandIsForMenOutsideTheFight()
    {
        ChatEngine engine = Engine();
        engine.BeginFight([_kenji.Id]);

        ChatOutcome inside = Say(engine, "aoi", "!ronin-Kenji");

        Assert.Equal(IgnoredReason.TargetInFight, Assert.IsType<CommandIgnored>(inside).Reason);
        Assert.IsType<TargetedHonor>(Say(engine, "aoi", "!ronin-Hana"));
        Assert.False(engine.EndFight().Verdict.HasVotes);
    }

    [Fact]
    public void ATargetedCooldownHoldsWhenOneIsSet()
    {
        ChatEngine engine = Engine(new ChatTuning { TargetedCooldown = TimeSpan.FromSeconds(30) });
        Say(engine, "aoi", "!ronin-Hana");

        ChatOutcome second = Say(engine, "aoi", "!ronin-Kenji");
        Assert.Equal(IgnoredReason.TooSoon, Assert.IsType<CommandIgnored>(second).Reason);
        Assert.IsType<TargetedHonor>(Say(engine, "ren", "!ronin-Hana"));

        _clock.Advance(TimeSpan.FromSeconds(30));
        Assert.IsType<TargetedHonor>(Say(engine, "aoi", "!ronin-Hana"));
    }

    /// <summary>The user's rule: one a minute from each viewer, whoever he names and however he spells himself.</summary>
    [Fact]
    public void AViewerNamesOneManAMinute()
    {
        ChatEngine engine = Engine();
        Assert.Equal(TimeSpan.FromMinutes(1), ChatTuning.Default.TargetedCooldown);
        Assert.IsType<TargetedHonor>(Say(engine, "aoi", "!ronin-Hana"));

        foreach ((string user, string line) in new[] { ("aoi", "!bushi-Kenji"), ("AOI", "!ronin-Hana"), (" Aoi ", "!bushi-Hana") })
        {
            Assert.Equal(IgnoredReason.TooSoon, Assert.IsType<CommandIgnored>(Say(engine, user, line)).Reason);
        }

        Assert.IsType<TargetedHonor>(Say(engine, "ren", "!ronin-Hana"));

        _clock.Advance(TimeSpan.FromSeconds(59.9));
        Assert.IsType<CommandIgnored>(Say(engine, "aoi", "!bushi-Kenji"));

        // The ones that were ignored did not push the minute on.
        _clock.Advance(TimeSpan.FromSeconds(0.1));
        Assert.IsType<TargetedHonor>(Say(engine, "aoi", "!bushi-Kenji"));
    }

    /// <summary>A name nobody carries, or a man in the fight, does not use the minute up.</summary>
    [Fact]
    public void ACommandThatReachedNobodyDoesNotCostTheMinute()
    {
        ChatEngine engine = Engine();
        engine.BeginFight([_kenji.Id]);
        Say(engine, "aoi", "!ronin-Nobody");
        Say(engine, "aoi", "!ronin-Kenji");

        Assert.IsType<TargetedHonor>(Say(engine, "aoi", "!ronin-Hana"));
    }

    // --------------------------------------------------------------- seppuku

    [Fact]
    public void WhileAVoteIsOpenBareCommandsCountTowardsItOnly()
    {
        ChatEngine engine = OpenVoteOnHana();
        engine.BeginFight([_kenji.Id]);

        Assert.Equal(new SeppukuVoteCounted("aoi", _hana.Id, true), Say(engine, "aoi", "!bushi"));
        ChatOutcome again = Say(engine, "aoi", "!ronin");

        Assert.Equal(IgnoredReason.AlreadySpoken, Assert.IsType<CommandIgnored>(again).Reason);
        Assert.False(engine.EndFight().Verdict.HasVotes);
    }

    [Fact]
    public void AVoteTypedInTimeCountsEvenIfItIsReadLate()
    {
        ChatEngine engine = OpenVoteOnHana();
        _clock.Advance(TimeSpan.FromSeconds(59));
        _chat.Say("aoi", "!bushi");
        _clock.Advance(TimeSpan.FromSeconds(1));
        _chat.Say("late", "!ronin");
        _clock.Advance(TimeSpan.FromSeconds(5));

        IReadOnlyList<ChatOutcome> outcomes = engine.Process(_inbox, _roster);

        SeppukuVoteResult result = Assert.Single(outcomes.OfType<SeppukuDecided>()).Result;
        Assert.Equal(new CrowdVerdict(1, 0), result.Verdict);
        Assert.Equal(VoteDecider.Chat, result.DecidedBy);
    }

    /// <summary>A reaction to the fight, read after it ended, is not a vote for a man's death.</summary>
    [Fact]
    public void ALineTypedBeforeTheVoteOpenedIsNotAVote()
    {
        ChatEngine engine = Engine();
        _chat.Say("aoi", "!ronin");
        _clock.Advance(TimeSpan.FromSeconds(1));
        _hana.Honor = 10;
        engine.Voting.Consider(_hana);
        engine.Voting.Advance();

        ChatOutcome outcome = Assert.Single(engine.Process(_inbox, _roster));

        Assert.Equal(IgnoredReason.OutsideWindow, Assert.IsType<CommandIgnored>(outcome).Reason);
    }

    [Fact]
    public void ASilentVoteIsReportedAsDecidedByTheArtificialCrowd()
    {
        ChatEngine engine = OpenVoteOnHana();
        _chat.Say("aoi", "is anybody voting?");
        _clock.Advance(TimeSpan.FromSeconds(60));

        ChatOutcome outcome = Assert.Single(engine.Process(_inbox, _roster));

        SeppukuVoteResult result = Assert.IsType<SeppukuDecided>(outcome).Result;
        Assert.Equal(VoteDecider.ArtificialCrowd, result.DecidedBy);
        Assert.Equal(SeppukuOutcome.Seppuku, result.Outcome);
    }

    private ChatEngine OpenVoteOnHana()
    {
        ChatEngine engine = Engine();
        _hana.Honor = 10;
        Assert.True(engine.Voting.Consider(_hana));
        Assert.Empty(engine.Process(_inbox, _roster));
        Assert.NotNull(engine.Voting.Open);
        return engine;
    }

    // ---------------------------------------------------------------- heroes

    /// <summary>The numbers are this test's own; the real scale is undecided (ROADMAP 5.4).</summary>
    private static readonly HeroScale _scale = new(10, 50, 200);

    [Theory]
    [InlineData(10, 0)]
    [InlineData(49, 0)]
    [InlineData(50, 1)]
    [InlineData(200, 2)]
    [InlineData(1_000_000, 2)]
    public void TheAmountSetsTheLevelUpToTheCap(int amount, int level)
    {
        HeroRequest request = Donate(Engine(scale: _scale), "patron", amount);

        Assert.Equal(level, request.Level);
        Assert.Equal("patron", request.Name);
        Assert.Equal(HeroNameState.Free, request.NameState);
    }

    [Fact]
    public void ANameThatCannotBeUsedDoesNotCostTheDonorHisPlace()
    {
        ChatEngine engine = Engine(scale: _scale, filter: new UsernameFilter(["rude"]));

        HeroRequest filtered = Donate(engine, "rude", 50);
        HeroRequest taken = Donate(engine, "kenji", 50);

        Assert.Equal((null, HeroNameState.Filtered, 1), (filtered.Name, filtered.NameState, filtered.Level));
        Assert.Equal((null, HeroNameState.Taken, 1), (taken.Name, taken.NameState, taken.Level));
    }

    [Fact]
    public void ADonationThatSummonsNobodyIsReported()
    {
        Assert.Equal(HeroRefusal.NoScale, Refused(Engine(), "patron", 500, ""));
        Assert.Equal(HeroRefusal.BelowMinimum, Refused(Engine(scale: _scale), "patron", 9, ""));
        Assert.Equal(HeroRefusal.OptedOut, Refused(Engine(scale: _scale), "patron", 500, "!no"));
    }

    [Fact]
    public void AScaleMustRise()
    {
        Assert.Throws<ArgumentException>(() => new HeroScale(1, 100, 100));
        Assert.Throws<ArgumentException>(() => new HeroScale(100, 50));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HeroScale(0));
    }

    private HeroRequest Donate(ChatEngine engine, string user, int amount)
    {
        _chat.Donate(user, amount);
        return Assert.IsType<HeroSummoned>(Assert.Single(engine.Process(_inbox, _roster))).Request;
    }

    private HeroRefusal Refused(ChatEngine engine, string user, int amount, string text)
    {
        _chat.Donate(user, amount, text);
        return Assert.Single(engine.Process(_inbox, _roster).OfType<HeroRefused>()).Reason;
    }
}
