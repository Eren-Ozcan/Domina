using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// How the artificial crowd is told (docs/GDD.md §9): one mood and its multiplier, no votes, and never as the
/// chat's own word. The hut says who gives the verdict.
/// </summary>
public class OnlookersTests
{
    private static AudienceReading Said(double ratio, double honour, double fee, AudienceMood mood) =>
        new(ratio, honour, fee, mood, default);

    private static AudienceReading Sour { get; } = Said(0.14, -8.64, 0.82, AudienceMood.Displeased);

    private static Homecoming Home(int fee, double honour) => new(
        "Victory",
        [new HomecomingMan(new WarriorId(1), "Ayame", false, false, 0, string.Empty) { CrowdHonor = honour }],
        [])
    { Fee = fee };

    [Fact]
    public void TheFieldPrintsOneMoodAndTheMultiplierInForce()
    {
        Assert.Equal(
            new AudienceLine("displeased ×0.82", "honour -8.6", -1), CrowdModel.Live(Sour, paysFee: true, canSpeak: false));
        Assert.Equal("displeased", CrowdModel.Live(Sour, paysFee: false, canSpeak: false).Mood);
        Assert.Equal(1, CrowdModel.Live(Said(0.7, 4.8, 1.1, AudienceMood.Pleased), true, false).Leaning);
    }

    [Fact]
    public void BeforeTheFirstBlowItIsOnlyWatching() => Assert.Equal(
        new AudienceLine("watching", string.Empty, 0),
        CrowdModel.Live(Said(0.5, 0, 1, AudienceMood.Waiting), paysFee: true, canSpeak: false));

    [Fact]
    public void AQuietChatIsToldHowToOverruleIt() => Assert.Equal(
        "honour -8.6  ·  type !bushi or !ronin", CrowdModel.Live(Sour, paysFee: true, canSpeak: true).Effect);

    [Fact]
    public void AStalledFightCountsForNothing() => Assert.Equal(
        "the fight stalled, it counts for nothing", CrowdModel.Live(Sour, true, true, stalled: true).Effect);

    [Fact]
    public void TheSheetSaysWhoJudgedAndWhatItCameTo()
    {
        Assert.Equal(
            [
                "The onlookers went home displeased.",
                "Honour -8.6 for each man who walked back.",
                "The fee was counted ×0.82, and came to 147 gold.",
            ],
            CrowdModel.Aftermath(Sour, Home(147, -8.64), chatIsOn: false));
        Assert.Equal(
            "Nobody in the chat spoke, so the game's own onlookers judged. They went home displeased.",
            CrowdModel.Aftermath(Sour, Home(147, -8.64), chatIsOn: true)[0]);
        Assert.Equal(
            ["The onlookers went home unmoved. It changed nothing."],
            CrowdModel.Aftermath(Said(0.5, 0, 1, AudienceMood.Indifferent), Home(147, 0), chatIsOn: false));
    }

    [Fact]
    public void TheHeadingNamesTheChatOnlyWhenItSpoke()
    {
        Assert.Equal("What the onlookers made of it", CrowdModel.Heading(new CrowdSaid(null, Sour)));
        Assert.Equal(
            "What the chat made of it",
            CrowdModel.Heading(new CrowdSaid(new LiveHonorResult(new CrowdVerdict(1, 0), 12, 1.25), null)));
    }

    /// <summary>No mood is told with a count, a vote or the chat's name in it.</summary>
    [Fact]
    public void NoMoodPretendsToBeAChat()
    {
        foreach (AudienceMood mood in Enum.GetValues<AudienceMood>())
        {
            AudienceReading reading = Said(0.3, -4.8, 0.9, mood);
            string told = string.Join(' ', [CrowdModel.Live(reading, true, false).Mood, .. CrowdModel.Aftermath(reading, Home(10, -4.8), false)]);
            Assert.DoesNotContain("chat", told);
            Assert.DoesNotContain("vote", told);
            Assert.DoesNotContain("bushi", told);
            Assert.DoesNotContain("ronin", told);
        }
    }

    [Fact]
    public void TheHutSaysWhoDecides()
    {
        DojoState dojo = new(events: new EventTuning { ChancePerDay = 0 });
        RosterEntry man = dojo.Roster.Recruit("Kenji");
        man.Warrior.Honor = 5;
        dojo.AdvanceDay();

        Assert.Contains("No chat is being read", TribunalModel.Describe(dojo).Tally);
        Assert.Equal(
            "The chat has been voting for 0:41. Nobody has spoken yet, and one voice decides it.",
            TribunalModel.Describe(dojo, ChatVoteStage.Open, TimeSpan.FromSeconds(41.2)).Tally);
        Assert.Contains("nobody spoke. The yard decides", TribunalModel.Describe(dojo, ChatVoteStage.Over).Tally);

        dojo.CastVote("viewer", bushi: false);
        Assert.Equal(
            "The chat is calling him ronin — 1 to 0, after 1:02:03.",
            TribunalModel.Describe(dojo, ChatVoteStage.Open, new TimeSpan(1, 2, 3)).Tally);
        Assert.Equal(
            "The chat has called him ronin — 1 to 0. The verdict falls when the day closes.",
            TribunalModel.Describe(dojo, ChatVoteStage.Over).Tally);
    }

    /// <summary>While the day stands for a vote, the screens say what it waits for and that the player ends it.</summary>
    [Fact]
    public void AnOpenVoteSaysHowItEnds()
    {
        ChatVote vote = new(new WarriorId(1), "Kenji", new CrowdVerdict(12, 3), TimeSpan.FromSeconds(65));

        Assert.Equal("vote 1:05 · 12 bushi, 3 ronin", TribunalModel.Strip(vote));
        Assert.Equal(
            "The day waits for the chat's vote on Kenji. It has no time limit: it closes when you end it.",
            TribunalModel.Waits("Kenji"));
        Assert.Contains("the yard decides", TribunalModel.Ending(CrowdVerdict.Silent));
        Assert.Contains("stands", TribunalModel.Ending(vote.Tally));
        Assert.DoesNotContain(ChatWords.All, word => word.Does.Contains("for a minute", StringComparison.Ordinal));
    }
}
