using Domina.Core.Combat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The cut-paper ground the fight is watched on.
/// </summary>
/// <remarks>
/// <para>
/// The arena was a single line across the screen with two figures on it, and a fight read as two
/// stickmen in a void: nothing said where the men were standing, and the ground the choreography
/// already works in — a near edge and a far one, with depth between them — was invisible.
/// </para>
/// <para>
/// It is the yard's own set (<see cref="YardArt"/>): flat polygons, listed back to front, in the same
/// night palette. Nothing here is lit, animated or interactive, and <b>nothing here is read by the
/// simulation</b> — the ground is drawn from <see cref="ArenaLayout"/>, which is the same record the
/// choreography stands the men on, so the paper and the men cannot drift apart.
/// </para>
/// <para>
/// It is deliberately plain. A drawn arena is a stand-in until real art arrives, and what has to
/// survive into that art is the staging — where the far edge is, where the near edge is, and that the
/// men fight on the band between them.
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
    public static IReadOnlyList<(Color Fill, Vector2[] Points, int Order)> Among(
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
                (new Color(Hex(0x05060A), 0.8f * (1f - (float)tuning.NightAccuracy)),
                    Rect(-beyond, 0, layout.Width + (2 * beyond), height), 0 + ArenaChoreography.DepthStep),
            ],
            FieldFeature.Tate => Boards(layout, tuning),
            _ => [],
        };
    }

    /// <summary>
    /// Fog: pale banks lying across the field, one behind another. The far men stand behind more of them, and the
    /// hills are gone.
    /// </summary>
    private static List<(Color, Vector2[], int)> Fog(ArenaLayout layout, CombatTuning tuning, float beyond)
    {
        List<(Color, Vector2[], int)> banks = [];
        float back = layout.BackGroundY;
        float span = layout.FrontGroundY - back;
        float thick = 1f - (float)tuning.FogSight;
        const int Banks = 5;

        for (int i = 0; i < Banks; i++)
        {
            float line = back + (span * i / (Banks - 1));
            float low = line + 26;
            float high = line - 250;
            Color pale = new(Hex(0x9FA3A6), thick * (i == 0 ? 0.42f : 0.15f));
            banks.Add((pale, Bank(-beyond, layout.Width + beyond, high, low, i), At(layout, line) + 1));
        }

        return banks;
    }

    /// <summary>One bank of fog: a flat foot and a slow uneven top.</summary>
    private static Vector2[] Bank(float from, float to, float high, float low, int seed)
    {
        const float Step = 260f;
        List<Vector2> points = [new(from, low)];

        for (int i = 0; from + (i * Step) <= to + Step; i++)
        {
            float lift = Mathf.PosMod((i * 3) + (seed * 2), 5) * 8f;
            points.Add(new Vector2(from + (i * Step), high + lift));
        }

        points.Add(new Vector2(points[^1].X, low));
        return [.. points];
    }

    /// <summary>
    /// The tate: planted boards in a row that runs into the field, as deep as the shield covers. Each is ordered
    /// by the ground it stands on, so a man passes behind one and in front of the next.
    /// </summary>
    private static List<(Color, Vector2[], int)> Boards(ArenaLayout layout, CombatTuning tuning)
    {
        const int Many = 3;
        List<(Color, Vector2[], int)> row = [];
        double from = (layout.Depth - tuning.TateWidth) / 2;

        for (int i = Many - 1; i >= 0; i--)
        {
            double depth = from + (tuning.TateWidth * i / (Many - 1));
            float y = LineOf(layout, depth);
            float size = layout.ScaleAt(depth);
            float x = layout.Width / 2;
            int order = At(layout, y);

            void Cut(uint colour, params float[] pairs)
            {
                float[] placed = new float[pairs.Length];
                for (int at = 0; at < pairs.Length; at += 2)
                {
                    placed[at] = x + (pairs[at] * size);
                    placed[at + 1] = y + (pairs[at + 1] * size);
                }

                row.Add((Hex(colour), Points(placed), order));
            }

            // The prop behind it, the board turned a little to the eye, two battens, and the edge in the light.
            Cut(0x2B221A, 26, -70, 36, -70, 66, 4, 54, 4);
            Cut(0x6B5638, -36, -86, 32, -96, 32, 4, -36, 10);
            Cut(0x3A2D1E, -36, -70, 32, -79, 32, -69, -36, -60);
            Cut(0x3A2D1E, -36, -24, 32, -31, 32, -21, -36, -14);
            Cut(0x94794E, -42, -84, -36, -86, -36, 10, -42, 8);
            Cut(0xA88C5E, -42, -84, 26, -94, 32, -96, -36, -86);
        }

        return row;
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
    public static IReadOnlyList<(Color Fill, Vector2[] Points)> Ground(
        ArenaLayout layout,
        FieldFeature field,
        CombatTuning tuning,
        float height = 1080f,
        float beyond = 0f)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(tuning);

        float width = layout.Width;
        float back = layout.BackGroundY;
        float front = layout.FrontGroundY;
        float left = -beyond;
        float across = width + (2 * beyond);

        List<(Color, Vector2[])> shapes =
        [
            // The night behind everything, and the hills standing in it. The ridge is one broken line,
            // the same device the town's roofs behind the yard wall are drawn with.
            (Hex(0x0B0907), Rect(left, 0, across, back)),
            (Hex(0x15161D), Ridge(left, width + beyond, back, reach: 150, step: 320, seed: 3)),
            (Hex(0x1B1D26), Ridge(left, width + beyond, back, reach: 84, step: 210, seed: 7)),

            // The ground: the far band the men walk in, and the near apron under the front edge, a
            // shade darker so the near edge of the field is a line the eye can find.
            (Hex(field == FieldFeature.Night ? 0x17140Fu : 0x2A241Cu), Rect(left, back, across, front - back)),
            (Hex(field == FieldFeature.Night ? 0x100D0Au : 0x1E1914u), Rect(left, front, across, Mathf.Max(height - front, 120f))),
        ];

        // On the bridge the near side of the strip is water, so the torches stand on the deck itself.
        float foot = front + 8;

        switch (field)
        {
            case FieldFeature.Bridge:
                foot = Bridge(shapes, layout, tuning, height, beyond);
                break;
            case FieldFeature.Mud:
                Mud(shapes, layout, beyond);
                break;
            case FieldFeature.Tate:
                // The trodden ground the boards cover, on both sides of them.
                double half = tuning.TateWidth / 2;
                float far = LineOf(layout, (layout.Depth / 2) + half);
                float near = LineOf(layout, (layout.Depth / 2) - half);
                float cover = (float)tuning.TateCover;
                shapes.Add((Hex(0x352D22), Points(
                    (width / 2) - cover, far, (width / 2) + cover, far,
                    (width / 2) + cover, near, (width / 2) - cover, near)));
                break;
        }

        // The rope along the far edge: posts at an even pace with two lines slung between them. It is
        // what says the field is enclosed without drawing a wall the fight would have to respect.
        for (float x = 60 - (240 * Mathf.Floor(beyond / 240)); x < width + beyond; x += 240)
        {
            shapes.Add((Hex(0x241E18), Rect(x, back - 54, 10, 58)));
        }

        shapes.Add((Hex(0x322A21), Rect(left, back - 46, across, 5)));
        shapes.Add((Hex(0x2B241C), Rect(left, back - 24, across, 4)));

        // Two torches, one at each end of the near edge, out of the men's way. The flame is the only
        // warm thing on the field, which is what makes the two ends of it readable at a glance.
        foreach (float x in (float[])[96f, width - 132f])
        {
            float top = foot - 240;
            shapes.Add((Hex(0x241E18), Rect(x, top, 12, 240)));

            if (field == FieldFeature.Night)
            {
                // Burnt down: an ember where the flame was. This is the dark the field is named for.
                shapes.Add((Hex(0x7A3527), Points(x, top, x + 12, top, x + 6, top - 8)));
                continue;
            }

            shapes.Add((Hex(0x7A3527), Points(x - 5, top - 4, x + 17, top - 4, x + 6, top - 42)));
            shapes.Add((Hex(0xB98F4A), Points(x, top - 10, x + 12, top - 10, x + 6, top - 34)));
        }

        if (field is FieldFeature.Bridge or FieldFeature.Mud)
        {
            return shapes;
        }

        // Scuffs in the dirt where the fighting happens — flat lozenges, no two the same length, so the
        // band between the edges does not read as a painted floor.
        float[] scuffs = [0.18f, 0.31f, 0.44f, 0.56f, 0.68f, 0.81f];

        for (int i = 0; i < scuffs.Length; i++)
        {
            float x = width * scuffs[i];
            float y = back + ((front - back) * (0.3f + (0.1f * (i % 4))));
            float length = 70 + (i % 3 * 26);

            shapes.Add((Hex(0x241E18), Points(x, y, x + length, y - 5, x + length + 8, y + 4, x + 8, y + 9)));
        }

        return shapes;
    }

    /// <summary>
    /// The narrow bridge: water from bank to bank and one deck over it, as deep as the strip the men are held to
    /// and a foot's room on either side.
    /// </summary>
    /// <returns>The deck's near edge.</returns>
    private static float Bridge(
        List<(Color, Vector2[])> shapes, ArenaLayout layout, CombatTuning tuning, float height, float beyond)
    {
        const float Room = 16f;
        float left = -beyond;
        float across = layout.Width + (2 * beyond);
        float bank = layout.BackGroundY + 18;
        float far = LineOf(layout, (layout.Depth + tuning.BridgeWidth) / 2) - Room;
        float near = LineOf(layout, (layout.Depth - tuning.BridgeWidth) / 2) + Room;

        shapes.Add((Hex(0x121A22), Rect(left, bank, across, height - bank)));
        shapes.Add((Hex(0x0D131A), Rect(left, bank, across, 12)));

        // The water, in broken pale lines that lengthen toward the eye.
        for (int i = 0; i < 9; i++)
        {
            float y = bank + 26 + (i * i * 4.4f);
            float length = 90 + (i * 22);

            for (float x = left + (i * 137 % 420); x < layout.Width + beyond; x += 420)
            {
                shapes.Add((Hex(0x24313C), Points(x, y, x + length, y - 1, x + length, y + 2, x, y + 3)));
            }
        }

        // The piles under it, then the deck, its near face, and the gaps between the planks.
        for (float x = 60 - (240 * Mathf.Floor(beyond / 240)); x < layout.Width + beyond; x += 240)
        {
            shapes.Add((Hex(0x17120D), Rect(x, near, 18, 96)));
        }

        shapes.Add((Hex(0x4A3C2A), Rect(left, far, across, near - far)));
        shapes.Add((Hex(0x2A2118), Rect(left, near, across, 14)));
        shapes.Add((Hex(0x5F4E37), Rect(left, far, across, 3)));

        for (float x = 24 - (48 * Mathf.Floor(beyond / 48)); x < layout.Width + beyond; x += 48)
        {
            shapes.Add((Hex(0x35291C), Points(x, far + 3, x + 3, far + 3, x - 5, near, x - 8, near)));
        }

        return near;
    }

    /// <summary>Mud: the ground gone dark and wet, with ruts along it and water standing in the holes.</summary>
    private static void Mud(List<(Color, Vector2[])> shapes, ArenaLayout layout, float beyond)
    {
        float back = layout.BackGroundY;
        float deep = layout.FrontGroundY - back;
        float left = -beyond;

        shapes.Add((Hex(0x221A12), Rect(left, back + 10, layout.Width + (2 * beyond), deep - 10)));

        for (int i = 0; i < 4; i++)
        {
            float y = back + (deep * (0.2f + (i * 0.21f)));

            for (float x = left + (i * 190); x < layout.Width + beyond; x += 760)
            {
                shapes.Add((Hex(0x150F0A), Points(
                    x, y, x + 260, y - 7, x + 540, y + 3, x + 530, y + 10, x + 250, y + 2, x + 6, y + 8)));
            }
        }

        for (int i = 0; i < 7; i++)
        {
            float y = back + (deep * (0.14f + (i * 3 % 7 * 0.125f)));
            float size = 0.7f + (0.5f * (y - back) / deep);

            for (float x = 130 + (i * 268) - (1920 * Mathf.Floor(beyond / 1920)); x < layout.Width + beyond; x += 1920)
            {
                float half = (62 + (i % 3 * 24)) * size;
                float thin = 11 * size;
                shapes.Add((Hex(0x46505A), Points(
                    x - half, y, x - (half * 0.55f), y - thin, x + (half * 0.5f), y - (thin * 0.9f),
                    x + half, y + 1, x + (half * 0.45f), y + thin, x - (half * 0.6f), y + (thin * 0.8f))));
                shapes.Add((Hex(0x76828C), Points(
                    x - (half * 0.5f), y - (thin * 0.4f), x + (half * 0.2f), y - (thin * 0.5f),
                    x + (half * 0.1f), y - (thin * 0.1f), x - (half * 0.4f), y)));
            }
        }
    }

    /// <summary>A ridge line across the back: a zigzag closed off along the bottom.</summary>
    /// <remarks>
    /// The peaks are stepped through a fixed sequence rather than drawn from a generator: the ground is
    /// scenery, and scenery that changes between two runs of the same seed would make a recorded fight
    /// impossible to compare with itself.
    /// </remarks>
    private static Vector2[] Ridge(float from, float to, float baseline, float reach, float step, int seed)
    {
        // Counted from the field's own left end, so the hills behind the field are the same hills
        // however wide the window is.
        int first = Mathf.FloorToInt(from / step);
        int last = (int)(to / step) + 2;
        List<Vector2> points = [new(first * step, baseline)];

        for (int i = first; i < last; i++)
        {
            // A fixed, repeating wobble — enough that the ridge is not a row of identical teeth.
            float wobble = Mathf.PosMod(i * seed, 5) / 4f;
            points.Add(new Vector2(i * step, baseline - (reach * (0.45f + (wobble * 0.55f)))));
            points.Add(new Vector2((i * step) + (step / 2), baseline - (reach * (0.2f + (wobble * 0.3f)))));
        }

        points.Add(new Vector2(((last - 1) * step) + (step / 2), baseline));

        return [.. points];
    }

    private static Vector2[] Rect(float x, float y, float width, float height) =>
        [new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)];

    private static Vector2[] Points(params float[] pairs)
    {
        Vector2[] points = new Vector2[pairs.Length / 2];

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(pairs[i * 2], pairs[(i * 2) + 1]);
        }

        return points;
    }

    private static Color Hex(uint rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
}
