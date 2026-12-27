using Domina.Chat;
using Domina.Presentation.Text;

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
            return new ChatMark(ChatStandingText.Live.ToString(), ChatMood.Live);
        }

        if (state == ChatConnectionState.Stopped)
        {
            return new ChatMark(ChatStandingText.Off.ToString(), ChatMood.Lost);
        }

        return _wasLive
            ? new ChatMark(ChatStandingText.Lost.ToString(), ChatMood.Lost)
            : problem is not null
                ? new ChatMark(ChatStandingText.NotYet.ToString(), ChatMood.Lost)
                : new ChatMark(ChatStandingText.Connecting.ToString(), ChatMood.Waiting);
    }

    /// <summary>The sentence on the settings sheet: how it stands now, or what is wrong now.</summary>
    public static string Explain(ChatSettings settings, ChatConnectionState state, string? problem)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(settings.Channel))
        {
            return (settings.Enabled ? ChatStandingText.NoChannel : ChatStandingText.NothingRead).ToString();
        }

        if (!TwitchChatSource.TryReadChannel(settings.Channel, out string? channel))
        {
            return ChatStandingText.NotAChannel.ToString();
        }

        if (!settings.Enabled)
        {
            return ChatStandingText.NothingRead.ToString();
        }

        return state switch
        {
            ChatConnectionState.Stopped when problem is null => ChatStandingText.Stopped.ToString(),
            ChatConnectionState.Stopped => ChatStandingText.StoppedFor.With(("problem", problem)),
            _ when problem is not null => problem,
            ChatConnectionState.Connected => ChatStandingText.Reading.With(("channel", channel)),
            _ => ChatStandingText.ConnectingTo.With(("channel", channel)),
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
            told.Add(ChatStandingText.Earlier.With(("problem", last)));
        }

        if (dropped > 0)
        {
            told.Add(ChatStandingText.Dropped.With(("n", dropped)));
        }

        return string.Join(' ', told);
    }

    /// <summary>The sentence for a trouble of the connection; <c>null</c> where there is none.</summary>
    public static string? Say(ChatTrouble? trouble) => trouble switch
    {
        null => null,
        ChatTrouble.BadChannelName => ChatStandingText.BadChannel.ToString(),
        ChatTrouble.NotStarted => ChatStandingText.NotStarted.ToString(),
        ChatTrouble.ConnectionLost => ChatStandingText.ConnectionLost.ToString(),
        ChatTrouble.JoinTimedOut => ChatStandingText.JoinTimedOut.ToString(),
        ChatTrouble.LoginRefused => ChatStandingText.LoginRefused.ToString(),
        ChatTrouble.ChannelUnavailable => ChatStandingText.ChannelUnavailable.ToString(),
        ChatTrouble.TagsRefused => ChatStandingText.TagsRefused.ToString(),
        _ => ChatStandingText.Unknown.ToString(),
    };

    /// <summary>Why a word for the streamer's list is refused; <c>null</c> where it is not.</summary>
    public static string? Say(UsernameRefusal? refusal) => refusal switch
    {
        null => null,
        UsernameRefusal.Empty => ChatStandingText.EmptyWord.ToString(),
        UsernameRefusal.TooLong => ChatStandingText.WordTooLong.With(("n", UsernameFilter.LongestEntry)),
        _ => ChatStandingText.NoLetter.ToString(),
    };
}

/// <summary>One line of the list of what viewers can type.</summary>
/// <param name="Typed">The words as they are typed.</param>
/// <param name="Does">What they do.</param>
/// <param name="Switch">What turns them off; <c>null</c> for a word that is always answered.</param>
/// <param name="Instead">What happens without them, for the list to say while they are off.</param>
public readonly record struct ChatWord(string Typed, string Does, ChatCommands? Switch = null, string Instead = "")
{
    /// <summary>Is it answered while these are on?</summary>
    public bool IsOn(ChatCommands on) => Switch is not ChatCommands needed || on.HasFlag(needed);

    /// <summary>What the list says of it now.</summary>
    public string Says(ChatCommands on) => IsOn(on) ? Does : ChatStandingText.SwitchedOff.With(("instead", Instead));
}

/// <summary>What viewers can type, for the one place it is written down.</summary>
public static class ChatWords
{
    /// <summary>The words as they are typed, and what they do.</summary>
    /// <remarks>Made anew each time it is asked for: a list kept would keep the first language.</remarks>
    public static IReadOnlyList<ChatWord> All =>
    [
        new(
            "!bushi  !ronin",
            ChatStandingText.Voices.ToString(),
            ChatCommands.Voices,
            ChatStandingText.VoicesOff.ToString()),
        new(
            "!bushi-Kenji  !ronin-Kenji",
            ChatStandingText.NamedVoices.ToString(),
            ChatCommands.NamedVoices,
            ChatStandingText.NamedVoicesOff.ToString()),
        new(
            "!join",
            ChatStandingText.Join.ToString(),
            ChatCommands.Join,
            ChatStandingText.JoinOff.ToString()),
        new("!no", ChatStandingText.No.ToString()),
    ];

    /// <summary>What the button that opens the list says: with a word switched off, how many are.</summary>
    public static string Title(ChatCommands on)
    {
        int off = All.Count(word => !word.IsOn(on));
        return off == 0
            ? ChatStandingText.Title.ToString()
            : ChatStandingText.TitleWithOff.With(("n", off));
    }
}
