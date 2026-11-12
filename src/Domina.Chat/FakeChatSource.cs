namespace Domina.Chat;

/// <summary>
/// A chat with no network behind it, for tests and development (docs/ROADMAP.md 5.1).
/// </summary>
/// <remarks>
/// Every chat mechanic must be workable without a live stream — otherwise each one waits on a streamer.
/// This source is driven by hand (<see cref="Say"/>, <see cref="Donate"/>) and raises the same events a
/// real one would, on the caller's thread.
/// </remarks>
public sealed class FakeChatSource : IChatSource
{
    private readonly TimeProvider _time;

    /// <summary>Creates a fake chat. The clock defaults to the system's.</summary>
    public FakeChatSource(TimeProvider? time = null) => _time = time ?? TimeProvider.System;

    /// <inheritdoc />
    public ChatPlatform Platform => ChatPlatform.Fake;

    /// <inheritdoc />
    public ChatConnectionState State { get; private set; } = ChatConnectionState.Stopped;

    /// <inheritdoc />
    public event Action<ChatEvent>? Received;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        State = ChatConnectionState.Connected;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync()
    {
        State = ChatConnectionState.Stopped;
        return Task.CompletedTask;
    }

    /// <summary>A viewer types a line. Nothing is delivered while the source is stopped.</summary>
    public void Say(string user, string text) =>
        Raise(new ChatMessage(ChatPlatform.Fake, user, _time.GetUtcNow(), text));

    /// <summary>A viewer donates. Nothing is delivered while the source is stopped.</summary>
    public void Donate(string user, int amount, string text = "")
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(amount, 1);
        Raise(new ChatDonation(ChatPlatform.Fake, user, _time.GetUtcNow(), amount, text));
    }

    private void Raise(ChatEvent chatEvent)
    {
        if (State == ChatConnectionState.Connected)
        {
            Received?.Invoke(chatEvent);
        }
    }
}
