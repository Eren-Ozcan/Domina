using Domina.Core.Combat;
using Domina.Presentation;
using Godot;
using static Domina.Game.Scenery;

namespace Domina.Game;

/// <summary>
/// The printed ground the fight is watched on.
/// </summary>
/// <remarks>
/// <para>
/// It is cut with the yard's own knives (<see cref="Scenery"/>), back to front: sky, hills, trees, the rope, the
/// dirt. <b>Nothing here is read by the simulation</b> — the ground is drawn from <see cref="ArenaLayout"/>, the
/// same record the choreography stands the men on, so the paper and the men cannot drift apart.
/// </para>
/// <para>
/// The men have to be read first. Behind them everything is held to the middle of the scale and to little colour:
/// their ink contour is darker than any of it, their cloth is stronger than any of it, and the darkest and the
/// brightest things of the field stand at its two ends, out of their way.
/// </para>
/// <para>
/// A fight on a field of its own (docs/GDD.md §4, "Field features") is drawn on that field: the ground is laid
/// here, and what stands among the men or hangs over them comes from <see cref="Among"/>. The places and the
/// sizes are read off <see cref="CombatTuning"/>, so the plank a man stands on is the strip he is held to and the
/// boards stand where the arrows stop.
/// </para>
/// </remarks>
public static class ArenaArt
{
    /// <summary>How far apart the posts of the rope stand.</summary>
    private const float PostPace = 240f;

    /// <summary>How high the torches stand over the ground they are planted in.</summary>
    private const float TorchHeight = 240f;

    /// <summary>The draw order of what stands at a ground line; the men are ordered by the same rule.</summary>
    private static int At(ArenaLayout layout, float y) =>
        -(int)(layout.FrontGroundY - y) * ArenaChoreography.DepthStep;

    /// <summary>Where a depth of the arena lies on the paper.</summary>
    private static float LineOf(ArenaLayout layout, double depth) =>
        layout.Project(new ArenaPoint(0, depth)).Y;

    /// <summary>
    /// What a field has standing among the men, or hanging in the air between them and the eye.
    /// </summary>
    /// <remarks>
    /// Nothing here may hide a man: the veils are thin and the boards are no wider than a man's shoulders. The
    /// names and the health bars are drawn over all of it.
    /// </remarks>
    public static IReadOnlyList<(SceneryBlock Block, int Order)> Among(
        ArenaLayout layout,
        FieldFeature field,
        CombatTuning tuning,
        float height = 1080f,
        float beyond = 0f)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(tuning);

        return field switch
        {
            FieldFeature.Fog => Fog(layout, tuning, beyond),
            FieldFeature.Night =>
            [
                // The dark is in the ground and the sky; over the men it is only a breath, or they would be the
                // first thing it took.
                (new SceneryBlock().Box(
                    new Color(SceneryInk.SkyHigh, 0.3f * (1f - (float)tuning.NightAccuracy)),
                    -beyond, 0, layout.Width + (2 * beyond), height), ArenaChoreography.DepthStep),
            ],
            FieldFeature.Tate => Boards(layout, tuning),
            _ => [],
        };
    }

    /// <summary>
    /// Fog: pale banks lying across the field, one behind another. The far men stand behind more of them, and the
    /// hills are gone.
    /// </summary>
    private static List<(SceneryBlock, int)> Fog(ArenaLayout layout, CombatTuning tuning, float beyond)
    {
        List<(SceneryBlock, int)> banks = [];
        float back = layout.BackGroundY;
        float span = layout.FrontGroundY - back;
        float thick = 1f - (float)tuning.FogSight;
        const int Banks = 5;

        for (int i = 0; i < Banks; i++)
        {
            float line = back + (span * i / (Banks - 1));
            SceneryBlock block = new();

            // Each bank is three coats, so its top goes out in steps instead of in one edge.
            for (int coat = 0; coat < 3; coat++)
            {
                float share = thick * (i == 0 ? 0.24f : 0.05f);
                block.Fill(new Color(SceneryInk.Fog, share), Bank(-beyond, layout.Width + beyond, line - 190 + (coat * 62), line + 26, (i * 7) + coat));
            }

            for (int bar = 0; bar < 9; bar++)
            {
                float x = -900 + (bar * 420) + SceneryCarving.Between(140 + i, bar, -160, 160);
                MistBar(block, x, line + SceneryCarving.Between(150 + i, bar, -44, 6), SceneryCarving.Between(160 + i, bar, 260, 520), 20, SceneryInk.Fog, thick * (i == 0 ? 0.4f : 0.2f));
            }

            banks.Add((block, At(layout, line) + 1));
        }

        return banks;
    }

    /// <summary>One bank of fog: a flat foot and a slow uneven top.</summary>
    private static Vector2[] Bank(float from, float to, float high, float low, int seed)
    {
        const float Step = 60f;
        List<Vector2> points = [new(from, low)];

        for (float x = from; x <= to + Step; x += Step)
        {
            points.Add(new Vector2(x, high + (SceneryCarving.Wander(seed + 170, x / 240f) * 46f)));
        }

        points.Add(new Vector2(points[^1].X, low));
        return [.. points];
    }

    /// <summary>
    /// The tate: planted boards in a row that runs into the field, as deep as the shield covers. Each is ordered
    /// by the ground it stands on, so a man passes behind one and in front of the next.
    /// </summary>
    private static List<(SceneryBlock, int)> Boards(ArenaLayout layout, CombatTuning tuning)
    {
        const int Many = 3;
        List<(SceneryBlock, int)> row = [];
        double from = (layout.Depth - tuning.TateWidth) / 2;

        for (int i = Many - 1; i >= 0; i--)
        {
            double depth = from + (tuning.TateWidth * i / (Many - 1));
            float y = LineOf(layout, depth);
            SceneryBlock block = new();
            block.Place(new Vector2(layout.Width / 2, y), layout.ScaleAt(depth));

            // The prop behind it, the board turned a little to the eye, two battens, and the edge in the light.
            Shadow(block, -34, 8, 74, 14, 30);
            block.Cut(SceneryInk.WoodDark, 2.2f, Points(26, -70, 36, -70, 68, 5, 56, 5));
            block.Fill(SceneryInk.Wood, Points(-36, -86, 32, -96, 32, 4, -36, 10));

            for (int plank = 1; plank < 4; plank++)
            {
                float x = -36 + (plank * 17);
                float lift = plank * 2.5f;
                block.Fill(
                    plank % 2 == 0 ? SceneryInk.Wood.Lerp(SceneryInk.WoodLit, 0.35f) : SceneryInk.Wood.Lerp(SceneryInk.WoodDark, 0.3f),
                    Points(x, -86 - lift, x + 17, -88.5f - lift, x + 17, 8 - lift, x, 10 - lift));
                block.Ink(SceneryInk.Sumi, 1.5f, [new(x, -86 - lift), new(x, 10 - lift)]);
                block.Bend(SceneryInk.WoodDark, 1.2f, new(x + 7, -78), new(x + 10, -54), new(x + 6, -34));
                block.Bend(SceneryInk.WoodDark, 1.2f, new(x + 10, -40), new(x + 5, -20), new(x + 9, 0));
            }

            block.Cut(SceneryInk.WoodDark, 1.7f, Points(-36, -70, 32, -79, 32, -69, -36, -60));
            block.Cut(SceneryInk.WoodDark, 1.7f, Points(-36, -24, 32, -31, 32, -21, -36, -14));
            block.Fill(SceneryInk.WoodLit, Points(-42, -84, -36, -86, -36, 10, -42, 8));
            block.Ink(SceneryInk.Sumi, 1.5f, [new(-36, -86), new(-36, 10)]);
            block.Ink(SceneryInk.Sumi, 3f, Points(-42, -84, 26, -95, 32, -96, 32, 4, -36, 10, -42, 8), closed: true);

            // It has stopped arrows before: two have been left in it.
            foreach ((float x, float high) in ((float, float)[])[(-20, -50 + (i * 6)), (8, -44 - (i * 5))])
            {
                block.Ink(SceneryInk.Sumi, 3.4f, [new(x, high), new(x - 34, high - 11)]);
                block.Ink(SceneryInk.StrawLit, 1.4f, [new(x, high), new(x - 34, high - 11)]);
                block.Cut(SceneryInk.Plaster, 1.2f, Points(x - 26, high - 8, x - 37, high - 17, x - 42, high - 14, x - 34, high - 9, x - 40, high - 7));
            }

            Tuft(block, -40, 11, 12, SceneryInk.Pine);
            Tuft(block, 26, 7, 10, SceneryInk.Pine);
            row.Add((block.Reset(), At(layout, y)));
        }

        return row;
    }

    /// <summary>Where the torches burn: the root of each flame. On the field at night they have burnt down.</summary>
    public static IReadOnlyList<Vector2> Flames(ArenaLayout layout, FieldFeature field, CombatTuning tuning)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(tuning);

        return field == FieldFeature.Night
            ? []
            : [.. Torches(layout).Select(x => new Vector2(x + 6, TorchFoot(layout, field, tuning) - TorchHeight - 4))];
    }

    private static float[] Torches(ArenaLayout layout) => [96f, layout.Width - 132f];

    /// <summary>On the bridge the near side of the strip is water, so the torches stand on the deck itself.</summary>
    private static float TorchFoot(ArenaLayout layout, FieldFeature field, CombatTuning tuning) =>
        field == FieldFeature.Bridge ? Deck(layout, tuning).Near : layout.FrontGroundY + 8;

    /// <summary>The strip the men are held to on the bridge, with a foot's room on either side.</summary>
    private static (float Far, float Near) Deck(ArenaLayout layout, CombatTuning tuning)
    {
        const float Room = 16f;
        return (
            LineOf(layout, (layout.Depth + tuning.BridgeWidth) / 2) - Room,
            LineOf(layout, (layout.Depth - tuning.BridgeWidth) / 2) + Room);
    }

    /// <summary>The whole set for one fight, back to front.</summary>
    /// <param name="layout">The ground the choreography stands the men on.</param>
    /// <param name="field">What that ground is.</param>
    /// <param name="tuning">The numbers the fight is fought with; the field is as wide as they say.</param>
    /// <param name="height">The window's height, so the near apron reaches the bottom of it.</param>
    /// <param name="beyond">
    /// How far the night, the hills, the rope and the dirt go on past each end of the field, for a window
    /// wider than the field is. The torches stay at the field's own ends.
    /// </param>
    /// <param name="watched">Whether there is a crowd. It stands at the two ends, always the same: it is not a count.</param>
    /// <param name="lastNight">The contest's own ground: a camp curtain along the back, and lanterns over it.</param>
    public static SceneryBlock Ground(
        ArenaLayout layout,
        FieldFeature field,
        CombatTuning tuning,
        float height = 1080f,
        float beyond = 0f,
        bool watched = false,
        bool lastNight = false)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(tuning);

        // The same ground is fought on many times a term: it is carved once for each field and size.
        return SceneryBlock.Once(
            (layout, field, tuning.BridgeWidth, tuning.TateWidth, tuning.TateCover, height, beyond, watched, lastNight),
            () => Carved(layout, field, tuning, height, beyond, watched, lastNight));
    }

    private static SceneryBlock Carved(
        ArenaLayout layout, FieldFeature field, CombatTuning tuning, float height, float beyond, bool watched, bool lastNight)
    {
        SceneryBlock block = new();
        float back = layout.BackGroundY;
        float left = -beyond;
        float right = layout.Width + beyond;
        bool dark = field == FieldFeature.Night;
        bool fog = field == FieldFeature.Fog;

        // The night behind the rope, the rope and the bank in front are the same on most fields, and are carved for
        // the first of them.
        block.Lay(SceneryBlock.Once(("sky", layout, dark, fog, lastNight, beyond), () =>
        {
            SceneryBlock sky = new();
            Sky(sky, left, right, back, dark, fog, moon: !fog && !lastNight);
            return sky;
        }));

        if (lastNight)
        {
            Curtain(block, layout, left, right);
        }

        if (watched && !fog)
        {
            Onlookers(block, layout, dark);
        }

        if (field == FieldFeature.Bridge)
        {
            Bridge(block, layout, tuning, height, left, right);
        }
        else
        {
            block.Lay(SceneryBlock.Once(("rope", layout, beyond), () =>
            {
                SceneryBlock rope = new();
                Rope(rope, back, left, right);
                return rope;
            }));
            Dirt(block, layout, field, height, left, right);

            switch (field)
            {
                case FieldFeature.Mud:
                    Mud(block, layout, left, right);
                    break;
                case FieldFeature.Tate:
                    Covered(block, layout, tuning);
                    break;
            }

            block.Lay(SceneryBlock.Once(("bank", layout, dark, height, beyond), () =>
            {
                SceneryBlock bank = new();
                NearEdge(bank, layout, dark, height, left, right);
                return bank;
            }));
        }

        foreach (float x in Torches(layout))
        {
            Torch(block, x, TorchFoot(layout, field, tuning), burning: !dark);
        }

        return block;
    }

    // ── Behind the rope ──────────────────────────────────────────────────────────────────────────

    /// <summary>Dark where the cards lie, and paler down to the hills, so that a man's head is always against light.</summary>
    private static void Sky(SceneryBlock block, float left, float right, float back, bool dark, bool fog, bool moon)
    {
        Color high = dark ? SceneryInk.SkyHigh.Lerp(SceneryInk.Sumi, 0.6f) : SceneryInk.SkyHigh.Lerp(SceneryInk.Sumi, 0.25f);
        Color low = dark ? SceneryInk.HillMid : fog ? SceneryInk.Fog.Darkened(0.32f) : SceneryInk.HillFar.Darkened(0.12f);
        Color haze = dark ? SceneryInk.HillFar : fog ? SceneryInk.Fog.Darkened(0.1f) : SceneryInk.Haze;
        Bokashi(block, left, right, 0, back - 330, high, high.Lerp(low, 0.3f), 4, 109);
        Bokashi(block, left, right, back - 330, back - 150, high.Lerp(low, 0.3f), low, 6, 111);
        Bokashi(block, left, right, back - 150, back + 4, low, haze, 5, 117);

        // On the last night the lanterns hang where it would stand.
        if (moon)
        {
            SceneryYard.Moon(block, new Vector2(1655, back - 208), low);
        }

        if (fog)
        {
            // One hill is left of them, a paler wood, and the tall trees at the two ends gone to shapes.
            Hills(block, left, right, back, 132, 520, 6, low.Lerp(haze, 0.45f).Darkened(0.06f), haze, 0f);
            Color wood = haze.Darkened(0.13f);
            Hills(block, left, right, back + 2, 64, 74, 127, wood, haze, 0f);
            Cedars(block, left, 250, back + 2, 205, 58, 133, wood, wood.Lightened(0.05f));
            Cedars(block, 1680, right, back + 2, 205, 58, 137, wood, wood.Lightened(0.05f));

            for (int i = 0; i < 14; i++)
            {
                MistBar(block, left + (i * 340) + SceneryCarving.Between(119, i, -90, 90), SceneryCarving.Between(120, i, back - 230, back - 40),
                    SceneryCarving.Between(121, i, 320, 700), SceneryCarving.Between(122, i, 20, 34), SceneryInk.Fog, 0.36f);
            }

            return;
        }

        if (!dark)
        {
            for (int i = 0; i < 9; i++)
            {
                MistBar(block, -1500 + (i * 560) + SceneryCarving.Between(119, i, -120, 120), SceneryCarving.Between(120, i, back - 250, back - 150),
                    SceneryCarving.Between(121, i, 280, 620), SceneryCarving.Between(122, i, 12, 20), haze, 0.32f);
            }
        }

        Hills(block, left, right, back, 190, 620, 6, SceneryInk.HillFar.Lerp(high, dark ? 0.35f : 0f), haze, 0.5f);
        Hills(block, left, right, back, 112, 380, 19, SceneryInk.HillMid.Lerp(high, dark ? 0.4f : 0f), haze, 0.8f);

        // The wood is a low dark edge behind the men and stands up tall at the ends, where nobody fights.
        Color body = SceneryInk.HillNear.Lerp(haze, dark ? 0.1f : 0.3f);
        Hills(block, left, right, back + 2, 58, 74, 127, body, body.Lerp(haze, 0.3f), 0f);
        Color near = SceneryInk.HillNear.Darkened(0.12f);
        Cedars(block, left, 250, back + 2, 205, 58, 133, near, near.Lightened(0.13f));
        Cedars(block, 1680, right, back + 2, 205, 58, 137, near, near.Lightened(0.13f));
    }

    /// <summary>The rope along the far edge: what says the field is closed without a wall the fight would have to respect.</summary>
    private static void Rope(SceneryBlock block, float back, float left, float right)
    {
        float first = 60 - (PostPace * Mathf.Ceil((60 - left) / PostPace));

        for (float x = first; x < right; x += PostPace)
        {
            Scenery.Rope(block, new Vector2(x + 7, back - 44), new Vector2(x + PostPace + 7, back - 44), 6, 7.5f);
            Scenery.Rope(block, new Vector2(x + 7, back - 20), new Vector2(x + PostPace + 7, back - 20), 5, 6);
        }

        for (float x = first; x < right; x += PostPace)
        {
            Shadow(block, x + 1, back + 6, 13, 9, 22);
            Timber(block, x, back - 60, 14, 68, 2.4f);
            block.Cut(SceneryInk.WoodLit, 1.8f, Points(x - 2, back - 59, x + 7, back - 69, x + 16, back - 59));

            foreach (float at in (float[])[back - 47, back - 23])
            {
                block.Cut(SceneryInk.StrawLit, 1.6f, Rect(x - 3, at, 20, 8));
                block.Stroke(SceneryInk.StrawDark, 1.6f, new(x + 1, at + 8), new(x + 6, at));
                block.Stroke(SceneryInk.StrawDark, 1.6f, new(x + 8, at + 8), new(x + 13, at));
            }

            Tuft(block, x - 3, back + 10, 13, SceneryInk.Pine);
        }
    }

    /// <summary>
    /// Who has come to look: a few people at each end of the rope, in the trees' own tones and with no ink of their
    /// own. They are the same few at every fight, so nobody can count a vote in them.
    /// </summary>
    private static void Onlookers(SceneryBlock block, ArenaLayout layout, bool dark)
    {
        Color far = SceneryInk.HillNear.Lerp(SceneryInk.Haze, dark ? 0.06f : 0.2f);
        Color near = SceneryInk.HillNear.Lerp(SceneryInk.Haze, dark ? 0f : 0.07f);

        // They came by twos and threes and found their own places: the far ones first, then those at the rope.
        (float X, float Size, Stance How, Head Wears, bool Turned, bool Far)[] line =
        [
            (44, 0.76f, Stance.Folded, Head.Knot, false, true), (150, 0.80f, Stance.Staff, Head.Hat, true, true), (246, 0.72f, Stance.Folded, Head.Cloth, false, true),
            (1604, 0.78f, Stance.Folded, Head.Hat, false, true), (1742, 0.73f, Stance.Folded, Head.Knot, true, true), (1872, 0.81f, Stance.Pack, Head.Cloth, false, true),
            (4, 0.90f, Stance.Pack, Head.Cloth, false, false), (92, 0.84f, Stance.Leaning, Head.Bare, false, false), (124, 0.62f, Stance.Folded, Head.Bare, true, false),
            (212, 0.88f, Stance.Sitting, Head.Hat, false, false),
            (1668, 0.86f, Stance.Sitting, Head.Knot, true, false), (1702, 0.93f, Stance.Staff, Head.Bare, true, false),
            (1806, 0.85f, Stance.Leaning, Head.Cloth, true, false), (1916, 0.90f, Stance.Folded, Head.Hat, true, false),
        ];

        foreach ((float x, float size, Stance how, Head wears, bool turned, bool behind) in line)
        {
            block.Place(new Vector2(x, layout.BackGroundY - (behind ? 10 : 2)), size, mirrored: turned);
            Onlooker(block, how, wears, behind ? far : near);
        }

        block.Reset();
    }

    /// <summary>How an onlooker stands.</summary>
    private enum Stance
    {
        Folded,
        Leaning,
        Staff,
        Pack,
        Sitting,
    }

    /// <summary>What an onlooker has on his head.</summary>
    private enum Head
    {
        Bare,
        Knot,
        Cloth,
        Hat,
    }

    /// <summary>One of them, standing on the block's own origin and looking to the right.</summary>
    private static void Onlooker(SceneryBlock block, Stance how, Head wears, Color body)
    {
        Color edge = body.Lerp(SceneryInk.Haze, 0.13f);
        Color fold = body.Darkened(0.2f);
        Color rim = body.Darkened(0.3f);
        Vector2 head;
        Vector2[] robe;

        switch (how)
        {
            case Stance.Leaning:
                // Both hands on the rope and the weight on them.
                robe = Points(-24, 2, -27, -46, -17, -78, 2, -93, 17, -90, 22, -74, 36, -52, 33, -44, 14, -56, 12, -30, 13, 2);
                head = new Vector2(20, -103);
                break;
            case Stance.Staff:
                block.Ink(rim, 5f, [new(31, 4), new(26, -136)]);
                robe = Points(-19, 2, -23, -54, -18, -92, -5, -104, 10, -103, 19, -90, 32, -78, 31, -68, 17, -70, 16, -40, 20, 2);
                head = new Vector2(3, -118);
                break;
            case Stance.Pack:
                Vector2[] pack = Points(-41, -52, -43, -88, -34, -103, -16, -100, -12, -58, -22, -47);
                block.Fill(fold, pack);
                block.Ink(rim, 1.5f, pack, closed: true);
                robe = Points(-20, 2, -23, -52, -17, -88, -1, -101, 13, -98, 21, -82, 22, -48, 17, 2);
                head = new Vector2(9, -114);
                break;
            case Stance.Sitting:
                robe = Points(-32, 2, -34, -16, -23, -34, -20, -58, -7, -70, 8, -69, 17, -56, 19, -34, 34, -20, 36, 2);
                head = new Vector2(3, -84);
                break;
            default:
                robe = Points(-22, 2, -25, -50, -29, -66, -20, -91, -6, -102, 9, -102, 22, -89, 28, -64, 23, -46, 20, 2);
                head = new Vector2(1, -117);
                break;
        }

        block.Fill(body, robe);

        if (how == Stance.Sitting)
        {
            block.Bend(fold, 2f, new(-22, -30), new(0, -18), new(24, -28));
            block.Stroke(fold, 1.8f, new(-6, -66), new(4, -42));
        }
        else
        {
            block.Stroke(fold, 1.8f, new(-7, -96), new(5, -64));
            block.Stroke(fold, 1.8f, new(-12, -40), new(-14, -4));
            block.Stroke(fold, 1.8f, new(5, -44), new(7, -6));

            if (how == Stance.Folded)
            {
                block.Bend(fold, 2.6f, new(-24, -66), new(0, -54), new(24, -68));
            }
        }

        block.Ink(rim, 1.5f, robe, closed: true);
        Vector2[] skull = Oval(head.X, head.Y, 11, 14, sides: 16);
        block.Fill(edge, skull);

        switch (wears)
        {
            case Head.Hat:
                Vector2[] hat = Points(head.X - 30, head.Y + 1, head.X - 13, head.Y - 14, head.X, head.Y - 21, head.X + 13, head.Y - 14, head.X + 30, head.Y + 1, head.X, head.Y + 5);
                block.Fill(edge, hat);
                block.Ink(rim, 1.5f, hat, closed: true);
                break;
            case Head.Cloth:
                block.Fill(edge.Lightened(0.06f), Points(head.X - 13, head.Y + 9, head.X - 14, head.Y - 6, head.X - 5, head.Y - 17, head.X + 7, head.Y - 15, head.X + 12, head.Y - 5, head.X + 1, head.Y - 3, head.X - 4, head.Y + 11));
                block.Ink(rim, 1.4f, skull, closed: true);
                break;
            default:
                block.Fill(rim, Points(head.X - 12, head.Y + 4, head.X - 11, head.Y - 10, head.X, head.Y - 16, head.X + 10, head.Y - 10, head.X + 3, head.Y - 6, head.X - 5, head.Y + 5));
                block.Ink(rim, 1.4f, skull, closed: true);

                if (wears == Head.Knot)
                {
                    block.Fill(rim, Oval(head.X - 4, head.Y - 18, 4, 5, sides: 9));
                }

                break;
        }
    }

    /// <summary>
    /// The last night's ground is a contest's: a camp curtain hung between poles behind the rope, a plain ring on
    /// every cloth, and lanterns at the two ends.
    /// </summary>
    private static void Curtain(SceneryBlock block, ArenaLayout layout, float left, float right)
    {
        float foot = layout.BackGroundY - 10;
        float top = foot - 128;
        const float Pace = 160f;
        float first = -Pace * Mathf.Ceil(-left / Pace);
        Color pale = SceneryInk.Haze.Darkened(0.1f);
        Color deep = SceneryInk.WoodDark.Lerp(SceneryInk.HillNear, 0.35f);

        for (float x = first; x < right; x += Pace)
        {
            int at = Mathf.RoundToInt(x / Pace);
            bool light = Mathf.PosMod(at, 2) == 0;
            Color cloth = light ? pale : deep;
            Vector2[] hung = [new(x, top + 4), .. Curve(new(x, top + 4), new(x + (Pace / 2), top + 13), new(x + Pace, top + 4), 6),
                new(x + Pace, foot), .. Curve(new(x + Pace, foot - 3), new(x + (Pace / 2), foot + 5), new(x, foot - 3), 6)];
            block.Fill(cloth, hung);

            for (int fold = 1; fold < 5; fold++)
            {
                float fx = x + (Pace * fold / 5f);
                block.Bend(cloth.Darkened(0.2f), 3.2f, new(fx, top + 14), new(fx + 6, top + 60), new(fx - 3, foot - 6));
                block.Bend(cloth.Lightened(0.09f), 2.2f, new(fx + 6, top + 16), new(fx + 12, top + 62), new(fx + 4, foot - 14));
            }

            Color ring = light ? deep : pale;
            block.Fill(ring, Oval(x + (Pace / 2), top + 62, 23, 23, sides: 24));
            block.Fill(cloth, Oval(x + (Pace / 2), top + 62, 16, 16, sides: 22));
            block.Fill(ring, Oval(x + (Pace / 2), top + 62, 6, 6, sides: 14));
            block.Ink(new Color(SceneryInk.Sumi, 0.7f), 2f, hung, closed: true);
        }

        for (float x = first; x < right; x += Pace * 2)
        {
            Timber(block, x - 5, top - 22, 11, 150, 2.2f, deep: true);
            Scenery.Rope(block, new Vector2(x, top - 2), new Vector2(x + (Pace * 2), top - 2), 5, 5);
        }

        // Lanterns over the two ends and nowhere behind the men.
        foreach (float x in (float[])[30, 210, 370, 1550, 1710, 1890])
        {
            block.Ink(SceneryInk.Sumi, 2f, [new(x, top - 60), new(x, top - 28)]);
            Lantern(block, x, top - 32, 40, 54);
        }

        foreach (float x in (float[])[30, 1550])
        {
            Scenery.Rope(block, new Vector2(x - 60, top - 62), new Vector2(x + 400, top - 62), 7, 4);
        }
    }

    // ── The ground ───────────────────────────────────────────────────────────────────────────────

    /// <summary>The dirt of the field: pale, worn, and lit from its two ends.</summary>
    private static void Dirt(SceneryBlock block, ArenaLayout layout, FieldFeature field, float height, float left, float right)
    {
        float back = layout.BackGroundY;
        float front = layout.FrontGroundY;
        Color sand = field switch
        {
            FieldFeature.Night => SceneryInk.MoonEarth,
            FieldFeature.Mud => SceneryInk.WetEarth,
            FieldFeature.Fog => SceneryInk.Sand.Lerp(SceneryInk.Fog, 0.3f),
            _ => SceneryInk.Sand,
        };
        Color dark = field == FieldFeature.Night ? SceneryInk.EarthDark.Lerp(SceneryInk.SkyHigh, 0.45f) : sand.Darkened(field == FieldFeature.Fog ? 0.12f : 0.34f);
        Color lit = sand.Lightened(0.12f);

        // The light finds the middle of the field and lets go of it by steps toward the ends: the moon alone at
        // night, the moon and two fires otherwise.
        float half = (front - back) / 2;
        Bokashi(block, left, right, back + 2, front + 4, dark.Darkened(0.15f), dark, 3, 143);

        for (int i = 0; i < 6; i++)
        {
            float share = 1f - (i * 0.085f);
            block.Fill(
                dark.Lerp(sand, (i + 1) / 6f),
                Oval(layout.Width / 2, back + half + 2, 1120 * share, (half - 2) * (1f - (i * 0.03f)), 0.012f, 145 + i, 72));
        }

        if (field != FieldFeature.Night)
        {
            foreach (float x in Torches(layout))
            {
                Light(block, x + 6, back + ((front - back) * 0.56f), 430, 112, SceneryInk.Lamp, 0.36f, 5);
            }
        }

        block.Box(new Color(SceneryInk.Sumi, 0.35f), left, back + 1, right - left, 6);
        Color scuff = Mix(sand, SceneryInk.Sumi, 0.36f);
        Raked(block, left, right, back + 16, front - 10, 11, new Color(scuff, 0.45f), 147);
        Trodden(block, left, right, back + 8, front, lit, scuff, 1.5f, 149);
    }

    /// <summary>
    /// The near edge of the field, and the bank that falls from it to the eye: the lip throws its shadow on the
    /// grass, stones have come away from it, and the grass is longer and darker the nearer it is.
    /// </summary>
    private static void NearEdge(SceneryBlock block, ArenaLayout layout, bool dark, float height, float left, float right)
    {
        float front = layout.FrontGroundY;
        Color high = SceneryInk.EarthDark.Lerp(dark ? SceneryInk.SkyHigh : SceneryInk.Earth, dark ? 0.3f : 0.55f);
        Color low = SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, 0.5f);
        Vector2[] edge = Lip(front, 151, 70f, 7f, left, right);
        Vector2[] shade = Lip(front + 15, 152, 54f, 9f, left, right);

        block.Fill(high, [.. edge, new Vector2(edge[^1].X, front + 60), new Vector2(left, front + 60)]);
        Bokashi(block, left, right, front + 30, front + 250, high, low, 5, 191);
        block.Box(low, left, front + 246, right - left, height - front - 246);
        block.Fill(new Color(SceneryInk.Sumi, 0.5f), [.. edge, .. shade.Reverse()]);
        block.Ink(SceneryInk.Sumi, 3.6f, edge);
        block.Ink(new Color(SceneryInk.Sand.Lightened(0.2f), 0.75f), 2f, [.. edge.Select(point => point - new Vector2(0, 3.4f))]);

        // Four courses of it, each nearer than the last. The grass grows in patches and leaves the earth bare between.
        for (int row = 0; row < 4; row++)
        {
            float share = row / 3f;
            float y = front + 40 + (share * 178);
            float pace = 34 + (share * 26);
            Color blade = SceneryInk.Pine.Lerp(SceneryInk.EarthDark, 0.35f).Lerp(SceneryInk.Sumi, share * 0.5f);
            Color bright = SceneryInk.PineLit.Lerp(SceneryInk.EarthDark, 0.45f).Lerp(SceneryInk.Sumi, share * 0.5f);

            for (int at = Mathf.FloorToInt(left / pace); at * pace < right; at++)
            {
                float x = at * pace;
                float roll = SceneryCarving.Roll(193 + row, at);
                float thick = SceneryCarving.Wander(197 + row, x / 210f);
                float down = y + (SceneryCarving.Between(201 + row, at, -0.5f, 0.5f) * (26 + (share * 44)));

                if (thick > 0.52f)
                {
                    // Thick at the heart of a patch and thin at its edge.
                    float tall = (13 + (share * 40)) * (0.2f + (thick * 1.25f)) * (0.75f + (roll * 0.5f));
                    Tuft(block, x + (roll * pace), down, tall, roll > 0.7f ? bright : blade);
                    Tuft(block, x + (roll * pace) + (tall * 0.42f), down + 3, tall * 0.62f, blade);
                }
                else if (roll > 0.83f)
                {
                    float wide = (13 + (share * 22)) * (0.4f + (0.7f * roll));
                    Vector2[] stone = Oval(x, down, wide, wide * 0.52f, 0.13f, at + (row * 900), 11);
                    Color face = SceneryInk.StoneDark.Lerp(low, 0.15f + (share * 0.4f));
                    block.Fill(new Color(SceneryInk.Sumi, 0.5f), Oval(x + (wide * 0.35f), down + (wide * 0.3f), wide * 1.15f, wide * 0.4f, sides: 14));
                    block.Cut(face, 2.1f, stone);
                    block.Bend(face.Lightened(0.2f), 2f, new(x - (wide * 0.6f), down - (wide * 0.12f)), new(x - (wide * 0.1f), down - (wide * 0.44f)), new(x + (wide * 0.5f), down - (wide * 0.22f)));
                }
                else if (roll < 0.3f)
                {
                    Sliver(block, new Color(roll < 0.14f ? low : high.Lightened(0.08f), 0.7f), x, down, 30 + (share * 40), 1.6f + share);
                }
            }
        }
    }

    /// <summary>An uneven line the whole width of the ground.</summary>
    private static Vector2[] Lip(float y, int seed, float pace, float sway, float left, float right)
    {
        List<Vector2> line = [];

        for (float x = left; x <= right + 40; x += 40)
        {
            line.Add(new Vector2(x, y + (SceneryCarving.Wander(seed, x / pace) * sway)));
        }

        return [.. line];
    }

    /// <summary>The trodden ground the boards cover, on both sides of them, with the straw they were packed in.</summary>
    private static void Covered(SceneryBlock block, ArenaLayout layout, CombatTuning tuning)
    {
        double half = tuning.TateWidth / 2;
        float far = LineOf(layout, (layout.Depth / 2) + half);
        float near = LineOf(layout, (layout.Depth / 2) - half);
        float cover = (float)tuning.TateCover;
        float middle = layout.Width / 2;
        float deep = (near - far) / 2;

        // Straw has no edge: it lies thick by the boards and thins out to single stalks where the cover ends.
        for (int coat = 0; coat < 4; coat++)
        {
            float share = 1f - (coat * 0.21f);
            block.Fill(
                new Color(SceneryInk.Straw.Lightened(0.06f), 0.13f),
                Oval(middle, far + deep, cover * share, (deep + 4) * (1f - (coat * 0.12f)), 0.13f, 155 + coat, 34));
        }

        for (int i = 0; i < 170; i++)
        {
            float angle = Mathf.Tau * SceneryCarving.Roll(157, i);
            float reach = Mathf.Pow(SceneryCarving.Roll(158, i), 0.75f) * 1.06f;
            float x = middle + (Mathf.Cos(angle) * cover * reach);
            float y = far + deep + (Mathf.Sin(angle) * deep * reach);
            float lean = SceneryCarving.Between(159, i, -10, 10);
            float length = SceneryCarving.Between(160, i, 13, 28);
            block.Stroke(i % 3 == 0 ? SceneryInk.StrawDark : SceneryInk.StrawLit, 1.9f, new(x, y), new(x + length, y + lean));
        }
    }

    /// <summary>
    /// The narrow bridge: water from bank to bank and one deck over it, as deep as the strip the men are held to
    /// and a foot's room on either side.
    /// </summary>
    private static void Bridge(SceneryBlock block, ArenaLayout layout, CombatTuning tuning, float height, float left, float right)
    {
        float bank = layout.BackGroundY + 18;
        (float far, float near) = Deck(layout, tuning);

        // The far bank, and the river coming out from under it pale and going dark toward the eye.
        block.Box(SceneryInk.Sand.Darkened(0.35f), left, layout.BackGroundY, right - left, 20);
        Bokashi(block, left, right, bank, near + 150, SceneryInk.WaterLit, SceneryInk.Water, 6, 161);
        Bokashi(block, left, right, near + 150, near + 330, SceneryInk.Water, SceneryInk.WaterDark, 4, 163);
        block.Box(SceneryInk.WaterDark, left, near + 326, right - left, height - near - 326);
        block.Box(new Color(SceneryInk.Sumi, 0.4f), left, bank, right - left, 7);
        block.Ink(SceneryInk.Sumi, 2.6f, [new(left, bank), new(right, bank)]);

        for (float x = left; x < right; x += 58)
        {
            int at = Mathf.RoundToInt(x / 58);
            Tuft(block, x + (SceneryCarving.Roll(165, at) * 40), bank + 4, SceneryCarving.Between(166, at, 14, 34), at % 3 == 0 ? SceneryInk.PineLit : SceneryInk.Pine);
        }

        Ripples(block, left, right, bank + 16, near + 300, SceneryInk.WaterLit.Lightened(0.16f), SceneryInk.WaterDark.Lerp(SceneryInk.Water, 0.4f), 17, 167);

        // The shadow of the deck on the water, then the piles with their braces, then the deck.
        Ripples(block, left, right, near + 60, near + 120, new Color(SceneryInk.Sumi, 0.5f), new Color(SceneryInk.Sumi, 0.5f), 5, 169);
        block.Box(new Color(SceneryInk.Sumi, 0.4f), left, near + 10, right - left, 60);
        float first = 60 - (PostPace * Mathf.Ceil((60 - left) / PostPace));

        for (float x = first; x < right; x += PostPace)
        {
            Vector2[] brace = Band([new(x + 9, near + 88), new(x + PostPace + 9, near + 18)], 9, 9);
            block.Cut(SceneryInk.WoodDeep, 2f, brace);
        }

        for (float x = first; x < right; x += PostPace)
        {
            Timber(block, x, near, 20, 104, 2.6f, deep: true);
            block.Bend(SceneryInk.WaterLit, 3f, new(x - 16, near + 101), new(x + 10, near + 110), new(x + 36, near + 101));
            block.Bend(SceneryInk.WaterLit, 2f, new(x - 28, near + 109), new(x + 10, near + 121), new(x + 48, near + 109));
        }

        // The rail on the far side: low, behind every man, and no higher than his knee.
        for (float x = first; x < right; x += PostPace / 2)
        {
            Timber(block, x + 4, far - 42, 11, 44, 2f);
            block.Cut(SceneryInk.SteelDark, 1.6f, Points(x + 3, far - 42, x + 5, far - 50, x + 9.5f, far - 56, x + 14, far - 50, x + 16, far - 42));
        }

        Timber(block, left, far - 32, right - left, 9, 2.2f);

        // The boards, laid across, their seams running a little to the eye.
        const float Pace = 48f;
        Color body = SceneryInk.WoodWorn;
        for (float x = 24 - (Pace * Mathf.Ceil((24 - left) / Pace)); x < right; x += Pace)
        {
            int at = Mathf.RoundToInt(x / Pace);
            float tone = SceneryCarving.Roll(171, at);
            Color colour = tone < 0.3f ? body.Darkened(0.12f) : tone > 0.75f ? body.Lightened(0.09f) : body;
            block.Fill(colour, Points(x, far, x + Pace, far, x + Pace - 8, near, x - 8, near));
            block.Bend(body.Darkened(0.28f), 1.4f, new(x + 15, far + 5), new(x + 17, (far + near) / 2), new(x + 9, near - 6));
            block.Bend(body.Darkened(0.28f), 1.4f, new(x + 33, far + 9), new(x + 27, (far + near) / 2), new(x + 27, near - 4));
            block.Ink(SceneryInk.Sumi, 2f, [new(x, far), new(x - 8, near)]);
            block.Fill(SceneryInk.WoodDeep, Oval(x + 6, far + 7, 1.8f, 1.4f, sides: 7));
            block.Fill(SceneryInk.WoodDeep, Oval(x - 1, near - 7, 2f, 1.6f, sides: 7));
        }

        block.Ink(SceneryInk.Sumi, 2.4f, [new(left, far), new(right, far)]);
        Timber(block, left, near, right - left, 16, 3f);

        foreach (float x in Torches(layout))
        {
            block.Fill(new Color(SceneryInk.Lamp, 0.16f), Points(x - 250, far + 2, x + 262, far + 2, x + 244, near - 1, x - 268, near - 1));
            block.Fill(new Color(SceneryInk.Lamp, 0.16f), Points(x - 130, far + 2, x + 142, far + 2, x + 124, near - 1, x - 148, near - 1));
        }
    }

    /// <summary>Mud: brown earth dark with water, with ruts along it and the sky standing in the holes.</summary>
    private static void Mud(SceneryBlock block, ArenaLayout layout, float left, float right)
    {
        float back = layout.BackGroundY;
        float deep = layout.FrontGroundY - back;
        Color rut = SceneryInk.WetEarth.Lerp(SceneryInk.Sumi, 0.42f);
        Color wet = SceneryInk.WetEarth.Lerp(SceneryInk.WaterLit, 0.45f);

        // The wheels have gone both ways through it: each rut has a dark floor and a wet lip.
        for (int i = 0; i < 4; i++)
        {
            float y = back + (deep * (0.2f + (i * 0.21f)));
            float size = 0.6f + (i * 0.16f);

            for (float x = left + (i * 190); x < right; x += 760)
            {
                Vector2[] line = [.. Curve(new(x, y), new(x + 150, y - 14), new(x + 290, y - 1), 6), .. Curve(new(x + 300, y), new(x + 420, y + 11), new(x + 560, y + 3), 6)];
                block.Ink(rut, 15 * size, line, tapered: true);
                block.Ink(wet, 2.6f * size, [.. line.Select(point => point + new Vector2(6, 8 * size))], tapered: true);
                block.Ink(SceneryInk.Sumi, 2f, [.. line.Select(point => point - new Vector2(0, 7 * size))], tapered: true);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float y = back + (deep * (0.14f + (i * 3 % 7 * 0.125f)));
            float size = 0.7f + (0.5f * (y - back) / deep);

            for (float x = 130 + (i * 268) - (1920 * Mathf.Ceil((130 - left) / 1920)); x < right; x += 1920)
            {
                float half = (72 + (i % 3 * 26)) * size;
                float thin = 13 * size;
                block.Fill(rut, Oval(x + 2, y + 2, half * 1.09f, thin * 1.28f, 0.05f, 173 + i, 26));
                Vector2[] pool = Oval(x, y, half, thin, 0.05f, 173 + i, 26);
                block.Fill(SceneryInk.Water.Lerp(SceneryInk.WaterLit, 0.35f), pool);
                block.Fill(SceneryInk.WaterLit, Oval(x + (half * 0.1f), y - (thin * 0.15f), half * 0.72f, thin * 0.6f, 0.06f, 183 + i, 22));
                block.Fill(SceneryInk.WaterLit.Lightened(0.22f), Oval(x + (half * 0.26f), y - (thin * 0.3f), half * 0.34f, thin * 0.24f, 0.08f, 193 + i, 16));
                block.Bend(SceneryInk.Water, 1.5f, new(x - (half * 0.6f), y + (thin * 0.3f)), new(x - (half * 0.2f), y + (thin * 0.7f)), new(x + (half * 0.3f), y + (thin * 0.35f)));
                block.Ink(SceneryInk.Sumi, 2.1f, pool, closed: true);
            }
        }
    }

    /// <summary>A basket of fire on a post, its light already lying on the ground. Burnt down, it holds an ember.</summary>
    private static void Torch(SceneryBlock block, float x, float foot, bool burning)
    {
        float top = foot - TorchHeight;
        Shadow(block, x - 2, foot + 2, 16, 12, x < 900 ? -40 : 40);

        foreach (float side in (float[])[-1, 1])
        {
            block.Cut(SceneryInk.WoodDark, 2f, Band([new(x + 6, foot - 66), new(x + 6 + (side * 28), foot + 3)], 8, 7));
        }

        Timber(block, x - 1, top + 22, 14, TorchHeight - 22, 2.8f);
        block.Cut(SceneryInk.StrawLit, 1.6f, Rect(x - 3, foot - 74, 18, 9));
        Color iron = SceneryInk.SteelDark.Darkened(0.5f);

        if (burning)
        {
            block.Fill(new Color(SceneryInk.Lamp, 0.10f), Oval(x + 6, top - 18, 92, 92, 0.03f, 5, 30));
            block.Fill(new Color(SceneryInk.Lamp, 0.13f), Oval(x + 6, top - 18, 60, 60, 0.03f, 6, 28));
        }

        block.Fill(burning ? SceneryInk.Ember : SceneryInk.Ember.Darkened(0.35f), Points(x - 14, top + 2, x + 26, top + 2, x + 18, top + 22, x - 6, top + 22));

        for (int i = 0; i < 5; i++)
        {
            block.Ink(iron, 3f, [new(x - 16 + (i * 11), top - 6), new(x - 5 + (i * 5.5f), top + 25)]);
        }

        block.Ink(iron, 4f, [new(x - 17, top - 3), new(x + 29, top - 3)]);
        block.Ink(iron, 3.4f, [new(x - 12, top + 10), new(x + 24, top + 10)]);
        block.Cut(iron, 2f, Rect(x - 7, top + 22, 26, 7));
    }

    private static Color Mix(Color from, Color to, float share) => from.Lerp(to, share);
}
