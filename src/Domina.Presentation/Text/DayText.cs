namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="DayLog"/> and the day screen say; the screen's sentences that follow a rule are put together by
/// <see cref="DayLines"/>.
/// </summary>
internal static class DayText
{
    public static readonly Phrase Closed = Phrase.Todo("Day {day} closed. {gold} gold paid for supplies.");
    public static readonly Phrase ClosedWithWages = Phrase.Todo("Day {day} closed. {gold} gold paid for supplies, {wages} in wages.");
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

    // The head of the board.
    public static readonly Phrase Title = Phrase.Todo("the board");
    public static readonly Phrase Purpose = Phrase.Todo(
        "Work is posted here each morning. Take what the board offers and choose who walks it. It is what the school lives on.");
    public static readonly Phrase NoWork = Phrase.Todo("No work is posted today.");

    // The day's work, and what a line of its terms is called.
    public static readonly Phrase TheWork = Phrase.Todo("the work on the board");
    public static readonly Phrase ChooseWhoWalks = Phrase.Todo("Choose who walks it");
    public static readonly Phrase EndingTheVote =
        Phrase.Todo("What the chat has said stands. With no voice, the yard decides when the day closes.");
    public static readonly Phrase Threat = Phrase.Todo("threat");
    public static readonly Phrase Reward = Phrase.Todo("reward");
    public static readonly Phrase Ground = Phrase.Todo("ground");
    public static readonly Phrase SettingOut = Phrase.Todo("setting out");
    public static readonly Phrase Party = Phrase.Todo("party");
    public static readonly Phrase Stands = Phrase.Todo("stands");

    // The board's own word for the worst threat; the other three are the terms sheet's.
    public static readonly Phrase Deadly = Phrase.Todo("a high risk of death");
    public static readonly Phrase RewardFallen = Phrase.Todo("{now} gold — {full} on the day it was posted");
    public static readonly Phrase PartyExactly = Phrase.Todo("exactly {n}");
    public static readonly Phrase PartyAtMost = Phrase.Todo("at most {n}");

    // The contract.
    public static readonly Phrase TheContract = Phrase.Todo("the contract");
    public static readonly Phrase GiveThePromise = Phrase.Todo("Give the promise, go later");
    public static readonly Phrase ChooseForTheHead = Phrase.Todo("Choose who goes for the head");
    public static readonly Phrase NoContract = Phrase.Todo("No contract on the board today.");
    public static readonly Phrase Promised = Phrase.Todo("The promise is given: {name}.");
    public static readonly Phrase Wanted = Phrase.Todo("{name} — {patron}");
    public static readonly Phrase IssuedBy = Phrase.Todo("issued by");
    public static readonly Phrase HeadIsWorth = Phrase.Todo("the head is worth");
    public static readonly Phrase HonourToParty = Phrase.Todo("{honour:0} honour to the party that brings it");
    public static readonly Phrase Time = Phrase.Todo("time");
    public static readonly Phrase IfBroken = Phrase.Todo("if the promise breaks");
    public static readonly Phrase RosterLoses = Phrase.Todo("the roster loses {honour:0} honour");
    public static readonly Phrase RosterWouldLose = Phrase.Todo("once given, {honour:0} honour off the roster");
    public static readonly Phrase PromiseNoted = Phrase.Todo("The promise is given: {name}, last day {day}.");
    public static readonly Phrase AlreadyPromised = Phrase.Todo("The promise is already given.");

    // The three houses, and the yard's own standing.
    public static readonly Phrase TheParties = Phrase.Todo("the parties");
    public static readonly Phrase PatronStands = Phrase.Todo("{tier} · {effect}");
    public static readonly Phrase SendAGift = Phrase.Todo("Send a gift ({price})");
    public static readonly Phrase Yard = Phrase.Todo(
        "{living} of {beds} beds taken  ·  spirits {band}  ·  {sake} sake for a feast");
    public static readonly Phrase SendNobody = Phrase.Todo("Send nobody, skip to tomorrow");
    public static readonly Phrase Rested = Phrase.Todo("The day passed in the dojo.\n{news}");

    // What stands beside the act.
    public static readonly Phrase NobodyCanWalk = Phrase.Todo("Nobody in the yard can walk out today.");
    public static readonly Phrase NobodyFit = Phrase.Todo("Nobody is fit for the road.");
    public static readonly Phrase BoardBare = Phrase.Todo("The board is bare until the morning.");
    public static readonly Phrase TermsFirst = Phrase.Todo("Nobody leaves yet: the terms sheet opens first.");
    public static readonly Phrase TermsFirstWithNumbers =
        Phrase.Todo("Nobody leaves yet: the terms sheet opens first, with the numbers.");
}
