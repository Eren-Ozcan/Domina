using System.Globalization;

namespace Domina.Chat;

/// <summary>What the game does with a viewer's name before it prints it or writes it down.</summary>
public static class ViewerName
{
    /// <summary>The longest name a warrior is given: Twitch's own ceiling for an account.</summary>
    public const int Longest = 25;

    /// <summary>
    /// Can this name be put on a warrior as it stands?
    /// </summary>
    /// <remarks>
    /// This is about its shape and <see cref="UsernameFilter"/> is about its words. Letters and digits of any
    /// alphabet pass, and a few signs; a line break, an invisible or direction-changing character, and the
    /// brackets a rich-text label would read as markup do not.
    /// </remarks>
    public static bool Fits(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.Length <= Longest
        && name.Trim().Length == name.Length
        && name.Any(char.IsLetterOrDigit)
        && name.All(c => char.IsLetterOrDigit(c)
            || c is ' ' or '_' or '-' or '.' or '\''
            || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark);

    /// <summary>
    /// The name a voter goes by in the journal: the same for the same viewer, and not his own.
    /// </summary>
    /// <remarks>
    /// The journal is a file on disk and the game keeps no viewer's name there without his having joined the
    /// roster (docs/COMPARISON-DOMINA.md §8, on <c>!no</c>). A replay only needs voters told apart.
    /// </remarks>
    public static string Alias(string user) =>
        "viewer-" + Hash(user).ToString("x16", CultureInfo.InvariantCulture);

    /// <summary>FNV-1a over the name without regard to case, as every part of the chat layer reads it.</summary>
    /// <remarks>
    /// Not <see cref="string.GetHashCode()"/>: .NET draws a new seed for that in every process.
    /// </remarks>
    internal static ulong Hash(string name)
    {
        ulong hash = 14695981039346656037;
        foreach (char c in name.Trim().ToUpperInvariant())
        {
            hash = unchecked((hash ^ c) * 1099511628211);
        }

        return hash;
    }
}
