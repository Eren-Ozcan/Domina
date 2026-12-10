namespace Domina.Core.Honor;

/// <summary>The artificial crowd's numbers (docs/GDD.md §9). All of them are candidates.</summary>
/// <remarks>
/// Each signal runs from 0 to 1. Its centre is where the crowd shrugs, and a reach to either side of it is as
/// far as that signal can carry the crowd. The centres sit at the season's averages, or a little under them, so
/// that an ordinary fight pays an ordinary fee; the reaches are wide because a harsher crowd wears honour down
/// and brings more men before the tribunal. docs/engine-bed/2026-12-ai-crowd/ has the figures.
/// </remarks>
public sealed record AudienceTuning
{
    /// <summary>The share of our blows that landed, where the crowd shrugs.</summary>
    public double AccuracyCentre { get; init; } = 0.68;

    public double AccuracyReach { get; init; } = 0.45;

    /// <summary>Our share of the blows struck, a man against a man, where the crowd shrugs.</summary>
    public double AggressionCentre { get; init; } = 0.54;

    public double AggressionReach { get; init; } = 0.50;

    /// <summary>Our share of the damage that was not taken but dealt, where the crowd shrugs.</summary>
    public double DamageCentre { get; init; } = 0.81;

    public double DamageReach { get; init; } = 0.30;

    /// <summary>The share of a full show, where the crowd shrugs.</summary>
    public double ShowCentre { get; init; } = 0.34;

    public double ShowReach { get; init; } = 0.60;

    /// <summary>
    /// The moments worth shouting for, to each enemy who came, that make half a full show: a charge that
    /// arrived, a man stunned, a blade caught, a weapon knocked away, a limb taken.
    /// </summary>
    public double ShowHalf { get; init; } = 1;

    /// <summary>What each signal weighs. Only their proportions matter.</summary>
    public double AccuracyWeight { get; init; } = 1;

    public double AggressionWeight { get; init; } = 1;

    public double DamageWeight { get; init; } = 1;

    public double ShowWeight { get; init; } = 1;

    /// <summary>The blows, of both sides, after which the crowd has warmed up halfway to its opinion.</summary>
    public double WarmingBlows { get; init; } = 3;

    /// <summary>How far from an even split the mood stops being indifferent.</summary>
    public double MoodSwing { get; init; } = 0.05;

    /// <summary>How far from an even split the mood is at its end.</summary>
    public double MoodEnd { get; init; } = 0.13;

    public static AudienceTuning Default { get; } = new();
}
