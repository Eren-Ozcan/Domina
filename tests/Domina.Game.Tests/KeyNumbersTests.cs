using Domina.Presentation;
using Godot;

namespace Domina.Game.Tests;

/// <summary>
/// The key book keeps the engine's keys as plain numbers. This is where the two are held to each other.
/// </summary>
public class KeyNumbersTests
{
    [Fact]
    public void TheBuiltSetIsWrittenInTheEnginesNumbers()
    {
        KeyBook book = new();

        Assert.Equal(
            [(long)Key.Enter, (long)Key.Escape, (long)Key.Space, (long)Key.Pageup, (long)Key.Pagedown],
            KeyBook.Acts.Select(book.KeyOf));
        Assert.Equal(
            [(int)JoyButton.A, (int)JoyButton.B, (int)JoyButton.Start, (int)JoyButton.LeftShoulder, (int)JoyButton.RightShoulder],
            KeyBook.Acts.Select(book.ButtonOf));
        Assert.Equal((long)Key.KpEnter, KeyBook.KeypadEnter);
    }

    [Theory]
    [InlineData(Key.Left)]
    [InlineData(Key.Up)]
    [InlineData(Key.Right)]
    [InlineData(Key.Down)]
    [InlineData(Key.Tab)]
    [InlineData(Key.Backtab)]
    [InlineData(Key.Shift)]
    [InlineData(Key.Ctrl)]
    [InlineData(Key.Meta)]
    [InlineData(Key.Alt)]
    [InlineData(Key.Capslock)]
    [InlineData(Key.Numlock)]
    [InlineData(Key.Scrolllock)]
    [InlineData(Key.Unknown)]
    [InlineData(Key.None)]
    public void TheKeysThatCannotBeGivenAreTheseOnes(Key key) =>
        Assert.NotNull(new KeyBook().AskKey(HandAct.Take, (long)key).Refused);

    [Theory]
    [InlineData(Key.A)]
    [InlineData(Key.Key1)]
    [InlineData(Key.F5)]
    [InlineData(Key.Home)]
    [InlineData(Key.Backspace)]
    [InlineData(Key.Kp0)]
    public void OrdinaryKeysAreTaken(Key key) =>
        Assert.Null(new KeyBook().AskKey(HandAct.Take, (long)key).Refused);

    [Theory]
    [InlineData(JoyButton.DpadUp)]
    [InlineData(JoyButton.DpadRight)]
    [InlineData(JoyButton.Guide)]
    public void TheDpadStaysWhereItIs(JoyButton button) =>
        Assert.NotNull(new KeyBook().AskButton(HandAct.Take, (int)button).Refused);
}
