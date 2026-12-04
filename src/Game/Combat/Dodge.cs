using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's evasion in the engine's fight: whether he may try to slip a blow that would land, the die, and the
/// count of blows he slipped.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 5 (docs/engine-bed/2026-12-phase-c-5-evading/): the evasion of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/> and in the resolver's strike, moved onto the man who slips
/// the blow. What decides whether the blow comes from behind — the flank — stays the fight's to read: it is a
/// question of where the two men stand and which way the defender faces, the read the slice order hands to the
/// engine later. The stamina it costs is priced here and taken by the fight: stamina is not a slice of its own.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4 and §5): tried after catching and the block,
/// never by a man in the block stance, never against a strike from behind, never by a man pulling out, and
/// only with <see cref="CombatTuning.DodgeStaminaCost"/> left; the die is his Evasion (as the dose leaves it)
/// out of 100 times <see cref="CombatTuning.MaxEvasionChance"/>.
/// </para>
/// </remarks>
internal sealed class Dodge(CombatTuning tuning)
{
    /// <summary>How many blows he slipped.</summary>
    public int Performed { get; private set; }

    /// <summary>The stamina a slipped blow costs him.</summary>
    public double StaminaCost => tuning.DodgeStaminaCost;

    /// <summary>
    /// May he try to slip this blow? Not from the block stance (he meets it instead), not against a strike
    /// from behind, not while he cannot defend (pulling out), and not without the stamina for it.
    /// </summary>
    /// <param name="blocking">He is in the block stance and the stance meets this blow.</param>
    /// <param name="flanking">The blow comes from behind him — the fight's read.</param>
    /// <param name="canDefend">He is not pulling out.</param>
    /// <param name="stamina">The stamina he has left.</param>
    public bool MayTry(bool blocking, bool flanking, bool canDefend, double stamina) =>
        !blocking && !flanking && canDefend && stamina >= tuning.DodgeStaminaCost;

    /// <summary>Rolls whether he slips the blow; the die is his Evasion's.</summary>
    /// <param name="evasion">His Evasion as the dose leaves it (0-100).</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Slips(double evasion, IRandomSource random) =>
        random.Chance(evasion / 100.0 * tuning.MaxEvasionChance);

    /// <summary>He slipped it: the dodge is counted. The stamina is the fight's to take (<see cref="StaminaCost"/>).</summary>
    public void Slip() => Performed++;
}
