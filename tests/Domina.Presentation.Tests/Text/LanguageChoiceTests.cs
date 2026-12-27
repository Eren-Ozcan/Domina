using System.Reflection;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

/// <summary>When a language can be chosen, and how the choice is kept.</summary>
[Collection(OneLanguageAtATime.Name)]
public class LanguageChoiceTests
{
    /// <summary>
    /// The row on the settings sheet waits for the last sentence: Turkish must not come up half English.
    /// </summary>
    [Fact]
    public void NoLanguageIsOfferedWhileASentenceIsLeftToTranslate()
    {
        List<string> left = [.. Phrases().Where(phrase => phrase.IsTodo).Select(phrase => phrase.Written(Language.English))];

        Assert.True(
            !SettingsLines.OffersLanguages || left.Count == 0,
            $"{left.Count} sentences are English only, the first of them \"{left.FirstOrDefault()}\".");
    }

    /// <summary>The test above is worth nothing if it looks in the wrong place.</summary>
    [Fact]
    public void ThePhrasesAreFoundWhereverTheyAreKept()
    {
        List<Phrase> all = [.. Phrases()];

        Assert.Contains(SettingsText.Language, all);
        Assert.Contains(Names.Table.Weapons["Katana"], all);
        Assert.Contains(Names.Table.Patrons.Values.First(), all);
    }

    [Theory]
    [InlineData(Language.English)]
    [InlineData(Language.Turkish)]
    public void ALanguageIsReadBackAsItWasWritten(Language language) =>
        Assert.Equal(language, Speech.Read(Speech.Write(language)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("TR")]
    [InlineData("klingon")]
    public void AWordThatIsNoLanguageIsEnglish(string? written) => Assert.Equal(Language.English, Speech.Read(written));

    /// <summary>A sheet written over again must come out in the other language, so no line may be kept.</summary>
    [Fact]
    public void TheLinesFollowTheLanguage()
    {
        Assert.Equal("off", SettingsLines.Volume(0, 10));

        using (OneLanguageAtATime.Speak(Language.Turkish))
        {
            Assert.Equal(SettingsText.Off.In(Language.Turkish), SettingsLines.Volume(0, 10));

            // The name of a language is the same in each of them.
            Assert.Equal("English", SettingsLines.NameOf(Language.English));
            Assert.Equal("Türkçe", SettingsLines.NameOf(Language.Turkish));
        }
    }

    /// <summary>Every phrase kept in the assembly: those with a name of their own, and those of the core's names.</summary>
    private static IEnumerable<Phrase> Phrases()
    {
        const BindingFlags Kept = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        IEnumerable<Phrase> named = typeof(Phrase).Assembly.GetTypes()
            .Where(type => !type.ContainsGenericParameters)
            .SelectMany(type => type.GetFields(Kept))
            .Where(field => field.FieldType == typeof(Phrase))
            .Select(field => (Phrase)field.GetValue(null)!);

        IEnumerable<Phrase> ofTheCore = typeof(NameTable).GetProperties()
            .Select(property => property.GetValue(Names.Table))
            .OfType<IReadOnlyDictionary<string, Phrase>>()
            .SelectMany(names => names.Values);

        return named.Concat(ofTheCore);
    }
}
