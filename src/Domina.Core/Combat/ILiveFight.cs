using System.Diagnostics.CodeAnalysis;

namespace Domina.Core.Combat;

/// <summary>
/// A fight that is being watched: stepped a tick at a time, read between the steps, and open to the one key
/// the player has.
/// </summary>
/// <remarks>
/// <para>
/// The other half of <see cref="IFightRunner"/>. That door is for a fight nobody watches and answers when it
/// is over; the arena and its HUD need the fight while it runs, and this is all of it they need. They name
/// this and not a resolver, so the resolver behind it can change without either of them changing
/// (docs/PLAN-ENGINE-RESOLUTION.md, Open Decision #13).
/// </para>
/// <para>
/// <b>Watching changes nothing.</b> The same setup and seed, stepped here with no press, end as the same fight
/// asked for through the runner; with presses, they end as the runner's fight on a
/// <see cref="ScriptedRetreat"/> of <see cref="BattleResult.RetreatPresses"/>.
/// </para>
/// </remarks>
public interface ILiveFight
{
    /// <summary>The seconds the fight has run.</summary>
    double ElapsedSeconds { get; }

    bool IsFinished { get; }

    /// <summary>Filled in when the fight ends.</summary>
    BattleResult? Result { get; }

    /// <summary>The event stream so far; empty if <see cref="BattleSetup.CollectEvents"/> is off.</summary>
    IReadOnlyList<BattleEvent> Events { get; }

    /// <summary>True once first blood is drawn — that is, once <see cref="CommandRetreat"/> is accepted.</summary>
    bool ContactMade { get; }

    /// <summary>How many times in a row the key was pressed before contact.</summary>
    int RefusedRetreatPresses { get; }

    /// <summary>Every man as he stands now, in the battle's order: the player's side first.</summary>
    IReadOnlyList<CombatantSnapshot> Snapshots();

    /// <summary>The player's "pull out" key — it pulls the whole team (docs/GDD.md §5).</summary>
    /// <returns>True if at least one warrior accepted the command.</returns>
    bool CommandRetreat();

    /// <summary>Advances one tick.</summary>
    /// <returns>True if the fight continues, false if it has ended.</returns>
    [SuppressMessage("Naming", "CA1716", Justification = "Step is a keyword of Visual Basic only, and it is what both resolvers call it.")]
    bool Step();
}
