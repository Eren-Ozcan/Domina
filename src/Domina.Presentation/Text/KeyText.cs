namespace Domina.Presentation.Text;

/// <summary>What <see cref="KeyBook"/> says. The pad's buttons keep what is printed on the pad.</summary>
internal static class KeyText
{
    public static readonly Phrase Take = Phrase.Todo("Take what you are on");
    public static readonly Phrase Close = Phrase.Todo("Close what is open");
    public static readonly Phrase StopTheWorld = Phrase.Todo("Stop the world");
    public static readonly Phrase PageUp = Phrase.Todo("Turn a page up");
    public static readonly Phrase PageDown = Phrase.Todo("Turn a page down");

    public static readonly Phrase Escape = Phrase.Todo("Esc");
    public static readonly Phrase PageUpKey = Phrase.Todo("Page Up");
    public static readonly Phrase PageDownKey = Phrase.Todo("Page Down");

    public static readonly Phrase DPad = Phrase.Todo("The D-pad goes from thing to thing and cannot be given away.");
    public static readonly Phrase NamelessButton = Phrase.Todo("That button has no name here. Choose another.");
    public static readonly Phrase ArrowsAndTab =
        Phrase.Todo("The arrows and Tab go from thing to thing and cannot be given away.");
    public static readonly Phrase Modifiers =
        Phrase.Todo("Shift, Ctrl, Alt and the lock keys do nothing on their own. Choose another.");
    public static readonly Phrase NamelessKey = Phrase.Todo("That key has no name here. Choose another.");
}
