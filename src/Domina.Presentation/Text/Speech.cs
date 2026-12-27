using System.Globalization;

namespace Domina.Presentation.Text;

/// <summary>A language the game can speak.</summary>
public enum Language
{
    /// <summary>The language the game is written in, and the one it speaks unless it is told otherwise.</summary>
    English,

    /// <summary>Turkish.</summary>
    Turkish,
}

/// <summary>
/// Which language the game speaks, and how that language writes its numbers and capitals.
/// </summary>
/// <remarks>
/// The numbers are not asked of a <see cref="CultureInfo"/>: the build is globalization-invariant, where
/// there is no Turkish culture to ask.
/// </remarks>
public static class Speech
{
    private static readonly NumberFormatInfo _turkish = NumberFormatInfo.ReadOnly(new NumberFormatInfo
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        PercentDecimalSeparator = ",",
        PercentGroupSeparator = ".",
    });

    /// <summary>The language spoken now.</summary>
    /// <remarks>
    /// It belongs to the player's settings and never to a save or a journal: those keep the core's English
    /// names, whatever the screen says.
    /// </remarks>
    public static Language Now { get; set; } = Language.English;

    /// <summary>The word a language is kept under in the settings file.</summary>
    public static string Write(Language language) => language == Language.Turkish ? "tr" : "en";

    /// <summary>The language the settings file says; English when what it says is none.</summary>
    public static Language Read(string? written) =>
        written == Write(Language.Turkish) ? Language.Turkish : Language.English;

    /// <summary>How a language writes its numbers.</summary>
    public static NumberFormatInfo Numbers(Language language) =>
        language == Language.Turkish ? _turkish : NumberFormatInfo.InvariantInfo;

    /// <summary>The text all in capitals, as <see cref="Now"/> writes them.</summary>
    public static string Upper(string text) => Upper(text, Now);

    /// <summary>The text all in capitals, as <paramref name="language"/> writes them.</summary>
    public static string Upper(string text, Language language)
    {
        ArgumentNullException.ThrowIfNull(text);
        return language == Language.Turkish ? TurkishCase.Upper(text) : text.ToUpperInvariant();
    }

    /// <summary>The text with its first letter made a capital, as <see cref="Now"/> writes one.</summary>
    /// <remarks>
    /// The last resort. A whole phrase written with its capital is better: one that opens with a hole may be
    /// given a name, and a name is spelled by whoever bears it.
    /// </remarks>
    public static string Capital(string text) => Capital(text, Now);

    /// <summary>The text with its first letter made a capital, as <paramref name="language"/> writes one.</summary>
    public static string Capital(string text, Language language)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return text;
        }

        return Upper(text[..1], language) + text[1..];
    }
}
