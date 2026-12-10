using System.Globalization;
using Domina.Core.Dojo;

namespace Domina.Chat.Tests;

public class ViewerGateTests
{
    [Fact]
    public void AViewersManIsTheSameEveryTimeTheGameIsOpened()
    {
        // Written down, not compared with a second draw: a hash seeded per process agrees with itself
        // inside one run and only differs in the next.
        Assert.Equal("78.930 41.542 0.863 133", Describe("Kenji", seed: 7));
    }

    [Fact]
    public void TheCaseOfTheNameDoesNotChangeTheMan() =>
        Assert.Equal(Describe("Kenji", seed: 7), Describe("KENJI", seed: 7));

    [Fact]
    public void TheNameAndTheTermEachChangeTheMan()
    {
        Assert.NotEqual(Describe("Kenji", seed: 7), Describe("Hana", seed: 7));
        Assert.NotEqual(Describe("Kenji", seed: 7), Describe("Kenji", seed: 8));
    }

    private static string Describe(string viewer, ulong seed)
    {
        ViewerGate gate = new();
        Assert.True(gate.Ask(viewer, new DojoState(seed: seed)));
        RecruitOffer man = gate.Take()!.Value.Man;

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{man.Stats.MaxHealth:F3} {man.Stats.Strength:F3} {man.Talent:F3} {man.Price}");
    }
}
