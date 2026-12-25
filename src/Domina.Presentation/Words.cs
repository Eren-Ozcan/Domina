using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>
/// A number and the word it counts, said once for every screen.
/// </summary>
/// <remarks>
/// Each screen used to put its own "days" after its own figure, and so the game said "1 days", "2 Senior
/// Student" and "22th grade" on the sheets a player reads most closely.
/// </remarks>
public static class Words
{
    /// <summary>"1 day", "2 days", "0 days".</summary>
    /// <param name="many">How many.</param>
    /// <param name="one">The word for one of them.</param>
    /// <param name="more">The word for any other number, when it is not the first with an "s".</param>
    public static string Count(int many, string one, string? more = null) =>
        $"{many.ToString(CultureInfo.InvariantCulture)} {(many == 1 ? one : more ?? one + "s")}";

    /// <summary>"1 day", "5 days".</summary>
    public static string Days(int many) => Count(many, "day");

    /// <summary>"today", "in 1 day", "in 5 days" — how far off a thing is.</summary>
    public static string When(int daysOff) => daysOff <= 0 ? "today" : $"in {Days(daysOff)}";

    /// <summary>"1 man", "5 men".</summary>
    public static string Men(int many) => Count(many, "man", "men");

    /// <summary>"1st", "2nd", "11th", "22nd".</summary>
    public static string Ordinal(int place)
    {
        int lastTwo = Math.Abs(place % 100);
        string end = lastTwo is >= 11 and <= 13
            ? "th"
            : (lastTwo % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th",
            };

        return place.ToString(CultureInfo.InvariantCulture) + end;
    }

    /// <summary>Kind and count of the men on the other side: "2 Collectors and Duelist". No stats.</summary>
    public static string Sighting(IReadOnlyList<Warrior> enemies)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        return string.Join(
            " and ",
            enemies.GroupBy(e => e.Name).Select(g => g.Count() == 1 ? g.Key : Count(g.Count(), g.Key, Several(g.Key))));
    }

    /// <summary>An offer's own sighting, with each kind said in the number it comes in.</summary>
    /// <remarks>
    /// The core writes the line, and writes it for the journal and the runs as well; what is put right here
    /// is only the word after each figure, so a duel and a raid keep the sentence the core gave them.
    /// </remarks>
    public static string Sighting(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        string line = offer.Sighting;

        foreach (IGrouping<string, Warrior> kind in offer.Enemies.GroupBy(e => e.Name).Where(g => g.Count() > 1))
        {
            string figure = kind.Count().ToString(CultureInfo.InvariantCulture);
            line = line.Replace($"{figure} {kind.Key}", $"{figure} {Several(kind.Key)}", StringComparison.Ordinal);
        }

        return line;
    }

    /// <summary>The ground a job is fought on, as a screen names it; <c>null</c> for the open field, which goes unsaid.</summary>
    public static string? Ground(FieldFeature field) => field switch
    {
        FieldFeature.Fog => "in fog",
        FieldFeature.Mud => "in mud",
        FieldFeature.Bridge => "on a narrow bridge",
        FieldFeature.Night => "at night",
        FieldFeature.Tate => "round a planted shield",
        _ => null,
    };

    /// <summary>What that ground does to a fight, in one clause.</summary>
    public static string? GroundClause(FieldFeature field) => field switch
    {
        FieldFeature.Fog => "throws carry half as far, a hurt man is only seen close by",
        FieldFeature.Mud => "all walk slower and charge less, heavy armour most",
        FieldFeature.Bridge => "nobody gets past another man, so nobody is surrounded",
        FieldFeature.Night => "all aim worse, and the first blow on a man is heavier",
        FieldFeature.Tate => "a man just behind it is safe from throws",
        _ => null,
    };

    /// <summary>The word for more than one of a kind.</summary>
    /// <remarks>"Kabukimono" is a Japanese word and has no other form for a number.</remarks>
    private static string Several(string kind) =>
        kind == Adversaries.Kabukimono.Name ? kind : kind + "s";
}
