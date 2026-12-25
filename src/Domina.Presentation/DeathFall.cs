using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>What brought a man down, as far as his fall shows it.</summary>
public enum DeathKind
{
    /// <summary>An edge, a point or light iron: the knees go first.</summary>
    Cut,

    /// <summary>The weight of a tetsubo: he leaves his feet.</summary>
    Blow,

    /// <summary>An arrow, a star or a spear out of the air.</summary>
    Missile,

    /// <summary>Nobody struck him: he folds over what is in him.</summary>
    Poison,

    /// <summary>The blow that killed him took an arm.</summary>
    ArmLost,

    /// <summary>The blow that killed him took a leg, and there is nothing to stand on.</summary>
    LegLost,
}

/// <summary>How a man goes down.</summary>
/// <param name="Kind">What did it.</param>
/// <param name="FromBehind">Did it come from behind him? Then he goes down on his face.</param>
/// <param name="Lost">The limb the blow took, when it took one.</param>
public readonly record struct DeathFall(DeathKind Kind, bool FromBehind = false, BodyPart? Lost = null)
{
    /// <summary>Did a blow from there reach a man on this spot from behind?</summary>
    /// <remarks>Two men on one spot face each other, whatever the last hair of ground between them says.</remarks>
    /// <param name="facing">Which way he faces: 1 to the right, -1 to the left.</param>
    /// <param name="man">Where he stands along the line.</param>
    /// <param name="striker">Where the man who struck him stands.</param>
    public static bool Behind(int facing, double man, double striker) => (striker - man) * facing < -1;
}

/// <summary>One death, with the man who brought it about when there is one.</summary>
public readonly record struct WarriorFall(WarriorId Warrior, DeathKind Kind, WarriorId? By, BodyPart? Lost);

/// <summary>
/// Reads out of the event stream how each man was killed.
/// </summary>
/// <remarks>
/// The death itself says only wounds, a grievous blow or poison, so the blow before it is remembered for every man:
/// who struck it and with what. The same pattern as <see cref="ReactionReader"/>, and like it no die is thrown: a
/// fight watched twice has the same deaths in it.
/// </remarks>
/// <param name="carried">What each man walked in with.</param>
public sealed class DeathReader(Func<WarriorId, ItemArtKind> carried)
{
    private readonly Dictionary<WarriorId, ItemArtKind> _hands = [];
    private readonly Dictionary<WarriorId, (DeathKind Kind, WarriorId By)> _blows = [];
    private readonly Dictionary<WarriorId, (BodyPart Part, double At)> _limbs = [];
    private readonly List<WarriorFall> _buffer = [];

    /// <summary>The number of events read so far.</summary>
    public int Consumed { get; private set; }

    /// <summary>The deaths since the last call. The list is reused on the next one.</summary>
    public IReadOnlyList<WarriorFall> Drain(IReadOnlyList<BattleEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        _buffer.Clear();
        for (; Consumed < events.Count; Consumed++)
        {
            Read(events[Consumed]);
        }

        return _buffer;
    }

    private void Read(BattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case AttackLanded landed:
                Struck(landed.Defender, landed.Attacker);
                break;

            // A stance shaken hard enough kills as well.
            case AttackBlocked blocked:
                Struck(blocked.Defender, blocked.Attacker);
                break;

            case ProjectileHit hit:
                _blows[hit.Defender] = (DeathKind.Missile, hit.Attacker);
                break;

            case WeaponDropped dropped:
                _hands[dropped.Warrior] = ItemArtKind.Fists;
                break;

            case WeaponPickedUp found:
                _hands[found.Warrior] = ItemArtKinds.OfWeapon(found.Weapon);
                break;

            case WarriorDismembered lost:
                _limbs[lost.Warrior] = (lost.Part, lost.AtSeconds);
                break;

            case WarriorDied died:
                _buffer.Add(Fall(died));
                break;

            default:
                break;
        }
    }

    private void Struck(WarriorId man, WarriorId by)
    {
        ItemArtKind weapon = _hands.TryGetValue(by, out ItemArtKind held) ? held : carried(by);
        _blows[man] = (weapon == ItemArtKind.Tetsubo ? DeathKind.Blow : DeathKind.Cut, by);
    }

    private WarriorFall Fall(WarriorDied died)
    {
        if (died.Cause == DeathCause.Poison)
        {
            return new WarriorFall(died.Warrior, DeathKind.Poison, null, null);
        }

        (DeathKind kind, WarriorId? by) = _blows.TryGetValue(died.Warrior, out (DeathKind Kind, WarriorId By) blow)
            ? (blow.Kind, blow.By)
            : (DeathKind.Cut, (WarriorId?)null);

        // Only the limb this same blow took: he may have fought on for a minute without another one.
        return _limbs.TryGetValue(died.Warrior, out (BodyPart Part, double At) limb)
            && limb.At == died.AtSeconds
            && (limb.Part.IsArm() || limb.Part.IsLeg())
                ? new WarriorFall(died.Warrior, limb.Part.IsArm() ? DeathKind.ArmLost : DeathKind.LegLost, by, limb.Part)
                : new WarriorFall(died.Warrior, kind, by, null);
    }
}

/// <summary>
/// The poses of a man going down, from the one he was in to the one he lies in.
/// </summary>
/// <remarks>
/// <para>
/// Each fall is three poses with a time on each. The body meets the ground at <see cref="Down"/>, which is when the
/// fall is heard and its dust goes up (<see cref="FightCueReader"/>); none is longer than another and nothing is held
/// for the eye (docs/VISION.md, the third pillar).
/// </para>
/// <para>
/// He turns about his feet, or about his knees when those went first, and the spot he turns about is his own:
/// <see cref="FieldSpread"/> goes on deciding where the fallen lie.
/// </para>
/// </remarks>
public static class DeathPoses
{
    /// <summary>Seconds from his death to his body on the ground.</summary>
    public const double Down = 0.55;

    /// <summary>How far the hip comes down when he is on his knees.</summary>
    private const float Knees = 58f;

    /// <summary>The pose this long after he died.</summary>
    /// <param name="fall">How he goes down.</param>
    /// <param name="lies">Which way his limbs come to lie; any number, the same one always lies the same.</param>
    /// <param name="caught">The pose he was in when it happened.</param>
    /// <param name="since">Seconds since he died.</param>
    public static RigPose At(DeathFall fall, int lies, in RigPose caught, double since)
    {
        (double at, RigPose struck, double later, RigPose going, RigPose lying) = Keys(fall);
        lying = Settled(lying, fall, lies);
        RigPose start = Upright(caught);

        // The blow is sharp, the knees give evenly, and the ground comes up faster and faster.
        return since < at ? RigPose.Between(start, struck, Curves.Smooth(since / at))
            : since < later ? RigPose.Between(struck, going, Curves.Smooth((since - at) / (later - at)))
            : RigPose.Between(going, lying, (float)Math.Pow(Math.Min(1, (since - later) / (Down - later)), 1.7));
    }

    private static (double At, RigPose Struck, double Later, RigPose Going, RigPose Lying) Keys(DeathFall fall) =>
        (fall.Kind, fall.FromBehind) switch
        {
            (DeathKind.Blow, false) => (0.07, Folded, 0.27, ThrownBack, OnHisBack),
            (DeathKind.Blow, true) => (0.07, Arched, 0.27, ThrownForward, Sprawled),
            (DeathKind.Missile, false) => (0.08, Jolted, 0.32, SinkingBack, HoldingIt(OnHisBack, -0.55f)),
            (DeathKind.Missile, true) => (0.08, Arched, 0.32, OnOneKnee, HoldingIt(OnHisFace, 0.6f)),
            (DeathKind.Poison, _) => (0.16, Doubled, 0.36, DoubledOnHisKnees, CurledUp),
            (DeathKind.ArmLost, false) => (0.10, Clutching(Jolted, fall.Lost), 0.32, Clutching(SinkingBack, fall.Lost), Clutching(OnHisBack, fall.Lost) with { Weapon = 0.85f }),
            (DeathKind.ArmLost, true) => (0.10, Clutching(Arched, fall.Lost), 0.32, Clutching(OnHisKnees, fall.Lost), Clutching(OnHisFace, fall.Lost) with { Weapon = -0.45f }),
            (DeathKind.LegLost, false) => (0.12, Tipping(-0.10f), 0.30, SatDown, OnHisSide),
            (DeathKind.LegLost, true) => (0.12, Tipping(0.22f), 0.30, ThrownForward with { RootOffsetY = 0, HipOffsetY = 30f }, Sprawled),
            (_, false) => (0.10, Jolted, 0.32, OnHisKnees, OnHisFace),
            (_, true) => (0.10, Arched, 0.30, ThrownForward with { RootOffsetY = 0, HipOffsetY = 12f }, Sprawled),
        };

    // ------------------------------------------------------------- the moment it reaches him

    /// <summary>Knocked back on his heels, the arms gone loose.</summary>
    private static RigPose Jolted => new()
    {
        Visible = true,
        RootRotation = -0.06f,
        HipOffsetY = 8f,
        Torso = -0.26f,
        Head = -0.22f,
        NearShoulder = -0.35f,
        NearElbow = -0.35f,
        FarShoulder = -0.55f,
        FarElbow = -0.80f,
        NearHip = -0.10f,
        NearKnee = 0.42f,
        FarHip = -0.28f,
        FarKnee = 0.40f,
        Weapon = 0.10f,
    };

    /// <summary>Struck in the back: the chest goes out in front of him.</summary>
    private static RigPose Arched => new()
    {
        Visible = true,
        RootRotation = 0.12f,
        Torso = -0.34f,
        Head = -0.40f,
        NearShoulder = 0.25f,
        NearElbow = -0.55f,
        FarShoulder = 0.10f,
        FarElbow = -0.60f,
        NearHip = 0.18f,
        NearKnee = 0.25f,
        FarHip = -0.20f,
        FarKnee = 0.20f,
        Weapon = 0.20f,
    };

    /// <summary>Folded over the weight that went into him.</summary>
    private static RigPose Folded => new()
    {
        Visible = true,
        RootRotation = -0.16f,
        Torso = 0.55f,
        Head = 0.30f,
        NearShoulder = -1.25f,
        NearElbow = -0.25f,
        FarShoulder = -1.35f,
        FarElbow = -0.25f,
        NearHip = -0.35f,
        NearKnee = 0.30f,
        FarHip = -0.20f,
        FarKnee = 0.25f,
        Weapon = 0.10f,
    };

    /// <summary>Bent over his belly with both arms round it.</summary>
    private static RigPose Doubled => new()
    {
        Visible = true,
        HipOffsetY = 14f,
        Torso = 0.58f,
        Head = 0.42f,
        NearShoulder = -0.45f,
        NearElbow = -1.75f,
        FarShoulder = -0.55f,
        FarElbow = -1.75f,
        NearHip = -0.45f,
        NearKnee = 0.62f,
        FarHip = -0.15f,
        FarKnee = 0.50f,
        Weapon = 1.10f,
    };

    /// <summary>The leg he stood on is gone from under him.</summary>
    private static RigPose Tipping(float lean) => new()
    {
        Visible = true,
        RootRotation = lean,
        HipOffsetY = 26f,
        Torso = 0.10f,
        Head = 0.20f,
        NearShoulder = -1.05f,
        NearElbow = -0.40f,
        FarShoulder = -1.45f,
        FarElbow = -0.35f,
        NearHip = -0.45f,
        NearKnee = 0.95f,
        FarHip = -0.45f,
        FarKnee = 0.95f,
        Weapon = -0.10f,
    };

    // ------------------------------------------------------------- on the way down

    private static RigPose OnHisKnees => new()
    {
        Visible = true,
        RootRotation = 0.06f,
        HipOffsetY = Knees,
        Torso = 0.20f,
        Head = 0.36f,
        NearShoulder = -0.30f,
        NearElbow = -0.20f,
        FarShoulder = -0.32f,
        FarElbow = -0.25f,
        NearHip = -0.06f,
        NearKnee = 1.46f,
        FarHip = 0.14f,
        FarKnee = 1.30f,
        Weapon = 0.30f,
    };

    private static RigPose OnOneKnee => OnHisKnees with
    {
        HipOffsetY = 50f,
        Torso = 0.10f,
        NearHip = -1.10f,
        NearKnee = 1.25f,
    };

    private static RigPose DoubledOnHisKnees => Doubled with
    {
        RootRotation = 0.10f,
        HipOffsetY = Knees,
        Torso = 0.80f,
        Head = 0.50f,
        NearHip = -0.06f,
        NearKnee = 1.46f,
        FarHip = 0.14f,
        FarKnee = 1.30f,
    };

    private static RigPose SinkingBack => new()
    {
        Visible = true,
        RootRotation = -0.42f,
        HipOffsetY = 34f,
        Torso = -0.06f,
        Head = 0.18f,
        NearShoulder = -0.25f,
        NearElbow = -0.40f,
        FarShoulder = -0.55f,
        FarElbow = -0.70f,
        NearHip = -0.70f,
        NearKnee = 1.15f,
        FarHip = -0.35f,
        FarKnee = 0.95f,
        Weapon = 0.20f,
    };

    private static RigPose SatDown => SinkingBack with
    {
        RootRotation = -0.30f,
        HipOffsetY = 64f,
        Torso = 0.16f,
        NearHip = -1.05f,
        NearKnee = 1.00f,
        FarHip = -1.05f,
        FarKnee = 1.00f,
    };

    /// <summary>Off his feet, everything that hangs from him left behind.</summary>
    private static RigPose ThrownBack => new()
    {
        Visible = true,
        RootRotation = -0.78f,
        RootOffsetY = -24f,
        Torso = 0.22f,
        Head = 0.34f,
        NearShoulder = -1.55f,
        NearElbow = -0.15f,
        FarShoulder = -1.35f,
        FarElbow = -0.20f,
        NearHip = -0.62f,
        NearKnee = 0.35f,
        FarHip = -0.36f,
        FarKnee = 0.28f,
        Weapon = 0.10f,
    };

    private static RigPose ThrownForward => new()
    {
        Visible = true,
        RootRotation = 0.66f,
        RootOffsetY = -20f,
        Torso = 0.14f,
        Head = -0.10f,
        NearShoulder = -1.70f,
        NearElbow = -0.45f,
        FarShoulder = -1.45f,
        FarElbow = -0.55f,
        NearHip = 0.34f,
        NearKnee = 0.30f,
        FarHip = -0.30f,
        FarKnee = 0.45f,
        Weapon = -0.10f,
    };

    // ------------------------------------------------------------- where he lies

    /// <summary>Down from his knees on his face, one arm under the side he fell on.</summary>
    private static RigPose OnHisFace => new()
    {
        Visible = true,
        RootRotation = 1.46f,
        HipOffsetY = Knees,
        Torso = 0.08f,
        Head = 0.30f,
        NearShoulder = -2.55f,
        NearElbow = -0.55f,
        FarShoulder = -0.10f,
        FarElbow = -0.30f,
        NearHip = -0.04f,
        NearKnee = 0.10f,
        FarHip = 0.02f,
        FarKnee = 0.24f,
        Weapon = 0.05f,
    };

    /// <summary>Flat at full length, both arms gone out ahead.</summary>
    private static RigPose Sprawled => new()
    {
        Visible = true,
        RootRotation = 1.48f,
        Torso = 0.06f,
        Head = 0.18f,
        NearShoulder = -2.95f,
        NearElbow = -0.25f,
        FarShoulder = -2.45f,
        FarElbow = -0.60f,
        NearHip = 0.12f,
        NearKnee = 0.08f,
        FarHip = -0.12f,
        FarKnee = 0.18f,
        Weapon = 0.10f,
    };

    /// <summary>On his back, the sword arm thrown out behind his head.</summary>
    private static RigPose OnHisBack => new()
    {
        Visible = true,
        RootRotation = -1.50f,
        Torso = -0.08f,
        Head = -0.14f,
        NearShoulder = -2.65f,
        NearElbow = -0.30f,
        FarShoulder = 0.10f,
        FarElbow = -0.15f,
        NearHip = -0.12f,
        NearKnee = 0.24f,
        FarHip = 0.08f,
        FarKnee = 0.06f,
        Weapon = -0.05f,
    };

    /// <summary>Over backwards from sitting, the leg he has left still drawn up.</summary>
    private static RigPose OnHisSide => OnHisBack with
    {
        HipOffsetY = 30f,
        NearShoulder = -0.35f,
        NearElbow = -0.50f,
        FarShoulder = -0.45f,
        FarElbow = -0.30f,
        NearHip = -0.75f,
        NearKnee = 1.35f,
        FarHip = -0.75f,
        FarKnee = 1.35f,
        Weapon = 0.95f,
    };

    /// <summary>On his side, closed up on himself.</summary>
    private static RigPose CurledUp => new()
    {
        Visible = true,
        RootRotation = 1.46f,
        HipOffsetY = Knees,
        Torso = 0.30f,
        Head = 0.50f,
        NearShoulder = -1.05f,
        NearElbow = -1.65f,
        FarShoulder = -0.65f,
        FarElbow = -1.70f,
        NearHip = -0.45f,
        NearKnee = 0.95f,
        FarHip = -0.25f,
        FarKnee = 0.80f,
        Weapon = -0.45f,
    };

    /// <summary>The far hand gone to where it went in.</summary>
    private static RigPose HoldingIt(RigPose pose, float lift) => pose with
    {
        FarShoulder = -lift,
        FarElbow = -2.05f,
    };

    /// <summary>The hand he has left goes to the shoulder that is open.</summary>
    private static RigPose Clutching(RigPose pose, BodyPart? lost) => lost == BodyPart.OffArm
        ? pose with { NearShoulder = -0.45f, NearElbow = -2.15f, Weapon = 1.30f }
        : pose with { FarShoulder = -0.50f, FarElbow = -2.20f };

    /// <summary>The same way down with an arm and a knee come to lie another way, so two of a kind are not one drawing twice.</summary>
    private static RigPose Settled(RigPose pose, DeathFall fall, int lies)
    {
        if (fall.Kind is not (DeathKind.Cut or DeathKind.Blow))
        {
            return pose;
        }

        bool onHisBack = pose.RootRotation < 0;
        return (Math.Abs(lies) % 3) switch
        {
            1 when onHisBack => pose with { NearHip = -0.50f, NearKnee = 0.95f, NearShoulder = -0.30f, NearElbow = -0.35f, Weapon = 0.70f },
            1 => pose with { NearShoulder = -1.95f, NearElbow = -1.30f, Weapon = 0.10f, FarHip = -0.45f, FarKnee = 0.85f },
            2 when onHisBack => pose with { FarShoulder = -2.35f, FarElbow = -0.45f, Head = 0.10f },
            2 => pose with { NearShoulder = -0.25f, NearElbow = -0.20f, Weapon = 0.40f, FarShoulder = -2.70f, FarElbow = -0.40f },
            _ => pose,
        };
    }

    /// <summary>The pose he was caught in, with a roll taken back to the turn it stands for.</summary>
    /// <remarks>A man killed in the middle of a roll would otherwise unwind it on his way down.</remarks>
    private static RigPose Upright(RigPose caught) => caught with
    {
        RootRotation = MathF.IEEERemainder(caught.RootRotation, MathF.Tau),
        HurtBlend = 0,
    };
}
