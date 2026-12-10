using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Game.Combat;

/// <summary>
/// A man in the engine's fight: his body on the server and the decisions Phase C has moved onto him.
/// </summary>
/// <remarks>
/// <para>
/// Phase C (docs/PLAN-ENGINE-RESOLUTION.md) moves the fight's decisions out of the resolver's one loop and
/// onto the man who takes them, slice by slice; this is where they land. Phase F gives him the clip the
/// blow lands on, and the picture draws him, so the fight and its picture end in one structure — the
/// fourth of the user's reasons for the move.
/// </para>
/// <para>
/// What has not moved yet he still reads off <see cref="Core"/>, the engine-free resolver's fighter state;
/// each slice takes a piece of that state with the decision it serves. Moved so far: his nerve (slice 1), his armour's wear (slice 2), the poison in his blood (slice 3), his guard (slice 4), his dodge and his catching (slice 5), the weapon in his hand (slice 6), his strikes and his throws (slice 7), his charge (slice 8), and the choice of whom to go for (slice 9).
/// </para>
/// </remarks>
internal sealed class Fighter
{
    public Fighter(
        Combatant core, int body, CombatTuning tuning, FieldRules field, TrialRules trial = TrialRules.None)
    {
        Core = core;
        Body = body;
        Losses = new Losses(core.Stats, core.Warrior.Disabilities, trial);
        Nerve = new Nerve(tuning);
        Armour = new Armour(core.Warrior, tuning);
        Poison = new Poison(tuning);
        Guard = new Guard(tuning);
        Dodge = new Dodge(tuning);
        Catching = new Catching(tuning);
        Disarming = new Disarming(core.Warrior, tuning);
        Striking = new Striking(core.Warrior, tuning, field);
        Throwing = new Throwing(core.Warrior, tuning, field);
        Charging = new Charging(core.Warrior, core.Team == EngineFight.PlayerTeam, tuning, field);
        Targeting = new Targeting(core.Targeting, tuning, field);
    }

    /// <summary>The fighter state the slices have not taken yet.</summary>
    public Combatant Core { get; }

    /// <summary>What his missing parts leave him with.</summary>
    public Losses Losses { get; }

    /// <summary>His body on the server, in the battle's order (<see cref="GodotArenaSpace"/>).</summary>
    public int Body { get; }

    /// <summary>Whether he breaks and leaves the field on his own (slice 1).</summary>
    public Nerve Nerve { get; }

    /// <summary>What covers him and how it wears (slice 2).</summary>
    public Armour Armour { get; }

    /// <summary>The poison in his blood (slice 3).</summary>
    public Poison Poison { get; }

    /// <summary>Whether he takes the block stance, and what it takes off a blow (slice 4).</summary>
    public Guard Guard { get; }

    /// <summary>Whether he slips a blow that would land (slice 5).</summary>
    public Dodge Dodge { get; }

    /// <summary>Whether he catches the incoming blade, and how often his own was caught (slice 5).</summary>
    public Catching Catching { get; }

    /// <summary>The weapon in his hand, whether it was knocked out, and what he picks up (slice 6).</summary>
    public Disarming Disarming { get; }

    /// <summary>His strikes, and the blows that land on him: the dice, the damage, the limbs, the counts (slice 7).</summary>
    public Striking Striking { get; }

    /// <summary>What he has left to throw, and the throw's rules (slice 7).</summary>
    public Throwing Throwing { get; }

    /// <summary>Whether he takes an opening and runs at a man, and what the run leaves him (slice 8).</summary>
    public Charging Charging { get; }

    /// <summary>Whom he goes for, and what each enemy is worth to him (slice 9).</summary>
    public Targeting Targeting { get; }
}
