using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the closing screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class SeasonEndLines
{
    /// <summary>Whether the term ran out or was cut short, over the headline.</summary>
    /// <param name="ranOut">Did the last day of the term close?</param>
    public static string Ended(bool ranOut) =>
        (ranOut ? SeasonText.EndedOnTheLastDay : SeasonText.EndedEarly).ToString();

    /// <summary>Who the letter is from, and when it came.</summary>
    /// <param name="ranOut">Did the last day of the term close?</param>
    public static string From(bool ranOut) => (ranOut ? SeasonText.LetterFrom : SeasonText.LetterFromEarly).ToString();

    /// <summary>What the province calls the dojo, off the clerk's own standing.</summary>
    public static string Called(StandingTier tier) => (tier switch
    {
        StandingTier.Loyal => SeasonText.Hatamoto,
        StandingTier.Pleased => SeasonText.Bushi,
        StandingTier.Neutral => SeasonText.SchoolOfTheProvince,
        StandingTier.Cold => SeasonText.BarelyASchool,
        _ => SeasonText.Ronin,
    }).ToString();

    /// <summary>The letter itself, in the clerk's own register.</summary>
    public static string Letter(StandingTier tier) => (tier switch
    {
        StandingTier.Loyal => SeasonText.LetterLoyal,
        StandingTier.Pleased => SeasonText.LetterPleased,
        StandingTier.Neutral => SeasonText.LetterNeutral,
        StandingTier.Cold => SeasonText.LetterCold,
        _ => SeasonText.LetterHostile,
    }).ToString();

    /// <summary>The day a thing happened on, or all of them when it happened more than once.</summary>
    public static string When(IReadOnlyList<int> days)
    {
        ArgumentNullException.ThrowIfNull(days);

        return days.Count == 1
            ? TurningText.Day.With(("n", days[0]))
            : SeasonText.OnDays.With(
                ("dates", string.Join(", ", days.Select(day => day.ToString(Speech.Numbers(Speech.Now))))));
    }
}
