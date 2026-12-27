using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class RosterLinesTests
{
    [Fact]
    public void TheHeadOfThePageNamesTheWalkedOutOnlyWhenThereAreSome()
    {
        RosterSummary summary = new(Living: 6, Fit: 4, Recovering: 2, Fallen: 1, PartyCapacity: 4, Beds: 8, Morale: 50);

        Assert.Equal(
            "Day 3  ·  Roster 6/8  ·  Ready 4  ·  Infirmary 2  ·  Dead 1  ·  Party of at most 4  ·  Spirits steady (50)",
            RosterLines.Summary(3, summary));
        Assert.Contains("  ·  Dead 1  ·  Walked out 2  ·  Party", RosterLines.Summary(3, summary with { Freed = 2 }));
    }

    [Fact]
    public void TheLimbsAreListed()
    {
        Assert.Equal("none lost", RosterLines.Lost(BodyPartSet.None));
        Assert.Equal("sword arm, left leg, eye", RosterLines.Lost(BodyPartSet.Eye | BodyPartSet.LeftLeg | BodyPartSet.SwordArm));
    }

    [Fact]
    public void WithoutAShrineTheSheetSaysWhereItComesFrom()
    {
        DojoState dojo = new() { Purse = new Resources(Gold: 1000) };

        Assert.Equal(
            "The shrine is not standing.\nIt is bought at the post. Once it stands, charms can be bought and worn here.",
            RosterLines.NoCharms(dojo.School));

        Assert.True(dojo.BuySchoolNode(SchoolNodeId.Shrine));
        Assert.Equal(
            "The shrine is going up, 5 days to go.\nOnce it stands, charms can be bought and worn here.",
            RosterLines.NoCharms(dojo.School));
    }

    [Fact]
    public void TheButtonThatLeavesAPostNamesItsBuilding() => Assert.All(
        SchoolTree.All.Where(node => node.Role is not null),
        node => Assert.Equal($"Leave the {node.Name.ToLowerInvariant()}", RosterLines.LeavePost(node.Role!.Value)));

    [Fact]
    public void AForgedWeaponIsStillCalledByItsName() => Assert.Equal(
        "He carries Forged katana, 40% mastered. Changing weapon leaves that behind.",
        RosterLines.Carrying("Forged katana", 0.4));
}
