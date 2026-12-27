using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Domina.Presentation.Tests.Text;

/// <summary>
/// No sentence of the screen is written outside <c>Text/</c>: a literal left in a model is one no language can reach
/// (docs/PLAN-LOCALISATION.md §3).
/// </summary>
public partial class ProseScanTests
{
    /// <summary>The literals with words in them that are not text of ours, and why each is not.</summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        // Command line flags.
        ["ArenaArguments.cs"] = ["--stand-in", "--seed", "--speed", "--gore"],

        // The words viewers type, which are commands and the same in every language.
        ["ChatStanding.cs"] = ["!bushi  !ronin", "!bushi-Kenji  !ronin-Kenji", "!join", "!no"],

        // Proper names of the demo's men, and the core's names of its enemies.
        ["DemoRoster.cs"] = ["Acemi", "Senior", "Spearman", "Kabukimono", "Collector", "Duelist", "Rahip"],

        // The identifier of an achievement.
        ["HudModel.cs"] = ["dont-roll-up-your-trousers-before-you-see-the-stream"],

        // Pieces of the core's names, by which a drawing is found.
        ["ItemArtKind.cs"] =
        [
            "poison", "nodachi", "katana", "throwing spear", "yari", "tetsubo", "jitte", "tanto", "shuriken", "yumi",
            "fists", "sai", "heavy", "yoroi", "do-maru", "keikogi", "kabuto", "kote", "suneate",
        ],

        // What is printed on the pad's own buttons.
        ["KeyBook.cs"] = ["Back", "Start", "LB", "RB"],

        // The heading of a CSV file and the format of the times in it.
        ["PlayTimeLedger.cs"] =
        [
            "utc,slot,day,total_s,arena_s,paused_s,held_s,normal_s,fast_s,fastest_s,offseason_s,pauses,to_fastest,partial",
            "yyyy-MM-ddTHH:mm:ssZ",
        ],

        // Formats of a length of time.
        ["TribunalModel.cs"] = [@"h\:mm\:ss", @"m\:ss"],

        // The core's names of the weapons, compared to choose a shape.
        ["WarriorKit.cs"] = ["Fists", "Nodachi", "Yari", "Tetsubo", "Jitte", "Sai", "Tantō", "Tanto", "Katana"],

        // The core's own sentences, compared to know which one it wrote.
        ["Words.cs"] = [" and ", "{} calls you to a duel", "{} of Kurogane's men are at the gate"],
    };

    /// <summary>The screens whose sentences are not in phrases yet. A name is only ever taken off this list.</summary>
    private static readonly string[] Unconverted =
    [
        "SettingsScreen.cs",
    ];

    /// <summary>
    /// Files that only draw: their literals are bones, parts, art files, outlines and shaders, and no word of them
    /// is printed.
    /// </summary>
    private static readonly string[] Drawings =
    [
        "ArenaArt.cs", "CutoutArt.cs", "CutoutShade.cs", "FaceArt.cs", "ItemArt.cs", "SlotMap.cs",
        "WarriorPortrait.cs", "WarriorRig.cs",
    ];

    /// <summary>The same as <see cref="Allowed"/>, for the game's scripts.</summary>
    private static readonly Dictionary<string, string[]> AllowedInTheGame = new()
    {
        // The name of a piece of metadata on a node.
        ["BattleArena.cs"] = ["takes", "lies"],
        ["SheetHold.cs"] = ["corner"],

        // The names of the sound buses, the endings of sound files and the names the loops are filed under.
        ["FightSound.cs"] = ["Effects", "Music", "ogg", "wav", "mp3", "music", "wind", "fire", "crowd"],

        // The sections and keys of the settings file, and of the engine's own settings.
        ["GameSettings.cs"] =
        [
            "domina", "hands", "chat", "borderless", "vsync", "gore", "on", "{}_key", "{}_button",
            "display/window/size/window_width_override", "display/window/size/window_height_override",
        ],

        // The name the clock is held under.
        ["DayScreen.cs"] = ["party"],

        // The theme's own word for a label's typeface.
        ["BattleHud.cs"] = ["font"],

        // The names a carved block of the scenery is kept under.
        ["HutScreen.cs"] = ["Hut"],
        ["MarketScreen.cs"] = ["Cart"],
        ["SchoolScreen.cs"] = ["Post"],
        ["SeasonEndScreen.cs"] = ["Board"],
        ["SortieScreen.cs"] = ["Gate"],

        // An analyser's rule and why it is silenced: said to whoever builds the game.
        ["ScreenCulture.cs"] =
            ["Usage", "CA2255", "The assembly is the game itself: Godot loads it and there is no Main to put this in."],

        // The game's own name, and the names the carved blocks of the night are kept under.
        ["TitleScreen.cs"] =
        [
            "Domina", "title night", "title path", "title trees", "title shade", "title foot", "title lantern", "Hall",
            "Lamp", "Rack", "Board", "Gate", "NearLeft", "NearRight",
        ],

        // The names the clock is held under, a theme's word for a typeface, and what a fault is filed under in the
        // journal, which is English in every language.
        ["DojoHub.cs"] =
        [
            "arena", "focus", "introduction", "gate", "vote", "font", "day", "save", "expedition",
            "the save loaded incompletely", "the fight the term was saved on could not be put together again",
        ],

        // The files of the faces, the theme's names of the controls and their states, and a piece of metadata.
        ["UiKit.cs"] =
        [
            "ShipporiMinchoB1-Regular", "ShipporiMinchoB1-SemiBold", "ZenKakuGothicNew-Medium",
            "Label", "Button", "ScrollContainer", "PanelContainer", "ProgressBar", "OptionButton", "LineEdit",
            "font", "panel", "normal", "hover", "pressed", "disabled", "focus", "background", "fill", "clause",
        ],

        // The names the carved blocks of the yard are kept under.
        ["Yard.cs"] =
        [
            "yard night", "yard path", "yard trees", "yard lantern", "Hall", "Lamp", "Hut", "Board", "Rack", "Post",
            "Cart", "Ground", "Gate", "NearLeft", "NearRight",
        ],

        // The key a stroke's picture marks its landing with.
        ["Strokes.cs"] = ["Land"],
    };

    [Fact]
    public void NoSentenceIsWrittenOutsideTheTextFiles()
    {
        List<string> found = [.. Literals().Where(at => !Allowed.GetValueOrDefault(at.File, []).Contains(at.Literal))
            .Select(at => $"{at.File}: \"{at.Literal}\"")];

        Assert.Empty(found);
    }

    [Fact]
    public void TheAllowListHoldsNothingThatIsGone()
    {
        HashSet<(string File, string Literal)> there = [.. Literals()];

        Assert.DoesNotContain(
            Allowed.SelectMany(entry => entry.Value.Select(literal => (entry.Key, literal))),
            allowed => !there.Contains(allowed));
    }

    [Fact]
    public void NoSentenceIsWrittenOnAConvertedScreen()
    {
        List<string> found =
        [
            .. GameLiterals()
                .Where(at => !Unconverted.Contains(at.File)
                    && !AllowedInTheGame.GetValueOrDefault(at.File, []).Contains(at.Literal))
                .Select(at => $"{at.File}: \"{at.Literal}\""),
        ];

        Assert.Empty(found);
    }

    [Fact]
    public void TheGamesListsHoldNothingThatIsGone()
    {
        HashSet<(string File, string Literal)> there = [.. GameLiterals()];

        Assert.Empty(Unconverted.Except(there.Select(at => at.File)));
        Assert.DoesNotContain(
            AllowedInTheGame.SelectMany(entry => entry.Value.Select(literal => (entry.Key, literal))),
            allowed => !there.Contains(allowed));
    }

    [Theory]
    [InlineData("""x.AddThemeColorOverride("font_color", Ink);""")]
    [InlineData("""GD.PushWarning($"The save could not be written: {problem}");""")]
    [InlineData("""x = GD.Load("res://Art/sky.png") ?? Find("stump_left");""")]
    public void TheScanPassesOverWhatNoPlayerReads(string source) => Assert.Empty(Words(source));

    [Theory]
    [InlineData("""x = "Take him"; // "not this" """, "Take him")]
    [InlineData("""x = $"{man.Name} is {(hurt ? "hurt" : "well")}.";""", "hurt|well|{} is {}.")]
    [InlineData("""x = new Term("gold", Say.With(("n", 1)), '"');""", "gold")]
    public void TheScanReadsSourceAsTheCompilerDoes(string source, string literals) =>
        Assert.Equal(literals.Split('|'), Words(source));

    private static IEnumerable<(string File, string Literal)> Literals() =>
        LiteralsUnder(Path.Combine("src", "Domina.Presentation"), ["bin", "obj", "Text"]);

    private static IEnumerable<(string File, string Literal)> GameLiterals() =>
        LiteralsUnder(Path.Combine("src", "Game", "Scripts"), Drawings);

    /// <param name="folder">Where to look, from the top of the repository.</param>
    /// <param name="skipped">Folders and files that are passed over.</param>
    private static IEnumerable<(string File, string Literal)> LiteralsUnder(
        string folder,
        string[] skipped,
        [CallerFilePath] string here = "")
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "..", folder));

        return Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar).Intersect(skipped).Any())
            .SelectMany(path => Words(File.ReadAllText(path)).Select(literal => (Path.GetFileName(path), literal)));
    }

    /// <summary>The literals of a source file that have a word in them, the names of a phrase's holes apart.</summary>
    private static List<string> Words(string source)
    {
        List<string> words = [];
        int at = 0;
        while (at < source.Length)
        {
            if (Starts(source, at, "//"))
            {
                int end = source.IndexOf('\n', at);
                at = end < 0 ? source.Length : end;
            }
            else if (Starts(source, at, "/*"))
            {
                at = source.IndexOf("*/", at, StringComparison.Ordinal) + 2;
            }
            else if (source[at] == '\'')
            {
                at += source[at + 1] == '\\' ? 4 : 3;
            }
            else if (Opens(source, at))
            {
                at = Read(source, at, words);
            }
            else
            {
                at++;
            }
        }

        return words;
    }

    private static bool Starts(string source, int at, string with) =>
        string.CompareOrdinal(source, at, with, 0, with.Length) == 0;

    private static bool Opens(string source, int at) =>
        source[at] == '"' || (source[at] is '$' or '@' && at + 1 < source.Length && source[at + 1] is '"' or '$' or '@');

    /// <summary>
    /// Reads one literal, and those inside its holes; a hole is kept as "{}". Gives back where the literal ends.
    /// </summary>
    private static int Read(string source, int start, List<string> words)
    {
        bool holes = false;
        bool verbatim = false;
        int at = start;
        for (; source[at] != '"'; at++)
        {
            holes |= source[at] == '$';
            verbatim |= source[at] == '@';
        }

        StringBuilder text = new();
        for (at++; ; at++)
        {
            char sign = source[at];
            if (!verbatim && sign == '\\')
            {
                text.Append(sign).Append(source[++at]);
            }
            else if (sign == '"' && verbatim && source[at + 1] == '"')
            {
                text.Append(source[++at]);
            }
            else if (sign == '"')
            {
                break;
            }
            else if (holes && sign == '{' && source[at + 1] == '{')
            {
                text.Append(source[++at]);
            }
            else if (holes && sign == '{')
            {
                text.Append("{}");
                for (int depth = 1; depth > 0;)
                {
                    at++;
                    if (Opens(source, at))
                    {
                        at = Read(source, at, words) - 1;
                        continue;
                    }

                    depth += source[at] == '{' ? 1 : source[at] == '}' ? -1 : 0;
                }
            }
            else
            {
                text.Append(sign);
            }
        }

        string literal = text.ToString();
        if (Word().IsMatch(literal)
            && !IsHoleName(source, start, at + 1, literal)
            && !IsAddress(literal)
            && !IsForTheEngine(source, start))
        {
            words.Add(literal);
        }

        return at + 1;
    }

    /// <summary>The first of a pair handed to a phrase: <c>("day", day)</c>. A call's first argument is not one.</summary>
    private static bool IsHoleName(string source, int start, int end, string literal) =>
        HoleName().IsMatch(literal)
        && PairOpens().IsMatch(source[Math.Max(0, start - 40)..start])
        && source[end..].TrimStart().StartsWith(',');

    /// <summary>A path into the game's files, or a key written with underscores: nobody's sentence.</summary>
    private static bool IsAddress(string literal) =>
        literal.Contains("res://", StringComparison.Ordinal)
        || literal.Contains("user://", StringComparison.Ordinal)
        || SnakeCase().IsMatch(literal);

    /// <summary>
    /// The first argument of a call that no player hears: a theme's or a shader's key, the developer's log, an
    /// exception.
    /// </summary>
    private static bool IsForTheEngine(string source, int start) =>
        EngineCall().IsMatch(source[Math.Max(0, start - 60)..start]);

    [GeneratedRegex("^[a-z0-9]+(_[a-z0-9]+)+$")]
    private static partial Regex SnakeCase();

    [GeneratedRegex(@"(AddTheme\w*Override|SetShaderParameter|GD\.Print\w*|GD\.Push\w+|new \w*Exception)\(\s*$")]
    private static partial Regex EngineCall();

    [GeneratedRegex(@"\p{L}{2}")]
    private static partial Regex Word();

    [GeneratedRegex("^[a-z][a-zA-Z]*$")]
    private static partial Regex HoleName();

    [GeneratedRegex(@"[\(\[,=]\s*\(\s*$")]
    private static partial Regex PairOpens();
}
