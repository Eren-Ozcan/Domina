using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>How much of what a blade does to a man is drawn.</summary>
public enum GoreLevel
{
    /// <summary>Everything, as the game is drawn.</summary>
    AsDrawn,

    /// <summary>No blood and no open wound; a limb that is cut off still falls and lies there.</summary>
    NoBlood,

    /// <summary>The same, and a limb that is cut off is gone at once.</summary>
    NoSeveredLimbs,
}

/// <summary>
/// What is shown at which <see cref="GoreLevel"/>, for the figures and the bursts to ask.
/// </summary>
/// <remarks>
/// <para>
/// Drawing only. The fight is never told the level: the same seed gives the same events at every one of them.
/// </para>
/// <para>
/// <b>What a blow did is always told.</b> A lost limb decides what a man can do for the rest of his life, so it is
/// never hidden, only covered: at every level the limb is off him, and the log names it. Sparks, dust and the
/// splinters of a plate are no gore and are at every level the same.
/// </para>
/// </remarks>
public static class GoreModel
{
    /// <summary>The levels, from the most to the least.</summary>
    public static IReadOnlyList<GoreLevel> Levels { get; } = Enum.GetValues<GoreLevel>();

    /// <summary>Is blood drawn: in the air, running down a man, on the ground, and red on a face that lost an eye?</summary>
    public static bool ShowsBlood(GoreLevel level) => level == GoreLevel.AsDrawn;

    /// <summary>
    /// Is the cut itself drawn, on the man and on what came off him? If not, his is bound in cloth from the first moment.
    /// </summary>
    public static bool ShowsOpenWounds(GoreLevel level) => level == GoreLevel.AsDrawn;

    /// <summary>Does a limb that is cut off fall and lie on the ground? What was in its hand falls at every level.</summary>
    public static bool ShowsSeveredLimbs(GoreLevel level) => level != GoreLevel.NoSeveredLimbs;

    /// <summary>What a blow throws up at this level.</summary>
    /// <remarks>
    /// Where there is no blood there is dust, off the cloth he wears: with nothing in its place a blow that landed
    /// would look like one that missed.
    /// </remarks>
    public static HitMark MarkOf(HitMark mark, GoreLevel level) =>
        mark == HitMark.Blood && !ShowsBlood(level) ? HitMark.Dust : mark;

    /// <summary>What the settings sheet calls it.</summary>
    public static string NameOf(GoreLevel level) => (level switch
    {
        GoreLevel.NoBlood => GoreText.NoBlood,
        GoreLevel.NoSeveredLimbs => GoreText.NoSeveredLimbs,
        _ => GoreText.AsDrawn,
    }).ToString();

    /// <summary>The next level; after the last it starts again.</summary>
    public static GoreLevel After(GoreLevel level) => Levels[((int)level + 1) % Levels.Count];

    /// <summary>The word a level is kept under in a file.</summary>
    public static string Write(GoreLevel level) => level switch
    {
        GoreLevel.NoBlood => "no_blood",
        GoreLevel.NoSeveredLimbs => "no_severed_limbs",
        _ => "as_drawn",
    };

    /// <summary>The level a file says; the one the game came with when what it says is none.</summary>
    public static GoreLevel Read(string? written)
    {
        foreach (GoreLevel level in Levels)
        {
            if (Write(level) == written)
            {
                return level;
            }
        }

        return GoreLevel.AsDrawn;
    }
}
