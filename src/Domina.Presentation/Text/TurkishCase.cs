namespace Domina.Presentation.Text;

/// <summary>The endings a sentence can ask of a name.</summary>
public enum TurkishSuffix
{
    /// <summary>Whose: <c>-ın</c>, <c>-nın</c>.</summary>
    Genitive,

    /// <summary>Whom: <c>-ı</c>, <c>-yı</c>.</summary>
    Accusative,

    /// <summary>To whom: <c>-a</c>, <c>-ya</c>.</summary>
    Dative,

    /// <summary>Where: <c>-da</c>, <c>-ta</c>.</summary>
    Locative,

    /// <summary>From where: <c>-dan</c>, <c>-tan</c>.</summary>
    Ablative,
}

/// <summary>
/// Puts a Turkish case ending on a word known only when the game runs.
/// </summary>
/// <remarks>
/// <para>
/// The ending follows how a word is said, and only its spelling is known here. The two agree in Turkish and in
/// romanised Japanese, which covers every name the game gives. They may not in a viewer's name: "Mike" is said
/// with a back vowel and spelled with a front one. A sentence that leaves such a name bare is the safer one.
/// </para>
/// <para>
/// A noun that already carries a possessive ("Kılıç ocağı") takes an <c>n</c> before its ending, and nothing in
/// its spelling tells it from one that does not ("Kapı"). Those are written out in the phrase, not built here.
/// </para>
/// </remarks>
public static class TurkishCase
{
    /// <summary>A proper name or a figure with its ending, set off by an apostrophe: <c>Ayame'nin</c>, <c>3'e</c>.</summary>
    /// <remarks>The name itself is never respelled; that is what the apostrophe is there to show.</remarks>
    public static string Name(string name, TurkishSuffix suffix)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Length == 0 ? name : $"{name}'{Ending(name, suffix)}";
    }

    /// <summary>A common noun with its ending joined to it: <c>katanayı</c>, <c>mızrağın</c>.</summary>
    /// <remarks>
    /// A last p, ç or k softens before a vowel in a word of more than one syllable. A last t is left as it is:
    /// the words that keep it are the more common ones ("sepeti"), and the spelling does not say which is which.
    /// </remarks>
    public static string Noun(string noun, TurkishSuffix suffix)
    {
        ArgumentNullException.ThrowIfNull(noun);
        if (noun.Length == 0)
        {
            return noun;
        }

        string ending = Ending(noun, suffix);
        return VowelOf(noun, noun.Length - 1) is null && IsWrittenVowel(ending[0]) && Syllables(noun) > 1
            ? Softened(noun) + ending
            : noun + ending;
    }

    /// <summary>The ending alone, without the apostrophe.</summary>
    public static string Ending(string word, TurkishSuffix suffix)
    {
        ArgumentNullException.ThrowIfNull(word);

        (char vowel, bool endsInVowel, bool voiceless) = Sound(word);
        bool front = vowel is 'e' or 'i' or 'ö' or 'ü';
        bool round = vowel is 'o' or 'u' or 'ö' or 'ü';

        // The two harmonies: an ending with an open vowel follows front and back only, one with a close vowel
        // follows the lips as well.
        char open = front ? 'e' : 'a';
        char close = (front, round) switch
        {
            (true, true) => 'ü',
            (true, false) => 'i',
            (false, true) => 'u',
            _ => 'ı',
        };
        char dental = voiceless ? 't' : 'd';

        return suffix switch
        {
            TurkishSuffix.Genitive => endsInVowel ? $"n{close}n" : $"{close}n",
            TurkishSuffix.Accusative => endsInVowel ? $"y{close}" : $"{close}",
            TurkishSuffix.Dative => endsInVowel ? $"y{open}" : $"{open}",
            TurkishSuffix.Locative => $"{dental}{open}",
            TurkishSuffix.Ablative => $"{dental}{open}n",
            _ => throw new ArgumentOutOfRangeException(nameof(suffix), suffix, "There is no such ending."),
        };
    }

    /// <summary>Capitals as Turkish writes them: i becomes İ and ı becomes I.</summary>
    public static string Upper(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Concat(text.Select(letter => letter switch
        {
            'i' => 'İ',
            'ı' => 'I',
            _ => char.ToUpperInvariant(letter),
        }));
    }

    /// <summary>Small letters as Turkish writes them: İ becomes i and I becomes ı.</summary>
    /// <remarks>Never for a Japanese or a viewer's name, where I is the capital of i.</remarks>
    public static string Lower(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.Concat(text.Select(letter => letter switch
        {
            'İ' => 'i',
            'I' => 'ı',
            _ => char.ToLowerInvariant(letter),
        }));
    }

    /// <summary>What an ending has to agree with: the last vowel said, and what the word closes on.</summary>
    private static (char Vowel, bool EndsInVowel, bool Voiceless) Sound(string word)
    {
        // Signs after the last letter are not said: "Kaan_" is Kaan, and "%50" and "50%" are both elli.
        int last = word.Length - 1;
        while (last >= 0 && !char.IsLetterOrDigit(word[last]))
        {
            last--;
        }

        if (last < 0)
        {
            return ('e', true, false);
        }

        if (char.IsAsciiDigit(word[last]))
        {
            return Sound(Reading(word, last));
        }

        for (int i = last; i >= 0 && !char.IsAsciiDigit(word[i]); i--)
        {
            if (VowelOf(word, i) is char vowel)
            {
                return (vowel, i == last, i != last && IsVoiceless(word[last]));
            }
        }

        // No vowel to follow: it is read out letter by letter, and a Turkish letter's name ends in e ("TBMM'ye").
        // A script that is not known here is given the same ending.
        return char.ToLowerInvariant(word[last]) switch
        {
            'x' => ('i', false, true),
            'q' => ('u', true, false),
            _ => ('e', true, false),
        };
    }

    /// <summary>The last word of a figure read aloud: 23 closes on "üç", 40 on "kırk", 1000 on "bin".</summary>
    private static string Reading(string word, int last)
    {
        int zeros = 0;
        int at = last;
        while (at >= 0 && word[at] == '0')
        {
            zeros++;
            at--;
        }

        if (at < 0 || !char.IsAsciiDigit(word[at]))
        {
            return "sıfır";
        }

        return zeros switch
        {
            0 => word[at] switch
            {
                '1' => "bir",
                '2' => "iki",
                '3' => "üç",
                '4' => "dört",
                '5' => "beş",
                '6' => "altı",
                '7' => "yedi",
                '8' => "sekiz",
                _ => "dokuz",
            },
            1 => word[at] switch
            {
                '1' => "on",
                '2' => "yirmi",
                '3' => "otuz",
                '4' => "kırk",
                '5' => "elli",
                '6' => "altmış",
                '7' => "yetmiş",
                '8' => "seksen",
                _ => "doksan",
            },
            2 => "yüz",
            < 6 => "bin",
            < 9 => "milyon",
            < 12 => "milyar",
            _ => "trilyon",
        };
    }

    /// <summary>The Turkish vowel a letter is said as; <c>null</c> for a consonant.</summary>
    private static char? VowelOf(string word, int at) => word[at] switch
    {
        'a' or 'A' or 'â' or 'Â' or 'ā' or 'Ā' or 'á' or 'Á' or 'à' or 'À' or 'ã' or 'Ã' or 'å' or 'Å' => 'a',
        'e' or 'E' or 'ē' or 'Ē' or 'é' or 'É' or 'è' or 'È' or 'ê' or 'Ê' or 'ë' or 'Ë' or 'ä' or 'Ä' => 'e',
        'ı' => 'ı',
        'I' => IsTurkish(word) ? 'ı' : 'i',
        'i' or 'İ' or 'î' or 'Î' or 'ī' or 'Ī' or 'í' or 'Í' or 'ì' or 'Ì' or 'ï' or 'Ï' => 'i',
        'o' or 'O' or 'ō' or 'Ō' or 'ô' or 'Ô' or 'ó' or 'Ó' or 'ò' or 'Ò' or 'õ' or 'Õ' => 'o',
        'ö' or 'Ö' or 'ø' or 'Ø' => 'ö',
        'u' or 'U' or 'ū' or 'Ū' or 'û' or 'Û' or 'ú' or 'Ú' or 'ù' or 'Ù' => 'u',
        'ü' or 'Ü' => 'ü',
        'y' or 'Y' when !IsBesideAVowel(word, at) => 'i',
        _ => null,
    };

    /// <summary>
    /// Is a capital I in this word the capital of ı?
    /// </summary>
    /// <remarks>
    /// In "IŞIK" it is, and in "KENJI" it is the capital of i. Only a letter no other language here has tells the
    /// two apart, so "YILDIZ" is read as if it were not Turkish.
    /// </remarks>
    private static bool IsTurkish(string word) => word.Any(letter => letter is 'ı' or 'ş' or 'ğ' or 'İ' or 'Ş' or 'Ğ');

    /// <summary>A y with no vowel beside it is one itself: "Kenny", "Lynn", and not "Tolgay" or "Kyoto".</summary>
    private static bool IsBesideAVowel(string word, int at) =>
        (at > 0 && IsWrittenVowel(word[at - 1])) || (at + 1 < word.Length && IsWrittenVowel(word[at + 1]));

    private static bool IsWrittenVowel(char letter) =>
        letter is not ('y' or 'Y') && VowelOf(letter.ToString(), 0) is not null;

    /// <summary>f, s, t, k, ç, ş, h and p, with the letters other languages write for the same sounds.</summary>
    /// <remarks>A last c is a k in the names that have one ("Eric"); a Turkish word hardly ever ends in it.</remarks>
    private static bool IsVoiceless(char letter) => char.ToLowerInvariant(letter)
        is 'f' or 's' or 't' or 'k' or 'ç' or 'ş' or 'h' or 'p' or 'c' or 'q' or 'x' or 'ß';

    private static int Syllables(string word) =>
        Enumerable.Range(0, word.Length).Count(at => VowelOf(word, at) is not null);

    private static string Softened(string noun) => noun[^1] switch
    {
        'p' => noun[..^1] + "b",
        'ç' => noun[..^1] + "c",
        'k' => noun[..^1] + (noun[^2] == 'n' ? "g" : "ğ"),
        _ => noun,
    };
}
