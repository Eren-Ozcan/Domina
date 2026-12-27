using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

public class SchoolLinesTests
{
    private static SchoolNodeRow Node(SchoolNodeState state, SchoolNodeId? requires = null) => new(
        SchoolNodeId.BoneSetter, SchoolBranch.Infirmary, "Bone setter", 700, 3, state, requires, GoldShort: 80, DaysLeft: 1);

    private static PostRow Smith(bool standing, bool filled, bool master = false) => new(
        StaffRole.Smith, "Smith", "Forge", standing, filled, Wage: 12, Branch: true, HeldByMaster: master);

    [Fact]
    public void APostNamesTheBuildingItWaitsFor() => Assert.All(
        SchoolTree.All.Where(node => node.Role is not null),
        node => Assert.Equal($"waits for the {node.Name.ToLowerInvariant()}", SchoolLines.WaitsFor(node.Role!.Value)));

    [Fact]
    public void APostSaysWhoIsInItAndForWhat()
    {
        Assert.Equal("waits for the forge", SchoolLines.Post(Smith(standing: false, filled: false)));
        Assert.Equal("12 gold/day  ·  empty", SchoolLines.Post(Smith(standing: true, filled: false)));
        Assert.Equal("12 gold/day  ·  in post", SchoolLines.Post(Smith(standing: true, filled: true)));
        Assert.Equal("a master of the house, no wage", SchoolLines.Post(Smith(standing: true, filled: true, master: true)));

        Assert.Equal("Hire (12 a day)", SchoolLines.PostButton(Smith(standing: true, filled: false)));
        Assert.Equal("Let him go", SchoolLines.PostButton(Smith(standing: true, filled: true)));
    }

    [Theory]
    [InlineData(
        SchoolNodeState.Owned, "bought", "This facility is bought; its bonus works every day.", "It is already bought.")]
    [InlineData(
        SchoolNodeState.Affordable, "700 gold",
        "Affordable today. A facility is paid up front and cannot be sold back.", null)]
    [InlineData(
        SchoolNodeState.TooExpensive, "700 gold", "Its turn has come; the purse is short.",
        "The purse is short: 80 gold missing.")]
    [InlineData(
        SchoolNodeState.Locked, "locked", "Herbalist must be bought first.", "Herbalist must be bought first.")]
    public void ABuildingSaysHowItStands(SchoolNodeState state, string tile, string stands, string? because)
    {
        SchoolNodeRow node = Node(state, SchoolNodeId.Herbalist);

        Assert.Equal(tile, SchoolLines.Tile(node));
        Assert.Equal(stands, SchoolLines.State(node));
        Assert.Equal(because, SchoolLines.Refusal(node));
    }

    [Fact]
    public void ABuildingGoingUpCountsItsDays()
    {
        SchoolNodeRow node = Node(SchoolNodeState.Building);

        Assert.Equal("up in 1 day", SchoolLines.Tile(node));
        Assert.Equal("It is going up: 1 more day.", SchoolLines.Refusal(node));
        Assert.Equal("It is going up: 1 more day.", SchoolLines.State(node));
        Assert.Equal("up in 4 days", SchoolLines.Tile(node with { DaysLeft = 4 }));
        Assert.Equal("It is going up: 4 more days.", SchoolLines.Refusal(node with { DaysLeft = 4 }));
    }

    [Fact]
    public void OnlyTheQuartersPromiseMoreBeds() => Assert.Equal(
        [SchoolNodeId.Barracks, SchoolNodeId.LongHouse],
        SchoolTree.All.Select(node => node.Id).Where(id => SchoolLines.Effect(id) == "The dojo can house more men."));

    [Fact]
    public void WithNothingLeftToBuyTheTreeIsComplete()
    {
        Assert.Equal("150 gold", SchoolLines.NextCost(150));
        Assert.Equal("the tree is complete", SchoolLines.NextCost(null));
    }
}
