namespace Domina.Presentation.Tests;

/// <summary>Which sheet the keys, the pad and the way back belong to: the one on top, and only that one.</summary>
public class SheetPileTests
{
    [Fact]
    public void TheLastSheetLaidIsOnTopAndTheOneUnderItComesBack()
    {
        SheetPile<string> pile = new();
        pile.Lay("board");
        pile.Lay("terms");
        Assert.Equal("terms", pile.Top);

        Assert.True(pile.Lift("terms"));
        Assert.Equal("board", pile.Top);
    }

    /// <summary>The yard can be built after the strip or the sheet over it; it is still the ground.</summary>
    [Fact]
    public void TheGroundGoesUnderWhateverIsAlreadyOpen()
    {
        SheetPile<string> pile = new();
        pile.Lay("board");
        pile.Lay("yard", ground: true);

        Assert.Equal("board", pile.Top);
        Assert.Equal(["yard", "board"], pile.All);
    }

    [Fact]
    public void SheetLiftedOutOfTheMiddleLeavesTheTopAlone()
    {
        SheetPile<string> pile = new();
        pile.Lay("yard", ground: true);
        pile.Lay("board");
        pile.Lay("terms");
        pile.Lift("board");

        Assert.Equal("terms", pile.Top);
        Assert.False(pile.Lift("board"));
    }

    [Fact]
    public void AnEmptyPileHasNoTop() => Assert.Null(new SheetPile<string>().Top);
}
