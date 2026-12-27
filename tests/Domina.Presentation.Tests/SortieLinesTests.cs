using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class SortieLinesTests
{
    private static readonly Seats _open = new(4, Exact: false);

    private static PartyCandidate Man(bool fit = true, int days = 0) => new(new WarriorId(1), "Ren", fit, days, Score: 212.4);

    [Fact]
    public void AManWhoCanGoIsWeighed()
    {
        Assert.Equal("power 212", SortieLines.Power(Man()));
        Assert.Equal("fit for the road", SortieLines.Stands(Man(), ticked: false, full: false));
        Assert.Equal("going", SortieLines.Stands(Man(), ticked: true, full: false));
        Assert.Equal("the seats are full", SortieLines.Stands(Man(), ticked: false, full: true));
        Assert.Empty(SortieLines.Shut(Man(), full: false, _open));
    }

    [Fact]
    public void AManAbedCountsHisDaysWhateverTheSeats()
    {
        Assert.Empty(SortieLines.Power(Man(fit: false, days: 1)));
        Assert.Equal("infirmary, 1 day", SortieLines.Stands(Man(fit: false, days: 1), ticked: false, full: true));
        Assert.Equal("infirmary, 5 days", SortieLines.Stands(Man(fit: false, days: 5), ticked: false, full: false));
        Assert.Equal("A man in the infirmary is not sent out.", SortieLines.Shut(Man(fit: false, days: 5), full: true, _open));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFullRoadSaysItsRuleAndTheWayRoundIt(bool exact)
    {
        Seats seats = new(3, exact);

        Assert.Equal($"{seats.Rule} Untick a man to make room for him.", SortieLines.Shut(Man(), full: true, seats));
    }

    [Theory]
    [InlineData(ExpeditionRefusal.EmptyParty, "Nobody is ticked.")]
    [InlineData(ExpeditionRefusal.StaleOffer, "This job is no longer on the board.")]
    [InlineData(ExpeditionRefusal.WrongPartySize, "At most 4 may walk this road.")]
    [InlineData(ExpeditionRefusal.Unfit, "One of those ticked is not fit for an expedition.")]
    [InlineData(ExpeditionRefusal.NotInRoster, "One of those ticked is not on the roster.")]
    public void EveryRefusalOfThePartyHasItsSentence(ExpeditionRefusal refusal, string said) =>
        Assert.Equal(said, SortieLines.Refusal(refusal, _open));

    [Fact]
    public void TheDayOutIsPricedInWhatItDrawsOffTheStore()
    {
        Assert.Equal("one day · the store is not drawn", SortieModel.OneDay(Resources.Empty));
        Assert.Equal("one day · 4 food, 8 water", SortieModel.OneDay(new Resources(Food: 4, Water: 8)));
        Assert.Equal("one day · 12 gold, 4 food, 8 water", SortieModel.OneDay(new Resources(Gold: 12, Food: 4, Water: 8)));
    }
}
