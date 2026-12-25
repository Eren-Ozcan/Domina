using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>What is heard in a fight. The name, in small letters, is the name of its file.</summary>
public enum SoundCue
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>A weapon through the air that found nobody.</summary>
    Swing,

    /// <summary>The same, of a weapon that takes both hands.</summary>
    HeavySwing,

    /// <summary>An edge into cloth and what is under it.</summary>
    Cut,

    /// <summary>Wood, iron or a fist on a body.</summary>
    Blunt,

    /// <summary>Anything on lacquered plate.</summary>
    Plate,

    /// <summary>Weapon on weapon.</summary>
    Clash,

    /// <summary>A bow let go.</summary>
    Bow,

    /// <summary>A star or a spear leaving the hand.</summary>
    Throw,

    /// <summary>An arrow, a star or a spear going in.</summary>
    Pierce,

    /// <summary>A limb coming away.</summary>
    Sever,

    /// <summary>A man who was hurt badly.</summary>
    Grunt,

    /// <summary>A body on the dirt.</summary>
    Fall,

    /// <summary>A weapon on the dirt.</summary>
    Drop,

    /// <summary>Feet, when a man runs in.</summary>
    Run,

    /// <summary>The drum that opens the fight and closes it.</summary>
    Drum,
}

/// <summary>What a blow throws up where it lands.</summary>
public enum HitMark
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Blood, away from the man who struck.</summary>
    Blood,

    /// <summary>Sparks, off iron.</summary>
    Sparks,

    /// <summary>Dust, off cloth or off the ground.</summary>
    Dust,

    /// <summary>Pieces of a plate that broke.</summary>
    Splinters,
}

/// <summary>One thing to be heard, seen, or both.</summary>
/// <param name="At">Whose body it happens at; <c>null</c> for what belongs to the whole field.</param>
/// <param name="From">Who did it, when somebody did: it says which way the blow went.</param>
/// <param name="Strength">How much of it there is, 0-1.</param>
/// <param name="Delay">Seconds after its event: a dead man takes a moment to reach the ground.</param>
public readonly record struct FightCue(
    SoundCue Sound,
    HitMark Mark,
    WarriorId? At = null,
    WarriorId? From = null,
    double Strength = 1,
    double Delay = 0);

/// <summary>
/// Translates the event stream into what is heard and what flies off a blow.
/// </summary>
/// <remarks>
/// The same pattern as <see cref="ReactionReader"/>. The fight does not say which region a blow found, so a man in a
/// plated cuirass is struck on plate until the cuirass breaks: drawing and sound only, the fight never reads it back.
/// </remarks>
/// <param name="held">What a man has in his hand now.</param>
/// <param name="plated">Whether his body is under plate now.</param>
public sealed class FightCueReader(Func<WarriorId, ItemArtKind> held, Func<WarriorId, bool> plated)
{
    /// <summary>The damage that is as loud as a blow gets.</summary>
    private const double Full = 30;

    /// <summary>The least a blow is, so that a scratch is still seen.</summary>
    private const double Least = 0.3;

    /// <summary>From here on a man is heard as well as the blow.</summary>
    private const double Hurts = 0.6;

    /// <summary>How long a dead man takes to reach the ground.</summary>
    private const double ToTheGround = DeathPoses.Down;

    private readonly List<FightCue> _buffer = [];

    /// <summary>The number of events read so far.</summary>
    public int Consumed { get; private set; }

    /// <summary>The cues of the events produced since the last call. The list is reused on the next one.</summary>
    public IReadOnlyList<FightCue> Drain(IReadOnlyList<BattleEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        _buffer.Clear();

        for (; Consumed < events.Count; Consumed++)
        {
            Translate(events[Consumed]);
        }

        return _buffer;
    }

    /// <summary>Does it strike with its weight and not with an edge?</summary>
    public static bool IsBlunt(ItemArtKind weapon) =>
        weapon is ItemArtKind.Tetsubo or ItemArtKind.Jitte or ItemArtKind.Sai or ItemArtKind.Fists or ItemArtKind.None;

    private static bool IsHeavy(ItemArtKind weapon) =>
        weapon is ItemArtKind.Tetsubo or ItemArtKind.Nodachi or ItemArtKind.Yari;

    private static double StrengthOf(double damage) => Math.Clamp(damage / Full, Least, 1);

    private void Translate(BattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case BattleStarted or BattleEnded:
                _buffer.Add(new FightCue(SoundCue.Drum, HitMark.None));
                break;

            case AttackMissed missed:
                Swing(missed.Attacker);
                break;

            case AttackDodged dodged:
                Swing(dodged.Attacker);
                break;

            case AttackLanded landed:
                Land(landed.Attacker, landed.Defender, landed.Damage, IsBlunt(held(landed.Attacker)) ? SoundCue.Blunt : SoundCue.Cut);
                break;

            case ProjectileHit hit:
                Land(hit.Attacker, hit.Defender, hit.Damage, SoundCue.Pierce);
                break;

            case AttackBlocked blocked:
                Clash(blocked.Attacker, blocked.Defender, StrengthOf(blocked.Damage));
                break;

            case AttackCaught caught:
                Clash(caught.Attacker, caught.Defender, Hurts);
                break;

            case ArmorDestroyed broken:
                _buffer.Add(new FightCue(SoundCue.Plate, HitMark.Splinters, broken.Warrior));
                break;

            case WarriorDismembered lost:
                _buffer.Add(new FightCue(SoundCue.Sever, HitMark.Blood, lost.Warrior));
                _buffer.Add(new FightCue(SoundCue.Grunt, HitMark.None, lost.Warrior, Delay: 0.1));
                break;

            case WeaponDropped dropped:
                _buffer.Add(new FightCue(SoundCue.Drop, HitMark.None, dropped.Warrior, Delay: 0.2));
                break;

            case ProjectileLaunched launched:
                ItemArtKind sent = ItemArtKinds.OfWeapon(launched.Weapon);
                _buffer.Add(new FightCue(
                    sent == ItemArtKind.Yumi ? SoundCue.Bow : SoundCue.Throw, HitMark.None, launched.Attacker));
                break;

            case ChargeLaunched charge:
                _buffer.Add(new FightCue(SoundCue.Run, HitMark.None, charge.Warrior));
                break;

            case WarriorDied died:
                _buffer.Add(new FightCue(SoundCue.Fall, HitMark.Dust, died.Warrior, Delay: ToTheGround));
                break;

            default:
                break;
        }
    }

    private void Swing(WarriorId attacker) => _buffer.Add(new FightCue(
        IsHeavy(held(attacker)) ? SoundCue.HeavySwing : SoundCue.Swing, HitMark.None, attacker));

    private void Clash(WarriorId attacker, WarriorId defender, double strength) =>
        _buffer.Add(new FightCue(SoundCue.Clash, HitMark.Sparks, defender, attacker, strength));

    private void Land(WarriorId attacker, WarriorId defender, double damage, SoundCue bare)
    {
        double strength = StrengthOf(damage);
        bool plate = plated(defender);
        HitMark mark = plate ? HitMark.Sparks : bare == SoundCue.Blunt ? HitMark.Dust : HitMark.Blood;

        _buffer.Add(new FightCue(plate ? SoundCue.Plate : bare, mark, defender, attacker, strength));

        if (strength >= Hurts)
        {
            // What gets through plate that hard is still a wound.
            _buffer.Add(new FightCue(SoundCue.Grunt, plate ? HitMark.Blood : HitMark.None, defender, attacker, Least, 0.08));
        }
    }
}
