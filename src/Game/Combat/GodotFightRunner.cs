using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// The fight on the engine's side of the <see cref="IFightRunner"/> door: <see cref="EngineFight"/>, or
/// <see cref="Battle"/> with its steps carried out on Godot's physics server.
/// </summary>
/// <remarks>
/// <para>
/// The second runner the door was cut for (docs/PLAN-ENGINE-RESOLUTION.md, Phase B). Whoever asks for a
/// fight at the door — the sim's duel bed, a campaign — gets the same contract as from
/// <see cref="CoreFightRunner"/>.
/// </para>
/// <para>
/// Phase C puts <see cref="EngineFight"/> behind the same door (<paramref name="engineFight"/>). It takes its
/// steps in C#, on the ground the fight's tuning names (<see cref="GroundFor"/>: the core's slide, or the old
/// push-out when a measurement asks for it), unless the bed asks for the server (<paramref name="ground"/>); the
/// engine-free resolver on the server's space stays available beside it as the fighter each slice is read
/// against fight for fight. One server space carries every fight that uses it, and every fight gets a
/// fresh physics space inside it, so a fight is a function of its seed alone.
/// </para>
/// <para>
/// This is the bed's runner. The game's own fights need no server and go through
/// <see cref="EngineFightRunner"/>.
/// </para>
/// <para>
/// It holds server objects, so it is disposed, and it answers one caller at a time on the thread that
/// owns the physics server.
/// </para>
/// </remarks>
/// <param name="motion">How the server's space carries out a step.</param>
/// <param name="engineFight">The engine's fight (Phase C); otherwise the engine-free resolver on the server (Phase B).</param>
/// <param name="ground">Where the engine's fight takes its steps; the resolver of Phase B is always on the server.</param>
/// <param name="fixes">Which of the reference resolver's bugs the engine's fight fixes — the bed's measuring switch.</param>
internal sealed class GodotFightRunner(
    ArenaMotion motion = ArenaMotion.Contact,
    bool engineFight = true,
    EngineGround ground = EngineGround.Slide,
    ResolverFixes fixes = ResolverFixes.All) : IFightRunner, IDisposable
{
    private readonly GodotArenaSpace _space = new(CombatTuning.Default, motion);
    private IArenaSpace? _ground;
    private CombatTuning? _groundTuning;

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

        Fights++;
        if (!engineFight)
        {
            _space.Fit(setup.Tuning);
            return new Battle(setup, random, _space).Run();
        }

        if (ground == EngineGround.Server)
        {
            _space.Fit(setup.Tuning);
            return new EngineFight(setup, random, _space, fixes).Run();
        }

        // The ground reads its tuning once; a fight on other tuning gets a ground of its own.
        if (_ground is null || !ReferenceEquals(_groundTuning, setup.Tuning))
        {
            _ground = GroundFor(setup.Tuning);
            _groundTuning = setup.Tuning;
        }

        return new EngineFight(setup, random, _ground, fixes).Run();
    }

    /// <summary>The C# ground a fight's tuning names, as <see cref="Battle"/> reads it.</summary>
    internal static IArenaSpace GroundFor(CombatTuning tuning) => EngineFightRunner.GroundFor(tuning);

    public void Dispose() => _space.Dispose();
}
