using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>One day the term turned on, as the closing sheet prints it.</summary>
/// <param name="Number">The day's number, for a sheet that sets several dates side by side.</param>
/// <param name="Line">What happened, and what it cost.</param>
/// <param name="Grave">Whether it is one of the days that cost the term rather than a day that hurt.</param>
public readonly record struct TurningPoint(int Number, string Line, bool Grave)
{
    /// <summary>The day as it is printed alone — <c>"day 22"</c>.</summary>
    public string Day => TurningText.Day.With(("n", Number));
}

/// <summary>
/// Where a term turned: the handful of days a closing sheet can point at.
/// </summary>
/// <remarks>
/// <para>
/// A term lost on day 41 was lost somewhere around day 22, and a closing screen that cannot say where
/// teaches the player nothing about the next one (design canvas → 9a, "where it turned"). The core
/// keeps the days as facts — <see cref="DojoState.Marks"/> — and the wording is here.
/// </para>
/// <para>
/// Only a few are printed. The list is the term's whole misfortune and a player reading twenty lines
/// reads none of them, so the gravest kinds are kept first and the rest fall off the bottom.
/// </para>
/// </remarks>
public static class TurningPoints
{
    /// <summary>How many days the sheet prints.</summary>
    public const int Most = 5;

    /// <summary>Reads the term's marks back as lines, gravest first, earliest first within a kind.</summary>
    public static IReadOnlyList<TurningPoint> Describe(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        return [.. dojo.Marks
            .Select(Tell)
            .Where(point => point is not null)
            .Select(point => point!.Value)
            .OrderByDescending(point => point.Grave)
            .Take(Most)];
    }

    /// <summary>The one line that says what a day cost.</summary>
    private static TurningPoint? Tell(TermMark mark)
    {
        int day = mark.Day;

        return mark.Kind switch
        {
            TermMarkKind.MissedWeek => new TurningPoint(day, TurningText.MissedWeek.ToString(), Grave: false),
            TermMarkKind.WentHungry =>
                new TurningPoint(day, TurningText.WentHungry.With(("n", mark.Count)), Grave: true),
            TermMarkKind.StaffWalked =>
                new TurningPoint(day, TurningText.StaffWalked.With(("n", mark.Count)), Grave: true),
            TermMarkKind.Sacked => new TurningPoint(day, TurningText.Sacked.ToString(), Grave: true),
            TermMarkKind.BountyBroken => new TurningPoint(day, TurningText.BountyBroken.ToString(), Grave: true),
            TermMarkKind.VillageLost =>
                new TurningPoint(day, TurningText.VillageLost.With(("village", mark.Subject)), Grave: false),
            TermMarkKind.ManCondemned =>
                new TurningPoint(day, TurningText.Condemned.With(("name", mark.Subject)), Grave: true),
            TermMarkKind.ManPardoned =>
                new TurningPoint(day, TurningText.Pardoned.With(("name", mark.Subject)), Grave: false),
            _ => null,
        };
    }
}
