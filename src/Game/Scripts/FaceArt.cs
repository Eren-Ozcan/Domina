using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// A man's own face, cut in the manner of the warrior drawings: skin in two tones, an ink contour, his hair, his
/// brow, what he has on his jaw and what the years have left on him.
/// </summary>
/// <remarks>
/// <para>
/// The drawings have one head for everybody (<c>Art/Warrior/*/head.png</c>), which is enough across a field and
/// not enough on a list, where a face is the only thing that tells one name from the next. This is the same head
/// in the same view, drawn from <see cref="WarriorLook"/> and <see cref="FaceArtTraits"/> instead.
/// </para>
/// <para>
/// The coordinates are the pixels of that head drawing, so the face can be hung on the rig's neck in its place
/// (<see cref="Wear"/>) and the man on a page has the face of the chip that opened it.
/// </para>
/// </remarks>
public static class FaceArt
{
    private static readonly Color Ink = new(0.106f, 0.090f, 0.071f);

    /// <summary>
    /// The skin's tones, lit and turned away from the light. They are one people a summer apart, so the steps are
    /// short: the second is the tone the body is drawn in.
    /// </summary>
    private static readonly (Color Lit, Color Turned)[] Skins =
    [
        (new(0.867f, 0.698f, 0.537f), new(0.690f, 0.494f, 0.365f)),
        (new(0.831f, 0.643f, 0.478f), new(0.643f, 0.443f, 0.322f)),
        (new(0.788f, 0.596f, 0.435f), new(0.600f, 0.404f, 0.290f)),
        (new(0.741f, 0.549f, 0.400f), new(0.557f, 0.369f, 0.267f)),
    ];

    /// <summary>The hair's tones: the mass of it and the light along it.</summary>
    private static readonly (Color Mass, Color Light)[] Hairs =
    [
        (new(0.106f, 0.090f, 0.075f), new(0.290f, 0.247f, 0.216f)),
        (new(0.169f, 0.118f, 0.086f), new(0.361f, 0.271f, 0.204f)),
        (new(0.400f, 0.380f, 0.353f), new(0.612f, 0.588f, 0.545f)),
    ];

    /// <summary>The dyes a headband takes: madder, indigo, moss, persimmon, plum, and cloth left as it was woven.</summary>
    private static readonly Color[] Bands =
    [
        new(0.478f, 0.263f, 0.212f),
        new(0.263f, 0.333f, 0.427f),
        new(0.353f, 0.376f, 0.263f),
        new(0.541f, 0.424f, 0.263f),
        new(0.373f, 0.302f, 0.357f),
        new(0.780f, 0.729f, 0.624f),
    ];

    /// <summary>The dye of a man's headband and of his sash (<see cref="WarriorLook.Accent"/>).</summary>
    public static Color Dye(int accent) => Bands[accent % Bands.Length];

    private static readonly (Color Lit, Color Turned) Indigo = (new(0.184f, 0.255f, 0.408f), new(0.122f, 0.165f, 0.290f));
    private static readonly (Color Lit, Color Turned) Ochre = (new(0.784f, 0.584f, 0.200f), new(0.580f, 0.400f, 0.125f));

    private static readonly Color Paper = new(0.929f, 0.894f, 0.816f);
    private static readonly Color Iron = new(0.353f, 0.337f, 0.329f);
    private static readonly Color IronTurned = new(0.239f, 0.227f, 0.247f);
    private static readonly Color Gilt = new(0.827f, 0.694f, 0.361f);

    /// <summary>What part of the drawing a chip shows: the head and the collar, and no more.</summary>
    private static readonly Rect2 ChipView = new(36, 16, 206, 206);

    /// <summary>How the size of the head drawing is measured against the rig (<c>pixels_per_unit</c>).</summary>
    private const float RigPixels = 4f;

    /// <summary>
    /// A drawn face has less hair round it than the shared head has, so at the same measure it looks the larger.
    /// </summary>
    private const float OnTheNeck = 0.92f;

    /// <summary>The side of the print that hangs on the rig.</summary>
    private const int WornSize = 260;

    private const int HandWidth = 560;
    private const int HandHeight = 166;

    /// <summary>How fine the contour of a face runs where the light falls on it.</summary>
    private const float FaceLit = 0.24f;

    /// <summary>Where the neck's joint is in the head drawing (<c>pivot</c> in <c>art.json</c>).</summary>
    private static readonly Vector2 Neck = new(123.3f, 205.15f);

    private static readonly Dictionary<(WarriorLook, bool, bool, PlateWeight, bool, int, int), ImageTexture> Printed = [];

    /// <summary>His head on a ground of his side's colour, as a chip beside a name.</summary>
    /// <param name="look">The man.</param>
    /// <param name="width">The chip's width, in the screen's pixels.</param>
    /// <param name="height">Its height, in the screen's pixels.</param>
    /// <param name="enemy">Ochre at the neck instead of indigo.</param>
    /// <param name="alive">A dead man is printed grey.</param>
    /// <param name="eyeLost">Is one eye bound?</param>
    /// <param name="helmet">What is on his head.</param>
    public static ImageTexture Chip(
        WarriorLook look,
        int width,
        int height,
        bool enemy = false,
        bool alive = true,
        bool eyeLost = false,
        PlateWeight helmet = PlateWeight.Bare)
    {
        (WarriorLook, bool, bool, PlateWeight, bool, int, int) key = (look, enemy, alive, helmet, eyeLost, width, height);
        return Printed.TryGetValue(key, out ImageTexture? known) ? known : Keep(key, ChipBlock(look, width, height, enemy, alive, eyeLost, helmet));
    }

    /// <summary>The chip of a living man, for making off the main thread; <c>null</c> when it is made already.</summary>
    internal static ItemArtJob? ChipAhead(WarriorLook look, int width, int height, bool eyeLost, PlateWeight helmet, bool enemy = false)
    {
        (WarriorLook, bool, bool, PlateWeight, bool, int, int) key = (look, enemy, true, helmet, eyeLost, width, height);
        return Printed.ContainsKey(key)
            ? null
            : new ItemArtJob(key, () => ChipBlock(look, width, height, enemy, alive: true, eyeLost, helmet), image => Keep(key, image));
    }

    private static ImageTexture Keep((WarriorLook, bool, bool, PlateWeight, bool, int, int) key, Image image)
    {
        // A few hundred faces is a long term's worth; the sheets that show one keep it themselves.
        if (Printed.Count > 400)
        {
            Printed.Clear();
        }

        return Printed[key] = ImageTexture.CreateFromImage(image);
    }

    private static Image ChipBlock(WarriorLook look, int width, int height, bool enemy, bool alive, bool eyeLost, PlateWeight helmet)
    {
        float scale = MathF.Max(width / ChipView.Size.X, height / ChipView.Size.Y);
        Vector2 middle = ChipView.GetCenter();
        ItemArtInk block = new(
            width,
            height,
            new Transform2D(0, Vector2.One * scale, 0, (new Vector2(width, height) / 2) - (middle * scale)))
        {
            LeastInk = 1.05f,
            LitInk = FaceLit,
        };

        Ground(block, enemy);
        Head(block, look, enemy ? Ochre : Indigo, eyeLost, helmet, collar: true);
        return block.Print(alive ? null : Ash);
    }

    /// <summary>The face as it hangs on the rig, with room round it and nothing behind it.</summary>
    public static ImageTexture Worn(WarriorLook look, PlateWeight helmet, bool eyeLost)
    {
        (WarriorLook, bool, bool, PlateWeight, bool, int, int) key = WornKey(look, helmet, eyeLost);
        return Printed.TryGetValue(key, out ImageTexture? known) ? known : Keep(key, WornBlock(look, helmet, eyeLost));
    }

    /// <summary>The same face, for making off the main thread; <c>null</c> when it is made already.</summary>
    internal static ItemArtJob? WornAhead(WarriorLook look, PlateWeight helmet, bool eyeLost)
    {
        (WarriorLook, bool, bool, PlateWeight, bool, int, int) key = WornKey(look, helmet, eyeLost);
        return Printed.ContainsKey(key) ? null : new ItemArtJob(key, () => WornBlock(look, helmet, eyeLost), image => Keep(key, image));
    }

    /// <summary>Told from a chip by its size below nothing. All helmets hide the same hair, so they are one key.</summary>
    private static (WarriorLook, bool, bool, PlateWeight, bool, int, int) WornKey(WarriorLook look, PlateWeight helmet, bool eyeLost) =>
        (look, false, true, helmet == PlateWeight.Bare ? PlateWeight.Bare : PlateWeight.Heavy, eyeLost, -WornSize, -WornSize);

    private static Image WornBlock(WarriorLook look, PlateWeight helmet, bool eyeLost)
    {
        ItemArtInk block = new(WornSize, WornSize, new Transform2D(0, new Vector2(6, 6))) { LitInk = FaceLit };
        Head(block, look, Indigo, eyeLost, PlateWeight.Bare, collar: false, covered: helmet != PlateWeight.Bare);
        return block.Print(mipmaps: true);
    }

    /// <summary>A weapon as it is put in a man's hand, where the rig has no drawing of it.</summary>
    /// <remarks>It is printed at the size of the widest window's largest figure and shrunk for the rest.</remarks>
    public static ImageTexture? InHand(ItemArtKind kind) => kind is ItemArtKind.None or ItemArtKind.Katana or ItemArtKind.Fists
        ? null
        : ItemArt.Print(kind, HandWidth, HandHeight, mipmaps: true);

    /// <summary>The same weapon, for making off the main thread; <c>null</c> when it is made already or never needed.</summary>
    internal static ItemArtJob? InHandAhead(ItemArtKind kind) => kind is ItemArtKind.None or ItemArtKind.Katana or ItemArtKind.Fists
        ? null
        : ItemArt.Ahead(kind, HandWidth, HandHeight, mipmaps: true);

    /// <summary>Hangs this man's face on the rig in place of the head every drawing shares.</summary>
    /// <remarks>It does nothing to a rig built without the drawings, which has a head of its own.</remarks>
    /// <param name="rig">The rig, already built.</param>
    /// <param name="look">The man.</param>
    /// <param name="helmet">What is on his head: under a helmet his hair is not drawn.</param>
    /// <param name="eyeLost">Is one eye bound?</param>
    public static void Wear(WarriorRig rig, WarriorLook look, PlateWeight helmet, bool eyeLost)
    {
        ArgumentNullException.ThrowIfNull(rig);
        if (Shared(rig, "/head.png") is not { } shared)
        {
            return;
        }

        Sprite2D face = new()
        {
            Texture = Worn(look, helmet, eyeLost),
            Centered = false,
            Offset = -Neck - new Vector2(6, 6),
            Rotation = shared.Rotation,
            Scale = shared.Scale * (look.HeadSize * OnTheNeck),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            Material = CutoutShade.Head,
        };
        PlateWeight on = helmet;
        bool bound = eyeLost;
        void Again() => face.Texture = Worn(look, on, bound);
        rig.Bared = () =>
        {
            on = PlateWeight.Bare;
            Again();
        };
        rig.BindsEye = () =>
        {
            bound = true;
            Again();
        };
        shared.AddSibling(face);
        shared.Visible = false;

        // The rig binds a lost eye with a bar of its own, drawn for the shared head.
        foreach (Node other in shared.GetParent().GetChildren())
        {
            if (eyeLost && other is Line2D bar)
            {
                bar.Visible = false;
            }
        }
    }

    /// <summary>What a kit's shape is drawn as when nobody knows the weapon's name.</summary>
    public static ItemArtKind Carried(WeaponShape shape) => shape switch
    {
        WeaponShape.LongBlade => ItemArtKind.Nodachi,
        WeaponShape.Spear => ItemArtKind.Yari,
        WeaponShape.Club => ItemArtKind.Tetsubo,
        WeaponShape.Hook => ItemArtKind.Jitte,
        WeaponShape.ShortBlade => ItemArtKind.Tanto,
        WeaponShape.Unarmed => ItemArtKind.Fists,
        _ => ItemArtKind.Katana,
    };

    /// <summary>Gives a rig built from the drawings this man's own head and the weapon he owns.</summary>
    /// <remarks>
    /// Everything that stands a man up goes through here, so the man in the yard, the man on the field, the plate
    /// on his page and the head on his card are one man. A rig without the drawings is left as it is.
    /// </remarks>
    /// <param name="rig">The rig, built, with what he has lost already gone from it.</param>
    /// <param name="look">The man.</param>
    /// <param name="helmet">What is on his head.</param>
    /// <param name="eyeLost">Is one eye bound?</param>
    /// <param name="weapon">What is in his hand.</param>
    public static void Dress(WarriorRig rig, WarriorLook look, PlateWeight helmet, bool eyeLost, ItemArtKind weapon)
    {
        ArgumentNullException.ThrowIfNull(rig);
        if (rig.Art is not null)
        {
            Wear(rig, look, helmet, eyeLost);
            rig.Carry(weapon);
        }
    }

    /// <summary>Hangs the drawing of a weapon on a joint, its grip on the joint and its head down the bone.</summary>
    /// <param name="at">A hand, or a spot on the ground.</param>
    /// <param name="art">The drawings of his side: the katana is among them.</param>
    /// <param name="kind">The weapon.</param>
    /// <param name="stature">The man's height against the locked proportions.</param>
    /// <returns>Is there a drawing of it?</returns>
    public static bool Hang(Node2D at, CutoutArt art, ItemArtKind kind, float stature)
    {
        ArgumentNullException.ThrowIfNull(at);
        ArgumentNullException.ThrowIfNull(art);

        switch (kind)
        {
            case ItemArtKind.Katana:
                HeldSword.Katana(at, stature);
                return true;
            case ItemArtKind.Tanto or ItemArtKind.PoisonedTanto:
                HeldSword.Tanto(at, stature, kind == ItemArtKind.PoisonedTanto);
                return true;
            default:
                break;
        }

        // Its length on the rig, and where along it the hand is, on the drawing's line of two hundred.
        (float length, float grip) = kind switch
        {
            ItemArtKind.Nodachi => (150f, 34f),
            ItemArtKind.Yari => (190f, 78f),
            ItemArtKind.Tetsubo => (128f, 30f),
            ItemArtKind.Jitte or ItemArtKind.Sai => (112f, 68f),
            _ => (0f, 0f),
        };
        if (length <= 0)
        {
            return false;
        }

        at.AddChild(new Sprite2D
        {
            Texture = InHand(kind),
            Centered = false,
            Offset = -ItemArt.Along(kind, HandWidth, HandHeight, grip),
            Rotation = Mathf.Pi / 2,
            Scale = Vector2.One * (length * stature / 200f / ItemArt.UnitOf(kind, HandWidth, HandHeight)),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        });
        return true;
    }

    /// <summary>One of the rig's drawings, by the end of its path.</summary>
    private static Sprite2D? Shared(Node under, string file)
    {
        foreach (Node child in under.GetChildren())
        {
            Sprite2D? here = child is Sprite2D { Texture.ResourcePath: { } path } sprite && path.EndsWith(file, StringComparison.Ordinal)
                ? sprite
                : Shared(child, file);
            if (here is not null)
            {
                return here;
            }
        }

        return null;
    }

    /// <summary>The grey a dead man is printed in: the same block, with ash for ink.</summary>
    public static Color Ash(Color colour)
    {
        float light = 0.30f + (colour.Luminance * 0.62f);
        return new Color(light, light * 0.985f, light * 0.95f, colour.A);
    }

    /// <summary>The paper behind him, with his side's colour wiped down from the top edge in steps.</summary>
    private static void Ground(ItemArtInk block, bool enemy)
    {
        Color side = enemy ? new Color(0.80f, 0.60f, 0.24f) : new Color(0.36f, 0.44f, 0.60f);
        Color paper = new(0.847f, 0.792f, 0.678f);
        block.Fill("0,0! 300,0! 300,300! 0,300!", paper);
        block.Fill("0,0! 300,0! 300,118! 0,118!", paper.Lerp(side, 0.22f));
        block.Fill("0,0! 300,0! 300,84! 0,84!", paper.Lerp(side, 0.42f));
        block.Fill("0,0! 300,0! 300,52! 0,52!", paper.Lerp(side, 0.62f));
    }

    private static void Head(
        ItemArtInk block,
        WarriorLook look,
        (Color Lit, Color Turned) cloth,
        bool eyeLost,
        PlateWeight helmet,
        bool collar,
        bool covered = false)
    {
        FaceArtTraits traits = FaceArtTraits.Of(look);
        (Color skin, Color turned) = Skins[traits.Skin];
        (Color hair, Color sheen) = Hairs[traits.Hair];
        HairStyle style = covered || helmet != PlateWeight.Bare ? HairStyle.Shaved : look.Hair;
        bool small = block.Scale < 0.42f;
        float contour = small ? 6f : 5f;

        Behind(block, style, hair, sheen, contour, small);

        if (collar)
        {
            Shoulders(block, cloth, contour);
        }

        // The neck runs down into the collar, in the shade of the jaw.
        string neck = collar
            ? "92,140 160,176 162,204! 172,236! 100,236! 96,190"
            : "94,146 166,186! 160,214! 126,192 91,173!";
        block.Shape(neck, skin, Ink, contour);
        block.Within(neck).Fill("118,140! 176,150! 176,240! 150,240! 132,196 124,168", turned).Free();

        string face = Outline(traits);
        block.Shape(face, skin, Ink, contour + 0.5f);

        block.Within(face);

        // Out of the light: the side of the jaw under the cheekbone, the socket by the nose, and under the lip.
        block.Fill("128,150! 146,130! 158,146 168,150! 163,170 172,184! 190,197 212,194! 212,216! 128,216!", turned);
        block.Fill("186,107! 210,108! 208,122! 200,114!", turned);
        block.Fill("198,155! 215,150! 212,158!", turned);
        block.Fill("196,177! 206,175! 203,181!", turned);
        if (traits.Jaw == 0 || traits.Lined)
        {
            block.Fill("160,140! 176,152 184,172! 172,166!", turned);
        }

        block.Free();

        Ear(block, skin, turned, contour);
        Cap(block, style, hair, sheen, skin, face, contour, small);
        Beard(block, look.Beard, hair, sheen, face, traits, contour, small);
        Features(block, look, traits, skin, turned, hair, eyeLost, small);

        if (look.Headband && helmet == PlateWeight.Bare && !covered)
        {
            Band(block, Dye(look.Accent), contour);
        }

        if (helmet != PlateWeight.Bare)
        {
            Kabuto(block, cloth, contour);
        }
    }

    /// <summary>The skull and the face's edge. The nose and the jaw are the man's own.</summary>
    private static string Outline(FaceArtTraits traits)
    {
        // The bridge starts low, under the brow, and the nose keeps close to the face.
        string nose = traits.Nose switch
        {
            1 => "208,115 213,126 216,141 213,151!",
            2 => "205,119 208,131 213,143 210,150!",
            3 => "206,117 210,132 216,147 212,155!",
            _ => "206,118 210,131 215,144 212,152!",
        };
        string jaw = traits.Jaw switch
        {
            0 => "204,190 200,201 188,203 168,193 148,178 136,160",
            1 => "205,190 204,202 190,206 166,201 144,187 134,164",
            _ => "206,190 206,204 192,210 164,208 140,194 131,166",
        };
        return $"204,66 209,84 210,100 209,108! {nose} 206,158 208,164 205,168! 206,174 203,180 {jaw} 112,150 88,136 78,104 84,66 112,40 154,34 188,46";
    }

    /// <summary>What hangs behind the head: the tail, the bun, the loose length.</summary>
    private static void Behind(ItemArtInk block, HairStyle style, Color hair, Color sheen, float contour, bool small)
    {
        switch (style)
        {
            case HairStyle.Loose:
                const string fall = "120,40 82,56 66,100 62,150 54,212! 72,204! 78,222! 94,206! 112,220! 128,160";
                block.Shape(fall, hair, Ink, contour);
                block.Within(fall)
                    .Stroke("84,70 74,120 70,196", sheen, 5)
                    .Stroke("98,110 90,160 90,200", sheen, 4)
                    .Free();
                break;

            case HairStyle.Bun:
                const string bun = "92,60 70,62 56,46 62,28 82,20 102,30 106,48";
                block.Shape(bun, hair, Ink, contour);
                block.Within(bun).Stroke("66,44 78,30 96,34", sheen, 5).Stroke("72,54 84,42 98,46", sheen, 4).Free();
                break;

            case HairStyle.Wild:
                const string tail =
                    "98,56! 90,22! 78,34 52,18! 58,32 26,42! 42,46 30,60 40,66 20,92! 46,86 48,112! 60,96 66,102! 70,86 84,84!";
                block.Shape(tail, hair, Ink, contour * 0.7f);
                block.Within(tail).Stroke("44,62 62,48 80,46", sheen, 6).Stroke("50,80 66,64 82,60", sheen, 5).Free();
                break;

            default:
                break;
        }

        _ = small;
    }

    private static void Shoulders(ItemArtInk block, (Color Lit, Color Turned) cloth, float contour)
    {
        const string robe = "14,260! 26,214 58,190 94,176! 126,204 160,226! 176,206! 206,222 226,260!";
        block.Shape(robe, cloth.Lit, Ink, contour + 1);
        block.Within(robe)
            .Fill("14,260! 40,222 84,212 120,240 126,262!", cloth.Turned)
            .Fill("170,214! 226,214! 226,262! 186,262!", cloth.Turned)
            .Free();

        // The white of the under-robe is the line the eye finds the neck by.
        block.Shape("92,176! 126,198 166,222! 160,236! 118,214 84,188!", Paper, Ink, contour * 0.7f);
    }

    private static void Ear(ItemArtInk block, Color skin, Color turned, float contour)
    {
        const string ear = "116,108 128,104 135,113 132,127 134,144 125,145 116,133 111,119";
        block.Shape(ear, skin, Ink, contour * 0.7f);
        block.Within(ear).Fill("119,113 128,111 129,122 125,136 118,127", turned).Stroke("118,114 126,110 130,118", Ink, 2.4f).Free();
    }

    /// <summary>The hair on the skull itself.</summary>
    private static void Cap(
        ItemArtInk block,
        HairStyle style,
        Color hair,
        Color sheen,
        Color skin,
        string face,
        float contour,
        bool small)
    {
        Color shaven = skin.Lerp(new Color(0.40f, 0.42f, 0.44f), 0.42f);
        switch (style)
        {
            case HairStyle.Shaved:
                // The scalp is shaved and not bare: the blue of the stubble says where the hair was.
                block.Within(face)
                    .Fill("204,66 172,72 158,96 152,118 140,104 120,100 108,120 106,152! 60,150! 60,20! 210,20!", shaven)
                    .Stroke("104,60 130,46 160,46", shaven.Lightened(0.22f), 7)
                    .Free();
                break;

            case HairStyle.Topknot:
                // The pate shaved from the brow back, the sides grown, and the tail laid forward over it.
                block.Within(face)
                    .Fill("206,68 170,72 150,70 100,70 80,20! 210,20!", shaven)
                    .Stroke("150,50 172,50 194,60", shaven.Lightened(0.25f), 6)
                    .Free();
                const string sides =
                    "84,58 104,58 136,70 164,72 170,84 158,92 154,112 150,130! 140,112 128,100 114,104 108,120 112,150 100,160! 82,140 74,104";
                block.Shape(sides, hair, Ink, contour * 0.6f);
                block.Within(sides).Stroke("88,84 112,76 148,82", sheen, 5).Stroke("84,110 98,96 122,90", sheen, 4).Free();
                const string knot = "74,66 66,46 80,34 106,26 140,20 158,24! 152,36 122,40 102,48 92,64";
                block.Shape(knot, hair, Ink, contour * 0.7f);
                block.Within(knot).Stroke("92,42 118,32 146,28", sheen, 5).Free();
                block.Line("84,38 94,56", Paper, small ? 9 : 7);
                break;

            case HairStyle.Bun:
                const string tied =
                    "206,72 190,42 152,26 112,30 84,48 72,88 74,118 86,142 102,158! 110,146 108,120 114,104 128,99 142,108 152,126! 156,100 166,84 186,78";
                block.Shape(tied, hair, Ink, contour * 0.6f);
                block.Within(tied)
                    .Stroke("92,54 130,48 180,58", sheen, 6)
                    .Stroke("88,74 106,66 128,65", sheen, 6).Stroke("136,62 156,64 176,72", sheen, 4).Stroke("98,84 112,78 126,78", sheen, 3)
                    .Stroke("84,96 104,84 142,86", sheen, 4)
                    .Free();
                Strands(block, small, "184,74 178,88 180,102", "172,78 164,94 163,112");
                break;

            case HairStyle.Loose:
                const string parted =
                    "208,74 196,42 158,24 112,28 80,54 66,104 66,150 96,176! 104,150 112,162! 116,140 130,152! 134,120 148,138! 152,108 160,88 178,70";
                block.Shape(parted, hair, Ink, contour * 0.6f);
                block.Within(parted)
                    .Stroke("176,44 130,46 96,78 84,130", sheen, 6)
                    .Stroke("168,60 134,66 110,96 102,132", sheen, 5)
                    .Stroke("160,76 140,88 128,120", sheen, 4)
                    .Free();
                Strands(block, small, "176,72 164,92 160,124", "188,66 200,82 203,98");
                break;

            default:
                const string wild =
                    "214,84! 226,112! 224,76 212,62 214,44! 200,50 178,24! 176,32 146,26 110,34 84,54 74,100 78,130 90,146 82,164! 98,158 98,174! 110,152 108,120 114,104 128,99 142,108 152,130! 158,104 168,84 172,126! 178,92 190,72 206,78";
                block.Shape(wild, hair, Ink, contour * 0.6f);
                block.Within(wild)
                    .Stroke("116,46 150,42 196,58", sheen, 6)
                    .Stroke("94,66 112,60 132,60", sheen, 6).Stroke("140,54 162,56 182,68", sheen, 5).Stroke("150,66 160,68 170,76", sheen, 3)
                    .Stroke("86,92 104,80 146,82", sheen, 5)
                    .Free();
                break;
        }
    }

    /// <summary>The hairs that have come loose over the temple.</summary>
    private static void Strands(ItemArtInk block, bool small, params string[] lines)
    {
        foreach (string line in small ? [] : lines)
        {
            block.Stroke(line, Ink, 3.4f, 0.9f, 0.1f);
        }
    }

    private static void Beard(
        ItemArtInk block,
        BeardStyle beard,
        Color hair,
        Color sheen,
        string face,
        FaceArtTraits traits,
        float contour,
        bool small)
    {
        int drop = traits.Jaw * 5;
        switch (beard)
        {
            case BeardStyle.Moustache:
                block.Stroke("209,159 198,160 188,167 184,180", hair, small ? 10 : 7, 0.6f, 0.12f);
                break;

            case BeardStyle.Stubble:
                string chin = $"194,184 203,181 208,188 {207 + traits.Jaw},{202 + drop} {198},{222 + drop}! {188},{208 + drop} 184,196";
                block.Shape(chin, hair, Ink, contour * 0.5f);
                block.Within(chin).Stroke($"200,184 204,{200 + drop} 200,{214 + drop}", sheen, 4).Free();
                block.Stroke("208,159 200,160 190,166", hair, small ? 8 : 5.5f, 0.6f, 0.15f);
                break;

            case BeardStyle.Full:
                string full =
                    $"150,122! 158,146 172,160 186,168 196,161 209,158 207,163! 197,167 193,176 201,181 208,182 "
                    + $"210,{202 + drop} 204,{222 + drop}! 197,{212 + drop} 190,{226 + drop}! 180,{212 + drop} 168,{218 + drop}! 150,{202 + drop} 136,184 134,156 140,136";
                block.Shape(full, hair, Ink, contour * 0.5f);
                block.Within(full)
                    .Stroke("150,146 160,172 178,194", sheen, 6)
                    .Stroke("166,164 180,182 192,204", sheen, 5)
                    .Free();
                break;

            default:
                break;
        }

        _ = face;
    }

    private static void Features(
        ItemArtInk block,
        WarriorLook look,
        FaceArtTraits traits,
        Color skin,
        Color turned,
        Color hair,
        bool eyeLost,
        bool small)
    {
        // The wing of the nose and the mouth: closed, and level or a little down at the corner.
        block.Stroke("203,143 199,149 203,154", Ink, small ? 4.5f : 3.2f, 0.3f, 0.5f);
        block.Stroke("206,168 199,168 191,171", Ink, small ? 5 : 2.8f, 0.8f, 0.15f);

        if (!small)
        {
            block.Stroke("197,155 190,163 188,172", turned.Darkened(0.18f), 2.4f);
            if (traits.Lined)
            {
                block.Stroke("168,125 175,130 183,131", turned.Darkened(0.3f), 2.6f);
                block.Stroke("168,119 162,116 157,117", turned.Darkened(0.3f), 2.2f);
                block.Stroke("184,86 195,84 205,87", turned.Darkened(0.1f), 2.4f);
                block.Stroke("174,150 180,160 180,172", turned.Darkened(0.3f), 2.4f);
            }
        }

        if (eyeLost)
        {
            // A cloth tied over it, and the cord of it round the head.
            block.Line("210,102 170,94 92,88", Ink, 5);
            block.Shape("177,103 205,103 207,116 197,128 181,121", new Color(0.18f, 0.15f, 0.13f), Ink, 4);
        }
        else
        {
            // A long narrow eye: the lid's heavy line over it, a sliver of white, and the iris half under the lid.
            string white = traits.Eye switch
            {
                0 => "183,120 191,117 200,119 196,121.5 188,122",
                1 => "182,120 190,116 201,119 197,122 187,123",
                _ => "183,121 191,118 200,120 196,122.5 188,123",
            };
            string lid = traits.Eye switch
            {
                0 => "176,121 188,115 203,118",
                1 => "176,121 188,114 203,118",
                _ => "177,118 189,115 203,120",
            };
            if (small)
            {
                block.Fill("181,121 190,118 201,120 197,127 186,127", new Color(0.886f, 0.839f, 0.745f));
                block.Dot(195, 122, 4.6f, Ink).Stroke(lid, Ink, 8, 0.5f, 0.5f);
            }
            else
            {
                block.Fill(white, new Color(0.914f, 0.871f, 0.780f));
                block.Within(white).Dot(195, 119.5f, 3.4f, Ink).Free();
                block.Stroke(lid, Ink, 6, 0.25f, 0.45f);
                block.Stroke("184,125 191,126 198,124", turned.Darkened(0.35f), 1.8f);
                if (traits.Eye == 2)
                {
                    block.Stroke("179,113 190,110 203,114", turned.Darkened(0.3f), 2.2f);
                }
            }
        }

        (string brow, float weight) = traits.Brow switch
        {
            1 => ("172,99 190,103 208,111", 6.5f),
            2 => ("172,107 186,99 207,105", 5.5f),
            3 => ("169,102 188,100 209,108", 9f),
            _ => ("172,103 190,102 208,107", 5f),
        };
        if (!eyeLost)
        {
            block.Stroke(brow, hair.Lerp(Ink, 0.45f), small ? weight + 3 : weight, 0.25f, 0.75f);
        }

        if (look.Scar)
        {
            // Old, and healed pale: blood is the only red in the game, and this is not it.
            Color healed = skin.Lerp(Paper, 0.62f);
            block.Stroke("164,124 176,142 186,166", turned.Darkened(0.35f), small ? 9 : 6, 0.6f, 0.4f);
            block.Stroke("165,124 177,142 186,164", healed, small ? 5 : 3, 0.6f, 0.4f);
        }
    }

    private static void Band(ItemArtInk block, Color dye, float contour)
    {
        const string cloth = "212,80 214,96! 186,88 140,84 100,92 76,104! 76,88! 104,76 144,68 186,72";
        block.Shape("80,92! 60,104 48,126! 64,122 74,132! 84,106!", dye.Darkened(0.25f), Ink, contour * 0.7f);
        block.Shape(cloth, dye, Ink, contour * 0.8f);
        block.Within(cloth).Fill("76,110! 76,98! 110,86 160,80 214,90! 214,100!", dye.Darkened(0.22f)).Free();
    }

    /// <summary>The smith's helmet: the bowl with its ribs, the neck guard in lames, and the gilt horns.</summary>
    private static void Kabuto(ItemArtInk block, (Color Lit, Color Turned) cloth, float contour)
    {
        const string guard = "92,96! 132,112! 126,150! 110,176 70,172! 44,150! 62,120";
        block.Shape(guard, Iron, Ink, contour);
        block.Within(guard)
            .Fill("40,150! 80,120! 130,150! 110,180! 40,180!", IronTurned)
            .Line("66,118 126,130", Ink, 4)
            .Line("56,136 126,146", Ink, 4)
            .Line("48,152 122,162", cloth.Lit.Lightened(0.15f), 5)
            .Free();

        const string bowl = "216,92! 214,70 196,44 160,26 122,28 92,48 80,82 82,104! 130,96 176,92";
        block.Shape(bowl, Iron, Ink, contour);
        block.Within(bowl)
            .Fill("80,110! 78,60! 100,56 112,80 118,100!", IronTurned)
            .Fill("150,30 176,38 192,54 176,52", Iron.Lightened(0.28f))
            .Line("150,28 132,60 128,98", Ink, 3.5f)
            .Line("152,28 164,60 168,94", Ink, 3.5f)
            .Line("154,28 190,56 204,92", Ink, 3.5f)
            .Free();
        block.Shape("224,100! 218,84! 174,88 128,94 130,104! 176,99", IronTurned, Ink, contour * 0.8f);
        block.Shape("196,74! 208,68! 232,44 238,16! 218,34 200,56", Gilt, Ink, contour * 0.8f);
        block.Shape("184,72! 196,70! 206,44 200,12! 188,36 180,56", Gilt.Darkened(0.18f), Ink, contour * 0.8f);
        block.Dot(200, 74, 8, Ink).Dot(200, 74, 5, Gilt);
    }
}
