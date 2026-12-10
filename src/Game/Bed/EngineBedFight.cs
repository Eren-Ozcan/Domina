using Domina.Core.Combat;
using Domina.Core.Rng;
using Domina.Game.Combat;

namespace Domina.Game.Bed;

/// <summary>The engine's fight on the bed: <see cref="EngineFight"/> on the ground the bed chose (Phase C).</summary>
/// <remarks>
/// It is fingerprinted exactly as <see cref="BattleBedFight"/> is, so a slice that moves nothing measurable
/// reads the same digest as the engine-free resolver on the same space (<c>--fighter space</c>) — with the
/// resolver's bugs left in (<c>--fixes none</c>).
/// </remarks>
internal sealed class EngineBedFight(BattleSetup setup, IArenaSpace space, ResolverFixes fixes) : IBedFight
{
    private EngineFight? _fight;

    public bool Finished => _fight?.IsFinished ?? true;

    public void Reset(ulong seed) => _fight = new EngineFight(setup, new SeededRandom(seed), space, fixes);

    public void Step() => _fight!.Step();

    public FightRecord Record(ulong seed) => BattleBedFight.Fingerprint(_fight!.Result!, seed);
}
