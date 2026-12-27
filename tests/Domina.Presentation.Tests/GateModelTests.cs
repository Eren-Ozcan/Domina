using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>The gateway: how often somebody comes, and why he cannot be let in.</summary>
public class GateModelTests
{
    private static DojoState Dojo(int men, int food = 200, int gold = 800)
    {
        DojoState dojo = new(seed: 12);
        dojo.SetPurse(new Resources(Gold: gold, Food: food, Water: 200));
        for (int i = 0; i < men; i++)
        {
            dojo.Roster.Recruit($"Man {i}");
        }

        return dojo;
    }

    private static RecruitOffer Aoi(double health = 100, double talent = 1.0) =>
        new("Aoi", new WarriorStats { MaxHealth = health }, talent, Price: 0);

    /// <summary>
    /// He is weighed by what he can do. The sheet used to read his talent as his strength, and called every
    /// man who came a blade the province has heard of.
    /// </summary>
    [Fact]
    public void HeIsWeighedAgainstTheMenOfTheYardAndNotByHisTalent()
    {
        DojoState dojo = Dojo(1);
        dojo.Roster.Recruit("Weak", new WarriorStats { MaxHealth = 50 });

        Assert.Equal("less than any man you have", Worth(Aoi(health: 1, talent: 1.4)));
        Assert.Equal("1 of your 2 are better", Worth(Aoi(health: 60, talent: 1.4)));
        Assert.Equal("as good as your best", Worth(Aoi(health: 900, talent: 0.6)));
        Assert.StartsWith("dull talent", GateModel.Describe(dojo, Aoi(talent: 0.6)).Line, StringComparison.Ordinal);

        string Worth(RecruitOffer man) =>
            GateModel.Describe(dojo, man).Cards.Single(card => card.Label == "he is worth, today").Figure;
    }

    [Fact]
    public void ACardIsHeadedByItsLabelInCapitals() => Assert.All(
        GateModel.Describe(Dojo(1), Aoi()).Cards,
        card => Assert.Equal(card.Label.ToUpperInvariant(), card.Heading));

    [Fact]
    public void AFullYardSaysItHasNoMat()
    {
        DojoState room = Dojo(1);
        DojoState full = Dojo(room.Capacity);

        Assert.Null(GateModel.Describe(room, Aoi()).Refusal);
        Assert.Equal(
            "The quarters are full: there is no mat for him.",
            GateModel.Describe(full, Aoi()).Refusal);
    }

    /// <summary>
    /// The day buys the rice it is short of, so gold counts as rice as far as it goes. Three men and one more
    /// eat four; the price is two gold.
    /// </summary>
    [Theory]
    [InlineData(4, 0, null)]
    [InlineData(3, 2, null)]
    [InlineData(0, 8, null)]
    [InlineData(0, 800, null)]
    [InlineData(3, 1, "With him the yard eats 4 rice today. The store holds 3 and the purse can buy none.")]
    [InlineData(0, 7, "With him the yard eats 4 rice today. The store holds 0 and the purse can buy only 3 more.")]
    public void WhatThePurseWouldBuyFeedsHimToo(int food, int gold, string? refusal) =>
        Assert.Equal(refusal, GateModel.Describe(Dojo(3, food, gold), Aoi()).Refusal);

    [Fact]
    public void TheSheetSaysWhenHeWillBeFedOutOfThePurse()
    {
        Assert.Contains(
            "Today the store is 3 rice short, and the purse buys it.",
            GateModel.Describe(Dojo(3, food: 1), Aoi()).Cards[0].Line,
            StringComparison.Ordinal);
        Assert.DoesNotContain("short", GateModel.Describe(Dojo(3), Aoi()).Cards[0].Line, StringComparison.Ordinal);
    }

    /// <summary>A yard with no mat says so, and says nothing about its rice.</summary>
    [Fact]
    public void AFullYardIsRefusedForTheMatFirst() => Assert.Contains(
        "no mat",
        GateModel.Describe(Dojo(Dojo(1).Capacity, food: 0, gold: 0), Aoi()).Refusal,
        StringComparison.Ordinal);

    /// <summary>A term walked through a day at a time, with somebody always there to come.</summary>
    [Fact]
    public void SomebodyComesOnceAWeekAtMost()
    {
        GateCalendar calendar = new();
        calendar.Open(1);
        List<int> came = [];

        for (int day = 1; day <= 30; day++)
        {
            if (calendar.Asks(day, freeBed: true, standing: false))
            {
                calendar.Came(day);
                came.Add(day);
            }
        }

        Assert.Equal([8, 15, 22, 29], came);
    }

    /// <summary>The save does not keep the count, so loading may delay a viewer and must never bring one early.</summary>
    [Fact]
    public void LoadingTheTermBringsNobodyEarly()
    {
        GateCalendar calendar = new();
        calendar.Open(20);

        Assert.False(calendar.Asks(26, freeBed: true, standing: false));
        Assert.True(calendar.Asks(27, freeBed: true, standing: false));
    }

    [Fact]
    public void NobodyIsCalledToAFullYardOrAnOccupiedGate()
    {
        GateCalendar calendar = new();
        calendar.Open(1);

        Assert.False(calendar.Asks(9, freeBed: false, standing: false));
        Assert.False(calendar.Asks(9, freeBed: true, standing: true));
        Assert.True(calendar.Asks(9, freeBed: true, standing: false));
    }

    [Fact]
    public void ADayWithNobodyToComeIsAskedOnceAndDoesNotSpendTheWeek()
    {
        GateCalendar calendar = new();
        calendar.Open(1);

        Assert.True(calendar.Asks(8, freeBed: true, standing: false));
        Assert.False(calendar.Asks(8, freeBed: true, standing: false));
        Assert.True(calendar.Asks(9, freeBed: true, standing: false));
    }
}
