using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's grip in the engine's fight: the weapon in his hand, whether it was knocked out of it, the two dice
/// that knock it out, what he may pick up from the ground, and the counts on both sides of a disarm.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 6 (docs/engine-bed/2026-12-phase-c-6-disarming/): the disarming of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/> (<c>Disarmed</c>, <c>HeldWeapon</c>, <c>Weapon</c>,
/// <c>Unarmed</c> and the three counters) and in the resolver's blow, moved onto the man who loses or picks up
/// the weapon. Every read of "the weapon in his hand" in the engine's fight now goes through
/// <see cref="Weapon"/>. What stays the fight's: the weapons lying on the ground, where a weapon falls (behind
/// the other man), which one is nearest and whether he stands within the pick-up radius — geometric reads, kept
/// as C# on the slide's positions as slices 4-5 kept the threat range and the flank, so the fight can still be
/// read against the core's fight for fight. Handing them to the engine as queries is left open in the record.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §7): a weapon leaves the hand three ways — a melee
/// blow bouncing off armour (the attacker's, on <see cref="CombatTuning.BaseDisarmChance"/> × the weapon's
/// <c>DisarmFactor</c> × the struck piece's hardness; a bare region never disarms), a stun (the stunned man's,
/// on <see cref="CombatTuning.StunDisarmChance"/> × his weapon's <c>DisarmFactor</c>), and the hook's lever on
/// a catch (rolled by <see cref="Catching.LeverChance"/>). The weapon is not destroyed: he fights with his fists
/// until he picks a weapon up, and any man left empty-handed may pick up any weapon he can wield. The loss
/// belongs to the fight; the warrior's own kit is never touched.
/// </para>
/// </remarks>
internal sealed class Disarming(Warrior warrior, CombatTuning tuning)
{
    /// <summary>One fists instance: the fight reads the weapon in the hand many times a tick.</summary>
    private static readonly Weapon Fists = Weapon.Fists();

    /// <summary>Did his weapon fall out of his hand, and has he not picked one up since?</summary>
    public bool Disarmed { get; private set; }

    /// <summary>A weapon he picked up from the ground; <c>null</c> means he carries his own.</summary>
    public Weapon? Held { get; private set; }

    /// <summary>
    /// The weapon in his hand right now: fists if it was knocked out, the one he picked up, or his own (fists too
    /// if a lost arm keeps him from his two-handed weapon).
    /// </summary>
    public Weapon Weapon => Disarmed || HandFailed ? Fists : Held ?? warrior.UsableWeapon;

    /// <summary>
    /// Is he empty-handed — will he walk to a weapon on the ground? The measure is the weapon being fists, not
    /// "did he drop it": a man who cannot use his two-handed weapon is empty-handed too.
    /// </summary>
    public bool Unarmed => Weapon == Fists;

    /// <summary>How many times his weapon fell out of his hand in this fight.</summary>
    public int Lost { get; private set; }

    /// <summary>How many enemies' weapons he knocked out.</summary>
    public int Inflicted { get; private set; }

    /// <summary>How many times he picked a weapon up from the ground.</summary>
    public int PickedUp { get; private set; }

    /// <summary>
    /// Can he wield this weapon? A man who has lost an arm cannot pick up a two-handed one — it would turn into a
    /// fist in his hand and the walk would be wasted.
    /// </summary>
    /// <param name="weapon">A weapon on the ground.</param>
    public bool CanWield(Weapon weapon) =>
        !weapon.TwoHanded || !(OneArmed || warrior.Disabilities.Any(d => d.BlocksTwoHandedWeapons));

    /// <summary>Did he lose an arm in this fight, and miss it already?</summary>
    /// <remarks>Only the balance trial takes it at once (<see cref="TrialRules.LimbAtOnce"/>).</remarks>
    public bool OneArmed { get; private set; }

    /// <summary>Is what he holds more than the arm he has left can lift? He fights with his fists then.</summary>
    /// <remarks>The rule the next fight reads off the man himself (<see cref="Warrior.UsableWeapon"/>).</remarks>
    public bool HandFailed => OneArmed && (Held ?? warrior.UsableWeapon).TwoHanded;

    /// <summary>An arm is gone, and he misses it from now on.</summary>
    public void LoseArm() => OneArmed = true;

    /// <summary>
    /// Rolls whether his blow, landing on armour, bounces his weapon out of his hand. A man already disarmed or
    /// out of the fight rolls nothing; a bare region (hardness zero) rolls nothing.
    /// </summary>
    /// <param name="active">He is still in the fight.</param>
    /// <param name="struckPiece">The piece his blow landed on.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool LosesOnArmour(bool active, ArmorPiece struckPiece, IRandomSource random)
    {
        if (!active || Disarmed)
        {
            return false;
        }

        double hardness = struckPiece.DismembermentResistance * tuning.ArmorHardnessShare;
        double chance = tuning.BaseDisarmChance * Weapon.DisarmFactor * hardness;

        return chance > 0 && random.Chance(Math.Clamp(chance, 0, 1));
    }

    /// <summary>
    /// Rolls whether the weapon slips out of his hand as he is stunned. The die is read from his own weapon, so a
    /// blunt weapon keeps its grip here as well.
    /// </summary>
    /// <param name="active">He is still in the fight.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool LosesOnStun(bool active, IRandomSource random)
    {
        if (Disarmed || !active)
        {
            return false;
        }

        double chance = tuning.StunDisarmChance * Weapon.DisarmFactor;

        return chance > 0 && random.Chance(Math.Clamp(chance, 0, 1));
    }

    /// <summary>
    /// His weapon leaves his hand: he fights with his fists from here. Counted on him and on the man who knocked
    /// it out, if one did. Where it falls is the fight's to decide.
    /// </summary>
    /// <param name="disarmer">The disarmer's grip; <c>null</c> when the blow bounced off armour.</param>
    /// <returns>The weapon that fell.</returns>
    public Weapon Drop(Disarming? disarmer)
    {
        Weapon lost = Weapon;

        Held = null;
        Disarmed = true;
        Lost++;

        if (disarmer is not null)
        {
            disarmer.Inflicted++;
        }

        return lost;
    }

    /// <summary>He picks up a weapon from the ground; whose it was nobody asks.</summary>
    /// <param name="weapon">The weapon at his feet.</param>
    public void PickUp(Weapon weapon)
    {
        Held = weapon;
        Disarmed = false;
        PickedUp++;
    }
}
