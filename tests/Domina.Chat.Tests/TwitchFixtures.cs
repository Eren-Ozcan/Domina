using System.Collections.Concurrent;
using System.Text;
using System.Threading.Channels;

namespace Domina.Chat.Tests;

/// <summary>A clock whose timers fire only when the test moves it.</summary>
internal sealed class TimerClock : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _now = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow()
    {
        lock (_gate)
        {
            return _now;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ManualTimer timer = new(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Is a timer waiting that was last set to exactly this long?</summary>
    public bool Waits(TimeSpan due)
    {
        lock (_gate)
        {
            return _timers.Any(t => t.Set == due);
        }
    }

    public void Advance(TimeSpan by)
    {
        List<ManualTimer> due;
        lock (_gate)
        {
            _now += by;
            due = _timers.Where(t => t.DueAt <= _now).ToList();
            _timers.RemoveAll(due.Contains);
        }

        foreach (ManualTimer timer in due)
        {
            timer.Fire();
        }
    }

    private sealed class ManualTimer(TimerClock clock, TimerCallback callback, object? state) : ITimer
    {
        public TimeSpan Set { get; private set; }

        public DateTimeOffset DueAt { get; private set; }

        public void Fire() => callback(state);

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (clock._gate)
            {
                clock._timers.Remove(this);
                if (dueTime != Timeout.InfiniteTimeSpan)
                {
                    Set = dueTime;
                    DueAt = clock._now + dueTime;
                    clock._timers.Add(this);
                }
            }

            return true;
        }

        public void Dispose()
        {
            lock (clock._gate)
            {
                clock._timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>A server the test plays by hand: it feeds bytes in and reads what the source sent.</summary>
internal sealed class ScriptedTransport : ITwitchTransport
{
    private readonly Channel<byte[]> _incoming = Channel.CreateUnbounded<byte[]>();
    private readonly Channel<string> _sent = Channel.CreateUnbounded<string>();

    /// <summary>Thrown by the connection attempt, if set.</summary>
    public Exception? Refusal { get; init; }

    public bool Disposed { get; private set; }

    public Task ConnectAsync(CancellationToken cancellation) =>
        Refusal is null ? Task.CompletedTask : Task.FromException(Refusal);

    public Task SendAsync(string line, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        _sent.Writer.TryWrite(line);
        return Task.CompletedTask;
    }

    public async ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellation)
    {
        if (!await _incoming.Reader.WaitToReadAsync(cancellation))
        {
            return 0;
        }

        Assert.True(_incoming.Reader.TryRead(out byte[]? bytes));
        bytes.CopyTo(buffer);
        return bytes.Length;
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        return ValueTask.CompletedTask;
    }

    /// <summary>The server sends whole lines, all in one frame.</summary>
    public void Send(params string[] lines) =>
        SendBytes(Encoding.UTF8.GetBytes(string.Concat(lines.Select(l => l + "\r\n"))));

    public void SendBytes(byte[] bytes) => _incoming.Writer.TryWrite(bytes);

    /// <summary>The server closes the connection.</summary>
    public void Close() => _incoming.Writer.TryComplete();

    /// <summary>The network fails under a read.</summary>
    public void Break() => _incoming.Writer.TryComplete(new IOException("The network is gone."));

    /// <summary>The next line the source sent.</summary>
    public Task<string> NextSent() => _sent.Reader.ReadAsync().AsTask().WaitAsync(TwitchBench.Patience);

    public bool SentNothingMore => !_sent.Reader.TryPeek(out _);
}

/// <summary>A source on a scripted network and a hand-moved clock.</summary>
internal sealed class TwitchBench : IAsyncDisposable
{
    /// <summary>Only a hung test waits this long; no passing test waits on real time.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly Channel<ScriptedTransport> _opened = Channel.CreateUnbounded<ScriptedTransport>();
    private readonly Channel<ChatEvent> _received = Channel.CreateUnbounded<ChatEvent>();

    public TwitchBench(double random = 0, Func<ScriptedTransport>? make = null)
    {
        Source = new TwitchChatSource(
            "Dojo",
            () =>
            {
                ScriptedTransport transport = make?.Invoke() ?? new ScriptedTransport();
                _opened.Writer.TryWrite(transport);
                return transport;
            },
            time: Clock,
            random: () => random);
        Source.Received += e => _received.Writer.TryWrite(e);
        Source.StateChanged += States.Enqueue;
    }

    public TimerClock Clock { get; } = new();

    public TwitchChatSource Source { get; }

    public ConcurrentQueue<ChatConnectionState> States { get; } = new();

    public bool ReceivedNothingMore => !_received.Reader.TryPeek(out _);

    /// <summary>The next connection the source opens.</summary>
    public Task<ScriptedTransport> NextConnection() => _opened.Reader.ReadAsync().AsTask().WaitAsync(Patience);

    public bool OpenedNothingMore => !_opened.Reader.TryPeek(out _);

    public Task<ChatEvent> NextEvent() => _received.Reader.ReadAsync().AsTask().WaitAsync(Patience);

    /// <summary>Starts the source and walks the first connection through to the joined channel.</summary>
    public async Task<ScriptedTransport> Join()
    {
        await Source.StartAsync(CancellationToken.None);
        return await JoinNext();
    }

    /// <summary>Walks the next connection through to the joined channel.</summary>
    public async Task<ScriptedTransport> JoinNext()
    {
        ScriptedTransport server = await NextConnection();
        string nick = await Welcome(server);
        server.Send($":{nick}!{nick}@{nick}.tmi.twitch.tv JOIN #dojo");
        await Until(() => Source.State == ChatConnectionState.Connected);
        return server;
    }

    /// <summary>Takes the login and answers it, up to the source's JOIN.</summary>
    /// <returns>The anonymous name it logged in with.</returns>
    public static async Task<string> Welcome(ScriptedTransport server)
    {
        Assert.Equal("CAP REQ :twitch.tv/tags twitch.tv/commands", await server.NextSent());
        string login = await server.NextSent();
        Assert.Matches("^NICK justinfan[0-9]{5}$", login);
        string nick = login["NICK ".Length..];

        server.Send(
            ":tmi.twitch.tv CAP * ACK :twitch.tv/tags twitch.tv/commands",
            $":tmi.twitch.tv 001 {nick} :Welcome, GLHF!");
        Assert.Equal("JOIN #dojo", await server.NextSent());
        return nick;
    }

    /// <summary>Lets the source's thread run until something is true.</summary>
    public static async Task Until(Func<bool> condition)
    {
        long start = Environment.TickCount64;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 - start < Patience.TotalMilliseconds, "It never happened.");
            // Polling, so the source's thread gets the processor; the tested waits run on the clock.
            await Task.Delay(1);
        }
    }

    /// <summary>Waits for the source to begin a wait of this length, then lets it pass.</summary>
    public async Task PassWait(TimeSpan due)
    {
        await Until(() => Clock.Waits(due));
        Clock.Advance(due);
    }

    public async ValueTask DisposeAsync() => await Source.DisposeAsync();
}
