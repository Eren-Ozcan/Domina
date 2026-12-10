namespace Domina.Chat;

/// <summary>The waits of the Twitch connection.</summary>
/// <remarks>
/// Twitch allows 20 joins and 20 logins in ten seconds (https://dev.twitch.tv/docs/chat/#rate-limits).
/// One channel with these waits stays far below both.
/// </remarks>
public sealed record TwitchConnectionTuning
{
    /// <summary>The longest wait before the first reconnection; it doubles with each one after it.</summary>
    public TimeSpan FirstRetry { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>The wait never grows past this.</summary>
    public TimeSpan LongestRetry { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How long a connection has to hold before the next wait starts again from
    /// <see cref="FirstRetry"/>. Without it, a server that drops us on arrival would be tried every second.
    /// </summary>
    public TimeSpan StableAfter { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>How long connecting, logging in and joining may take together.</summary>
    public TimeSpan JoinTimeout { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How long the server may say nothing at all before the connection is taken for dead. Its own PINGs
    /// break the silence of an empty chat; Twitch does not document how often they come, so this is long.
    /// </summary>
    public TimeSpan SilenceTimeout { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>The defaults.</summary>
    public static TwitchConnectionTuning Default { get; } = new();
}
