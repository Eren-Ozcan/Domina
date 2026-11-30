using Domina.Core.Combat;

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
/// each slice takes a piece of that state with the decision it serves. Moved so far: his nerve (slice 1), his armour's wear (slice 2) and the poison in his blood (slice 3).
/// </para>
/// </remarks>
internal sealed class Fighter
{
    public Fighter(Combatant core, int body, CombatTuning tuning)
    {
        Core = core;
        Body = body;
        Nerve = new Nerve(tuning);
        Armour = new Armour(core.Warrior, tuning);
        Poison = new Poison(tuning);
    }

    /// <summary>The fighter state the slices have not taken yet.</summary>
    public Combatant Core { get; }

    /// <summary>His body on the server, in the battle's order (<see cref="GodotArenaSpace"/>).</summary>
    public int Body { get; }

    /// <summary>Whether he breaks and leaves the field on his own (slice 1).</summary>
    public Nerve Nerve { get; }

    /// <summary>What covers him and how it wears (slice 2).</summary>
    public Armour Armour { get; }

    /// <summary>The poison in his blood (slice 3).</summary>
    public Poison Poison { get; }
}
