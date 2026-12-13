using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// The day's offer screen's model. Three decisions are protected: the enemy roster is never given to
/// the screen, the reward is readable before going in, and the expedition being refused is visible
/// bilinir.
/// </summary>
public class OfferModelTests
{
    private static DojoState Stocked(ulong seed = 12, bool instantBuild = false)
    {
        DojoState state = new(
            seed: seed,
            school: instantBuild ? new SchoolTuning { BuildDaysFactor = 0 } : null);
        state.SetPurse(new Resources(Gold: 2000, Food: 200, Water: 200, Medicine: 20));
        return state;
    }

    [Fact]
    public void TheCardCarriesTheBandAndTheSightingNotTheEnemies()
    {
        DojoState dojo = Stocked();

        OfferCard card = OfferModel.Describe(dojo, dojo.Board[0]);

        Assert.Equal(dojo.Day, card.Day);
        Assert.Equal(dojo.Offer.Threat, card.Threat);
        Assert.Equal(dojo.Offer.Sighting, card.Sighting);
        Assert.Equal(EncounterOffer.MaxPartySize, card.MaxPartySize);
    }

    /// <summary>The reward must be readable before going in; otherwise "take it or leave it" is a gamble.</summary>
    [Fact]
    public void TheRewardIsReadableBeforeEntering()
    {
        DojoState dojo = Stocked();

        Assert.True(OfferModel.Describe(dojo, dojo.Board[0]).PromisedReward > 0);
    }

    /// <summary>The patron raises the reward — the card must show the number the school applied.</summary>
    [Fact]
    public void TheCardReadsTheSchoolAdjustedReward()
    {
        DojoState dojo = Stocked(instantBuild: true);
        int before = OfferModel.Describe(dojo, dojo.Board[0]).PromisedReward;

        dojo.SetPurse(dojo.Resources with { Gold = 5000 });
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Steward));
        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Patron));

        Assert.True(OfferModel.Describe(dojo, dojo.Board[0]).PromisedReward > before);
    }

    [Fact]
    public void TheWoundedAreListedButNotFit()
    {
        DojoState dojo = Stocked();
        RosterEntry ready = dojo.Roster.Recruit("Zenji");
        RosterEntry wounded = dojo.Roster.Recruit("Aiko");
        RosterEntry dead = dojo.Roster.Recruit("Botan");
        wounded.Injure(3);
        dojo.Roster.Kill(dead.Id);

        IReadOnlyList<PartyCandidate> candidates = OfferModel.Candidates(dojo);

        Assert.Equal([ready.Id, wounded.Id], candidates.Select(c => c.Id));
        Assert.True(candidates[0].Fit);
        Assert.False(candidates[1].Fit);
        Assert.Equal(3, candidates[1].RecoveryDaysRemaining);
    }

    [Fact]
    public void AnEmptyPartyIsRefused()
    {
        DojoState dojo = Stocked();
        dojo.Roster.Recruit("Zenji");

        PartyVerdict verdict = OfferModel.Judge(dojo, dojo.Board[0], []);

        Assert.False(verdict.CanSend);
        Assert.Equal(ExpeditionRefusal.EmptyParty, verdict.Refusal);
    }

    [Fact]
    public void AWoundedWarriorClosesTheButton()
    {
        DojoState dojo = Stocked();
        RosterEntry wounded = dojo.Roster.Recruit("Aiko");
        wounded.Injure(3);

        Assert.Equal(ExpeditionRefusal.Unfit, OfferModel.Judge(dojo, dojo.Board[0], [wounded.Id]).Refusal);
    }

    [Fact]
    public void AFifthWarriorDoesNotFitInTheParty()
    {
        DojoState dojo = Stocked();
        List<WarriorId> party =
            [.. Enumerable.Range(1, 5).Select(i => dojo.Roster.Recruit($"Warrior {i}").Id)];

        PartyVerdict verdict = OfferModel.Judge(dojo, dojo.Board[0], party);

        Assert.Equal(ExpeditionRefusal.WrongPartySize, verdict.Refusal);
        Assert.Equal(5, verdict.Size);
    }

    /// <summary>A dead warrior's id can stay on the screen; the verdict does not silently drop him.</summary>
    [Fact]
    public void AnIdThatIsNoLongerInTheRosterIsRefusedNotDropped()
    {
        DojoState dojo = Stocked();
        RosterEntry ready = dojo.Roster.Recruit("Zenji");

        PartyVerdict verdict = OfferModel.Judge(dojo, dojo.Board[0], [ready.Id, new WarriorId(9999)]);

        Assert.Equal(ExpeditionRefusal.NotInRoster, verdict.Refusal);
        Assert.Equal(2, verdict.Size);
    }

    [Fact]
    public void AFitWarriorCanBeSent()
    {
        DojoState dojo = Stocked();
        RosterEntry ready = dojo.Roster.Recruit("Zenji");

        Assert.True(OfferModel.Judge(dojo, dojo.Board[0], [ready.Id]).CanSend);
        Assert.Equal([ready], OfferModel.Party(dojo, [ready.Id]));
    }

    [Fact]
    public void ABoardWithNoContractShowsNoCard()
    {
        DojoState dojo = Stocked();

        Assert.Equal(dojo.Bounty is null, OfferModel.DescribeBounty(dojo) is null);
    }

    [Fact]
    public void AnAcceptedContractIsMarkedOnTheCard()
    {
        DojoState dojo = Stocked();
        BountyContract contract = OpenContract(dojo);

        Assert.False(OfferModel.DescribeBounty(dojo)!.Value.Accepted);
        Assert.NotNull(dojo.AcceptBounty());

        BountyCard card = OfferModel.DescribeBounty(dojo)!.Value;

        Assert.True(card.Accepted);
        Assert.Equal(contract.Target.Name, card.TargetName);
        Assert.Equal(contract.Reward, card.Reward);
        Assert.Equal(contract.DaysLeft(dojo.Day), card.DaysLeft);
    }

    /// <summary>A party cannot be sent against an expired contract — even if the promise was given.</summary>
    [Fact]
    public void AClosedContractRefusesTheParty()
    {
        DojoState dojo = Stocked();
        BountyContract contract = OpenContract(dojo);
        RosterEntry ready = dojo.Roster.Recruit("Zenji");

        Assert.True(OfferModel.JudgeBounty(dojo, contract, [ready.Id]).CanSend);

        while (contract.IsOpenOn(dojo.Day))
        {
            dojo.Decline();
        }

        Assert.Equal(
            ExpeditionRefusal.StaleOffer,
            OfferModel.JudgeBounty(dojo, contract, [ready.Id]).Refusal);
    }

    /// <summary>There are days with no contract on the board; days pass until the first posted one is found.</summary>
    private static BountyContract OpenContract(DojoState dojo)
    {
        for (int guard = 0; guard < 30; guard++)
        {
            if (dojo.Bounty is BountyContract contract)
            {
                return contract;
            }

            dojo.Decline();
        }

        throw new InvalidOperationException("No contract was posted on the board in 30 days.");
    }

    /// <summary>No hut, no reading: the screen is given nothing it has not paid for.</summary>
    [Fact]
    public void WithoutTheHutTheScreenReadsNothingOfTheEnemy()
    {
        DojoState dojo = Stocked();

        Assert.Empty(OfferModel.ReadOffer(dojo, dojo.Board[0]));
    }

    /// <summary>The empty hut names them; the diviner in it prints the numbers as well.</summary>
    [Fact]
    public void TheHutNamesTheEnemyAndTheDivinerPricesHim()
    {
        DojoState dojo = Stocked(instantBuild: true);
        dojo.BuySchoolNode(SchoolNodeId.DivinerHut);

        IReadOnlyList<EnemyLine> named = OfferModel.ReadOffer(dojo, dojo.Board[0]);
        Assert.NotEmpty(named);
        Assert.All(named, line => Assert.Null(line.Stats));

        dojo.Hire(StaffRole.Diviner);

        IReadOnlyList<EnemyLine> priced = OfferModel.ReadOffer(dojo, dojo.Board[0]);
        Assert.Equal(named.Count, priced.Count);
        Assert.All(priced, line => Assert.False(string.IsNullOrWhiteSpace(line.Stats)));
    }

    /// <summary>
    /// The board the screen draws: several postings, newest first, each carrying the days it has left.
    /// </summary>
    [Fact]
    public void TheBoardCarriesEveryStandingPostingAndItsClock()
    {
        DojoState dojo = Stocked();
        dojo.Decline();
        dojo.Decline();

        IReadOnlyList<OfferCard> board = OfferModel.DescribeBoard(dojo);

        Assert.Equal(dojo.Board.Count, board.Count);
        Assert.Equal(dojo.Day, board[0].Day);

        // Newest first, and the clock counts down with the age of the posting.
        Assert.True(board[0].DaysLeft > board[^1].DaysLeft);
        Assert.True(board[^1].LastDay);
        Assert.All(board, card => Assert.False(card.IsRaid));
    }

    /// <summary>
    /// A standing posting reads as one that has lost value: the reduced fee, and the fee it was posted at.
    /// </summary>
    /// <remarks>
    /// The card carries both figures so the screen can show what the waiting cost (docs/GDD.md §10).
    /// A smaller number on its own reads as a cheap job rather than as a rule.
    /// </remarks>
    [Fact]
    public void AStandingPostingCarriesBothFees()
    {
        DojoState dojo = Stocked();
        EncounterOffer posting = dojo.Board[0];

        Assert.False(OfferModel.Describe(dojo, posting).IsStanding);

        dojo.Decline();
        OfferCard standing = OfferModel.Describe(dojo, posting);

        Assert.True(standing.IsStanding);
        Assert.Equal(1, standing.AgeDays);
        Assert.True(standing.PromisedReward < standing.FullReward);

        // Today's own posting is fresh: the two figures agree on it.
        OfferCard fresh = OfferModel.Describe(dojo, dojo.Board[0]);
        Assert.False(fresh.IsStanding);
        Assert.Equal(fresh.FullReward, fresh.PromisedReward);
    }

    /// <summary>The hut reads whichever posting the player is looking at, not only today's.</summary>
    [Fact]
    public void TheHutReadsThePostingItIsGiven()
    {
        DojoState dojo = Stocked(instantBuild: true);
        dojo.BuySchoolNode(SchoolNodeId.DivinerHut);
        dojo.Decline();

        EncounterOffer older = dojo.Board[^1];
        IReadOnlyList<EnemyLine> read = OfferModel.ReadOffer(dojo, older);

        Assert.Equal(older.Enemies.Count, read.Count);
    }

    [Fact]
    public void TheBoardCountsMenAlikeAndKeepsTheirNumbersForTheSheet()
    {
        EnemyLine club = new("Kabukimono", "Tetsubo", "217 health");
        EnemyLine sword = new("Duelist", "Katana", null);

        Assert.Equal(string.Empty, OfferModel.Road([]));
        Assert.Equal("The hut reads the road: Duelist (Katana).", OfferModel.Road([sword]));
        Assert.Equal(
            "The hut reads the road: 2 Kabukimono (Tetsubo) and Duelist (Katana).",
            OfferModel.Road([club, sword, club]));
    }
}
