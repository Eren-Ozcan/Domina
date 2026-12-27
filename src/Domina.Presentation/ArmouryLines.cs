using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the armoury screen that follow a rule: which one is said, and what fills it.
/// </summary>
/// <remarks>Things are handed in by the core's name; what they are called on the screen is asked for here.</remarks>
public static class ArmouryLines
{
    /// <summary>A part of the body, as its card is headed.</summary>
    public static string Part(HitLocation part) => (part switch
    {
        HitLocation.Head => ArmouryText.Head,
        HitLocation.Torso => ArmouryText.Torso,
        HitLocation.SwordArm => ArmouryText.SwordArm,
        HitLocation.OffArm => ArmouryText.OffArm,
        HitLocation.RightLeg => ArmouryText.RightLeg,
        _ => ArmouryText.LeftLeg,
    }).ToString();

    /// <summary>What a refused mending leaves him with.</summary>
    public static string AsItIs(HitLocation part) => (part switch
    {
        HitLocation.Head => ArmouryText.HeadAsItIs,
        HitLocation.Torso => ArmouryText.TorsoAsItIs,
        HitLocation.SwordArm => ArmouryText.SwordArmAsItIs,
        HitLocation.OffArm => ArmouryText.OffArmAsItIs,
        HitLocation.RightLeg => ArmouryText.RightLegAsItIs,
        _ => ArmouryText.LeftLegAsItIs,
    }).ToString();

    /// <summary>The piece on a part, or that there is none.</summary>
    public static string Worn(ArmorPiece piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return piece.IsWorn ? Names.Piece(piece.Name) : ArmouryText.Bare.ToString();
    }

    /// <summary>The mending button, with its price where there is anything to mend.</summary>
    public static string Mend(int price) =>
        price > 0 ? ArmouryText.MendFor.With(("price", price)) : ArmouryText.Mend.ToString();

    /// <summary>Why a part cannot be mended; <c>null</c> when it can.</summary>
    public static string? MendRefusal(ArmorSlotRow slot) =>
        slot.CanRepair ? null
        : slot.RepairPrice > 0 ? RosterText.PurseShort.ToString()
        : ArmouryText.NothingToMend.ToString();

    /// <summary>Why the counter will not sell or forge; empty where there is nothing to say.</summary>
    public static string Refusal(CounterRefusal refusal) => refusal switch
    {
        CounterRefusal.TooExpensive => RosterText.PurseShort.ToString(),
        CounterRefusal.AlreadyCarried => ArmouryText.AlreadyHis.ToString(),
        CounterRefusal.NeedsSmith => ArmouryText.NeedsSmith.ToString(),
        CounterRefusal.NeedsForge => ArmouryText.NeedsForge.ToString(),
        CounterRefusal.Nothing => ArmouryText.NothingToMend.ToString(),
        _ => string.Empty,
    };

    /// <summary>The line on a man's card: what he throws, or that he has nothing to.</summary>
    /// <param name="thrown">The core's name of it; <c>null</c> for an empty slot.</param>
    public static string Throws(string? thrown) =>
        thrown is null ? ArmouryText.NothingToThrow.ToString() : Names.Thrown(thrown);

    /// <summary>What is in his throwing slot, above the stall.</summary>
    public static string Carrying(ThrownWeapon? thrown) => thrown is null
        ? ArmouryText.SlotEmpty.ToString()
        : ArmouryText.HeCarries.With(
            ("thrown", Names.Thrown(thrown.Name)), ("ammo", thrown.Ammo), ("damage", thrown.Damage));

    /// <summary>What an implement on the stall does, and whether it has to be taught first.</summary>
    public static string ThrownTerms(ThrownOffer offer)
    {
        ThrownWeapon thrown = offer.Thrown;
        return (offer.ClassGated ? ArmouryText.ThrownTermsWasted : ArmouryText.ThrownTerms).With(
            ("thrown", Names.Thrown(thrown.Name)),
            ("ammo", thrown.Ammo),
            ("damage", thrown.Damage),
            ("range", thrown.Range));
    }

    /// <summary>What a purchase at the throwing stall came to, with what it took the place of.</summary>
    /// <param name="thrown">The core's name of what was bought.</param>
    /// <param name="price">What it cost.</param>
    /// <param name="had">The core's name of what he carried before; <c>null</c> or empty for nothing.</param>
    public static string ThrownBought(string thrown, int price, string? had)
    {
        (string, object?) bought = ("thrown", Names.Thrown(thrown));
        return string.IsNullOrEmpty(had)
            ? ArmouryText.ThrownBought.With(bought, ("price", price))
            : ArmouryText.ThrownReplaced.With(bought, ("price", price), ("had", Names.Thrown(had)));
    }
}
