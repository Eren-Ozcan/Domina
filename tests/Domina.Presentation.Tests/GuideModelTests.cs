using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests;

/// <summary>
/// What a new player is told and when: each thing once, on the day it first matters, and what it says is what
/// the rules do.
/// </summary>
public class GuideModelTests
{
    private static readonly GuideMoment[] _opening =
        [GuideMoment.Term, GuideMoment.Board, GuideMoment.Rack, GuideMoment.Post];

    private static DojoState Dojo() => NewGame.Create(7, new DojoTuning());

    private static YardGuide At(DojoState dojo, params GuideMoment[] told)
    {
        YardGuide guide = new() { Today = GuideDay.Of(dojo) };
        foreach (GuideMoment moment in told)
        {
            guide.Tell(moment);
        }

        return guide;
    }

    private static void Fight(DojoState dojo, ulong seed = 4) =>
        new Expedition().Send(
            dojo, dojo.Offer, [.. dojo.Roster.FitForCampaign.Take(dojo.Offer.RequiredPartySize ?? 4)], new SeededRandom(seed));

    [Fact]
    public void WithNoTermOpenNothingIsTold()
    {
        YardGuide guide = new();
        Assert.Empty(guide.Opening);
        Assert.Null(guide.Due);
        Assert.All(Enum.GetValues<GuideMoment>(), moment => Assert.False(guide.IsDue(moment)));
    }

    [Fact]
    public void TheOpeningSpeaksFirstAndGoesOnFromWhereItWasLeft()
    {
        DojoState dojo = Dojo();
        YardGuide guide = At(dojo);
        Assert.Equal(_opening, guide.Opening);
        Assert.Null(guide.Due);

        guide.Tell(GuideMoment.Term);
        guide.Tell(GuideMoment.Board);
        Assert.Equal([GuideMoment.Rack, GuideMoment.Post], guide.Opening);

        guide.Tell(GuideMoment.Rack);
        guide.Tell(GuideMoment.Post);
        Assert.Empty(guide.Opening);
        Assert.Equal(GuideMoment.Hour, guide.Due);

        Assert.True(guide.Tell(GuideMoment.Hour));
        Assert.False(guide.Tell(GuideMoment.Hour));
        Assert.Null(guide.Due);
    }

    [Fact]
    public void TheFirstJobTheFirstFightAndTheFirstReturnAreTheFirstOnly()
    {
        DojoState dojo = Dojo();
        YardGuide guide = At(dojo);
        Assert.True(guide.IsDue(GuideMoment.Job));
        Assert.True(guide.IsDue(GuideMoment.Fight));
        Assert.False(guide.IsDue(GuideMoment.Return));

        Fight(dojo);
        guide.Today = GuideDay.Of(dojo);
        Assert.False(guide.IsDue(GuideMoment.Job));
        Assert.False(guide.IsDue(GuideMoment.Fight));
        Assert.True(guide.IsDue(GuideMoment.Return));

        guide.Today = guide.Today!.Value with { AnyoneLives = false };
        Assert.False(guide.IsDue(GuideMoment.Return));

        guide.Today = GuideDay.Of(dojo) with { Battles = 2 };
        Assert.False(guide.IsDue(GuideMoment.Return));
    }

    [Fact]
    public void AQuietWeekIsSpokenOfThreeDaysBeforeItClosesAndAFiledOneIsNot()
    {
        DojoState quiet = Dojo();
        List<int> days = [];
        while (quiet.Day < 7)
        {
            if (At(quiet).IsDue(GuideMoment.Week))
            {
                days.Add(quiet.Day);
            }

            quiet.Decline();
        }

        Assert.Equal([4, 5, 6], days);

        DojoState filed = Dojo();
        Fight(filed);
        while (filed.Day < 7)
        {
            Assert.False(At(filed).IsDue(GuideMoment.Week));
            filed.Decline();
        }
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 10)]
    public void KuroganeIsBroughtUpOnTheMorningAfterHisFirstMove(bool won, int morning)
    {
        DojoState dojo = Dojo();
        if (won)
        {
            dojo.Province.Answer(dojo.Day);
        }

        while (!At(dojo).IsDue(GuideMoment.Rival))
        {
            Assert.True(dojo.Day < 20);
            Assert.DoesNotContain(dojo.Province.Settlements, one => one.Warning > 0);
            dojo.Decline();
        }

        Assert.Equal(morning, dojo.Day);
        Assert.Contains(dojo.Province.Settlements, one => one.Warning > 0);

        // A term that was under way before the guide could speak of him does not have him brought up late.
        YardGuide late = new() { Today = GuideDay.Of(dojo) with { Day = GuideDay.FirstDays + 1 } };
        Assert.False(late.IsDue(GuideMoment.Rival));
    }

    [Fact]
    public void SkippedItEndsAllAtOnceAndTurnedOnAgainItDoesNotRepeatItself()
    {
        YardGuide guide = At(Dojo(), GuideMoment.Term);
        guide.Skip();
        Assert.Empty(guide.Opening);
        Assert.Null(guide.Due);
        Assert.All(Enum.GetValues<GuideMoment>(), moment => Assert.False(guide.IsDue(moment)));

        guide.Toggle();
        Assert.DoesNotContain(GuideMoment.Term, guide.Opening);
        Assert.False(guide.IsDue(GuideMoment.Term));
        Assert.True(guide.IsDue(GuideMoment.Fight));
    }

    [Fact]
    public void ATermGivenUpDoesNotHaveItToldAgainInTheNext()
    {
        YardGuide guide = At(Dojo(), [.. _opening, GuideMoment.Hour, GuideMoment.Job]);
        guide.Today = null;
        guide.Today = GuideDay.Of(NewGame.Create(8, new DojoTuning()));
        Assert.Empty(guide.Opening);
        Assert.Null(guide.Due);
        Assert.False(guide.IsDue(GuideMoment.Job));
        Assert.True(guide.IsDue(GuideMoment.Fight));
    }

    [Fact]
    public void ASecondTermIsSilentAndTheSwitchBringsBackOnlyThePlacesOfTheYard()
    {
        YardGuide guide = At(Dojo());
        guide.TermEnded();
        Assert.Empty(guide.Opening);
        Assert.Null(guide.Due);

        guide.Toggle();
        Assert.Equal([GuideMoment.Board, GuideMoment.Rack, GuideMoment.Post], guide.Opening);
        guide.Tell(GuideMoment.Board);
        Assert.Equal(3, guide.Opening.Count);
        Assert.All(Enum.GetValues<GuideMoment>(), moment => Assert.False(guide.IsDue(moment)));
    }

    [Fact]
    public void TheWordsCarryTheTermsOwnFiguresAndTheKeyTheyAreGiven()
    {
        GuideDay today = GuideDay.Of(Dojo());
        string term = GuideWords.Line(GuideMoment.Term, today);
        Assert.Contains("180 days", term, StringComparison.Ordinal);
        Assert.Contains("3 heads", term, StringComparison.Ordinal);
        Assert.Contains("5 bouts", term, StringComparison.Ordinal);

        Assert.StartsWith("P, or", GuideWords.Line(GuideMoment.Hour, today, "P"), StringComparison.Ordinal);
        Assert.Contains("with LB:", GuideWords.Line(GuideMoment.Fight, today, "LB"), StringComparison.Ordinal);

        // Short enough to be read, and nothing the bundled faces have no letter for.
        Assert.All(Enum.GetValues<GuideMoment>(), moment =>
        {
            string said = GuideWords.Title(moment) + GuideWords.Line(moment, today, "Space");
            Assert.True(said.Length <= 210, $"{moment}: {said.Length}");
            Assert.All(said, letter => Assert.InRange(letter, ' ', '~'));
        });
    }

    [Fact]
    public void WhatItSaysOfTheWeekIsWhatTheSeasonCharges()
    {
        Season season = new();
        List<double> charged = [];
        for (int day = 1; day <= 14; day++)
        {
            season.RecordStanding(anyoneFit: true);
            charged.Add(season.Close(day, rosterStanding: true).HonorPenalty);
        }

        Assert.Equal([14], charged.Select((lost, at) => lost > 0 ? at + 1 : 0).Where(day => day > 0));
    }

    [Fact]
    public void WhatItSaysOfAReturnIsWhatADayDoes()
    {
        DojoState dojo = Dojo();
        RosterEntry hurt = dojo.Roster.Living.First();
        hurt.Injure(9);
        Assert.False(hurt.IsFitForCampaign);
        Assert.False(hurt.Train());

        // Hurt or not, every man eats, and an empty store is filled from the purse.
        int mouths = dojo.Roster.Living.Count();
        dojo.SetPurse(new Resources(Gold: 500));
        Assert.Equal(mouths * dojo.Economy.FoodPerWarriorPerDay, dojo.DailyDraw().Food);
        DayReport closed = dojo.Decline();
        Assert.True(closed.Upkeep.Fed);
        Assert.True(closed.Upkeep.GoldSpent > 0);
    }
}
