using System.Text;

namespace Domina.Presentation.Tests.Golden;

/// <summary>
/// The English the game spoke when it was last looked at, kept beside the tests.
/// </summary>
/// <remarks>
/// <para>
/// To write it anew on purpose, set <c>DOMINA_WRITE_BASELINE</c> to <c>1</c>, run the golden tests once, and read
/// the diff:
/// </para>
/// <code>DOMINA_WRITE_BASELINE=1 dotnet test tests/Domina.Presentation.Tests --filter FullyQualifiedName~Golden</code>
/// <para>
/// That run fails even so. A run that writes what it compares with proves nothing, and one that passed could be
/// left switched on.
/// </para>
/// </remarks>
internal static class GoldenBaseline
{
    public const string WriteSwitch = "DOMINA_WRITE_BASELINE";

    /// <summary>Holds a page to its baseline.</summary>
    public static void Hold(string name, IReadOnlyList<string> spoken)
    {
        string path = PathOf(name);
        if (Environment.GetEnvironmentVariable(WriteSwitch) == "1")
        {
            // CRLF, because .gitattributes checks every text file out that way: the file is then the same
            // whether it came from here or from a clone.
            File.WriteAllText(path, string.Concat(spoken.Select(line => line + "\r\n")), new UTF8Encoding(false));
            Assert.Fail($"{path} was written anew. Read its diff, then run again without {WriteSwitch}.");
        }

        Assert.True(File.Exists(path), $"There is no baseline at {path}. {WriteSwitch}=1 writes one.");

        // Read by line, so that a checkout with other line endings is the same baseline.
        string? difference = FirstDifference(File.ReadAllLines(path, Encoding.UTF8), spoken);
        Assert.True(difference is null, $"The text has moved from {Path.GetFileName(path)}. {difference}");
    }

    /// <summary>The first line that is not the same, told with its number and its section; <c>null</c> for none.</summary>
    public static string? FirstDifference(IReadOnlyList<string> kept, IReadOnlyList<string> spoken)
    {
        string section = "the top";
        for (int i = 0; i < Math.Max(kept.Count, spoken.Count); i++)
        {
            string? was = i < kept.Count ? kept[i] : null;
            string? now = i < spoken.Count ? spoken[i] : null;
            if (was != now)
            {
                return $"The first line that differs is {i + 1}, under {section}:\n"
                    + $"  was: {was ?? "(the end)"}\n"
                    + $"  now: {now ?? "(the end)"}\n"
                    + $"If it was meant, write the baseline anew with {WriteSwitch}=1.";
            }

            if (was!.StartsWith("## ", StringComparison.Ordinal))
            {
                section = was;
            }
        }

        return null;
    }

    private static string PathOf(string name)
    {
        // Looked for from where the tests run: the baseline is written where it is kept, and not to a copy in bin.
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Domina.slnx")))
        {
            root = root.Parent;
        }

        Assert.True(root is not null, "The golden tests have to run from inside the repository.");
        return Path.Combine(root!.FullName, "tests", "Domina.Presentation.Tests", "Golden", $"english-{name}.txt");
    }
}
