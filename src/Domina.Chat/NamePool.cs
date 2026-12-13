using Domina.Core.Rng;

namespace Domina.Chat;

/// <summary>
/// The viewers a new recruit can be named after (docs/GDD.md §8, "Participation").
/// </summary>
/// <remarks>
/// <para>
/// <b>Opt-out.</b> Speaking in chat is enough to be in; <c>!no</c> takes a viewer out and <c>!join</c>
/// only moves him up. A viewer drops out by himself an hour after his last line, so a warrior is named
/// after somebody who is there to see what becomes of him.
/// </para>
/// <para>
/// <b><c>!no</c> lasts for the session</b>: it does not expire with the hour, and it is not written
/// anywhere. A pool is made when the game opens and dies with it, so nobody's name is kept on disk and
/// consent is asked again at the next stream. There is no way to save one, on purpose.
/// </para>
/// </remarks>
public sealed class NamePool
{
    private readonly Dictionary<string, Speaker> _speakers = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _out = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _struck = new(StringComparer.OrdinalIgnoreCase);
    private readonly ChatTuning _tuning;

    /// <summary>Opens an empty pool for this session.</summary>
    public NamePool(ChatTuning? tuning = null, UsernameFilter? filter = null)
    {
        _tuning = tuning ?? ChatTuning.Default;
        Filter = filter ?? UsernameFilter.Default;
    }

    /// <summary>The words that keep a name from being drawn. The streamer can add his own while the game runs.</summary>
    public UsernameFilter Filter { get; set; }

    /// <summary>Is this viewer's name not to be used: did he say <c>!no</c> this session, or was he struck?</summary>
    public bool IsOptedOut(string user) => _out.Contains(Name(user)) || IsStruck(user);

    /// <summary>Did the streamer strike this viewer's name this session?</summary>
    public bool IsStruck(string user) => _struck.Contains(Name(user));

    /// <summary>
    /// The streamer took this name off a man. The viewer is not drawn again until the game closes, and his own
    /// <c>!join</c> does not bring him back.
    /// </summary>
    public void Strike(string user)
    {
        string name = Name(user);
        _struck.Add(name);
        _speakers.Remove(name);
    }

    /// <summary>A viewer said something. That puts him in the pool, unless he has opted out.</summary>
    public void Hear(string user, DateTimeOffset at)
    {
        string name = Name(user);
        if (_out.Contains(name) || _struck.Contains(name))
        {
            return;
        }

        Speaker known = _speakers.GetValueOrDefault(name);
        _speakers[name] = known with { Name = name, SpokeAt = Later(known.SpokeAt, at) };
    }

    /// <summary><c>!join</c>: the viewer is drawn before those who did not ask.</summary>
    /// <returns>
    /// <c>false</c> if he is out and <see cref="ChatTuning.JoinLiftsOptOut"/> is off, or the streamer struck him.
    /// </returns>
    public bool Join(string user, DateTimeOffset at)
    {
        string name = Name(user);
        if (_struck.Contains(name))
        {
            return false;
        }

        if (_out.Contains(name))
        {
            if (!_tuning.JoinLiftsOptOut)
            {
                return false;
            }

            _out.Remove(name);
        }

        Hear(name, at);
        _speakers[name] = _speakers[name] with { JoinedAt = at };
        return true;
    }

    /// <summary><c>!no</c>: the viewer is out until the game closes.</summary>
    public void Leave(string user)
    {
        string name = Name(user);
        _out.Add(name);
        _speakers.Remove(name);
    }

    /// <summary>Everybody who can be drawn at this moment, in a fixed order.</summary>
    /// <param name="now">The session's clock.</param>
    /// <param name="isTaken">
    /// Names that cannot be given, above all those of living warriors: a name belongs to one living man
    /// at a time (GDD §6).
    /// </param>
    public IReadOnlyList<string> Candidates(DateTimeOffset now, Func<string, bool>? isTaken = null) =>
        [.. Eligible(now, isTaken).Select(s => s.Name)];

    /// <summary>
    /// Draws a name for a new recruit. Those whose <c>!join</c> still stands are drawn first, at random
    /// among themselves; the draw spends it.
    /// </summary>
    /// <returns>
    /// <c>null</c> if there is nobody to draw — the caller then uses the Japanese name pool.
    /// </returns>
    public string? Draw(IRandomSource random, DateTimeOffset now, Func<string, bool>? isTaken = null)
    {
        ArgumentNullException.ThrowIfNull(random);

        // Whoever has fallen silent for too long is forgotten here, so a long stream does not pile up.
        foreach (Speaker gone in _speakers.Values.Where(s => !IsFresh(s, now)).ToList())
        {
            _speakers.Remove(gone.Name);
        }

        List<Speaker> eligible = Eligible(now, isTaken);
        List<Speaker> asked = eligible.FindAll(s => HasPriority(s, now));
        List<Speaker> from = asked.Count > 0 ? asked : eligible;
        if (from.Count == 0)
        {
            return null;
        }

        Speaker drawn = from[random.NextInt(from.Count)];
        _speakers[drawn.Name] = drawn with { JoinedAt = null };
        return drawn.Name;
    }

    /// <summary>
    /// Sorted by name: a dictionary promises no order, and the same seed over the same chat must draw
    /// the same viewer.
    /// </summary>
    private List<Speaker> Eligible(DateTimeOffset now, Func<string, bool>? isTaken) =>
        [.. _speakers.Values
            .Where(s => IsFresh(s, now) && Filter.Allows(s.Name) && isTaken?.Invoke(s.Name) != true)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)];

    private bool IsFresh(Speaker speaker, DateTimeOffset now) =>
        now - speaker.SpokeAt <= _tuning.PoolFreshness;

    private bool HasPriority(Speaker speaker, DateTimeOffset now) =>
        speaker.JoinedAt is DateTimeOffset joined && now - joined <= _tuning.JoinPriority;

    private static DateTimeOffset Later(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;

    private static string Name(string user)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(user);
        return user.Trim();
    }

    private readonly record struct Speaker(string Name, DateTimeOffset SpokeAt, DateTimeOffset? JoinedAt);
}
