namespace Domina.Presentation.Text;

/// <summary>What <see cref="LoadLines"/> says.</summary>
/// <remarks>The journal has the same sentences in English, written by the core's <c>LoadWarning</c>.</remarks>
internal static class LoadText
{
    public static readonly Phrase NoSave = Phrase.Todo("No save found.");
    public static readonly Phrase EmptySlot = Phrase.Todo("The slot is empty.");
    public static readonly Phrase EmptySave = Phrase.Todo("The save is empty.");
    public static readonly Phrase EmptyObject = Phrase.Todo("The save resolved to an empty object.");
    public static readonly Phrase OlderLoaded =
        Phrase.Todo("The last save could not be read; the day before it was loaded instead.");

    // "{problem}" is the system's own words, which come in English.
    public static readonly Phrase CannotOpen = Phrase.Todo("The term could not be opened: {problem}");
    public static readonly Phrase Unreadable = Phrase.Todo("The save could not be read: {problem}");
    public static readonly Phrase CannotRestore = Phrase.Todo("The save could not be restored: {problem}");
    public static readonly Phrase ManSkipped = Phrase.Todo("A warrior record was skipped (Id {id}): {problem}");

    public static readonly Phrase NewerVersion = Phrase.Todo(
        "The save is from a newer version ({version} > {known}); unrecognised fields were ignored.");
    public static readonly Phrase InvalidDay =
        Phrase.Todo("The day counter was invalid ({day}); it was pulled back to day 1.");
    public static readonly Phrase UnknownTrial =
        Phrase.Todo("The trial rules '{rules}' are not known to this version; the term loaded with none.");

    // The men.
    public static readonly Phrase EmptyRecord = Phrase.Todo("An empty warrior record was skipped.");
    public static readonly Phrase ArmourMissing =
        Phrase.Todo("A warrior record was skipped (Id {id}): a piece of his armour is missing.");
    public static readonly Phrase IdTaken =
        Phrase.Todo("A warrior record was skipped (Id {id}): W{id} is already on the roster.");
    public static readonly Phrase Unnamed = Phrase.Todo("Id {id} had no name; it was given '{given}'.");
    public static readonly Phrase NameTaken =
        Phrase.Todo("The name '{name}' appeared on two living warriors; the second became '{given}'.");
    public static readonly Phrase SummonsDropped =
        Phrase.Todo("The summons of '{name}' was dropped: he is not on the roster.");
    public static readonly Phrase PostEmptied =
        Phrase.Todo("{name} can hold only one post now; one of his others ({post}) stands empty.");

    // The three posts this line writes otherwise than the school does ("Drill master").
    public static readonly Phrase DrillMaster = Phrase.Todo("DrillMaster");
    public static readonly Phrase KataMaster = Phrase.Todo("KataMaster");
    public static readonly Phrase WeaponMaster = Phrase.Todo("WeaponMaster");
}
