namespace Domina.Presentation.Text;

/// <summary>
/// What the title screen says; the sentences that follow a rule are chosen by <see cref="TermLines"/>.
/// </summary>
/// <remarks>The game's own name is not here: it is the same in every language.</remarks>
internal static class TitleText
{
    // Under the name.
    public static readonly Phrase Subtitle = Phrase.Todo("One term of a fighting school");

    // The acts, each with the clause under it.
    public static readonly Phrase Continue = Phrase.Todo("Continue");
    public static readonly Phrase Standing =
        Phrase.Todo("{school} · day {day} of {days} · {living} on the roster · {gold} gold");
    public static readonly Phrase OneKept = Phrase.Todo("one kept · {slots} slots");
    public static readonly Phrase ManyKept = Phrase.Todo("{kept} kept · {slots} slots");
    public static readonly Phrase NewTerm = Phrase.Todo("A new term");
    public static readonly Phrase OpensInSlot =
        Phrase.Todo("a dojo, a name, a seed — it writes itself into slot {slot}");
    public static readonly Phrase EverySlotKept =
        Phrase.Todo("every slot is kept; one of them has to be written over");
    public static readonly Phrase Settings = Phrase.Todo("Settings");
    public static readonly Phrase SettingsHold = Phrase.Todo("the picture, the sound, the hands, the chat, and reading it");
    public static readonly Phrase Leave = Phrase.Todo("Leave");
    public static readonly Phrase SavedAtDawn = Phrase.Todo("the term is saved at each dawn");

    // The foot.
    public static readonly Phrase Build = Phrase.Todo("a sample build");
    public static readonly Phrase SlotsAtDawn = Phrase.Todo("{slots} slots, each written at its own dawn");

    // The way back to it, in the corner of the sheets that open from it.
    public static readonly Phrase BackCorner = Phrase.Todo("back to the title ×");
}
