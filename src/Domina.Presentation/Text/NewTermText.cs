namespace Domina.Presentation.Text;

/// <summary>What <see cref="NewTermModel"/> and the sheet a term is opened on say.</summary>
internal static class NewTermText
{
    public static readonly Phrase Apprentice = Phrase.Todo("A quiet province");
    public static readonly Phrase ApprenticeLine =
        Phrase.Todo("The enemy comes lighter and the work pays better. The ledger's own figures do not hold here.");
    public static readonly Phrase Master = Phrase.Todo("As it is written");
    public static readonly Phrase MasterLine =
        Phrase.Todo("The term the ledger assumes: every number in the design was measured on this one.");
    public static readonly Phrase Legend = Phrase.Todo("A bad year");
    public static readonly Phrase LegendLine =
        Phrase.Todo("The enemy comes heavier and the same work pays less. Nothing else is taken away.");

    public static readonly Phrase Men = Phrase.Todo("Men in the yard");
    public static readonly Phrase Chest = Phrase.Todo("In the chest");
    public static readonly Phrase Gold = Phrase.Todo("{gold} gold");
    public static readonly Phrase StoreLabel = Phrase.Todo("The store");
    public static readonly Phrase HeadsLabel = Phrase.Todo("Heads to the gate");
    public static readonly Phrase TermLabel = Phrase.Todo("The term");
    public static readonly Phrase OneSave = Phrase.Todo("{n:day|days}, one save");
    public static readonly Phrase EmptyStore = Phrase.Todo("empty, and nothing drawing on it");
    public static readonly Phrase Store = Phrase.Todo("rice {n:day|days} · water {water}");

    // The sheet.
    public static readonly Phrase Title = Phrase.Todo("Open a school");
    public static readonly Phrase Purpose =
        Phrase.Todo("A term runs its whole length and cannot be restarted near the end of it.");
    public static readonly Phrase HowHard = Phrase.Todo("How hard the province is");
    public static readonly Phrase Open = Phrase.Todo("Open the gates on day 1");
    public static readonly Phrase OneTerm = Phrase.Todo("one term, one save, and the ledger starts empty");

    // The names. The four a field opens with, or falls back to when it is left empty, go into the save as if the player
    // had written them, and stay as they were then.
    public static readonly Phrase NamesLabel = Phrase.Todo("Names");
    public static readonly Phrase TheDojo = Phrase.Todo("The dojo");
    public static readonly Phrase DojoNote = Phrase.Todo("the province will call it this in every letter");
    public static readonly Phrase DojoName = Phrase.Todo("The Ashigara dojo");
    public static readonly Phrase NamelessDojo = Phrase.Todo("the dojo");
    public static readonly Phrase TheInstructor = Phrase.Todo("The instructor");
    public static readonly Phrase InstructorNote =
        Phrase.Todo("the province writes to him by name when the term closes");
    public static readonly Phrase InstructorName = Phrase.Todo("Master Ashigara");
    public static readonly Phrase NamelessInstructor = Phrase.Todo("the instructor");
    public static readonly Phrase TheSeed = Phrase.Todo("The seed");
    public static readonly Phrase SeedNote = Phrase.Todo("the same seed gives the same province and the same men");
    public static readonly Phrase DrawAnother = Phrase.Todo("Draw another");
}
