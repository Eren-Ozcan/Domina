using System.Globalization;

namespace Domina.Presentation;

/// <summary>Where a second of real play time went.</summary>
public enum PlayBucket
{
    /// <summary>A fight is being watched; the arena holds the clock.</summary>
    Arena,

    /// <summary>The player stopped the clock himself.</summary>
    Paused,

    /// <summary>The game holds the clock — a party being picked, the window out of focus.</summary>
    Held,

    /// <summary>The clock runs at 1×.</summary>
    Normal,

    /// <summary>The clock runs at 2×.</summary>
    Fast,

    /// <summary>The clock runs at 4×.</summary>
    Fastest,

    /// <summary>The season has no day to spend: the last night, the closing screen.</summary>
    OffSeason,
}

/// <summary>One closed day of the ledger: how many real seconds went where.</summary>
/// <param name="Day">The dojo's day the seconds were spent on.</param>
/// <param name="Seconds">Real seconds per bucket, indexed by <see cref="PlayBucket"/>.</param>
/// <param name="Pauses">How many times the player stopped the clock on this day.</param>
/// <param name="ToFastest">How many times the clock went to 4× on this day.</param>
/// <param name="Partial">
/// True when the game was left in the middle of the day. The save is written at dawn, so a term that is
/// continued plays the same day again and writes a second row for it; a reader sums them.
/// </param>
public sealed record PlayDay(int Day, IReadOnlyList<double> Seconds, int Pauses, int ToFastest, bool Partial = false)
{
    /// <summary>All the real seconds of the day, whatever they were spent on.</summary>
    public double Total => Seconds.Sum();

    /// <summary>The seconds spent in one bucket.</summary>
    public double In(PlayBucket bucket) => Seconds[(int)bucket];
}

/// <summary>
/// Counts the real time a term costs, day by day (docs/ROADMAP.md → "The session length, measured now").
/// </summary>
/// <remarks>
/// <para>
/// <see cref="DayClock.SecondsPerDay"/> is a playtest number and nobody had measured it. This ledger is
/// the measurement: the hub feeds it every frame with the state the clock is in, and it hands back one
/// <see cref="PlayDay"/> each time the dojo's day changes — whichever way it changed, the clock rolling
/// over or an expedition eating the day. The game writes those to a file; reading them is a playtest's
/// job, not the game's.
/// </para>
/// <para>
/// It decides nothing about play. Like <see cref="DayClock"/> it lives here so that the counting rule is
/// tested without the engine.
/// </para>
/// </remarks>
public sealed class PlayTimeLedger
{
    /// <summary>The CSV header that matches <see cref="CsvLine"/>.</summary>
    public const string CsvHeader =
        "utc,slot,day,total_s,arena_s,paused_s,held_s,normal_s,fast_s,fastest_s,offseason_s,pauses,to_fastest,partial";

    private static readonly int BucketCount = Enum.GetValues<PlayBucket>().Length;

    private double[] _seconds = new double[BucketCount];
    private int _pauses;
    private int _toFastest;
    private PlayBucket? _last;
    private int? _day;

    /// <summary>
    /// Says which bucket the hub's current state belongs to.
    /// </summary>
    /// <param name="clock">The season's clock.</param>
    /// <param name="inArena">Is a fight open?</param>
    /// <param name="seasonRunning">Does the season still have days to spend?</param>
    public static PlayBucket Classify(DayClock clock, bool inArena, bool seasonRunning)
    {
        ArgumentNullException.ThrowIfNull(clock);

        if (inArena)
        {
            return PlayBucket.Arena;
        }

        if (!seasonRunning)
        {
            return PlayBucket.OffSeason;
        }

        if (clock.Speed == ClockSpeed.Paused)
        {
            return PlayBucket.Paused;
        }

        if (clock.IsHeld)
        {
            return PlayBucket.Held;
        }

        return clock.Speed switch
        {
            ClockSpeed.Fast => PlayBucket.Fast,
            ClockSpeed.Fastest => PlayBucket.Fastest,
            _ => PlayBucket.Normal,
        };
    }

    /// <summary>
    /// Books a frame.
    /// </summary>
    /// <param name="day">The dojo's day the frame was spent on.</param>
    /// <param name="delta">The frame's real seconds.</param>
    /// <param name="bucket">What the frame was spent on.</param>
    /// <returns>The previous day, closed, when <paramref name="day"/> moved on; otherwise null.</returns>
    public PlayDay? Record(int day, double delta, PlayBucket bucket)
    {
        PlayDay? closed = null;

        if (_day is int open && open != day)
        {
            closed = Close();
        }

        _day = day;

        if (_last is PlayBucket before && before != bucket)
        {
            if (bucket == PlayBucket.Paused)
            {
                _pauses++;
            }

            if (bucket == PlayBucket.Fastest)
            {
                _toFastest++;
            }
        }

        _last = bucket;

        if (delta > 0)
        {
            _seconds[(int)bucket] += delta;
        }

        return closed;
    }

    /// <summary>
    /// Closes the day that is open, for when the game is left in the middle of one.
    /// </summary>
    /// <returns>The day so far, marked partial, or null when nothing was booked.</returns>
    /// <remarks>
    /// It also forgets the last frame's bucket: what comes next is another sitting, and its first pause is
    /// a pause of its own, not a continuation of the one the game was left in.
    /// </remarks>
    public PlayDay? Flush()
    {
        _last = null;
        return _day is null ? null : Close() with { Partial = true };
    }

    /// <summary>Formats a closed day as one line of the ledger's CSV.</summary>
    public static string CsvLine(PlayDay day, DateTime utc, int slot)
    {
        ArgumentNullException.ThrowIfNull(day);

        CultureInfo inv = CultureInfo.InvariantCulture;
        List<string> cells =
        [
            utc.ToString("yyyy-MM-ddTHH:mm:ssZ", inv),
            slot.ToString(inv),
            day.Day.ToString(inv),
            day.Total.ToString("0.0", inv),
        ];

        foreach (PlayBucket bucket in Enum.GetValues<PlayBucket>())
        {
            cells.Add(day.In(bucket).ToString("0.0", inv));
        }

        cells.Add(day.Pauses.ToString(inv));
        cells.Add(day.ToFastest.ToString(inv));
        cells.Add(day.Partial ? "1" : "0");
        return string.Join(',', cells);
    }

    private PlayDay Close()
    {
        PlayDay closed = new(_day ?? 0, _seconds, _pauses, _toFastest);
        _seconds = new double[BucketCount];
        _pauses = 0;
        _toFastest = 0;
        _day = null;
        return closed;
    }
}
