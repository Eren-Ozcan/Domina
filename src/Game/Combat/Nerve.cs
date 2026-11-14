using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's nerve in the engine's fight: when he is put to the check, and whether he breaks.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 1 (docs/engine-bed/2026-12-phase-c-1-panic/): the panic check of <see cref="Battle"/>
/// moved onto the man it belongs to. It is the narrowest decision the fight takes — one call a tick, no
/// geometry, its own clock — so it carries no engine call; it sets the shape the wider slices follow, the
/// decision and the state it keeps living on the <see cref="Fighter"/>.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §3 and §5; the numbers are
/// <see cref="CombatTuning.BasePanicChance"/> and its neighbours): a man in trouble is checked at most once
/// every <see cref="CombatTuning.PanicCheckSeconds"/>, and the die is bent by his Will and his morale. What
/// puts him in trouble, and what breaking does to the fight, is the fight's to read and to carry out —
/// those touch everyone on the field, not only him.
/// </para>
/// </remarks>
internal sealed class Nerve(CombatTuning tuning)
{
    private double _nextCheckAt;

    /// <summary>Did he break in this fight?</summary>
    public bool Panicked { get; private set; }

    /// <summary>May he be checked at <paramref name="now"/>? The rule is on and his last check is behind him.</summary>
    public bool Due(double now) => tuning.BasePanicChance > 0 && now >= _nextCheckAt;

    /// <summary>
    /// Puts a man in trouble to the check: the next one waits its interval, and the die is rolled once.
    /// </summary>
    /// <param name="now">The fight's clock.</param>
    /// <param name="stats">His effective stats; Will is read off them.</param>
    /// <param name="morale">His morale today.</param>
    /// <param name="random">The fight's one seeded source.</param>
    /// <returns>True if he breaks.</returns>
    public bool Breaks(double now, WarriorStats stats, double morale, IRandomSource random)
    {
        _nextCheckAt = now + tuning.PanicCheckSeconds;

        // Will is read from the effective stats, so morale is already in it once; the swing below is
        // the deliberate second reading — the design wants condition to bite on exactly these checks.
        double nerve = 1 - (Math.Clamp(stats.Willpower, 0, 100) / 100 * tuning.WillPanicResistance);
        double moraleShift = 1
            + ((MoraleScale.Starting - MoraleScale.Clamp(morale))
               / MoraleScale.Starting * tuning.MoralePanicSwing);

        double chance = tuning.BasePanicChance * nerve * moraleShift;
        if (!random.Chance(Math.Clamp(chance, 0, 1)))
        {
            return false;
        }

        Panicked = true;
        return true;
    }
}
