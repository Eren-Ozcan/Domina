using System.Diagnostics;
using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Game.Bed;

/// <summary>
/// A fighter at the sim's door with its fights timed (<c>--sim ... --profile</c>).
/// </summary>
/// <remarks>
/// What the campaign spends outside the fights — the days, the market, the roster — is the wall clock less
/// <see cref="FightCosts.Fight"/>, so a campaign's price on the engine splits into the part the fight can
/// change and the part it cannot.
/// </remarks>
internal sealed class TimedFightRunner(IFightRunner inner, FightCosts costs) : IFightRunner
{
    public BattleResult Fight(BattleSetup setup, IRandomSource random)
    {
        long started = Stopwatch.GetTimestamp();
        BattleResult result = inner.Fight(setup, random);
        FightCosts.Add(ref costs.Fight, started);
        return result;
    }
}
