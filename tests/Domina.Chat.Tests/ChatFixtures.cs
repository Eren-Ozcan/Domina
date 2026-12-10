using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>A clock the test moves by hand.</summary>
internal sealed class ManualClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>An artificial crowd that always says the same and remembers whether it was asked.</summary>
internal sealed class StubCrowd(bool pardon) : ISeppukuFallback
{
    public int Asked { get; private set; }

    public bool ShouldPardon(double honor, double willpower, IRandomSource rng)
    {
        Asked++;
        return pardon;
    }
}

internal static class Men
{
    public static Warrior Of(int id, double honor) =>
        new(new WarriorId(id), $"Man{id}", WarriorStats.Recruit()) { Honor = honor };
}
