namespace Domina.Chat;

/// <summary>
/// A chat platform's connection, behind one shape (docs/ROADMAP.md 5.1).
/// </summary>
/// <remarks>
/// <para>
/// A source only <b>delivers</b>: it turns the platform's traffic into <see cref="ChatEvent"/>s and hands
/// them to <see cref="Received"/>. It decides nothing about the game — who joins the pool, what a command
/// does, how much a donation is worth all live above it, so that Twitch, Kick and a test obey the same
/// rules.
/// </para>
/// <para>
/// <b>Threads:</b> a real source receives on a network thread, so <see cref="Received"/> may be raised
/// on any thread. Nothing in the game may be touched from the handler; it is wired to a
/// <see cref="ChatInbox"/>, which the game loop drains on its own thread.
/// </para>
/// </remarks>
public interface IChatSource
{
    /// <summary>The platform this source speaks to.</summary>
    ChatPlatform Platform { get; }

    /// <summary>The connection as it stands.</summary>
    ChatConnectionState State { get; }

    /// <summary>Raised for every event, on whatever thread the source received it.</summary>
    event Action<ChatEvent>? Received;

    /// <summary>Connects and starts delivering. Returns once the source is started, not once connected.</summary>
    Task StartAsync(CancellationToken cancellation);

    /// <summary>Disconnects. No event is raised after this completes.</summary>
    Task StopAsync();
}
