using Domina.Chat;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests;

public class HubLinesTests
{
    [Theory]
    [InlineData(true, true, ClockSpeed.Fast, "the day waits for the vote")]
    [InlineData(false, true, ClockSpeed.Fast, "the yard waits for you")]
    [InlineData(false, false, ClockSpeed.Paused, "the hour is held")]
    [InlineData(false, false, ClockSpeed.Normal, "the hour turns")]
    [InlineData(false, false, ClockSpeed.Fast, "the hour turns · 2x")]
    [InlineData(false, false, ClockSpeed.Fastest, "the hour turns · 4x")]
    public void TheHourSaysWhatItWaitsForBeforeHowFastItRuns(bool voting, bool held, ClockSpeed speed, string said) =>
        Assert.Equal(said, HubLines.Hour(voting, held, speed));

    [Fact]
    public void TheVotesSlipCountsVoicesAndTime()
    {
        ChatVote vote = new(new WarriorId(1), "Hana", new CrowdVerdict(3, 1), TimeSpan.FromSeconds(67));

        Assert.Equal("3 bushi, 1 ronin · open for 1:07", TribunalModel.Count(vote));
        Assert.Equal("The chat is voting on Hana", YardText.VotingOn.With(("name", vote.Name)));
        Assert.StartsWith("!bushi lets him live", HubLines.Vote(lost: false), StringComparison.Ordinal);
        Assert.StartsWith("The connection to the chat is lost.", HubLines.Vote(lost: true), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, "A viewer's name you block was on 1 man. Nobody goes by it now.")]
    [InlineData(2, "A viewer's name you block was on 2 men. Nobody goes by it now.")]
    public void ABlockedNameIsCountedByTheMenItWasOn(int men, string said) =>
        Assert.Equal(said, HubText.BlockedNameWasOn.With(("n", men)));

    [Fact]
    public void TheSentencesWithHolesReadAsTheyDid()
    {
        Assert.Equal("day 12", HubText.OnDay.With(("day", 12)));
        Assert.Equal("Slot 2 could not be written. Your last save stands.", HubText.SlotNotWritten.With(("slot", 2)));
        Assert.Equal("It is kept in slot 2.", HubText.KeptInSlot.With(("slot", 2)));
        Assert.Equal("of 4 chosen", SortieText.OfChosen.With(("limit", 4)));
        Assert.Equal(
            "2 of 4 — skipped, the names show only when you reach a place. Settings brings them back.",
            YardText.GuideAt.With(("at", 2), ("count", 4)));
    }

    [Fact]
    public void TheThingsInTheYardAreCalledByTheirSheets() => Assert.Equal(
        ["the hut", "the board", "the rack", "the post", "the cart", "the men", "the gate"],
        new[]
        {
            TribunalText.Title, DayText.Title, ArmouryText.Title, SchoolText.Title, MarketText.Title,
            RosterText.Title, YardText.Gate,
        }.Select(name => name.ToString()));
}
