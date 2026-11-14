using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// The fight on the engine's ground behind the <see cref="IFightRunner"/> door: <see cref="EngineFight"/>,
/// or <see cref="Battle"/> with its steps carried out on Godot's physics server.
/// </summary>
/// <remarks>
/// <para>
/// The second runner the door was cut for (docs/PLAN-ENGINE-RESOLUTION.md, Phase B). Whoever asks for a
/// fight at the door — the sim's duel bed, a campaign — gets the same <see cref="Battle"/> as from
/// <see cref="CoreFightRunner"/>, only standing on <see cref="GodotArenaSpace"/> instead of its own
/// kinematics. One space carries every fight, and every fight gets a fresh physics space inside it, so a
/// fight is a function of its seed alone.
/// </para>
/// <para>
/// Phase C puts <see cref="EngineFight"/> behind the same door (<paramref name="engineFight"/>); the
/// engine-free resolver on the same space stays available beside it as the fighter each slice is read
/// against fight for fight.
/// </para>
/// <para>
/// It holds server objects, so it is disposed, and it answers one caller at a time on the thread that
/// owns the physics server.
/// </para>
/// </remarks>
/// <param name="motion">How the space carries out a step.</param>
/// <param name="engineFight">The engine's fight (Phase C); otherwise the engine-free resolver (Phase B).</param>
internal sealed class GodotFightRunner(ArenaMotion motion = ArenaMotion.Contact, bool engineFight = true) : IFightRunner, IDisposable
{
    private readonly GodotArenaSpace _space = new(CombatTuning.Default, motion);

    /// <summary>Fights fought.</summary>
    public long Fights { get; private set; }

    /// <summary>Every call into the engine over every fight (Phase C's speed gate).</summary>
    public EngineCalls Calls => _space.Calls;

    /// <summary>The bed's profile of the space's set-up and steps (<c>--profile</c>); null when off.</summary>
    internal Bed.FightCosts? Costs
    {
        get => _space.Costs;
        set => _space.Costs = value;
    }

    public BattleResult Fight(BattleSetup setup, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(setup);

        _space.Fit(setup.Tuning);
        Fights++;
        return engineFight
            ? new EngineFight(setup, random, _space).Run()
            : new Battle(setup, random, _space).Run();
    }

    public void Dispose() => _space.Dispose();
}
