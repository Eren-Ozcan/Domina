using System.Diagnostics;
using Domina.Core.Combat;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Sim;

// host <core|engine|engine-none> [--time] <the sim's arguments>
// "engine" is the runner the game hands in; "engine-none" is the same fight with the five fixes off.
using (Process self = Process.GetCurrentProcess())
{
    self.PriorityClass = ProcessPriorityClass.BelowNormal; // the machine is shared
}

if (args.Length < 1)
{
    Console.Error.WriteLine("host <core|engine|engine-none> [--time] <sim args>");
    return 2;
}

IFightRunner runner = args[0] switch
{
    "core" => CoreFightRunner.Instance,
    "engine" => EngineFightRunner.Instance,
    "engine-none" => new NoFixes(),
    _ => throw new ArgumentException(args[0]),
};

bool time = args.Length > 1 && args[1] == "--time";
string[] rest = args[(time ? 2 : 1)..];
if (!time)
{
    return SimCli.Run(rest, Console.Out, Console.Error, runner);
}

Timed timed = new(runner);
using Process me = Process.GetCurrentProcess();
TimeSpan cpu0 = me.TotalProcessorTime;
long started = Stopwatch.GetTimestamp();
int code = SimCli.Run(rest, Console.Out, Console.Error, timed);
double wall = Stopwatch.GetElapsedTime(started).TotalSeconds;
me.Refresh();
double cpu = (me.TotalProcessorTime - cpu0).TotalSeconds;
double fights = timed.Ticks / (double)Stopwatch.Frequency;
Console.WriteLine(FormattableString.Invariant(
    $"TIMING runner={args[0]} wall={wall:F2} cpu={cpu:F2} fights={timed.Count} infights={fights:F2} us_per_fight={fights * 1e6 / Math.Max(1, timed.Count):F1} gc0={GC.CollectionCount(0)} alloc_mb={GC.GetTotalAllocatedBytes() / 1e6:F0}"));
return code;

internal sealed class NoFixes : IFightRunner
{
    public BattleResult Fight(BattleSetup setup, IRandomSource random) =>
        new EngineFight(setup, random, EngineFightRunner.GroundFor(setup.Tuning), ResolverFixes.None).Run();
}

internal sealed class Timed(IFightRunner inner) : IFightRunner
{
    public long Ticks;
    public long Count;

    public BattleResult Fight(BattleSetup setup, IRandomSource random)
    {
        long s = Stopwatch.GetTimestamp();
        BattleResult r = inner.Fight(setup, random);
        Interlocked.Add(ref Ticks, Stopwatch.GetTimestamp() - s);
        Interlocked.Increment(ref Count);
        return r;
    }
}
