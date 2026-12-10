using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Game.Combat;

/// <summary>
/// The armour a man wears in the engine's fight: what covers each region right now, and how it wears.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 2 (docs/engine-bed/2026-12-phase-c-2-armour/): the wear of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/>, moved onto the man who wears the armour. Like the
/// nerve it is one place inside the blow with no geometry, so it carries no engine call; unlike the nerve
/// its state is read by others — the blow, the attack cycle, the target choice, the HUD and the summary —
/// and they all read it here now, so a piece cannot be gone in one reading and still there in another.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §7): a piece wears as much as it stops, its
/// pool is its durability scaled by <see cref="CombatTuning.ArmorDurabilityScale"/> less the wear it came
/// in with, and when the pool runs out the piece is gone for the rest of the fight and leaves the region
/// bare. No die is rolled.
/// </para>
/// </remarks>
internal sealed class Armour
{
    private static readonly HitLocation[] Slots = Enum.GetValues<HitLocation>();

    private readonly Warrior _warrior;
    private readonly double _scale;

    /// <summary>The slots' remaining durability; built on the first wear, as the core builds it.</summary>
    private double[]? _durability;

    public Armour(Warrior warrior, CombatTuning tuning)
    {
        _warrior = warrior;
        _scale = tuning.ArmorDurabilityScale;
        Weight = SumWeight();
    }

    /// <summary>The pieces broken in this fight.</summary>
    public HitLocationSet Destroyed { get; private set; }

    /// <summary>The damage the armour absorbed in this fight, slot by slot; the dojo layer books it.</summary>
    public ArmorWearSet Wear { get; private set; }

    /// <summary>The weight of the armour still on him — a broken piece no longer slows him.</summary>
    /// <remarks>Summed again only when a piece breaks, in the same order the core sums it.</remarks>
    public double Weight { get; private set; }

    /// <summary>The piece covering this region <b>right now</b>.</summary>
    public ArmorPiece At(HitLocation location) =>
        Destroyed.Has(location) ? ArmorPiece.Bare : _warrior.Armor.At(location);

    /// <summary>How much of a pair of shoulder plates he still wears: 1, a half, or nothing.</summary>
    /// <remarks>
    /// The kit has no shoulder slot. The ō-sode is the ō-yoroi's plate, and the ō-yoroi's arm piece is the
    /// heavy kote, so that is what stands for it here. A broken one holds nothing. Read by name: a piece that
    /// comes back from a save is another record. Only the balance trial asks
    /// (<see cref="TrialRules.ShoulderBlock"/>).
    /// </remarks>
    public double Shoulders => (Shoulder(HitLocation.SwordArm) + Shoulder(HitLocation.OffArm)) / 2;

    private double Shoulder(HitLocation arm) => At(arm).Name == ArmorPiece.HeavyKote.Name ? 1 : 0;

    /// <summary>
    /// Takes the damage a piece absorbed off its pool.
    /// </summary>
    /// <returns>True if the piece broke on this blow.</returns>
    public bool Absorb(HitLocation location, double absorbed)
    {
        ArmorPiece piece = At(location);

        if (absorbed <= 0 || piece.Durability <= 0 || _scale <= 0)
        {
            return false;
        }

        _durability ??= BuildDurability();

        Wear = Wear.With(location, Wear.At(location) + absorbed);

        int slot = (int)location;
        _durability[slot] -= absorbed;

        if (_durability[slot] > 0)
        {
            return false;
        }

        Destroyed |= location.AsFlag();
        Weight = SumWeight();
        return true;
    }

    private double SumWeight()
    {
        double total = 0;
        foreach (HitLocation location in Slots)
        {
            total += At(location).Weight;
        }

        return total;
    }

    private double[] BuildDurability()
    {
        var pools = new double[Slots.Length];

        foreach (HitLocation location in Slots)
        {
            pools[(int)location] = (_warrior.Armor.At(location).Durability * _scale)
                                   - _warrior.ArmorWear.At(location);
        }

        return pools;
    }
}
