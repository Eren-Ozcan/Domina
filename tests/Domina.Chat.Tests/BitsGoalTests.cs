using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>The channel's shared goal, and that it is off until Twitch has answered in writing.</summary>
public class BitsGoalTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private ChatSession Session(DojoState dojo, bool? goal = true)
    {
        Func<string, IChatSource> open = _ => _chat = new FakeChatSource(_clock);
        ChatSession session = goal is bool on
            ? new ChatSession(open, new SeededRandom(1), _clock, goal: on)
            : new ChatSession(open, new SeededRandom(1), _clock);
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        session.BeginTerm(dojo);
        return session;
    }

    private static DojoState Dojo()
    {
        DojoState dojo = NewGame.Create(7);
        dojo.SetPurse(new Resources(Gold: 5000, Food: 900, Water: 900));
        dojo.Release(dojo.Roster.Living.Last().Id);
        return dojo;
    }

    private IReadOnlyList<ChatOutcome> Frame(ChatSession session)
    {
        _clock.Advance(TimeSpan.FromSeconds(1));
        return session.Process(_clock.GetUtcNow());
    }

    /// <summary>
    /// The one switch. It is turned on when Twitch has answered in writing, and this test is changed with it.
    /// </summary>
    [Fact]
    public void ItIsOff()
    {
        Assert.False(BitsGoal.IsOn);

        DojoState dojo = Dojo();
        ChatSession session = Session(dojo, goal: null);
        string before = dojo.Journal.ToJsonl();
        string save = DojoSaveFile.Write(dojo);
        _chat!.Donate("Aoi", 5000);

        Assert.IsType<HeroRefused>(Assert.Single(Frame(session)));
        Assert.Null(session.Goal);
        Assert.False(session.CallGoalToGate());
        Assert.Null(session.Gate.Next());
        Assert.Equal(before, dojo.Journal.ToJsonl());
        Assert.Equal(save, DojoSaveFile.Write(dojo));
    }

    [Fact]
    public void AFullBarSendsAManNamedAfterOneWhoGave()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Donate("Aoi", 100);
        Assert.Equal(new GoalRaised(100, 100), Assert.Single(Frame(session)));
        Assert.False(session.CallGoalToGate());

        _chat.Donate("Botan", 80);
        Frame(session);
        Assert.True(session.CallGoalToGate());
        Assert.False(session.CallGoalToGate());

        GateArrival standing = session.Gate.Next()!.Value;
        Assert.True(standing.OfTheGoal);
        Assert.True(standing.Viewer is "Aoi" or "Botan");
        Assert.Equal(30, session.Goal!.Bits);

        // At the gate his own name is in the files; the giver's only once he is let in.
        Assert.DoesNotContain(standing.Viewer!, DojoSaveFile.Write(dojo));
        RosterEntry man = session.LetIn()!;
        Assert.Equal(standing.Viewer, man.Name);
        Assert.True(man.ViewerNamed);
        Assert.Null(dojo.Goal.Man);

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>A blocked name, a !no and a struck viewer all give, and none of them lends his name.</summary>
    [Fact]
    public void TheNameRulesAreTheSameAsForAnyViewer()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        session.Block(["*plonk*"]);
        _chat!.Donate("MrPlonk", 100);
        _chat.Donate("Shy", 100, "!no");
        Frame(session);

        Assert.True(session.CallGoalToGate());
        GateArrival standing = session.Gate.Next()!.Value;
        Assert.Null(standing.Viewer);
        Assert.Contains(standing.Man.Name, dojo.Market.Tuning.Names);
    }

    /// <summary>One giver's !no does not turn away a man the whole channel gave for.</summary>
    [Fact]
    public void AGiversNoTakesHisNameAndNotTheMan()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Donate("Aoi", 150);
        Frame(session);
        session.CallGoalToGate();
        _chat.Say("Aoi", "!no");
        Frame(session);

        GateArrival standing = session.Gate.Next()!.Value;
        Assert.True(standing.OfTheGoal);
        Assert.Null(standing.Viewer);
        Assert.NotEqual("Aoi", standing.Man.Name);
    }

    [Fact]
    public void SentAwayHeIsSpentAndTheNextOneWaitsHisWeek()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Donate("Aoi", 400);
        Frame(session);
        session.CallGoalToGate();

        Assert.True(session.SendAway()!.Value.OfTheGoal);
        Assert.Null(dojo.Goal.Man);
        Assert.Equal(250, dojo.Goal.Bits);
        Assert.False(session.CallGoalToGate());
    }

    /// <summary>The game was closed with him at the gate: he stands there again, under his own name.</summary>
    [Fact]
    public void HeStandsThereAfterAReload()
    {
        DojoState dojo = Dojo();
        ChatSession session = Session(dojo);
        _chat!.Donate("Aoi", 150);
        Frame(session);
        session.CallGoalToGate();
        string own = dojo.Goal.Man!.Name;

        DojoState after = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
        ChatSession again = Session(after);

        Assert.True(again.CallGoalToGate());
        Assert.Equal(own, again.Gate.Next()!.Value.Man.Name);
        Assert.NotNull(again.LetIn());
        Assert.Equal(0, after.Goal.Bits);
    }
}
