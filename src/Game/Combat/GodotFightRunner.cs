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
/// steps on the core's slide in C# unless the bed asks for the server (<paramref name="ground"/>); the
/// engine-free resolver on the server's space stays available beside it as the fighter each slice is read
/// against fight for fight. One server space carries every fight that uses it, and every fight gets a
/// fresh physics space inside it, so a fight is a function of its seed alone.
/// </para>
/// <para>
/// It holds server objects, so it is disposed, and it answers one caller at a time on the thread that
/// owns the physics server.
/// </para>
/// </remarks>
/// <param name="motion">How the server's space carries out a step.</param>
/// <param name="engineFight">The engine's fight (Phase C); otherwise the engine-free resolver on the server (Phase B).</param>
/// <param name="ground">Where the engine's fight takes its steps; the resolver of Phase B is always on the server.</param>
internal sealed class GodotFightRunner(
    ArenaMotion motion = ArenaMotion.Contact,
    bool engineFight = true,
    EngineGround ground = EngineGround.Slide) : IFightRunner, IDisposable
{
    private readonly GodotArenaSpace _space = new(CombatTuning.Default, motion);
    private SlideArenaSpace? _slide;
    private CombatTuning? _slideTuning;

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
            return new EngineFight(setup, random, _space).Run();
        }

        // The slide reads its tuning once; a fight on other tuning gets a ground of its own.
        if (_slide is null || !ReferenceEquals(_slideTuning, setup.Tuning))
        {
            _slide = new SlideArenaSpace(setup.Tuning);
            _slideTuning = setup.Tuning;
        }

        return new EngineFight(setup, random, _slide).Run();
    }

    public void Dispose() => _space.Dispose();
}
