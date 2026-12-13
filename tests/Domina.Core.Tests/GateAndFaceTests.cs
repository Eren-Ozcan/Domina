using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;

namespace Domina.Core.Tests;

/// <summary>
/// Two things a man brings through the gate: another mouth, and his own face. The gold in the purse is food as
/// far as it goes, and a man who is given another name keeps the face he came with.
/// </summary>
public class GateAndFaceTests
{
    private static DojoState Dojo(int men, int food, int gold)
    {
        DojoState dojo = new(seed: 12, events: new EventTuning { ChancePerDay = 0 });
        dojo.SetPurse(new Resources(Gold: gold, Food: food, Water: 200));
        for (int i = 0; i < men; i++)
        {
            dojo.Roster.Recruit($"Man {i}");
        }

        return dojo;
    }

    /// <summary>
    /// The answer is held against the day itself: the man is taken in, the day is closed, and whoever was said to
    /// be fed has eaten, for no more than the purse held.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void WhatIsSaidAtTheGateIsWhatTheDayDoes(int men)
    {
        for (int food = 0; food <= men + 2; food++)
        {
            for (int gold = 0; gold <= (2 * men) + 3; gold++)
            {
                DojoState dojo = Dojo(men, food, gold);
                bool fed = dojo.FoodForOneMore().Fed;

                dojo.Roster.Recruit("The one more");
                UpkeepReport day = dojo.AdvanceDay().Upkeep;

                Assert.True(fed == day.Fed, $"{men} men, {food} food, {gold} gold: said {fed}, the day said {day.Fed}.");
                Assert.True(dojo.Resources.Gold >= 0);
            }
        }
    }

    [Fact]
    public void AskingBuysNothingAndWritesNothing()
    {
        DojoState dojo = Dojo(3, food: 0, gold: 20);
        int moves = dojo.Journal.Count;
        Resources before = dojo.Resources;

        Assert.True(dojo.FoodForOneMore().Fed);
        Assert.Equal(new OneMoreMouth(4, 0, 10), dojo.FoodForOneMore());
        Assert.Equal(before, dojo.Resources);
        Assert.Equal(moves, dojo.Journal.Count);
    }

    [Fact]
    public void TheFirstNameIsTheOneTheFaceStaysWith()
    {
        DojoState dojo = Dojo(0, 10, 10);
        RosterEntry man = dojo.Roster.Recruit("Kenji");
        Assert.Null(man.Warrior.Face);

        Assert.True(dojo.RenameWarrior(man.Id, "Kenji"));
        Assert.Null(man.Warrior.Face);

        Assert.True(dojo.RenameWarrior(man.Id, "KENJI"));
        Assert.Equal("Kenji", man.Warrior.Face);

        Assert.True(dojo.RenameWarrior(man.Id, "Aoi"));
        Assert.Equal("Kenji", man.Warrior.Face);
        Assert.Equal("Aoi", man.Name);
    }

    [Fact]
    public void ARefusedNameLeavesTheFaceAlone()
    {
        DojoState dojo = Dojo(1, 10, 10);
        RosterEntry man = dojo.Roster.Recruit("Kenji");

        Assert.False(dojo.RenameWarrior(man.Id, "Man 0"));
        Assert.Null(man.Warrior.Face);
    }

    [Fact]
    public void TheFaceIsSavedAndReplayed()
    {
        DojoState dojo = NewGame.Create(7);
        RosterEntry man = dojo.Roster.Living.First();
        RosterEntry other = dojo.Roster.Living.Last();
        string came = man.Name;
        dojo.RenameWarrior(man.Id, "Aoi");

        DojoState loaded = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
        Assert.Equal(came, loaded.Roster.Find(man.Id)!.Warrior.Face);
        Assert.Null(loaded.Roster.Find(other.Id)!.Warrior.Face);

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(dojo.Journal.ToJsonl()));
        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(came, report.Dojo.Roster.Find(man.Id)!.Warrior.Face);
    }

    /// <summary>A file from before the face was kept: every man has the face of the name he goes by.</summary>
    [Fact]
    public void AnOldSaveLoadsWithEveryFaceAsItWas()
    {
        DojoState dojo = NewGame.Create(7);
        string file = System.Text.RegularExpressions.Regex.Replace(
            DojoSaveFile.Write(dojo), ",\\s*\"face\"\\s*:\\s*null", string.Empty, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.DoesNotContain("\"face\"", file, StringComparison.OrdinalIgnoreCase);

        LoadResult loaded = DojoSaveFile.Load(file);

        Assert.Empty(loaded.Warnings);
        Assert.Equal(
            dojo.Roster.Entries.Select(e => e.Name),
            loaded.State!.Roster.Entries.Select(e => e.Name));
        Assert.All(loaded.State.Roster.Entries, e => Assert.Null(e.Warrior.Face));
    }
}
