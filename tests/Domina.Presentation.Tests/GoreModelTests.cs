namespace Domina.Presentation.Tests;

/// <summary>What is shown at which gore level, and how a level is kept.</summary>
public class GoreModelTests
{
    /// <summary>The setting nobody has touched is the picture the game is drawn for.</summary>
    [Fact]
    public void AsDrawnHidesNothing()
    {
        Assert.Equal(GoreLevel.AsDrawn, default);
        Assert.True(GoreModel.ShowsBlood(GoreLevel.AsDrawn));
        Assert.True(GoreModel.ShowsOpenWounds(GoreLevel.AsDrawn));
        Assert.True(GoreModel.ShowsSeveredLimbs(GoreLevel.AsDrawn));
        Assert.All(Enum.GetValues<HitMark>(), mark => Assert.Equal(mark, GoreModel.MarkOf(mark, GoreLevel.AsDrawn)));
    }

    [Theory]
    [InlineData(GoreLevel.NoBlood, true)]
    [InlineData(GoreLevel.NoSeveredLimbs, false)]
    public void TheOthersHideTheBloodAndOnlyTheLastTheLimb(GoreLevel level, bool limb)
    {
        Assert.False(GoreModel.ShowsBlood(level));
        Assert.False(GoreModel.ShowsOpenWounds(level));
        Assert.Equal(limb, GoreModel.ShowsSeveredLimbs(level));
    }

    /// <summary>No switch that does nothing: every level draws something the one before it does not, or the other way.</summary>
    [Fact]
    public void EveryLevelIsAnotherPicture()
    {
        static (bool, bool, bool) Picture(GoreLevel level) =>
            (GoreModel.ShowsBlood(level), GoreModel.ShowsOpenWounds(level), GoreModel.ShowsSeveredLimbs(level));

        Assert.Equal(GoreModel.Levels.Count, GoreModel.Levels.Select(Picture).Distinct().Count());
        Assert.Equal(GoreModel.Levels.Count, GoreModel.Levels.Select(GoreModel.NameOf).Distinct().Count());
    }

    /// <summary>A blow that drew blood is still seen to land, and what is no gore stays as it was.</summary>
    [Theory]
    [InlineData(GoreLevel.NoBlood)]
    [InlineData(GoreLevel.NoSeveredLimbs)]
    public void ABlowIsStillSeenWithoutItsBlood(GoreLevel level)
    {
        Assert.Equal(HitMark.Dust, GoreModel.MarkOf(HitMark.Blood, level));
        foreach (HitMark mark in Enum.GetValues<HitMark>().Where(mark => mark != HitMark.Blood))
        {
            Assert.Equal(mark, GoreModel.MarkOf(mark, level));
        }
    }

    [Fact]
    public void TheSwitchGoesThroughAllOfThemAndStartsAgain()
    {
        Assert.Equal(GoreLevel.NoBlood, GoreModel.After(GoreLevel.AsDrawn));
        Assert.Equal(GoreLevel.NoSeveredLimbs, GoreModel.After(GoreLevel.NoBlood));
        Assert.Equal(GoreLevel.AsDrawn, GoreModel.After(GoreLevel.NoSeveredLimbs));
    }

    [Fact]
    public void ALevelComesBackOutOfTheFile() =>
        Assert.All(GoreModel.Levels, level => Assert.Equal(level, GoreModel.Read(GoreModel.Write(level))));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2")]
    [InlineData("NoBlood")]
    [InlineData("buckets")]
    public void AWordThatIsNoLevelIsTheOneTheGameCameWith(string? written) =>
        Assert.Equal(GoreLevel.AsDrawn, GoreModel.Read(written));
}
