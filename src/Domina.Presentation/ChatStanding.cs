using System.Globalization;
using Domina.Chat;

namespace Domina.Presentation;

/// <summary>How the connection to chat stands, for the colour of the line that says it.</summary>
public enum ChatMood
{
    /// <summary>Connected and reading.</summary>
    Live,

    /// <summary>On its way up for the first time.</summary>
    Waiting,

    /// <summary>It was there and is gone, or it never came.</summary>
    Lost,
}

/// <summary>The few words the strip has room for.</summary>
/// <param name="Text">The words.</param>
/// <param name="Mood">What they come to.</param>
public readonly record struct ChatMark(string Text, ChatMood Mood);

/// <summary>
/// Says how the connection to chat stands: in a few words on the strip, and in a sentence on the settings sheet.
/// </summary>
/// <remarks>
/// It remembers one thing, whether the channel was ever reached. "Connecting" means something else to a
/// streamer whose chat was there a minute ago than to one who has just typed the name.
/// </remarks>
public sealed class ChatStanding
{
    private ChatSettings _of = ChatSettings.Off;
    private bool _wasLive;

    /// <summary>The words for the strip, short enough for the large letters; <c>null</c> with chat off, and the strip then says nothing.</summary>
    /// <param name="settings">What the streamer has set.</param>
    /// <param name="state">The connection.</param>
    /// <param name="problem">What is wrong now, if anything is.</param>
    public ChatMark? Read(ChatSettings settings, ChatConnectionState state, string? problem)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (_of != settings)
        {
            _of = settings;
            _wasLive = false;
        }

        if (!settings.Enabled)
        {
            return null;
        }

        if (state == ChatConnectionState.Connected)
        {
            _wasLive = true;
            return new ChatMark("chat is live", ChatMood.Live);
        }

        if (state == ChatConnectionState.Stopped)
        {
            return new ChatMark("chat is off", ChatMood.Lost);
        }

        return _wasLive
            ? new ChatMark("chat is lost", ChatMood.Lost)
            : problem is not null
                ? new ChatMark("no chat yet", ChatMood.Lost)
                : new ChatMark("chat is connecting", ChatMood.Waiting);
    }

    /// <summary>The sentence on the settings sheet: how it stands now, or what is wrong now.</summary>
    public static string Explain(ChatSettings settings, ChatConnectionState state, string? problem)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Channel))
        {
            return settings.Enabled ? "No channel yet. Write its name above." : "Off. Nothing is read.";
        }

        if (!TwitchChatSource.TryReadChannel(settings.Channel, out string? channel))
        {
            return "That is not a channel name. It is the last part of the channel's address, "
                + "in letters, figures and _.";
        }

        if (!settings.Enabled)
        {
            return "Off. Nothing is read.";
        }

        return state switch
        {
            ChatConnectionState.Stopped =>
                $"{problem ?? "The connection has ended."} Turn it off and on to try again.",
            _ when problem is not null => problem,
            ChatConnectionState.Connected => $"Live. Reading {channel}.",
            _ => $"Connecting to {channel}.",
        };
    }

    /// <summary>What went wrong earlier and has passed, and what was missed; empty when nothing did.</summary>
    /// <param name="settings">What the streamer has set.</param>
    /// <param name="problem">What is wrong now; it is said above and not said twice.</param>
    /// <param name="last">The last thing that was wrong since chat was turned on.</param>
    /// <param name="dropped">The lines that were lost because they came too fast.</param>
    public static string Trouble(ChatSettings settings, string? problem, string? last, long dropped)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.Enabled)
        {
            return string.Empty;
        }

        List<string> told = [];
        if (last is not null && last != problem)
        {
            told.Add($"Earlier: {last}");
        }

        if (dropped > 0)
        {
            told.Add(dropped == 1
                ? "1 line came too fast to be read."
                : $"{dropped.ToString(CultureInfo.InvariantCulture)} lines came too fast to be read.");
        }

        return string.Join(' ', told);
    }
}

/// <summary>What viewers can type, for the one place it is written down.</summary>
public static class ChatWords
{
    /// <summary>The words as they are typed, and what they do.</summary>
    public static IReadOnlyList<(string Typed, string Does)> All { get; } =
    [
        ("!bushi  !ronin", "For your men in the fight, or against them. When a man is called to the hut, for or against him: one voice each, until the streamer ends the vote."),
        ("!bushi-Kenji  !ronin-Kenji", "The same for one man who is not fighting. It moves his honour a little, and counts once a minute from each viewer."),
        ("!join", "First in line when a man is named after a viewer."),
        ("!no", "No man gets this viewer's name until the game is closed."),
    ];
}
