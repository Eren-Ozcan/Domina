using Domina.Core.Dojo;

namespace Domina.Presentation.Tests;

/// <summary>
/// The province board's model. The decisions protected: it carries no commands at all — the board is a
/// picture, not a screen the player acts on — it never hands the rival's own counter to the screen,
/// and it names his next target only while a village's word is still good.
/// </summary>
public class ProvinceModelTests
{
    private static DojoState Dojo() => new(events: new EventTuning { ChancePerDay = 0 })
    {
        Purse = new Resources(Gold: 600, Food: 100, Water: 100),
    };

    [Fact]
    public void TheBoardCountsEverySettlementOnce()
    {
        DojoState dojo = Dojo();
        dojo.Province.Place(0, Allegiance.Yours);
        dojo.Province.Place(1, Allegiance.His);

        ProvinceBoard board = ProvinceModel.Describe(dojo);

        Assert.Equal(dojo.Province.Settlements.Count, board.Settlements.Count);
        Assert.Equal(1, board.Yours);
        Assert.Equal(1, board.His);
        Assert.Equal(board.Settlements.Count - 2, board.Free);
    }

    /// <summary>His next move is named only when a village has handed the word across.</summary>
    [Fact]
    public void HisTargetIsNamedOnlyWhileTheWordHolds()
    {
        DojoState dojo = Dojo();

        Assert.DoesNotContain(ProvinceModel.Describe(dojo).Settlements, t => t.Pressed);

        // The word comes with a village that changes hands; the gift is the fourth in the cycle.
        while (dojo.Province.TargetKnownUntil == 0)
        {
            dojo.Province.FileContract(dojo.Province.ContractTarget!.Index, dojo.Day);
        }

        Assert.Contains(ProvinceModel.Describe(dojo).Settlements, t => t.Pressed);
    }

    /// <summary>A village of his under pressure says his grip holds, not a count to fill.</summary>
    [Fact]
    public void AVillageStillInHisGripSaysSo()
    {
        DojoState dojo = Dojo();
        dojo.Province.Place(2, Allegiance.His, warning: 1);

        SettlementTile tile = ProvinceModel.Describe(dojo).Settlements[2];

        Assert.Contains("grip", ProvinceModel.Line(tile), StringComparison.Ordinal);
        Assert.Equal(dojo.Province.Tuning.ContractsForHis, tile.ContractsNeeded);
    }

    /// <summary>The map's card says how far he has pressed a village, and which one his next move takes.</summary>
    [Fact]
    public void ThePressureIsSaidByHowNearTheVillageIsToFalling()
    {
        SettlementTile quiet = new("Ayabe", Allegiance.Yours, 0, 2, 0, 0, Pressed: false);

        Assert.Null(ProvinceModel.Pressure(quiet));
        Assert.Equal("he has pressed it, 1 of 2", ProvinceModel.Pressure(quiet with { Warning = 1 }));
        Assert.Equal("this is the one he moves on next", ProvinceModel.Pressure(quiet with { Warning = 1, Pressed = true }));
        Assert.Equal("his next move takes it", ProvinceModel.Pressure(quiet with { Warning = 2, Pressed = true }));

        // He does not press what already pays him.
        Assert.Null(ProvinceModel.Pressure(quiet with { Held = Allegiance.His, Warning = 1 }));
    }

    /// <summary>The words on the map follow the core: the move after the last warning is the one that takes the village.</summary>
    [Fact]
    public void TheVillageHisNextMoveTakesDoesFallToIt()
    {
        DojoState dojo = Dojo();
        dojo.Province.Place(0, Allegiance.Yours, warning: dojo.Province.Tuning.WarningToFall);
        SettlementTile tile = ProvinceModel.Describe(dojo).Settlements[0] with { Pressed = true };

        Assert.Equal("his next move takes it", ProvinceModel.Pressure(tile));

        dojo.Province.Advance(dojo.Province.NextMoveDay);

        Assert.Equal(Allegiance.His, dojo.Province.Settlements[0].Held);
    }

    /// <summary>A count is printed only where work can move it.</summary>
    [Fact]
    public void TheCardCountsTheWorkOnlyWhereItCanBeDone()
    {
        SettlementTile his = new("Ayabe", Allegiance.His, 0, 2, 1, 3, Pressed: false);

        Assert.Equal("pays him · 1 of 3 contracts", ProvinceModel.Held(his));
        Assert.Equal("pays him · his grip holds", ProvinceModel.Held(his with { Warning = 1 }));
        Assert.Equal("pays nobody · 0 of 2 contracts", ProvinceModel.Held(his with { Held = Allegiance.None, Contracts = 0, ContractsNeeded = 2 }));
        Assert.Equal("speaks for you", ProvinceModel.Held(his with { Held = Allegiance.Yours }));
    }

    /// <summary>The raid is the one thing the board shouts about.</summary>
    [Fact]
    public void TheBoardSaysWhenHeIsAtTheGate()
    {
        DojoState dojo = Dojo();

        Assert.False(ProvinceModel.Describe(dojo).UnderRaid);
    }
}
