using Domina.Chat;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests;

/// <summary>The sentences of the settings sheet that follow a rule.</summary>
public class SettingsLinesTests
{
    [Fact]
    public void ASwitchSaysWhatItIsSetTo()
    {
        Assert.Equal(("on", "off"), Both(SettingsLines.Switch));
        Assert.Equal(("the whole screen", "a window"), Both(SettingsLines.Window));
        Assert.Equal(("in step with the screen", "as fast as they come"), Both(SettingsLines.Frames));
        Assert.Equal(("grained", "flat"), Both(SettingsLines.Paper));
        Assert.Equal(("one step up", "as drawn"), Both(SettingsLines.TextSize));

        static (string On, string Off) Both(Func<bool, string> said) => (said(true), said(false));
    }

    [Fact]
    public void OverTheWholeScreenThereIsNoSizeToChoose()
    {
        Assert.Equal("The whole screen is in use. Change it to a window first.", SettingsLines.SizeClause(borderless: true));
        Assert.Equal(
            "The next size that fits this screen; after the largest it starts again.",
            SettingsLines.SizeClause(borderless: false));
    }

    [Theory]
    [InlineData(0, "off")]
    [InlineData(1, "1 of 10")]
    [InlineData(10, "10 of 10")]
    public void AVolumeIsCountedInSteps(int steps, string said) => Assert.Equal(said, SettingsLines.Volume(steps, 10));

    [Theory]
    [InlineData(0, "Blocked names")]
    [InlineData(1, "Blocked names · 1")]
    [InlineData(12, "Blocked names · 12")]
    public void TheBlockedNamesAreCountedOnTheirButton(int count, string said) =>
        Assert.Equal(said, SettingsLines.Blocked(count));

    [Fact]
    public void AWordThatCanBeKeptIsNotRefused()
    {
        Assert.Null(SettingsLines.Refusal(" Kenji ", ["other"], out string word));
        Assert.Equal("kenji", word);
    }

    [Fact]
    public void AWordIsRefusedWithItsReason()
    {
        string[] full = [.. Enumerable.Range(0, UsernameFilter.MostEntries).Select(at => $"word{at}")];

        Assert.Equal("Write a word first.", SettingsLines.Refusal("  ", [], out _));
        Assert.Equal("It is on the list already.", SettingsLines.Refusal("KENJI", ["kenji"], out _));
        Assert.Equal("The list is full. Take a word off first.", SettingsLines.Refusal("kenji", full, out _));

        // The nearer reason first: taking a word off would not help him here.
        Assert.Equal("It is on the list already.", SettingsLines.Refusal(full[0], full, out _));
        Assert.Equal("Write a word first.", SettingsLines.Refusal(string.Empty, full, out _));
    }

    [Fact]
    public void AKeyAndAPadButtonAreAskedForEachInItsOwnWords()
    {
        Assert.Equal(
            "Press, then press the key that should do this. The one it takes over gets the old one.",
            SettingsLines.KeyClause(button: false));
        Assert.Equal(
            "Press, then press the pad button that should do this. The one it takes over gets the old one.",
            SettingsLines.KeyClause(button: true));
        Assert.Equal("press a key…", SettingsLines.Press(button: false));
        Assert.Equal("press…", SettingsLines.Press(button: true));
        Assert.Equal(
            "Waiting for a key. Esc, pad B or a click leaves it as it is.",
            SettingsLines.Waiting(button: false, "Esc", "B"));
        Assert.Equal(
            "Waiting for a pad button. Esc, pad B or a click leaves it as it is.",
            SettingsLines.Waiting(button: true, "Esc", "B"));
    }

    [Fact]
    public void AKeyThatWasTradedSaysWhoHasTheOldOne()
    {
        KeyBook book = new();
        KeyAnswer free = book.AskButton(HandAct.Take, 3);
        Assert.Equal("Take what you are on: Y.", SettingsLines.Given(HandAct.Take, free.Traded, Name));

        KeyAnswer traded = book.AskButton(HandAct.Take, 1);
        Assert.Equal(
            "Take what you are on: B. Close what is open has the old one: Y.",
            SettingsLines.Given(HandAct.Take, traded.Traded, Name));

        string Name(HandAct act) => KeyBook.ButtonName(book.ButtonOf(act));
    }

    [Fact]
    public void TheLanguagesTakeTurnsUnderTheirOwnNames()
    {
        Assert.Equal("English", SettingsLines.NameOf(Language.English));
        Assert.Equal("Türkçe", SettingsLines.NameOf(Language.Turkish));
        Assert.Equal(Language.Turkish, SettingsLines.After(Language.English));
        Assert.Equal(Language.English, SettingsLines.After(Language.Turkish));
    }
}
