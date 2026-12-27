namespace Domina.Presentation;

/// <summary>
/// A warrior's pose in a single frame: every bone's angle, in radians.
/// </summary>
/// <remarks>
/// <para>
/// The exact counterpart of the locked rig (see <c>docs/PROGRESS.md</c> → "The locked rig"). The
/// <b>near</b> side is the one facing the player, the one holding the weapon; the <b>far</b> side stays
/// behind the body. The severing points are the shoulder and the hip, which is why the arm and leg
/// chains are addressed separately.
/// </para>
/// <para>
/// Adding a field is not cheap: a new field means reviewing every pose. When art arrives this type
/// stays the same, only the drawing hung on the bone changes.
/// </para>
/// </remarks>
public readonly record struct RigPose
{
    /// <summary>The whole body toppling — used only in death.</summary>
    public float RootRotation { get; init; }

    /// <summary>
    /// The whole body lifted off the ground it stands on; a positive value sinks it.
    /// </summary>
    /// <remarks>
    /// It is applied <b>before</b> <see cref="RootRotation"/> and is therefore straight up and down in
    /// the scene whatever the body is doing. The yard's press-ups are what it exists for: a body laid
    /// flat pivots on the feet and ends up lying <i>on</i> the ground, with the arms that are supposed
    /// to be holding it up reaching down through it. Every other pose leaves it at zero and is
    /// unchanged.
    /// </remarks>
    public float RootOffsetY { get; init; }

    /// <summary>The whole body shifted along the ground; a negative value is backwards, away from the foe.</summary>
    /// <remarks>
    /// Only the evasions fill it: a man who steps or rolls clear of a blade has to be seen to leave the
    /// spot, and he is back where the fight put him by the time the move ends. It never moves him in the
    /// fight; where he stands is the core's.
    /// </remarks>
    public float RootOffsetX { get; init; }

    /// <summary>The hip's horizontal shift from its resting point (filled while limping).</summary>
    public float HipOffsetX { get; init; }

    /// <summary>The hip sinking; a positive value goes down (filled while limping).</summary>
    public float HipOffsetY { get; init; }

    public float Torso { get; init; }

    public float Head { get; init; }

    /// <summary>The upper arm against the torso; zero hangs it straight down.</summary>
    /// <remarks>
    /// The same sense for every limb of a man facing right: <b>negative swings it forward</b>, positive
    /// backward. A quarter turn forward (-1.57) points the arm at the foe, a half turn (-3.14) straight up.
    /// An elbow folds on the negative side and a knee on the positive.
    /// </remarks>
    public float NearShoulder { get; init; }

    public float NearElbow { get; init; }

    public float FarShoulder { get; init; }

    public float FarElbow { get; init; }

    public float NearHip { get; init; }

    public float NearKnee { get; init; }

    public float FarHip { get; init; }

    public float FarKnee { get; init; }

    public float Weapon { get; init; }

    /// <summary>The blend ratio toward the pain colour (0-1) — it rises at the moment of taking a hit.</summary>
    public float HurtBlend { get; init; }

    /// <summary>A turn of the hakama beyond the one it takes from the legs, for a man sitting on them.</summary>
    public float SkirtTurn { get; init; }

    /// <summary>The share of the hakama's length gathered up out of the way, 0 to 1.</summary>
    public float SkirtShort { get; init; }

    /// <summary>Is the warrior visible in the scene? It switches off when he leaves the arena.</summary>
    public bool Visible { get; init; }

    /// <summary>The same pose for a man who has lost his sword arm: the far arm does what the near one did.</summary>
    /// <remarks>
    /// The far arm is behind him, so where the near one would pass over his body or his head this one would be hidden by
    /// it, and the weapon with it. It is held ahead of his body when he runs, and raised in front of his face and not
    /// behind it; there the elbow makes up the turn, so the hand and the edge still point the way the blow has them.
    /// </remarks>
    public RigPose OffHanded()
    {
        if (NearShoulder > Ahead)
        {
            // Running, the near arm trails the weapon behind him. This one carries it in front.
            return this with
            {
                FarShoulder = Ahead + ((NearShoulder - Ahead) * 0.2f),
                FarElbow = MathF.Min(NearElbow, -0.55f),
                Weapon = MathF.Min(Weapon, 0),
            };
        }

        float shoulder = MathF.Max(NearShoulder, Raised);
        return this with { FarShoulder = shoulder, FarElbow = NearElbow + NearShoulder - shoulder };
    }

    /// <summary>The furthest back the far arm hangs before his own body hides it.</summary>
    private const float Ahead = -0.80f;

    /// <summary>The highest the far arm is lifted before his own head hides it.</summary>
    private const float Raised = -2.05f;

    /// <summary>The pose this share of the way from one to the other, bone by bone.</summary>
    public static RigPose Between(in RigPose from, in RigPose to, float share) => new()
    {
        Visible = from.Visible,
        RootRotation = float.Lerp(from.RootRotation, to.RootRotation, share),
        RootOffsetX = float.Lerp(from.RootOffsetX, to.RootOffsetX, share),
        RootOffsetY = float.Lerp(from.RootOffsetY, to.RootOffsetY, share),
        HipOffsetX = float.Lerp(from.HipOffsetX, to.HipOffsetX, share),
        HipOffsetY = float.Lerp(from.HipOffsetY, to.HipOffsetY, share),
        Torso = float.Lerp(from.Torso, to.Torso, share),
        Head = float.Lerp(from.Head, to.Head, share),
        NearShoulder = float.Lerp(from.NearShoulder, to.NearShoulder, share),
        NearElbow = float.Lerp(from.NearElbow, to.NearElbow, share),
        FarShoulder = float.Lerp(from.FarShoulder, to.FarShoulder, share),
        FarElbow = float.Lerp(from.FarElbow, to.FarElbow, share),
        NearHip = float.Lerp(from.NearHip, to.NearHip, share),
        NearKnee = float.Lerp(from.NearKnee, to.NearKnee, share),
        FarHip = float.Lerp(from.FarHip, to.FarHip, share),
        FarKnee = float.Lerp(from.FarKnee, to.FarKnee, share),
        Weapon = float.Lerp(from.Weapon, to.Weapon, share),
        HurtBlend = float.Lerp(from.HurtBlend, to.HurtBlend, share),
        SkirtTurn = float.Lerp(from.SkirtTurn, to.SkirtTurn, share),
        SkirtShort = float.Lerp(from.SkirtShort, to.SkirtShort, share),
    };
}
