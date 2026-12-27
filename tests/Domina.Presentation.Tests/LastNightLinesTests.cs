using Domina.Core.Campaign;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class LastNightLinesTests
{
    private static readonly FinalNightCard Second = new(2, 5, "3 Senior Students", MaxPartySize: 4, Last: false);

    private static readonly FinalNightCard Fifth = new(5, 5, "Kurogane", MaxPartySize: 4, Last: true);

    private static NightCandidate Man(bool canStand = true, int woundDays = 0, double share = 1) =>
        new(new WarriorId(1), "Ayame", canStand, woundDays, share, Score: 312);

    [Fact]
    public void ABoutSaysWhoStandsThereAndWhatItAsks()
    {
        Assert.Equal(
            "Bout 2 of 5  ·  3 Senior Students\nNothing heals between the bouts. A party of at most 4; withdrawing loses the night.",
            LastNightLines.Bout(Second));
        Assert.Equal("Ishikawa against 3 Senior Students", LastNightLines.Against("Ishikawa", Second));
        Assert.Equal(
            "The winner's school keeps the province's first seat for the next term.", LastNightLines.Stake(last: false));
    }

    [Fact]
    public void TheLastBoutIsTheManHimself()
    {
        Assert.Equal(
            "Bout 5 of 5  ·  Kurogane\nThe man himself. Nothing is healed, nothing is held back.",
            LastNightLines.Bout(Fifth));
        Assert.Equal("Ishikawa against the man himself", LastNightLines.Against("Ishikawa", Fifth));
        Assert.Equal(
            "The winner's school keeps the province's first seat for the next term. Nothing comes after this fight.",
            LastNightLines.Stake(last: true));
    }

    [Fact]
    public void AMansCardSaysWhetherHeGoesAndWhatIsLeftOfHim()
    {
        Assert.Equal("cannot be carried to the field", LastNightLines.Man(Man(canStand: false, 14, 0.4), going: false, full: true));
        Assert.Equal("going  ·  whole", LastNightLines.Man(Man(), going: true, full: false));
        Assert.Equal("the seats are full  ·  whole", LastNightLines.Man(Man(), going: false, full: true));
        Assert.Equal("can stand  ·  whole", LastNightLines.Man(Man(), going: false, full: false));
        Assert.Equal("can stand  ·  hurt, 65% of him left", LastNightLines.Man(Man(true, 7, 0.65), going: false, full: false));
        Assert.Equal("going  ·  hurt, 95% of him left", LastNightLines.Man(Man(true, 1, 0.95), going: true, full: false));
    }

    [Theory]
    [InlineData(null, "3 men take the field.")]
    [InlineData(FinalRefusal.EmptyParty, "Nobody selected.")]
    [InlineData(FinalRefusal.WrongPartySize, "Too many for one bout.")]
    [InlineData(FinalRefusal.Unfit, "One of those selected cannot answer the bell.")]
    [InlineData(FinalRefusal.NightNotOpen, "The night is not open.")]
    [InlineData(FinalRefusal.NotInRoster, "One of those selected is not on the roster.")]
    public void TheVerdictSaysHowManyGoOrWhyTheyCannot(FinalRefusal? refusal, string said) =>
        Assert.Equal(said, LastNightLines.Verdict(new NightVerdict(refusal, 3)));

    [Fact]
    public void OneManTakesTheFieldAlone() =>
        Assert.Equal("One man takes the field.", LastNightLines.Verdict(new NightVerdict(null, 1)));
}
