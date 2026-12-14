using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;

namespace Domina.Core.Tests;

/// <summary>The chat's shared goal: a full bar brings one ordinary man, on a calendar, and nothing given is lost to a wait.</summary>
public class CommunityGoalTests
{
    private static DojoState Dojo(ulong seed = 7)
    {
        DojoState dojo = NewGame.Create(seed);
        dojo.SetPurse(new Resources(Gold: 5000, Food: 900, Water: 900));

        // A bed is always free, and somebody always files the week's fight's worth of men.
        while (dojo.Roster.Living.Count() > 1)
        {
            dojo.Release(dojo.Roster.Living.Last().Id);
        }

        return dojo;
    }

    [Fact]
    public void AManComesAtTheMarkAndNotBefore()
    {
        DojoState dojo = Dojo();
        dojo.RaiseGoal(CommunityGoal.Needed - 1);
        Assert.Null(dojo.CallGoalRecruit());

        dojo.RaiseGoal(1);
        RecruitOffer man = dojo.CallGoalRecruit()!;

        Assert.Equal(0, dojo.Goal.Bits);
        Assert.Contains(man.Name, dojo.Market.Tuning.Names);
        Assert.Null(dojo.CallGoalRecruit());
    }

    /// <summary>How much was given is no part of the man: the bare mark and a hundred times it send the same one.</summary>
    [Fact]
    public void TheAmountDoesNotReachTheMan()
    {
        DojoState small = Dojo();
        small.RaiseGoal(CommunityGoal.Needed);
        DojoState large = Dojo();
        large.RaiseGoal(CommunityGoal.Needed * 100);

        Assert.Equal(small.CallGoalRecruit(), large.CallGoalRecruit());
    }

    [Fact]
    public void WhatIsOverTheMarkAndWhatComesInTheWaitStaysOnTheBar()
    {
        DojoState dojo = Dojo();
        dojo.RaiseGoal(200);
        dojo.CallGoalRecruit();
        dojo.SendGoalRecruitAway();
        Assert.Equal(50, dojo.Goal.Bits);

        dojo.RaiseGoal(100);
        Assert.Equal(150, dojo.Goal.Bits);

        for (int day = 1; day < CommunityGoal.DaysBetween; day++)
        {
            Assert.Null(dojo.CallGoalRecruit());
            dojo.AdvanceDay();
        }

        Assert.Null(dojo.CallGoalRecruit());
        dojo.AdvanceDay();
        Assert.NotNull(dojo.CallGoalRecruit());
    }

    [Fact]
    public void SixComeInATermAndThenTheBarTakesNothing()
    {
        DojoState dojo = Dojo();
        Assert.True(dojo.RaiseGoal(int.MaxValue));
        Assert.True(dojo.RaiseGoal(int.MaxValue));
        int came = 0;

        for (int day = 0; day < CommunityGoal.DaysBetween * (CommunityGoal.MostATerm + 2); day++)
        {
            if (dojo.CallGoalRecruit() is not null)
            {
                came++;
                dojo.SendGoalRecruitAway();
            }

            dojo.AdvanceDay();
        }

        Assert.Equal(CommunityGoal.MostATerm, came);
        Assert.True(dojo.Goal.IsOver);
        Assert.False(dojo.RaiseGoal(10));
    }

    [Fact]
    public void WithoutABedNobodyComesAndNothingIsSpent()
    {
        DojoState dojo = NewGame.Create(7);
        while (dojo.HasRoomForAnother)
        {
            dojo.TakeIn(new RecruitOffer("Man", WarriorStats.Recruit(), 1, 0));
        }

        dojo.RaiseGoal(150);

        Assert.Null(dojo.CallGoalRecruit());
        Assert.Equal(150, dojo.Goal.Bits);
    }

    /// <summary>Saved with the man at the gate, and walked again from the journal: the same term.</summary>
    [Fact]
    public void ItIsSavedAndReplays()
    {
        DojoState dojo = Dojo();
        dojo.RaiseGoal(320);
        RecruitOffer man = dojo.CallGoalRecruit()!;

        DojoState after = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
        Assert.Equal(man, after.Goal.Man);
        Assert.Equal((170, 1, 1), (after.Goal.Bits, after.Goal.Came, after.Goal.LastDay));

        Assert.True(dojo.LetGoalRecruitIn("Aoi_1", viewers: true)!.ViewerNamed);
        for (int day = 0; day < CommunityGoal.DaysBetween; day++)
        {
            dojo.AdvanceDay();
        }

        Assert.NotNull(dojo.CallGoalRecruit());
        Assert.True(dojo.SendGoalRecruitAway());

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(report.Dojo));
    }

    [Fact]
    public void ATermItNeverTouchedSavesNothingOfIt() =>
        Assert.Contains("\"Goal\": null", DojoSaveFile.Write(Dojo()));
}
