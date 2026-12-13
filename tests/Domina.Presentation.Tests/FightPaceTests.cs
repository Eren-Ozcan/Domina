using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests;

/// <summary>
/// Stopping the watched fight. The decisions protected: a stopped fight is the same fight, the question about
/// the pull-out stops it too, and neither of them ends the other.
/// </summary>
public class FightPaceTests
{
    private const double _frame = 1.0 / 60;

    private static double Tick => CombatTuning.Default.TickSeconds;

    /// <summary>Plays the demo fight a frame at a time, as the arena does, and stops it where it is told to.</summary>
    private static Battle Watch(ulong seed, Action<int, FightPace, Battle>? before = null)
    {
        Battle fight = new(DemoRoster.Setup(), new SeededRandom(seed));
        FightPace pace = new();

        for (int frame = 0; !fight.IsFinished; frame++)
        {
            Assert.True(frame < 200_000, "The fight never ended.");
            before?.Invoke(frame, pace, fight);
            pace.Advance(_frame, Tick, fight.Step);
        }

        return fight;
    }

    [Theory]
    [InlineData(4)]
    [InlineData(11)]
    [InlineData(20260806)]
    public void AFightThatWasStoppedIsTheSameFight(ulong seed)
    {
        Battle straight = Watch(seed);
        Battle stopped = Watch(seed, (frame, pace, _) =>
        {
            if (frame % 37 == 0)
            {
                pace.Toggle();
            }
        });
        Battle asked = Watch(seed, (frame, pace, _) =>
        {
            if (frame % 50 == 10)
            {
                pace.Ask();
            }
            else if (frame % 50 == 40)
            {
                pace.LetItStand();
            }
        });

        Assert.Equal(straight.Events, stopped.Events);
        Assert.Equal(straight.Events, asked.Events);
        Assert.Equal(straight.Result!.Outcome, stopped.Result!.Outcome);
        Assert.Equal(straight.Result.ElapsedSeconds, stopped.Result.ElapsedSeconds);
        Assert.Equal(straight.Result.ElapsedSeconds, asked.Result!.ElapsedSeconds);
    }

    /// <summary>The order is given on the tick the question was put, however long the player thought.</summary>
    [Fact]
    public void AnOrderThoughtOverIsTheOrderGivenAtOnce()
    {
        static Battle Pull(int thinks)
        {
            int? met = null;
            return Watch(4, (frame, pace, fight) =>
            {
                if (met is null && fight.ContactMade)
                {
                    met = frame;
                    pace.Ask();
                }

                if (met is int since && frame == since + thinks)
                {
                    pace.Ordered();
                    Assert.True(HudModel.GivePull(fight));
                }
            });
        }

        Assert.Equal(Pull(0).Events, Pull(600).Events);
    }

    [Fact]
    public void NoStepIsTakenWhileTheQuestionIsOpenAndTheGatheredTimeIsKept()
    {
        FightPace pace = new();
        int steps = 0;
        bool Step()
        {
            steps++;
            return true;
        }

        pace.Advance(0.75, 1, Step);
        pace.Ask();
        pace.Advance(3, 1, Step);
        Assert.Equal(0, steps);
        Assert.True(pace.StandsStill);

        pace.LetItStand();
        pace.Advance(0.25, 1, Step);
        Assert.Equal(1, steps);
    }

    [Fact]
    public void LettingItStandGivesBackThePauseItWasAskedIn()
    {
        FightPace pace = new();
        pace.Toggle();
        pace.Ask();
        pace.LetItStand();

        Assert.True(pace.Paused);
        Assert.True(pace.StandsStill);
    }

    [Fact]
    public void TheOrderEndsThePause()
    {
        FightPace pace = new();
        pace.Toggle();
        pace.Ask();
        pace.Ordered();

        Assert.False(pace.StandsStill);
    }

    /// <summary>The same key must not leave the fight stopped behind a question that is then answered.</summary>
    [Fact]
    public void ThePauseKeyDoesNothingUnderTheQuestion()
    {
        FightPace pace = new();
        pace.Ask();
        pace.Toggle();
        pace.LetItStand();

        Assert.False(pace.Paused);
    }

    [Fact]
    public void AFightThatIsOverCannotBeStopped()
    {
        FightPace pace = new();
        pace.Advance(1, 1, () => false);
        pace.Toggle();
        pace.Ask();

        Assert.True(pace.Over);
        Assert.False(pace.StandsStill);
    }

    /// <summary>A frame that took a second is not made up for: the men are not thrown across the field.</summary>
    [Fact]
    public void ALongFrameIsDroppedAndNotCaughtUpWith()
    {
        FightPace pace = new();
        int steps = 0;
        bool Step()
        {
            steps++;
            return true;
        }

        pace.Advance(1000, 1, Step);
        Assert.Equal(20, steps);
        pace.Advance(0.5, 1, Step);
        Assert.Equal(20, steps);
    }
}
