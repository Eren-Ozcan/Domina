namespace Domina.Core.Honor;

/// <summary>The honour and seppuku system's tunable numbers.</summary>
/// <remarks>
/// The balance values will settle in phase 9 (see docs/GDD.md → Open Decision #8).
/// </remarks>
public sealed record HonorTuning
{
    /// <summary>The lower bound of the reward multiplier (100% ronin).</summary>
    public double MinRewardMultiplier { get; init; } = 0.75;

    /// <summary>The upper bound of the reward multiplier (100% bushi).</summary>
    public double MaxRewardMultiplier { get; init; } = 1.25;

    /// <summary>
    /// The effect on honour of a reaction to a live fight. Together with the change from performance it
    /// makes up the "large effect" side.
    /// </summary>
    public double LiveVoteHonorSwing { get; init; } = 12;

    /// <summary>
    /// The effect of a command targeting a warrior outside a fight (<c>!ronin-&lt;name&gt;</c>).
    /// Deliberately small: otherwise a group could spam a warrior who never fought and drag him to
    /// seppuku.
    /// </summary>
    public double TargetedVoteHonorSwing { get; init; } = 0.4;

    /// <summary>
    /// The most that being named by the chat can move one man's honour in a day of the dojo, either way
    /// (docs/GDD.md §6, decided 2026-12-26).
    /// </summary>
    /// <remarks>
    /// The minute between two commands holds a viewer and not a crowd: without this, fifty-one viewers with a line
    /// each took a man from neutral to the tribunal at once.
    /// </remarks>
    public double NamedHonorADay { get; init; } = 4;

    /// <summary>The maximum effect of fight performance on honour.</summary>
    public double PerformanceHonorSwing { get; init; } = 10;

    /// <summary>
    /// The penalty added to the performance score of a warrior who comes back by fleeing (on a -1..+1 scale).
    /// </summary>
    /// <remarks>
    /// This stays <b>inside</b> the performance component: a warrior who fights well and then pulls out
    /// is still better than one who fights badly. The key's own price is separate, see
    /// <see cref="RetreatHonorPenalty"/>.
    /// </remarks>
    public double EscapePerformancePenalty { get; init; } = -0.6;

    /// <summary>
    /// The flat honour price of fleeing. Independent of performance, applied on every withdrawal.
    /// </summary>
    /// <remarks>
    /// The number here is a <b>placeholder</b> — the honour price of fleeing has not been decided yet
    /// (see docs/GDD.md → Open Decision #8). The reason it is a separate knob: the penalty inside
    /// performance mixed with the hit rate, and a warrior accurate enough could gain honour even though
    /// he fled. The price of pulling out should be visible independently of how well he
    /// fought.
    /// </remarks>
    public double RetreatHonorPenalty { get; init; } = 8;

    /// <summary>
    /// How much honour recovers toward neutral (50) per hour. It stops a momentary troll attack from
    /// turning into a permanent death sentence; only <b>sustained</b> dishonour leads to seppuku.
    /// </summary>
    public double DecayPerHourTowardNeutral { get; init; } = 6;

    /// <summary>A warrior who falls below this value enters the seppuku vote.</summary>
    /// <remarks>
    /// <b>Temporary number (2026-09-04):</b> 30 on a scale of 100, standing until playtesting
    /// (GDD §14 #8 open). The old 12 was stuck to the bottom of the scale: honour only got there through
    /// back-to-back disasters, so the vote almost never opened — chat's heaviest decision was in practice
    /// not in the game.
    /// </remarks>
    public double SeppukuThreshold { get; init; } = 30;

    /// <summary>
    /// What Will adds to (or takes off) the pardon chance when the chat says nothing.
    /// </summary>
    /// <remarks>
    /// It is a shift, not a decision: at Will 100 the die moves by this much in the warrior's favour, at
    /// 0 by the same much against him, and at 50 it reproduces the old number exactly — so the honour
    /// measurements taken before Will existed still hold.
    /// </remarks>
    public double WillPardonBonus { get; init; } = 0.20;

    /// <summary>A pardoned warrior's honour is pulled to this value — a little above the threshold.</summary>
    /// <remarks>
    /// It moves with the threshold: a pardoned warrior must not fall straight into a new vote, but the
    /// pardon must not carry him to neutral (<see cref="HonorScale.Starting"/>) either — a pardon is not
    /// an acquittal, the warrior gets up in debt.
    /// </remarks>
    public double PardonedHonor { get; init; } = 45;

    /// <summary>The voting window.</summary>
    public TimeSpan VoteWindow { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The immunity period of a pardoned warrior before he can enter a new vote.
    /// During it the vote is not triggered even if his honour falls below the threshold.
    /// </summary>
    public TimeSpan PardonImmunity { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The same immunity on the dojo's clock — the days a pardoned warrior cannot be summoned again.
    /// </summary>
    /// <remarks>
    /// The live arbiter measures the immunity in minutes because a stream's chat can call for the same
    /// man again within the hour. The dojo's tribunal (<see cref="Dojo.Tribunal"/>) runs on days, where
    /// fifteen minutes is nothing at all — a pardon would expire before the next morning and the
    /// mercy would be worthless. Two weeks is the pardon meaning something without shutting the rule
    /// off for the season.
    /// </remarks>
    public int PardonImmunityDays { get; init; } = 14;

    /// <summary>What a ratio of bushi to ronin does to a fee: straight from the lower bound to the upper.</summary>
    public double RewardMultiplierAt(double bushiRatio) => Math.Clamp(
        MinRewardMultiplier + (bushiRatio * (MaxRewardMultiplier - MinRewardMultiplier)),
        MinRewardMultiplier,
        MaxRewardMultiplier);

    /// <summary>
    /// The chance of living that a man who fled has when the whole crowd is against him
    /// (docs/GDD.md §6, <see cref="Model.TrialRules.SurrenderJudged"/>).
    /// </summary>
    /// <remarks>
    /// A <b>candidate</b>: the GDD ties the chance to the ratio and gives no number. 0.90 is on the careful side:
    /// it takes one man in ten at the very worst, and nobody at all while half the crowd is with him.
    /// </remarks>
    public double SurrenderMercyFloor { get; init; } = 0.90;

    /// <summary>What a ratio of bushi to ronin leaves a man who fled of his chance to live.</summary>
    /// <remarks>
    /// The fee's own straight line, from <see cref="SurrenderMercyFloor"/> at no bushi at all to certainty at a
    /// half, and cut there: a crowd that shrugs, or a silent one, kills nobody.
    /// </remarks>
    public double SurrenderMercyAt(double bushiRatio) => Math.Clamp(
        SurrenderMercyFloor + (bushiRatio * 2 * (1 - SurrenderMercyFloor)),
        0,
        1);

    public static HonorTuning Default { get; } = new();
}
