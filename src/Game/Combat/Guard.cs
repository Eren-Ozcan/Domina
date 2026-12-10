using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's guard in the engine's fight: whether he takes the block stance, the rhythm that stops him holding
/// it, and what the stance takes off a blow it meets.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 4 (docs/engine-bed/2026-12-phase-c-4-blocking/): the block of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/> and in the resolver's loop, moved onto the man who raises
/// it. What he reads to raise it — an enemy's sword gathered inside the longer of the two reaches — stays the
/// fight's to read: it is the threat-range read the slice order names, the one later handed to the engine.
/// The stance itself (<see cref="CombatState.Blocking"/>) stays in the fighter's one state machine, and his
/// stamina is not a slice of its own yet, so the fight carries out the cost this class prices.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4 and §5): with a swing incoming, the die is
/// his Defence out of 100 times <see cref="CombatTuning.MaxBlockChance"/>; a man who blocked on his last
/// decision does not block on this one; a blow met by the stance loses
/// <see cref="CombatTuning.BlockDamageReduction"/> times his weapon's block factor, and only its shares of
/// dismemberment and stun go through.
/// </para>
/// </remarks>
internal sealed class Guard(CombatTuning tuning)
{
    /// <summary>
    /// His last decision step was a block stance — he cannot block again on this one.
    /// </summary>
    /// <remarks>
    /// A block is a stance, not a shell: rolled again at every step, high Defence would block back to back and
    /// never strike. The rule binds the stance to a rhythm — meet the blow, then answer it. It is cleared only
    /// when he starts a strike, as the core clears it.
    /// </remarks>
    private bool _raisedLast;

    /// <summary>How many blows he met with a block.</summary>
    public int BlocksPerformed { get; private set; }

    /// <summary>The stamina a blow met by the stance costs him.</summary>
    public double StaminaCost => tuning.BlockStaminaCost;

    /// <summary>
    /// May he take the stance at this decision step? Not while he wants to pull out — the key is an order to
    /// leave — and not right after the last one.
    /// </summary>
    public bool MayRaise(bool retreatRequested) => !retreatRequested && !_raisedLast;

    /// <summary>
    /// Rolls whether he takes the stance against a swing he has read coming; the die is his identity's.
    /// </summary>
    /// <param name="stats">His effective stats; Defence is read off them.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Rises(WarriorStats stats, IRandomSource random) =>
        random.Chance(Math.Clamp(stats.Defense / 100.0, 0, 1) * tuning.MaxBlockChance);

    /// <summary>He takes the stance: the rhythm forbids another on his next decision.</summary>
    public void Raise() => _raisedLast = true;

    /// <summary>He starts a strike instead: the rhythm is reset.</summary>
    public void Strike() => _raisedLast = false;

    /// <summary>
    /// Meets a blow with the stance: the damage loses what his weapon holds, dismemberment and stun keep only
    /// their shares, and the block is counted. The stamina it costs is the fight's to take
    /// (<see cref="StaminaCost"/>).
    /// </summary>
    /// <param name="weapon">The weapon in his hand at the moment of the blow.</param>
    /// <param name="raw">The blow's damage before armour.</param>
    /// <param name="dismemberment">The blow's dismemberment factor.</param>
    /// <param name="stun">The blow's stun factor.</param>
    /// <param name="shoulders">
    /// The shoulder plates he meets it behind, 1 for a whole pair (<see cref="Armour.Shoulders"/>); they carry
    /// damage only (<see cref="CombatTuning.ShoulderBlockBonus"/>). 0 outside the balance trial.
    /// </param>
    public void Meet(Weapon weapon, ref double raw, ref double dismemberment, ref double stun, double shoulders = 0)
    {
        double quality = tuning.BlockDamageReduction * weapon.BlockFactor * (1 + (shoulders * tuning.ShoulderBlockBonus));

        raw *= 1 - Math.Clamp(quality, 0, 1);
        dismemberment *= tuning.BlockDismembermentShare;
        stun *= tuning.BlockStunShare;

        BlocksPerformed++;
    }
}
