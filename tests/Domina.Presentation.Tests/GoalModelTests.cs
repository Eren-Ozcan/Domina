using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>What the yard says of the chat's shared goal: nothing while it is off, and never a price.</summary>
public class GoalModelTests
{
    private static readonly string[] Forbidden = ["gold", "buy", "bought", "purchase", "donat", "pay", "paid", "price"];

    [Fact]
    public void OffItSaysNothing() => Assert.Null(GoalModel.Describe(null, 1, freeBed: true));

    [Fact]
    public void ItSaysWhereTheBarStandsAndWhatItWaitsFor()
    {
        DojoState dojo = NewGame.Create(7);
        dojo.Release(dojo.Roster.Living.Last().Id);
        dojo.RaiseGoal(90);
        List<GoalSheet> seen = [Read(dojo)];
        Assert.Equal("90 of 150 Bits", seen[0].Count);
        Assert.Equal(0.6, seen[0].Filled, 3);
        Assert.Contains("6 more men", seen[0].Line);

        dojo.RaiseGoal(300);
        seen.Add(Read(dojo));
        Assert.Equal("390 of 150 Bits", seen[^1].Count);
        Assert.Equal(1, seen[^1].Filled);
        seen.Add(GoalModel.Describe(dojo.Goal, 1, freeBed: false)!.Value);
        Assert.Contains("free bed", seen[^1].Line);

        dojo.CallGoalRecruit();
        seen.Add(Read(dojo));
        Assert.Contains("at the gate", seen[^1].Line);

        dojo.SendGoalRecruitAway();
        seen.Add(Read(dojo));
        Assert.Equal("Full. Its recruit comes in 7 days.", seen[^1].Line);

        foreach (string text in seen.SelectMany(s => new[] { s.Title, s.Count, s.Line }))
        {
            Assert.DoesNotContain(Forbidden, word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void TheSlipsAndTheGateKeepToTheSameWords()
    {
        ChatTidings tidings = new();
        tidings.Hear([new GoalRaised(40, 40), new GoalRaised(50, 90)], _ => null, now: 0);
        ChatSlip slip = tidings.Next(2, seen: true)!.Value;
        Assert.Equal("90 Bits more. The bar holds 90 of 150.", slip.Line);

        RecruitOffer man = new("Kenji", WarriorStats.Recruit(), 1, 0);
        string[] told =
        [
            slip.Title,
            slip.Line,
            GateModel.FromTheChat(new GateArrival("Aoi", man, OfTheGoal: true)),
            GateModel.FromTheChat(new GateArrival(null, man, OfTheGoal: true)),
        ];

        foreach (string text in told)
        {
            Assert.DoesNotContain(Forbidden, word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
    }

    private static GoalSheet Read(DojoState dojo) =>
        GoalModel.Describe(dojo.Goal, dojo.Day, dojo.HasRoomForAnother)!.Value;
}
