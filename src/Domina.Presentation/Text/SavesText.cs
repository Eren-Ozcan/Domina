namespace Domina.Presentation.Text;

/// <summary>What the sheet of kept terms and the slots themselves say.</summary>
/// <remarks>A <c>{slot}</c> is the slot's number. An <c>{instructor}</c> is whatever the player wrote.</remarks>
internal static class SavesText
{
    // The head of the sheet; the title's own button for it says the same.
    public static readonly Phrase Title = Phrase.Todo("Terms kept");
    public static readonly Phrase Purpose = Phrase.Todo("A term writes itself into its slot at every dawn.");
    public static readonly Phrase PurposeOfRoom =
        Phrase.Todo("Every slot holds a term. A new one has to be written over one of them.");

    // A kept term.
    public static readonly Phrase KeptBy = Phrase.Todo("kept by {instructor}");
    public static readonly Phrase OnTheRoster = Phrase.Todo("{living} on the roster");
    public static readonly Phrase Heads = Phrase.Todo("{taken} of {gate} heads");
    public static readonly Phrase WrittenAt = Phrase.Todo("written at dawn on day {day} · slot {slot}");
    public static readonly Phrase ContinueThis = Phrase.Todo("Continue this term");

    // A file that cannot be read.
    public static readonly Phrase Slot = Phrase.Todo("Slot {slot}");
    public static readonly Phrase Unreadable = Phrase.Todo(
        "The file is there and cannot be read. Writing a new term over it is the only thing left to do with it.");
    public static readonly Phrase UnreadableCost = Phrase.Todo("the file is unreadable");

    // An empty slot.
    public static readonly Phrase SlotEmpty = Phrase.Todo("Slot {slot}, empty");
    public static readonly Phrase WritesItself = Phrase.Todo("a new term writes itself here without asking");
    public static readonly Phrase OpenHere = Phrase.Todo("Open the term here");

    // Writing over a term, and the question before it.
    public static readonly Phrase WriteOver = Phrase.Todo("Write over it");
    public static readonly Phrase WritingOver = Phrase.Todo("Writing over slot {slot}");
    public static readonly Phrase OverCost =
        Phrase.Todo("{days:day|days}, {men:man|men} and the seed are gone for good. It cannot be got back.");
    public static readonly Phrase KeepIt = Phrase.Todo("Keep it");
}
