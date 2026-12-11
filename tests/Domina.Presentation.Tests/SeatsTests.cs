using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>The seats of a road: how many it takes, and that a remembered choice cannot overfill them.</summary>
public class SeatsTests
{
    private static DojoState Dojo(int men)
    {
        DojoState dojo = new(seed: 12);
        dojo.SetPurse(new Resources(Gold: 2000, Food: 200, Water: 200, Medicine: 20));

        for (int i = 0; i < men; i++)
        {
            dojo.Roster.Recruit($"Man {i}");
        }

        return dojo;
    }

    [Fact]
    public void TheSeatsAreTheOffersOwn()
    {
        DojoState dojo = Dojo(1);
        OfferCard card = OfferModel.Describe(dojo, dojo.Board[0]);

        Seats seats = OfferModel.SeatsFor(dojo.Board[0]);

        Assert.Equal(card.RequiredPartySize ?? card.MaxPartySize, seats.Most);
        Assert.Equal(card.RequiredPartySize is not null, seats.Exact);
    }

    [Fact]
    public void RememberedChoiceIsCutToTheSeats()
    {
        DojoState dojo = Dojo(6);
        IReadOnlyList<WarriorId> all = [.. dojo.Roster.Living.Select(man => man.Id)];

        Assert.Equal(all.Take(2), OfferModel.Seated(dojo, all, new Seats(2, Exact: true)));
    }

    [Fact]
    public void ManInTheInfirmaryKeepsNoSeat()
    {
        DojoState dojo = Dojo(3);
        List<RosterEntry> men = [.. dojo.Roster.Living];
        men[0].Injure(4);

        Assert.Equal(
            [men[1].Id, men[2].Id],
            OfferModel.Seated(dojo, [.. men.Select(man => man.Id)], new Seats(EncounterOffer.MaxPartySize, Exact: false)));
    }

    [Theory]
    [InlineData(3, 4, false)]
    [InlineData(4, 4, true)]
    [InlineData(5, 4, true)]
    public void TheSeatsAreFullAtTheLastOne(int taken, int most, bool full) =>
        Assert.Equal(full, new Seats(most, Exact: false).Full(taken));

    [Fact]
    public void TheRuleSaysWhetherTheNumberIsExact()
    {
        Assert.Equal("This job takes exactly 2.", new Seats(2, Exact: true).Rule);
        Assert.Equal("At most 4 may walk this road.", new Seats(4, Exact: false).Rule);
    }
}
