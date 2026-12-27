using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>How loudly a line of the fight's report reads.</summary>
public enum FightVoice
{
    /// <summary>The field itself: a weapon dropped, a man picking one up, a blow the other side met on its guard.</summary>
    Quiet,

    /// <summary>Something that changed the fight: a kill, a man yielding, the fight ending.</summary>
    Plain,

    /// <summary>Something that happened to one of ours: a wound, a limb, a death.</summary>
    Ours,
}

/// <summary>One line of the stream the fight emits.</summary>
/// <param name="Text">The sentence, as it is printed.</param>
/// <param name="Voice">How it is printed.</param>
/// <param name="Fold">
/// How it reads when it happens again and again; <c>null</c> for a line that is always told on its own.
/// </param>
public readonly record struct FightLine(string Text, FightVoice Voice, FightFold? Fold = null)
{
    /// <summary>Has the dojo lost something it will not have back in this fight: a man, a limb, a weapon, a plate?</summary>
    public bool Lost { get; init; }
}

/// <summary>A sentence with a hole for a count: two lines with the same one are the same news.</summary>
/// <param name="Before">What stands before the count.</param>
/// <param name="After">What stands after it.</param>
public readonly record struct FightFold(string Before, string After);

/// <summary>
/// Turns the fight's event stream into the sentences the screen prints under "what is happening".
/// </summary>
/// <remarks>
/// <para>
/// The simulation emits events, not prose — <see cref="BattleLog"/> writes the same stream as JSON for
/// a bug report. What the player reads beside the fight is this: a handful of the events, said in
/// English, with the names of the men in them.
/// </para>
/// <para>
/// Not every event is told. A fight of two minutes emits hundreds, and a report that prints all of them
/// is a report nobody reads — the ones kept are the ones that change what the player is looking at:
/// a landing blow, a blow met on the guard, a limb, a death, a man yielding or pulling out, a weapon lost or found.
/// </para>
/// <para>
/// It takes the names rather than the roster so that the enemy side, which has no roster, can be told
/// by whatever the fight calls it (CLAUDE.md → architecture rule: no engine, no dojo).
/// </para>
/// </remarks>
public static class FightLog
{
    /// <summary>Says what one event is, or nothing at all when it is not worth a line.</summary>
    /// <param name="happening">The event.</param>
    /// <param name="names">What each man is called.</param>
    /// <param name="ours">Which men are the dojo's.</param>
    /// <param name="sideYielded">
    /// Did our side end the fight by yielding (<see cref="BattleResult.PlayerYielded"/>)? The closing event
    /// carries the outcome alone, and that files a yield as a withdrawal.
    /// </param>
    public static FightLine? Tell(
        BattleEvent happening,
        IReadOnlyDictionary<WarriorId, string> names,
        IReadOnlySet<WarriorId> ours,
        bool sideYielded = false)
    {
        ArgumentNullException.ThrowIfNull(happening);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(ours);

        // Only the other side is named by the core; a man of ours is called what the player calls him.
        string Name(WarriorId id) => !names.TryGetValue(id, out string? found) ? FightText.SomeMan.ToString()
            : ours.Contains(id) ? found
            : Names.Enemy(found);
        FightVoice Voice(WarriorId hurt) => ours.Contains(hurt) ? FightVoice.Ours : FightVoice.Plain;

        return happening switch
        {
            WarriorDied died => new FightLine(
                (died.Cause == DeathCause.GrievousBlow ? FightText.CutDown : FightText.Killed)
                    .With(("name", Name(died.Warrior))),
                Voice(died.Warrior))
            { Lost = ours.Contains(died.Warrior) },

            WarriorDismembered lost => new FightLine(
                Loses(lost.Part).With(("name", Name(lost.Warrior))),
                Voice(lost.Warrior))
            { Lost = ours.Contains(lost.Warrior) },

            WarriorYielded yielded => new FightLine(
                FightText.Yields.With(("name", Name(yielded.Warrior))),
                Voice(yielded.Warrior))
            { Lost = ours.Contains(yielded.Warrior) },

            // Said before he leaves or yields: nobody gave that order, and the player must not read it as his own.
            WarriorPanicked broken => new FightLine(
                FightText.NerveBreaks.With(("name", Name(broken.Warrior))),
                Voice(broken.Warrior)),

            RetreatStarted leaving => new FightLine(
                FightText.ComingOff.With(("name", Name(leaving.Warrior))),
                Voice(leaving.Warrior)),

            RetreatBuffered held => new FightLine(
                FightText.MidStrike.With(("name", Name(held.Warrior))),
                Voice(held.Warrior)),

            WarriorStunned stunned => new FightLine(
                FightText.Stuns.With(("attacker", Name(stunned.Attacker)), ("name", Name(stunned.Defender))),
                Voice(stunned.Defender)),

            WeaponDropped dropped => new FightLine(
                dropped.Disarmer is WarriorId taker
                    ? FightText.StruckFromHands.With(
                        ("taker", Name(taker)),
                        ("weapon", Names.Weapon(dropped.Weapon)),
                        ("name", Name(dropped.Warrior)))
                    : FightText.LosesWeapon.With(
                        ("name", Name(dropped.Warrior)), ("weapon", Names.Weapon(dropped.Weapon))),
                Voice(dropped.Warrior))
            { Lost = ours.Contains(dropped.Warrior) },

            WeaponPickedUp found => new FightLine(
                FightText.TakesUp.With(("name", Name(found.Warrior)), ("weapon", Names.Weapon(found.Weapon))),
                FightVoice.Quiet),

            ArmorDestroyed broken => new FightLine(
                FightText.GivesWay.With(("name", Name(broken.Warrior)), ("piece", Names.Piece(broken.Piece))),
                Voice(broken.Warrior))
            { Lost = ours.Contains(broken.Warrior) },

            AttackLanded landed when landed.DefenderHealthRemaining <= 0 => null,

            AttackLanded landed when ours.Contains(landed.Defender) => new FightLine(
                FightText.TakesBlow.With(("name", Name(landed.Defender))),
                FightVoice.Ours,
                Folded(FightText.TakesBlows, Name(landed.Defender))),

            // Told for both sides: a guard on the other side is why a blow of ours did little. The event does not
            // carry the health left, so a blow that kills through the guard is told too, and the death after it.
            AttackBlocked blocked => new FightLine(
                FightText.BlocksBlow.With(("name", Name(blocked.Defender))),
                ours.Contains(blocked.Defender) ? FightVoice.Ours : FightVoice.Quiet,
                Folded(FightText.BlocksBlows, Name(blocked.Defender))),

            ProjectileHit hit when ours.Contains(hit.Defender) => new FightLine(
                FightText.HitAtDistance.With(("name", Name(hit.Defender))),
                FightVoice.Ours,
                Folded(FightText.HitAtDistanceTimes, Name(hit.Defender))),

            BattleEnded ended => new FightLine(Ending(ended.Outcome, sideYielded), FightVoice.Plain),

            _ => null,
        };
    }

    /// <summary>The counting sentence, cut where the count goes, wherever its language puts that.</summary>
    private static FightFold Folded(Phrase counting, string name)
    {
        const string Hole = "\u0001";
        string said = counting.With(("name", name), ("count", Hole));
        int at = said.IndexOf(Hole, StringComparison.Ordinal);
        return new FightFold(said[..at], said[(at + Hole.Length)..]);
    }

    /// <summary>The end of it, in the words the aftermath will use again.</summary>
    private static string Ending(BattleOutcome outcome, bool yielded) => (outcome switch
    {
        BattleOutcome.PlayerWithdrawal when yielded => FightText.WeYielded,
        BattleOutcome.PlayerVictory => FightText.FieldIsYours,
        BattleOutcome.PlayerWipe => FightText.NobodyStanding,
        BattleOutcome.PlayerWithdrawal => FightText.MenOffField,
        BattleOutcome.Stalled => FightText.Unresolved,
        _ => FightText.Over,
    }).ToString();

    /// <summary>A limb gone, named the way the aftermath names it.</summary>
    private static Phrase Loses(BodyPart part) => part switch
    {
        BodyPart.SwordArm => FightText.LosesSwordArm,
        BodyPart.OffArm => FightText.LosesOffArm,
        BodyPart.RightLeg => FightText.LosesRightLeg,
        BodyPart.LeftLeg => FightText.LosesLeftLeg,
        BodyPart.Eye => FightText.LosesEye,
        _ => FightText.LosesLimb,
    };
}
