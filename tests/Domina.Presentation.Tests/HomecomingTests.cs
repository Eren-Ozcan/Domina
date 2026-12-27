using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// The report of a fight that is over. What is protected is that a man's days on the mat are one figure
/// wherever they are printed, and that the figure is the days he has left.
/// </summary>
public class HomecomingTests
{
    /// <summary>A man who got away and is dead all the same: the sheet has to say why.</summary>
    [Fact]
    public void AManTheCrowdWouldNotLetLiveIsNotSimplyDead()
    {
        HomecomingMan dead = new(new WarriorId(1), "Ayame", true, false, 0, string.Empty) { Condemned = true };
        Assert.Contains("crowd", dead.Says, StringComparison.Ordinal);
        Assert.Contains("got off the field", dead.Line, StringComparison.Ordinal);

        HomecomingMan kept = dead with { Died = false, Hurt = true, DaysLeft = 9 };
        Assert.Contains("physician kept him", kept.Says, StringComparison.Ordinal);
        Assert.Contains("9 days", kept.Says, StringComparison.Ordinal);
        Assert.Contains("physician kept him alive", kept.Line, StringComparison.Ordinal);
    }

    private static DojoState Dojo(params string[] names)
    {
        DojoState dojo = new(seed: 12);
        dojo.SetPurse(new Resources(Gold: 800, Food: 200, Water: 200, Medicine: 20));

        foreach (string name in names)
        {
            dojo.Roster.Recruit(name);
        }

        return dojo;
    }

    private static WarriorAftermath Man(WarriorId id, bool died = false, int days = 0, params BodyPart[] lost) =>
        new(id, died, lost, [], days, HonorDelta: 0);

    /// <summary>
    /// The fight writes five days down and the day it was fought on closes: he heals for that day, and the
    /// five is no longer true by the time anybody reads the sheet.
    /// </summary>
    [Fact]
    public void TheDaysAreTheOnesHeHasLeftWhereverTheyArePrinted()
    {
        DojoState dojo = Dojo("Ayame");
        RosterEntry ayame = dojo.Roster.Living.Single();
        ayame.Injure(5);
        AftermathReport aftermath = new(BattleOutcome.PlayerVictory, [Man(ayame.Id, days: 5)]);
        dojo.AdvanceDay();

        HomecomingMan told = Homecoming.MenOf(dojo, aftermath).Single();
        int left = ayame.RecoveryDaysRemaining;

        Assert.InRange(left, 1, 4);
        Assert.Equal(left, told.DaysLeft);
        Assert.Equal(left, RosterModel.Describe(dojo).Single().RecoveryDaysRemaining);
        Assert.Equal($"{Words.Days(left)} in the hut", told.Says);
        Assert.Equal($"Ayame will spend {Words.Days(left)} in the hut.", told.Line);
    }

    [Fact]
    public void AManHealedByTheSameEveningIsNotCalledUnhurt()
    {
        DojoState dojo = Dojo("Ayame", "Hana");
        List<RosterEntry> men = [.. dojo.Roster.Living];

        IReadOnlyList<HomecomingMan> told = Homecoming.MenOf(
            dojo,
            new AftermathReport(BattleOutcome.PlayerVictory, [Man(men[0].Id, days: 1), Man(men[1].Id)]));

        Assert.Equal("Patched up, and on his feet.", told.Single(man => man.Name == "Ayame").Says);
        Assert.Equal("Walked back on his feet.", told.Single(man => man.Name == "Hana").Says);
    }

    /// <summary>Between two bouts of the last night there is no hut and no day to lie in it.</summary>
    [Fact]
    public void NobodyIsSentToTheHutOnTheLastNight()
    {
        DojoState dojo = Dojo("Ayame");
        RosterEntry ayame = dojo.Roster.Living.Single();
        ayame.Injure(2);

        HomecomingMan told = Homecoming.MenOf(
            dojo,
            new AftermathReport(BattleOutcome.PlayerVictory, [Man(ayame.Id, days: 2)]),
            ofTheNight: true).Single();

        Assert.DoesNotContain("hut", told.Says, StringComparison.Ordinal);
        Assert.Equal("Ayame is hurt.", told.Line);
    }

    [Fact]
    public void TheDeadAndTheHurtComeFirst()
    {
        DojoState dojo = Dojo("Whole", "Hurt", "Dead", "Maimed");
        List<RosterEntry> men = [.. dojo.Roster.Living];
        men[1].Injure(3);
        dojo.Roster.Kill(men[2].Id);

        Homecoming home = new(
            "Victory",
            Homecoming.MenOf(
                dojo,
                new AftermathReport(
                    BattleOutcome.PlayerVictory,
                    [
                        Man(men[0].Id),
                        Man(men[1].Id, days: 3),
                        Man(men[2].Id, died: true),
                        Man(men[3].Id, lost: [BodyPart.OffArm, BodyPart.Eye]),
                    ])),
            ["120 gold went into the purse."]);

        Assert.Equal(["Dead", "Hurt", "Maimed", "Whole"], home.Men.Select(man => man.Name));
        Assert.Equal(
            "Victory\nDead died.\nHurt will spend 3 days in the hut.\nMaimed lost an arm and an eye.\n120 gold went into the purse.",
            home.Text);
        Assert.Equal("Lost an arm and an eye — on his feet", home.Men[2].Says);
    }

    [Fact]
    public void NothingToTellIsOneLineAndNotNone()
    {
        DojoState dojo = Dojo("Ayame");
        AftermathReport aftermath = new(BattleOutcome.PlayerVictory, [Man(dojo.Roster.Living.Single().Id)]);

        Assert.Equal(["The party came back on its feet."], new Homecoming("Victory", Homecoming.MenOf(dojo, aftermath), []).MenLines);
        Assert.Equal("It broke.", Homecoming.Only("It broke.").Text);
    }

    [Fact]
    public void TheTablesDifferenceIsItsTwoColumns()
    {
        DojoState dojo = Dojo("Ayame");
        WarriorStats his = MarketModel.Describe(dojo)[0].Stats;
        WarriorStats best = MarketModel.BestLiving(dojo)!.Warrior.BaseStats;

        foreach (StatAgainst line in MarketModel.Against(his, best))
        {
            Assert.Equal(line.His - line.Best, line.Difference);
        }

        Assert.All(MarketModel.Against(his, null), line => Assert.Equal(string.Empty, line.Told));
        Assert.Equal("+4", new StatAgainst(MarketStat.Speed, "speed", 10, 6).Told);
        Assert.Equal("-4", new StatAgainst(MarketStat.Speed, "speed", 6, 10).Told);
        Assert.Equal("0", new StatAgainst(MarketStat.Speed, "speed", 6, 6).Told);
    }
}
