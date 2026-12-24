using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game.Bed;

/// <summary>
/// Where a stroke is edited: a real figure whose bones are the properties the clips' tracks move.
/// </summary>
/// <remarks>
/// Open <c>stroke_bench.tscn</c> in the editor, choose the animation player and a clip, and scrub: the figure follows.
/// The properties carry the names of <see cref="RigPose"/>'s fields, which is what <see cref="Strokes"/> reads the
/// saved clip by. The key called <see cref="Land"/> is the step the fight resolves the blow at; moving it changes how
/// much of the clip is played before the blow and not when the blow falls, which is
/// <see cref="Core.Combat.CombatTuning.WindupFraction"/>. Not in an exported game.
/// </remarks>
[Tool]
public sealed partial class StrokeBench : Node2D
{
    private WarriorRig? _rig;

    [Export]
    public ItemArtKind Holding { get; set; } = ItemArtKind.Katana;

    [Export]
    public float RootRotation { get; set; }

    [Export]
    public float RootOffsetX { get; set; }

    [Export]
    public float RootOffsetY { get; set; }

    [Export]
    public float HipOffsetX { get; set; }

    [Export]
    public float HipOffsetY { get; set; }

    [Export]
    public float Torso { get; set; }

    [Export]
    public float Head { get; set; }

    [Export]
    public float NearShoulder { get; set; }

    [Export]
    public float NearElbow { get; set; }

    [Export]
    public float FarShoulder { get; set; }

    [Export]
    public float FarElbow { get; set; }

    [Export]
    public float NearHip { get; set; }

    [Export]
    public float NearKnee { get; set; }

    [Export]
    public float FarHip { get; set; }

    [Export]
    public float FarKnee { get; set; }

    [Export]
    public float Weapon { get; set; }

    public override void _Ready()
    {
        _rig = new WarriorRig { Art = CutoutArt.ForSide(player: true) };
        AddChild(_rig);
        _rig.Build(new WarriorId(1), "Bench", new Color(0.30f, 0.38f, 0.60f), facing: 1);
    }

    public override void _Process(double delta)
    {
        _rig?.Carry(Holding);
        _rig?.Pose(new RigPose
        {
            Visible = true,
            RootRotation = RootRotation,
            RootOffsetX = RootOffsetX,
            RootOffsetY = RootOffsetY,
            HipOffsetX = HipOffsetX,
            HipOffsetY = HipOffsetY,
            Torso = Torso,
            Head = Head,
            NearShoulder = NearShoulder,
            NearElbow = NearElbow,
            FarShoulder = FarShoulder,
            FarElbow = FarElbow,
            NearHip = NearHip,
            NearKnee = NearKnee,
            FarHip = FarHip,
            FarKnee = FarKnee,
            Weapon = Weapon,
        });
    }

    /// <summary>The clips' method key. The bench has nothing to hit; the key is only read for its time.</summary>
    public void Land()
    {
    }
}
