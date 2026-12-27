using System.Globalization;

namespace Domina.Presentation;

/// <summary>The arena's command-line arguments.</summary>
/// <param name="Seed">The seed of the fight to watch.</param>
/// <param name="SpeedMultiplier">Playback speed; 1 = real time.</param>
/// <param name="StandIn">
/// Draws every man as the stand-in figure built in code instead of the cutout drawings
/// (docs/ROADMAP.md, 2.2). A way to compare the two, not a setting: the drawings are the default.
/// </param>
/// <param name="Gore">How much gore the demo fight draws; it reads no settings file.</param>
public readonly record struct ArenaArguments(
    long? Seed, double? SpeedMultiplier, bool StandIn = false, GoreLevel Gore = GoreLevel.AsDrawn)
{
    /// <summary>
    /// Reads arguments in the form <c>-- --seed 52 --speed 4 --stand-in --gore no_blood</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What determinism buys in practice: when batch simulation reports an interesting fight ("the
    /// warrior loses an arm on seed 52"), that fight can be watched in the arena exactly as it was. This
    /// is the main route for debugging.
    /// </para>
    /// <para>
    /// Unrecognised arguments are silently skipped: Godot can put its own arguments in the same array,
    /// and the arena does not have to know what they are.
    /// </para>
    /// </remarks>
    public static ArenaArguments Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);

        long? seed = null;
        double? speed = null;
        GoreLevel gore = GoreLevel.AsDrawn;
        bool standIn = args.Contains("--stand-in");

        for (int i = 0; i < args.Count - 1; i++)
        {
            switch (args[i])
            {
                case "--seed" when long.TryParse(
                    args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedSeed):
                    seed = parsedSeed;
                    break;

                case "--speed" when double.TryParse(
                    args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedSpeed)
                    && parsedSpeed > 0:
                    speed = parsedSpeed;
                    break;

                case "--gore":
                    gore = GoreModel.Read(args[i + 1]);
                    break;

                default:
                    break;
            }
        }

        return new ArenaArguments(seed, speed, standIn, gore);
    }
}
