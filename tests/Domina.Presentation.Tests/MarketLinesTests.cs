using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class MarketLinesTests
{
    private static MarketRow Candidate(int price, bool bought = false) => new(
        Index: 0, Name: "Ren", Stats: new WarriorStats(), Band: TalentBand.Fair, Price: price, Affordable: true,
        Bought: bought, Score: 0, BetterInRoster: 0);

    [Fact]
    public void TheHeadOfThePageCountsTheBoughtOnlyWhenThereAreSome()
    {
        MarketSummary summary = new(
            Gold: 500, Candidates: 4, Affordable: 2, Bought: 0, DaysToRefresh: 1, BestLivingScore: 0, Roster: 5, Capacity: 6);

        Assert.Equal(
            "4 men on the cart  ·  2 you could buy today  ·  5 of 6 beds taken  ·  the cart changes in 1 day",
            MarketLines.Summary(summary));
        Assert.Equal(
            "1 man on the cart  ·  1 bought today  ·  0 you could buy today  ·  5 of 6 beds taken  ·  the cart changes in 3 days",
            MarketLines.Summary(summary with { Candidates = 1, Affordable = 0, Bought = 1, DaysToRefresh = 3 }));
    }

    [Theory]
    [InlineData(300, false, "300 gold")]
    [InlineData(301, false, "301 gold  ·  more than the purse holds")]
    [InlineData(301, true, "Bought — he is on the roster")]
    public void ACardSaysThePriceAndWhetherThePurseHoldsIt(int price, bool bought, string said) =>
        Assert.Equal(said, MarketLines.Card(Candidate(price, bought), purse: 300));

    [Theory]
    [InlineData(0, null, "The roster is empty. There is nobody to hold him against.")]
    [InlineData(0, "Goro", "Nobody on the roster is better. The best you have is Goro.")]
    [InlineData(1, "Goro", "One man on the roster is better. The best you have is Goro.")]
    [InlineData(3, "Goro", "3 men on the roster are better. The best you have is Goro.")]
    public void HeIsHeldAgainstTheRoster(int better, string? best, string said) =>
        Assert.Equal(said, MarketLines.Standing(better, best));

    [Theory]
    [InlineData(300, false, true, null)]
    [InlineData(420, false, true, "The purse is short: 120 gold missing.")]
    [InlineData(420, false, false, "The quarters are full: there is no mat for him.")]
    [InlineData(420, true, false, "He is already on the roster.")]
    public void WhatKeepsHimOnTheCartIsNamed(int price, bool bought, bool room, string? because) =>
        Assert.Equal(because, MarketLines.Refusal(Candidate(price, bought), room, purse: 300));

    [Fact]
    public void TheButtonNamesThePriceUntilItIsPaid()
    {
        Assert.Equal("Buy (300 gold)", MarketLines.Buy(bought: false, 300));
        Assert.Equal("Bought", MarketLines.Buy(bought: true, 300));
    }
}
