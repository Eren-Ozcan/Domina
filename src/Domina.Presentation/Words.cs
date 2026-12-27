using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Presentation.Text;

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
    /// <summary>A figure and an English word for what it counts.</summary>
    /// <remarks>
    /// English only: another language does not make its plural with an "s". It is here for the screens that
    /// have not been put into phrases yet, and nothing new may call it.
    /// </remarks>
    /// <param name="many">How many.</param>
    /// <param name="one">The word for one of them.</param>
    /// <param name="more">The word for any other number, when it is not the first with an "s".</param>
    public static string Count(int many, string one, string? more = null) =>
        $"{many.ToString(CultureInfo.InvariantCulture)} {(many == 1 ? one : more ?? one + "s")}";

    /// <summary>"1 day", "5 days".</summary>
    public static string Days(int many) => WordsText.Days.With(("n", many));

    /// <summary>"1 more day", "5 more days".</summary>
    public static string MoreDays(int many) => WordsText.MoreDays.With(("n", many));

    /// <summary>"today", "in 1 day", "in 5 days" — how far off a thing is.</summary>
    public static string When(int daysOff) =>
        daysOff <= 0 ? WordsText.Today.ToString() : WordsText.InDays.With(("n", daysOff));

    /// <summary>"1 man", "5 men".</summary>
    public static string Men(int many) => WordsText.Men.With(("n", many));

    /// <summary>"1 more man", "5 more men".</summary>
    public static string MoreMen(int many) => WordsText.MoreMen.With(("n", many));

    /// <summary>"1 head", "3 heads" — what the gate to the last night is counted in.</summary>
    public static string Heads(int many) => WordsText.Heads.With(("n", many));

    /// <summary>"1 bout", "3 bouts".</summary>
    public static string Bouts(int many) => WordsText.Bouts.With(("n", many));

    /// <summary>"1 contract", "3 contracts".</summary>
    public static string Contracts(int many) => WordsText.Contracts.With(("n", many));

    /// <summary>"1 gift", "3 gifts" — from the chat.</summary>
    public static string Gifts(int many) => WordsText.Gifts.With(("n", many));

    /// <summary>"1 voice", "3 voices" — in the chat.</summary>
    public static string Voices(int many) => WordsText.Voices.With(("n", many));

    /// <summary>"1 other", "3 others" — the men a line has no room to name.</summary>
    public static string Others(int many) => WordsText.Others.With(("n", many));

    /// <summary>"1st", "2nd", "11th", "22nd".</summary>
    public static string Ordinal(int place)
    {
        int lastTwo = Math.Abs(place % 100);
        Phrase said = lastTwo is >= 11 and <= 13
            ? WordsText.Nth
            : (lastTwo % 10) switch
            {
                1 => WordsText.First,
                2 => WordsText.Second,
                3 => WordsText.Third,
                _ => WordsText.Nth,
            };

        return said.With(("n", place));
    }

    /// <summary>Kind and count of the men on the other side: "2 Collectors and Duelist". No stats.</summary>
    public static string Sighting(IReadOnlyList<Warrior> enemies)
    {
        ArgumentNullException.ThrowIfNull(enemies);

        return enemies.GroupBy(e => e.Name)
            .Select(kind => Names.Enemies(kind.Key, kind.Count()))
            .DefaultIfEmpty(string.Empty)
            .Aggregate((first, last) => WordsText.And.With(("first", first), ("last", last)));
    }

    /// <summary>An offer's sighting, told from who is in it: a job on the road, a duel, or a raid.</summary>
    /// <remarks>
    /// An offer does not say which of the three it is, and the core has already written its own line, for the
    /// journal and the runs as well. So the line is not taken apart but written again the way the core writes each
    /// of them: the one that comes out the same is the one this is. A line that is none of them is printed as it
    /// stands, which is English but never wrong.
    /// </remarks>
    public static string Sighting(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        int count = offer.Enemies.Count;
        string kinds = string.Join(
            " and ",
            offer.Enemies.GroupBy(e => e.Name).Select(kind =>
                kind.Count() == 1 ? kind.Key : string.Create(CultureInfo.InvariantCulture, $"{kind.Count()} {kind.Key}")));

        return offer.Sighting switch
        {
            string road when road == kinds => Sighting(offer.Enemies),
            string duel when duel == $"{kinds} calls you to a duel" =>
                WordsText.Duel.With(("man", Sighting(offer.Enemies))),
            string raid when raid == string.Create(CultureInfo.InvariantCulture, $"{count} of Kurogane's men are at the gate") =>
                WordsText.Raid.With(("n", count)),
            string other => other,
        };
    }

    /// <summary>The ground a job is fought on, as a screen names it; <c>null</c> for the open field, which goes unsaid.</summary>
    public static string? Ground(FieldFeature field) => field switch
    {
        FieldFeature.Fog => WordsText.InFog.ToString(),
        FieldFeature.Mud => WordsText.InMud.ToString(),
        FieldFeature.Bridge => WordsText.OnABridge.ToString(),
        FieldFeature.Night => WordsText.AtNight.ToString(),
        FieldFeature.Tate => WordsText.RoundAShield.ToString(),
        _ => null,
    };

    /// <summary>What that ground does to a fight, in one clause.</summary>
    public static string? GroundClause(FieldFeature field) => field switch
    {
        FieldFeature.Fog => WordsText.FogDoes.ToString(),
        FieldFeature.Mud => WordsText.MudDoes.ToString(),
        FieldFeature.Bridge => WordsText.BridgeDoes.ToString(),
        FieldFeature.Night => WordsText.NightDoes.ToString(),
        FieldFeature.Tate => WordsText.ShieldDoes.ToString(),
        _ => null,
    };
}
