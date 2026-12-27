namespace Domina.Presentation.Text;

/// <summary>What <see cref="DayLog"/> says.</summary>
internal static class DayText
{
    public static readonly Phrase Closed = Phrase.Todo("Day {day} closed. {gold} gold paid for supplies.");
    public static readonly Phrase Setback = Phrase.Todo("Setback: {what}");
    public static readonly Phrase WentHungry = Phrase.Todo("{n:man|men} went hungry — they did not advance that day.");

    // The staff are listed by their roles, with commas between them.
    public static readonly Phrase WalkedOut = Phrase.Todo("The payroll could not be met: {staff} walked out.");
    public static readonly Phrase LeftInfirmary = Phrase.Todo("{n:man|men} left the infirmary.");

    // A list of buildings' names, which can stand without an ending.
    public static readonly Phrase WorkFinished = Phrase.Todo("Work finished: {buildings}.");
    public static readonly Phrase MissedWeek =
        Phrase.Todo("The week passed with no work filed: the roster lost {honor:0} honour.");
    public static readonly Phrase PromiseBroken = Phrase.Todo("The promise was broken: the roster lost honour.");
    public static readonly Phrase Sacked =
        Phrase.Todo("The raid was not answered: {gold} gold and {food} food were taken.");
    public static readonly Phrase Condemned =
        Phrase.Todo("The tribunal found against {name}. He took his own life.");
    public static readonly Phrase Pardoned = Phrase.Todo("The tribunal pardoned {name}.");

    public static readonly Phrase SettlementTaken = Phrase.Todo("Kurogane took a settlement.");
    public static readonly Phrase Raid = Phrase.Todo("Kurogane's men came to the gate.");
    public static readonly Phrase Pressed =
        Phrase.Todo("Kurogane pressed a settlement — its warning stands at {warning}.");
}
