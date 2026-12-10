using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// The resolver this project tests, behind the <see cref="IFightRunner"/> door, for the dojo tests that
/// send a party out instead of building the fight themselves.
/// </summary>
/// <remarks>
/// <c>tests/Domina.Game.Tests</c> compiles this same file with <c>Battle</c> meaning the engine's fight, so
/// there it runs that one. A test that leaves the runner out gets the core's default in both projects.
/// </remarks>
internal sealed class RunnerUnderTest : IFightRunner
{
    public static RunnerUnderTest Instance { get; } = new();

    public BattleResult Fight(BattleSetup setup, IRandomSource random) => new Battle(setup, random).Run();
}
