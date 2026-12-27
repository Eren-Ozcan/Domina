namespace Domina.Presentation.Text;

/// <summary>What <see cref="NewTermModel"/> says.</summary>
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
}
