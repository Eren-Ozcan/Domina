namespace Domina.Presentation.Text;

/// <summary>What <see cref="GoalModel"/> says.</summary>
internal static class GoalText
{
    public static readonly Phrase Title = Phrase.Todo("The chat's goal");
    public static readonly Phrase Done = Phrase.Todo("done");
    public static readonly Phrase Count = Phrase.Todo("{have} of {needed} Bits");
    public static readonly Phrase Bits = Phrase.Todo("{n:Bit|Bits}");

    public static readonly Phrase AtTheGate = Phrase.Todo("Its recruit stands at the gate.");
    public static readonly Phrase Over = Phrase.Todo("It has sent every man it may this term.");
    public static readonly Phrase Filling = Phrase.Todo(
        "Full, it sends an ordinary recruit to the gate. {n:more man|more men} this term at most.");
    public static readonly Phrase ComesIn = Phrase.Todo("Full. Its recruit comes in {n:day|days}.");
    public static readonly Phrase WaitsForABed = Phrase.Todo("Full. Its recruit waits for a free bed.");
    public static readonly Phrase OnTheRoad = Phrase.Todo("Full. Its recruit is on the road.");
}
