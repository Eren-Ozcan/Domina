namespace Domina.Presentation.Text;

/// <summary>What stands written in the yard.</summary>
/// <remarks>
/// A thing in the yard is called by the title of the sheet it opens, but for the gate, whose sheet is the province.
/// </remarks>
internal static class YardText
{
    public static readonly Phrase Gate = Phrase.Todo("the gate");

    // The one thing each is for, chalked under its name.
    public static readonly Phrase HutClause = Phrase.Todo("the men on the mats, and whoever is called to stand");
    public static readonly Phrase BoardClause = Phrase.Todo("take the day's work, and choose who walks it");
    public static readonly Phrase RackClause = Phrase.Todo("change what a man carries");
    public static readonly Phrase PostClause = Phrase.Todo("give a day to the drill instead of to the road");
    public static readonly Phrase CartClause = Phrase.Todo("buy a man, while the cart is still here");
    public static readonly Phrase MenClause = Phrase.Todo("read one of them, and see what he has become");
    public static readonly Phrase GateClause = Phrase.Todo("walk out, and see how far the province reaches");

    // The guide.
    public static readonly Phrase SkipTheGuide = Phrase.Todo("Skip the guide");
    public static readonly Phrase GuideAt = Phrase.Todo(
        "{at} of {count} — skipped, the names show only when you reach a place. Settings brings them back.");

    // The slip of the open vote. The words viewers type are commands, the same in every language.
    public static readonly Phrase VotingOn = Phrase.Todo("The chat is voting on {name}");
    public static readonly Phrase HowToVote = Phrase.Todo(
        "!bushi lets him live, !ronin gives him the blade, one voice each. There is no time limit: the day waits until you end it.");
    public static readonly Phrase VoteWithoutChat = Phrase.Todo(
        "The connection to the chat is lost. The vote stays open for whoever comes back, and the day waits until you end it.");

    // Where a slip about the chat says when it happened.
    public static readonly Phrase FromTheChat = Phrase.Todo("chat");
}
