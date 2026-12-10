using Domina.Chat;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// What the crowd did, in figures. What is protected: the figures are the books' own, a fee is named only where
/// one followed the crowd, and a silent chat leaves no line.
/// </summary>
public class CrowdModelTests
{
    private static LiveHonorResult Said(int bushi, int ronin, double honour, double fee) =>
        new(new CrowdVerdict(bushi, ronin), honour, fee);

    private static HomecomingMan Man(double crowd, bool died = false, bool atEnd = false) =>
        new(new WarriorId(1), "Ayame", died, false, 0, string.Empty) { CrowdHonor = crowd, AtHonorsEnd = atEnd };

    private static Homecoming Home(int fee, params HomecomingMan[] men) => new("Victory", men, []) { Fee = fee };

    [Fact]
    public void TheFieldPrintsBothSidesAndWhatTheyComeTo()
    {
        CrowdReading told = CrowdModel.Live(Said(9, 3, 6, 1.125), paysFee: true);

        Assert.Equal(("9 bushi", "3 ronin", 0.75), (told.Bushi, told.Ronin, told.Share));
        Assert.Equal("honour +6  ·  fee ×1.13", told.Effect);
    }

    [Fact]
    public void ABountyShowsNoFee() =>
        Assert.Equal("honour -12", CrowdModel.Live(Said(0, 3, -12, 0.75), paysFee: false).Effect);

    [Fact]
    public void ASilentChatIsToldHowToSpeak()
    {
        CrowdReading told = CrowdModel.Live(Said(0, 0, 0, 1), paysFee: true);

        Assert.False(told.Spoken);
        Assert.Equal(0.5, told.Share);
        Assert.Equal("type !bushi or !ronin", told.Effect);
        Assert.Equal(told, CrowdModel.Dropped(told));
    }

    [Fact]
    public void AStalledFightTakesTheEffectBack() => Assert.Equal(
        "the fight stalled, it counts for nothing",
        CrowdModel.Dropped(CrowdModel.Live(Said(2, 1, 4, 1.08), paysFee: true)).Effect);

    [Fact]
    public void TheSheetPrintsWhatTheBooksWereWrittenWith() => Assert.Equal(
        [
            "The chat called them bushi, 9 to 3.",
            "Honour +6 for each man who walked back.",
            "The fee was counted ×1.13, and came to 180 gold.",
        ],
        CrowdModel.Aftermath(Said(9, 3, 6, 1.125), Home(180, Man(0, died: true), Man(6))));

    [Fact]
    public void ACrowdAgainstThemIsSaidTheOtherWayRound() => Assert.Equal(
        ["The chat called them ronin, 3 to 0.", "Honour -12 for each man who walked back, down to 0."],
        CrowdModel.Aftermath(Said(0, 3, -12, 0.75), Home(0, Man(-12, atEnd: true))));

    [Fact]
    public void AManAtTheTopIsNotPromisedMore() => Assert.Contains(
        "Honour +12 for each man who walked back, up to 100.",
        CrowdModel.Aftermath(Said(3, 0, 12, 1.25), Home(0, Man(12, atEnd: true))));

    [Fact]
    public void NobodyBackIsNobodysHonour() => Assert.Contains(
        "Nobody walked back to carry the honour of it.",
        CrowdModel.Aftermath(Said(3, 0, 12, 1.25), Home(0, Man(0, died: true))));

    [Fact]
    public void AnEvenCrowdChangedNothing() => Assert.Equal(
        ["The chat was split, 4 to 4. It changed nothing."],
        CrowdModel.Aftermath(Said(4, 4, 0, 1), Home(180, Man(0))));

    [Fact]
    public void ASilentChatLeavesNoLine()
    {
        Assert.Empty(CrowdModel.Aftermath(null, Home(180, Man(0))));
        Assert.Empty(CrowdModel.Aftermath(Said(0, 0, 0, 1), Home(180, Man(0))));
    }

    /// <summary>The fee the day's work paid is one the crowd moved; a bounty's promised sum is not, whatever it paid.</summary>
    [Fact]
    public void OnlyTheDaysOwnWorkHasAFeeTheCrowdCanMove()
    {
        int paidWork = 0;
        int paidBounties = 0;

        for (ulong seed = 1; seed <= 40; seed++)
        {
            DojoState work = NewGame.Create(seed);
            ExpeditionResult home = new Expedition().Send(
                work, work.Offer, [.. work.Roster.FitForCampaign.Take(work.Offer.RequiredPartySize ?? 3)], seed);
            Assert.Equal(home.Reward, Homecoming.Of(work, home).Fee);
            paidWork += home.Reward;

            DojoState promise = NewGame.Create(seed);
            for (int day = 0; day < 20 && promise.Bounty is null; day++)
            {
                promise.Decline();
            }

            if (promise.Bounty is BountyContract contract)
            {
                BountyResult kept = new Expedition().SendToBounty(
                    promise, contract, [.. promise.Roster.FitForCampaign.Take(3)], seed);
                Assert.Equal(0, Homecoming.Of(promise, kept).Fee);
                paidBounties += kept.Reward;
            }
        }

        Assert.True(paidWork > 0 && paidBounties > 0, $"{paidWork} and {paidBounties}");
    }

    /// <summary>The man's share is the books' own figure, and the ceiling is read off the man himself.</summary>
    [Fact]
    public void AManCarriesHisShareOffTheBooks()
    {
        DojoState dojo = new(seed: 12);
        RosterEntry ayame = dojo.Roster.Recruit("Ayame");
        ayame.Warrior.Honor = HonorScale.Max;
        AftermathReport books = new(
            BattleOutcome.PlayerVictory,
            [new WarriorAftermath(ayame.Id, false, [], [], 0, HonorDelta: 9) { CrowdHonor = 4.8 }]);

        HomecomingMan told = Homecoming.MenOf(dojo, books).Single();
        ayame.Warrior.Honor = 60;

        Assert.Equal((4.8, true), (told.CrowdHonor, told.AtHonorsEnd));
        Assert.False(Homecoming.MenOf(dojo, books).Single().AtHonorsEnd);
    }
}
