using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>
/// A term closed in the middle of a vote and opened again. The decisions protected: the voices and who raised them
/// come back, nobody votes twice over the reload, and the two sittings' journal replays to the same verdict.
/// </summary>
public class VoteOverASaveTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private ChatSession Sit(DojoState dojo, bool on = true)
    {
        ChatSession session = new(_ => _chat = new FakeChatSource(_clock), new SeededRandom(1), _clock);
        if (on)
        {
            session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        }

        session.BeginTerm(dojo);
        return session;
    }

    private IReadOnlyList<ChatOutcome> Frame(ChatSession session)
    {
        _clock.Advance(TimeSpan.FromSeconds(1));
        return session.Process(_clock.GetUtcNow());
    }

    private static DojoState Called()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry man = dojo.Roster.Living.First();
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        return dojo;
    }

    /// <summary>The first sitting: two for him and one against, and the game is closed with the vote open.</summary>
    private (DojoState Dojo, string Save) FirstSitting()
    {
        DojoState dojo = Called();
        ChatSession session = Sit(dojo);
        Assert.True(session.OpenVote());
        _chat!.Say("Aoi", "!bushi");
        _chat.Say("Botan", "!bushi");
        _chat.Say("Chiyo", "!ronin");
        Assert.Equal(3, Frame(session).OfType<SeppukuVoteCounted>().Count());

        string save = DojoSaveFile.Write(dojo);
        session.Dispose();
        return (dojo, save);
    }

    [Fact]
    public void TheVoteGoesOnAndTheWholeTermReplaysToTheSameVerdict()
    {
        (DojoState first, string save) = FirstSitting();
        Assert.DoesNotContain("Botan", save);

        DojoState second = DojoSaveFile.Load(save).State!;
        ChatSession session = Sit(second);
        Frame(session);
        Assert.Equal(ChatVoteStage.Open, session.VoteStage);
        Assert.Equal(new CrowdVerdict(2, 1), session.Vote!.Tally);

        // Without the reload's memory Aoi and Botan would save him with a second voice each.
        _chat!.Say("Aoi", "!bushi");
        _chat.Say("botan", "!bushi");
        _chat.Say("Daiki", "!ronin");
        _chat.Say("Emi", "!ronin");
        IReadOnlyList<ChatOutcome> said = Frame(session);
        Assert.Equal(2, said.OfType<SeppukuVoteCounted>().Count());
        Assert.Equal(2, said.OfType<CommandIgnored>().Count(one => one.Reason == IgnoredReason.AlreadySpoken));

        Assert.True(session.EndVote());
        TribunalVerdict verdict = second.AdvanceDay().Tribunal!;
        Assert.Equal(new CrowdVerdict(2, 3), verdict.Verdict);
        Assert.Equal(SeppukuOutcome.Seppuku, verdict.Outcome);
        Assert.False(verdict.DecidedByAudience);

        // The game appends both sittings to one file (SaveSlot).
        MoveJournal journal = MoveJournal.Parse(first.Journal.ToJsonl() + second.Journal.ToJsonl());
        ReplayReport report = MoveReplay.Run(journal);

        Assert.True(report.Faithful, report.Describe());
        Assert.Contains(report.Notes, note => note.Move.Kind == MoveKind.CastVote);
        Assert.False(report.Dojo.Roster.Find(verdict.Warrior)!.Warrior.IsAlive);
        Assert.Equal(DojoSaveFile.Write(second), DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>Saved, loaded and walked while the vote is still open.</summary>
    [Fact]
    public void AnOpenVoteReplaysAsAnOpenVote()
    {
        (DojoState first, string save) = FirstSitting();

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(first.Journal.ToJsonl()));

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(save, DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>The term comes back before the connection does: the vote waits, and can be ended all the same.</summary>
    [Fact]
    public void ItOpensAgainBeforeTheChatIsThere()
    {
        DojoState second = DojoSaveFile.Load(FirstSitting().Save).State!;
        ChatSession session = Sit(second);
        _chat!.StopAsync();
        Frame(session);

        Assert.Equal(ChatVoteStage.Open, session.VoteStage);
        Assert.True(session.EndVote());
        Assert.Equal(SeppukuOutcome.Pardoned, second.AdvanceDay().Tribunal!.Outcome);
    }

    /// <summary>Chat was turned off in between: nobody could speak, so the day must not stand for it.</summary>
    [Fact]
    public void WithChatOffItEndsAndTheVoicesStand()
    {
        DojoState second = DojoSaveFile.Load(FirstSitting().Save).State!;
        ChatSession session = Sit(second, on: false);
        Frame(session);

        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        Assert.Equal(new CrowdVerdict(2, 1), second.AdvanceDay().Tribunal!.Verdict);
    }
}
