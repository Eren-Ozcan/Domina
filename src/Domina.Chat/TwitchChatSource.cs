using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Domina.Chat;

/// <summary>What is wrong with the Twitch connection, for the streamer to read.</summary>
public enum TwitchChatProblem
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>The connection failed or dropped. The source keeps trying.</summary>
    ConnectionLost,

    /// <summary>
    /// The server let us in but never confirmed the channel. Twitch says nothing when a channel does not
    /// exist, so a mistyped name looks like this. The source keeps trying.
    /// </summary>
    JoinTimedOut,

    /// <summary>Twitch refused the anonymous login. The source has stopped.</summary>
    LoginRefused,

    /// <summary>The channel is suspended or closed. The source has stopped.</summary>
    ChannelUnavailable,

    /// <summary>Connected, but Twitch refused the tags: messages arrive, Bits cannot be seen.</summary>
    TagsRefused,
}

/// <summary>
/// Twitch chat, read only and without an account (docs/ROADMAP.md 5.3).
/// </summary>
/// <remarks>
/// <para>
/// It speaks IRC over a WebSocket as documented at https://dev.twitch.tv/docs/chat/irc/, with one
/// exception: it logs in with a <c>justinfan</c> name and no token. That anonymous login is widely used
/// but <b>not documented</b>, and Twitch may end it; <see cref="TwitchChatProblem.LoginRefused"/> is how
/// that would show.
/// </para>
/// <para>
/// A Cheer is a chat line with a <c>bits</c> tag, so it arrives here as a <see cref="ChatDonation"/> and
/// not also as a <see cref="ChatMessage"/>.
/// </para>
/// <para>
/// <b>Threads:</b> <see cref="Received"/> and <see cref="StateChanged"/> are raised on a background
/// thread, one at a time. A handler must not wait for <see cref="StopAsync"/>, which waits for the handler.
/// </para>
/// </remarks>
public sealed class TwitchChatSource : IChatSource, IAsyncDisposable
{
    /// <summary>How many message ids are remembered against a line delivered twice.</summary>
    private const int RememberedIds = 2048;

    private readonly string _room;
    private readonly Func<ITwitchTransport> _open;
    private readonly TwitchConnectionTuning _tuning;
    private readonly TimeProvider _time;
    private readonly Func<double> _random;

    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private CancellationTokenSource? _stop;
    private Task _run = Task.CompletedTask;

    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly Queue<string> _seenOrder = new();

    private volatile ChatConnectionState _state = ChatConnectionState.Stopped;
    private volatile TwitchChatProblem _problem = TwitchChatProblem.None;

    /// <summary>Creates a source for one channel. Nothing is connected until it is started.</summary>
    /// <param name="channel">The channel's login name, as in its address.</param>
    /// <param name="open">Makes the connection for each attempt; Twitch's own server by default.</param>
    /// <param name="tuning">The waits.</param>
    /// <param name="time">The clock events are stamped with and waits are measured on.</param>
    /// <param name="random">Draws from 0 up to 1 for the spread of the waits and the anonymous name.</param>
    /// <exception cref="ArgumentException">The name cannot be a Twitch channel.</exception>
    public TwitchChatSource(
        string channel,
        Func<ITwitchTransport>? open = null,
        TwitchConnectionTuning? tuning = null,
        TimeProvider? time = null,
        Func<double>? random = null)
    {
        if (!TryReadChannel(channel, out string? name))
        {
            throw new ArgumentException("Not a Twitch channel name.", nameof(channel));
        }

        Channel = name;
        _room = "#" + name;
        _open = open ?? (static () => new TwitchWebSocketTransport());
        _tuning = tuning ?? TwitchConnectionTuning.Default;
        _time = time ?? TimeProvider.System;

        // Not the fight's seeded stream: nothing drawn here reaches the game.
        _random = random ?? Random.Shared.NextDouble;
    }

    /// <summary>The channel being read, in lower case.</summary>
    public string Channel { get; }

    /// <inheritdoc />
    public ChatPlatform Platform => ChatPlatform.Twitch;

    /// <inheritdoc />
    /// <remarks><see cref="ChatConnectionState.Connected"/> means the channel was joined, not only reached.</remarks>
    public ChatConnectionState State => _state;

    /// <summary>What is wrong, if anything. Set before the state it explains.</summary>
    public TwitchChatProblem Problem => _problem;

    /// <inheritdoc />
    public event Action<ChatEvent>? Received;

    /// <summary>Raised when <see cref="State"/> changes, on whatever thread changed it.</summary>
    public event Action<ChatConnectionState>? StateChanged;

    /// <summary>
    /// Reads a channel name as a streamer may type it: any case, with or without <c>#</c> or <c>@</c>.
    /// </summary>
    /// <remarks>
    /// Letters, digits and underscores, 25 at most. The check also keeps a space, a comma or a line break
    /// from turning the name into a second channel or a second command.
    /// </remarks>
    /// <returns><c>false</c> if it cannot be a channel name.</returns>
    public static bool TryReadChannel(string? typed, [NotNullWhen(true)] out string? channel)
    {
        channel = null;

        string name = (typed ?? string.Empty).Trim();
        if (name.StartsWith('#') || name.StartsWith('@'))
        {
            name = name[1..];
        }

        if (name.Length is < 1 or > 25 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
        {
            return false;
        }

        channel = name.ToLowerInvariant();
        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The token cancels only the starting; <see cref="StopAsync"/> ends the connection. Starting a source
    /// that is running does nothing.
    /// </remarks>
    public async Task StartAsync(CancellationToken cancellation)
    {
        await _lifecycle.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            if (_state != ChatConnectionState.Stopped)
            {
                return;
            }

            // A source that gave up by itself says so just before its task ends.
            await _run.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            _stop?.Dispose();
            _stop = new CancellationTokenSource();

            _problem = TwitchChatProblem.None;
            SetState(ChatConnectionState.Connecting);

            CancellationToken stop = _stop.Token;
            _run = Task.Run(() => RunAsync(stop), CancellationToken.None);
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <inheritdoc />
    public async Task StopAsync()
    {
        await _lifecycle.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_stop is null)
            {
                return;
            }

            await _stop.CancelAsync().ConfigureAwait(false);
            await _run.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            _stop.Dispose();
            _stop = null;
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Stops the source.</summary>
    public async ValueTask DisposeAsync() => await StopAsync().ConfigureAwait(false);

    private async Task RunAsync(CancellationToken stop)
    {
        int retries = 0;
        try
        {
            while (true)
            {
                Session session = new("justinfan" + Draw(10_000, 100_000).ToString(CultureInfo.InvariantCulture));
                await ListenAsync(session, stop).ConfigureAwait(false);
                stop.ThrowIfCancellationRequested();

                if (session.GaveUp)
                {
                    return;
                }

                if (session.JoinedAt is DateTimeOffset joined
                    && _time.GetUtcNow() - joined >= _tuning.StableAfter)
                {
                    retries = 0;
                }

                SetState(ChatConnectionState.Connecting);
                await Task.Delay(RetryDelay(retries++), _time, stop).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // Stopped: the way out, not a failure.
        }
        finally
        {
            SetState(ChatConnectionState.Stopped);
        }
    }

    /// <summary>One connection, from opening it to losing it. It leaves the reason in <see cref="Problem"/>.</summary>
    private async Task ListenAsync(Session session, CancellationToken stop)
    {
        using CancellationTokenSource deadline = new(_tuning.JoinTimeout, _time);
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(stop, deadline.Token);

        try
        {
            await using ITwitchTransport transport = _open();
            await transport.ConnectAsync(either.Token).ConfigureAwait(false);

            // Tags carry the display name and the Bits; Twitch gives them only together with commands,
            // which is also what brings RECONNECT and NOTICE. No PASS: there is no token to send.
            await transport.SendAsync("CAP REQ :twitch.tv/tags twitch.tv/commands", either.Token).ConfigureAwait(false);
            await transport.SendAsync("NICK " + session.Nick, either.Token).ConfigureAwait(false);

            TwitchLineBuffer lines = new();
            byte[] buffer = new byte[8192];
            while (!session.Over)
            {
                int read = await transport.ReceiveAsync(buffer, either.Token).ConfigureAwait(false);
                if (read == 0)
                {
                    _problem = TwitchChatProblem.ConnectionLost;
                    return;
                }

                foreach (string line in lines.Append(buffer.AsSpan(0, read)))
                {
                    stop.ThrowIfCancellationRequested();
                    if (TwitchIrcLine.TryParse(line, out TwitchIrcLine? parsed)
                        && Answer(parsed, session) is string answer)
                    {
                        await transport.SendAsync(answer, either.Token).ConfigureAwait(false);
                    }
                }

                if (session.JoinedAt is not null)
                {
                    deadline.CancelAfter(_tuning.SilenceTimeout);
                }
            }
        }
        catch (Exception) when (!stop.IsCancellationRequested)
        {
            // Whatever a socket throws, the answer is the same: this connection is over, take a new one.
            _problem = session.JoinedAt is null && session.Welcomed && deadline.IsCancellationRequested
                ? TwitchChatProblem.JoinTimedOut
                : TwitchChatProblem.ConnectionLost;
        }
        catch (Exception)
        {
            // Torn down by the stop; the caller sees the token.
        }
    }

    /// <summary>Acts on one line.</summary>
    /// <returns>The line to send back, if it asks for one.</returns>
    private string? Answer(TwitchIrcLine line, Session session)
    {
        switch (line.Command)
        {
            case "PING":
                return "PONG :" + line.Parameter(0);

            case "001":
                session.Welcomed = true;
                return "JOIN " + _room;

            case "CAP" when line.Parameter(1) == "NAK":
                session.TagsRefused = true;
                break;

            case "JOIN" when line.Login.Equals(session.Nick, StringComparison.OrdinalIgnoreCase)
                    && line.Parameter(0) == _room:
            case "366" when line.Parameter(1) == _room:
                Joined(session);
                break;

            case "NOTICE":
                Notice(line, session);
                break;

            case "RECONNECT":
                // Sent before maintenance; the server hangs up at a time of its own choosing.
                _problem = TwitchChatProblem.None;
                session.Over = true;
                break;

            case "PRIVMSG" when line.Parameter(0) == _room:
                Deliver(line);
                break;
        }

        return null;
    }

    private void Joined(Session session)
    {
        if (session.JoinedAt is not null)
        {
            return;
        }

        session.JoinedAt = _time.GetUtcNow();
        _problem = session.TagsRefused ? TwitchChatProblem.TagsRefused : TwitchChatProblem.None;
        SetState(ChatConnectionState.Connected);
    }

    /// <summary>
    /// The refusals that trying again will not change. The two login texts carry no id, so they are
    /// matched by their documented wording.
    /// </summary>
    private void Notice(TwitchIrcLine line, Session session)
    {
        TwitchChatProblem problem = line.Tag("msg-id") switch
        {
            "msg_channel_suspended" or "tos_ban" => TwitchChatProblem.ChannelUnavailable,
            _ when line.Parameter(0) == "*"
                && line.Parameter(1) is "Login authentication failed" or "Improperly formatted auth" =>
                TwitchChatProblem.LoginRefused,
            _ => TwitchChatProblem.None,
        };

        if (problem != TwitchChatProblem.None)
        {
            _problem = problem;
            session.GaveUp = true;
            session.Over = true;
        }
    }

    private void Deliver(TwitchIrcLine line)
    {
        // In a Shared Chat, the other channels' lines are copied into this one. They were not said, and
        // their Bits were not given, here.
        string source = line.Tag("source-room-id");
        if (source.Length > 0 && source != line.Tag("room-id"))
        {
            return;
        }

        // The server may send a line again if it thinks we missed it; a Cheer must not count twice.
        if (!Remember(line.Tag("id")))
        {
            return;
        }

        string display = line.Tag("display-name").Trim();
        string user = display.Length > 0 ? display : line.Login;
        if (user.Length == 0)
        {
            return;
        }

        string text = WithoutAction(line.Parameter(1));
        DateTimeOffset at = _time.GetUtcNow();

        bool cheered = int.TryParse(
            line.Tag("bits"), NumberStyles.None, CultureInfo.InvariantCulture, out int bits) && bits > 0;

        Received?.Invoke(cheered
            ? new ChatDonation(ChatPlatform.Twitch, user, at, bits, WithoutLeadingCheers(text))
            : new ChatMessage(ChatPlatform.Twitch, user, at, text));
    }

    /// <summary><c>/me</c> arrives wrapped in a marker; what was typed is inside it.</summary>
    private static string WithoutAction(string text)
    {
        const string Marker = "\u0001ACTION ";
        return text.StartsWith(Marker, StringComparison.Ordinal)
            ? text[Marker.Length..].TrimEnd('\u0001')
            : text;
    }

    /// <summary>
    /// A Cheer usually opens with its cheermotes (<c>Cheer100 !no</c>). They are the payment and not the
    /// words, and a command is only read at the start of a line, so a <c>!no</c> behind one would be lost.
    /// </summary>
    /// <remarks>
    /// A cheermote is one word of letters and digits that ends in its amount. The names are Twitch's to
    /// change, so the shape is matched and not a list; only words at the front are dropped.
    /// </remarks>
    private static string WithoutLeadingCheers(string text)
    {
        string rest = text.TrimStart();
        while (rest.Length > 0)
        {
            int space = rest.IndexOf(' ', StringComparison.Ordinal);
            string word = space < 0 ? rest : rest[..space];
            if (!char.IsAsciiDigit(word[^1])
                || !word.All(char.IsAsciiLetterOrDigit)
                || !word.Any(char.IsAsciiLetter))
            {
                break;
            }

            rest = space < 0 ? string.Empty : rest[space..].TrimStart();
        }

        return rest;
    }

    /// <summary>Notes a message id. A line without one cannot be recognised and always passes.</summary>
    private bool Remember(string id)
    {
        if (id.Length == 0)
        {
            return true;
        }

        if (!_seen.Add(id))
        {
            return false;
        }

        _seenOrder.Enqueue(id);
        if (_seenOrder.Count > RememberedIds)
        {
            _seen.Remove(_seenOrder.Dequeue());
        }

        return true;
    }

    /// <summary>
    /// Doubles with each retry up to the ceiling, then takes between half and all of it, so that the games
    /// dropped together by one server do not all come back in the same instant.
    /// </summary>
    private TimeSpan RetryDelay(int retries)
    {
        TimeSpan grown = _tuning.FirstRetry * Math.Pow(2, Math.Min(retries, 30));
        TimeSpan ceiling = grown < _tuning.LongestRetry ? grown : _tuning.LongestRetry;
        return ceiling * (0.5 + (0.5 * _random()));
    }

    private int Draw(int from, int below) => from + (int)(_random() * (below - from));

    private void SetState(ChatConnectionState state)
    {
        if (_state != state)
        {
            _state = state;
            StateChanged?.Invoke(state);
        }
    }

    /// <summary>What is known about the connection being listened to.</summary>
    private sealed class Session(string nick)
    {
        public string Nick { get; } = nick;

        /// <summary>The login was accepted.</summary>
        public bool Welcomed { get; set; }

        public bool TagsRefused { get; set; }

        public DateTimeOffset? JoinedAt { get; set; }

        /// <summary>Leave this connection.</summary>
        public bool Over { get; set; }

        /// <summary>And do not take another.</summary>
        public bool GaveUp { get; set; }
    }
}
