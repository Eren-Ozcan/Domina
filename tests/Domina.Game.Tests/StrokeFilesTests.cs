using System.Globalization;
using System.Text.RegularExpressions;
using Domina.Core.Combat;
using Domina.Presentation;

namespace Domina.Game.Tests;

/// <summary>The stroke files as text, since these tests run without the engine.</summary>
public class StrokeFilesTests
{
    /// <summary>
    /// The clip's blow sits where the fight resolves it, so what the editor plays is the fight's own rhythm. A weapon that is
    /// to strike earlier or later is a change to the fight, with its own measurement, and not an edit of the file.
    /// </summary>
    [Theory]
    [InlineData(StrokeKind.Cut)]
    [InlineData(StrokeKind.Heavy)]
    [InlineData(StrokeKind.Thrust)]
    [InlineData(StrokeKind.Throw)]
    [InlineData(StrokeKind.Shoot)]
    public void TheBlowIsMarkedWhereTheFightResolvesIt(StrokeKind kind)
    {
        string text = File.ReadAllText(PathOf(kind));
        double length = Number(text, @"^length = ([\d.]+)");
        string method = text[text.IndexOf("type = \"method\"", StringComparison.Ordinal)..];

        Assert.Contains("\"method\": &\"Land\"", method);
        Assert.Equal(CombatTuning.Default.WindupFraction, Number(method, @"""times"": PackedFloat32Array\(([\d.]+)\)") / length, 3);
    }

    /// <summary>A track under a name the pose does not have would be dropped without a word.</summary>
    [Theory]
    [InlineData(StrokeKind.Cut)]
    [InlineData(StrokeKind.Heavy)]
    [InlineData(StrokeKind.Thrust)]
    [InlineData(StrokeKind.Throw)]
    [InlineData(StrokeKind.Shoot)]
    public void EveryTrackMovesABoneOfThePose(StrokeKind kind)
    {
        string[] bones = [.. Regex.Matches(File.ReadAllText(PathOf(kind)), @"NodePath\("".:(\w+)""\)").Select(m => m.Groups[1].Value)];

        Assert.NotEmpty(bones);
        Assert.All(bones, bone => Assert.Equal(typeof(float), typeof(RigPose).GetProperty(bone)?.PropertyType));
    }

    private static double Number(string text, string pattern) =>
        double.Parse(Regex.Match(text, pattern, RegexOptions.Multiline).Groups[1].Value, CultureInfo.InvariantCulture);

    private static string PathOf(StrokeKind kind)
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Domina.slnx")))
        {
            root = root.Parent;
        }

        return Path.Combine(root!.FullName, "src", "Game", "Art", "Strokes", $"{kind.ToString().ToLowerInvariant()}.tres");
    }
}
