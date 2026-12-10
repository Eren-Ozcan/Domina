using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>
/// Who judges a watched fight (docs/GDD.md §9): the artificial crowd where nobody types, and never beside a viewer.
/// </summary>
public class WatchedFightTests
{
    private readonly ManualClock _clock = new();
    private FakeChatSource? _source;

    private ChatSession Chat(DojoState dojo, bool on)
    {
        ChatSession chat = new(_ => _source = new FakeChatSource(_clock), new SeededRandom(1), _clock);
        if (on)
        {
            chat.Connect(new ChatSettings { Enabled = true, Channel = "dojo" });
        }

        chat.BeginTerm(dojo);
        return chat;
    }

    /// <summary>The day's fight as the hub plays it, with one line typed early in it if there is one.</summary>
    private (DojoState Dojo, CrowdSaid? Books, CrowdSaid Live, CrowdSaid After, ExpeditionResult Home) Play(
        bool chatIsOn, string? line = null, bool stalls = false)
    {
        DojoState dojo = NewGame.Create(7);
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
        BattleSetup setup = Expedition.Prepare(dojo, offer, party, collectEvents: true);
        ChatSession chat = Chat(dojo, chatIsOn);
        WatchedFight watched = new(chat, dojo, setup);

        var fight = new Battle(setup, new SeededRandom(31));
        CrowdSaid live = watched.Now(fight.Events);
        for (int tick = 0; fight.Step(); tick++)
        {
            if (tick == 5 && line is not null)
            {
                _source!.Say("viewer", line);
                _clock.Advance(TimeSpan.FromSeconds(1.0 / 60));
                chat.Process(_clock.GetUtcNow());
            }

            live = watched.Now(fight.Events);
        }

        BattleResult result = stalls ? fight.Result! with { Outcome = BattleOutcome.Stalled } : fight.Result!;
        CrowdSaid? books = watched.End(result);
        CrowdSaid after = watched.Now(result.Events);
        return (dojo, books, live, after, new Expedition().Settle(dojo, setup, result, offer, 31ul));
    }

    private static Move? Line(DojoState dojo) => dojo.Journal.Moves.SingleOrDefault(m => m.Kind == MoveKind.CrowdSpoke);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhereNobodyTypesTheArtificialCrowdJudges(bool chatIsOn)
    {
        (DojoState dojo, CrowdSaid? books, _, CrowdSaid after, ExpeditionResult home) = Play(chatIsOn);

        Assert.Null(books!.Voices);
        Assert.Equal(books, after);
        Assert.Equal("audience", Line(dojo)!.Text("by"));
        Assert.Equal(books.Audience!.Value.RewardMultiplier, Line(dojo)!.Measure("reward"));
        Assert.All(home.Aftermath.Warriors.Where(w => !w.Died), w => Assert.Equal(books.Audience.Value.HonorDelta, w.CrowdHonor));

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    /// <summary>One viewer against the men, in a fight the artificial crowd has an opinion of: his word is all there is.</summary>
    [Fact]
    public void OneRealVoiceSilencesIt()
    {
        (DojoState dojo, CrowdSaid? books, CrowdSaid live, CrowdSaid after, ExpeditionResult home) = Play(true, "!ronin");

        Assert.All(new[] { books!, live, after }, said =>
        {
            Assert.Null(said.Audience);
            Assert.Equal((0, 1), (said.Voices!.Verdict.Bushi, said.Voices.Verdict.Ronin));
        });
        Assert.Null(Line(dojo)!.Text("by"));
        Assert.Equal(0.75, Line(dojo)!.Measure("reward"));
        Assert.All(home.Aftermath.Warriors.Where(w => !w.Died), w => Assert.Equal(-12, w.CrowdHonor));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("!ronin")]
    public void AStalledFightTakesNothingFromEither(string? line)
    {
        (DojoState dojo, CrowdSaid? books, _, CrowdSaid after, ExpeditionResult home) = Play(true, line, stalls: true);

        Assert.Null(books);
        Assert.Null(Line(dojo));
        Assert.Equal(line is null, after.Voices is null);
        Assert.All(home.Aftermath.Warriors, w => Assert.Equal(0, w.CrowdHonor));
    }
}
