using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;

namespace Domina.Game.Tests;

/// <summary>
/// The engine's fight wearing the reference resolver's surface, so that the tests written against
/// <c>Battle</c> run on <see cref="EngineFight"/> from the same source.
/// </summary>
/// <remarks>
/// <para>
/// The project file links those test files and aliases <c>Battle</c> to this class; nothing in the files
/// themselves says which resolver they are on (docs/engine-bed/2026-12-phase-d-tests/). It only delegates:
/// a rule that needs code here is a rule the engine's fight does not have.
/// </para>
/// <para>
/// The one thing it decides is the ground when a test hands it none, and it takes the runner's own answer
/// (<see cref="GodotFightRunner.GroundFor"/>). Every fix is on, as in the fight that is fought.
/// </para>
/// </remarks>
internal sealed class EngineBattle(BattleSetup setup, IRandomSource rng, IArenaSpace? space = null)
{
    public const int PlayerTeam = EngineFight.PlayerTeam;
    public const int EnemyTeam = EngineFight.EnemyTeam;

    private readonly EngineFight _fight = new(setup, rng, space ?? GodotFightRunner.GroundFor(setup.Tuning));

    public double ElapsedSeconds => _fight.ElapsedSeconds;

    public bool IsFinished => _fight.IsFinished;

    public BattleResult? Result => _fight.Result;

    public IReadOnlyList<BattleEvent> Events => _fight.Events;

    public bool ContactMade => _fight.ContactMade;

    public int RefusedRetreatPresses => _fight.RefusedRetreatPresses;

    public IReadOnlyList<double> RetreatPresses => _fight.RetreatPresses;

    public IReadOnlyList<CombatantSnapshot> Snapshots() => _fight.Snapshots();

    public CombatantSnapshot SnapshotOf(WarriorId id) => _fight.SnapshotOf(id);

    public bool CommandRetreat() => _fight.CommandRetreat();

    public bool Step() => _fight.Step();

    public BattleResult Run() => _fight.Run();
}
