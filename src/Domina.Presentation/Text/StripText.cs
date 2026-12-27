namespace Domina.Presentation.Text;

/// <summary>What <see cref="StripModel"/> says.</summary>
internal static class StripText
{
    public static readonly Phrase Day = Phrase.Todo("Day {day}");
    public static readonly Phrase OfDays = Phrase.Todo("of {days}");
    public static readonly Phrase Gold = Phrase.Todo("gold");
    public static readonly Phrase Rice = Phrase.Todo("rice");
    public static readonly Phrase Water = Phrase.Todo("water");
    public static readonly Phrase Medicine = Phrase.Todo("medicine");
    public static readonly Phrase Runway = Phrase.Todo("{store} · {n:day|days}");
}
