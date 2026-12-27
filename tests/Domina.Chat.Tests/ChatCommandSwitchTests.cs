using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>
/// The streamer's switches over the commands: what is off is a line of chat like any other, and <c>!no</c> has none.
/// </summary>
public class ChatCommandSwitchTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _chat;

    private ChatSession Session(DojoState dojo, ChatCommands on = ChatCommands.All)
    {
        ChatSession session = new(_ => _chat = new FakeChatSource(_clock), new SeededRandom(1), _clock) { Commands = on };
        session.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        session.BeginTerm(dojo);
        return session;
    }

    private IReadOnlyList<ChatOutcome> Frame(ChatSession session)
    {
        _clock.Advance(TimeSpan.FromSeconds(2));
        return session.Process(_clock.GetUtcNow());
    }

    private static RosterEntry Disgrace(DojoState dojo)
    {
        RosterEntry man = dojo.Roster.Living.First();
        dojo.HearNamed(man.Id, 10 - man.Warrior.Honor);
        dojo.AdvanceDay();
        Assert.Equal(man.Id, dojo.Tribunal.Standing?.Warrior);
        return man;
    }

    // ---------------------------------------------------------------- the switches

    [Theory]
    [InlineData("!bushi", ChatCommands.Voices)]
    [InlineData("!ronin", ChatCommands.Voices)]
    [InlineData("!bushi-Kenji", ChatCommands.NamedVoices)]
    [InlineData("!ronin-Kenji", ChatCommands.NamedVoices)]
    [InlineData("!join", ChatCommands.Join)]
    public void EachCommandIsUnderOneSwitch(string line, ChatCommands its)
    {
        Assert.True(ChatCommand.TryParse(line, out ChatCommand command));

        Assert.True(ChatCommands.All.Answers(command));
        Assert.True(its.Answers(command));
        Assert.False((ChatCommands.All & ~its).Answers(command));
    }

    [Fact]
    public void NoIsUnderNone()
    {
        Assert.True(ChatCommand.TryParse("!no", out ChatCommand command));
        Assert.Null(ChatCommandSwitches.Of(command));
        Assert.True(ChatCommands.None.Answers(command));
    }

    /// <summary>All eight ways the three can stand come back out of the file as they went in.</summary>
    [Fact]
    public void WhatIsOffComesBackOutOfTheFile()
    {
        for (ChatCommands on = ChatCommands.None; on <= ChatCommands.All; on++)
        {
            Assert.Equal(on, ChatCommandSwitches.ReadOff(ChatCommandSwitches.WriteOff(on)));
        }

        Assert.Empty(ChatCommandSwitches.WriteOff(ChatCommands.All));
    }

    /// <summary>A file edited by hand cannot switch off <c>!no</c>, nor anything by a word that is no command's.</summary>
    [Fact]
    public void AWordThatIsNoSwitchTurnsNothingOff()
    {
        Assert.Equal(ChatCommands.All, ChatCommandSwitches.ReadOff([]));
        Assert.Equal(ChatCommands.All, ChatCommandSwitches.ReadOff(["no", "!no", "", "Join", "all"]));
        Assert.Equal(
            ChatCommands.Voices | ChatCommands.NamedVoices, ChatCommandSwitches.ReadOff(["join", "join", "no"]));
    }

    // ------------------------------------------------------------- what is ignored

    /// <summary>A command that is off says nothing at all, not even that it was ignored; the viewer is heard as a speaker.</summary>
    [Fact]
    public void WhatIsOffIsALineOfChat()
    {
        DojoState dojo = NewGame.Create(7);
        string name = dojo.Roster.Living.First().Name;
        ChatSession session = Session(dojo, ChatCommands.None);

        _chat!.Say("ayse", "!join");
        _chat.Say("berk", $"!ronin-{name}");
        _chat.Say("can", "!bushi");

        Assert.Empty(Frame(session));
        Assert.NotNull(session.NameRecruit(dojo.Roster.Living.First().Id));
    }

    /// <summary>With <c>!join</c> off nobody is first in line, so the one who typed it is drawn like the rest.</summary>
    [Fact]
    public void JoinOffPutsNobodyFirst()
    {
        static int DrawnFirst(ChatCommands on)
        {
            ManualClock clock = new();
            int first = 0;
            for (ulong seed = 0; seed < 40; seed++)
            {
                ChatEngine engine = new(new SeededRandom(seed), clock) { Commands = on };
                ChatInbox inbox = new();
                foreach (string user in (string[])["ayse", "berk", "can", "deniz"])
                {
                    inbox.Post(new ChatMessage(ChatPlatform.Fake, user, clock.GetUtcNow(), user == "can" ? "!join" : "hello"));
                }

                engine.Process(inbox, new Roster());
                first += engine.Pool.Draw(new SeededRandom(seed), clock.GetUtcNow()) == "can" ? 1 : 0;
            }

            return first;
        }

        Assert.Equal(40, DrawnFirst(ChatCommands.All));
        Assert.InRange(DrawnFirst(ChatCommands.All & ~ChatCommands.Join), 1, 25);
    }

    /// <summary>The way out of the pool works with everything off, and takes the viewer out.</summary>
    [Fact]
    public void NoWorksWithEverythingOff()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo, ChatCommands.None);

        _chat!.Say("ayse", "hello");
        _chat.Say("ayse", "!no");

        Assert.Equal(new PoolLeft("ayse"), Assert.Single(Frame(session)));
        Assert.Null(session.NameRecruit(dojo.Roster.Living.First().Id));
    }

    /// <summary>One switch leaves the others alone.</summary>
    [Fact]
    public void TheOthersGoOnAnswering()
    {
        DojoState dojo = NewGame.Create(7);
        string name = dojo.Roster.Living.First().Name;
        ChatSession session = Session(dojo, ChatCommands.All & ~ChatCommands.NamedVoices);

        _chat!.Say("ayse", $"!ronin-{name}");
        _chat.Say("berk", "!join");

        Assert.Equal(new PoolJoined("berk"), Assert.Single(Frame(session)));
    }

    // ----------------------------------------------------------- the fight, the vote

    [Fact]
    public void AFightHearsNobodyWhileTheVoicesAreOff()
    {
        DojoState dojo = NewGame.Create(7);
        ChatSession session = Session(dojo, ChatCommands.All & ~ChatCommands.Voices);
        Assert.True(session.IsOn);
        Assert.False(session.TakesVoices);

        session.BeginFight(dojo.Roster.Living.Select(man => man.Id));
        _chat!.Say("ayse", "!bushi");
        Frame(session);

        Assert.False(session.Crowd!.Verdict.HasVotes);
    }

    /// <summary>Nobody could answer it, and the day would stand until the player ended it: so it is not asked.</summary>
    [Fact]
    public void NoVoteIsOpenedThatNobodyCanCastIn()
    {
        DojoState dojo = NewGame.Create(7);
        Disgrace(dojo);
        ChatSession session = Session(dojo, ChatCommands.All & ~ChatCommands.Voices);

        Assert.False(session.OpenVote());
        Assert.Equal(ChatVoteStage.NotAsked, session.VoteStage);

        session.Commands = ChatCommands.All;
        Assert.True(session.OpenVote());
    }

    /// <summary>The same as turning the chat off: the vote ends, and what was said stands.</summary>
    [Fact]
    public void SwitchingTheVoicesOffEndsAnOpenVote()
    {
        DojoState dojo = NewGame.Create(7);
        Disgrace(dojo);
        ChatSession session = Session(dojo);
        Assert.True(session.OpenVote());
        _chat!.Say("ayse", "!ronin");
        Frame(session);

        session.Commands &= ~ChatCommands.Voices;
        Frame(session);

        Assert.Equal(ChatVoteStage.Over, session.VoteStage);
        Assert.Equal(1, dojo.Tribunal.Standing!.Tally.Ronin);
    }

    // --------------------------------------------------------------- the journal

    /// <summary>
    /// The journal holds what the chat did and not what was typed. A term the chat spoke in is walked to the same end
    /// with every command switched off since.
    /// </summary>
    [Fact]
    public void AnOldJournalReplaysWhateverIsOffNow()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry man = Disgrace(dojo);
        string other = dojo.Roster.Living.First(one => one.Id != man.Id).Name;
        ChatSession session = Session(dojo);

        _chat!.Say("ayse", $"!bushi-{other}");
        Frame(session);
        Assert.True(session.OpenVote());
        _chat.Say("berk", "!ronin");
        _chat.Say("can", "!bushi");
        _chat.Say("deniz", "!bushi");
        Frame(session);
        string midway = dojo.Journal.ToJsonl();
        string saved = DojoSaveFile.Write(dojo);

        session.Commands = ChatCommands.None;
        Assert.Equal(saved, DojoSaveFile.Write(dojo));
        Assert.Equal(midway, dojo.Journal.ToJsonl());

        Frame(session);
        dojo.AdvanceDay();

        ReplayReport early = MoveReplay.Run(MoveJournal.Parse(midway));
        Assert.True(early.Faithful, early.Describe());
        Assert.Equal(saved, DojoSaveFile.Write(early.Dojo));

        ReplayReport whole = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(whole.Faithful, whole.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(whole.Dojo));
        Assert.Contains(whole.Notes, note => note.Move.Kind == MoveKind.CastVote);
    }
}
