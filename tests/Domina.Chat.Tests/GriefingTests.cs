using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>
/// A chat that came to do harm (docs/ROADMAP.md, Phase 9): what it can take from the dojo, and how much.
/// </summary>
public class GriefingTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private (DojoState Dojo, ChatSession Session) Open()
    {
        ChatSession session = new(_ => _chat = new FakeChatSource(_clock), new SeededRandom(1), _clock);
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        DojoState dojo = NewGame.Create(7);
        dojo.SetPurse(new Resources(Gold: 3000, Food: 200, Water: 200));
        session.BeginTerm(dojo);
        return (dojo, session);
    }

    private IReadOnlyList<ChatOutcome> Frame(ChatSession session)
    {
        _clock.Advance(TimeSpan.FromSeconds(2));
        return session.Process(_clock.GetUtcNow());
    }

    private void Wave(ChatSession session, string who, int many, string line)
    {
        for (int i = 0; i < many; i++)
        {
            _chat!.Say($"{who}{i}", line);
        }

        Frame(session);
    }

    private static void AssertReplays(DojoState dojo)
    {
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>However many name him and in however many waves, a day moves a man four points and no more.</summary>
    [Theory]
    [InlineData("!ronin", -4)]
    [InlineData("!bushi", 4)]
    public void ARaidByNameStopsAtTheDaysCeiling(string verb, double most)
    {
        (DojoState dojo, ChatSession session) = Open();
        RosterEntry man = dojo.Roster.Living.First();
        RosterEntry other = dojo.Roster.Living.Last();
        double before = man.Warrior.Honor;
        double otherBefore = other.Warrior.Honor;

        Wave(session, "first", 300, $"{verb}-{man.Name}");
        int moves = dojo.Journal.Count;
        Wave(session, "second", 300, $"{verb}-{man.Name}");

        Assert.Equal(before + most, man.Warrior.Honor, 6);
        Assert.Equal(moves, dojo.Journal.Count);

        // It is his ceiling and not the dojo's.
        Wave(session, "third", 1, $"{verb}-{other.Name}");
        Assert.Equal(otherBefore + (most / 10), other.Warrior.Honor, 6);
        AssertReplays(dojo);
    }

    /// <summary>The ceiling is on where the day leaves him, so the other side can always answer.</summary>
    [Fact]
    public void AtTheCeilingTheOtherSideIsStillHeard()
    {
        (DojoState dojo, ChatSession session) = Open();
        RosterEntry man = dojo.Roster.Living.First();
        double before = man.Warrior.Honor;

        Wave(session, "troll", 100, $"!ronin-{man.Name}");
        Wave(session, "friend", 5, $"!bushi-{man.Name}");
        Assert.Equal(before - 2, man.Warrior.Honor, 6);

        Wave(session, "crowd", 300, $"!bushi-{man.Name}");
        Assert.Equal(before + 4, man.Warrior.Honor, 6);
    }

    /// <summary>A new day opens it again; closing the game and opening it does not.</summary>
    [Fact]
    public void OnlyTheNextDayOpensTheCeilingAgain()
    {
        (DojoState dojo, ChatSession session) = Open();
        WarriorId id = dojo.Roster.Living.First().Id;
        Wave(session, "first", 100, $"!ronin-{dojo.Roster.Find(id)!.Name}");

        DojoState again = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
        session.EndTerm();
        session.BeginTerm(again);
        RosterEntry man = again.Roster.Find(id)!;
        double held = man.Warrior.Honor;
        Wave(session, "second", 100, $"!ronin-{man.Name}");
        Assert.Equal(held, man.Warrior.Honor);

        again.AdvanceDay();
        double morning = man.Warrior.Honor;
        Wave(session, "third", 100, $"!ronin-{man.Name}");
        Assert.Equal(morning - 4, man.Warrior.Honor, 6);
    }

    /// <summary>However many men a raid drags down, one stands at a time and one day costs one life.</summary>
    [Fact]
    public void ARaidOnTheWholeRosterTakesOneManADay()
    {
        (DojoState dojo, ChatSession session) = Open();
        foreach (RosterEntry man in dojo.Roster.Living.ToList())
        {
            dojo.HearNamed(man.Id, -45);
        }

        dojo.AdvanceDay();
        int before = dojo.Roster.Living.Count();
        Assert.True(before > 1);
        Assert.True(session.OpenVote());
        for (int i = 0; i < 500; i++)
        {
            _chat!.Say($"troll{i}", "!ronin");
        }

        Frame(session);
        Assert.Equal(SeppukuOutcome.Seppuku, dojo.AdvanceDay().Tribunal!.Outcome);
        Assert.Equal(before - 1, dojo.Roster.Living.Count());
    }

    /// <summary>One troll at a vote weighs one voice, whatever he types and however he writes his name.</summary>
    [Fact]
    public void OneTrollIsOneVoice()
    {
        (DojoState dojo, ChatSession session) = Open();
        RosterEntry man = dojo.Roster.Living.First();
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        Assert.True(session.OpenVote());

        for (int i = 0; i < 300; i++)
        {
            _chat!.Say(i % 2 == 0 ? "Troll" : " tROLL ", i % 3 == 0 ? "!RONIN" : "!ronin");
        }

        _chat!.Say("a", "!bushi");
        _chat.Say("b", "!bushi");
        Frame(session);

        Assert.Equal(new CrowdVerdict(2, 1), dojo.Tribunal.Standing!.Tally);
        Assert.Equal(SeppukuOutcome.Pardoned, dojo.AdvanceDay().Tribunal!.Outcome);
        Assert.True(man.Warrior.IsAlive);
    }

    /// <summary>Lines made to break the reader reach neither the dojo nor its journal.</summary>
    [Fact]
    public void LinesMadeToBreakThingsChangeNothing()
    {
        (DojoState dojo, ChatSession session) = Open();
        double[] honour = [.. dojo.Roster.Living.Select(m => m.Warrior.Honor)];
        int moves = dojo.Journal.Count;
        string[] lines =
        [
            "!ronin-", "!ronin--", "!ronin- ", "!ronin-\0", "!ronin-\"},{\"", "!ronin-\u202Eijnek", "!!ronin", "!ronin",
            "!bushi-" + new string('a', 5000), "!no-", "!join-\n!ronin", "\u200B!ronin-x", "!ronin-🗡️",
        ];

        for (int i = 0; i < lines.Length; i++)
        {
            _chat!.Say($"troll{i}", lines[i]);
        }

        Frame(session);

        Assert.Equal(honour, dojo.Roster.Living.Select(m => m.Warrior.Honor));
        Assert.Equal(moves, dojo.Journal.Count);
    }
}
