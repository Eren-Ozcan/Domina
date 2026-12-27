using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests;

public class TermLinesTests
{
    private static DojoState Opened() => NewGame.Create(7, dojoName: "The Heron dojo");

    [Fact]
    public void ATermIsReadInOneLine()
    {
        DojoState dojo = Opened();

        Assert.Equal(
            $"The Heron dojo · day 1 of 180 · {dojo.Roster.Living.Count()} on the roster · {dojo.Resources.Gold} gold",
            TermLines.Standing(dojo));
    }

    [Theory]
    [InlineData(0, "0 kept · 3 slots")]
    [InlineData(1, "one kept · three slots")]
    [InlineData(2, "2 kept · 3 slots")]
    [InlineData(3, "3 kept · 3 slots")]
    public void TheKeptTermsAreCounted(int kept, string said) => Assert.Equal(said, TermLines.Kept(kept, 3));

    [Fact]
    public void ANewTermSaysWhichSlotItTakes()
    {
        Assert.Equal("a dojo, a name, a seed — it writes itself into slot 2", TermLines.Opens(2));
        Assert.Equal("every slot is kept; one of them has to be written over", TermLines.Opens(null));
    }

    [Fact]
    public void ALostTermIsCountedInDaysAndMen()
    {
        DojoState dojo = Opened();
        int men = dojo.Roster.Living.Count();

        Assert.Equal(
            $"1 day, {men} men and the seed are gone for good. It cannot be got back.", TermLines.WrittenOver(dojo));
        Assert.Equal($"1 day, {men} men and the seed are gone. The slot is freed.", TermLines.GivenUp(dojo));
    }

    [Fact]
    public void ManyDaysAndOneManAgreeWithTheirFigures()
    {
        (string, object?)[] lost = [("days", 41), ("men", 1)];

        Assert.Equal(
            "41 days, 1 man and the seed are gone for good. It cannot be got back.", SavesText.OverCost.With(lost));
        Assert.Equal("41 days, 1 man and the seed are gone. The slot is freed.", PauseText.AbandonCost.With(lost));
    }

    [Fact]
    public void TheHolesOfTheFrontScreensAreFilledAsTheyWere()
    {
        Assert.Equal("3 slots, each written at its own dawn", TitleText.SlotsAtDawn.With(("slots", 3)));
        Assert.Equal("Slot 2", SavesText.Slot.With(("slot", 2)));
        Assert.Equal("Slot 2, empty", SavesText.SlotEmpty.With(("slot", 2)));
        Assert.Equal("Writing over slot 2", SavesText.WritingOver.With(("slot", 2)));
        Assert.Equal("kept by Master Heron", SavesText.KeptBy.With(("instructor", "Master Heron")));
        Assert.Equal("4 on the roster", SavesText.OnTheRoster.With(("living", 4)));
        Assert.Equal("3 of 10 heads", SavesText.Heads.With(("taken", 3), ("gate", 10)));
        Assert.Equal("written at dawn on day 41 · slot 2", SavesText.WrittenAt.With(("day", 41), ("slot", 2)));
        Assert.Equal(
            "slot 2 · it is written at every dawn as well", PauseText.WrittenInSlot.With(("slot", 2)));
        Assert.Equal("Abandoning The Heron dojo", PauseText.Abandoning.With(("school", "The Heron dojo")));
        Assert.Equal(
            "Space, pad Back, or click anywhere in the yard",
            PauseText.RunOnWith.With(("key", "Space"), ("button", "Back")));
    }
}
