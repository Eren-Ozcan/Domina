using System.Globalization;
using System.Text;

namespace Domina.Presentation.Text;

/// <summary>
/// One thing the game says, in every language it speaks.
/// </summary>
/// <remarks>
/// <para>The languages are the arguments of one constructor, so a sentence missing from one does not compile.</para>
/// <para>
/// A sentence is written whole, with holes for what changes:
/// </para>
/// <list type="bullet">
/// <item><c>{name}</c> prints the value. A number takes the language's own decimal sign, and a value that is itself
/// a <see cref="Phrase"/> is said in the language of the sentence around it.</item>
/// <item><c>{x:0.0}</c> prints a number in that format.</item>
/// <item><c>{n:day|days}</c> prints the figure and the word that goes with it: "1 day", "5 days".</item>
/// <item><c>{n?his strike|their strike}</c> prints the word alone; a <c>#</c> in it is the figure, so
/// <c>{n?one man|# men}</c> says "one man" and "3 men".</item>
/// <item><c>{name~gen}</c>, <c>~acc</c>, <c>~dat</c>, <c>~loc</c> and <c>~abl</c> put a Turkish ending on a proper
/// name or a figure, and <c>{weapon~acc.noun}</c> on a common noun, which has no apostrophe
/// (<see cref="TurkishCase"/>).</item>
/// <item><c>{{</c> and <c>}}</c> print a brace.</item>
/// </list>
/// <para>
/// A sentence that cannot be read is refused when it is made, and not on the day the player meets it.
/// </para>
/// </remarks>
public sealed class Phrase
{
    private readonly string _english;
    private readonly string _turkish;
    private readonly List<Part> _inEnglish;
    private readonly List<Part> _inTurkish;

    /// <summary>A thing said in both languages.</summary>
    /// <param name="en">The English.</param>
    /// <param name="tr">
    /// The Turkish. It may leave out a hole of the English, having no use for a word like "his" or "their", but
    /// not have one the English lacks: nothing would fill it, and only a Turkish player would find out.
    /// </param>
    /// <exception cref="ArgumentException">One of the two cannot be read, or the Turkish has a hole of its own.</exception>
    public Phrase(string en, string tr)
        : this(en, tr, isTodo: false)
    {
    }

    private Phrase(string en, string tr, bool isTodo)
    {
        ArgumentNullException.ThrowIfNull(en);
        ArgumentNullException.ThrowIfNull(tr);

        _english = en;
        _turkish = tr;
        _inEnglish = Read(en);
        _inTurkish = isTodo ? _inEnglish : Read(tr);
        IsTodo = isTodo;

        if (_inEnglish.Exists(part => part.Suffix is not null))
        {
            throw new ArgumentException($"English has no case endings: \"{en}\".", nameof(en));
        }

        if (Holes(Language.Turkish).Except(Holes(Language.English)).FirstOrDefault() is string stray)
        {
            throw new ArgumentException($"The hole '{stray}' is not in the English: \"{tr}\".", nameof(tr));
        }
    }

    /// <summary>A thing said in English only for now; the other languages say it in English too.</summary>
    public static Phrase Todo(string en) => new(en, en, isTodo: true);

    /// <summary>Is its translation still to be written?</summary>
    public bool IsTodo { get; }

    /// <summary>The sentence as it was written, holes and all.</summary>
    public string Written(Language language) => language == Language.Turkish ? _turkish : _english;

    /// <summary>The names of the holes in it, in the order they first come.</summary>
    public IReadOnlyList<string> Holes(Language language) =>
        [.. Parts(language).Select(part => part.Hole).OfType<string>().Distinct()];

    /// <summary>The sentence in one language, with its holes filled.</summary>
    /// <exception cref="ArgumentException">
    /// A hole of the English was not filled, or something was given that it has no hole for. The English is held
    /// to it whatever the language is, so that a mistake shows in the language the game is tested in.
    /// </exception>
    public string In(Language language, params (string Name, object? Value)[] holes)
    {
        ArgumentNullException.ThrowIfNull(holes);
        foreach (Part part in _inEnglish)
        {
            if (part.Hole is string hole && !Array.Exists(holes, given => given.Name == hole))
            {
                throw new ArgumentException($"Nothing was given for '{hole}' in \"{_english}\".", nameof(holes));
            }
        }

        foreach ((string name, _) in holes)
        {
            if (!_inEnglish.Exists(part => part.Hole == name))
            {
                throw new ArgumentException($"There is no hole '{name}' in \"{_english}\".", nameof(holes));
            }
        }

        StringBuilder said = new();
        foreach (Part part in Parts(language))
        {
            said.Append(part.Hole is string hole
                ? Fill(part, Array.Find(holes, given => given.Name == hole).Value, language)
                : part.Text);
        }

        return said.ToString();
    }

    /// <summary>The sentence in the language spoken now, with its holes filled.</summary>
    public string With(params (string Name, object? Value)[] holes) => In(Speech.Now, holes);

    /// <summary>The sentence in the language spoken now.</summary>
    /// <remarks>One with holes comes out as it was written, braces and all: this is no place to throw from.</remarks>
    public override string ToString() => _inEnglish.Exists(part => part.Hole is not null)
        ? Written(Speech.Now)
        : In(Speech.Now);

    private List<Part> Parts(Language language) => language == Language.Turkish ? _inTurkish : _inEnglish;

    private static string Fill(Part part, object? value, Language language)
    {
        if (part.One is string one && part.Many is string many)
        {
            // Only a whole number can be one of something; 1.0 days is a mistake of the caller's.
            long count = value is int or long
                ? Convert.ToInt64(value, CultureInfo.InvariantCulture)
                : throw new ArgumentException($"'{part.Hole}' is counted, and {value ?? "nothing"} is not a whole number.");
            string figure = count.ToString(Speech.Numbers(language));
            string word = count == 1 ? one : many;
            return part.Counted ? $"{figure} {word}" : word.Replace("#", figure, StringComparison.Ordinal);
        }

        string text = value switch
        {
            null => string.Empty,
            Phrase phrase => phrase.In(language),
            IFormattable number => number.ToString(part.Format, Speech.Numbers(language)),
            _ => value.ToString() ?? string.Empty,
        };

        return part.Suffix is not TurkishSuffix suffix ? text
            : part.IsNoun ? TurkishCase.Noun(text, suffix)
            : TurkishCase.Name(text, suffix);
    }

    /// <summary>Takes a sentence apart into what is printed as it stands and what is filled in.</summary>
    private static List<Part> Read(string written)
    {
        List<Part> parts = [];
        StringBuilder plain = new();
        for (int at = 0; at < written.Length; at++)
        {
            char sign = written[at];
            if (sign is not ('{' or '}'))
            {
                plain.Append(sign);
                continue;
            }

            if (at + 1 < written.Length && written[at + 1] == sign)
            {
                plain.Append(sign);
                at++;
                continue;
            }

            int end = sign == '{' ? written.IndexOf('}', at) : -1;
            if (end < 0)
            {
                throw new ArgumentException($"A brace stands alone in \"{written}\".", nameof(written));
            }

            if (plain.Length > 0)
            {
                parts.Add(new Part { Text = plain.ToString() });
                plain.Clear();
            }

            parts.Add(ReadHole(written[(at + 1)..end], written));
            at = end;
        }

        if (plain.Length > 0)
        {
            parts.Add(new Part { Text = plain.ToString() });
        }

        return parts;
    }

    private static Part ReadHole(string hole, string written)
    {
        int cut = hole.IndexOfAny([':', '?', '~']);
        string name = cut < 0 ? hole : hole[..cut];
        if (name.Length == 0 || !name.All(char.IsAsciiLetterOrDigit))
        {
            throw Unread(hole, written);
        }

        Part part = new() { Hole = name };
        if (cut < 0)
        {
            return part;
        }

        string rest = hole[(cut + 1)..];
        if (hole[cut] == '?' || (hole[cut] == ':' && rest.Contains('|', StringComparison.Ordinal)))
        {
            string[] words = rest.Split('|');
            return words.Length == 2 && !rest.Contains('~', StringComparison.Ordinal)
                ? part with { One = words[0], Many = words[1], Counted = hole[cut] == ':' }
                : throw Unread(hole, written);
        }

        if (hole[cut] == ':')
        {
            int ending = rest.IndexOf('~', StringComparison.Ordinal);
            string format = ending < 0 ? rest : rest[..ending];
            if (format.Length == 0)
            {
                throw Unread(hole, written);
            }

            part = part with { Format = format };
            if (ending < 0)
            {
                return part;
            }

            rest = rest[(ending + 1)..];
        }

        const string Noun = ".noun";
        bool noun = rest.EndsWith(Noun, StringComparison.Ordinal);
        return part with
        {
            IsNoun = noun,
            Suffix = (noun ? rest[..^Noun.Length] : rest) switch
            {
                "gen" => TurkishSuffix.Genitive,
                "acc" => TurkishSuffix.Accusative,
                "dat" => TurkishSuffix.Dative,
                "loc" => TurkishSuffix.Locative,
                "abl" => TurkishSuffix.Ablative,
                _ => throw Unread(hole, written),
            },
        };
    }

    private static ArgumentException Unread(string hole, string written) =>
        new($"'{{{hole}}}' cannot be read in \"{written}\".", nameof(written));

    /// <summary>A stretch of plain text, or a hole and how it is to be filled.</summary>
    private sealed record Part
    {
        public string Text { get; init; } = string.Empty;

        public string? Hole { get; init; }

        public string? Format { get; init; }

        public string? One { get; init; }

        public string? Many { get; init; }

        /// <summary>Is the figure printed before the word?</summary>
        public bool Counted { get; init; }

        public TurkishSuffix? Suffix { get; init; }

        public bool IsNoun { get; init; }
    }
}
