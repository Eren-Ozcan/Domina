namespace Domina.Presentation.Text;

/// <summary>What <see cref="SeasonModel"/> says.</summary>
/// <remarks>A <c>{village}</c> is a proper name.</remarks>
internal static class SeasonText
{
    public static readonly Phrase Date = Phrase.Todo("Day {day} of {days}");
    public static readonly Phrase WeekClosesToday = Phrase.Todo("Week closes today");
    public static readonly Phrase WeekCloses = Phrase.Todo("Week closes in {n:day|days}");

    public static readonly Phrase Filed = Phrase.Todo("this week's fight is filed");
    public static readonly Phrase UnfiledToday = Phrase.Todo("no fight filed — today is the last day");
    public static readonly Phrase Unfiled = Phrase.Todo("no fight filed — {n:day|days}");
    public static readonly Phrase NobodyFitToday = Phrase.Todo("nobody fit to send — today is the last day");
    public static readonly Phrase NobodyFit = Phrase.Todo("nobody fit to send — {n:day|days}");

    public static readonly Phrase AtTheGate = Phrase.Todo("Kurogane is at the gate");
    public static readonly Phrase MovesOnToday =
        Phrase.Todo("Province {yours}/{all} · he moves on {village} today");
    public static readonly Phrase MovesOn =
        Phrase.Todo("Province {yours}/{all} · he moves on {village} in {n:day|days}");
    public static readonly Phrase MovesToday = Phrase.Todo("Province {yours}/{all} · he moves today");
    public static readonly Phrase Moves = Phrase.Todo("Province {yours}/{all} · he moves in {n:day|days}");

    public static readonly Phrase NightOpen = Phrase.Todo("The last night is open — day {day}, {n:day|days} off");
    public static readonly Phrase Heads = Phrase.Todo("Heads {heads}/{gate} — {gate} open the last night");

    public static readonly Phrase Triumph =
        Phrase.Todo("Five bouts, one night, and the licensing of the province is yours.");
    public static readonly Phrase Fallen =
        Phrase.Todo("The night ended before the fifth bout. The post goes to Kurogane.");
    public static readonly Phrase NightWaiting = Phrase.Todo("The season is over and the last night is waiting.");
    public static readonly Phrase NobodyLeft =
        Phrase.Todo("There is nobody left to open the gate. The school closes.");
    public static readonly Phrase Stranded = Phrase.Todo(
        "Nobody can take the road, the store is empty and there is nothing left to sell. The school closes.");
    public static readonly Phrase RanOut = Phrase.Todo(
        "The season ran out with {taken} of {gate:head|heads}. The contest is held without you.");
    public static readonly Phrase Over = Phrase.Todo("The season is over.");
}
