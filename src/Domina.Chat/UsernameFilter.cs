using System.Text;

namespace Domina.Chat;

/// <summary>Why a word cannot go on the streamer's list. The words for it are the screen's.</summary>
public enum UsernameRefusal
{
    /// <summary>Nothing was written.</summary>
    Empty,

    /// <summary>Longer than <see cref="UsernameFilter.LongestEntry"/>.</summary>
    TooLong,

    /// <summary>It has no letter, and would match nothing.</summary>
    NoLetter,
}

/// <summary>
/// Keeps profane names out of the game (docs/GDD.md §8, "a username filter is mandatory").
/// </summary>
/// <remarks>
/// <para>
/// The mechanism is here, the words are data. An entry written <c>word</c> blocks a name that <b>is</b>
/// the word, or has it as a part set off by punctuation (<c>xx_word_99</c>); an entry written
/// <c>*word*</c> blocks it <b>anywhere</b> in the name. The two are kept apart because a short word
/// hides inside innocent names, and in this game inside period ones: Yoshitsune.
/// </para>
/// <para>
/// Digits and signs standing in for letters are read as the letters. Look-alike letters of other
/// alphabets are not: a drawn name is always editable by the player, and that is the second line.
/// </para>
/// </remarks>
public sealed class UsernameFilter
{
    private readonly HashSet<string> _words = new(StringComparer.Ordinal);
    private readonly List<string> _anywhere = [];

    /// <summary>Creates a filter over a word list.</summary>
    /// <exception cref="ArgumentException">An entry has no letters in it.</exception>
    public UsernameFilter(IEnumerable<string> blocked)
    {
        ArgumentNullException.ThrowIfNull(blocked);

        foreach (string entry in blocked)
        {
            string word = Letters(entry, readSigns: false);
            if (word.Length == 0)
            {
                throw new ArgumentException($"The entry '{entry}' has no letters.", nameof(blocked));
            }

            if (entry.Length > 2 && entry.StartsWith('*') && entry.EndsWith('*'))
            {
                _anywhere.Add(word);
            }
            else
            {
                _words.Add(word);
            }
        }
    }

    /// <summary>
    /// The starting list. Deliberately minimal: the GDD asks for a filter and does not say what is on
    /// it, so the real list is still to be chosen before release.
    /// </summary>
    public static IReadOnlyList<string> SeedList { get; } =
    [
        "*fuck*", "*nigger*", "*faggot*", "*hitler*", "cunt", "shit", "nazi",
    ];

    /// <summary>A filter over <see cref="SeedList"/>.</summary>
    public static UsernameFilter Default { get; } = new(SeedList);

    /// <summary>The longest entry a streamer can add.</summary>
    public const int LongestEntry = 32;

    /// <summary>The most entries a streamer can add.</summary>
    public const int MostEntries = 200;

    /// <summary>A filter over <see cref="SeedList"/> and the streamer's own words; an entry that cannot be used is passed over.</summary>
    public static UsernameFilter With(IEnumerable<string> own)
    {
        ArgumentNullException.ThrowIfNull(own);
        return new UsernameFilter([.. SeedList, .. own.Where(entry => Letters(entry ?? string.Empty, readSigns: false).Length > 0)]);
    }

    /// <summary>
    /// Reads what a streamer typed as an entry: lower case, without the space round it.
    /// </summary>
    /// <param name="typed">What was typed.</param>
    /// <param name="entry">The entry as it is kept, or an empty text.</param>
    /// <returns>What refuses it; <c>null</c> if nothing does.</returns>
    public static UsernameRefusal? Refuses(string? typed, out string entry)
    {
        entry = (typed ?? string.Empty).Trim().ToLowerInvariant();

        if (entry.Length == 0)
        {
            return UsernameRefusal.Empty;
        }

        if (entry.Length > LongestEntry)
        {
            return UsernameRefusal.TooLong;
        }

        // A word is held to its letters alone, so one without any would match nothing.
        return Letters(entry, readSigns: false).Length == 0
            ? UsernameRefusal.NoLetter
            : null;
    }

    /// <summary>May this name be put on a warrior? A blank one may not.</summary>
    public bool Allows(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        return !Blocks(name, readSigns: false) && !Blocks(name, readSigns: true);
    }

    private bool Blocks(string name, bool readSigns)
    {
        string whole = Letters(name, readSigns);
        if (_words.Contains(whole) || _anywhere.Exists(w => whole.Contains(w, StringComparison.Ordinal)))
        {
            return true;
        }

        return name
            .Split(['_', '-', '.', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Any(part => _words.Contains(Letters(part, readSigns)));
    }

    /// <summary>The name's letters in upper case; everything else is dropped.</summary>
    /// <param name="text">The name.</param>
    /// <param name="readSigns">Read <c>1</c> as I, <c>3</c> as E and so on, rather than dropping them.</param>
    private static string Letters(string text, bool readSigns)
    {
        StringBuilder letters = new(text.Length);
        foreach (char c in text)
        {
            char read = readSigns ? Read(c) : c;
            if (char.IsLetter(read))
            {
                letters.Append(char.ToUpperInvariant(read));
            }
        }

        return letters.ToString();
    }

    private static char Read(char c) => c switch
    {
        '0' => 'O',
        '1' or '!' => 'I',
        '3' => 'E',
        '4' or '@' => 'A',
        '5' or '$' => 'S',
        '7' => 'T',
        _ => c,
    };
}
