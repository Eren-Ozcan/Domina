using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

public class ProvinceLinesTests
{
    [Theory]
    [InlineData(Patron.Clerk, "what the work pays")]
    [InlineData(Patron.Guild, "what the market asks")]
    [InlineData(Patron.Temple, "what its charms cost")]
    public void APartyIsNamedWithHowItStandsAndWhatItHolds(Patron who, string holds)
    {
        Assert.All(
            Enum.GetValues<StandingTier>(),
            tier => Assert.Equal($"{who} · {tier.ToString().ToLowerInvariant()}", ProvinceLines.Party(who, tier)));
        Assert.Equal(holds, ProvinceLines.Holds(who));
    }

    [Theory]
    [InlineData(2, "The term closes without a last night unless the rest are brought in.")]
    [InlineData(3, "The gate is open; the last night will be called when the term runs out.")]
    [InlineData(4, "The gate is open; the last night will be called when the term runs out.")]
    public void TheHeadsOpenTheGate(int taken, string said) => Assert.Equal(said, ProvinceLines.Gate(taken, wanted: 3));

    [Theory]
    [InlineData(20, 0, "nothing drawn")]
    [InlineData(7, 4, "1 day")]
    [InlineData(20, 4, "5 days")]
    public void AStoreLastsAsLongAsItsDrawLetsIt(int stock, int draw, string said) =>
        Assert.Equal(said, ProvinceLines.Lasts(stock, draw));

    [Theory]
    [InlineData(true, 4, "he is at the gate")]
    [InlineData(false, 4, "in 4 days")]
    [InlineData(false, 0, "today")]
    public void TheRivalIsAwaited(bool raid, int days, string said) =>
        Assert.Equal(said, ProvinceLines.Rival(new ProvinceBoard([], 0, 0, 0, days, raid)));
}
