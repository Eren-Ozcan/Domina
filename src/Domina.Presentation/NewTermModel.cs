using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>One line of the opening: what the term starts with, and the figure for it.</summary>
/// <param name="Label">What is being counted — "men in the yard", "in the chest".</param>
/// <param name="Reading">The figure and its unit, as it is printed.</param>
public readonly record struct OpeningLine(string Label, string Reading);

/// <summary>A tier of the province, as the sheet offers it.</summary>
/// <param name="Tier">The tier itself.</param>
/// <param name="Name">What it is called on the sheet — never "easy" or "hard".</param>
/// <param name="Cost">What choosing it does, in the terms the term is played in.</param>
public readonly record struct ProvinceChoice(DifficultyTier Tier, string Name, string Cost);

/// <summary>
/// What a seed opens with, read before the term is opened.
/// </summary>
/// <remarks>
/// <para>
/// A seed the player cannot read anything off is a seed he has no reason to draw again, and the
/// opening the design's sheet promises — four men, the chest, the store in days, the first summons —
/// is exactly the set of figures that decide whether a term is worth starting (design canvas → 6b).
/// </para>
/// <para>
/// It is built by opening the term and reading it, not by a second set of rules: a preview that
/// predicts the opening rather than running it is a preview that will one day be wrong, and the run
/// the player then plays is the one the preview lied about.
/// </para>
/// </remarks>
public static class NewTermModel
{
    /// <summary>The three provinces, in the order the sheet prints them.</summary>
    public static IReadOnlyList<ProvinceChoice> Provinces =>
    [
        new(
            DifficultyTier.Apprentice,
            NewTermText.Apprentice.ToString(),
            NewTermText.ApprenticeLine.ToString()),
        new(
            DifficultyTier.Master,
            NewTermText.Master.ToString(),
            NewTermText.MasterLine.ToString()),
        new(
            DifficultyTier.Legend,
            NewTermText.Legend.ToString(),
            NewTermText.LegendLine.ToString()),
    ];

    /// <summary>Opens the term the seed describes and reads what it starts with.</summary>
    public static IReadOnlyList<OpeningLine> Preview(ulong seed, DifficultyTier tier)
    {
        DojoState dojo = NewGame.Create(seed, tier: tier);
        Resources purse = dojo.Resources;
        Resources draw = dojo.DailyDraw();

        return
        [
            new OpeningLine(NewTermText.Men.ToString(), Words.Men(dojo.Roster.Living.Count())),
            new OpeningLine(NewTermText.Chest.ToString(), NewTermText.Gold.With(("gold", purse.Gold))),
            new OpeningLine(NewTermText.StoreLabel.ToString(), Store(purse, draw)),
            new OpeningLine(
                NewTermText.HeadsLabel.ToString(),
                Words.Heads(dojo.Season.Tuning.BountyGate)),
            new OpeningLine(
                NewTermText.TermLabel.ToString(),
                NewTermText.OneSave.With(("n", dojo.Season.Tuning.Days))),
        ];
    }

    /// <summary>How many seeds there are to draw from: as many as <see cref="Spell"/> can tell apart.</summary>
    public const ulong Seeds = 1_000_000_000;

    /// <summary>The seed as the sheet writes it: three groups, so it can be read aloud and typed back.</summary>
    public static string Spell(ulong seed)
    {
        ulong shown = seed % Seeds;

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:000}-{1:000}-{2:000}",
            shown / 1_000_000UL,
            shown / 1_000UL % 1_000UL,
            shown % 1_000UL);
    }

    /// <summary>The store in days rather than in units — a stock says nothing until it is set against the men.</summary>
    private static string Store(Resources purse, Resources draw)
    {
        if (draw.Food <= 0 || draw.Water <= 0)
        {
            return NewTermText.EmptyStore.ToString();
        }

        int rice = purse.Food / draw.Food;
        int water = purse.Water / draw.Water;

        return NewTermText.Store.With(("n", rice), ("water", water));
    }
}
