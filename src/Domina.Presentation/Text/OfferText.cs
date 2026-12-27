namespace Domina.Presentation.Text;

/// <summary>What <see cref="OfferModel"/> and its cards say.</summary>
internal static class OfferText
{
    public static readonly Phrase Standing = Phrase.Todo("standing");
    public static readonly Phrase StandingForLess = Phrase.Todo("standing, reduced fee");
    public static readonly Phrase LastDay = Phrase.Todo("the last day");
    public static readonly Phrase LastDayToTake = Phrase.Todo("the last day it can be taken");
    public static readonly Phrase TodayAndTomorrow = Phrase.Todo("today and tomorrow");
    public static readonly Phrase DaysCountingToday = Phrase.Todo("{n:day|days}, counting today");
    public static readonly Phrase PostedToday = Phrase.Todo("posted today");
    public static readonly Phrase Gold = Phrase.Todo("{n} gold");

    public static readonly Phrase OldFee =
        Phrase.Todo("Posted on day {day} at {gold} gold. A job pays less for every day it stands.");

    public static readonly Phrase FullFee =
        Phrase.Todo("Posted today, at its full fee. It pays less for every day it stands.");

    public static readonly Phrase TakesExactly = Phrase.Todo("This job takes exactly {n}.");
    public static readonly Phrase TakesAtMost = Phrase.Todo("At most {n} may walk this road.");
    public static readonly Phrase SeatsFull = Phrase.Todo("The seats are full.");
    public static readonly Phrase SeatsTaken = Phrase.Todo("{taken} of {most} seats taken.");

    public static readonly Phrase Armed = Phrase.Todo("{man} ({weapon})");
    public static readonly Phrase ArmedAlike = Phrase.Todo("{n} {man} ({weapon})");
    public static readonly Phrase Next = Phrase.Todo("{first}, {next}");
    public static readonly Phrase Last = Phrase.Todo("{first} and {last}");
    public static readonly Phrase HutReads = Phrase.Todo("The hut reads the road: {men}.");

    public static readonly Phrase Stats = Phrase.Todo(
        "{health:F0} health · {strength:F0} strength · {accuracy:F0} accuracy · {defence:F0} defence · {evasion:F0} evasion");

    public static readonly Phrase Clerk = Phrase.Todo("The clerk's office");
    public static readonly Phrase Guild = Phrase.Todo("The merchant guild");
    public static readonly Phrase Temple = Phrase.Todo("The temple");
    public static readonly Phrase ClerkPays = Phrase.Todo("work pays ×{by:0.00}");
    public static readonly Phrase GuildAsks = Phrase.Todo("prices ×{by:0.00}");
    public static readonly Phrase TempleAsks = Phrase.Todo("charms ×{by:0.00}");

    public static readonly Phrase Hostile = Phrase.Todo("hostile");
    public static readonly Phrase Cold = Phrase.Todo("cold");
    public static readonly Phrase Neutral = Phrase.Todo("neutral");
    public static readonly Phrase Pleased = Phrase.Todo("pleased");
    public static readonly Phrase Loyal = Phrase.Todo("loyal");
}
