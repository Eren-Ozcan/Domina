using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's blade catching in the engine's fight: whether he may go into the incoming weapon, the die, the
/// lever that can take the weapon out of the other man's palm, and the counts on both sides of a catch.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 5 (docs/engine-bed/2026-12-phase-c-5-evading/): the catch of <see cref="Battle"/>, which lived
/// on the engine-free <see cref="Combatant"/> and in the resolver's strike, moved onto the men it binds. The
/// flank (a strike from behind is not caught) stays the fight's to read, as it does for <see cref="Dodge"/>.
/// The bind itself (<see cref="CombatState.WeaponBound"/>) stays in the caught man's one state machine, the
/// weapon the lever takes is dropped by the man's <see cref="Disarming"/> (slice 6), and the stamina it costs is priced
/// here and taken by the fight.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4, "Blade catching locked 2026-09-03"): only
/// melee is caught, never from behind, never by a man pulling out, only by the torite class and only with
/// <see cref="CombatTuning.CatchStaminaCost"/> left. The die is <see cref="CombatTuning.BaseCatchChance"/> times
/// the implement's grip (or <see cref="CombatTuning.UnskilledCatchImplementFactor"/> for the wrong implement),
/// the caught weapon's catchability, the two-handed leverage, and the Accuracy share. A catch that holds binds
/// the attacker for <see cref="CombatTuning.CatchBindSeconds"/>, or the lever takes his weapon in its place.
/// </para>
/// </remarks>
internal sealed class Catching(CombatTuning tuning)
{
    /// <summary>How many blows he caught.</summary>
    public int Made { get; private set; }

    /// <summary>How many of his blows were caught.</summary>
    public int Suffered { get; private set; }

    /// <summary>
    /// The recovery the bind cut into: he serves it when the bind lets him go
    /// (<see cref="TrialRules.BindThenRecovery"/>, docs/GDD.md §7).
    /// </summary>
    public double OwedRecovery { get; set; }

    /// <summary>The stamina a catch costs the man who makes it.</summary>
    public double StaminaCost => tuning.CatchStaminaCost;

    /// <summary>How long a catch that holds binds the caught man's weapon.</summary>
    public double BindSeconds => tuning.CatchBindSeconds;

    /// <summary>
    /// May he try to catch this blow? Not one from behind, not while he cannot defend or wants to pull out,
    /// not without the class (the system's one hard zero), and not without the stamina for it.
    /// </summary>
    /// <param name="flanking">The blow comes from behind him — the fight's read.</param>
    /// <param name="canDefend">He is not pulling out.</param>
    /// <param name="retreatRequested">He has been ordered to pull out.</param>
    /// <param name="klass">His class.</param>
    /// <param name="stamina">The stamina he has left.</param>
    public bool MayTry(bool flanking, bool canDefend, bool retreatRequested, WarriorClass klass, double stamina) =>
        !flanking
        && canDefend
        && !retreatRequested
        && ClassAptitude.CanCatch(klass)
        && stamina >= tuning.CatchStaminaCost;

    /// <summary>Rolls whether the catch holds.</summary>
    /// <param name="catcher">The implement in his hand.</param>
    /// <param name="caught">The incoming weapon.</param>
    /// <param name="accuracy">His Accuracy as the dose leaves it (0-100).</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Holds(Weapon catcher, Weapon caught, double accuracy, IRandomSource random)
    {
        double implementFactor =
            catcher.CanCatch ? catcher.CatchSkill : tuning.UnskilledCatchImplementFactor;
        double accuracyBonus = accuracy / 100.0 * tuning.CatchAccuracyBonusAtMax;

        double chance = tuning.BaseCatchChance
                        * implementFactor
                        * caught.CatchFactor
                        * (caught.TwoHanded ? tuning.CatchTwoHandedFactor : 1.0)
                        * (1 + accuracyBonus);

        return random.Chance(Math.Clamp(chance, 0, 1));
    }

    /// <summary>The chance the hook levers the caught weapon out of the palm instead of binding it.</summary>
    /// <param name="caught">The caught weapon.</param>
    public double LeverChance(Weapon caught) => tuning.CatchDisarmChance * caught.DisarmFactor;

    /// <summary>
    /// The catch held: counted on both men. The stamina is the fight's to take (<see cref="StaminaCost"/>).
    /// </summary>
    /// <param name="attacker">The caught man's catching.</param>
    public void Hold(Catching attacker)
    {
        Made++;
        attacker.Suffered++;
    }
}
