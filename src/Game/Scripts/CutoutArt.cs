using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The warrior's drawings, cut into the rig's parts: the bare man, and over him one drawing for each
/// step of armour a region can wear.
/// </summary>
/// <remarks>
/// <para>
/// The parts are flat drawings rendered out of Blender (docs/GDD.md §12: flat colour, two-tone shading,
/// an ink outline, no baked light), one set per side's cloth colour. <c>art.json</c> beside them says,
/// for each part, where its joint sits in the picture and which way its bone runs. The drawing does not
/// have to be made in the rig's rest pose: hanging it turns the picture until its bone lies along the
/// rig's, so an arm drawn hanging slightly forward still bends at the right elbow.
/// </para>
/// <para>
/// Nothing here changes the rig's skeleton or the part list the animations run on; a part is a sprite
/// hung on a bone the stand-in figure already had.
/// </para>
/// </remarks>
public sealed class CutoutArt
{
    private const string Root = "res://Art/Warrior";

    private static readonly Lazy<CutoutArt?> Player = new(() => Default("indigo"));
    private static readonly Lazy<CutoutArt?> Enemy = new(() => Default("ochre"));

    private readonly string _team;
    private readonly float _pixelsPerUnit;
    private readonly Dictionary<string, (Vector2 Pivot, Vector2 Bone)> _parts = [];

    /// <summary>The flat tone of his side's cloth, for what is laid over the drawings.</summary>
    public Color Cloth => _team == "ochre" ? new Color(0.80f, 0.60f, 0.20f) : new Color(0.205f, 0.28f, 0.47f);

    private CutoutArt(string team, float pixelsPerUnit)
    {
        _team = team;
        _pixelsPerUnit = pixelsPerUnit;
    }

    /// <summary>The drawings one side's men wear in the game: indigo for the player, ochre for the enemy.</summary>
    /// <remarks>
    /// The one place that decides whether a man is drawn or built in code, so the arena, the yard and the
    /// portraits cannot disagree. <c>-- --stand-in</c> on the command line turns the drawings off everywhere.
    /// </remarks>
    /// <returns><c>null</c> when the stand-in figure is to be drawn instead.</returns>
    public static CutoutArt? ForSide(bool player) => (player ? Player : Enemy).Value;

    private static CutoutArt? Default(string team) =>
        ArenaArguments.Parse(OS.GetCmdlineUserArgs()).StandIn ? null : Load(team);

    /// <summary>Loads the drawings in one side's cloth.</summary>
    /// <param name="team"><c>indigo</c> for the player's side, <c>ochre</c> for the enemy (GDD §12).</param>
    /// <returns>The drawings, or <c>null</c> when they are missing from this build.</returns>
    public static CutoutArt? Load(string team)
    {
        // Asking first keeps the log clean in a build that left the drawings out.
        if (!ResourceLoader.Exists($"{Root}/art.json")
            || GD.Load<Json>($"{Root}/art.json")?.Data.AsGodotDictionary() is not { } data)
        {
            return null;
        }

        var art = new CutoutArt(team, (float)data["pixels_per_unit"].AsDouble());
        foreach ((Variant key, Variant value) in data["parts"].AsGodotDictionary())
        {
            Godot.Collections.Dictionary part = value.AsGodotDictionary();
            float[] pivot = part["pivot"].AsFloat32Array();
            float[] bone = part["bone"].AsFloat32Array();
            art._parts[key.AsString()] = (new Vector2(pivot[0], pivot[1]), new Vector2(bone[0], bone[1]));
        }

        return art;
    }

    /// <summary>The name of the drawing worn over a part at one step of armour.</summary>
    /// <remarks>
    /// <c>torso_cloth</c> is the keikogi, <c>torso_plate</c> the boards hung on cord, <c>torso_heavy</c>
    /// the smith's iron (docs/GDD.md §12). A bare region, or a step a part has no drawing for, names
    /// nothing and <see cref="Hang"/> hangs nothing.
    /// </remarks>
    public static string Worn(string part, PlateWeight step) => step switch
    {
        PlateWeight.Cloth => $"{part}_cloth",
        PlateWeight.Plate => $"{part}_plate",
        PlateWeight.Heavy => $"{part}_heavy",
        _ => string.Empty,
    };

    /// <summary>
    /// Hangs one part on a bone.
    /// </summary>
    /// <param name="bone">The joint the part turns about.</param>
    /// <param name="part">The part's name in <c>art.json</c>.</param>
    /// <param name="rigBone">Which way the rig's bone runs from the joint, in the joint's coordinates.</param>
    /// <param name="stature">The man's height against the locked proportions.</param>
    /// <param name="at">Where on the joint the part's own pivot goes; the joint itself if left out.</param>
    /// <param name="girth">
    /// How heavily he is built: the part is that much wider across its bone. Left at 1 for what does not grow with
    /// the man, his head, his hands and feet and his weapon.
    /// </param>
    /// <returns>The sprite, or <c>null</c> when the slice has no such part.</returns>
    public Sprite2D? Hang(Node2D bone, string part, Vector2 rigBone, float stature, Vector2? at = null, float girth = 1)
    {
        ArgumentNullException.ThrowIfNull(bone);

        if (part.Length == 0
            || !_parts.TryGetValue(part, out (Vector2 Pivot, Vector2 Bone) spec)
            || GD.Load<Texture2D>($"{Root}/{_team}/{part}.png") is not { } texture)
        {
            return null;
        }

        var sprite = new Sprite2D
        {
            Texture = texture,
            Centered = false,
            Offset = -spec.Pivot,
            Position = at ?? Vector2.Zero,
            Rotation = rigBone.Angle() - spec.Bone.Angle(),
            Scale = new Vector2(girth, 1) * (stature / _pixelsPerUnit),

            // Drawn at a quarter of their size: without mipmaps the ink outline shimmers as a limb turns.
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };

        // A blade is thinner than its contour would be, and a cut is not cloth.
        if (part is not ("weapon" or "cut_end"))
        {
            sprite.Material = CutoutShade.Body;
            CutoutShade.Tie(sprite, part);
        }

        bone.AddChild(sprite);
        return sprite;
    }
}
