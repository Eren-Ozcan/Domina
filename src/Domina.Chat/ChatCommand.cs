using System.Globalization;

namespace Domina.Chat;

/// <summary>The words chat can say to the game (docs/GDD.md §6 and §8).</summary>
public enum ChatVerb
{
    /// <summary><c>!join</c> — "move me up" in the name pool.</summary>
    Join,

    /// <summary><c>!no</c> — keep my name out of the pool.</summary>
    No,

    /// <summary><c>!bushi</c> — for the warrior.</summary>
    Bushi,

    /// <summary><c>!ronin</c> — against the warrior.</summary>
    Ronin,
}

/// <summary>A command read out of a chat line.</summary>
/// <param name="Verb">Which word it was.</param>
/// <param name="Target">
/// Everything after the hyphen of <c>!bushi-&lt;name&gt;</c> / <c>!ronin-&lt;name&gt;</c>, as typed;
/// <c>null</c> for a command that names nobody.
/// </param>
public readonly record struct ChatCommand(ChatVerb Verb, string? Target = null)
{
    /// <summary>
    /// Reads a chat line. Case does not matter, nor does the space around the command.
    /// </summary>
    /// <remarks>
    /// The command must open the line; words after a bare command are chatter and are ignored
    /// (<c>!bushi what a cut</c>). A seppuku vote has no words of its own — it is cast with the same
    /// <c>!bushi</c> and <c>!ronin</c> (GDD §6, rule 5).
    /// </remarks>
    /// <returns><c>false</c> if the line is not a command, or is a malformed one.</returns>
    public static bool TryParse(string? text, out ChatCommand command)
    {
        command = default;

        string line = Clean(text);
        if (line.Length < 2 || line[0] != '!')
        {
            return false;
        }

        int end = 0;
        while (end < line.Length && line[end] != '-' && !char.IsWhiteSpace(line[end]))
        {
            end++;
        }

        ChatVerb? verb = line[1..end].ToUpperInvariant() switch
        {
            "JOIN" => ChatVerb.Join,
            "NO" => ChatVerb.No,
            "BUSHI" => ChatVerb.Bushi,
            "RONIN" => ChatVerb.Ronin,
            _ => null,
        };

        if (verb is not ChatVerb known)
        {
            return false;
        }

        string rest = line[end..].TrimStart();
        if (!rest.StartsWith('-'))
        {
            command = new ChatCommand(known);
            return true;
        }

        // From here on somebody was meant by name. A slip ("!ronin -", "!ronin - Kenji") must not fall
        // back to the bare command: that would land a voice on whoever happens to be fighting.
        string target = rest[1..].Trim();
        bool spaced = end < line.Length && line[end] != '-';
        if (spaced || target.Length == 0 || known is ChatVerb.Join or ChatVerb.No)
        {
            return false;
        }

        command = new ChatCommand(known, target);
        return true;
    }

    /// <summary>
    /// Drops the space and the invisible characters around the line. Some chat clients append an
    /// invisible one so that a repeated line is not refused as a duplicate.
    /// </summary>
    private static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string line = text.Replace("\U000E0000", string.Empty, StringComparison.Ordinal);

        int start = 0;
        int end = line.Length;
        while (start < end && IsBlank(line[start]))
        {
            start++;
        }

        while (end > start && IsBlank(line[end - 1]))
        {
            end--;
        }

        return line[start..end];
    }

    private static bool IsBlank(char c) =>
        char.IsWhiteSpace(c)
        || char.IsControl(c)
        || char.GetUnicodeCategory(c) == UnicodeCategory.Format;
}
