using System.Net.WebSockets;
using System.Text;

namespace Domina.Chat;

/// <summary>
/// One connection to the Twitch chat server, seen as lines out and bytes in. It is used once: a
/// reconnection takes a new one.
/// </summary>
/// <remarks>
/// It exists so that <see cref="TwitchChatSource"/> can be tested without a network. It knows nothing of
/// the protocol, not even where a line ends: a read may hold half a line, or several.
/// </remarks>
public interface ITwitchTransport : IAsyncDisposable
{
    /// <summary>Opens the connection.</summary>
    Task ConnectAsync(CancellationToken cancellation);

    /// <summary>Sends one line; the transport adds the line ending.</summary>
    Task SendAsync(string line, CancellationToken cancellation);

    /// <summary>Waits for bytes and reads them into the buffer.</summary>
    /// <returns>How many bytes were read; zero once the server has closed the connection.</returns>
    ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellation);
}

/// <summary>The real connection: Twitch's IRC server over a secure WebSocket.</summary>
/// <remarks>
/// The address is the documented one (https://dev.twitch.tv/docs/chat/irc/, "Connecting to the Twitch IRC
/// Server").
/// </remarks>
public sealed class TwitchWebSocketTransport : ITwitchTransport
{
    /// <summary>Where the chat server listens.</summary>
    public static readonly Uri Endpoint = new("wss://irc-ws.chat.twitch.tv:443");

    private readonly ClientWebSocket _socket = new();

    /// <inheritdoc />
    public Task ConnectAsync(CancellationToken cancellation) => _socket.ConnectAsync(Endpoint, cancellation);

    /// <inheritdoc />
    public Task SendAsync(string line, CancellationToken cancellation) =>
        _socket.SendAsync(
            Encoding.UTF8.GetBytes(line + "\r\n"),
            WebSocketMessageType.Text,
            endOfMessage: true,
            cancellation);

    /// <inheritdoc />
    public async ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellation)
    {
        while (true)
        {
            ValueWebSocketReceiveResult read =
                await _socket.ReceiveAsync(buffer, cancellation).ConfigureAwait(false);

            if (read.MessageType == WebSocketMessageType.Close)
            {
                return 0;
            }

            // An empty frame is legal and is not the end.
            if (read.Count > 0)
            {
                return read.Count;
            }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
