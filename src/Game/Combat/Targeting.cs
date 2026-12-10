using Domina.Core.Combat;

namespace Domina.Game.Combat;

/// <summary>
/// Whom a man goes for in the engine's fight: the enemy he has settled on, and what each enemy on the field
/// is worth to him.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 9 (docs/engine-bed/2026-12-phase-c-9-targeting/): the target choice of <see cref="Battle"/>,
/// which lived on the engine-free <see cref="Combatant"/> (<c>Target</c>, <c>Targeting</c>) and in the
/// resolver's loop (<c>TargetScore</c>), moved onto the man who makes it. What stays the fight's: who is on
/// the field, the distance to each enemy less the weapon's reach, how many teammates are on the same man, and
/// the moment the choice is made.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged. No die — the score is <b>deterministic</b>; the difference
/// between two men on the same field is their <see cref="TargetProfile"/>, not chance. With a die the choice
/// would jitter at every decision step and measurement would drown in noise.
/// </para>
/// </remarks>
internal sealed class Targeting
{
    private readonly CombatTuning _tuning;

    /// <summary>His appetites: multipliers over the tuning's weights.</summary>
    private readonly TargetProfile _profile;

    /// <summary>How far off a wound or a bare region is still noticed: the tuning's window, less the fog.</summary>
    private readonly double _opportunityRange;

    /// <param name="profile">How this man weighs the field — his kind's word, or his class's.</param>
    /// <param name="tuning">The fight's numbers.</param>
    /// <param name="field">What the ground does to them.</param>
    public Targeting(TargetProfile profile, CombatTuning tuning, FieldRules field)
    {
        _opportunityRange = tuning.TargetOpportunityRange * field.Sight;
        _tuning = tuning;
        _profile = tuning.TargetProfiles ? profile : TargetProfile.Default;
    }

    /// <summary>
    /// The enemy he last settled on, kept even when that enemy has died or fled; <c>null</c> when he found
    /// nobody. The crowd count reads this one, for the teammates still on the field.
    /// </summary>
    public Combatant? Chosen { get; private set; }

    /// <summary>The enemy he is on, if that enemy is still on the field.</summary>
    public Combatant? Current => Chosen is { IsActive: true } standing ? standing : null;

    /// <summary>He settles on an enemy, or on nobody.</summary>
    public void Settle(Combatant? enemy) => Chosen = enemy;

    /// <summary>How attractive an enemy is to him; the highest is chosen.</summary>
    /// <param name="enemy">The enemy weighed; his health is read off him.</param>
    /// <param name="gap">The road to be walked: the distance less the weapon's reach, never below zero.</param>
    /// <param name="brokenRegions">How many of the enemy's six armour regions are destroyed.</param>
    /// <param name="engagedMates">How many teammates have settled on the same enemy.</param>
    public double Score(Combatant enemy, double gap, int brokenRegions, int engagedMates)
    {
        // 1) Distance — an enemy within reach takes no penalty; it is paid only for the road to be walked.
        double score = -gap * _tuning.TargetDistanceWeight * _profile.Distance;

        // An opportunity is only an opportunity as far as it can be reached: a wound and an exposed region
        // count while they are in front of him, not at the far end of the arena. Without the bound,
        // measurement turned the rule into an outright difficulty increase — he left the healthy enemy beside
        // him and walked to the distant wounded one, taking free hits along the way.
        double opportunity = _opportunityRange <= 0
            ? 0
            : 1 - Math.Clamp(gap / _opportunityRange, 0, 1);

        // 2) Wound — an enemy close to being finished is finished first: felling one enemy is better than
        // wounding three.
        double maxHealth = enemy.Stats.MaxHealth;
        double missing = maxHealth <= 0 ? 0 : 1 - Math.Clamp(enemy.Health / maxHealth, 0, 1);
        score += missing * opportunity * _tuning.TargetWoundedWeight * _profile.Wounded;

        // 3) Exposed region — an enemy whose armour has broken is softer and he sees it. Armour wear's
        // in-combat meaning closes here (docs/GDD.md §7).
        score += brokenRegions / 6.0 * opportunity * _tuning.TargetExposedWeight * _profile.Exposed;

        // 4) Crowd — piling onto the same man is the natural result of the first three items, but left
        // unbounded, the team chases one enemy while the other two strike for free.
        score -= engagedMates * _tuning.TargetCrowdPenalty * _profile.Crowd;

        // 5) Stickiness — the price of changing direction. Without it a man caught between two enemies would
        // turn at every decision step and reach neither.
        if (Chosen == enemy)
        {
            score += _tuning.TargetStickiness * _profile.Stickiness;
        }

        return score;
    }
}
