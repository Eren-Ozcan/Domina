using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Core.Campaign;

/// <summary>
/// Which ground an ordinary job off the board is fought on (the balance trial's No. 17,
/// <see cref="Model.TrialRules.BoardFields"/>).
/// </summary>
/// <remarks>
/// A pure function of the term's seed and the day the job was posted, on a stream of its own: the same posting
/// always has the same ground however often it is read, and no other draw of the term moves because of it.
/// docs/GDD.md §4 forbids none of the five for a job, so they have equal shares.
/// </remarks>
public static class FieldDraw
{
    /// <summary>The share of the ordinary jobs fought off the open field.</summary>
    public const double Share = 1.0 / 3;

    private const ulong Salt = 0x7A7E_F1E1_D50F_0A17;

    private static readonly FieldFeature[] Fields =
    [
        FieldFeature.Fog, FieldFeature.Mud, FieldFeature.Bridge, FieldFeature.Night, FieldFeature.Tate,
    ];

    /// <summary>The ground of the job posted on this day.</summary>
    public static FieldFeature Of(ulong seed, int postedDay)
    {
        SeededRandom stream = new(seed ^ Salt ^ ((ulong)postedDay * 0x9E37_79B9_7F4A_7C15));

        return stream.NextDouble() < Share ? Fields[stream.NextInt(Fields.Length)] : FieldFeature.Open;
    }
}
