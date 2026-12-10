namespace Domina.Chat;

/// <summary>What the streamer sets about chat. Plain data, for the game to store beside its other settings.</summary>
/// <remarks>
/// There is nothing secret in it: the channel's name is public, and reading it needs no account.
/// </remarks>
public sealed record ChatSettings
{
    /// <summary>Does the game listen to chat? Off until the streamer turns it on.</summary>
    public bool Enabled { get; init; }

    /// <summary>The channel, as the streamer typed it. It is read when chat is connected.</summary>
    public string Channel { get; init; } = string.Empty;

    /// <summary>Chat off.</summary>
    public static ChatSettings Off { get; } = new();
}
