using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests;

/// <summary>
/// Which job the board is about when several stand on it (docs/GDD.md §10), and that every line printed about a
/// job is about the one that was chosen.
/// </summary>
public class BoardChoiceTests
{
    private static DojoState Dojo(ulong seed = 12, SchoolTuning? school = null)
    {
        DojoState dojo = new(seed: seed, events: new EventTuning { ChancePerDay = 0 }, school: school);
        dojo.SetPurse(new Resources(Gold: 5000, Food: 400, Water: 400, Medicine: 20));

        for (int i = 0; i < 4; i++)
        {
            dojo.Roster.Recruit($"Man {i}");
        }

        return dojo;
    }

    /// <summary>
    /// A dojo on a day whose two postings differ in everything the screens print: the sighting and the party.
    /// </summary>
    private static DojoState WithTwoUnlikeJobs(SchoolTuning? school = null)
    {
        for (ulong seed = 1; seed < 200; seed++)
        {
            DojoState dojo = Dojo(seed, school);
            dojo.Decline();

            if (dojo.Board.Count == 2
                && dojo.Board[0].RequiredPartySize is null
                && dojo.Board[1].RequiredPartySize is not null)
            {
                return dojo;
            }
        }

        throw new InvalidOperationException("No seed put a duel beside a fresh open job.");
    }

    private static DojoState UnderRaid()
    {
        DojoState dojo = new(
            events: new EventTuning { ChancePerDay = 0 },
            province: new ProvinceTuning { Deniability = 1, MoveEveryDays = 2 });
        dojo.SetPurse(new Resources(Gold: 900, Food: 200, Water: 200));
        dojo.Roster.Recruit("Kenji");
        dojo.Province.Answer(dojo.Day);

        while (!dojo.UnderRaid)
        {
            dojo.AdvanceDay();
        }

        return dojo;
    }

    /// <summary>A board everything has been taken off: the day's own posting is struck through the save.</summary>
    private static DojoState WithAnEmptyBoard()
    {
        DojoSnapshot snapshot = DojoSaveFile.Capture(Dojo()) with { TakenOffers = [1] };
        return DojoSaveFile.Restore(snapshot).State ?? throw new InvalidOperationException("The save did not load.");
    }

    [Fact]
    public void TheNewestJobIsChosenUntilThePlayerPicks()
    {
        DojoState dojo = Dojo();
        dojo.Decline();

        Assert.Equal(dojo.Day, new BoardChoice().Of(dojo)!.Day);
    }

    [Fact]
    public void YesterdaysJobCanBeChosenAndTheNewestTakenBack()
    {
        DojoState dojo = Dojo();
        dojo.Decline();
        BoardChoice choice = new();

        choice.Pick(dojo, dojo.Day - 1);
        Assert.Equal(dojo.Day - 1, choice.Of(dojo)!.Day);

        choice.Pick(dojo, dojo.Day);
        Assert.Equal(dojo.Day, choice.Of(dojo)!.Day);
    }

    /// <summary>The job picked today is tomorrow's standing one; the morning leads with its own.</summary>
    [Fact]
    public void ANewMorningLeadsWithItsOwnPosting()
    {
        DojoState dojo = Dojo();
        dojo.Decline();
        BoardChoice choice = new();
        choice.Pick(dojo, dojo.Day);

        dojo.Decline();

        Assert.Contains(dojo.Board, offer => offer.Day == dojo.Day - 1);
        Assert.Equal(dojo.Day, choice.Of(dojo)!.Day);
    }

    /// <summary>A job that is not on the board is never given back, whatever was asked for.</summary>
    [Fact]
    public void AJobThatIsNotStandingIsNotChosen()
    {
        DojoState dojo = Dojo();
        dojo.Decline();
        dojo.Decline();
        BoardChoice choice = new();

        choice.Pick(dojo, 1);

        Assert.Equal(dojo.Day, choice.Of(dojo)!.Day);
    }

    [Fact]
    public void AnEmptyBoardGivesNoJobRatherThanATakenOne()
    {
        DojoState dojo = WithAnEmptyBoard();

        Assert.Empty(dojo.Board);
        Assert.Null(new BoardChoice().Of(dojo));
        Assert.Empty(OfferModel.Rows(dojo, null));
        Assert.Empty(OfferModel.DescribeBoard(dojo));
    }

    /// <summary>One posting is not a choice, so the sheet draws no list for it.</summary>
    [Fact]
    public void ASinglePostingHasNoRows()
    {
        DojoState dojo = Dojo();

        Assert.Single(dojo.Board);
        Assert.Empty(OfferModel.Rows(dojo, dojo.Board[0]));
    }

    [Fact]
    public void TheRowsAreNewestFirstAndMarkTheChosenOne()
    {
        DojoState dojo = Dojo();
        dojo.Decline();

        IReadOnlyList<PostingRow> rows = OfferModel.Rows(dojo, dojo.Board[1]);

        Assert.Equal([dojo.Day, dojo.Day - 1], rows.Select(row => row.Card.Day));
        Assert.Equal([false, true], rows.Select(row => row.Chosen));
    }

    /// <summary>The fee it pays today, the rule in GDD's words, and that there is no tomorrow for it.</summary>
    [Fact]
    public void AStandingJobSaysItsFeeHasFallenAndItIsTheLastDay()
    {
        DojoState dojo = Dojo();
        int full = OfferModel.Describe(dojo, dojo.Board[0]).PromisedReward;
        dojo.Decline();

        OfferCard fresh = OfferModel.Describe(dojo, dojo.Board[0]);
        OfferCard standing = OfferModel.Describe(dojo, dojo.Board[1]);

        Assert.Equal($"{fresh.PromisedReward} gold · posted today", fresh.Row);
        Assert.Equal($"{dojo.PromisedRewardFor(dojo.Board[1])} gold · standing, reduced fee · the last day", standing.Row);
        Assert.Equal("standing, reduced fee · the last day", standing.Stands);
        Assert.Equal("today and tomorrow", fresh.Stands);
        Assert.Contains($"day 1 at {full} gold", standing.Clause, StringComparison.Ordinal);
    }

    /// <summary>He is at the gate and nothing else can be picked, not even yesterday's work.</summary>
    [Fact]
    public void ARaidLeavesNothingToPick()
    {
        DojoState dojo = UnderRaid();
        BoardChoice choice = new();
        choice.Pick(dojo, dojo.Day - 1);

        EncounterOffer chosen = choice.Of(dojo)!;
        OfferCard card = OfferModel.Describe(dojo, chosen);

        Assert.Equal(dojo.Day, chosen.Day);
        Assert.Empty(OfferModel.Rows(dojo, chosen));
        Assert.True(card.IsRaid);
        Assert.False(card.IsStanding);
        Assert.Equal("the last day it can be taken", card.Stands);
        Assert.Equal("They are coming to the gate", SortieModel.Describe(dojo, chosen, []).Heading);
    }

    /// <summary>The terms sheet is the chosen job's: its road, its fee and the number it asks for.</summary>
    [Fact]
    public void TheTermsFollowTheChosenJob()
    {
        DojoState dojo = WithTwoUnlikeJobs();
        EncounterOffer standing = dojo.Board[1];
        OfferCard card = OfferModel.Describe(dojo, standing);

        SortieSheet sheet = SortieModel.Describe(dojo, standing, []);

        Assert.StartsWith(card.Sighting, sheet.Line, StringComparison.Ordinal);
        Assert.Equal($"{card.PromisedReward}", sheet.Pays.First(term => term.Label == "gold").Value);
        Assert.Equal($"it was {card.FullReward}", sheet.Pays.First(term => term.Label == "standing job").Value);
        Assert.Contains(
            $"exactly {standing.RequiredPartySize}",
            sheet.Costs.First(term => term.Label == "the party").Value,
            StringComparison.Ordinal);
        Assert.Equal("the last day it can be taken", sheet.Costs.First(term => term.Label == "the offer").Value);
    }

    /// <summary>The seats and the verdict are the chosen job's too, so the two sheets cannot part.</summary>
    [Fact]
    public void TheSeatsAndTheVerdictFollowTheChosenJob()
    {
        DojoState dojo = WithTwoUnlikeJobs();
        EncounterOffer fresh = dojo.Board[0];
        EncounterOffer standing = dojo.Board[1];
        int asked = standing.RequiredPartySize!.Value;
        List<WarriorId> tooMany = [.. dojo.Roster.Living.Take(asked + 1).Select(man => man.Id)];

        Assert.Equal(new Seats(asked, Exact: true), OfferModel.SeatsFor(standing));
        Assert.Equal(new Seats(EncounterOffer.MaxPartySize, Exact: false), OfferModel.SeatsFor(fresh));
        Assert.Equal(ExpeditionRefusal.WrongPartySize, OfferModel.Judge(dojo, standing, tooMany).Refusal);
        Assert.True(OfferModel.Judge(dojo, fresh, tooMany).CanSend);
    }

    [Fact]
    public void TheHutReadsTheChosenRoadOnTheTermsSheet()
    {
        DojoState dojo = WithTwoUnlikeJobs(new SchoolTuning { BuildDaysFactor = 0 });
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.DivinerHut));
        dojo.Hire(StaffRole.Diviner);
        EncounterOffer standing = dojo.Board[1];

        IReadOnlyList<EnemyLine> read = SortieModel.Describe(dojo, standing, []).Enemies;

        Assert.Equal(OfferModel.ReadOffer(dojo, standing), read);
        Assert.NotEqual(OfferModel.ReadOffer(dojo, dojo.Board[0]), read);
        Assert.StartsWith($"{standing.Enemies[0].BaseStats.MaxHealth:F0} health", read[0].Stats, StringComparison.Ordinal);
    }

    /// <summary>Fought, yesterday's job is off the board, and it cannot be chosen or judged fit again.</summary>
    [Fact]
    public void AJobThatWasTakenCannotBeChosenAgain()
    {
        DojoState dojo = Dojo();
        EncounterOffer taken = dojo.Board[0];
        List<RosterEntry> party = [.. dojo.Roster.Living.Take(taken.RequiredPartySize ?? 2)];
        new Expedition().Send(dojo, taken, party, new SeededRandom(4));

        BoardChoice choice = new();
        choice.Pick(dojo, taken.Day);

        Assert.Equal(dojo.Day, choice.Of(dojo)!.Day);
        Assert.Equal(
            ExpeditionRefusal.StaleOffer,
            OfferModel.Judge(dojo, taken, [dojo.Roster.FitForCampaign.First().Id]).Refusal);
    }
}
