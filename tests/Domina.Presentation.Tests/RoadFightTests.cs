using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// A party that is out when the game closes (docs/GDD.md §10, "The gate is a one-way door"). What is protected
/// is that the fight cannot be taken back: loaded, it ends as it would have ended on screen.
/// </summary>
/// <remarks>The same on the engine's resolver, over a term and with the key pressed: <c>tests/Domina.Game.Tests</c>.</remarks>
public class RoadFightTests
{
    private static readonly IFightRunner _fighter = CoreFightRunner.Instance;

    private static DojoState Dojo(SeasonTuning? season = null, WarriorStats? stats = null)
    {
        DojoState dojo = new(seed: 12, season: season);
        dojo.SetPurse(new Resources(Gold: 5000, Food: 500, Water: 500, Medicine: 40));

        foreach (string name in new[] { "Ayame", "Kenji", "Sora", "Ren" })
        {
            dojo.Roster.Recruit(name, stats ?? WarriorStats.Recruit() with { Strength = 60 }, Weapon.Katana(), Armor.Light());
        }

        return dojo;
    }

    private static Departure Leaving(DojoState dojo, DepartureKind kind, int posted, int men) =>
        new(kind, posted, [.. dojo.Roster.Living.Take(men).Select(man => man.Id)], 77, []);

    /// <summary>Saves the dojo with the party out, loads it, and checks that both end the fight in the same dojo.</summary>
    private static void EndsAsItWouldHave(DojoState dojo, Departure leaving)
    {
        RoadFight watched = RoadFight.Of(dojo, leaving)!;
        Assert.NotNull(watched);
        dojo.Depart(watched.Departure);

        LoadResult loaded = DojoSaveFile.Load(DojoSaveFile.Write(dojo));
        Assert.Empty(loaded.Warnings);
        DojoState again = loaded.State!;
        RoadFight resumed = RoadFight.Of(again, again.Departed!)!;
        Assert.NotNull(resumed);

        Homecoming first = watched.Settle(watched.Resolve(_fighter), _fighter);
        Homecoming second = resumed.Settle(resumed.Resolve(_fighter), _fighter);

        Assert.Equal(first.Text, second.Text);
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(again));
        Assert.Null(dojo.Departed);
        Assert.Null(again.Departed);
    }

    [Fact]
    public void ABoardFightIsFoughtToItsEndOnLoad()
    {
        DojoState dojo = Dojo();
        EncounterOffer offer = dojo.Board[0];
        EndsAsItWouldHave(dojo, Leaving(dojo, DepartureKind.Board, offer.Day, offer.RequiredPartySize ?? 3));
        Assert.Equal(2, dojo.Day);
    }

    [Fact]
    public void AnOlderPostingIsNotTakenForTodays()
    {
        DojoState dojo = Dojo();
        dojo.AdvanceDay();
        EncounterOffer old = dojo.Board.Single(offer => offer.Day == 1);
        Departure leaving = Leaving(dojo, DepartureKind.Board, 1, old.RequiredPartySize ?? 3);
        Assert.Same(old.Enemies, RoadFight.Of(dojo, leaving)!.Setup.EnemySide);
        EndsAsItWouldHave(dojo, leaving);
        Assert.DoesNotContain(dojo.Board, offer => offer.Day == 1);
    }

    [Fact]
    public void ABountyIsFoughtToItsEndOnLoad()
    {
        DojoState dojo = Dojo();
        while (dojo.Bounty is null)
        {
            dojo.AdvanceDay();
        }

        BountyContract contract = dojo.AcceptBounty()!;
        while (RoadFight.Of(dojo, Leaving(dojo, DepartureKind.Bounty, contract.PostedDay, 3)) is null && dojo.Day < 60)
        {
            dojo.AdvanceDay();
        }

        EndsAsItWouldHave(dojo, Leaving(dojo, DepartureKind.Bounty, contract.PostedDay, 3));
    }

    [Fact]
    public void ABoutOfTheLastNightIsFoughtToItsEndOnLoad()
    {
        SeasonTuning season = new();
        DojoState dojo = Dojo(stats: WarriorStats.Recruit() with { MaxHealth = 900, Strength = 90, Accuracy = 90 });
        for (int head = 0; head < season.BountyGate; head++)
        {
            dojo.Season.RecordHead();
        }

        while (dojo.Season.Phase == SeasonPhase.Running)
        {
            dojo.SetPurse(new Resources(Gold: 5000, Food: 500, Water: 500, Medicine: 40));
            dojo.AdvanceDay();
        }

        Assert.Equal(SeasonPhase.FinalNight, dojo.Season.Phase);
        int day = dojo.Day;
        EndsAsItWouldHave(dojo, Leaving(dojo, DepartureKind.FinalRound, 1, FinalNight.Opponents(season, 1).Count));
        Assert.Equal(day, dojo.Day);
    }

    /// <summary>Each press is on disk by itself: the game can close right after the key.</summary>
    [Fact]
    public void ThePressesAreInTheSave()
    {
        DojoState dojo = Dojo();
        EncounterOffer offer = dojo.Board[0];
        dojo.PressedAway(1);
        Assert.Null(dojo.Departed);

        dojo.Depart(Leaving(dojo, DepartureKind.Board, offer.Day, offer.RequiredPartySize ?? 3));
        dojo.PressedAway(0.1 + 0.2);
        dojo.PressedAway(7.25);

        Departure read = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!.Departed!;
        Assert.Equal([0.1 + 0.2, 7.25], read.Presses);
        Assert.IsType<ScriptedRetreat>(RoadFight.Of(dojo, dojo.Departed!)!.Setup.RetreatPolicy);
    }

    /// <summary>A departure that cannot be put together is refused quietly; the load itself never fails on it.</summary>
    [Fact]
    public void ADamagedDepartureIsRefusedAndNotThrown()
    {
        DojoState dojo = Dojo();
        int today = dojo.Board[0].Day;

        DepartureSnapshot[] damaged =
        [
            new(DepartureKind.Board, today, null, 1),
            new(DepartureKind.Board, today, [], 1),
            new(DepartureKind.Board, today, [9_999], 1),
            new(DepartureKind.Board, today, [1, 1, 1], 1),
            new(DepartureKind.Board, 500, [1, 2, 3], 1),
            new(DepartureKind.Bounty, 500, [1, 2, 3], 1),
            new(DepartureKind.FinalRound, 1, [1, 2, 3], 1),
            new((DepartureKind)40, 1, [1, 2, 3], 1),
        ];

        foreach (DepartureSnapshot departed in damaged)
        {
            LoadResult loaded = DojoSaveFile.Restore(DojoSaveFile.Capture(dojo) with { Departed = departed });
            Assert.True(loaded.Succeeded);
            Assert.True(RoadFight.Of(loaded.State!, loaded.State!.Departed!) is null, $"{departed} was sent out.");
        }
    }

    /// <summary>A term saved with everybody home says nothing of it, and an older file loads the same way.</summary>
    [Fact]
    public void NobodyIsOutInAnOrdinarySave() =>
        Assert.Null(DojoSaveFile.Load(DojoSaveFile.Write(Dojo())).State!.Departed);
}
