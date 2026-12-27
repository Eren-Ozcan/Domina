using Domina.Core.Dojo;

namespace Domina.Presentation;

/// <summary>
/// What a man looks like on the training ground: drill + clock → pose.
/// </summary>
/// <remarks>
/// <para>
/// The counterpart of <see cref="RigAnimator"/> for the yard. It is a second class rather than a
/// state on the first because the two read different things: the fight's animator is driven by
/// <see cref="Domina.Core.Combat.CombatState"/> and carries reaction timers and lost limbs, and a man
/// at the post has none of that — he has a drill and a clock, and that is the whole input.
/// </para>
/// <para>
/// It produces the same <see cref="RigPose"/>, so the yard drives the same rig the arena does and a
/// man drilling in the yard is the same body that walks out of the gate. The poses are deliberately
/// plain: a run on the spot, a press on the ground, a swing, a shuffle, a man sitting still. They say
/// <b>which drill</b> from across the yard and nothing more (docs/GDD.md §10 lists the five).
/// </para>
/// <para>
/// The angles hold for any man, because all his bones grow together; the distances do not. They are written
/// for a man of stature 1 and multiplied by his own, or a tall man's feet go into the ground and a short
/// man's hang over it.
/// </para>
/// <para>
/// Engine-free and stateless but for the clock, like everything else in this assembly: the phase is
/// passed in, so two men on the same drill can be given different phases and the ground does not read
/// as one man copied five times.
/// </para>
/// </remarks>
public static class DrillAnimator
{
    /// <summary>The pose of a man at this moment of his day.</summary>
    /// <param name="activity">What he is doing today — only a training day has a drill in it.</param>
    /// <param name="drill">The drill he is on.</param>
    /// <param name="clock">His own clock, in seconds. Two men are offset so the ground is not a chorus.</param>
    /// <param name="stature">What his bones are multiplied by (<see cref="WarriorLook.Height"/>).</param>
    public static RigPose Pose(DojoActivity activity, Drill drill, double clock, float stature = 1f) => Sized(
        activity switch
        {
            DojoActivity.Training => Drilling(drill, clock),
            DojoActivity.Recovering => Hurt(clock),
            _ => Waiting(clock),
        },
        stature);

    /// <summary>The one pose a man is held in when motion is reduced.</summary>
    /// <remarks>
    /// Not the start of each cycle: a sword at the bottom of its lift or a runner with both feet down is a man
    /// standing about, and with the movement gone the pose alone has to say which drill he is on.
    /// </remarks>
    public static RigPose Held(DojoActivity activity, Drill drill, float stature = 1f) => Pose(
        activity,
        drill,
        activity != DojoActivity.Training
            ? 0
            : drill switch
            {
                // The top of the lift, two thirds into the 1.8 seconds of a cut.
                Drill.Strikes => 0.66 * 1.8,

                // The knee at its highest.
                Drill.Conditioning => Math.PI / 18,
                _ => 0,
            },
        stature);

    /// <summary>The pose of a man of stature 1 on the given drill.</summary>
    public static RigPose Drilling(Drill drill, double clock) => drill switch
    {
        Drill.Strikes => Strikes(clock),
        Drill.Guard => Presses(clock),
        Drill.Footwork => Footwork(clock),
        Drill.Conditioning => Running(clock),
        Drill.Meditation => Sitting(clock),
        _ => Waiting(clock),
    };

    /// <summary>Standing in the yard with nothing to do — the same slow bob the fight waits with.</summary>
    private static RigPose Waiting(double clock)
    {
        float bob = MathF.Sin((float)clock * 1.6f) * 0.03f;

        return new RigPose
        {
            Visible = true,
            Torso = -0.04f + bob,
            Head = 0.03f - bob,
            NearShoulder = -0.29f + bob,
            NearElbow = -0.25f,
            FarShoulder = -0.14f - bob,
            FarElbow = -0.20f,
            NearHip = 0.06f,
            NearKnee = 0.04f,
            FarHip = -0.06f,
            FarKnee = 0.04f,
            Weapon = -0.25f,
        };
    }

    /// <summary>
    /// A man out of the infirmary's bed for the afternoon: standing, favouring one side.
    /// </summary>
    /// <remarks>
    /// He is on the ground and not in the hut because the yard is where the player looks for his men,
    /// and a bed he cannot see tells him nothing. What the pose has to say is <b>not working</b>: the
    /// weight is off one leg and the arms hang, which is the opposite of every drill beside it.
    /// </remarks>
    private static RigPose Hurt(double clock)
    {
        float sway = MathF.Sin((float)clock * 1.1f) * 0.04f;

        return new RigPose
        {
            Visible = true,
            Torso = 0.18f + sway,
            Head = 0.24f,
            NearShoulder = -0.09f,
            NearElbow = -0.10f,
            FarShoulder = -0.04f,
            FarElbow = -0.08f,
            HipOffsetY = 8f,
            Weapon = -0.10f,
        }.Planted(near: (-8, 0), far: (12, 0));
    }

    /// <summary>Strike drill: the sword is raised and cut down, over and over, at nothing.</summary>
    private static RigPose Strikes(double clock)
    {
        // A slow gather and a fast cut: the asymmetry is what makes it read as a strike rather than as
        // an arm waving. Two thirds of the cycle is the lift.
        float cycle = Wrap(clock, 1.8f);
        bool lifting = cycle < 0.66f;
        float t = lifting
            ? Curves.Smooth(cycle / 0.66f)
            : 1f - Curves.Smooth((cycle - 0.66f) / 0.34f);

        return new RigPose
        {
            Visible = true,
            Torso = -0.08f - (0.18f * t),
            Head = 0.06f * t,
            NearShoulder = -0.60f - (2.15f * t),
            NearElbow = -0.70f - (0.40f * t),
            FarShoulder = -0.75f - (1.85f * t),
            FarElbow = -0.55f - (0.55f * t),

            // A long stance that sinks into the cut and comes up with the lift, the feet where they were.
            HipOffsetY = 12f - (7f * t),
            Weapon = -0.35f - (0.20f * t),
        }.Planted(near: (30, 0), far: (-28, 0));
    }

    /// <summary>
    /// Guard drill: presses on the ground, the arms carrying the whole body.
    /// </summary>
    /// <remarks>
    /// The body pivots on the toes: it is laid over by the root rotation until the shoulders are as high as
    /// the arms under them are long, so the toes and the palms share one line at both ends of the press.
    /// </remarks>
    private static RigPose Presses(double clock)
    {
        // Down slowly, up sharply — a press that rose and fell at one rate reads as a hinge.
        float cycle = Wrap(clock, 2.0f);
        float t = cycle < 0.55f
            ? Curves.Smooth(cycle / 0.55f)
            : 1f - Curves.Smooth((cycle - 0.55f) / 0.45f);

        // How far over he is, and how far the elbows are bent back toward his feet. The two go together.
        float over = 1.07f + (0.25f * t);
        float bend = 0.10f + (0.85f * t);
        const float torso = 0.06f;
        float shoulder = bend - over - torso;

        return new RigPose
        {
            Visible = true,
            RootRotation = over,

            // The ankles stand off the ground by the length of the toes under them.
            RootOffsetY = -23f * MathF.Sin(over),

            // Back by half his length, or he lies beside his own shadow.
            RootOffsetX = -85f,
            Torso = torso,
            Head = 0.75f - over - torso,
            NearShoulder = shoulder,
            NearElbow = -2f * bend,
            FarShoulder = shoulder - 0.12f,
            FarElbow = -2f * bend,

            // The sword lies along the ground ahead of his hand, whatever the arm is doing above it.
            Weapon = bend - (MathF.PI / 2),
        };
    }

    /// <summary>Footwork drill: short hops side to side, the body low and the guard up.</summary>
    private static RigPose Footwork(double clock)
    {
        float side = MathF.Sin((float)clock * 4.4f);
        float hop = MathF.Abs(MathF.Sin((float)clock * 8.8f));

        return new RigPose
        {
            Visible = true,
            HipOffsetX = side * 12f,
            HipOffsetY = 28f - (hop * 10f),
            Torso = -0.20f + (side * 0.06f),
            Head = 0.10f,
            NearShoulder = -0.90f,
            NearElbow = -1.05f,
            FarShoulder = -0.75f,
            FarElbow = -0.95f,
            Weapon = -1.20f,
        }.Planted(near: (46 + (side * 16), hop * 7), far: (-42 + (side * 16), hop * 7));
    }

    /// <summary>Conditioning drill: running on the spot, knees high, arms swinging.</summary>
    private static RigPose Running(double clock)
    {
        float run = MathF.Sin((float)clock * 9f);
        float near = MathF.Max(0, run);
        float far = MathF.Max(0, -run);

        // Off the ground only as the legs change over; at the top of a knee the other foot stands.
        float hop = MathF.Pow(MathF.Abs(MathF.Cos((float)clock * 9f)), 3) * 7f;

        return new RigPose
        {
            Visible = true,
            Torso = -0.22f,
            Head = 0.12f,
            HipOffsetY = -hop,

            // Tucked up for running, or the legs he is running on are under the cloth.
            SkirtShort = 0.32f,

            // Each arm swings against its own leg: a positive shoulder is the arm drawn back.
            NearShoulder = -0.10f + (run * 0.55f),
            NearElbow = -1.15f,
            FarShoulder = -0.10f - (run * 0.55f),
            FarElbow = -1.15f,

            // The knee comes up rather than the stride going out: he is not covering ground. A negative
            // hip is the thigh swung forward. The shin only hangs from the knee: folded further back it goes
            // behind the hakama, and a man with one leg in sight reads as hopping.
            NearHip = -1.45f * near,
            NearKnee = 1.50f * near,
            FarHip = -1.45f * far,
            FarKnee = 1.50f * far,
            Weapon = -1.20f,
        };
    }

    /// <summary>
    /// Meditation: sitting on his heels, hands on his thighs, and nothing moving but his breath.
    /// </summary>
    /// <remarks>
    /// The one drill with no motion in it, deliberately — the day the sword is not touched
    /// (<see cref="Drill.Meditation"/>) has to be the one figure on the ground that is still.
    /// </remarks>
    private static RigPose Sitting(double clock)
    {
        float breath = MathF.Sin((float)clock * 0.9f) * 0.02f;

        return new RigPose
        {
            Visible = true,

            // Seiza: the knees and toes on the ground, the thighs coming down forward to them and the
            // shins folded back under, so the seat rests over the heels.
            HipOffsetY = 78f,
            RootOffsetY = -5f,
            Torso = 0.02f + breath,
            Head = 0.14f - breath,

            // The cloth lies along the lap; hanging as it does over a standing leg it would go into the ground.
            SkirtTurn = -0.50f,
            SkirtShort = 0.34f,
            NearShoulder = -0.10f - breath,
            NearElbow = -0.12f,
            FarShoulder = -0.35f - breath,
            FarElbow = -0.75f,
            NearHip = -1.30f,
            NearKnee = 2.72f,
            FarHip = -1.24f,
            FarKnee = 2.66f,

            // The sword is laid on the ground at his side, the hand by it: it is not being held today.
            Weapon = -1.35f + breath,
        };
    }

    /// <summary>The same pose on a man whose bones are this much longer: only the distances grow.</summary>
    private static RigPose Sized(RigPose pose, float stature) => pose with
    {
        RootOffsetX = pose.RootOffsetX * stature,
        RootOffsetY = pose.RootOffsetY * stature,
        HipOffsetX = pose.HipOffsetX * stature,
        HipOffsetY = pose.HipOffsetY * stature,
    };

    /// <summary>Bends both legs so that each ankle is where it is put, however low the hips are.</summary>
    /// <param name="near">How far ahead of him the near foot is, and how far off the ground.</param>
    /// <param name="far">The same for the far foot.</param>
    internal static RigPose Planted(this RigPose pose, (float Ahead, float Up) near, (float Ahead, float Up) far)
    {
        (float nearHip, float nearKnee) = OnTheSole(pose, near);
        (float farHip, float farKnee) = OnTheSole(pose, far);
        return pose with { NearHip = nearHip, NearKnee = nearKnee, FarHip = farHip, FarKnee = farKnee };
    }

    /// <summary>The leg for a foot whose sole, not its ankle, is put where it is asked for.</summary>
    /// <remarks>
    /// The rig has no ankle: the foot turns with the shin, so a leg slanted back dips its toes under the ground
    /// and one slanted forward dips its heel. The ankle is raised by as much.
    /// </remarks>
    private static (float Hip, float Knee) OnTheSole(in RigPose pose, (float Ahead, float Up) foot)
    {
        const float toe = 25f;
        const float heel = 10f;

        (float hip, float knee) = Leg(pose, foot);
        float slant = MathF.Sin(hip + knee);
        return Leg(pose, (foot.Ahead, foot.Up + (slant > 0 ? toe * slant : -heel * slant)));
    }

    /// <summary>Hip and knee for a thigh and a shin of one length to reach from the hip to the ankle.</summary>
    private static (float Hip, float Knee) Leg(in RigPose pose, (float Ahead, float Up) foot)
    {
        const float bone = 62f;
        const float standing = 2 * bone;

        float ahead = foot.Ahead - pose.HipOffsetX;
        float down = standing - pose.HipOffsetY - foot.Up;
        float reach = MathF.Min(standing, MathF.Sqrt((ahead * ahead) + (down * down)));
        float knee = 2 * MathF.Acos(reach / standing);
        return (MathF.Atan2(-ahead, down) - (knee / 2), knee);
    }

    /// <summary>Where in a cycle of this length the clock stands, 0-1.</summary>
    private static float Wrap(double clock, float seconds)
    {
        float phase = (float)(clock / seconds);
        return phase - MathF.Floor(phase);
    }
}
