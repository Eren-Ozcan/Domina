namespace Domina.Chat;

/// <summary>The commands the streamer can switch off, and any number of them together.</summary>
/// <remarks>
/// <para>
/// <c>!bushi</c> and <c>!ronin</c> are one switch and not two: they are the two answers to one question. With one of
/// them alone every fight would be praised or every man condemned, and the count would mean nothing.
/// </para>
/// <para>
/// <c>!no</c> is not among them. It is a viewer's way out of the pool his name is drawn from, and no setting takes
/// that from him.
/// </para>
/// </remarks>
[Flags]
public enum ChatCommands
{
    /// <summary>Nothing but <c>!no</c>.</summary>
    None = 0,

    /// <summary><c>!bushi</c> and <c>!ronin</c>, over the fight and in the vote on a man.</summary>
    Voices = 1,

    /// <summary><c>!bushi-&lt;name&gt;</c> and <c>!ronin-&lt;name&gt;</c>.</summary>
    NamedVoices = 2,

    /// <summary><c>!join</c>.</summary>
    Join = 4,

    /// <summary>Every command, as the game came.</summary>
    All = Voices | NamedVoices | Join,
}

/// <summary>Which switch a command is under, and how the switches are kept.</summary>
public static class ChatCommandSwitches
{
    /// <summary>The switches there are, one command or one pair each.</summary>
    public static IReadOnlyList<ChatCommands> Each { get; } =
        [ChatCommands.Voices, ChatCommands.NamedVoices, ChatCommands.Join];

    /// <summary>The switch a command is under; <c>null</c> for <c>!no</c>, which has none.</summary>
    public static ChatCommands? Of(ChatCommand command) => command.Verb switch
    {
        ChatVerb.Join => ChatCommands.Join,
        ChatVerb.Bushi or ChatVerb.Ronin => command.Target is null ? ChatCommands.Voices : ChatCommands.NamedVoices,
        _ => null,
    };

    /// <summary>Does the game answer to this command while these are on?</summary>
    public static bool Answers(this ChatCommands on, ChatCommand command) =>
        Of(command) is not ChatCommands needed || on.HasFlag(needed);

    /// <summary>The words the switched-off ones are kept under in a file.</summary>
    /// <remarks>What is off is written and not what is on, so a command the game learns later comes switched on.</remarks>
    public static string[] WriteOff(ChatCommands on) => [.. Each.Where(one => !on.HasFlag(one)).Select(Word)];

    /// <summary>What is on when a file says these are off. A word that is no command's switches nothing.</summary>
    public static ChatCommands ReadOff(IEnumerable<string> off)
    {
        ArgumentNullException.ThrowIfNull(off);

        HashSet<string> words = [.. off];
        return Each.Where(one => !words.Contains(Word(one))).Aggregate(ChatCommands.None, (on, one) => on | one);
    }

    private static string Word(ChatCommands one) => one switch
    {
        ChatCommands.Voices => "voices",
        ChatCommands.NamedVoices => "named_voices",
        _ => "join",
    };
}
