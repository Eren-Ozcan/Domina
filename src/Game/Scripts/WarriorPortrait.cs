using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>How much of the man a plate shows.</summary>
/// <remarks>
/// One plate class serves the whole game, and what changes from screen to screen is the crop, not the
/// drawing: his own page has room for the whole man, a line in a list has room for a head. Cropping
/// rather than shrinking is what keeps a 26-pixel chip readable — a whole figure at that size is a smudge.
/// </remarks>
public enum PortraitCrop
{
    /// <summary>Head to foot.</summary>
    Full,

    /// <summary>Head to hip — the man behind a counter.</summary>
    Bust,

    /// <summary>The head alone, for a chip beside a name in a list.</summary>
    Head,
}

/// <summary>
/// The man himself, printed on his own page: the arena's rig, standing still on a plate of paper.
/// </summary>
/// <remarks>
/// <para>
/// The reference game's gladiator panel carries a full-body portrait beside the numbers, and ours
/// printed the numbers with nothing to look at (docs/REFERENCE-DOMINA-UI.md §3). The figure here is
/// not a second drawing of the man: it is <see cref="WarriorRig"/>, the same body the arena fights
/// with, posed once through <see cref="WarriorRig.Stand"/>. When the art on the bones changes, the
/// portrait changes with the fight and cannot drift from it.
/// </para>
/// <para>
/// The man it prints is <b>this</b> man: the rig reads his <see cref="WarriorLook"/> off his id and
/// name, so his stature, his hair, his beard and his sash are the ones the arena gives him. A page of
/// six warriors is six different figures, and the one the player sent out is the one he watches fight.
/// </para>
/// <para>
/// A body plate hangs the cutout drawings as the arena does, with the man's own face on the neck and his own
/// weapon in his hand. A <see cref="PortraitCrop.Head"/> chip is that face alone, printed at the chip's own size
/// (<see cref="FaceArt"/>): a chip is there to tell one name in a list from the next.
/// </para>
/// <para>
/// It is a <b>portrait, not an animation</b>. Nothing here runs per frame: the rig is built, posed at
/// the clock's zero and left alone, so a sheet open on the yard costs no processing. What the man has
/// lost is already gone from the body — an arm off, a leg off, a bar over a blinded eye — because the
/// limbs line in the panel says the same thing in words and the two must agree.
/// </para>
/// </remarks>
public sealed partial class WarriorPortrait : PanelContainer
{
    /// <summary>The paper left under the feet and over the head, so the figure is not cropped.</summary>
    private const float Margin = 14f;

    private static readonly Color LivingTint = new(0.30f, 0.34f, 0.46f);
    private static readonly Color DeadTint = new(0.52f, 0.50f, 0.46f);

    /// <summary>The paper of a plate, and what each side's ground is wiped with.</summary>
    private static readonly Color PlatePaper = new(0.847f, 0.792f, 0.678f);
    private static readonly Color OursWash = new(0.36f, 0.44f, 0.60f);
    private static readonly Color TheirsWash = new(0.80f, 0.60f, 0.24f);
    private static readonly Color AshWash = new(0.55f, 0.53f, 0.50f);

    /// <summary>
    /// Standing with the weapon at rest. The fight's waiting pose holds it out in front of him, and a plate is
    /// taller than it is wide: what he carries was the part of the drawing that was cut off.
    /// </summary>
    private static readonly RigPose AtRest = new()
    {
        Visible = true,
        Torso = -0.02f,
        NearShoulder = -0.22f,
        NearElbow = -0.62f,
        FarShoulder = 0.16f,
        FarElbow = -0.34f,
        NearHip = -0.10f,
        NearKnee = 0.06f,
        FarHip = 0.14f,
        FarKnee = 0.04f,
    };

    private readonly PortraitCrop _crop;
    private readonly float _margin;
    private readonly Color _ink;
    private readonly bool _enemy;
    private readonly bool _framed;
    private readonly bool _ground;
    private readonly Control _stage;
    private WarriorRig? _rig;
    private ImageTexture? _print;
    private (WarriorLook Look, bool Alive, bool EyeLost, PlateWeight Helmet)? _face;
    private bool _alive = true;

    /// <summary>How far ahead of his feet the point of what he carries is, and how broad he is, for a full-length plate.</summary>
    private (float Ahead, float Girth) _reach;

    /// <summary>
    /// Builds the plate. It is done in the constructor and not in <c>_Ready</c> because a page lays
    /// its panels out before it is in the tree, and the man is printed on the plate as it is built.
    /// </summary>
    /// <param name="crop">How much of him this plate has room for.</param>
    /// <param name="size">The plate's own size in pixels.</param>
    /// <param name="framed">Has the plate an edge of its own, or does it sit bare on the page?</param>
    /// <param name="ink">
    /// The colour the stand-in figure is drawn in when the drawings are missing. The default is the ink a paper
    /// sheet takes; a plate laid on the night (the gateway, the hut) passes a pale one.
    /// </param>
    /// <param name="enemy">Is he one of theirs? His drawing is in ochre cloth instead of indigo.</param>
    /// <param name="ground">
    /// Does the plate print the ground behind him? A man standing in a scene the screen has drawn does not bring
    /// his own.
    /// </param>
    public WarriorPortrait(
        PortraitCrop crop = PortraitCrop.Full,
        Vector2? size = null,
        bool framed = true,
        Color? ink = null,
        bool enemy = false,
        bool ground = true)
    {
        _crop = crop;
        _margin = crop == PortraitCrop.Full ? Margin : 4f;
        _ink = ink ?? LivingTint;
        _enemy = enemy;
        _framed = framed;
        _ground = ground;

        CustomMinimumSize = size ?? Default(crop);
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;

        // The plate paints its own ground, so the panel under it paints nothing.
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty());

        // The figure is drawn in scene coordinates and the plate is a control, so a stage that clips
        // is what keeps a raised sword or a thrown limb inside the panel rather than over the sheet.
        _stage = new Control { ClipContents = true, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        _stage.Resized += Place;
        AddChild(_stage);
    }

    /// <inheritdoc/>
    public override void _EnterTree() => GetViewport().SizeChanged += QueueRedraw;

    /// <inheritdoc/>
    public override void _ExitTree() => GetViewport().SizeChanged -= QueueRedraw;

    /// <inheritdoc/>
    public override void _Draw()
    {
        Rect2 plate = new(Vector2.Zero, Size);
        if (_crop == PortraitCrop.Head)
        {
            if (_face is not { } face)
            {
                return;
            }

            Vector2I pixels = ItemArtIcon.PixelsOf(this, Size);
            _print = FaceArt.Chip(face.Look, pixels.X, pixels.Y, _enemy, face.Alive, face.EyeLost, face.Helmet);
            DrawTextureRect(_print, plate, tile: false);
        }
        else if (_ground)
        {
            Ground(plate);
        }

        if (_framed)
        {
            DrawRect(plate, UiKit.Edge, filled: false, width: 1);
        }
    }

    /// <summary>
    /// What he stands in front of: his side's colour wiped down from the top in steps, and the ground, with the
    /// hard shadow every piece of paper in the game casts.
    /// </summary>
    private void Ground(Rect2 plate)
    {
        Color wash = !_alive ? AshWash : _enemy ? TheirsWash : OursWash;
        DrawRect(plate, PlatePaper);
        (float Depth, float Weight)[] steps = [(0.60f, 0.10f), (0.46f, 0.22f), (0.32f, 0.36f), (0.17f, 0.52f)];
        foreach ((float depth, float weight) in steps)
        {
            DrawRect(new Rect2(0, 0, Size.X, MathF.Round(Size.Y * depth)), PlatePaper.Lerp(wash, weight));
        }

        if (_crop != PortraitCrop.Full)
        {
            return;
        }

        float floor = MathF.Round(Size.Y - _margin - (Size.Y * 0.055f));
        Color earth = PlatePaper.Lerp(UiKit.Heading, 0.42f);
        DrawRect(new Rect2(0, floor, Size.X, Size.Y - floor), earth);
        DrawRect(new Rect2(0, floor, Size.X, 2), new Color(UiKit.Ink, 0.75f));
        if (_rig is null)
        {
            return;
        }

        float foot = Size.Y - _margin;
        float width = Size.X * 0.30f;
        float x = _rig.Position.X;
        DrawColoredPolygon(
            [
                new Vector2(x - (width * 0.55f), foot - 3), new Vector2(x + (width * 0.45f), foot - 5),
                new Vector2(x + width, foot + 3), new Vector2(x + (width * 0.2f), foot + 6), new Vector2(x - (width * 0.5f), foot + 3),
            ],
            new Color(UiKit.Ink, 0.34f));
    }

    /// <summary>Prints this man. Called every time the page changes the man it is showing.</summary>
    /// <param name="row">The row the page is printing — his losses and whether he is alive.</param>
    public void Print(RosterRow row) =>
        Print(row.Id, row.Face ?? row.Name ?? string.Empty, row.Lost, row.IsAlive, row.Kit, row.WeaponName);

    /// <summary>Prints a man a screen knows by hand — an arrival at the gate, a name on the market's board.</summary>
    /// <param name="id">His id; the look is derived from it, so it must be the id he will keep.</param>
    /// <param name="name">The name his face is drawn from: the one he came with, if he has another now.</param>
    /// <param name="lost">What he has already lost.</param>
    /// <param name="alive">Is he alive? A dead man is printed in ash.</param>
    /// <param name="kit">
    /// What he wears and carries. A screen that knows only a name passes nothing and gets the bare
    /// figure — which is the honest drawing of a man nobody has equipped yet.
    /// </param>
    /// <param name="weapon">
    /// The name of what he carries, when the screen has it: the kit knows a hooked bar and not which of the two.
    /// </param>
    public void Print(
        WarriorId id,
        string name,
        BodyPartSet lost = default,
        bool alive = true,
        WarriorKit? kit = null,
        string? weapon = null)
    {
        Clear();

        WarriorLook look = WarriorLook.Of(id, name);
        WarriorKit worn = kit ?? WarriorKit.Default;
        bool eyeLost = lost.HasFlag(BodyPartSet.Eye);
        _alive = alive;
        _face = (look, alive, eyeLost, worn.Head);
        QueueRedraw();
        if (_crop == PortraitCrop.Head)
        {
            return;
        }

        _rig = new WarriorRig { Art = CutoutArt.ForSide(!_enemy) };
        _stage.AddChild(_rig);
        _rig.Build(id, name ?? string.Empty, alive ? _ink : DeadTint, facing: 1f, kit);
        _rig.Stand(lost);

        ItemArtKind held = weapon is null ? FaceArt.Carried(worn.Weapon) : ItemArtKinds.OfWeapon(weapon);
        FaceArt.Dress(_rig, look, worn.Head, eyeLost, held);

        // A haft stands beside him with its head up; a blade is carried low, clear of the ground.
        bool upright = worn.Weapon is WeaponShape.Spear or WeaponShape.Club or WeaponShape.LongBlade;
        float hand = AtRest.Torso + AtRest.NearShoulder + AtRest.NearElbow;
        RigPose stands = AtRest with { Weapon = (upright ? -Mathf.Pi + 0.06f : -0.66f) - hand };
        _rig.Pose(stands);

        // Without the hand that held it there is no weapon to make room for.
        bool offHand = lost.HasFlag(BodyPartSet.SwordArm);
        bool empty = (offHand && lost.HasFlag(BodyPartSet.OffArm))
            || (lost.HasFlag(BodyPartSet.SwordArm) || lost.HasFlag(BodyPartSet.OffArm)) && ItemArtKinds.TakesBothHands(held);
        _reach = (PlateFraming.Ahead(stands, empty ? ItemArtKind.Fists : held, look.Height, offHand), look.Girth);

        // A dead man is not drawn lying down: the page is a record, and the record is of the man who
        // stood there. He is printed in the ash the rest of the sheet greys the dead with instead.
        _rig.Modulate = Colors.White;
        _rig.Material = alive ? null : Ash.Value;
        if (!alive)
        {
            Inherit(_rig);
        }

        Place();
    }

    /// <summary>Empties the plate — the roster has nobody to show.</summary>
    public void Clear()
    {
        _face = null;
        QueueRedraw();
        if (_rig is null)
        {
            return;
        }

        _stage.RemoveChild(_rig);
        _rig.QueueFree();
        _rig = null;
    }

    /// <summary>The grey the dead are printed in, laid over the drawings: the same sum as <see cref="FaceArt.Ash"/>.</summary>
    private static readonly Lazy<ShaderMaterial> Ash = new(() => new ShaderMaterial
    {
        Shader = new Shader
        {
            Code = "shader_type canvas_item; void fragment() { vec4 c = COLOR;"
                + " float l = 0.30 + dot(c.rgb, vec3(0.2126, 0.7152, 0.0722)) * 0.62;"
                + " COLOR = vec4(l, l * 0.985, l * 0.95, c.a); }",
        },
    });

    private static void Inherit(Node under)
    {
        foreach (Node child in under.GetChildren())
        {
            if (child is CanvasItem drawn)
            {
                drawn.UseParentMaterial = true;
            }

            Inherit(child);
        }
    }

    /// <summary>The plate size a crop is worth when the screen does not ask for one of its own.</summary>
    private static Vector2 Default(PortraitCrop crop) => crop switch
    {
        PortraitCrop.Head => new Vector2(34, 34),
        PortraitCrop.Bust => new Vector2(96, 104),
        _ => new Vector2(168, 232),
    };

    /// <summary>Stands the figure on the plate, scaled so the crop's band fills the paper.</summary>
    /// <remarks>
    /// The rig's root is at foot level, so a crop is not a second drawing: the band wanted is measured
    /// off <see cref="WarriorRig.StandingHeight"/> and <see cref="WarriorRig.HipLine"/>, the root is
    /// pushed below the plate by whatever is being cut off, and the stage's clipping does the cutting.
    /// </remarks>
    private void Place()
    {
        if (_rig is null)
        {
            return;
        }

        Vector2 size = _stage.Size;
        if (size.Y <= 0)
        {
            return;
        }

        float standing = _rig.StandingHeight;
        float hip = _rig.HipLine;

        // band: what must fit on the paper. below: what is cut off under it.
        (float band, float below) = _crop switch
        {
            PortraitCrop.Bust => (standing - hip, hip),
            _ => (standing, 0f),
        };

        float scale = Mathf.Min((size.Y - (_margin * 2)) / Mathf.Max(band, 1f), 1.4f);
        if (_crop == PortraitCrop.Full)
        {
            // A tall narrow plate leaves sky over him rather than cutting the weapon off at the edge.
            scale = Mathf.Min(scale, size.X * 1.72f / Mathf.Max(band, 1f));
        }

        // He faces right with the weapon on that side, so he stands a little to the left of the middle, and further
        // when the point would be over the edge.
        float stand = size.X * 0.47f;
        if (_crop == PortraitCrop.Full)
        {
            (stand, scale) = PlateFraming.Place(size.X, scale, _reach.Ahead, _reach.Girth);
        }

        _rig.Position = new Vector2(stand, size.Y - _margin + (below * scale));
        QueueRedraw();

        // The root's own scale carries the facing (-1 on the far side), so the fit multiplies it
        // rather than replacing it — assigning the scale outright would turn the man around.
        _rig.Scale = new Vector2(scale * Mathf.Sign(_rig.Scale.X), scale);
    }
}
