namespace Domina.Presentation.Text;

/// <summary>
/// What the game says between its screens: the slips laid down in the yard and the hour on the strip. Which of the
/// hour's lines is said is chosen by <see cref="HubLines"/>.
/// </summary>
internal static class HubText
{
    // When a slip was laid down, in its corner.
    public static readonly Phrase Now = Phrase.Todo("now");
    public static readonly Phrase Dusk = Phrase.Todo("dusk");
    public static readonly Phrase OnDay = Phrase.Todo("day {day}");

    // The hour.
    public static readonly Phrase WaitsForVote = Phrase.Todo("the day waits for the vote");
    public static readonly Phrase WaitsForYou = Phrase.Todo("the yard waits for you");
    public static readonly Phrase HourTurns = Phrase.Todo("the hour turns");
    public static readonly Phrase HourTurnsTwice = Phrase.Todo("the hour turns · 2x");
    public static readonly Phrase HourTurnsFourfold = Phrase.Todo("the hour turns · 4x");
    public static readonly Phrase HourHeld = Phrase.Todo("the hour is held");

    // The day.
    public static readonly Phrase DayClosed = Phrase.Todo("The day closed");
    public static readonly Phrase DayBroken =
        Phrase.Todo("The day could not be closed; the clock stopped. It is in the journal.");
    public static readonly Phrase ClockStopped = Phrase.Todo("The clock stopped here.");
    public static readonly Phrase VoteOver = Phrase.Todo("The vote is over");

    // A viewer's name taken off a man. "{name}" is the one he was given for it.
    public static readonly Phrase NameTakenOff = Phrase.Todo("A name was taken off");
    public static readonly Phrase BlockedNameWasOn =
        Phrase.Todo("A viewer's name you block was on {n:man|men}. Nobody goes by it now.");
    public static readonly Phrase ManGoesBy = Phrase.Todo(
        "The man goes by {name} now, and that viewer is not drawn again until the game closes.");
    public static readonly Phrase ManAtTheGateGoesBy = Phrase.Todo(
        "The man at the gate goes by {name} now, and that viewer is not drawn again until the game closes.");

    // The gate.
    public static readonly Phrase GatewayEmpty = Phrase.Todo("The gateway is empty");
    public static readonly Phrase TookHisNameBack =
        Phrase.Todo("The viewer took his name back, and the man went with it.");
    public static readonly Phrase NobodyLetIn = Phrase.Todo("Nobody was let in");
    public static readonly Phrase NoMat =
        Phrase.Todo("There is no mat for him. He goes on standing at the gate.");
    public static readonly Phrase LetIn = Phrase.Todo("Someone was let in");
    public static readonly Phrase SleepsInTheHut =
        Phrase.Todo("{name} sleeps in the hut tonight, and eats from the store tomorrow.");
    public static readonly Phrase SentAway = Phrase.Todo("Someone was sent away");
    public static readonly Phrase WalkedBack = Phrase.Todo("{name} walked back down the road. The store holds.");

    // The slot.
    public static readonly Phrase NotWritten = Phrase.Todo("The term was not written down");
    public static readonly Phrase SlotNotWritten =
        Phrase.Todo("Slot {slot} could not be written. Your last save stands.");
    public static readonly Phrase Written = Phrase.Todo("The term was written down");
    public static readonly Phrase KeptInSlot = Phrase.Todo("It is kept in slot {slot}.");

    // The way home from a fight.
    public static readonly Phrase BackThroughTheGate = Phrase.Todo("Back through the gate");
    public static readonly Phrase BooksBroken =
        Phrase.Todo("The expedition's books could not be closed. It is in the journal.");
    public static readonly Phrase FightLost = Phrase.Todo(
        "A party was out when the game closed, and its fight could not be finished. The men are home.");
}
