using Domina.Presentation;

namespace Domina.Presentation.Tests;

/// <summary>
/// The session-length ledger: real seconds in, one line per dojo day out. What is protected is that
/// every second lands in exactly one bucket and that a day is closed whichever way the day moved.
/// </summary>
public class PlayTimeLedgerTests
{
    [Fact]
    public void ADayIsClosedWhenTheDojosDayMoves()
    {
        PlayTimeLedger ledger = new();

        Assert.Null(ledger.Record(day: 1, delta: 30, PlayBucket.Normal));
        Assert.Null(ledger.Record(day: 1, delta: 10, PlayBucket.Fastest));
        PlayDay? closed = ledger.Record(day: 2, delta: 5, PlayBucket.Normal);

        Assert.NotNull(closed);
        Assert.Equal(1, closed.Day);
        Assert.Equal(30, closed.In(PlayBucket.Normal));
        Assert.Equal(10, closed.In(PlayBucket.Fastest));
        Assert.Equal(40, closed.Total);
    }

    /// <summary>An expedition eats a day without the clock rolling over; the ledger only sees the day move.</summary>
    [Fact]
    public void ADaySkippedByTheDojoStillClosesTheOneBeforeIt()
    {
        PlayTimeLedger ledger = new();

        ledger.Record(day: 4, delta: 12, PlayBucket.Arena);
        PlayDay? closed = ledger.Record(day: 5, delta: 0, PlayBucket.Paused);

        Assert.NotNull(closed);
        Assert.Equal(4, closed.Day);
        Assert.Equal(12, closed.In(PlayBucket.Arena));
    }

    [Fact]
    public void PausesAndTripsToFourTimesAreCountedOnTheirEdges()
    {
        PlayTimeLedger ledger = new();

        ledger.Record(1, 1, PlayBucket.Normal);
        ledger.Record(1, 1, PlayBucket.Paused);
        ledger.Record(1, 1, PlayBucket.Paused);
        ledger.Record(1, 1, PlayBucket.Fastest);
        ledger.Record(1, 1, PlayBucket.Fastest);
        ledger.Record(1, 1, PlayBucket.Paused);
        ledger.Record(1, 1, PlayBucket.Fastest);
        PlayDay? closed = ledger.Flush();

        Assert.NotNull(closed);
        Assert.Equal(2, closed.Pauses);
        Assert.Equal(2, closed.ToFastest);
    }

    [Fact]
    public void FlushReturnsNothingWhenNothingWasBooked()
    {
        PlayTimeLedger ledger = new();

        Assert.Null(ledger.Flush());

        ledger.Record(3, 2, PlayBucket.Held);
        Assert.NotNull(ledger.Flush());
        Assert.Null(ledger.Flush());
    }

    [Fact]
    public void TheArenaAndTheOffSeasonWinOverTheClocksOwnState()
    {
        DayClock clock = new();
        clock.Set(ClockSpeed.Fastest);

        Assert.Equal(PlayBucket.Arena, PlayTimeLedger.Classify(clock, inArena: true, seasonRunning: true));
        Assert.Equal(PlayBucket.OffSeason, PlayTimeLedger.Classify(clock, inArena: false, seasonRunning: false));
        Assert.Equal(PlayBucket.Fastest, PlayTimeLedger.Classify(clock, inArena: false, seasonRunning: true));
    }

    /// <summary>The player's own pause is told apart from the game holding the clock.</summary>
    [Fact]
    public void APauseIsNotAHold()
    {
        DayClock clock = new();
        clock.Set(ClockSpeed.Normal);
        clock.Hold("party");

        Assert.Equal(PlayBucket.Held, PlayTimeLedger.Classify(clock, false, true));

        clock.Pause();
        Assert.Equal(PlayBucket.Paused, PlayTimeLedger.Classify(clock, false, true));
    }

    [Fact]
    public void TheCsvLineMatchesItsHeader()
    {
        PlayTimeLedger ledger = new();
        ledger.Record(7, 61.26, PlayBucket.Normal);
        PlayDay day = ledger.Flush()!;

        string line = PlayTimeLedger.CsvLine(day, new DateTime(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc), slot: 2);

        Assert.Equal(PlayTimeLedger.CsvHeader.Split(',').Length, line.Split(',').Length);
        Assert.StartsWith("2026-12-09T14:00:00Z,2,7,61.3,", line, StringComparison.Ordinal);
        Assert.EndsWith(",1", line, StringComparison.Ordinal);
    }

    /// <summary>A day left in the middle is marked, a day the clock closed is not.</summary>
    [Fact]
    public void OnlyAFlushedDayIsPartial()
    {
        PlayTimeLedger ledger = new();
        ledger.Record(1, 5, PlayBucket.Normal);
        PlayDay rolled = ledger.Record(2, 5, PlayBucket.Normal)!;
        PlayDay left = ledger.Flush()!;

        Assert.False(rolled.Partial);
        Assert.True(left.Partial);
    }

    /// <summary>
    /// A sitting's opening state is not an edge: a term that opens paused after one that ended running
    /// has no pause counted against it, because nobody pressed anything.
    /// </summary>
    [Fact]
    public void AFlushForgetsTheLastBucket()
    {
        PlayTimeLedger ledger = new();
        ledger.Record(4, 1, PlayBucket.Normal);
        ledger.Flush();

        ledger.Record(1, 1, PlayBucket.Paused);
        PlayDay day = ledger.Flush()!;

        Assert.Equal(0, day.Pauses);
    }
}
