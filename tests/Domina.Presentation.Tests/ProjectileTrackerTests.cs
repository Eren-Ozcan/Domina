using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>What was thrown goes into its man or past him: the picture has to say which.</summary>
public class ProjectileTrackerTests
{
    private static readonly WarriorId Archer = new(1);
    private static readonly WarriorId Target = new(101);

    private static ProjectileLaunched Shot(double at, double flight = 0.5) =>
        new(at, Archer, Target, "Yumi", new ArenaPoint(0, 0), new ArenaPoint(100, 0), flight);

    [Fact]
    public void OneThatHitIsGoneWhenItArrives()
    {
        ProjectileTracker air = new();
        air.Advance([Shot(0), new ProjectileHit(0.5, Archer, Target, 10, 90)], 0.5);

        Assert.Empty(air.InFlight);
        Assert.Empty(air.Spent);
    }

    [Fact]
    public void OneThatMissedFliesOnAndStays()
    {
        ProjectileTracker air = new();
        List<BattleEvent> events = [Shot(0), new ProjectileMissed(0.5, Archer, Target)];
        air.Advance(events, 0.5);
        air.Advance(events, 10);

        Assert.Empty(air.InFlight);
        Assert.Equal(10, Assert.Single(air.Spent).Beyond, 6);
    }

    /// <summary>The picture can be a step ahead of the fight; it waits rather than guess.</summary>
    [Fact]
    public void OneThatArrivedBeforeTheWordWaitsForIt()
    {
        ProjectileTracker air = new();
        List<BattleEvent> events = [Shot(0)];
        air.Advance(events, 0.55);
        Assert.Single(air.InFlight);

        events.Add(new ProjectileMissed(0.6, Archer, Target));
        air.Advance(events, 0.05);
        Assert.Single(air.Spent);
    }

    [Fact]
    public void OneNobodySpeaksOfIsNotHeldForEver()
    {
        ProjectileTracker air = new();
        air.Advance([Shot(0)], 1);

        Assert.Empty(air.InFlight);
        Assert.Empty(air.Spent);
    }

    [Fact]
    public void WordIsAboutTheOldestShotBetweenTheTwo()
    {
        ProjectileTracker air = new();
        List<BattleEvent> events = [Shot(0), Shot(0.4)];
        air.Advance(events, 0.45);
        events.Add(new ProjectileMissed(0.5, Archer, Target));
        air.Advance(events, 0.01);

        Assert.Equal([MissileFate.Missed, MissileFate.Flying], air.InFlight.Select(one => one.Fate));
    }
}
