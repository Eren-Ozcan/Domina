namespace Domina.Chat.Tests;

/// <summary>The username filter (GDD §8). The mechanism is tested on its own harmless list.</summary>
public class UsernameFilterTests
{
    private static readonly UsernameFilter _filter = new(["*badword*", "rude"]);

    [Theory]
    [InlineData("badword")]
    [InlineData("xXBadWordXx")]
    [InlineData("b_a_d_w_o_r_d")]
    [InlineData("b4dw0rd")]
    [InlineData("rude")]
    [InlineData("Rude99")]
    [InlineData("so_rude_1")]
    [InlineData("rud3")]
    [InlineData("")]
    [InlineData(null)]
    public void ABlockedNameIsRefused(string? name) => Assert.False(_filter.Allows(name));

    [Theory]
    [InlineData("aoi")]
    [InlineData("Gertrude")]
    [InlineData("rudeness")]
    [InlineData("12345")]
    [InlineData("\u8475")]
    public void AnInnocentNamePasses(string name) => Assert.True(_filter.Allows(name));

    /// <summary>The seed list must not swallow the names this game is about.</summary>
    [Theory]
    [InlineData("Yoshitsune")]
    [InlineData("Scunthorpe")]
    [InlineData("Kenji")]
    public void TheSeedListLeavesInnocentNamesAlone(string name) =>
        Assert.True(UsernameFilter.Default.Allows(name));

    [Fact]
    public void AnEntryWithNoLettersIsRefused() =>
        Assert.Throws<ArgumentException>(() => new UsernameFilter(["**"]));
}
