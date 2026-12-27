using System.Globalization;
using Domina.Presentation.Tests.Text;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Golden;

/// <summary>
/// The net under the text layer: the English a player reads, held to the English it was.
/// </summary>
/// <remarks>
/// There are three pages, so that a change of balance, which moves what happens in a fight or a term, leaves the
/// page of the sheets alone. That one is made of states set up by hand and moves only when a text does.
/// </remarks>
[Collection(OneLanguageAtATime.Name)]
public class GoldenTextTests
{
    private static readonly Dictionary<string, Action<GoldenPage>> _pages = new()
    {
        ["sheets"] = GoldenSheets.Write,
        ["fights"] = GoldenFights.Write,
        ["terms"] = GoldenTerms.Write,
    };

    [Theory]
    [InlineData("sheets")]
    [InlineData("fights")]
    [InlineData("terms")]
    public void TheEnglishIsWhatItWas(string page) => GoldenBaseline.Hold(page, Read(page));

    [Theory]
    [InlineData("sheets")]
    [InlineData("fights")]
    [InlineData("terms")]
    public void APageReadTwiceIsTheSamePage(string page) => Assert.Equal(Read(page), Read(page));

    [Fact]
    public void ADifferenceIsToldByItsLineAndItsSection()
    {
        string[] kept = ["## one", "a | x", "## two", "b | y"];
        Assert.Null(GoldenBaseline.FirstDifference(kept, [.. kept]));

        string moved = GoldenBaseline.FirstDifference(kept, ["## one", "a | x", "## two", "b | z"])!;
        Assert.Contains("is 4, under ## two", moved, StringComparison.Ordinal);
        Assert.Contains("was: b | y", moved, StringComparison.Ordinal);
        Assert.Contains("now: b | z", moved, StringComparison.Ordinal);

        Assert.Contains("now: (the end)", GoldenBaseline.FirstDifference(kept, kept[..3]), StringComparison.Ordinal);
        Assert.Contains("was: (the end)", GoldenBaseline.FirstDifference(kept[..3], kept), StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> Read(string page)
    {
        // The game sets the invariant culture for the whole of itself (ScreenCulture), so it is read under that one
        // here, and in English whatever another test left behind.
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            using IDisposable english = OneLanguageAtATime.Speak(Language.English);
            GoldenPage written = new();
            _pages[page](written);
            return written.Lines;
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
