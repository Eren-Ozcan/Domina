using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's thrown weapon in the engine's fight: what he has left to throw, the range he throws from, the
/// throw's windup and recovery, the flight, and the hit die of a projectile that arrives.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 7 (docs/engine-bed/2026-12-phase-c-7-striking/): throwing moves with striking. The
/// ammunition (<c>Combatant.ThrowsLeft</c>, <c>CanThrow</c>) and the throw's rules, which lived on the
/// engine-free <see cref="Combatant"/> and in the resolver's loop, moved onto the man who throws. What stays
/// the fight's: the projectiles in the air (still the core's <see cref="Projectile"/>, kept in throw order for
/// determinism), the distances it reads off the slide's positions, the events, and the blow a projectile that
/// lands carries (the same path as a melee blow, <see cref="Striking"/>).
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4): a man with something left to throw throws
/// at a target outside his reach and inside the implement's range; the flight takes distance over the
/// implement's speed, never under a tick; a projectile that arrives on a man still in range lands on the base
/// chance plus Accuracy (as the dose leaves it), falling off with the share of range it crossed, scaled by the
/// class's hand (the range class's full, everyone else's a share, deepened by an implement that is taught),
/// with the bonus against a man pulling out, clamped to 0.05-0.95. There is no evasion of a projectile.
/// </para>
/// </remarks>
internal sealed class Throwing(Warrior warrior, CombatTuning tuning, FieldRules field)
{
    /// <summary>How many throws he has left in this fight.</summary>
    public int Left { get; private set; } = warrior.UsableThrown?.Ammo ?? 0;

    /// <summary>The implement he throws, or <c>null</c> if he carries none he can use.</summary>
    public ThrownWeapon? Weapon => warrior.UsableThrown;

    /// <summary>Has he something left to throw?</summary>
    public bool CanThrow => Left > 0 && warrior.UsableThrown is not null;

    /// <summary>Can he throw at a man this far away?</summary>
    /// <param name="from">Where he stands.</param>
    /// <param name="to">Where the target stands.</param>
    public bool InRange(ArenaPoint from, ArenaPoint to) =>
        CanThrow
        && warrior.UsableThrown is ThrownWeapon t
        && from.DistanceTo(to) <= RangeOf(t);

    /// <summary>How far the implement carries on this field: he does not throw at what he cannot see (fog).</summary>
    /// <param name="thrown">The implement.</param>
    public double RangeOf(ThrownWeapon thrown) => thrown.Range * field.Sight;

    /// <summary>How long he gathers the throw.</summary>
    /// <param name="thrown">The implement.</param>
    public double WindupSeconds(ThrownWeapon thrown) => thrown.ThrowSeconds * tuning.WindupFraction;

    /// <summary>How long he recovers after the release; a tick if he had nothing to throw.</summary>
    /// <param name="thrown">The implement, or <c>null</c>.</param>
    public double RecoverySeconds(ThrownWeapon? thrown) =>
        (thrown?.ThrowSeconds ?? tuning.TickSeconds) * (1 - tuning.WindupFraction);

    /// <summary>He lets one go: a throw is spent.</summary>
    public void Release() => Left--;

    /// <summary>How long the projectile flies to a man this far away.</summary>
    /// <param name="thrown">The implement.</param>
    /// <param name="distance">The distance to the target at the release.</param>
    public double FlightSeconds(ThrownWeapon thrown, double distance) =>
        Math.Max(tuning.TickSeconds, distance / thrown.Speed);

    /// <summary>Rolls whether his projectile, arriving on a man still in range, lands.</summary>
    /// <param name="thrown">The implement in the air.</param>
    /// <param name="accuracy">His Accuracy as the dose leaves it (0-100).</param>
    /// <param name="distance">The distance between him and the target as it arrives.</param>
    /// <param name="targetCanDefend">The target is not pulling out.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Lands(
        ThrownWeapon thrown,
        double accuracy,
        double distance,
        bool targetCanDefend,
        IRandomSource random,
        double hitShare = 1)
    {
        double reachedFraction = Math.Clamp(distance / RangeOf(thrown), 0, 1);

        // The class half of the product (docs/GDD.md §4): the range class throws with a full hand,
        // everyone else keeps a share of it. Shuriken and the tantō stay open to all; the implement
        // that is taught rather than picked up — the yumi — deepens the penalty itself.
        double hitChance = (tuning.BaseThrowHitChance + (accuracy * tuning.AccuracyHitBonus))
                           * (1 - (reachedFraction * tuning.ThrowFalloffAtMaxRange))
                           * ClassAptitude.RangeFactor(
                               warrior.Class,
                               tuning.UnclassedRangeFactor * thrown.UntrainedShare);

        if (!targetCanDefend)
        {
            hitChance += tuning.RetreatingHitBonus;
        }

        return random.Chance(Math.Max(0.05, Math.Clamp(hitChance, 0.05, 0.95) * hitShare));
    }
}
