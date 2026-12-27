using Domina.Core.Campaign;
using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

public class DayLinesTests
{
    private static OfferCard Job(int age = 0, int? exactly = null) => new(
        Day: 3, Threat: ThreatBand.Rising, Sighting: "Duelist", RequiredPartySize: exactly, MaxPartySize: 4,
        PromisedReward: 90, AgeDays: age, FullReward: 120);

    private static BountyCard Head(bool accepted, int daysLeft = 5) => new(
        "Jubei — Two-Faced", "a temple priest", ThreatBand.Dire, 300, daysLeft, 6, 10, accepted);

    [Fact]
    public void TheYardIsCounted() => Assert.Equal(
        "6 of 8 beds taken  ·  spirits steady  ·  3 sake for a feast",
        DayLines.Yard(new RosterSummary(Living: 6, Fit: 4, Recovering: 2, Fallen: 1, PartyCapacity: 4, Beds: 8, Morale: 50, Sake: 3)));

    [Fact]
    public void TheThreatIsReadInWords() => Assert.Equal(
        ["patrol work", "an ordinary day", "the roster should prepare", "a high risk of death"],
        Enum.GetValues<ThreatBand>().Select(DayLines.Threat));

    [Fact]
    public void AJobThatHasStoodSaysWhatItPaidAtFirst()
    {
        Assert.Equal("90 gold", DayLines.Reward(Job()));
        Assert.Equal("90 gold — 120 on the day it was posted", DayLines.Reward(Job(age: 2)));
    }

    [Fact]
    public void AJobSaysHowManyItTakes()
    {
        Assert.Equal("at most 4", DayLines.Party(Job()));
        Assert.Equal("exactly 1", DayLines.Party(Job(exactly: 1)));
    }

    [Fact]
    public void TheContractNamesItsPatronUntilThePromiseIsGiven()
    {
        Assert.Equal("Jubei — Two-Faced — a temple priest", DayLines.Contract(Head(accepted: false)));
        Assert.Equal("The promise is given: Jubei — Two-Faced.", DayLines.Contract(Head(accepted: true)));
        Assert.Equal("once given, 10 honour off the roster", DayLines.Broken(Head(accepted: false)));
        Assert.Equal("the roster loses 10 honour", DayLines.Broken(Head(accepted: true)));
        Assert.Equal(
            "The promise is given: Jubei — Two-Faced, last day 12.", DayLines.Promised("Jubei — Two-Faced", 12));
    }

    [Theory]
    [InlineData(0, "the last day")]
    [InlineData(1, "the last day")]
    [InlineData(2, "2 days")]
    public void TheContractCountsItsDays(int daysLeft, string said) =>
        Assert.Equal(said, DayLines.Time(Head(accepted: false, daysLeft)));

    [Fact]
    public void APartyIsReadByItsTierAndWhatThatIsWorth() => Assert.Equal(
        "cold · prices ×1.10",
        DayLines.Patron(new PatronCard(Patron.Guild, "The merchant guild", StandingTier.Cold, "prices ×1.10", 40, true)));
}
