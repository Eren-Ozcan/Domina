using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>
/// A warrior's animation state: state + reactions → pose.
/// </summary>
/// <remarks>
/// <para>
/// Poses are generated <b>procedurally</b> (state + phase → bone angle), except a blow with the weapon in the
/// hand, which is an authored clip (<see cref="Stroke"/>). The rest can go the same way; the caller does not
/// change, because the only interface is <see cref="Advance"/>.
/// </para>
/// <para>
/// The class's memory is only <b>visual</b> memory: timers and lost limbs. It cannot affect the course
/// of the fight — the arrow points one way (see CLAUDE.md → "Architecture rule").
/// </para>
/// </remarks>
public sealed class RigAnimator
{
    // Reaction timers fall from 1 to 0; the larger the number, the shorter the reaction.
    private const double _flinchDecayPerSecond = 4.0;
    private const double _dodgeDecayPerSecond = 2.6;
    private const double _rollDecayPerSecond = 1.5;

    /// <summary>Every this-many evasions of a man's is a roll rather than a step back.</summary>
    private const int _rollEvery = 3;

    /// <summary>Where a rolling body turns about: its middle when tucked, above the feet.</summary>
    private const float _rollPivot = 100f;
    private const double _overswingDecayPerSecond = 2.6;
    private const double _opportunityDecayPerSecond = 2.4;
    private const double _stumbleDecayPerSecond = 1.8;
    private const double _catchDecayPerSecond = 2.8;
    private const double _scatterDecayPerSecond = 1.8;

    private readonly HashSet<BodyPart> _lost = [];

    private double _clock;
    private double _flinch;
    private double _dodge;
    private double _roll;
    private int _dodges;
    private double _overswing;
    private double _opportunity;
    private double _stumble;
    private double _catch;
    private double _scatter;

    /// <summary>How far the last gathering for a charge had come.</summary>
    private double _gathered;

    /// <summary>Seconds since he died, and the pose it caught him in.</summary>
    private double _dead;
    private RigPose? _caught;
    private RigPose _last;

    // The phase as it is drawn between two steps of the fight (Between).
    private CombatState _phaseOf;
    private double _phaseSeen;
    private double _phaseAge;
    private double _phaseRate;
    private double _phaseStep;

    /// <summary>The motion his weapon is swung with; <c>null</c> falls back on the procedural swing.</summary>
    public StrokeClip? Stroke { get; set; }

    /// <summary>The motion he throws or shoots with; <c>null</c> falls back on the procedural swing.</summary>
    public StrokeClip? Throw { get; set; }

    /// <summary>
    /// Can he roll clear of a blade? Not in the smith's plate: an o-yoroi's weight keeps a man on his feet,
    /// and the steps back are all he has.
    /// </summary>
    public bool CanRoll { get; set; } = true;

    /// <summary>Which way this man comes to lie when he falls; any number, the same one always falls the same way.</summary>
    public int Lies { get; set; }

    /// <summary>What brings him down and from which side; read once he is dead (<see cref="DeathReader"/>).</summary>
    public DeathFall Fall { get; set; }

    /// <summary>How far he has walked in his own points, and at what part of a walk's speed he goes now; 0 is standing.</summary>
    /// <remarks>
    /// Only for the walk after the fight (<see cref="AsideWalk"/>), and only seen on a man who is waiting. The legs go by the
    /// ground he has covered and not by the clock, so the foot he stands on does not slide.
    /// </remarks>
    public (float Gone, float Pace) Walk { get; set; }

    /// <summary>Lost limbs are permanent — they are not put back.</summary>
    public bool HasLost(BodyPart part) => _lost.Contains(part);

    /// <summary>He came without this limb: it was lost before the first pose, so nothing falls and nothing is told.</summary>
    public void CameWithout(BodyPart part) => _lost.Add(part);

    /// <summary>
    /// Processes a one-off reaction.
    /// </summary>
    /// <returns>
    /// The limb if this reaction took one off <b>for the first time</b>, otherwise <c>null</c>.
    /// The caller uses this to detach the node from the rig; if the same limb comes again it returns
    /// <c>null</c>, because it is no longer in the scene.
    /// </returns>
    public BodyPart? React(in RigReaction reaction)
    {
        switch (reaction.Kind)
        {
            case RigReactionKind.Flinch:
                _flinch = 1;
                break;

            case RigReactionKind.Dodge:
                // Most evasions are a step back; every third is a roll, when he can roll and is not
                // already rolling. Counted, not drawn from a die: the picture has no random source of
                // its own, and the same fight must look the same every time it is replayed.
                _dodges++;
                if (CanRoll && _roll <= 0 && _dodges % _rollEvery == 2)
                {
                    _roll = 1;
                }
                else if (_roll <= 0)
                {
                    _dodge = 1;
                }

                break;

            case RigReactionKind.Overswing:
                _overswing = 1;
                break;

            case RigReactionKind.OpportunitySwing:
                _opportunity = 1;
                break;

            case RigReactionKind.Throw:
                // Without a clip a throw is a swing too; the arm's return uses the same curve.
                _overswing = Throw is null ? 1 : _overswing;
                break;

            case RigReactionKind.Catch:
                _catch = 1;
                break;

            case RigReactionKind.Scatter:
                _scatter = 1;
                break;

            case RigReactionKind.Stumble:
                _stumble = 1;
                break;

            case RigReactionKind.PoisonThroe:
                // In the procedural pose it borrows the stumble curve: in both cases nobody struck, the
                // warrior bends under his own weight. This is the place that will split when real art
                // arrives (see docs/ROADMAP.md 2.2).
                _stumble = 1;
                break;

            case RigReactionKind.WeaponLost:
                // It borrows the stumble curve: in both cases the warrior loses his balance for a
                // moment. It will split when real art arrives (docs/ROADMAP.md 2.2).
                _stumble = 1;
                break;

            case RigReactionKind.ArmorShattered:
                // It borrows the stumble curve: a warrior whose plate breaks is thrown for a moment.
                // It will split when real art arrives (docs/ROADMAP.md 2.2).
                _stumble = 1;
                break;

            case RigReactionKind.Block:
                // A shake, not a knockback: it borrows the flinch curve, but the stance itself comes
                // from Guard(), so the warrior stays in place.
                _flinch = 1;
                break;

            case RigReactionKind.Dismember:
                if (reaction.Part is BodyPart part && _lost.Add(part))
                {
                    return part;
                }

                break;

            default:
                break;
        }

        return null;
    }

    /// <summary>What a man is drawn doing once the fight is over: he finishes the stroke he was in and stands.</summary>
    /// <remarks>
    /// The fight stops on the last blow, and whoever was in the middle of a swing stayed there, arms over his head,
    /// for as long as the field was looked at. This is the drawing only: the record keeps the state he ended in.
    /// </remarks>
    /// <param name="state">The state the fight stopped in.</param>
    /// <param name="progress">How far that state had come.</param>
    /// <param name="since">Seconds since the fight ended.</param>
    public static (CombatState State, double Progress) Settled(CombatState state, double progress, double since) => state switch
    {
        CombatState.Dead or CombatState.Yielded or CombatState.Escaped => (state, progress),
        CombatState.AttackRecovery or CombatState.ThrowRecovery when progress + (since / 0.5) < 1 =>
            (state, progress + (since / 0.5)),
        CombatState.AttackWindup or CombatState.ThrowWindup or CombatState.ChargeWindup when progress - (since / 0.35) > 0 =>
            (state, progress - (since / 0.35)),
        _ => (CombatState.Idle, 0),
    };

    /// <summary>Advances the timers and produces this frame's pose.</summary>
    /// <param name="state">The state reported by the core.</param>
    /// <param name="stateProgress">How far the state has progressed (0-1).</param>
    /// <param name="delta">The time elapsed.</param>
    public RigPose Advance(CombatState state, double stateProgress, double delta)
    {
        _clock += delta;
        _flinch = Decay(_flinch, delta, _flinchDecayPerSecond);
        _dodge = Decay(_dodge, delta, _dodgeDecayPerSecond);
        _roll = Decay(_roll, delta, _rollDecayPerSecond);
        _overswing = Decay(_overswing, delta, _overswingDecayPerSecond);
        _opportunity = Decay(_opportunity, delta, _opportunityDecayPerSecond);
        _stumble = Decay(_stumble, delta, _stumbleDecayPerSecond);
        _catch = Decay(_catch, delta, _catchDecayPerSecond);
        _scatter = Decay(_scatter, delta, _scatterDecayPerSecond);

        if (state == CombatState.Dead)
        {
            _caught ??= _last.Visible ? _last : Idle();
            _dead += delta;
            return DeathPoses.At(Fall, Lies, _caught.Value, _dead);
        }

        return _last = Compose(state, Between(state, stateProgress, delta));
    }

    /// <summary>
    /// The phase carried on at its own speed until the fight reports the next one.
    /// </summary>
    /// <remarks>
    /// The fight steps 20 times a second and a cut comes down in about three of them, so the reported phase alone is
    /// three pictures of a blade. The speed is the last one seen in this same state, and the phase never runs further
    /// ahead than one step of the fight.
    /// </remarks>
    private double Between(CombatState state, double phase, double delta)
    {
        if (state != _phaseOf || phase < _phaseSeen)
        {
            (_phaseOf, _phaseSeen, _phaseAge, _phaseRate, _phaseStep) = (state, phase, 0, 0, 0);
            return phase;
        }

        _phaseAge += delta;
        if (phase > _phaseSeen)
        {
            _phaseStep = phase - _phaseSeen;
            _phaseRate = _phaseAge > 0 ? _phaseStep / _phaseAge : 0;
            (_phaseSeen, _phaseAge) = (phase, 0);
        }

        return Math.Min(1, phase + Math.Min(_phaseRate * _phaseAge, _phaseStep));
    }

    private static double Decay(double value, double delta, double rate) =>
        Math.Max(0, value - (delta * rate));

    // ---------------------------------------------------------------- composition

    private RigPose Compose(CombatState state, double phase)
    {
        if (state == CombatState.ChargeWindup)
        {
            _gathered = phase;
        }

        if (state == CombatState.Escaped)
        {
            return default;
        }

        // A man who has yielded is still on the ground the bout was fought on — he is beaten, not gone
        // — so he is drawn where he stopped rather than removed from the field.
        if (state == CombatState.Yielded)
        {
            return Walk.Pace > 0 ? RigPose.Between(Yielded, Walking(), Curves.Smooth(Walk.Pace)) : Yielded;
        }

        RigPose pose = state switch
        {
            // Without a clip a throw is a gathering and a swing too, on the same curves as melee.
            CombatState.AttackWindup when Stroke is not null => Stroke.Windup(phase),
            CombatState.AttackRecovery when Stroke is not null => Stroke.Recovery(phase),
            CombatState.ThrowWindup when Throw is not null => Throw.Windup(phase),
            CombatState.ThrowRecovery when Throw is not null => Throw.Recovery(phase),
            CombatState.AttackWindup or CombatState.ThrowWindup => Windup(phase),
            CombatState.ChargeWindup => Gather(phase),
            CombatState.AttackRecovery or CombatState.ThrowRecovery =>
                Swing(Curves.Smooth(Math.Min(1, phase * 2.6))),
            CombatState.Blocking => Guard(),
            CombatState.Stunned => Stagger(),
            CombatState.WeaponBound => Bound(),
            CombatState.Retreating => Retreat(),
            CombatState.Charging => Charge(),
            _ => Walk.Pace > 0 ? RigPose.Between(Idle(), Walking(), Curves.Smooth(Walk.Pace)) : Idle(),
        };

        // An opportunity attack has no state in the core: it resolves instantly behind fleeing prey.
        // Temporarily taking over the pose of a waiting warrior is the only sign that shows who the
        // free hit came from.
        if (_opportunity > 0 && state == CombatState.Idle)
        {
            pose = Stroke?.Recovery(1 - _opportunity) ?? Swing(Curves.Smooth(1 - _opportunity));
        }

        // Only while he stands: a man who is struck senseless, runs or strikes already shows what became of him.
        if (_scatter > 0 && state is CombatState.Idle or CombatState.Blocking)
        {
            pose = Scattered(pose);
        }

        if (_overswing > 0
            && (state is CombatState.AttackRecovery or CombatState.ThrowRecovery
                || _opportunity > 0))
        {
            pose = Overswung(pose);
        }

        pose = Injuries(pose, state);
        return Reactions(pose);
    }

    /// <summary>A backward roll out of the blade's way, <paramref name="s"/> from 0 to 1.</summary>
    /// <remarks>
    /// The body tucks, turns a full circle backwards about its middle and comes up where it began: the
    /// fight never moved him, so the roll ends on his own spot. The turn is about a point above the feet,
    /// so the root is shifted to keep that point still while the body turns under it.
    /// </remarks>
    private static RigPose Roll(RigPose pose, float s)
    {
        float tuck = Curves.Smooth(Math.Min(1f, Math.Min(s, 1f - s) / 0.18f));
        float turn = -MathF.Tau * Curves.Smooth(s);
        float back = -26f * MathF.Sin(MathF.PI * s);
        float pivotX = -_rollPivot * MathF.Sin(turn);
        float pivotY = -_rollPivot + (_rollPivot * MathF.Cos(turn));

        return pose with
        {
            RootRotation = turn,
            RootOffsetX = back + pivotX,
            RootOffsetY = pivotY,
            HipOffsetY = pose.HipOffsetY + (34f * tuck),
            Torso = pose.Torso + ((0.55f - pose.Torso) * tuck),
            Head = pose.Head + ((0.45f - pose.Head) * tuck),
            NearHip = pose.NearHip + ((-1.85f - pose.NearHip) * tuck),
            NearKnee = pose.NearKnee + ((2.30f - pose.NearKnee) * tuck),
            FarHip = pose.FarHip + ((-1.70f - pose.FarHip) * tuck),
            FarKnee = pose.FarKnee + ((2.20f - pose.FarKnee) * tuck),
            NearElbow = pose.NearElbow + ((-1.4f - pose.NearElbow) * tuck),
            FarElbow = pose.FarElbow + ((-1.4f - pose.FarElbow) * tuck),
        };
    }

    private RigPose Idle()
    {
        float bob = MathF.Sin((float)_clock * 3f) * 0.04f;

        // The blade is held out in front of him, both hands by the hilt.
        return new RigPose
        {
            Visible = true,
            Torso = -0.06f + bob,
            Head = 0.04f - bob,
            NearShoulder = -0.55f + bob,
            NearElbow = -0.80f,
            FarShoulder = -0.75f - bob,
            FarElbow = -0.50f,
            NearHip = 0.10f + bob,
            NearKnee = 0.06f,
            FarHip = -0.10f - bob,
            FarKnee = 0.06f,
            Weapon = -0.45f,
        };
    }

    /// <summary>An unhurried walk: one foot on the ground under him while the other is carried past it.</summary>
    private RigPose Walking()
    {
        // Half a turn is one step, from the heel set down ahead to the toe lifted behind.
        const float reach = 44f;
        float turn = Walk.Gone / (4 * reach);
        turn -= MathF.Floor(turn);
        float sway = MathF.Cos(MathF.Tau * turn);

        RigPose walking = Idle() with
        {
            // Lowest with the feet apart, highest as the one passes the other.
            HipOffsetY = 8f + (2.5f * MathF.Cos(2 * MathF.Tau * turn)),
            Torso = 0.02f,
            Head = -0.02f,
            NearShoulder = -0.45f + (0.10f * sway),
            FarShoulder = -0.62f - (0.10f * sway),
        };

        return walking.Planted(near: Foot(turn), far: Foot(turn + 0.5f));

        static (float Ahead, float Up) Foot(float turn)
        {
            turn -= MathF.Floor(turn);
            float carried = (turn - 0.5f) * 2;
            return turn < 0.5f
                ? (reach - (4 * reach * turn), 0)
                : (-reach + (2 * reach * Curves.Smooth(carried)), 12f * MathF.Sin(MathF.PI * carried));
        }
    }

    /// <summary>A stun: the warrior is on his feet but defenceless — weapon low, body open.</summary>
    /// <remarks>
    /// The pose has one job: to say <b>he can be hit right now</b>. If it is not distinguishable at a
    /// glance from a waiting warrior, the player cannot see the window the blunt weapon bought, and the
    /// stun becomes a rule that lives only in the numbers table.
    /// </remarks>
    private RigPose Stagger()
    {
        // A slow, irregular sway: deliberately apart from a waiting warrior's rhythmic bobbing.
        float sway = MathF.Sin((float)_clock * 1.7f) * 0.10f;

        return new RigPose
        {
            Visible = true,
            Torso = 0.26f + sway,
            Head = 0.34f + (sway * 0.5f),
            NearShoulder = -0.30f + sway,
            NearElbow = -0.25f,
            FarShoulder = -0.10f - sway,
            FarElbow = -0.20f,
            NearHip = 0.24f + sway,
            NearKnee = 0.28f,
            FarHip = -0.22f,
            FarKnee = 0.20f,
            Weapon = 0.25f,
        };
    }

    /// <summary>
    /// His weapon was caught: the warrior is locked forward, his arm held up.
    /// </summary>
    /// <remarks>
    /// It has to be distinguishable on screen from a stun (<see cref="Stagger"/>): a stunned warrior
    /// sinks and sways, a warrior whose weapon is caught stands <b>taut</b> — arm pinned up, body
    /// pulled forward. If the two looked the same, the player could not tell the window the jitte opened
    /// from the one the blunt weapon opened.
    /// </remarks>
    private RigPose Bound()
    {
        // A tremor: an arm trying to break free and failing. Deliberately fast and small next to the
        // stun's slow sway.
        float strain = MathF.Sin((float)_clock * 9f) * 0.035f;

        return new RigPose
        {
            Visible = true,
            Torso = 0.22f + strain,
            Head = -0.10f - strain,
            NearShoulder = -1.95f + strain,
            NearElbow = -0.50f - strain,
            FarShoulder = -1.10f,
            FarElbow = -0.70f,
            NearHip = -0.20f,
            NearKnee = 0.14f,
            FarHip = 0.18f,
            FarKnee = 0.22f,
            Weapon = -0.30f + strain,
        };
    }

    /// <summary>
    /// The block stance: the warrior is crouched, his weapon upright in front of his body.
    /// </summary>
    /// <remarks>
    /// It has to be distinguishable from waiting (<see cref="Idle"/>) — in both the warrior is not
    /// striking, but one is watching for an opening and the other is closed up. No sway: a blocking
    /// warrior does not move, his only movement on screen is being shaken by the incoming blow.
    /// </remarks>
    private static RigPose Guard() => new()
    {
        Visible = true,
        Torso = -0.30f,
        Head = 0.10f,
        NearShoulder = -0.95f,
        NearElbow = -1.10f,
        FarShoulder = -0.80f,
        FarElbow = -1.20f,
        NearHip = 0.22f,
        NearKnee = 0.30f,
        FarHip = -0.26f,
        FarKnee = 0.34f,
        Weapon = -1.00f,
    };

    private static RigPose Windup(double phase)
    {
        // The uninterruptible window: the sword is raised over the head. The pose has to be distinct so the
        // player can visually read the moment of "I can no longer pull out".
        float t = Curves.Smooth(phase);

        return new RigPose
        {
            Visible = true,
            Torso = -0.06f - (0.30f * t),
            Head = 0.10f * t,
            NearShoulder = -0.55f - (2.20f * t),
            NearElbow = -0.80f - (0.30f * t),
            FarShoulder = -0.75f - (1.85f * t),
            FarElbow = -0.50f - (0.60f * t),
            NearHip = -0.18f * t,
            NearKnee = 0.06f,
            FarHip = -0.10f,
            FarKnee = 0.06f,
            Weapon = -0.45f - (0.10f * t),
        };
    }

    /// <summary>The gathering before a charge: he sinks over his legs with the weapon drawn back behind him.</summary>
    /// <remarks>
    /// It has to be told from a blow being raised (<see cref="Windup"/>): the blow is answered by standing off, the
    /// charge by hitting him before he runs. It ends on the first frame of <see cref="Charge"/>'s lean.
    /// </remarks>
    private static RigPose Gather(double phase)
    {
        float t = Curves.Smooth(Math.Min(1, phase * 1.8));
        float coil = Curves.Smooth(phase);

        return new RigPose
        {
            Visible = true,
            RootOffsetX = -14f * coil,
            HipOffsetY = 20f * t,
            Torso = -0.06f + (0.50f * t),
            Head = 0.04f - (0.40f * t),
            NearShoulder = -0.55f + (1.25f * t),
            NearElbow = -0.80f + (0.40f * t),
            FarShoulder = -0.75f + (0.10f * t),
            FarElbow = -0.50f - (0.60f * t),
            NearHip = 0.10f - (0.90f * t),
            NearKnee = 0.06f + (1.05f * t),
            FarHip = -0.10f + (0.55f * t),
            FarKnee = 0.06f + (0.50f * t),
            Weapon = -0.45f + (1.05f * t),
        };
    }

    /// <summary>The charge knocked out of him: up out of the coil, thrown open, and a shake that dies away.</summary>
    /// <param name="pose">What he goes back to.</param>
    private RigPose Scattered(RigPose pose)
    {
        float left = (float)_scatter;
        float open = MathF.Sin(MathF.PI * left);
        float shake = MathF.Sin((float)_clock * 34f) * 0.07f * left;
        RigPose risen = RigPose.Between(Gather(_gathered), pose, Curves.Smooth(Math.Min(1, (1 - left) * 2)));

        return risen with
        {
            RootOffsetX = risen.RootOffsetX - (12f * open),
            Torso = risen.Torso - (0.26f * open) + shake,
            Head = risen.Head + (0.18f * open) - shake,
            NearShoulder = risen.NearShoulder - (0.35f * open) + shake,
            FarShoulder = risen.FarShoulder + (0.55f * open) - shake,
            Weapon = risen.Weapon + (0.45f * open) + (shake * 2),
        };
    }

    private static RigPose Swing(float t)
    {
        // The strike lands at the first moment, the rest is recovery (interruptible again).
        return new RigPose
        {
            Visible = true,
            Torso = -0.36f + (0.62f * t),
            Head = 0.10f - (0.22f * t),
            NearShoulder = -2.75f + (1.70f * t),
            NearElbow = -1.10f + (0.95f * t),
            FarShoulder = -2.60f + (1.50f * t),
            FarElbow = -1.10f + (0.90f * t),
            NearHip = -0.18f + (0.34f * t),
            NearKnee = 0.06f,
            FarHip = -0.10f,
            FarKnee = 0.06f,
            Weapon = -0.55f + (0.45f * t),
        };
    }

    /// <summary>An overswing: because the sword found no target, the warrior carries his own move.</summary>
    /// <remarks>
    /// Without an on-screen counterpart for a miss, a landed and a missed strike look the same and the
    /// player has to read the course of the fight from the health bar alone.
    /// </remarks>
    private RigPose Overswung(RigPose pose)
    {
        float t = (float)_overswing;

        return pose with
        {
            RootRotation = pose.RootRotation + (0.10f * t),
            Torso = pose.Torso + (0.20f * t),
            NearShoulder = pose.NearShoulder + (0.30f * t),
            Weapon = pose.Weapon + (0.45f * t),
        };
    }

    /// <summary>
    /// The charge pose: leaning forward, weapon back, a running cycle with longer strides than fleeing.
    /// </summary>
    /// <remarks>
    /// The mirror of fleeing: both are running, in both there is no defence, but one runs toward the
    /// target and the other away from it. What carries the difference is the direction of the body — back
    /// while fleeing, forward while charging (docs/GDD.md §4).
    /// </remarks>
    private RigPose Charge()
    {
        float run = MathF.Sin((float)_clock * 12f);

        return new RigPose
        {
            Visible = true,
            Torso = 0.30f,
            Head = -0.14f,
            NearShoulder = 0.55f - (run * 0.35f),
            NearElbow = -0.35f,
            FarShoulder = -0.45f + (run * 0.5f),
            FarElbow = -0.95f,
            NearHip = run * 0.95f,
            NearKnee = MathF.Max(0, -run) * 1.05f,
            FarHip = -run * 0.95f,
            FarKnee = MathF.Max(0, run) * 1.05f,
            Weapon = 0.60f,
        };
    }

    private RigPose Retreat()
    {
        // The defenceless window: back turned, running. No evasion or block — the pose has to give that
        // away so the price is understood visually too.
        float run = MathF.Sin((float)_clock * 14f);

        return new RigPose
        {
            Visible = true,
            Torso = 0.28f,
            Head = -0.35f,
            NearShoulder = -(run * 0.7f),
            NearElbow = -1.10f,
            FarShoulder = run * 0.7f,
            FarElbow = -1.10f,
            NearHip = run * 0.75f,
            NearKnee = MathF.Max(0, -run) * 0.9f,
            FarHip = -run * 0.75f,
            FarKnee = MathF.Max(0, run) * 0.9f,
            Weapon = -0.1f,
        };
    }

    /// <summary>He has stopped fighting: he stands where he is with the weapon held off.</summary>
    private static RigPose Yielded => new()
    {
        Visible = true,
        NearShoulder = -0.55f,
        NearElbow = -0.80f,
        FarShoulder = -0.75f,
        FarElbow = -0.50f,
        Weapon = -0.45f,
    };

    /// <summary>The effect of permanent disabilities on the pose.</summary>
    private RigPose Injuries(RigPose pose, CombatState state)
    {
        if (_lost.Any(p => p.IsArm()))
        {
            // A warrior who has lost an arm fights one-handed with the arm he has left: the body turns
            // toward the sound side and the remaining arm comes further forward. Without the sword arm the rig
            // gives the far one the near one's moves (RigPose.OffHanded), and this is left for the bow.
            pose = pose with
            {
                Torso = pose.Torso + 0.12f,
                FarShoulder = pose.FarShoulder - 0.35f,
                FarElbow = -0.55f,
            };
        }

        return _lost.Any(p => p.IsLeg()) ? OneLegged(pose, state) : pose;
    }

    /// <summary>
    /// One leg: leaning on the sound leg, the body tilted to that side.
    /// </summary>
    /// <remarks>
    /// The flee pose goes through here too. When it did not, a warrior who had lost a leg was running
    /// out of the arena on <b>two legs</b>: because the severed leg's node was not in the scene it
    /// looked like one leg on screen, but the hip hung at the last limp value and the sound leg played
    /// the normal running cycle.
    /// </remarks>
    private RigPose OneLegged(RigPose pose, CombatState state)
    {
        // There are two running states; both use the same hopping cycle, and so does a walk.
        bool running = state is CombatState.Retreating or CombatState.Charging || Walk.Pace > 0;
        float speed = running ? 5.4f : 2.2f;
        float reach = running ? 0.24f : 0.10f;
        float hop = MathF.Abs(MathF.Sin((float)_clock * speed)) * reach;

        return pose with
        {
            Torso = pose.Torso + 0.16f,
            HipOffsetX = 6f,
            HipOffsetY = 16f + (hop * 40f),
            NearHip = 0,
            NearKnee = 0,
            FarHip = -0.12f - hop,
            FarKnee = 0.05f + (hop * 1.6f),
        };
    }

    /// <summary>One-off reactions layered on top of the pose.</summary>
    private RigPose Reactions(RigPose pose)
    {
        if (_roll > 0)
        {
            pose = Roll(pose, 1 - (float)_roll);
        }
        else if (_dodge > 0)
        {
            // Evasion costs stamina; where that cost goes has to be visible on screen. He sways back
            // from the blade and the near foot steps back under him.
            float t = Curves.Smooth(_dodge);
            pose = pose with
            {
                RootRotation = pose.RootRotation - (0.16f * t),
                RootOffsetX = pose.RootOffsetX - (16f * t),
                HipOffsetX = pose.HipOffsetX - (8f * t),
                Torso = pose.Torso - (0.42f * t),
                Head = pose.Head - (0.26f * t),
                NearHip = pose.NearHip + (0.42f * t),
                NearKnee = pose.NearKnee + (0.30f * t),
                FarHip = pose.FarHip - (0.22f * t),
            };
        }

        if (_flinch > 0)
        {
            float t = (float)_flinch;
            pose = pose with
            {
                Torso = pose.Torso + (0.22f * t),
                Head = pose.Head + (0.30f * t),
                HurtBlend = t * 0.7f,
            };
        }

        if (_catch > 0)
        {
            // Catching is the opposite of evasion: the defender goes not sideways but FORWARD, and the
            // off arm comes up to meet the incoming weapon.
            float t = Curves.Smooth(_catch);
            pose = pose with
            {
                RootRotation = pose.RootRotation + (0.12f * t),
                Torso = pose.Torso - (0.18f * t),
                FarShoulder = pose.FarShoulder - (0.85f * t),
                FarElbow = pose.FarElbow - (0.50f * t),
                NearShoulder = pose.NearShoulder - (0.30f * t),
            };
        }

        if (_stumble > 0)
        {
            // A stumble is not a shake: nobody struck, the warrior tripped over his own foot. So the
            // body goes not back but SIDEWAYS and the legs split.
            float t = Curves.Smooth(_stumble);
            pose = pose with
            {
                RootRotation = pose.RootRotation + (0.26f * t),
                Torso = pose.Torso + (0.14f * t),
                NearHip = pose.NearHip - (0.34f * t),
                NearKnee = pose.NearKnee + (0.40f * t),
                HurtBlend = Math.Max(pose.HurtBlend, t * 0.45f),
            };
        }

        return pose;
    }
}
