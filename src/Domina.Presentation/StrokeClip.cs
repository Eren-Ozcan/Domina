namespace Domina.Presentation;

/// <summary>Which motion a weapon is swung with.</summary>
public enum StrokeKind
{
    /// <summary>One hand, over the shoulder and down: the katana, the tantō, the hooks, a fist.</summary>
    Cut,

    /// <summary>Both hands, from far behind the head to the ground: the nodachi, the tetsubo.</summary>
    Heavy,

    /// <summary>Drawn back along the hip and driven forward: the yari.</summary>
    Thrust,
}

/// <summary>
/// One authored stroke, from the first gathering to the return, with the moment the blade connects marked in it.
/// </summary>
/// <remarks>
/// <para>
/// The clips are Godot animations (<c>src/Game/Art/Strokes</c>), read once into this table of poses, so the
/// animator stays engine-free and no engine call is made a frame.
/// </para>
/// <para>
/// <b>The clip never times the fight.</b> The fight says how far a windup or a recovery has come, the windup plays the
/// clip up to <see cref="Land"/> and the recovery plays the rest, so whatever is authored the blade is drawn on the foe
/// at the step the fight resolves the blow (docs/PLAN-ENGINE-RESOLUTION.md, Phase F).
/// </para>
/// </remarks>
public sealed class StrokeClip
{
    private readonly RigPose[] _poses;

    /// <param name="poses">The clip's poses at even steps from its start to its end; at least two.</param>
    /// <param name="land">Where in the clip the blade connects, between 0 and 1.</param>
    public StrokeClip(IReadOnlyList<RigPose> poses, double land)
    {
        ArgumentNullException.ThrowIfNull(poses);
        ArgumentOutOfRangeException.ThrowIfLessThan(poses.Count, 2);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(land);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(land, 1);

        _poses = [.. poses];
        Land = land;
    }

    /// <summary>Where in the clip the blade connects, 0 to 1.</summary>
    public double Land { get; }

    /// <summary>The pose this far into the fight's windup (0-1).</summary>
    public RigPose Windup(double phase) => At(Math.Clamp(phase, 0, 1) * Land);

    /// <summary>The pose this far into the fight's recovery (0-1).</summary>
    public RigPose Recovery(double phase) => At(Land + (Math.Clamp(phase, 0, 1) * (1 - Land)));

    /// <summary>The motion a weapon of this shape is swung with.</summary>
    public static StrokeKind KindOf(WeaponShape shape) => shape switch
    {
        WeaponShape.Spear => StrokeKind.Thrust,
        WeaponShape.LongBlade or WeaponShape.Club => StrokeKind.Heavy,
        _ => StrokeKind.Cut,
    };

    /// <summary>The same for a weapon known by its drawing, such as one taken up off the ground.</summary>
    public static StrokeKind KindOf(ItemArtKind weapon) => weapon switch
    {
        ItemArtKind.Yari or ItemArtKind.ThrowingSpear => StrokeKind.Thrust,
        ItemArtKind.Nodachi or ItemArtKind.Tetsubo => StrokeKind.Heavy,
        _ => StrokeKind.Cut,
    };

    private RigPose At(double share)
    {
        double place = share * (_poses.Length - 1);
        int from = Math.Min((int)place, _poses.Length - 2);
        return RigPose.Between(_poses[from], _poses[from + 1], (float)(place - from));
    }
}
