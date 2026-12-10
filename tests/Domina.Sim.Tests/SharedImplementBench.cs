namespace Domina.Sim.Tests;

/// <summary>
/// The test classes that put a sweep on the implement bench, or build their weapons off it.
/// </summary>
/// <remarks>
/// The bench is static: one sweep a process, which is what a run of the sim is. xunit runs test classes side
/// by side in one process, so a class that runs the command line clears the sweep another has just set
/// between its setting and its reading. Classes in one collection do not run at the same time.
/// </remarks>
[CollectionDefinition(Name)]
public sealed class SharedImplementBench
{
    public const string Name = "Implement bench";
}
