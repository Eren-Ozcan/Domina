using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Domina.Chat;

/// <summary>
/// One line of the Twitch IRC server, taken apart: <c>@tags :prefix COMMAND params :text</c>.
/// </summary>
/// <remarks>
/// Tags follow the IRCv3 message-tags specification (https://ircv3.net/specs/extensions/message-tags),
/// escapes included. Nothing the server sends makes this throw: a line that does not read is refused.
/// </remarks>
public sealed class TwitchIrcLine
{
    private readonly Dictionary<string, string> _tags;

    private TwitchIrcLine(
        Dictionary<string, string> tags, string prefix, string command, IReadOnlyList<string> parameters)
    {
        _tags = tags;
        Prefix = prefix;
        Command = command;
        Parameters = parameters;
    }

    /// <summary>Who sent the line, as <c>login!login@host</c> or a server name; empty if it does not say.</summary>
    public string Prefix { get; }

    /// <summary>The command, in capitals, or a three-digit reply number.</summary>
    public string Command { get; }

    /// <summary>What follows the command; the text after the colon, if there is one, is the last.</summary>
    public IReadOnlyList<string> Parameters { get; }

    /// <summary>The names of the tags on the line.</summary>
    public IReadOnlyCollection<string> TagNames => _tags.Keys;

    /// <summary>The login name of the user who sent the line; empty when it was the server.</summary>
    public string Login
    {
        get
        {
            int end = Prefix.IndexOf('!', StringComparison.Ordinal);
            return end < 0 ? string.Empty : Prefix[..end];
        }
    }

    /// <summary>A tag's value with its escapes undone; empty if the tag is empty or missing.</summary>
    public string Tag(string name) => _tags.GetValueOrDefault(name, string.Empty);

    /// <summary>A parameter by its place; empty if the line has no such parameter.</summary>
    public string Parameter(int index) => index < Parameters.Count ? Parameters[index] : string.Empty;

    /// <summary>Reads a line that has already lost its ending.</summary>
    /// <returns><c>false</c> if there is no command in it.</returns>
    public static bool TryParse(string? line, [NotNullWhen(true)] out TwitchIrcLine? parsed)
    {
        parsed = null;
        string rest = (line ?? string.Empty).TrimStart(' ');

        Dictionary<string, string> tags = new(StringComparer.Ordinal);
        if (rest.StartsWith('@'))
        {
            ReadTags(TakeWord(ref rest)[1..], tags);
        }

        string prefix = rest.StartsWith(':') ? TakeWord(ref rest)[1..] : string.Empty;
        string command = TakeWord(ref rest).ToUpperInvariant();
        if (command.Length == 0 || !command.All(char.IsAsciiLetterOrDigit))
        {
            return false;
        }

        List<string> parameters = [];
        while (rest.Length > 0)
        {
            if (rest[0] == ':')
            {
                parameters.Add(rest[1..]);
                break;
            }

            parameters.Add(TakeWord(ref rest));
        }

        parsed = new TwitchIrcLine(tags, prefix, command, parameters);
        return true;
    }

    /// <summary>Cuts the first word off the line, with the spaces after it.</summary>
    private static string TakeWord(ref string rest)
    {
        int end = rest.IndexOf(' ', StringComparison.Ordinal);
        string word = end < 0 ? rest : rest[..end];
        rest = end < 0 ? string.Empty : rest[end..].TrimStart(' ');
        return word;
    }

    private static void ReadTags(string text, Dictionary<string, string> tags)
    {
        foreach (string tag in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = tag.IndexOf('=', StringComparison.Ordinal);
            string name = equals < 0 ? tag : tag[..equals];
            if (name.Length > 0)
            {
                tags[name] = equals < 0 ? string.Empty : Unescape(tag[(equals + 1)..]);
            }
        }
    }

    /// <summary>
    /// Undoes the escapes of a tag value. As the specification asks, a backslash before any other
    /// character is dropped, and so is one left alone at the end.
    /// </summary>
    private static string Unescape(string value)
    {
        if (!value.Contains('\\', StringComparison.Ordinal))
        {
            return value;
        }

        StringBuilder plain = new(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] != '\\')
            {
                plain.Append(value[i]);
            }
            else if (++i < value.Length)
            {
                plain.Append(value[i] switch
                {
                    ':' => ';',
                    's' => ' ',
                    'r' => '\r',
                    'n' => '\n',
                    char other => other,
                });
            }
        }

        return plain.ToString();
    }
}
