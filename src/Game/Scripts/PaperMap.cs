using Domina.Core.Dojo;
using Godot;

namespace Domina.Game;

/// <summary>
/// The province as a woodblock map: the sea in carved waves, an inked coast, ridges, a river with its
/// bridges, dashed roads, and the villages as a few roofs under a flag.
/// </summary>
/// <remarks>
/// Everything on it is drawn once for the size it was laid out at. It says nothing the cards do not; it says
/// where they are.
/// </remarks>
public static class PaperMap
{
    // The land is printed well under the value of the papers laid on it: what is told about a place is on a card,
    // and a card on ground of its own colour is what made the sheet pale.
    private static readonly Color Ground = new(0.698f, 0.627f, 0.424f);
    private static readonly Color Low = new(0.502f, 0.522f, 0.329f);
    private static readonly Color Crop = new(0.420f, 0.471f, 0.278f);
    private static readonly Color Flooded = new(0.545f, 0.639f, 0.620f);
    private static readonly Color Shallow = new(0.408f, 0.529f, 0.573f);
    private static readonly Color Sea = new(0.243f, 0.361f, 0.443f);
    private static readonly Color SeaDeep = new(0.137f, 0.212f, 0.302f);
    private static readonly Color Wave = new(0.878f, 0.859f, 0.773f);
    private static readonly Color RidgeLit = new(0.482f, 0.529f, 0.400f);
    private static readonly Color RidgeShade = new(0.231f, 0.302f, 0.271f);
    private static readonly Color FarLit = new(0.549f, 0.596f, 0.541f);
    private static readonly Color FarShade = new(0.392f, 0.455f, 0.443f);
    private static readonly Color Carved = new(0.110f, 0.090f, 0.075f);

    /// <summary>The river's course, from the coast to the foot of the sheet.</summary>
    private static readonly Vector2[] River =
    [
        new(1116, 84), new(1108, 180), new(1112, 290), new(1086, 400), new(1118, 520), new(1096, 650), new(1010, 760), new(1040, 900), new(960, 1500), new(1020, 2400),
    ];

    /// <summary>The whole of the land.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="sheet">The size the places are measured on.</param>
    /// <param name="beyond">How far the land goes on past it.</param>
    /// <param name="coast">How far down the coast runs, at one place along it.</param>
    /// <param name="roads">The roads, from the school outward.</param>
    public static void Land(PaperPen pen, Vector2 sheet, float beyond, Func<float, float> coast, IReadOnlyList<Vector2[]> roads)
    {
        ArgumentNullException.ThrowIfNull(pen);
        ArgumentNullException.ThrowIfNull(coast);
        ArgumentNullException.ThrowIfNull(roads);

        float west = -beyond;
        float east = sheet.X + beyond;
        float Shore(float x) => coast(x) + (16 * PaperPen.Drift(x * 0.011f)) + (6 * PaperPen.Drift((x * 0.043f) + 9));

        // A wash along the low ground, and the paper left bare above it.
        pen.Bokashi(Ground, Low, west, 0, beyond * 2 + sheet.X, sheet.Y, 5);
        pen.Box(Low, west, sheet.Y, beyond * 2 + sheet.X, beyond);
        Water(pen, west, east, Shore);

        // Fields, in the flats by the villages.
        foreach ((float x, float y, float w, float h) in new[]
        {
            (296f, 452f, 120f, 74f), (300f, 640f, 104f, 60f), (690f, 622f, 96f, 58f), (1452f, 610f, 112f, 70f), (1470f, 398f, 96f, 60f),
        })
        {
            Paddies(pen, x, y, w, h);
        }

        // A farther range first, in the greyer block, so that the near one stands off it.
        foreach ((float x, float foot, float w, float h) in new[]
        {
            (650f, 236f, 120f, 92f), (520f, 244f, 90f, 66f), (1268f, 232f, 116f, 96f), (1400f, 240f, 104f, 74f),
            (-1180f, 380f, 200f, 170f), (-560f, 360f, 210f, 160f), (-300f, 350f, 160f, 130f), (2140f, 370f, 190f, 160f), (2700f, 380f, 210f, 170f),
        })
        {
            PaperPictures.Peak(pen, x, foot, w, h, FarLit, FarShade, new Color(Carved, 0.75f), 1.8f);
        }

        foreach ((float x, float foot, float w, float h) in new[]
        {
            (-1300f, 420f, 190f, 150f), (-1050f, 520f, 170f, 120f), (-700f, 380f, 200f, 170f), (-420f, 470f, 170f, 130f), (-180f, 360f, 140f, 110f),
            (2020f, 380f, 170f, 140f), (2260f, 480f, 190f, 150f), (2520f, 370f, 200f, 170f), (2850f, 520f, 180f, 130f), (3140f, 400f, 210f, 170f),
            (586f, 262f, 104f, 116f), (712f, 276f, 96f, 92f), (486f, 272f, 78f, 72f),
            (1330f, 258f, 112f, 124f), (1452f, 274f, 88f, 84f), (1222f, 268f, 74f, 70f),
        })
        {
            PaperPictures.Peak(pen, x, foot, w, h, RidgeLit, RidgeShade, Carved, 2.8f);
        }

        Course(pen);

        foreach (Vector2[] road in roads)
        {
            Road(pen, PaperPictures.Smooth(road, 26));
        }

        // The bridges, where the east roads go over the water.
        Bridge(pen, new Vector2(1105, 331), -0.16f);
        Bridge(pen, new Vector2(1104, 484), 0.42f);

        foreach ((float x, float foot, float tall) in new[]
        {
            (330f, 416f, 62f), (366f, 430f, 50f), (300f, 424f, 46f), (742f, 414f, 52f), (706f, 402f, 42f),
            (748f, 588f, 54f), (716f, 602f, 44f), (1142f, 640f, 50f), (1500f, 356f, 56f), (1532f, 372f, 46f), (1470f, 366f, 42f),
            (1540f, 560f, 48f), (330f, 610f, 48f), (362f, 598f, 40f),
            (-90f, 620f, 80f), (-140f, 650f, 64f), (-300f, 700f, 90f), (-520f, 640f, 76f), (1930f, 640f, 84f), (1980f, 610f, 64f), (2160f, 700f, 92f), (2400f, 640f, 76f),
            (700f, 800f, 60f), (1130f, 800f, 58f), (930f, 806f, 46f),
        })
        {
            PaperPictures.PineTree(pen, x, foot, tall);
        }

        Boat(pen, 742, 74, 1f);
        Boat(pen, 1120, 58, 0.8f);
        Boat(pen, 330, 78, 0.85f);
        Boat(pen, 1510, 54, 0.9f);
        Boat(pen, -260, 90, 1f);
        Boat(pen, 2080, 40, 0.9f);
    }

    private static void Water(PaperPen pen, float west, float east, Func<float, float> shore)
    {
        const float Step = 12;
        for (float x = west; x < east; x += Step)
        {
            // Three flat blocks, each cut a little farther out than the one under it, and the sheet of the sea lying
            // on the land: it casts the one hard shadow every paper here casts.
            float a = shore(x);
            float b = shore(x + Step);
            Band(x, a, b, -9, 0, new Color(Carved, 0.42f));
            Band(x, a, b, 0, 900, SeaDeep);
            Band(x, a, b, 0, 46 + (9 * PaperPen.Drift((x * 0.017f) + 30)), Sea, 46 + (9 * PaperPen.Drift(((x + Step) * 0.017f) + 30)));
            Band(x, a, b, 0, 16 + (5 * PaperPen.Drift(x * 0.021f)), Shallow, 16 + (5 * PaperPen.Drift((x + Step) * 0.021f)));
        }

        // One strip of one block, from so far off the shore to so much farther, and never over the head of the sheet.
        void Band(float x, float a, float b, float near, float far, Color colour, float? farNext = null) => pen.Quad(
            new(x, MathF.Max(0, a - far)),
            new(x + Step, MathF.Max(0, b - (farNext ?? far))),
            new(x + Step, MathF.Max(0, b - near)),
            new(x, MathF.Max(0, a - near)),
            colour, colour, colour, colour);

        // Carved waves, row over row, each scale three arcs; they stop short of the shore.
        const float Wide = 36;
        for (int row = 0; row < 8; row++)
        {
            float y = 12 + (row * 16);
            for (float x = west + ((row & 1) * Wide / 2); x < east; x += Wide)
            {
                if (y > MathF.Min(shore(x), MathF.Min(shore(x - 18), shore(x + 18))) - 12)
                {
                    continue;
                }

                foreach (float radius in new[] { 16f, 10f })
                {
                    pen.Stroke(
                        new Color(Wave, 0.62f),
                        1.5f,
                        [new(x - radius, y), new(x - (radius * 0.7f), y - (radius * 0.55f)), new(x, y - (radius * 0.8f)), new(x + (radius * 0.7f), y - (radius * 0.55f)), new(x + radius, y)],
                        0.4f);
                }
            }
        }

        // The coast is inked only where it is on the sheet: behind a headland it has run off the top.
        List<Vector2> edge = [];
        for (float x = west; x <= east; x += 6)
        {
            float y = shore(x);
            if (y > 0)
            {
                edge.Add(new Vector2(x, y));
                continue;
            }

            Ink(pen, edge);
            edge = [];
        }

        Ink(pen, edge);

        static void Ink(PaperPen pen, List<Vector2> line)
        {
            if (line.Count < 2)
            {
                return;
            }

            pen.Stroke(Wave, 5, [.. line.Select(at => at - new Vector2(0, 5))], 0.7f);
            pen.Stroke(Carved, 4, line, 0.5f);
        }
    }

    private static void Course(PaperPen pen)
    {
        List<Vector2> path = PaperPictures.Smooth(River, 14);
        pen.Stroke(new Color(Carved, 0.38f), 30, [.. path.Select(at => at + new Vector2(6, 4))], 0.12f);
        pen.Stroke(Carved, 32, path, 0.12f);
        pen.Stroke(Sea, 25, path, 0.12f);
        pen.Stroke(Shallow, 9, [.. path.Select((at, i) => at + new Vector2((4 * PaperPen.Drift(i * 0.31f)) - 5, 0))], 0.5f);
        pen.Stroke(new Color(Wave, 0.8f), 1.5f, [.. path.Select((at, i) => at + new Vector2(5 * PaperPen.Drift(i * 0.7f) - 4, 0))], 0.9f);
        pen.Stroke(new Color(Wave, 0.6f), 1.3f, [.. path.Select((at, i) => at + new Vector2(5 * PaperPen.Drift((i * 0.6f) + 20) + 5, 0))], 0.9f);
    }

    private static void Road(PaperPen pen, List<Vector2> path)
    {
        pen.Stroke(new Color(Carved, 0.35f), 15, [.. path.Select(at => at + new Vector2(3, 5))], 0.2f);
        pen.Stroke(Carved, 16, path, 0.2f);
        pen.Stroke(UiKit.Fresh, 11.5f, path, 0.2f);

        // Ink dashes down the middle, the way a road is told from a river on every map of the kind.
        float gone = 0;
        for (int i = 0; i + 1 < path.Count; i++)
        {
            float run = path[i].DistanceTo(path[i + 1]);
            if (gone % 26 < 15)
            {
                pen.Line(Carved, 2.6f, path[i].X, path[i].Y, path[i + 1].X, path[i + 1].Y, 0.3f);
            }

            gone += run;
        }
    }

    private static void Bridge(PaperPen pen, Vector2 at, float turn)
    {
        Vector2 along = Vector2.Right.Rotated(turn);
        Vector2 across = along.Orthogonal();
        Vector2 P(float a, float c) => at + (along * a) + (across * c);
        pen.Block(PaperPictures.TimberLit, Carved, 2, P(-28, -9), P(0, -13), P(28, -9), P(28, 7), P(0, 3), P(-28, 7));
        for (int i = -3; i <= 3; i++)
        {
            Vector2 a = P(i * 8, -10);
            Vector2 b = P(i * 8, 5);
            pen.Line(new Color(Carved, 0.7f), 1.2f, a.X, a.Y, b.X, b.Y, 0.3f);
        }
    }

    private static void Paddies(PaperPen pen, float x, float y, float w, float h)
    {
        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                float left = x + (column * w / 3) + (row * 9);
                float top = y + (row * h / 3);
                Color fill = ((row * 2) + column) % 3 == 0 ? Flooded : Crop;
                pen.Block(fill, Carved, 1.7f, new(left, top), new((w / 3) + left - 3, top), new((w / 3) + left + 6, top + (h / 3) - 3), new(left + 9, top + (h / 3) - 3));
                for (int i = 1; i < 4; i++)
                {
                    float line = top + (i * h / 13);
                    pen.Line(new Color(Carved, 0.35f), 1, left + 8 + (i * 2), line, left + (w / 3) - 6 + (i * 2), line, 0.8f);
                }
            }
        }
    }

    private static void Boat(PaperPen pen, float x, float y, float size)
    {
        Vector2 At(float ax, float ay) => new(x + (ax * size), y + (ay * size));
        pen.Block(UiKit.Fresh, Carved, 1.6f, At(-13, -36), At(13, -36), At(15, -9), At(-11, -9));
        pen.Line(new Color(Carved, 0.6f), 1.1f, At(-4, -36).X, At(0, -36).Y, At(-2, -9).X, At(0, -9).Y, 0.3f);
        pen.Line(new Color(Carved, 0.6f), 1.1f, At(5, -36).X, At(0, -36).Y, At(7, -9).X, At(0, -9).Y, 0.3f);
        pen.Block(PaperPictures.Timber, Carved, 1.6f, At(-25, -7), At(26, -9), At(18, 3), At(-17, 3));
    }

    /// <summary>A village: three roofs, a tree and a flag.</summary>
    /// <remarks>
    /// The two flags differ in cut and in value as well as in colour, because the whole question of the map is whose
    /// a village is: a tall pale banner with a disc on it, or a black one, wide and split at its end.
    /// </remarks>
    /// <param name="pen">The pen.</param>
    /// <param name="room">The room above its card.</param>
    /// <param name="held">Who it pays. A village that pays nobody flies nothing.</param>
    /// <param name="which">Tells one village from the next.</param>
    public static void Village(PaperPen pen, Vector2 room, Allegiance held, int which)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float foot = room.Y;
        PaperPictures.PineTree(pen, 116 + (which % 4 * 5), foot, 36);
        PaperPictures.House(pen, 84, foot - 5, 38, PaperPictures.StrawDark);
        PaperPictures.House(pen, 26, foot - 3, 42, which % 3 == 0 ? PaperPictures.StrawDark : null);
        PaperPictures.House(pen, 56, foot, 48, which % 2 == 0 ? PaperPictures.SlateLit : null);

        if (held == Allegiance.None)
        {
            return;
        }

        const float Pole = 164;
        pen.Line(Carved, 3.2f, Pole, 1, Pole, foot, 0.1f);
        if (held == Allegiance.Yours)
        {
            pen.Block(UiKit.Fresh, Carved, 2, new(Pole + 1, 3), new(Pole + 23, 3), new(Pole + 23, foot - 5), new(Pole + 1, foot - 5));
            pen.Box(UiKit.Indigo, Pole + 2, foot - 13, 20, 7);
            pen.Disc(UiKit.Indigo, new Vector2(Pole + 12, 16), 7);
        }
        else
        {
            pen.Block(UiKit.Night, Carved, 2, new(Pole + 1, 3), new(Pole + 50, 4), new(Pole + 38, 15), new(Pole + 50, 27), new(Pole + 1, 28));
            pen.Box(UiKit.BrickLit, Pole + 8, 5, 5, 21);
            pen.Box(UiKit.BrickLit, Pole + 18, 5, 5, 21);
        }
    }

    /// <summary>How far he has pressed a village: one mark for each push it stands, filled for each he has made.</summary>
    /// <param name="pen">The pen.</param>
    /// <param name="room">The room there is for them.</param>
    /// <param name="warning">The pushes he has made.</param>
    /// <param name="levels">The pushes it stands before the next one takes it.</param>
    /// <param name="onNight">Is the card a dark one?</param>
    public static void Pushes(PaperPen pen, Vector2 room, int warning, int levels, bool onNight)
    {
        ArgumentNullException.ThrowIfNull(pen);
        Color line = onNight ? UiKit.PaperInk : UiKit.Ink;
        float every = room.X / Math.Max(1, levels);
        float reach = Math.Min((every / 2) - 2, (room.Y / 2) - 2);
        for (int i = 0; i < levels; i++)
        {
            Vector2 at = new((i + 0.5f) * every, room.Y / 2);
            Vector2[] mark = [at + new Vector2(0, -reach), at + new Vector2(reach, 0), at + new Vector2(0, reach), at + new Vector2(-reach, 0)];
            if (i < warning)
            {
                pen.Fill(onNight ? UiKit.BrickLit : UiKit.Brick, mark);
            }

            pen.Stroke(line, i < warning ? 2.2f : 1.4f, mark, 0.2f, closed: true);
        }
    }

    /// <summary>The school seen from above the road: a wall, a gate, and the hall behind it.</summary>
    public static void Compound(PaperPen pen, Vector2 room)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float w = room.X;
        float foot = room.Y;
        PaperPictures.PineTree(pen, w * 0.10f, foot - 6, 74);
        PaperPictures.PineTree(pen, w * 0.92f, foot - 8, 62);
        pen.Block(UiKit.Surface, Carved, 1.8f, new(w * 0.28f, foot - 44), new(w * 0.72f, foot - 44), new(w * 0.72f, foot - 14), new(w * 0.28f, foot - 14));
        PaperPictures.Tiles(pen, new Rect2(w * 0.20f, foot - 84, w * 0.60f, 42));
        PaperPictures.House(pen, w * 0.80f, foot - 16, 54, PaperPictures.SlateLit);

        // The wall, and the gate in the middle of it with the school's colour on its curtain.
        pen.Block(UiKit.Fresh, Carved, 1.8f, new(w * 0.04f, foot - 24), new(w * 0.97f, foot - 24), new(w * 0.97f, foot), new(w * 0.04f, foot));
        pen.Block(PaperPictures.Slate, Carved, 1.6f, new(w * 0.02f, foot - 29), new(w * 0.99f, foot - 29), new(w * 0.98f, foot - 22), new(w * 0.03f, foot - 22));
        pen.Block(UiKit.Indigo, Carved, 1.8f, new(w * 0.42f, foot - 26), new(w * 0.58f, foot - 26), new(w * 0.58f, foot), new(w * 0.42f, foot));
        PaperSeal.Strike(pen, new Vector2(w * 0.5f, foot - 13), 17, UiKit.Indigo, UiKit.Fresh);
        PaperPictures.Tiles(pen, new Rect2(w * 0.37f, foot - 42, w * 0.26f, 16));
    }

    /// <summary>A name tag on a cord: inked over once the head it is for has been brought in.</summary>
    public static void Tag(PaperPen pen, Vector2 room, bool taken)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float w = room.X;
        float h = room.Y;
        pen.Stroke(UiKit.Brick, 2, [new(w * 0.36f, 0), new(w * 0.5f, h * 0.24f), new(w * 0.64f, 0)], 0.3f);
        pen.Block(
            taken ? UiKit.Ink : PaperPictures.Straw.Lerp(UiKit.Fresh, 0.45f),
            UiKit.Ink,
            2,
            new(w * 0.30f, h * 0.16f), new(w * 0.70f, h * 0.16f), new(w * 0.86f, h * 0.32f), new(w * 0.86f, h * 0.97f), new(w * 0.14f, h * 0.97f), new(w * 0.14f, h * 0.32f));
        pen.Disc(taken ? UiKit.OchreLit : UiKit.Ink, new Vector2(w * 0.5f, h * 0.26f), 2.6f);

        if (taken)
        {
            PaperSeal.Strike(pen, new Vector2(w * 0.5f, h * 0.65f), w * 0.46f, UiKit.Brick, UiKit.Fresh);
        }
        else
        {
            pen.Line(new Color(UiKit.Ink, 0.4f), 1.2f, w * 0.38f, h * 0.42f, w * 0.38f, h * 0.88f, 0.6f);
            pen.Line(new Color(UiKit.Ink, 0.4f), 1.2f, w * 0.60f, h * 0.40f, w * 0.60f, h * 0.86f, 0.6f);
        }
    }
}
