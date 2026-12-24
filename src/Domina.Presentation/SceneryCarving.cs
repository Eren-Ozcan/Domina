namespace Domina.Presentation;

/// <summary>
/// The hand that carves the scenery's blocks: how wide a line is along its length, and where a mark falls.
/// </summary>
/// <remarks>
/// Scenery is a fixed sequence and never a die: a yard that changed between two openings of a sheet, or a field
/// that changed between two watchings of one seed, could not be compared with itself.
/// </remarks>
public static class SceneryCarving
{
    /// <summary>The thinnest a carved line gets, as a share of its own width.</summary>
    public const float Thinnest = 0.55f;

    /// <summary>The widest a carved line gets, as a share of its own width.</summary>
    public const float Widest = 1.35f;

    /// <summary>One number of a fixed sequence, from 0 up to but not including 1.</summary>
    public static float Roll(int seed, int at)
    {
        unchecked
        {
            uint mixed = ((uint)seed * 374761393u) + ((uint)at * 668265263u);
            mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
            mixed ^= mixed >> 16;
            return (mixed & 0xFFFFFF) / 16777216f;
        }
    }

    /// <summary>The same sequence, between two values.</summary>
    public static float Between(int seed, int at, float from, float to) => from + (Roll(seed, at) * (to - from));

    /// <summary>A slow wander between 0 and 1 along a length: the sequence, eased from one number to the next.</summary>
    public static float Wander(int seed, float along)
    {
        int at = (int)MathF.Floor(along);
        float share = along - at;
        float eased = share * share * (3f - (2f * share));
        float from = Roll(seed, at);
        return from + ((Roll(seed, at + 1) - from) * eased);
    }

    /// <summary>
    /// How wide a carved line is at a point of its length, as a share of its own width: the knife presses and
    /// lets go about once in a finger's length.
    /// </summary>
    public static float Width(int seed, float along) =>
        Thinnest + (Wander(seed, along / 34f) * (Widest - Thinnest));

    /// <summary>
    /// The share of the second colour on one step of a stepped gradation. The first step is all the first
    /// colour and the last all the second.
    /// </summary>
    public static float Step(int step, int steps) =>
        steps <= 1 ? 0f : Math.Clamp(step / (float)(steps - 1), 0f, 1f);
}
