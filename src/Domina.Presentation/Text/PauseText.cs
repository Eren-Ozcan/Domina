namespace Domina.Presentation.Text;

/// <summary>What the stack of acts beside the stopped yard says.</summary>
internal static class PauseText
{
    // "{key}" and "{button}" are what is printed on them.
    public static readonly Phrase RunOn = Phrase.Todo("Let the day run on");
    public static readonly Phrase RunOnWith = Phrase.Todo("{key}, pad {button}, or click anywhere in the yard");

    public static readonly Phrase WriteDown = Phrase.Todo("Write the term down");
    public static readonly Phrase WrittenInSlot = Phrase.Todo("slot {slot} · it is written at every dawn as well");
    public static readonly Phrase Leave = Phrase.Todo("Leave for the title");
    public static readonly Phrase WrittenFirst = Phrase.Todo("the term is written down first");
    public static readonly Phrase SettingsHold = Phrase.Todo("the picture, the sound, the hands, the chat, and reading it");

    // Giving the term up, and the question before it. A "{school}" is whatever the player wrote.
    public static readonly Phrase Abandon = Phrase.Todo("Abandon the term");
    public static readonly Phrase Abandoning = Phrase.Todo("Abandoning {school}");
    public static readonly Phrase AbandonCost =
        Phrase.Todo("{days:day|days}, {men:man|men} and the seed are gone. The slot is freed.");
    public static readonly Phrase AbandonIt = Phrase.Todo("Abandon it");
    public static readonly Phrase KeepTheTerm = Phrase.Todo("Keep the term");
}
