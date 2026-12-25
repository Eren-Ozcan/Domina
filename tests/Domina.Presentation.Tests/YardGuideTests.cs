using Domina.Presentation;

namespace Domina.Presentation.Tests;

/// <summary>The yard's guide: on for the first term, skipped or over after it, and the player's to turn back on.</summary>
public class YardGuideTests
{
    [Fact]
    public void ANewPlayerHasItAndCanSkipIt()
    {
        YardGuide guide = new();
        Assert.True(guide.On);
        Assert.True(guide.OffersToSkip);

        guide.Skip();
        Assert.False(guide.On);
        Assert.False(guide.OffersToSkip);
    }

    [Fact]
    public void TheFirstTermTakesItAwayOnce()
    {
        YardGuide guide = new();
        Assert.True(guide.TermEnded());
        Assert.False(guide.On);

        guide.Toggle();
        Assert.True(guide.On);
        Assert.False(guide.OffersToSkip);

        Assert.False(guide.TermEnded());
        Assert.True(guide.On);
    }

    [Fact]
    public void SkippedByMistakeItComesBackForTheRestOfTheFirstTerm()
    {
        YardGuide guide = new();
        guide.Skip();
        guide.Toggle();
        Assert.True(guide.OffersToSkip);

        guide.TermEnded();
        Assert.False(guide.On);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void WhatWasWrittenDownComesBack(bool on, bool over)
    {
        YardGuide guide = new();
        guide.Restore(on, over);
        Assert.Equal((on, over), (guide.On, guide.FirstTermOver));
    }

    [Fact]
    public void WhatWasToldComesBackAndAStrangeNameIsPassedOver()
    {
        YardGuide guide = new();
        guide.Restore(true, false, ["Fight", "Term", "Dragon", "3", ""]);
        Assert.Equal([GuideMoment.Term, GuideMoment.Fight], guide.Told);

        guide.Restore(true, false);
        Assert.Empty(guide.Told);
    }
}
