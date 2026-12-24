using Domina.Presentation;
using Xunit;

namespace Domina.Presentation.Tests;

/// <summary>The scenery is carved by a fixed sequence, and its line never vanishes nor floods.</summary>
public class SceneryCarvingTests
{
    [Fact]
    public void TheSameMarkAlwaysFallsInTheSamePlace()
    {
        for (int at = 0; at < 200; at++)
        {
            Assert.Equal(SceneryCarving.Roll(11, at), SceneryCarving.Roll(11, at));
            Assert.InRange(SceneryCarving.Roll(11, at), 0f, 0.99999999f);
        }
    }

    [Fact]
    public void TwoSeedsCarveTwoDifferentLines() =>
        Assert.NotEqual(
            Enumerable.Range(0, 20).Select(at => SceneryCarving.Roll(1, at)),
            Enumerable.Range(0, 20).Select(at => SceneryCarving.Roll(2, at)));

    [Fact]
    public void ALineIsUnevenAndStaysWithinItsBounds()
    {
        float[] widths = [.. Enumerable.Range(0, 600).Select(at => SceneryCarving.Width(5, at * 3f))];

        Assert.All(widths, width => Assert.InRange(width, SceneryCarving.Thinnest, SceneryCarving.Widest));
        Assert.True(widths.Max() - widths.Min() > 0.4f);
    }

    [Fact]
    public void ALineNeverJumpsInWidth()
    {
        for (float along = -200; along < 600; along += 1f)
        {
            Assert.True(Math.Abs(SceneryCarving.Width(5, along + 1f) - SceneryCarving.Width(5, along)) < 0.05f);
        }
    }

    [Fact]
    public void AGradationBeginsOnOneColourAndEndsOnTheOther()
    {
        Assert.Equal(0f, SceneryCarving.Step(0, 6));
        Assert.Equal(1f, SceneryCarving.Step(5, 6));
        Assert.Equal(0f, SceneryCarving.Step(0, 1));
    }
}
