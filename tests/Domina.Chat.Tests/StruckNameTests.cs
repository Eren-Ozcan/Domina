using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>Taking a viewer's name off a man: by one press, and by a word the streamer blocks.</summary>
public class StruckNameTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private ChatSession Session(DojoState dojo)
    {
        ChatSession session = new(_ => _chat = new FakeChatSource(_clock), new SeededRandom(1), _clock);
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        session.BeginTerm(dojo);
        return session;
    }

    private void Hear(ChatSession session, params string[] viewers)
    {
        foreach (string viewer in viewers)
        {
            _chat!.Say(viewer, "hello");
        }

        _clock.Advance(TimeSpan.FromSeconds(1));
        session.Process(_clock.GetUtcNow());
    }

    private static void AssertReplays(DojoState dojo)
    {
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    [Fact]
    public void OnePressAtTheGateAndTheViewerIsNotDrawnAgain()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        Hear(session, "Rude_1");
        Assert.Equal("Rude_1", session.CallToGate());

        string now = session.StrikeAtGate()!;

        GateArrival standing = session.Gate.Next()!.Value;
        Assert.Null(standing.Viewer);
        Assert.True(standing.Struck);
        Assert.Equal(now, standing.Man.Name);
        Assert.Contains(now, dojo.Market.Tuning.Names);
        Assert.Null(session.StrikeAtGate());

        // Neither his next line nor his own !join brings him back.
        _chat!.Say("rude_1", "!join");
        Hear(session, "Rude_1");
        Assert.Null(session.CallToGate());
        Assert.Null(session.NameRecruit(dojo.Roster.Living.First().Id));

        RosterEntry man = session.LetIn()!;
        Assert.Equal(now, man.Name);
        Assert.False(man.ViewerNamed);
        Assert.DoesNotContain("Rude", dojo.Journal.ToJsonl());
        Assert.DoesNotContain("Rude", DojoSaveFile.Write(dojo));
        AssertReplays(dojo);
    }

    [Fact]
    public void OnePressOnAManOfTheDojo()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        Hear(session, "Rude_1");
        Assert.Equal("Rude_1", session.NameRecruit(man.Id));
        Assert.True(man.ViewerNamed);

        string now = session.StrikeName(man.Id)!;

        Assert.Equal(now, man.Name);
        Assert.False(man.ViewerNamed);
        Hear(session, "Rude_1");
        Assert.Null(session.NameRecruit(dojo.Roster.Living.Last().Id));
        Assert.Equal(2, dojo.Journal.Moves.Count(move => move.Kind == MoveKind.Rename));
        AssertReplays(dojo);
    }

    /// <summary>
    /// A recruit was given the name of the viewer whose man stood in the gateway; that man then came in as
    /// "Rude_1 2", and striking the recruit left the name on him.
    /// </summary>
    [Fact]
    public void TheViewerAtTheGateIsNotDrawnForARecruit()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        Hear(session, "Rude_1");
        Assert.Equal("Rude_1", session.CallToGate());

        Assert.Null(session.NameRecruit(dojo.Roster.Living.First().Id));
        Assert.Equal("Rude_1", session.LetIn()!.Name);
    }

    /// <summary>The name is on the tribunal's books as well, and it goes from there too.</summary>
    [Fact]
    public void AStruckNameLeavesTheTribunal()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        Hear(session, "Rude_1");
        session.NameRecruit(man.Id);
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        session.OpenVote();
        Assert.Equal("Rude_1", session.Vote!.Name);

        string now = session.StrikeName(man.Id)!;

        Assert.Equal(now, session.Vote!.Name);
        AssertReplays(dojo);
    }

    /// <summary>The man is known as a viewer's after a reload, so the press is still there.</summary>
    [Fact]
    public void TheMarkIsSavedAndAnyOtherNameTakesItOff()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        RosterEntry man = dojo.Roster.Living.First();
        Hear(session, "Aoi");
        session.NameRecruit(man.Id);

        DojoState after = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
        Assert.True(after.Roster.Find(man.Id)!.ViewerNamed);

        after.RenameWarrior(man.Id, "Musashi");
        Assert.False(after.Roster.Find(man.Id)!.ViewerNamed);
        Assert.Null(Session(after).StrikeName(man.Id));
    }

    [Fact]
    public void ABlockedWordHoldsForLaterDrawsAndForTheMenWhoCarryIt()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo);
        List<RosterEntry> men = [.. dojo.Roster.Living.Take(2)];
        Hear(session, "xx_plonker_9");
        session.NameRecruit(men[0].Id);
        dojo.RenameWarrior(men[1].Id, "Plonker");
        Hear(session, "ThePlonkers");
        session.CallToGate();

        // The whole word: the man in the yard, and not the one at the gate who only has it inside a longer one.
        Assert.Equal(1, session.Block(["plonker"]));
        Assert.DoesNotContain("plonker", men[0].Name, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("ThePlonkers", session.Gate.Next()!.Value.Viewer);

        // The player's own name is his own.
        Assert.Equal("Plonker", men[1].Name);

        Assert.Equal(1, session.Block(["*plonker*"]));
        Assert.Null(session.Gate.Next()!.Value.Viewer);
        Hear(session, "plonker_2");
        Assert.Null(session.NameRecruit(men[0].Id));

        // The word is taken off, and the viewers can be drawn: they were blocked and never struck.
        session.Block([]);
        Assert.Contains("plonker", session.NameRecruit(men[0].Id));
        AssertReplays(dojo);
    }

    /// <summary>The word was added at the title, with no term open.</summary>
    [Fact]
    public void ATermOpenedLaterIsLookedOver()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry man = dojo.Roster.Living.First();
        dojo.RenameWarrior(man.Id, "plonker", viewers: true);
        ChatSession session = new(time: _clock);
        session.Block(["plonker"]);

        session.BeginTerm(dojo);

        Assert.NotEqual("plonker", man.Name);
    }

    [Theory]
    [InlineData("  Plonker ", "plonker", true)]
    [InlineData("*Plonk*", "*plonk*", true)]
    [InlineData("", "", false)]
    [InlineData("*123*", "*123*", false)]
    [InlineData("1337", "1337", false)]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcdefghij", "abcdefghijklmnopqrstuvwxyzabcdefghij", false)]
    public void AnEntryIsReadAndAUselessOneRefused(string typed, string kept, bool taken)
    {
        string? refused = UsernameFilter.Refuses(typed, out string entry);

        Assert.Equal(kept, entry);
        Assert.Equal(taken, refused is null);
        Assert.NotEqual(string.Empty, refused);
    }

    /// <summary>The seven words the game came with hold whatever the streamer adds.</summary>
    [Fact]
    public void TheGamesOwnWordsStay()
    {
        Assert.Equal(7, UsernameFilter.SeedList.Count);
        UsernameFilter filter = UsernameFilter.With(["plonker", "***"]);

        Assert.All(UsernameFilter.SeedList, word => Assert.False(filter.Allows(word.Trim('*'))));
        Assert.False(filter.Allows("plonker"));
        Assert.True(filter.Allows("Yoshitsune"));
    }
}
