using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// A warrior's visual counterpart in the scene: the drawings of <see cref="CutoutArt"/>, his own head and his own weapon
/// (<see cref="FaceArt"/>), hung on one skeleton.
/// </summary>
/// <remarks>
/// <para>
/// The part list and joint points here are phase 2's locked rig: the animations hang on this structure. A drawing
/// may change on any bone and the hierarchy stays the same. If the part list changes, all the animations are
/// redone — which is why adding a new bone is not a cheap job. Without the drawings (<c>--stand-in</c>) the same
/// bones carry a figure of plain bars.
/// </para>
/// <para>
/// The severing points are the <b>shoulder</b> and the <b>hip</b>: when an arm comes off the upper-arm
/// node is detached, when a leg comes off the thigh node is, and
/// everything below it goes with it. This is the equivalent of GDD §2's sentence "limb loss =
/// detaching a node at runtime"; no new art asset is needed.
/// </para>
/// <para>
/// <b>This class does not compute poses.</b> The angles are produced by <see cref="RigAnimator"/> (engine-free,
/// tested); the job left here is building the nodes and applying the angles that arrive.
/// </para>
/// </remarks>
public sealed partial class WarriorRig : Node2D
{
    // ---- Locked proportions (total height 256 px, the root at foot level) ----
    private const float HipHeight = 124f;
    private const float TorsoLength = 84f;
    private const float HeadRadius = 24f;
    private const float ShoulderDrop = 74f;
    private const float UpperArm = 48f;
    private const float Forearm = 46f;
    private const float Hand = 12f;
    private const float Thigh = 62f;
    private const float Shin = 62f;
    private const float Foot = 14f;
    private const float WeaponLength = 70f;

    private static readonly Color HurtColor = new(1f, 0.55f, 0.55f);
    private static readonly Color BloodColor = new(0.42f, 0.055f, 0.05f);

    /// <summary>
    /// The sashes a man may be wearing — <see cref="WarriorLook.Accent"/> indexes into this.
    /// </summary>
    /// <remarks>
    /// They are dyes a village could make, kept dull on purpose: the team tint is what says which side
    /// a figure is on, and a bright sash would read as a second team colour across a room.
    /// </remarks>
    private static readonly Color[] Accents =
    [
        new(0.48f, 0.16f, 0.14f),
        new(0.18f, 0.26f, 0.40f),
        new(0.30f, 0.34f, 0.20f),
        new(0.44f, 0.36f, 0.16f),
        new(0.34f, 0.22f, 0.34f),
        new(0.22f, 0.20f, 0.18f),
    ];

    // ---- The same proportions, put through this man's own build (see WarriorLook) ----
    private float _hipHeight = HipHeight;
    private float _torsoLength = TorsoLength;
    private float _headRadius = HeadRadius;
    private float _shoulderDrop = ShoulderDrop;
    private float _upperArm = UpperArm;
    private float _forearm = Forearm;
    private float _hand = Hand;
    private float _thigh = Thigh;
    private float _shin = Shin;
    private float _foot = Foot;
    private float _girth = 1f;

    private WarriorLook _look = WarriorLook.Of(default, string.Empty);
    private WarriorKit _kit = WarriorKit.Default;

    private readonly RigAnimator _animator = new();

    /// <summary>
    /// The body under the root: it carries the topple and the lift, the root carries the facing.
    /// </summary>
    /// <remarks>
    /// They are two nodes because they are two different things. The facing is a mirror and belongs to
    /// the figure as it stands in the scene; the topple and the lift are the pose's, and change every
    /// frame. Put on one node, a lift given to a toppled body would be measured along the topple.
    /// </remarks>
    private Node2D _body = null!;

    private Node2D _hip = null!;
    private Node2D _torso = null!;
    private Node2D _head = null!;
    private Node2D? _skirt;

    /// <summary>The skirt of his own robe, over the hakama; hidden while what he wears has one.</summary>
    private Sprite2D? _hem;
    private Node2D? _armFar;
    private Node2D? _legFar;
    private Polygon2D _headShape = null!;

    // The severable chains: after a limb is detached these nodes no longer belong to the rig.
    // Clearing the reference is required — otherwise the pose is applied every frame to the limb on the
    // ground too, and the severed arm keeps fighting while lying at the bottom of the scene.
    private Node2D? _armNear;
    private Node2D? _legNear;
    private Node2D? _weapon;

    /// <summary>The near hand, where a weapon hangs; gone with the arm.</summary>
    private Node2D? _palm;

    /// <summary>The hand that does the work: the near one, and the far one once the near arm is gone.</summary>
    private Node2D? WorkingPalm => _palm ?? _offPalm;

    /// <summary>What <see cref="Carry"/> put in the hand last, and what is drawn on the weapon's joint.</summary>
    private ItemArtKind _carried;
    private ItemArtKind _drawn;

    /// <summary>His hand is empty: <see cref="Carry"/> put nothing in it.</summary>
    private bool _emptyHanded;

    private ItemArtKind _throws;

    /// <summary>What he throws or the arrow on his string, in the near hand; made the first time it is needed.</summary>
    private Node2D? _missile;

    /// <summary>The far hand, where the bow is held; gone with the arm.</summary>
    private Node2D? _offPalm;

    private HeldBow? _bow;

    private Color _tint = Colors.White;

    /// <summary>What is hung on him for each piece of armour he wears, so that a piece that breaks can come off.</summary>
    private readonly List<(HitLocation Slot, Node2D Drawn)> _worn = [];

    /// <summary>Draws his hair again once the helmet that hid it is gone; set by whoever put his face on.</summary>
    internal Action? Bared { get; set; }

    /// <summary>Binds one eye on the face hung over the head.</summary>
    internal Action? BindsEye { get; set; }

    /// <summary>The name the elbow and the knee are hung under, so <see cref="Bend"/> can find them.</summary>
    private const string LowerJoint = "lower";

    // Which way a bone runs from its joint at rest: the limbs hang, the torso and the head stand.
    private static readonly Vector2 Down = new(0, 1);
    private static readonly Vector2 Up = new(0, -1);
    private static readonly Vector2 Forward = new(1, 0);

    /// <summary>How much darker the far side's drawings are than the near side's.</summary>
    private static readonly Color FarSide = new(0.68f, 0.68f, 0.72f);

    /// <summary>The cut-surface drawings shown once a limb is gone; hidden until then.</summary>
    private Node2D? _stumpArmNear;
    private Node2D? _stumpArmFar;
    private Node2D? _stumpLegNear;
    private Node2D? _stumpLegFar;

    /// <summary>
    /// The cutout drawings to hang on the bones instead of the stand-in figure; set before
    /// <see cref="Build(Warrior, Color, float)"/>.
    /// </summary>
    /// <remarks>
    /// Left <c>null</c> the man is drawn as before. With it, the bare man is drawn and each region's
    /// step of <see cref="WarriorKit"/> is hung over him (cloth, plate, heavy), with his own sash round all of
    /// it. The face and the hair come after (<see cref="FaceArt.Dress"/>).
    /// </remarks>
    public CutoutArt? Art { get; set; }

    /// <summary>How much is drawn of what a blade does to him; read when it happens.</summary>
    public GoreLevel Gore { get; set; } = GoreLevel.AsDrawn;

    /// <summary>What is in his throwing slot, or <see cref="ItemArtKind.None"/>.</summary>
    /// <remarks>While he throws it takes the place of the weapon in his hand; the bow goes in the other one.</remarks>
    public ItemArtKind Throws
    {
        get => _throws;
        set
        {
            _throws = value;
            _animator.Throw = value == ItemArtKind.None ? null : Strokes.Of(StrokeClip.ThrowOf(value));
        }
    }

    /// <summary>Goes up when something is hung on him or comes off: whoever keeps a list of his drawings reads it again.</summary>
    /// <remarks>A joint that is only turned, shown or hidden does not count.</remarks>
    internal int Dressing { get; private set; }

    public WarriorId WarriorId { get; private set; }

    public string WarriorName { get; private set; } = string.Empty;

    /// <summary>Builds the rig for a warrior of the core's. Called once.</summary>
    /// <remarks>
    /// His kit is read off him here: a man who walks out of the gate in a cuirass is drawn in one, and
    /// the weapon in his hand is the one the core says he can use.
    /// </remarks>
    public void Build(Warrior warrior, Color tint, float facing)
    {
        ArgumentNullException.ThrowIfNull(warrior);

        Build(warrior.Id, WarriorLook.FaceOf(warrior), tint, facing, WarriorKit.Of(warrior));
    }

    /// <summary>
    /// Builds the rig from what a screen already knows, with no core warrior behind it.
    /// </summary>
    /// <remarks>
    /// The rig reads nothing off a <see cref="Warrior"/> but his id and his name, and a sheet that
    /// wants his figure holds a presentation row rather than the core object. Taking the two values
    /// directly is what lets the man's own page print him without the screen reaching into the core.
    /// </remarks>
    /// <param name="id">His id.</param>
    /// <param name="name">The name his look is keyed on: the one he came with.</param>
    /// <param name="tint">The side's colour.</param>
    /// <param name="facing">1 to face right, -1 to face left.</param>
    /// <param name="kit">
    /// What he is wearing and carrying. Left out, he is drawn bare with a plain sword, which is what a
    /// screen holding nothing but a name (a candidate at the stall) can honestly say about him.
    /// </param>
    public void Build(WarriorId id, string name, Color tint, float facing, WarriorKit? kit = null)
    {
        WarriorId = id;
        WarriorName = name;
        _look = WarriorLook.Of(id, name);
        _kit = kit ?? WarriorKit.Default;
        _animator.Lies = Math.Abs(id.Value);
        _animator.CanRoll = _kit.Torso != PlateWeight.Heavy;
        _animator.Stroke = Strokes.Of(StrokeClip.KindOf(_kit.Weapon));

        // The man's own shade is a nudge on the team tint, not a colour of his own: the side must stay
        // readable across a room, and six men on one side still have to be told apart on a sheet.
        _tint = Shade(tint, _look.Shade);
        Stature();

        // The facing: we mirror the root. The pose code always assumes "facing right", which is how
        // every pose is written in one place for both sides.
        Scale = new Vector2(facing, 1);

        _body = Joint(this, Vector2.Zero);
        _hip = Joint(_body, new Vector2(0, -_hipHeight));

        _torso = Joint(_hip, Vector2.Zero);
        _head = Joint(_torso, new Vector2(0, -_torsoLength));
        _headShape = Circle(_head, new Vector2(0, -_headRadius), _headRadius, Shade(0.12f));

        if (Art is null)
        {
            Limb(_torso, -_torsoLength, 11f, Shade(0.00f));
            Sash();
            Cuirass();
            Adorn();
            Helm();

            // The head joint was hung before the torso's drawing; it must still draw over it.
            _torso.MoveChild(_head, -1);
        }
        else
        {
            DressTorso(Art);
        }

        // The far side is drawn first; the z order is separate so the near side stays on top.
        _armFar = BuildArm(_torso, Shade(-0.22f), z: -1, out _offPalm, _kit.OffArm);
        _legFar = BuildLeg(_hip, Shade(-0.22f), z: -1, _kit.LeftLeg);
        _legNear = BuildLeg(_hip, Shade(0.06f), z: 1, _kit.RightLeg);
        if (Art is not null)
        {
            Hakama(Art);
        }

        _armNear = BuildArm(_torso, Shade(0.06f), z: 2, out Node2D hand, _kit.SwordArm);
        if (_stumpLegNear is not null)
        {
            // Over the stump of the near leg, or the hand hanging beside it and what is in it are behind it.
            _armNear.ZIndex = 3;
            _hip.MoveChild(_stumpLegNear, 0);
        }

        _palm = hand;
        _weapon = Arm(hand);

        Apply(_animator.Advance(CombatState.Idle, 0, 0));
    }

    /// <summary>Says how he goes down; asked for once he is dead.</summary>
    public void Fall(DeathFall fall) => _animator.Fall = fall;

    /// <summary>Has him walk instead of standing, once the fight is over (<see cref="AsideWalk"/>).</summary>
    /// <param name="gone">How far he has come, in points of a man drawn at full size.</param>
    /// <param name="pace">At what part of his speed he goes; 0 is standing.</param>
    public void Walk(float gone, float pace) => _animator.Walk = (gone / _look.Height, pace);

    /// <summary>Processes a one-off visual reaction (a hit, an evasion, limb loss, a plate that breaks).</summary>
    public void React(in RigReaction reaction)
    {
        if (reaction.Slot is HitLocation broken)
        {
            Shed(broken);
        }

        if (_animator.React(reaction) is BodyPart severed)
        {
            Sever(severed);
        }
    }

    /// <summary>Puts a weapon in his hand by its own drawing, or takes what he holds out of it.</summary>
    /// <remarks>
    /// The joint stays where the pose turns it, so a weapon that was knocked out of the hand and another one picked
    /// up are swung alike. It may be called every frame: nothing happens until the weapon is another one.
    /// </remarks>
    /// <param name="kind">
    /// The weapon; <see cref="ItemArtKind.Fists"/> for an empty hand, <see cref="ItemArtKind.None"/> to leave what
    /// the kit's shape already put there.
    /// </param>
    public void Carry(ItemArtKind kind)
    {
        // Without either arm nothing that takes both hands is his any more (Warrior.UsableWeapon). The arena
        // goes on naming the weapon he came with, and the hand he has left must not be handed a second one.
        if ((_armNear is null || _armFar is null) && ItemArtKinds.TakesBothHands(kind))
        {
            kind = ItemArtKind.Fists;
        }

        if (kind == _carried || kind == ItemArtKind.None || Art is null)
        {
            return;
        }

        _carried = kind;
        _emptyHanded = kind == ItemArtKind.Fists;
        _animator.Stroke = Strokes.Of(StrokeClip.KindOf(kind));
        if (kind == ItemArtKind.Fists)
        {
            if (_weapon is not null)
            {
                _weapon.Visible = false;
            }

            return;
        }

        // Both arms are gone, and with them the hands.
        if (WorkingPalm is not { } palm)
        {
            return;
        }

        _weapon ??= Joint(palm, new Vector2(0, _hand));
        _weapon.Visible = true;
        if (kind == _drawn)
        {
            return;
        }

        Godot.Collections.Array<Node> before = _weapon.GetChildren();
        if (!FaceArt.Hang(_weapon, Art, kind, _look.Height))
        {
            return;
        }

        _drawn = kind;
        foreach (Node old in before)
        {
            _weapon.RemoveChild(old);
            old.QueueFree();
        }

        Dressing++;
    }

    /// <summary>
    /// Poses the rig as a portrait: standing still, with what he has already lost gone.
    /// </summary>
    /// <remarks>
    /// This is the fight's waiting pose read once, at the clock's zero, so the figure on a sheet is
    /// the same body the arena draws and not a second drawing of the same man. What a limb loss does
    /// here is <b>quiet</b>: the chain is removed, with no blood and nothing falling. The arena's
    /// <see cref="React"/> is the moment the limb comes off; a portrait is the day after.
    /// </remarks>
    /// <param name="lost">The limbs already gone. An eye is marked on the head, not detached.</param>
    public void Stand(BodyPartSet lost)
    {
        foreach (BodyPart part in lost.Parts())
        {
            Strip(part);
        }

        Apply(_animator.Advance(CombatState.Idle, 0, 0));
    }

    /// <summary>Removes a limb the man lost before this drawing — no blood, nothing falls.</summary>
    /// <remarks>
    /// The rig is built with a near and a far side, so the four limbs map onto the two sides: the
    /// sword arm and the right leg are the near ones, the off arm and the left leg the far ones.
    /// The weapon hangs off the near hand, so a man without his sword arm holds a one-handed weapon in
    /// the other one, and a two-handed one not at all — the same result as
    /// <see cref="Warrior.UsableWeapon"/> in the core.
    /// </remarks>
    private void Strip(BodyPart part)
    {
        // Told to the animator too, or a man who lost a leg last week runs on two in this week's fight.
        _animator.CameWithout(part);
        Dressing++;
        switch (part)
        {
            case BodyPart.SwordArm:
                Discard(_armNear);
                _armNear = null;
                _palm = null;
                _missile = null;
                ChangeHands();
                Reveal(_stumpArmNear, bound: true);
                break;
            case BodyPart.OffArm:
                Discard(_armFar);
                _armFar = null;
                _offPalm = null;
                _bow = null;
                if (_kit.TwoHanded)
                {
                    Discard(_weapon);
                    _weapon = null;
                }

                Unhand();
                Reveal(_stumpArmFar, bound: true);
                break;
            case BodyPart.RightLeg:
                Discard(_legNear);
                _legNear = null;
                Reveal(_stumpLegNear, bound: true);
                break;
            case BodyPart.LeftLeg:
                Discard(_legFar);
                _legFar = null;
                Reveal(_stumpLegFar, bound: true);
                break;
            case BodyPart.Eye:
                Blinded();
                break;
            default:
                break;
        }
    }

    /// <summary>The sword arm is gone: what one hand can hold is in the other one from here.</summary>
    /// <remarks>
    /// The kit's own shape is hung first, for a rig nobody calls <see cref="Carry"/> on; the next call puts the
    /// right drawing in its place.
    /// </remarks>
    private void ChangeHands()
    {
        _weapon = _offPalm is null || _kit.TwoHanded ? null : Arm(_offPalm);
        _carried = ItemArtKind.None;
        _drawn = ItemArtKind.None;
    }

    /// <summary>The far arm is gone: if it was the last one, whatever it held is gone with it.</summary>
    private void Unhand()
    {
        if (_palm is null)
        {
            _weapon = null;
            _missile = null;
        }
    }

    private static void Discard(Node2D? limb)
    {
        if (limb is null)
        {
            return;
        }

        limb.GetParent().RemoveChild(limb);
        limb.QueueFree();
    }

    /// <summary>The bar over the eye — the one loss that takes nothing off the body.</summary>
    private void Blinded()
    {
        // The slice's face is drawn with the eye 31 units above the neck, forward of the centre; the
        // stand-in's eye sits on its head circle.
        float y = Art is null ? -_headRadius : -31f * _look.Height;
        float back = Art is null ? -_headRadius : 2f * _look.Height;
        float front = Art is null ? _headRadius : 24f * _look.Height;

        var bar = new Line2D
        {
            Points = [new Vector2(back, y), new Vector2(front, y)],
            Width = 7f,
            DefaultColor = Art is null ? Shade(-0.55f) : new Color(0.11f, 0.09f, 0.08f),
            ZIndex = 1,
        };

        _head.AddChild(bar);
    }

    /// <summary>Turns the fight's current state into a pose and applies it to the nodes.</summary>
    /// <param name="state">The state reported by the core.</param>
    /// <param name="phase">How far the state has progressed (0-1).</param>
    /// <param name="delta">The time elapsed.</param>
    public void Advance(CombatState state, double phase, double delta)
    {
        RigPose pose = _animator.Advance(state, phase, delta);
        Apply(pose);
        HoldThrow(state, pose);
    }

    /// <summary>Puts what he throws in his hands for as long as the throw lasts, and his weapon back after it.</summary>
    private void HoldThrow(CombatState state, in RigPose pose)
    {
        bool throwing = _throws != ItemArtKind.None && state is CombatState.ThrowWindup or CombatState.ThrowRecovery;
        if (_weapon is not null)
        {
            _weapon.Visible = !throwing && !_emptyHanded;
        }

        // A bow takes the far hand, so the arrow needs the near one; a star or a spear goes in whichever hand he has.
        Node2D? throwsWith = _throws == ItemArtKind.Yumi ? _palm : WorkingPalm;
        if (throwing && _missile is null && throwsWith is not null && MissileArt.Of(_throws) is { } made)
        {
            _missile = made;
            _missile.Position = new Vector2(0, _hand / 2);
            throwsWith.AddChild(_missile);
            Dressing++;
        }

        if (throwing && _bow is null && _throws == ItemArtKind.Yumi && _offPalm is not null)
        {
            _bow = new HeldBow { Position = new Vector2(0, _hand / 2) };
            _offPalm.AddChild(_bow);
            Dressing++;
        }

        // Both are held level whatever the arm does: the turn of every bone above them is taken back.
        float body = pose.RootRotation + pose.Torso;
        if (_missile is not null)
        {
            _missile.Visible = throwing && state == CombatState.ThrowWindup;
            _missile.Rotation = -(body + pose.NearShoulder + pose.NearElbow);
        }

        if (_bow is not null)
        {
            _bow.Visible = throwing;
            _bow.Rotation = -(body + pose.FarShoulder + pose.FarElbow);
            _bow.Pull(_missile is { Visible: true } ? _bow.ToLocal(_missile.GlobalPosition) : null);
        }
    }

    /// <summary>
    /// Puts the body into a pose that did not come from the fight's animator.
    /// </summary>
    /// <remarks>
    /// The yard's drills are the one caller (<see cref="Domina.Presentation.DrillAnimator"/>): a man at
    /// the post is not in a <see cref="CombatState"/> and has no reaction timers, so he is posed
    /// directly. The rig stays the one body — the same bones, the same kit, the same lost limbs —
    /// which is the whole reason the drills are not a second figure drawn somewhere else.
    /// </remarks>
    public void Pose(in RigPose pose) => Apply(pose);

    private void Apply(in RigPose pose)
    {
        Visible = pose.Visible;

        if (!pose.Visible)
        {
            return;
        }

        _body.Rotation = pose.RootRotation;
        _body.Position = new Vector2(pose.RootOffsetX, pose.RootOffsetY);
        _hip.Position = new Vector2(pose.HipOffsetX, -_hipHeight + pose.HipOffsetY);
        _torso.Rotation = pose.Torso;
        _head.Rotation = pose.Head;

        // Without his sword arm the other one makes its moves, or the weapon in it would hang through every blow.
        // A bow is the exception: it is held out by the far arm as it always was.
        RigPose arms = _armNear is null && _bow is not { Visible: true } ? pose.OffHanded() : pose;
        Bend(_armNear, arms.NearShoulder, arms.NearElbow);
        Bend(_armFar, arms.FarShoulder, arms.FarElbow);
        Bend(_legNear, pose.NearHip, pose.NearKnee);
        Bend(_legFar, pose.FarHip, pose.FarKnee);

        if (_skirt is not null)
        {
            _skirt.Rotation = (SkirtFollows * (pose.NearHip + pose.FarHip) / 2) + pose.SkirtTurn;
            _skirt.Scale = new Vector2(1, 1 - pose.SkirtShort);
        }

        if (_weapon is not null)
        {
            _weapon.Rotation = arms.Weapon;
        }

        // The colour is already given to each limb individually; the modulate here is only the pain
        // flash. Multiplying by the team colour would darken the limbs a second time.
        Modulate = pose.HurtBlend > 0 ? Colors.White.Lerp(HurtColor, pose.HurtBlend) : Colors.White;
    }

    /// <summary>
    /// Detaches the limb permanently and drops the fallen piece into the scene.
    /// </summary>
    /// <remarks>
    /// A severed limb is not hidden, it is <b>detached</b>: the whole chain below it (forearm, hand) goes with it.
    /// A two-handed weapon goes with either arm, since the fight leaves him his fists: with the sword arm it comes down
    /// in that hand, and without the off arm the hand he has left lets go of it. A one-handed one stays with him, in
    /// his other hand if it has to, since he fights on with it — the <see cref="Warrior.UsableWeapon"/> rule in the core.
    /// </remarks>
    private void Sever(BodyPart part)
    {
        bool blood = GoreModel.ShowsBlood(Gore);
        bool bound = !GoreModel.ShowsOpenWounds(Gore);
        Dressing++;

        // The same side mapping as Strip: the sword arm and the right leg are the near limbs. Before
        // 2026-12-10 every arm loss dropped the near arm, so an off-arm cut took the sword with it.
        if (part == BodyPart.SwordArm)
        {
            if (!HoldsWithBoth)
            {
                Discard(_weapon);
                _weapon = null;
            }

            DropLimb(_armNear, _weapon);
            _armNear = null;
            _palm = null;
            _missile = null;
            ChangeHands();
            Reveal(_stumpArmNear, bound);
        }
        else if (part == BodyPart.OffArm)
        {
            DropLimb(_armFar, _palm is null ? _weapon : null);
            if (_palm is not null && HoldsWithBoth)
            {
                LetGo();
            }

            _armFar = null;
            _offPalm = null;
            _bow = null;
            Unhand();
            Reveal(_stumpArmFar, bound);
        }
        else if (part == BodyPart.RightLeg)
        {
            DropLimb(_legNear, null);
            _legNear = null;
            Reveal(_stumpLegNear, bound);
        }
        else if (part == BodyPart.LeftLeg)
        {
            DropLimb(_legFar, null);
            _legFar = null;
            Reveal(_stumpLegFar, bound);
        }
        else if (!blood)
        {
            // The cloth he will wear over it from tomorrow on, instead of the red.
            if (BindsEye is { } bind)
            {
                bind();
            }
            else
            {
                Blinded();
            }
        }
        else if (Art is not null)
        {
            // The head drawing has no circle to recolour; the wash says the same thing.
            _head.Modulate = new Color(1f, 0.55f, 0.5f);
        }
        else
        {
            _headShape.Color = new Color(0.75f, 0.15f, 0.15f);
        }

        if (!blood)
        {
            return;
        }

        if (part == BodyPart.Eye)
        {
            // Down the collar and not over his face: the face is what tells him from the rest.
            Splatter(_torso, new Vector2(6, -_torsoLength + 4));
        }
        else if (Art is not null && StumpOf(part) is { } stump)
        {
            // It runs out of the cut, so on the far side it is seen where the cut is seen.
            Splatter(stump, new Vector2(0, part.IsLeg() ? 44 : 18) * _look.Height, down: -stump.Rotation);
        }
        else if (part.IsLeg())
        {
            Splatter(_hip, Vector2.Zero);
        }
        else
        {
            Splatter(_torso, new Vector2(0, -_shoulderDrop));
        }
    }

    /// <summary>Is what is drawn in his hand a thing that takes both?</summary>
    private bool HoldsWithBoth => _drawn == ItemArtKind.None ? _kit.TwoHanded : ItemArtKinds.TakesBothHands(_drawn);

    /// <summary>The weapon leaves his hand and comes down ahead of him, clear of the arm, which falls behind.</summary>
    /// <remarks>No part of him, so it falls whatever the player wants to see of wounds.</remarks>
    private void LetGo()
    {
        // An empty hand has nothing to let go of; one that is throwing has it put by for the moment and loses it too.
        if (_weapon is not null && !_emptyHanded)
        {
            _weapon.Visible = true;
            FallenPiece.Drop(this, _weapon, new Vector2(0, WeaponLength / 2 * _look.Height), Down, 58, 22);
        }
        else
        {
            Discard(_weapon);
        }

        _weapon = null;
        _drawn = ItemArtKind.None;
        _carried = ItemArtKind.Fists;
        _emptyHanded = true;
        _animator.Stroke = Strokes.Of(StrokeClip.KindOf(ItemArtKind.Fists));
    }

    private Node2D? StumpOf(BodyPart part) => part switch
    {
        BodyPart.SwordArm => _stumpArmNear,
        BodyPart.OffArm => _stumpArmFar,
        BodyPart.RightLeg => _stumpLegNear,
        BodyPart.LeftLeg => _stumpLegFar,
        _ => null,
    };

    // ------------------------------------------------------------- this man's own face

    /// <summary>The height of the standing figure, root at foot level — his own, not the rig's.</summary>
    /// <remarks>
    /// A sheet that fits the figure to a plate needs the height of <b>this</b> man: the builds differ
    /// by a few per cent and a panel scaled to the locked 256 would crop the tall ones.
    /// </remarks>
    public float StandingHeight => _hipHeight + _torsoLength + (_headRadius * 2);

    /// <summary>The middle of his face as he is posed now, in the figure's own space.</summary>
    public Vector2 Face => GlobalTransform.AffineInverse() * (_head.GlobalTransform * new Vector2(0, -_headRadius));

    /// <summary>How high his hip sits above his feet — where a bust crop cuts him off.</summary>
    public float HipLine => _hipHeight;

    /// <summary>How high his shoulders sit above his feet — where a head crop cuts him off.</summary>
    public float ShoulderLine => _hipHeight + _shoulderDrop;

    /// <summary>Puts the locked proportions through this man's build.</summary>
    /// <remarks>
    /// The stature multiplies the bones and the girth the drawing's width, so the skeleton is untouched
    /// and every pose still lands. The hip is the thigh plus the shin by construction; scaling both by
    /// the same number is what keeps his feet on the ground.
    /// </remarks>
    private void Stature()
    {
        float tall = _look.Height;

        _hipHeight = HipHeight * tall;
        _torsoLength = TorsoLength * tall;
        _shoulderDrop = ShoulderDrop * tall;
        _upperArm = UpperArm * tall;
        _forearm = Forearm * tall;
        _thigh = Thigh * tall;
        _shin = Shin * tall;
        _headRadius = HeadRadius * _look.HeadSize;
        _girth = _look.Girth;
    }

    /// <summary>The sash at his waist — the one piece of colour that is his and not his side's.</summary>
    private void Sash()
    {
        float half = 10f * _girth;
        var sash = new Line2D
        {
            Points = [new Vector2(-half, -8), new Vector2(half, -8)],
            Width = 7f,
            DefaultColor = Accents[_look.Accent % Accents.Length],
            ZIndex = 1,
        };

        _torso.AddChild(sash);
    }

    // ------------------------------------------------------------- what he wears and carries

    /// <summary>
    /// The plate colour of one step of armour, on this man's own tint.
    /// </summary>
    /// <remarks>
    /// It is derived from the side's colour rather than given a palette of its own, for the reason the
    /// sash is kept dull: the tint is the only thing that says which side a figure is on, and a kit
    /// painted in lacquer black would read as a third team across a room. What the steps differ in is
    /// <b>value</b> — cloth lifts off the body, plate sinks below it, the smith's plate sinks further
    /// and takes a lit rim — which survives being made small and being made grey.
    /// </remarks>
    private Color Plate(PlateWeight weight) => weight switch
    {
        PlateWeight.Cloth => Shade(0.30f),
        PlateWeight.Plate => Shade(-0.42f),
        PlateWeight.Heavy => Shade(-0.60f),
        _ => _tint,
    };

    /// <summary>How much wider than the bone a plate of this step is drawn.</summary>
    private static float PlateWidth(PlateWeight weight) => weight switch
    {
        PlateWeight.Cloth => 1.55f,
        PlateWeight.Plate => 2.10f,
        PlateWeight.Heavy => 2.60f,
        _ => 0f,
    };

    /// <summary>The cuirass over the torso — and the shoulder guards the smith's plate comes with.</summary>
    private void Cuirass()
    {
        if (_kit.Torso == PlateWeight.Bare)
        {
            return;
        }

        float width = 11f * _girth * PlateWidth(_kit.Torso);

        // From the waist to just under the shoulders: a plate that reached the neck would swallow the
        // head's own circle at the size a list chip draws him.
        var plate = new Line2D
        {
            Points = [new Vector2(0, -6f), new Vector2(0, -_torsoLength * 0.86f)],
            Width = width,
            DefaultColor = Plate(_kit.Torso),
            BeginCapMode = Line2D.LineCapMode.Box,
            EndCapMode = Line2D.LineCapMode.Box,
        };

        _torso.AddChild(plate);
        Worn(HitLocation.Torso, plate);

        if (_kit.Torso != PlateWeight.Heavy)
        {
            return;
        }

        // The sode: the two boards that hang off an ō-yoroi's shoulders and are most of its silhouette.
        foreach (float side in (float[])[-1f, 1f])
        {
            var sode = new Line2D
            {
                Points =
                [
                    new Vector2(side * width * 0.42f, -_shoulderDrop + 4f),
                    new Vector2(side * width * 0.82f, -_shoulderDrop + 30f),
                ],
                Width = 13f * _girth,
                DefaultColor = Plate(PlateWeight.Plate),
                BeginCapMode = Line2D.LineCapMode.Box,
                EndCapMode = Line2D.LineCapMode.Box,
                ZIndex = 3,
            };

            _torso.AddChild(sode);
            Worn(HitLocation.Torso, sode);
        }
    }

    /// <summary>The kabuto: a bowl over the head, with the neck guard flaring behind it.</summary>
    private void Helm()
    {
        if (_kit.Head == PlateWeight.Bare)
        {
            return;
        }

        float r = _headRadius;
        Color steel = Plate(_kit.Head);

        var bowl = new Line2D
        {
            Points =
            [
                new Vector2(-r * 1.02f, -r * 1.15f),
                new Vector2(-r * 0.55f, -r * 1.95f),
                new Vector2(r * 0.45f, -r * 1.95f),
                new Vector2(r * 0.95f, -r * 1.25f),
            ],
            Width = r * 0.70f,
            DefaultColor = steel,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            JointMode = Line2D.LineJointMode.Round,
            ZIndex = 2,
        };

        _head.AddChild(bowl);
        Worn(HitLocation.Head, bowl);

        // The shikoro, hung off the back of the bowl — the part that says helmet and not hat.
        var neck = new Line2D
        {
            Points = [new Vector2(-r * 1.05f, -r * 1.25f), new Vector2(-r * 1.55f, -r * 0.35f)],
            Width = r * 0.55f,
            DefaultColor = steel,
            BeginCapMode = Line2D.LineCapMode.Box,
            EndCapMode = Line2D.LineCapMode.Box,
            ZIndex = -1,
        };

        _head.AddChild(neck);
        Worn(HitLocation.Head, neck);
    }

    // ------------------------------------------------------------- the cutout drawings

    /// <summary>The torso, the skirt, the head and the cut surfaces, from the slice's drawings.</summary>
    /// <remarks>
    /// From the inside out below the belt: the legs, the hakama over them (<see cref="Hakama"/>), the skirt of the robe
    /// over that, and the kusazuri over it all, under the near arm.
    /// </remarks>
    private void DressTorso(CutoutArt art)
    {
        float tall = _look.Height;

        _hem = OverTheHakama(art.Hang(_torso, "torso", Up, tall, girth: _girth));
        Sprite2D? over = art.Hang(_torso, CutoutArt.Worn("torso", _kit.Torso), Up, tall, girth: _girth);

        // A padded robe has a skirt of its own; the longer one under it would show as a second hem.
        if (OverTheHakama(over) is not null)
        {
            _hem?.Hide();
        }

        Worn(HitLocation.Torso, over);
        if (art.Hang(_torso, CutoutArt.Worn("skirt", _kit.Torso), Up, tall, new Vector2(SkirtBack, 0) * tall, _girth) is { } boards)
        {
            boards.ZIndex = 2;
            Worn(HitLocation.Torso, boards);
        }

        _headShape.Visible = false;
        art.Hang(_head, "head", Up, tall);
        Worn(HitLocation.Head, art.Hang(_head, CutoutArt.Worn("head", _kit.Head), Up, tall));

        // The head is hung before the torso's drawings; it must still draw over them.
        _torso.MoveChild(_head, -1);

        Girdle(tall);

        // A near stump lies over the sleeve side and over the skirt, which would hide it. A far one is behind him, so
        // it is held out in front, clear of the chest and of the skirt's edge.
        _stumpArmNear = Stump(art, _torso, "stump_shoulder", new Vector2(1, -_shoulderDrop / tall), -0.35f, z: 2, far: false);
        _stumpArmFar = Stump(art, _torso, "stump_shoulder", new Vector2(18, (-_shoulderDrop / tall) + 6), -1.15f, z: -1, far: true);
        _stumpLegNear = Stump(art, _hip, "stump_hip", new Vector2(-1, 12), -0.12f, z: 2, far: false);
        _stumpLegFar = Stump(art, _hip, "stump_hip", new Vector2(20, 26), -0.85f, z: -1, far: true);
    }

    /// <summary>How far the hakama and the kusazuri are set back, so that they hang under the middle of the robe.</summary>
    private const float SkirtBack = -6f;

    /// <summary>How much of the turn of his legs the hakama goes along with.</summary>
    private const float SkirtFollows = 0.8f;

    /// <summary>The hakama, over both legs and under the robe.</summary>
    /// <remarks>
    /// It hangs from the hips and goes with the legs: tied to the chest it swung out behind a man who leaned forward.
    /// </remarks>
    private void Hakama(CutoutArt art)
    {
        _skirt = Joint(_hip, Vector2.Zero);
        _skirt.ZIndex = 1;

        // Drawn a little longer, all of it upward: its upper edge has to be under the shortest robe there is.
        if (art.Hang(_skirt, "skirt", Up, _look.Height, new Vector2(SkirtBack, -9.5f) * _look.Height, _girth) is { } cloth)
        {
            cloth.Scale *= new Vector2(1, 1.1f);
        }
    }

    /// <summary>Draws the part of a robe that is below the belt once more, over the hakama.</summary>
    /// <remarks>
    /// The robe is worn outside it. Drawn under it, the hakama's cut upper edge lay across him like the lid of a box.
    /// The copy hangs on the robe's own drawing, so it leaves with it.
    /// </remarks>
    /// <returns>The copy, or <c>null</c> for a cuirass, which ends at the belt.</returns>
    private static Sprite2D? OverTheHakama(Sprite2D? robe)
    {
        float belt = -robe?.Offset.Y ?? 0;
        if (robe is null || robe.Texture.GetHeight() - belt < 8)
        {
            return null;
        }

        var hem = new Sprite2D
        {
            Texture = robe.Texture,
            Centered = false,
            RegionEnabled = true,
            RegionRect = new Rect2(0, belt, robe.Texture.GetWidth(), robe.Texture.GetHeight() - belt),
            Offset = new Vector2(robe.Offset.X, 0),
            TextureFilter = robe.TextureFilter,
            Material = robe.Material,
            ZIndex = 2,
        };
        robe.AddChild(hem);
        return hem;
    }

    /// <summary>The sash round whatever he wears, in his own dye: the one piece of colour that is his and not his side's.</summary>
    /// <remarks>
    /// The same dye as his headband (<see cref="FaceArt.Dye"/>). It is tied over a cuirass as over a robe, so a plate
    /// that breaks leaves it where it is.
    /// </remarks>
    private void Girdle(float tall)
    {
        Color dye = FaceArt.Dye(_look.Accent);
        var sash = new Node2D { ZIndex = 2, Scale = new Vector2(_girth, 1) * tall };

        // Iron stands out from the waist; a robe is drawn in by the sash.
        sash.Scale *= _kit.Torso == PlateWeight.Heavy ? Vector2.One : new Vector2(0.9f, 1);
        void Cloth(Color colour, params float[] outline) =>
            sash.AddChild(new Polygon2D { Polygon = Scenery.Points(outline), Color = colour, Antialiased = true });

        // The two ends, the band, and the knot they come out of.
        Cloth(SceneryInk.Sumi, 9, -11, 17, -11, 23, 16, 17, 21, 12, 17, 7, 23, 2, 17);
        Cloth(dye.Darkened(0.25f), 11, -10, 14, -10, 11, 15, 7, 19, 4.5f, 16);
        Cloth(dye, 13, -10, 16, -10, 20.5f, 15, 17, 18, 14, 15);
        Cloth(SceneryInk.Sumi, -25.5f, -24, 2, -21, 27.5f, -24, 28, -7, 2, -4.5f, -26, -7.5f);
        Cloth(dye, -23, -21.5f, 2, -18.5f, 25, -21.5f, 25.5f, -9.5f, 2, -7, -23.5f, -10);
        Cloth(dye.Darkened(0.30f), -23, -21.5f, -13, -20, -13, -8.6f, -23.5f, -10);
        Cloth(SceneryInk.Sumi, 7, -21, 19, -21, 20, -8, 7, -7);
        Cloth(dye.Lightened(0.12f), 9.5f, -18.5f, 16.5f, -18.5f, 17.5f, -10.5f, 9.5f, -9.5f);
        _torso.AddChild(sash);
    }

    /// <summary>What is left of a limb: a short sleeve and the cut at the end of it, hidden until the limb is gone.</summary>
    private Node2D? Stump(CutoutArt art, Node2D bone, string part, Vector2 at, float turn, int z, bool far)
    {
        var stump = new Node2D { Position = at * _look.Height, Rotation = turn, ZIndex = z, Visible = false };
        if (Cut(art.Hang(stump, part, Down, _look.Height, girth: _girth), far) is null)
        {
            stump.Free();
            return null;
        }

        // The drawing's own cut is a line at the size of a fight; the same surface is laid over it, larger.
        bool arm = part == "stump_shoulder";
        Node2D open = Cutting(art, new Vector2(0, arm ? 15 : 41) * _look.Height, arm ? new Vector2(1.05f, 1.6f) : new Vector2(1.65f, 1.7f));
        open.Name = OpenCut;
        stump.AddChild(open);
        Node2D torn = Torn(arm, art.Cloth);
        Node2D bound = Bound(arm);
        foreach ((Node2D cloth, string name) in ((Node2D, string)[])[(torn, TornCloth), (bound, BoundCloth)])
        {
            cloth.Name = name;
            cloth.Scale = new Vector2(_girth, 1) * _look.Height;
            cloth.ZIndex = 1;
            cloth.Modulate = far ? FarSide : Colors.White;
            stump.AddChild(cloth);
        }

        bound.Visible = false;
        bone.AddChild(stump);
        return stump;
    }

    /// <summary>A cut surface by itself, stretched to the thickness of the limb and opened toward the eye.</summary>
    private Node2D Cutting(CutoutArt art, Vector2 at, Vector2 stretch)
    {
        var surface = new Node2D { Position = at, Scale = stretch, ZIndex = 1 };
        _ = art.Hang(surface, "cut_end", Down, _look.Height, girth: _girth);
        return surface;
    }

    /// <summary>Darkens a drawing on the far side, the way the stand-in shaded its far limbs.</summary>
    private static Sprite2D? Cut(Sprite2D? sprite, bool far)
    {
        if (sprite is not null && far)
        {
            sprite.SelfModulate = FarSide;
        }

        return sprite;
    }

    /// <summary>The names of what is laid over a stump: the wound with the cloth torn over it, or the bandage.</summary>
    private const string OpenCut = "open";
    private const string TornCloth = "torn";
    private const string BoundCloth = "bound";

    private static readonly Color Linen = new(0.78f, 0.72f, 0.60f);

    /// <summary>Shows what is left where a limb was, once it is gone.</summary>
    /// <param name="bound">
    /// The end is bound in cloth and is no wound: he lost it before today, or no wound is to be shown.
    /// </param>
    private static void Reveal(Node2D? stump, bool bound = false)
    {
        if (stump is null)
        {
            return;
        }

        stump.Visible = true;
        stump.GetNode<Node2D>(OpenCut).Visible = !bound;
        stump.GetNode<Node2D>(TornCloth).Visible = !bound;
        stump.GetNode<Node2D>(BoundCloth).Visible = bound;
    }

    /// <summary>The torn edge of the sleeve or the trouser leg, hanging over the upper half of the wound.</summary>
    /// <remarks>Without it the wound was a whole disc in front of the cloth. Under it, it is the open end of a limb.</remarks>
    private static Node2D Torn(bool arm, Color dye)
    {
        Vector2[] edge = arm
            ? Scenery.Points(12.5f, 9, 9, 12.5f, 6, 9.5f, 2, 13.5f, -2, 10, -6, 13, -9, 9.5f, -12.5f, 11)
            : Scenery.Points(19.5f, 34, 15, 38.5f, 11, 35, 5, 40, 0, 36, -6, 39.5f, -10, 35.5f, -15, 38.5f, -19.5f, 35);
        Vector2[] top = arm ? Scenery.Points(-12, 2, 12, 2) : Scenery.Points(-19, 24, 19, 24);
        var cloth = new Node2D();
        cloth.AddChild(new Polygon2D { Polygon = [.. top, .. edge], Color = dye, Antialiased = true });
        cloth.AddChild(Thread(edge, 2.2f));
        cloth.AddChild(Thread([top[0], edge[^1]], 2.2f));
        cloth.AddChild(Thread([top[1], edge[0]], 2.2f));
        return cloth;
    }

    /// <summary>A bandage round the end of a stump: straight at the sides, round at the end, its turns going round the limb.</summary>
    private static Node2D Bound(bool arm)
    {
        (float wide, float from, float to, float round) = arm ? (12.5f, 2f, 13f, 5f) : (19.5f, 21f, 39f, 7f);

        // The same bow at every height, so it is a thing with a far side and not a disc.
        Vector2[] Turn(float left, float right, float bow)
        {
            var turn = new Vector2[13];
            for (int i = 0; i < turn.Length; i++)
            {
                float across = ((float)i / (turn.Length - 1) * 2) - 1;
                turn[i] = new Vector2(
                    across * wide, Mathf.Lerp(left, right, (across + 1) / 2) + (bow * Mathf.Sqrt(1 - (across * across))));
            }

            return turn;
        }

        Vector2[] upper = Turn(from, from, round * 0.6f);
        Vector2[] end = Turn(to, to, round);
        Vector2[] outline = [.. upper, .. end.Reverse()];
        var cloth = new Node2D();
        cloth.AddChild(new Polygon2D { Polygon = outline, Color = Linen, Antialiased = true });

        // The side away from the light, as on the rest of him.
        cloth.AddChild(new Polygon2D
        {
            Polygon = [.. upper[..5], .. end[..5].Reverse()],
            Color = Linen.Darkened(0.28f),
            Antialiased = true,
        });

        float step = (to - from) / 3;
        for (int i = 0; i < 3; i++)
        {
            cloth.AddChild(Thread(Turn(from + (step * (i + 1.1f)), from + (step * (i + 0.4f)), round * 0.8f), 1.2f));
        }

        cloth.AddChild(new Line2D { Points = outline, Closed = true, Width = 2.2f, DefaultColor = Ink, JointMode = Line2D.LineJointMode.Round });
        return cloth;
    }

    private static readonly Color Ink = new(0.11f, 0.09f, 0.08f);

    private static Line2D Thread(Vector2[] along, float width) => new()
    {
        Points = along,
        Width = width,
        DefaultColor = Ink,
        JointMode = Line2D.LineJointMode.Round,
    };

    /// <summary>A sleeve or a greave laid over the bone under it.</summary>
    /// <remarks>
    /// It is hung on the same joint as the limb's own drawing and covers the upper segment only, so it
    /// bends with the arm and goes nowhere near the part list the animations run on. A piece drawn
    /// across a joint would tear open the first time the elbow bent.
    /// </remarks>
    private void Piece(Node2D bone, float length, float width, PlateWeight weight, HitLocation slot)
    {
        if (weight == PlateWeight.Bare)
        {
            return;
        }

        var piece = new Line2D
        {
            Points = [new Vector2(0, length * 0.16f), new Vector2(0, length * 0.92f)],
            Width = width * _girth * PlateWidth(weight),
            DefaultColor = Plate(weight),
            BeginCapMode = Line2D.LineCapMode.Box,
            EndCapMode = Line2D.LineCapMode.Box,
            ZIndex = 1,
        };

        bone.AddChild(piece);
        Worn(slot, piece);
    }

    /// <summary>
    /// Puts the thing he fights with in his hand.
    /// </summary>
    /// <remarks>
    /// The weapon is one node hung off the near hand however long it is, so the pose's single
    /// <see cref="RigPose.Weapon"/> angle still drives it and severing the sword arm still takes it
    /// with the chain. What the shape changes is the drawing, not the rig.
    /// </remarks>
    /// <returns>The weapon joint, or <c>null</c> when his hands are empty.</returns>
    private Node2D? Arm(Node2D hand)
    {
        if (_kit.Weapon == WeaponShape.Unarmed)
        {
            return null;
        }

        Node2D weapon = Joint(hand, new Vector2(0, _hand));

        // The slice draws one sword; any other weapon keeps its stand-in drawing.
        if (Art is not null
            && _kit.Weapon is not (WeaponShape.ShortBlade or WeaponShape.Spear or WeaponShape.Club or WeaponShape.Hook)
            && Art.Hang(weapon, "weapon", Down, _look.Height) is not null)
        {
            return weapon;
        }

        Color steel = new(0.85f, 0.85f, 0.90f);
        Color wood = new(0.36f, 0.27f, 0.19f);

        switch (_kit.Weapon)
        {
            case WeaponShape.ShortBlade:
                Grip(weapon, 12f, wood);
                Limb(weapon, 34f, 5f, steel);
                break;

            case WeaponShape.LongBlade:
                Grip(weapon, 26f, wood);
                Tsuba(weapon);
                Limb(weapon, 112f, 7f, steel);
                break;

            case WeaponShape.Spear:
                // The haft is most of it and the head is the last handspan — the reach is the weapon.
                Limb(weapon, 108f, 6f, wood);
                Tip(weapon, 108f, 26f, steel, 9f);
                break;

            case WeaponShape.Club:
                Limb(weapon, 92f, 8f, wood);
                // Iron-banded wood, not the side's shade: on the enemy's red tint that read as
                // vermilion, which GDD §12 keeps for blood.
                Tip(weapon, 62f, 34f, new Color(0.24f, 0.19f, 0.15f), 17f);
                break;

            case WeaponShape.Hook:
                Grip(weapon, 14f, wood);
                Limb(weapon, 44f, 6f, steel);

                // The prong off the guard: the whole of why a jitte is carried.
                var prong = new Line2D
                {
                    Points = [new Vector2(0, 18f), new Vector2(11f, 30f)],
                    Width = 5f,
                    DefaultColor = steel,
                    BeginCapMode = Line2D.LineCapMode.Round,
                    EndCapMode = Line2D.LineCapMode.Round,
                };
                weapon.AddChild(prong);
                break;

            default:
                Grip(weapon, 18f, wood);
                Tsuba(weapon);
                Limb(weapon, WeaponLength, 6f, steel);
                break;
        }

        return weapon;
    }

    /// <summary>The bound handle at the weapon's root, drawn back over the hand.</summary>
    private static void Grip(Node2D weapon, float length, Color wood)
    {
        var grip = new Line2D
        {
            Points = [new Vector2(0, -length), Vector2.Zero],
            Width = 8f,
            DefaultColor = wood,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
        };

        weapon.AddChild(grip);
    }

    /// <summary>The tsuba: the disc between the grip and the blade.</summary>
    private static void Tsuba(Node2D weapon)
    {
        var guard = new Line2D
        {
            Points = [new Vector2(-8f, 0), new Vector2(8f, 0)],
            Width = 5f,
            DefaultColor = new Color(0.42f, 0.36f, 0.26f),
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
        };

        weapon.AddChild(guard);
    }

    /// <summary>The business end of a hafted weapon — a spear's point, a club's weight.</summary>
    private static void Tip(Node2D weapon, float tip, float length, Color colour, float width)
    {
        var head = new Line2D
        {
            Points = [new Vector2(0, tip - length), new Vector2(0, tip)],
            Width = width,
            DefaultColor = colour,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
        };

        weapon.AddChild(head);
    }

    /// <summary>
    /// Hair, beard, band and scar — what tells one head from the next at a glance.
    /// </summary>
    /// <remarks>
    /// Everything is hung on the head joint, so it turns with the head and goes nowhere near the part
    /// list the animations run on. The figure always faces right in its own coordinates (the root
    /// carries the mirror), so +x is his face and -x is the back of his head.
    /// </remarks>
    private void Adorn()
    {
        float r = _headRadius;
        Color hair = Shade(-0.62f);

        switch (_look.Hair)
        {
            case HairStyle.Topknot:
                Stroke(new Vector2(-r * 0.15f, -r * 1.95f), new Vector2(-r * 1.05f, -r * 1.55f), 9f, hair, behind: true);
                Circle(_head, new Vector2(-r * 1.15f, -r * 1.45f), r * 0.22f, hair).ZIndex = -1;
                break;
            case HairStyle.Bun:
                Circle(_head, new Vector2(-r * 0.85f, -r * 1.75f), r * 0.42f, hair).ZIndex = -1;
                Stroke(new Vector2(-r * 0.2f, -r * 1.9f), new Vector2(-r * 0.75f, -r * 1.75f), 10f, hair, behind: true);
                break;
            case HairStyle.Loose:
                Stroke(new Vector2(-r * 0.35f, -r * 1.85f), new Vector2(-r * 0.9f, r * 0.55f), 13f, hair, behind: true);
                break;
            case HairStyle.Wild:
                Stroke(new Vector2(-r * 0.3f, -r * 1.8f), new Vector2(-r * 1.25f, -r * 2.15f), 7f, hair, behind: true);
                Stroke(new Vector2(0f, -r * 2f), new Vector2(r * 0.15f, -r * 2.75f), 7f, hair, behind: true);
                Stroke(new Vector2(-r * 0.5f, -r * 1.7f), new Vector2(-r * 1.15f, -r * 0.55f), 9f, hair, behind: true);
                break;
            case HairStyle.Shaved:
            default:
                break;
        }

        switch (_look.Beard)
        {
            case BeardStyle.Moustache:
                Stroke(new Vector2(r * 0.1f, -r * 0.72f), new Vector2(r * 0.8f, -r * 0.66f), 6f, hair);
                break;
            case BeardStyle.Stubble:
                Stroke(new Vector2(r * 0.15f, -r * 0.18f), new Vector2(r * 0.62f, -r * 0.42f), 9f, hair);
                break;
            case BeardStyle.Full:
                Stroke(new Vector2(-r * 0.25f, -r * 0.35f), new Vector2(r * 0.55f, -r * 0.2f), 13f, hair);
                Stroke(new Vector2(r * 0.1f, -r * 0.75f), new Vector2(r * 0.8f, -r * 0.68f), 6f, hair);
                break;
            case BeardStyle.None:
            default:
                break;
        }

        if (_look.Headband)
        {
            Color band = Accents[_look.Accent % Accents.Length];
            Stroke(new Vector2(-r * 0.95f, -r * 1.35f), new Vector2(r * 0.95f, -r * 1.3f), 8f, band);
            Stroke(new Vector2(-r * 0.9f, -r * 1.33f), new Vector2(-r * 1.75f, -r * 0.95f), 6f, band);
        }

        if (_look.Scar)
        {
            Stroke(new Vector2(r * 0.3f, -r * 1.45f), new Vector2(r * 0.72f, -r * 0.7f), 4f, Shade(0.40f));
        }
    }

    /// <summary>A mark drawn straight on the head, in the head's own coordinates.</summary>
    /// <param name="behind">
    /// Hair sits behind the head and everything worn on the face in front of it. Without the split the
    /// beard and the band are swallowed by the head's own circle and every man reads as bald.
    /// </param>
    private void Stroke(Vector2 from, Vector2 to, float width, Color color, bool behind = false)
    {
        var line = new Line2D
        {
            Points = [from, to],
            Width = width,
            DefaultColor = color,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
            ZIndex = behind ? -1 : 1,
        };

        _head.AddChild(line);
    }

    // ------------------------------------------------------------- rig kurulumu

    /// <remarks>
    /// The order the pieces are hung in is free: <see cref="Bend"/> finds the lower joint by the name
    /// <c>lower</c>, not by its place among the children, so a drawing added to the chain cannot
    /// silently stop the elbow bending.
    /// </remarks>
    /// <param name="hand">The hand at the end of the chain; the weapon hangs off it.</param>
    private Node2D BuildArm(Node2D parent, Color color, int z, out Node2D hand, PlateWeight guard = PlateWeight.Bare)
    {
        Node2D upper = Joint(parent, new Vector2(0, -_shoulderDrop));
        upper.ZIndex = z;
        HitLocation slot = z < 0 ? HitLocation.OffArm : HitLocation.SwordArm;

        if (Art is not null)
        {
            Node2D artFore = Joint(upper, new Vector2(0, _upperArm), LowerJoint);
            hand = Joint(artFore, new Vector2(0, _forearm));
            bool far = z < 0;
            Cut(Art.Hang(upper, "upper_arm", Down, _look.Height, girth: _girth), far);

            // The sode belong to the cuirass (an o-yoroi's shoulder boards), the kote to the arm's slot.
            Worn(HitLocation.Torso, Cut(Art.Hang(upper, CutoutArt.Worn("upper_arm", _kit.Torso), Down, _look.Height, girth: _girth), far));
            Cut(Art.Hang(artFore, "forearm", Down, _look.Height, girth: _girth), far);
            Sprite2D? sleeve = Cut(Art.Hang(artFore, CutoutArt.Worn("forearm", guard), Down, _look.Height, girth: _girth), far);
            if (sleeve is not null && guard == PlateWeight.Heavy)
            {
                // The iron was drawn down past the knuckles; it ends at the wrist, so the hand is seen on the hilt.
                sleeve.Scale *= new Vector2(1, 0.80f);
            }

            Worn(slot, sleeve);
            Cut(Art.Hang(hand, "hand", Down, _look.Height), far);
            return upper;
        }

        Limb(upper, _upperArm, 8f, color);

        Node2D fore = Joint(upper, new Vector2(0, _upperArm), LowerJoint);
        Limb(fore, _forearm, 7f, color);

        hand = Joint(fore, new Vector2(0, _forearm));
        Limb(hand, _hand, 9f, color);

        Piece(upper, _upperArm, 8f, guard, slot);

        // The kote is a sleeve down the forearm as much as the upper arm: drawn on the upper alone it
        // reads as a shoulder pad, which is the one Japanese piece it is not.
        Piece(fore, _forearm, 7f, guard, slot);

        return upper;
    }

    private Node2D BuildLeg(Node2D parent, Color color, int z, PlateWeight greave = PlateWeight.Bare)
    {
        Node2D thigh = Joint(parent, Vector2.Zero);
        thigh.ZIndex = z;
        HitLocation slot = z < 0 ? HitLocation.LeftLeg : HitLocation.RightLeg;

        if (Art is not null)
        {
            Node2D artShin = Joint(thigh, new Vector2(0, _thigh), LowerJoint);
            Node2D artFoot = Joint(artShin, new Vector2(0, _shin));
            bool far = z < 0;
            Cut(Art.Hang(thigh, "thigh", Down, _look.Height, girth: _girth), far);
            Sprite2D? guard = Cut(Art.Hang(thigh, CutoutArt.Worn("thigh", greave), Down, _look.Height, girth: _girth), far);
            if (guard is not null)
            {
                // The haidate was drawn for an older, wider leg; it is brought in to the width of this one.
                guard.Scale *= new Vector2(0.66f, 1);
                guard.Position = new Vector2(-3 * _look.Height, 0);
            }

            Worn(slot, guard);

            // The shin goes under the hakama: the knee is hidden by the cloth until the leg bends.
            foreach (string shinPart in (string[])["shin", CutoutArt.Worn("shin", greave)])
            {
                if (Cut(Art.Hang(artShin, shinPart, Down, _look.Height, girth: _girth), far) is { } shinArt)
                {
                    shinArt.ZIndex = -1;
                    if (shinPart != "shin")
                    {
                        Worn(slot, shinArt);
                    }
                }
            }

            Cut(Art.Hang(artFoot, "foot", Forward, _look.Height), far);
            return thigh;
        }

        Limb(thigh, _thigh, 10f, color);

        Node2D shin = Joint(thigh, new Vector2(0, _thigh), LowerJoint);
        Limb(shin, _shin, 9f, color);

        Node2D foot = Joint(shin, new Vector2(0, _shin));
        Limb(foot, _foot, 8f, color, horizontal: true);

        // The suneate covers the shin and nothing above the knee, which is what it is named for.
        Piece(shin, _shin, 9f, greave, slot);

        return thigh;
    }

    /// <param name="name">
    /// A name for the joint when something has to find it again later — <see cref="Bend"/> looks up
    /// <c>lower</c>. Naming it keeps the lookup off the child index, so a drawing can be hung anywhere
    /// in the chain without moving the elbow.
    /// </param>
    private static Node2D Joint(Node2D parent, Vector2 offset, string? name = null)
    {
        var joint = new Node2D { Position = offset };
        if (name is not null)
        {
            joint.Name = name;
        }

        parent.AddChild(joint);
        return joint;
    }

    /// <summary>The drawing hung on the bone. The only place that will change when art arrives.</summary>
    private void Limb(Node2D bone, float length, float width, Color color, bool horizontal = false)
    {
        var line = new Line2D
        {
            Points = [Vector2.Zero, horizontal ? new Vector2(length, 0) : new Vector2(0, length)],
            Width = width * _girth,
            DefaultColor = color,
            BeginCapMode = Line2D.LineCapMode.Round,
            EndCapMode = Line2D.LineCapMode.Round,
        };

        bone.AddChild(line);
    }

    private static Polygon2D Circle(Node2D parent, Vector2 center, float radius, Color color)
    {
        var points = new Vector2[20];
        for (int i = 0; i < points.Length; i++)
        {
            float a = Mathf.Tau * i / points.Length;
            points[i] = center + (new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }

        var polygon = new Polygon2D { Polygon = points, Color = color };
        parent.AddChild(polygon);
        return polygon;
    }

    /// <summary>Builds the upper and lower joint together (shoulder + elbow, hip + knee).</summary>
    /// <remarks>If the chain is severed the node no longer belongs to the rig; it is silently skipped.</remarks>
    private static void Bend(Node2D? limb, float upper, float lower)
    {
        if (limb is null)
        {
            return;
        }

        limb.Rotation = upper;
        if (limb.GetNodeOrNull<Node2D>(LowerJoint) is { } joint)
        {
            joint.Rotation = lower;
        }
    }

    private Color Shade(float amount) => Shade(_tint, amount);

    private static Color Shade(Color color, float amount) =>
        amount >= 0 ? color.Lerp(Colors.White, amount) : color.Lerp(Colors.Black, -amount);

    // ------------------------------------------------------------- what breaks and comes off

    /// <summary>Where the pieces of one slot come down, from his feet: ahead of him or behind, and how near the eye.</summary>
    /// <remarks>The first is the piece itself; the rest are the skirt and the shoulder boards that hung from it.</remarks>
    private static readonly (float Aside, float Nearer)[] Beside = [(-54, 12), (40, 20), (-88, 2), (74, 6)];

    private void Worn(HitLocation slot, Node2D? drawn)
    {
        if (drawn is not null)
        {
            _worn.Add((slot, drawn));
        }
    }

    /// <summary>Takes a broken piece off him: it drops to the ground and lies there, and he is drawn without it.</summary>
    /// <remarks>
    /// What went with a severed limb lies there with the limb already and is no longer his to lose.
    /// </remarks>
    private void Shed(HitLocation slot)
    {
        int nth = (int)slot;
        foreach ((HitLocation worn, Node2D drawn) in _worn)
        {
            if (worn != slot || !IsInstanceValid(drawn) || !IsAncestorOf(drawn))
            {
                continue;
            }

            Rect2 box = drawn switch
            {
                Sprite2D sprite => sprite.GetRect(),
                Line2D line => new Rect2(line.Points[0], Vector2.Zero).Expand(line.Points[^1]).Grow(line.Width / 2),
                _ => default,
            };

            // Off him there is nothing under it to hang over.
            foreach (Sprite2D again in drawn.GetChildren().OfType<Sprite2D>())
            {
                again.Hide();
            }

            Crack(drawn, box);
            (float aside, float nearer) = Beside[nth++ % Beside.Length];
            FallenPiece.Drop(this, drawn, box.GetCenter(), box.Size.Y >= box.Size.X ? Down : Forward, aside, nearer);
        }

        _worn.RemoveAll(one => one.Slot == slot);
        Dressing++;
        if (slot == HitLocation.Torso)
        {
            _hem?.Show();
        }

        if (slot == HitLocation.Head)
        {
            Bared?.Invoke();
        }
    }

    /// <summary>The break itself, run across the piece from edge to edge.</summary>
    private static void Crack(Node2D piece, Rect2 box)
    {
        (float X, float Y)[] way = [(0.56f, 0.06f), (0.40f, 0.24f), (0.60f, 0.40f), (0.42f, 0.58f), (0.58f, 0.76f), (0.46f, 0.94f)];
        piece.AddChild(new Line2D
        {
            Points = [.. way.Select(at => box.Position + (box.Size * new Vector2(at.X, at.Y)))],
            Width = box.Size.X * 0.055f,
            DefaultColor = new Color(0.05f, 0.045f, 0.04f),
            JointMode = Line2D.LineJointMode.Sharp,
        });
    }

    // ------------------------------------------------------------- limb severing

    /// <summary>Detaches the severed limb from the rig and drops it into the scene.</summary>
    /// <param name="holding">What is in its hand: it goes with the limb.</param>
    private void DropLimb(Node2D? limb, Node2D? holding)
    {
        if (limb is null)
        {
            return;
        }

        if (!GoreModel.ShowsSeveredLimbs(Gore))
        {
            // What he held is no part of him: it comes down where it would have come down in the hand.
            if (holding is not null)
            {
                FallenPiece.Drop(this, holding, new Vector2(0, WeaponLength / 2 * _look.Height), Down, -70, 14);
            }

            Discard(limb);
            return;
        }

        // The severed end shows the cut, so the piece on the ground reads as a limb and not a stick.
        bool leg = limb == _legNear || limb == _legFar;
        bool open = GoreModel.ShowsOpenWounds(Gore);
        if (Art is not null && open)
        {
            limb.AddChild(Cutting(Art, new Vector2(0, leg ? 21 : -3) * _look.Height, leg ? new Vector2(2.2f, 2.2f) : new Vector2(1.45f, 2.0f)));
        }

        // It lies nearly straight, whatever the arm was doing: folded, it is a bundle of cloth.
        Node2D? joint = limb.GetNodeOrNull<Node2D>(LowerJoint);
        float bent = joint?.Rotation ?? 0;
        float held = holding?.Rotation ?? 0;
        float length = (leg ? _thigh + _shin : _upperArm + _forearm) / 2;
        FallenPiece fallen = FallenPiece.Drop(
            this, limb, new Vector2(0, length), Down, leg ? 62 : -70, 14,
            bleeds: GoreModel.ShowsBlood(Gore) ? new Vector2(0, leg ? 14 : -6) : null);
        fallen.Settle = down =>
        {
            if (joint is not null)
            {
                joint.Rotation = Mathf.LerpAngle(bent, leg ? 0.30f : -0.35f, down);
            }

            if (holding is not null)
            {
                holding.Rotation = Mathf.LerpAngle(held, 0.20f, down);
            }
        };
    }

    /// <summary>What a drop's flight looked like: which way, how far, how thick.</summary>
    private static readonly (float Turn, float Long, float Thick)[] Drops =
[(1.15f, 30, 2.6f), (1.55f, 20, 2.0f), (0.70f, 17, 2.2f), (1.95f, 13, 1.7f)];

    /// <summary>Blood from a wound: drops drawn out as they flew, thin at the wound and round at the end.</summary>
    /// <param name="down">Turns the whole of it, for a bone that does not hang straight.</param>
    private static void Splatter(Node2D bone, Vector2 wound, float down = 0)
    {
        foreach ((float turn, float far, float thick) in Drops)
        {
            Vector2[] outline = new Vector2[10];
            outline[0] = Vector2.Zero;
            for (int i = 1; i < outline.Length; i++)
            {
                float around = -1.9f + (3.8f * (i - 1) / (outline.Length - 2));
                outline[i] = new Vector2(far + (Mathf.Cos(around) * thick), Mathf.Sin(around) * thick);
            }

            bone.AddChild(new Polygon2D { Polygon = outline, Color = BloodColor, Position = wound, Rotation = turn + down, ZIndex = 3 });
        }
    }
}
