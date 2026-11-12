namespace Domina.Chat;

/// <summary>Where a chat event came from.</summary>
public enum ChatPlatform
{
    /// <summary>A scripted chat for tests and development (<see cref="FakeChatSource"/>).</summary>
    Fake,

    /// <summary>Twitch chat.</summary>
    Twitch,

    /// <summary>Kick chat.</summary>
    Kick,
}

/// <summary>
/// Something a viewer did in chat, in the platform-independent shape the game reads (docs/ROADMAP.md 5.1).
/// </summary>
/// <param name="Platform">The platform it came from.</param>
/// <param name="User">The viewer's display name, as the platform gave it.</param>
/// <param name="At">When the source received it.</param>
public abstract record ChatEvent(ChatPlatform Platform, string User, DateTimeOffset At);

/// <summary>A line typed in chat. Commands (<c>!join</c>, <c>!bushi</c> …) arrive as plain messages.</summary>
/// <param name="Platform">The platform it came from.</param>
/// <param name="User">The viewer's display name.</param>
/// <param name="At">When the source received it.</param>
/// <param name="Text">The line as typed.</param>
public sealed record ChatMessage(ChatPlatform Platform, string User, DateTimeOffset At, string Text)
    : ChatEvent(Platform, User, At);

/// <summary>
/// A donation through the platform's own system — Twitch Bits or Kick's Kicks (GDD §8, "Summon a Hero").
/// </summary>
/// <remarks>
/// The amount is kept in the platform's own unit. Turning Bits and Kicks into one scale is a decision
/// of the Kick adapter (docs/ROADMAP.md 5.4), not of this type.
/// </remarks>
/// <param name="Platform">The platform it came from.</param>
/// <param name="User">The viewer's display name.</param>
/// <param name="At">When the source received it.</param>
/// <param name="Amount">How much, in the platform's unit.</param>
/// <param name="Text">The message sent with the donation, if any.</param>
public sealed record ChatDonation(ChatPlatform Platform, string User, DateTimeOffset At, int Amount, string Text)
    : ChatEvent(Platform, User, At);

/// <summary>The state of a source's connection, shown to the streamer.</summary>
public enum ChatConnectionState
{
    /// <summary>Not started, or stopped.</summary>
    Stopped,

    /// <summary>Connecting, or reconnecting after a drop.</summary>
    Connecting,

    /// <summary>Connected and receiving.</summary>
    Connected,
}
