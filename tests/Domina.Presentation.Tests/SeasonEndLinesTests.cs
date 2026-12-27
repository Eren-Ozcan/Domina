using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

public class SeasonEndLinesTests
{
    [Theory]
    [InlineData(
        StandingTier.Loyal, "Hatamoto",
        "“The province asked and you answered, and it will say so where it matters. Keep the dojo.”")]
    [InlineData(
        StandingTier.Pleased, "Bushi",
        "“The work was done and the files are in order. The office will remember the school kindly.”")]
    [InlineData(
        StandingTier.Neutral, "A school of the province",
        "“The term is closed. Nothing is owed either way, which is not the same as being thought well of.”")]
    [InlineData(
        StandingTier.Cold, "Barely a school",
        "“Too much was left unanswered. The office has written it down, and it will be read at the next appointment.”")]
    [InlineData(
        StandingTier.Hostile, "Ronin",
        "“The province has no further use for the school, and the appointment will not be renewed.”")]
    public void TheClerksStandingNamesTheSchoolAndWritesTheLetter(StandingTier tier, string called, string letter)
    {
        Assert.Equal(called, SeasonEndLines.Called(tier));
        Assert.Equal(letter, SeasonEndLines.Letter(tier));
    }

    [Fact]
    public void OnlyATermCutShortIsSaidToHaveClosedEarly()
    {
        Assert.Equal("the last day of the term, and the book is closed on it", SeasonEndLines.Ended(ranOut: true));
        Assert.Equal("THE CLERK'S OFFICE, BY LETTER, ON THE LAST DAY", SeasonEndLines.From(ranOut: true));
        Assert.Equal("the book closed early", SeasonEndLines.Ended(ranOut: false));
        Assert.Equal("THE CLERK'S OFFICE, BY LETTER", SeasonEndLines.From(ranOut: false));
    }

    [Fact]
    public void AThingThatHappenedTwiceHasBothItsDays()
    {
        Assert.Equal("day 22", SeasonEndLines.When([22]));
        Assert.Equal("days 14, 21, 105", SeasonEndLines.When([14, 21, 105]));
    }
}
