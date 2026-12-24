using Domina.Core.Dojo;
using Godot;

namespace Domina.Game;

/// <summary>
/// The small woodblocks printed on the sheets: a road, a lit window, a bell, a ledger. Each is told the room
/// it has and fills it.
/// </summary>
/// <remarks>
/// They follow the men's own drawing: an ink contour of uneven width, three or four flat tones to a material,
/// the lit side towards the lantern, and carved lines for what a thing is made of. None of them says anything
/// the words beside it do not.
/// </remarks>
public static class PaperPictures
{
    /// <summary>Night sky low over a roof, dyed with the act's own indigo.</summary>
    public static readonly Color Dusk = new(0.235f, 0.290f, 0.392f);

    /// <summary>Pine and far wood.</summary>
    public static readonly Color Pine = new(0.322f, 0.365f, 0.286f);

    /// <summary>The same, on its lit side.</summary>
    public static readonly Color PineLit = new(0.443f, 0.478f, 0.357f);

    /// <summary>Weathered timber.</summary>
    public static readonly Color Timber = new(0.357f, 0.271f, 0.180f);

    /// <summary>Timber with the light on it.</summary>
    public static readonly Color TimberLit = new(0.494f, 0.384f, 0.255f);

    /// <summary>Straw, thatch and rope.</summary>
    public static readonly Color Straw = new(0.761f, 0.643f, 0.404f);

    /// <summary>Straw in its own shade.</summary>
    public static readonly Color StrawDark = new(0.584f, 0.463f, 0.267f);

    /// <summary>Tile, stone and iron.</summary>
    public static readonly Color Slate = new(0.290f, 0.298f, 0.310f);

    /// <summary>The same, lit.</summary>
    public static readonly Color SlateLit = new(0.443f, 0.451f, 0.455f);

    /// <summary>A lamp behind paper.</summary>
    public static readonly Color Lamp = new(0.957f, 0.796f, 0.478f);

    private static Color Ink => UiKit.Ink;

    /// <summary>The boards a notice is nailed to: planks of three tones, their grain and their joints.</summary>
    public static void Planks(PaperPen pen, Rect2 over)
    {
        ArgumentNullException.ThrowIfNull(pen);

        Color[] tones = [new(0.318f, 0.231f, 0.149f), new(0.286f, 0.204f, 0.129f), new(0.345f, 0.255f, 0.169f)];
        Color grain = new(0.176f, 0.118f, 0.071f, 0.75f);
        Color joint = new(0.110f, 0.075f, 0.047f);
        const float Deep = 74;
        int row = 0;

        for (float y = over.Position.Y; y < over.End.Y; y += Deep, row++)
        {
            float height = Math.Min(Deep, over.End.Y - y);
            pen.Box(tones[(row * 2) % 3], over.Position.X, y, over.Size.X, height);

            // The light comes from above, so each board is a shade paler along its upper edge.
            pen.Box(new Color(0.494f, 0.384f, 0.255f, 0.45f), over.Position.X, y + 2, over.Size.X, 2.5f);

            for (int line = 0; line < 5; line++)
            {
                float at = y + 13 + (line * 12.5f);
                if (at > y + height - 5)
                {
                    break;
                }

                List<Vector2> path = [];
                for (float x = over.Position.X; x <= over.End.X; x += 26)
                {
                    float knot = Knot(x, row) * (line - 2) * 5.5f;
                    path.Add(new Vector2(x, Math.Clamp(at + (3.2f * PaperPen.Drift((x * 0.006f) + (row * 31) + (line * 7))) + knot, y + 5, y + height - 4)));
                }

                pen.Stroke(grain, 1.4f, path, 0.8f);
            }

            float split = over.Position.X + (over.Size.X * (0.22f + (0.19f * ((row * 7) % 4))));
            pen.Line(joint, 2.4f, split, y, split, y + height, 0.2f);
            pen.Disc(joint, new Vector2(split - 13, y + (height / 2)), 3.4f);
            pen.Disc(joint, new Vector2(split + 13, y + (height / 2)), 3.4f);
            pen.Line(joint, 3, over.Position.X, y + height, over.End.X, y + height, 0.4f);
        }
    }

    /// <summary>How strongly the grain parts round a knot at one place along a board.</summary>
    private static float Knot(float x, int row)
    {
        float from = MathF.Abs((((x * 0.0021f) + (row * 0.37f)) % 1f) - 0.5f);
        return MathF.Max(0, 1 - (from * 9));
    }

    /// <summary>A pine: a leaning trunk and flat shelves of needles.</summary>
    public static void PineTree(PaperPen pen, float x, float foot, float tall, Color? needles = null)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float width = tall * 0.05f;
        pen.Block(
            Timber, Ink, 1.6f,
            new(x - width, foot), new(x + (tall * 0.06f) - width, foot - (tall * 0.5f)), new(x - (tall * 0.02f), foot - tall),
            new(x + (tall * 0.02f), foot - tall), new(x + (tall * 0.06f) + width, foot - (tall * 0.5f)), new(x + width, foot));

        for (int shelf = 0; shelf < 4; shelf++)
        {
            float up = foot - (tall * (0.42f + (shelf * 0.17f)));
            float wide = tall * (0.38f - (shelf * 0.07f));
            float over = x + (((shelf & 1) == 0 ? 1 : -1) * tall * 0.08f);
            Vector2[] cloud =
            [
                new(over - wide, up), new(over - (wide * 0.72f), up - (tall * 0.06f)), new(over - (wide * 0.3f), up - (tall * 0.075f)),
                new(over, up - (tall * 0.11f)), new(over + (wide * 0.4f), up - (tall * 0.075f)), new(over + (wide * 0.75f), up - (tall * 0.06f)),
                new(over + wide, up), new(over + (wide * 0.3f), up + (tall * 0.03f)), new(over - (wide * 0.4f), up + (tall * 0.028f)),
            ];
            pen.Block(needles ?? Pine, Ink, 1.7f, cloud);
            pen.Stroke(PineLit, tall * 0.022f, [cloud[1] + new Vector2(4, 4), cloud[3] + new Vector2(0, 5), cloud[5] + new Vector2(-6, 4)], 0.4f);
        }
    }

    /// <summary>A ridge with its lit side pale and its other side carved.</summary>
    public static void Peak(PaperPen pen, float x, float foot, float wide, float tall, Color lit, Color shade, Color line, float ink = 2)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float top = foot - tall;
        float lean = wide * 0.06f;
        Vector2 summit = new(x + lean, top);
        Vector2[] left = [new(x - wide, foot), new(x - (wide * 0.62f), foot - (tall * 0.32f)), new(x - (wide * 0.28f), foot - (tall * 0.72f)), summit];
        Vector2[] right = [summit, new(x + (wide * 0.30f), foot - (tall * 0.66f)), new(x + (wide * 0.60f), foot - (tall * 0.36f)), new(x + wide, foot)];
        Vector2[] fall = [summit, new(x + (wide * 0.02f), foot - (tall * 0.70f)), new(x + (wide * 0.15f), foot - (tall * 0.42f)), new(x + (wide * 0.05f), foot - (tall * 0.18f)), new(x + (wide * 0.16f), foot)];

        pen.Fill(lit, [.. left, .. fall.Skip(1)]);
        pen.Fill(shade, [.. right, .. fall.Skip(1).Reverse()]);

        // Carving down the shaded side, following the fall of the ground.
        for (int i = 1; i < 6; i++)
        {
            float along = i / 6f;
            Vector2 from = right[0].Lerp(right[3], along * 0.86f);
            from.Y = foot - (tall * (1 - along) * 0.86f);
            float down = Math.Min(foot - 2 - from.Y, tall * 0.36f);
            if (down > 4)
            {
                pen.Line(line, ink * 0.6f, from.X, from.Y, from.X + (wide * 0.03f), from.Y + down, 0.7f);
            }
        }

        pen.Stroke(line, ink, [.. left, .. right.Skip(1)], 0.55f);
        pen.Stroke(line, ink * 0.55f, fall, 0.6f, tapered: true);
    }

    /// <summary>A house: a thatched hip roof over a wall with a door in it.</summary>
    public static void House(PaperPen pen, float x, float foot, float wide, Color? roof = null, bool lit = false, float ink = 1.5f)
    {
        ArgumentNullException.ThrowIfNull(pen);
        Color thatch = roof ?? Straw;
        float wall = wide * 0.30f;
        float high = wide * 0.40f;
        float half = wide / 2;

        pen.Block(UiKit.Surface, Ink, ink, new(x - (half * 0.74f), foot - wall), new(x + (half * 0.74f), foot - wall), new(x + (half * 0.74f), foot), new(x - (half * 0.74f), foot));
        pen.Box(lit ? Lamp : Timber, x - (wide * 0.08f), foot - (wall * 0.82f), wide * 0.2f, wall * 0.82f);
        pen.Block(
            thatch, Ink, ink,
            new(x - half, foot - wall + 1), new(x - (half * 0.46f), foot - wall - high), new(x + (half * 0.46f), foot - wall - high), new(x + half, foot - wall + 1));
        pen.Fill(
            thatch.Darkened(0.24f),
            new(x + (half * 0.20f), foot - wall), new(x + (half * 0.14f), foot - wall - high + 1), new(x + (half * 0.44f), foot - wall - high + 1), new(x + (half * 0.94f), foot - wall));

        for (int i = -2; i <= 2; i++)
        {
            pen.Line(new Color(Ink, 0.55f), ink * 0.6f, x + (i * half * 0.17f), foot - wall - high + 3, x + (i * half * 0.36f), foot - wall - 2, 0.5f);
        }

        pen.Line(Ink, ink * 1.9f, x - (half * 0.52f), foot - wall - high, x + (half * 0.52f), foot - wall - high, 0.2f);
    }

    /// <summary>The road out: hills, pines, a milestone, and three men on it.</summary>
    public static void Road(PaperPen pen, Vector2 room)
    {
        if (!Room(room, 74))
        {
            return;
        }

        float w = room.X;
        float h = room.Y;
        Color line = new(Ink, 0.85f);
        float foot = h * 0.62f;
        pen.Bokashi(new Color(UiKit.Raised, 0f), UiKit.Raised, 0, 0, w, foot, 5);
        Peak(pen, w * 0.70f, foot, w * 0.24f, h * 0.44f, new Color(0.72f, 0.70f, 0.61f), new Color(0.60f, 0.60f, 0.53f), new Color(Ink, 0.55f), 1.5f);
        Peak(pen, w * 0.47f, foot, w * 0.20f, h * 0.32f, new Color(0.68f, 0.67f, 0.56f), new Color(0.55f, 0.56f, 0.47f), new Color(Ink, 0.6f), 1.5f);
        pen.Fill(new Color(0.70f, 0.66f, 0.50f), new(0, foot), new(w, foot * 0.96f), new(w, h), new(0, h));
        pen.Fill(
            UiKit.Surface,
            new(w * 0.02f, h), new(w * 0.24f, h * 0.86f), new(w * 0.50f, h * 0.78f), new(w * 0.58f, h * 0.70f), new(w * 0.54f, foot),
            new(w * 0.565f, foot), new(w * 0.63f, h * 0.70f), new(w * 0.60f, h * 0.82f), new(w * 0.42f, h * 0.92f), new(w * 0.34f, h));
        pen.Stroke(line, 1.8f, [new(w * 0.02f, h), new(w * 0.24f, h * 0.86f), new(w * 0.50f, h * 0.78f), new(w * 0.58f, h * 0.70f), new(w * 0.54f, foot)], 0.6f);
        pen.Stroke(line, 1.8f, [new(w * 0.34f, h), new(w * 0.42f, h * 0.92f), new(w * 0.60f, h * 0.82f), new(w * 0.63f, h * 0.70f), new(w * 0.565f, foot)], 0.6f);

        for (int i = 0; i < 9; i++)
        {
            float x = w * (0.66f + (i * 0.037f));
            float y = h * (0.74f + (0.07f * (i % 3)));
            pen.Line(new Color(Ink, 0.5f), 1.2f, x, y, x + 14, y, 0.8f);
        }

        PineTree(pen, w * 0.10f, h * 0.88f, h * 0.80f);
        PineTree(pen, w * 0.93f, h * 0.90f, h * 0.70f);
        for (int man = 0; man < 3; man++)
        {
            Walker(pen, w * (0.315f + (man * 0.062f)), h * (0.88f - (man * 0.028f)), h * (0.25f - (man * 0.02f)));
        }
    }

    /// <summary>A man on the road, seen small: a straw hat, indigo cloth, a sheath.</summary>
    private static void Walker(PaperPen pen, float x, float foot, float tall)
    {
        pen.Disc(new Color(Ink, 0.25f), new Vector2(x + 3, foot), tall * 0.24f, 0.25f);
        pen.Block(
            UiKit.Indigo, Ink, 1.3f,
            new(x - (tall * 0.12f), foot - (tall * 0.70f)), new(x + (tall * 0.11f), foot - (tall * 0.70f)), new(x + (tall * 0.17f), foot - (tall * 0.06f)),
            new(x + (tall * 0.04f), foot), new(x - (tall * 0.17f), foot - (tall * 0.03f)));
        pen.Line(Ink, 2.2f, x - (tall * 0.26f), foot - (tall * 0.34f), x + (tall * 0.10f), foot - (tall * 0.50f), 0.2f);
        pen.Block(Straw, Ink, 1.3f, new(x - (tall * 0.24f), foot - (tall * 0.70f)), new(x, foot - tall), new(x + (tall * 0.24f), foot - (tall * 0.70f)));
    }

    /// <summary>A hat and a sword laid down: the head a contract is about, with nobody under it.</summary>
    public static void HatAndSword(PaperPen pen, Vector2 room)
    {
        if (!Room(room, 74))
        {
            return;
        }

        float tall = Math.Min(room.Y, room.X * 0.42f);
        float x = room.X / 2;
        float y = (room.Y + tall) / 2;
        float s = tall / 100f;

        Vector2 At(float ax, float ay) => new(x + (ax * s), y + ((ay - 100) * s));

        pen.Disc(new Color(Ink, 0.16f), At(6, 90), 92 * s, 0.13f);

        // The blade behind, its sheath crossing it.
        pen.Block(new Color(0.80f, 0.79f, 0.74f), Ink, 1.8f, At(-100, 24), At(-20, 58), At(40, 78), At(36, 84), At(-24, 66), At(-96, 32));
        pen.Block(UiKit.Ink, Ink, 1.8f, At(36, 76), At(98, 92), At(95, 101), At(33, 86));
        pen.Block(UiKit.Heading, Ink, 1.6f, At(31, 70), At(40, 73), At(35, 91), At(26, 88));
        for (int i = 0; i < 5; i++)
        {
            Vector2 at = At(50 + (i * 10), 84.5f + (i * 2.4f));
            pen.FillRound(Straw, [at + new Vector2(-3 * s, 0), at + new Vector2(0, -3 * s), at + new Vector2(3 * s, 0), at + new Vector2(0, 3 * s)]);
        }

        // The hat: a wide cone woven in rings and spokes.
        Vector2 top = At(-8, 6);
        Vector2[] rim = [At(-78, 58), At(-52, 72), At(-8, 78), At(38, 71), At(62, 56)];
        pen.Fill(Straw, [top, .. rim.Reverse()]);
        pen.Fill(StrawDark, top, At(62, 56), At(38, 71), At(4, 77.5f));
        for (int i = 1; i < 8; i++)
        {
            float along = i / 8f * 4;
            int from = Math.Min(3, (int)along);
            pen.Stroke(new Color(Ink, 0.55f), 1.1f, [top, rim[from].Lerp(rim[from + 1], along - from)], 0.5f);
        }

        foreach (float ring in new[] { 0.34f, 0.58f, 0.80f })
        {
            pen.Stroke(new Color(Ink, 0.6f), 1.2f, [.. rim.Select(at => top.Lerp(at, ring))], 0.5f);
        }

        pen.Stroke(Ink, 2.6f, [top, .. rim, top], 0.5f);
        pen.Stroke(UiKit.Brick, 3f * s, [At(-52, 72), At(-44, 90), At(-54, 99)], 0.4f, tapered: true);
        pen.Stroke(UiKit.Brick, 3f * s, [At(38, 71), At(30, 88), At(18, 96)], 0.4f, tapered: true);
    }

    /// <summary>What a house of the province is known by: the clerk's brush, the guild's scales, the temple's gate.</summary>
    public static void PatronMark(PaperPen pen, Vector2 room, Patron who)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float s = Math.Min(room.X, room.Y) / 48f;
        Vector2 At(float x, float y) => new(x * s, y * s);

        pen.FillRound(UiKit.Mount, PaperPen.Deckled(new Rect2(0, 0, 48 * s, 48 * s), 1.5f, 5));
        pen.Stroke(Ink, 1.6f, [At(1, 1), At(47, 1), At(47, 47), At(1, 47)], 0.4f, closed: true);

        switch (who)
        {
            case Patron.Clerk:
                pen.Block(UiKit.Fresh, Ink, 1.2f, At(8, 13), At(30, 9), At(33, 35), At(11, 39));
                for (int i = 0; i < 4; i++)
                {
                    pen.Line(Ink, 1.6f, (13 + (i * 5)) * s, (16 - (i * 0.8f)) * s, (14.5f + (i * 5)) * s, (33 - (i * 3)) * s, 0.8f);
                }

                pen.Block(TimberLit, Ink, 1.2f, At(39, 6), At(43, 8), At(33, 31), At(30, 29));
                pen.Fill(Ink, At(33.5f, 31), At(29.5f, 29), At(26, 40));
                break;
            case Patron.Guild:
                pen.Line(Timber, 2.6f * s, 24 * s, 7 * s, 24 * s, 40 * s, 0.1f);
                pen.Line(Ink, 2.2f * s, 7 * s, 13 * s, 41 * s, 13 * s, 0.1f);
                foreach (float side in new[] { 10f, 38f })
                {
                    pen.Line(Ink, 1, side * s, 13 * s, (side - 6) * s, 29 * s, 0.2f);
                    pen.Line(Ink, 1, side * s, 13 * s, (side + 6) * s, 29 * s, 0.2f);
                    pen.Block(UiKit.Heading, Ink, 1.2f, At(side - 7, 29), At(side + 7, 29), At(side + 4, 34), At(side - 4, 34));
                }

                pen.Block(TimberLit, Ink, 1.2f, At(14, 40), At(34, 40), At(36, 44), At(12, 44));
                break;
            default:
                pen.Block(UiKit.Brick, Ink, 1.3f, At(12, 16), At(16.5f, 16), At(15.5f, 43), At(10, 43));
                pen.Block(UiKit.Brick, Ink, 1.3f, At(31.5f, 16), At(36, 16), At(38, 43), At(32.5f, 43));
                pen.Block(UiKit.Brick, Ink, 1.3f, At(9, 21), At(39, 21), At(39, 25), At(9, 25));
                pen.Block(Ink, Ink, 1.3f, At(4, 7), At(14, 10), At(34, 10), At(44, 7), At(42, 14), At(6, 14));
                break;
        }
    }

    /// <summary>What a branch of the school builds.</summary>
    public static void BranchMark(PaperPen pen, Vector2 room, SchoolBranch branch)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float s = Math.Min(room.X, room.Y) / 48f;
        Vector2 At(float x, float y) => new(x * s, y * s);

        switch (branch)
        {
            case SchoolBranch.Training:
                pen.Block(TimberLit, Ink, 1.6f, At(19, 8), At(29, 8), At(30, 45), At(18, 45));
                pen.Block(Straw, Ink, 1.6f, At(15, 12), At(33, 12), At(33, 30), At(15, 30));
                for (int i = 0; i < 4; i++)
                {
                    pen.Line(Ink, 1.3f, 15 * s, (15.5f + (i * 4)) * s, 33 * s, (14 + (i * 4)) * s, 0.6f);
                }

                pen.Line(Ink, 2.4f, 6 * s, 45 * s, 42 * s, 45 * s, 0.4f);
                break;
            case SchoolBranch.Infirmary:
                pen.Block(UiKit.Fresh, Ink, 1.6f, At(9, 24), At(39, 24), At(33, 42), At(15, 42));
                pen.Fill(UiKit.Pressed, At(28, 25), At(38, 25), At(32, 41), At(25, 41));
                pen.Block(TimberLit, Ink, 1.5f, At(31, 5), At(36, 8), At(27, 26), At(22, 25));
                pen.Stroke(PineLit, 3 * s, [At(12, 24), At(9, 14), At(15, 8)], 0.4f, tapered: true);
                pen.Stroke(Pine, 3 * s, [At(16, 24), At(18, 14), At(23, 11)], 0.4f, tapered: true);
                break;
            case SchoolBranch.Steward:
                foreach ((float x, float y) in new[] { (15f, 34f), (33f, 34f), (24f, 18f) })
                {
                    pen.Block(Straw, Ink, 1.6f, At(x - 9, y - 6), At(x - 6, y - 8), At(x + 6, y - 8), At(x + 9, y - 6), At(x + 9, y + 6), At(x + 6, y + 8), At(x - 6, y + 8), At(x - 9, y + 6));
                    pen.Line(Ink, 1.6f, (x - 4) * s, (y - 8) * s, (x - 4) * s, (y + 8) * s, 0.2f);
                    pen.Line(Ink, 1.6f, (x + 4) * s, (y - 8) * s, (x + 4) * s, (y + 8) * s, 0.2f);
                }

                break;
            case SchoolBranch.Equipment:
                pen.Block(Slate, Ink, 1.6f, At(8, 24), At(40, 24), At(36, 32), At(30, 33), At(32, 44), At(16, 44), At(18, 33), At(12, 31));
                pen.Line(SlateLit, 2 * s, 11 * s, 26 * s, 37 * s, 26 * s, 0.2f);
                pen.Block(TimberLit, Ink, 1.4f, At(24, 16), At(44, 6), At(45, 9), At(26, 20));
                pen.Block(SlateLit, Ink, 1.6f, At(16, 10), At(25, 7), At(29, 20), At(20, 23));
                break;
            case SchoolBranch.Support:
                pen.Block(Slate, Ink, 1.6f, At(8, 20), At(40, 20), At(37, 36), At(30, 41), At(18, 41), At(11, 36));
                pen.Block(TimberLit, Ink, 1.6f, At(6, 15), At(42, 15), At(42, 20), At(6, 20));
                pen.Stroke(Ink, 1.8f, [At(18, 11), At(15, 7), At(19, 3)], 0.4f, tapered: true);
                pen.Stroke(Ink, 1.8f, [At(29, 11), At(26, 7), At(30, 3)], 0.4f, tapered: true);
                pen.Line(Ink, 2.2f, 14 * s, 45 * s, 34 * s, 45 * s, 0.4f);
                break;
            case SchoolBranch.Class:
                pen.Stroke(Ink, 5 * s, [At(8, 42), At(40, 6)], 0.1f);
                pen.Stroke(TimberLit, 3 * s, [At(8, 42), At(40, 6)], 0.1f);
                pen.Stroke(Ink, 5 * s, [At(40, 42), At(8, 6)], 0.1f);
                pen.Stroke(SlateLit, 3 * s, [At(40, 42), At(8, 6)], 0.1f);
                pen.Block(UiKit.Brick, Ink, 1.4f, At(19, 21), At(29, 21), At(29, 28), At(19, 28));
                break;
            default:
                House(pen, 24 * s, 43 * s, 42 * s, SlateLit, lit: true);
                break;
        }
    }

    /// <summary>A paper lantern hung from its top.</summary>
    public static void Lantern(PaperPen pen, Vector2 top, float tall, bool lit)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float half = tall * 0.34f;
        Color skin = lit ? Lamp : UiKit.NightEdge.Lightened(0.06f);
        Color shade = lit ? new Color(0.878f, 0.588f, 0.275f) : UiKit.NightEdge;
        Vector2 middle = top + new Vector2(0, tall * 0.5f);
        List<Vector2> body = [];
        for (int i = 0; i < 24; i++)
        {
            float turn = i * MathF.Tau / 24;
            body.Add(middle + new Vector2(MathF.Cos(turn) * half, Math.Clamp(MathF.Sin(turn) * tall * 0.46f, -tall * 0.38f, tall * 0.38f)));
        }

        pen.FillRound(skin, body);
        pen.Fill(shade, [.. body.Where((_, i) => i is <= 5 or >= 19).OrderBy(at => at.Y), middle + new Vector2(half * 0.45f, tall * 0.36f), middle + new Vector2(half * 0.55f, 0), middle + new Vector2(half * 0.45f, -tall * 0.36f)]);
        for (int i = -2; i <= 2; i++)
        {
            float y = middle.Y + (i * tall * 0.13f);
            float reach = half * MathF.Sqrt(Math.Max(0, 1 - MathF.Pow(i * 0.13f / 0.46f, 2)));
            pen.Line(new Color(Ink, lit ? 0.5f : 0.8f), 1.2f, middle.X - reach, y, middle.X + reach, y, 0.4f);
        }

        pen.Stroke(lit ? Ink : UiKit.NightMuted.Darkened(0.4f), 1.8f, body, 0.4f, closed: true);
        pen.Block(Ink, Ink, 1, new(top.X - (half * 0.5f), top.Y + (tall * 0.03f)), new(top.X + (half * 0.5f), top.Y + (tall * 0.03f)), new(top.X + (half * 0.5f), top.Y + (tall * 0.12f)), new(top.X - (half * 0.5f), top.Y + (tall * 0.12f)));
        pen.Block(Ink, Ink, 1, new(top.X - (half * 0.5f), top.Y + (tall * 0.88f)), new(top.X + (half * 0.5f), top.Y + (tall * 0.88f)), new(top.X + (half * 0.5f), top.Y + (tall * 0.97f)), new(top.X - (half * 0.5f), top.Y + (tall * 0.97f)));
    }

    /// <summary>The bell that calls the bouts, and a lantern for each: lit up to the one that is next.</summary>
    public static void BellAndLanterns(PaperPen pen, Vector2 room, int bout, int bouts)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float w = room.X;
        float h = room.Y;
        float beam = h * 0.08f;
        pen.Block(Timber, Ink, 2.4f, new(0, beam), new(w, beam), new(w, beam + (h * 0.10f)), new(0, beam + (h * 0.10f)));
        pen.Line(TimberLit, 2.4f, 4, beam + 5, w - 4, beam + 5, 0.4f);

        float bellRoom = Math.Min(w * 0.34f, h);
        Vector2 at = new(bellRoom * 0.56f, beam + (h * 0.10f));
        float s = h * 0.80f / 100f;
        Vector2 B(float x, float y) => at + new Vector2(x * s, y * s);
        pen.Line(Straw, 4, at.X, at.Y, at.X, at.Y + (12 * s), 0.1f);
        Color bronze = new(0.318f, 0.349f, 0.290f);
        pen.Block(bronze, Ink, 2.4f, B(-20, 12), B(20, 12), B(28, 28), B(30, 78), B(35, 90), B(-35, 90), B(-30, 78), B(-28, 28));
        pen.Fill(bronze.Darkened(0.35f), B(6, 13), B(19, 13), B(27, 28), B(29, 78), B(34, 89), B(14, 89), B(11, 40));
        pen.Fill(new Color(0.529f, 0.553f, 0.439f), B(-24, 30), B(-17, 30), B(-20, 78), B(-26, 78));
        foreach (float y in new[] { 30f, 58f, 78f })
        {
            pen.Line(Ink, 1.8f, at.X - (30 * s), at.Y + (y * s), at.X + (30 * s), at.Y + (y * s), 0.3f);
        }

        for (int i = 0; i < 6; i++)
        {
            pen.Disc(Ink, B(-17 + (i % 3 * 12), 38 + (i / 3 * 10)), 2.2f * s);
        }

        float step = (w - bellRoom) / Math.Max(1, bouts);
        for (int i = 0; i < bouts; i++)
        {
            Vector2 hung = new(bellRoom + (step * (i + 0.5f)), beam + (h * 0.10f));
            float drop = h * (i == bout - 1 ? 0.16f : 0.09f);
            float tall = Math.Min(h * (i == bout - 1 ? 0.60f : 0.48f), step * 1.35f);
            pen.Line(UiKit.NightMuted, 1.6f, hung.X, hung.Y, hung.X, hung.Y + drop, 0.1f);
            Lantern(pen, hung + new Vector2(0, drop), tall, lit: i < bout);
        }
    }

    /// <summary>A ledger bound with thread, its slot written on the label.</summary>
    public static void Ledger(PaperPen pen, Vector2 room, bool written)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float w = room.X - 8;
        float h = room.Y - 8;
        Color cover = written ? UiKit.Indigo : UiKit.Pressed;
        Color thread = written ? UiKit.Fresh : UiKit.Muted;
        pen.Box(new Color(Ink, 0.45f), 7, 7, w, h);
        for (int page = 3; page > 0; page--)
        {
            pen.Block(UiKit.Fresh, new Color(Ink, 0.6f), 1, new(page * 1.6f, page * 1.6f), new(w + (page * 1.6f), page * 1.6f), new(w + (page * 1.6f), h + (page * 1.6f)), new(page * 1.6f, h + (page * 1.6f)));
        }

        pen.Block(cover, Ink, 2, Vector2.Zero, new(w, 0), new(w, h), new(0, h));
        pen.Hatch(new Color(written ? UiKit.IndigoInk : Ink, 0.10f), new Rect2(2, 2, w - 4, h - 4), 7);
        float spine = w * 0.15f;
        pen.Line(thread, 1.8f, spine, 0, spine, h, 0.15f);
        for (int i = 1; i <= 4; i++)
        {
            pen.Line(thread, 1.8f, 0, h * i / 5, spine, h * i / 5, 0.15f);
        }

        pen.Block(UiKit.Fresh, Ink, 1.4f, new(w * 0.36f, h * 0.12f), new(w * 0.78f, h * 0.12f), new(w * 0.78f, h * 0.62f), new(w * 0.36f, h * 0.62f));
        if (written)
        {
            PaperSeal.Strike(pen, new Vector2(w * 0.57f, h * 0.80f), h * 0.20f, UiKit.Brick, UiKit.Fresh);
        }
    }

    /// <summary>A tiled roof seen from the front: a ridge, rows of tiles, turned-up ends.</summary>
    public static void Tiles(PaperPen pen, Rect2 at)
    {
        ArgumentNullException.ThrowIfNull(pen);
        float x = at.Position.X;
        float y = at.Position.Y;
        float w = at.Size.X;
        float h = at.Size.Y;
        Vector2[] roof = [new(x + (w * 0.10f), y), new(x + (w * 0.90f), y), new(x + (w * 0.97f), y + (h * 0.62f)), new(x + w, y + (h * 0.80f)), new(x + (w * 0.98f), y + h), new(x + (w * 0.02f), y + h), new(x, y + (h * 0.80f)), new(x + (w * 0.03f), y + (h * 0.62f))];
        pen.Fill(Slate, roof);
        pen.Fill(SlateLit, new(x + (w * 0.10f), y), new(x + (w * 0.48f), y), new(x + (w * 0.45f), y + (h * 0.35f)), new(x + (w * 0.065f), y + (h * 0.35f)));
        for (int i = 1; i < 17; i++)
        {
            float t = i / 17f;
            pen.Line(new Color(Ink, 0.75f), 1.6f, x + (w * Mathf.Lerp(0.10f, 0.90f, t)), y, x + (w * Mathf.Lerp(0.02f, 0.98f, t)), y + (h * 0.88f), 0.4f);
        }

        foreach (float t in new[] { 0.34f, 0.64f })
        {
            pen.Line(new Color(Ink, 0.6f), 1.4f, x + (w * Mathf.Lerp(0.10f, 0.02f, t)), y + (h * t), x + (w * Mathf.Lerp(0.90f, 0.98f, t)), y + (h * t), 0.6f);
        }

        pen.Box(Timber.Darkened(0.2f), x + (w * 0.02f), y + (h * 0.86f), w * 0.96f, h * 0.13f);
        pen.Stroke(Ink, 2.6f, roof, 0.45f, closed: true);
        pen.Block(Slate.Darkened(0.2f), Ink, 2, new(x + (w * 0.07f), y - (h * 0.12f)), new(x + (w * 0.93f), y - (h * 0.12f)), new(x + (w * 0.91f), y + (h * 0.09f)), new(x + (w * 0.09f), y + (h * 0.09f)));
    }

    /// <summary>The rod a scroll hangs by, or the one that weighs its foot.</summary>
    public static void Rod(PaperPen pen, Vector2 at, float wide)
    {
        ArgumentNullException.ThrowIfNull(pen);
        pen.Block(TimberLit, Ink, 1.8f, at + new Vector2(4, 3), at + new Vector2(wide - 4, 3), at + new Vector2(wide - 4, 17), at + new Vector2(4, 17));
        pen.Line(new Color(Ink, 0.5f), 1.4f, at.X + 14, at.Y + 12, at.X + wide - 14, at.Y + 12, 0.6f);
        foreach (float x in new[] { 0f, wide - 13 })
        {
            pen.Block(UiKit.Ink, UiKit.Heading, 1.6f, at + new Vector2(x, 0), at + new Vector2(x + 13, 0), at + new Vector2(x + 13, 20), at + new Vector2(x, 20));
        }
    }

    /// <summary>What a store is, in a mark the size of a letter.</summary>
    public static void StoreMark(PaperPen pen, Vector2 room, string store)
    {
        ArgumentNullException.ThrowIfNull(pen);
        ArgumentNullException.ThrowIfNull(store);
        float s = Math.Min(room.X, room.Y) / 24f;
        Vector2 At(float x, float y) => new(x * s, y * s);
        Color line = UiKit.PaperInk;

        if (store.StartsWith("gold", StringComparison.Ordinal))
        {
            pen.Disc(UiKit.OchreLit, At(12, 12), 10 * s);
            pen.Ring(UiKit.Heading.Darkened(0.4f), At(12, 12), 8 * s, 1.2f * s);
            pen.Box(UiKit.Night, 8.6f * s, 8.6f * s, 6.8f * s, 6.8f * s);
        }
        else if (store.StartsWith("rice", StringComparison.Ordinal))
        {
            pen.Fill(Straw, At(2, 8), At(5, 5), At(19, 5), At(22, 8), At(22, 17), At(19, 20), At(5, 20), At(2, 17));
            foreach (float x in new[] { 7f, 12f, 17f })
            {
                pen.Line(UiKit.Night, 1.8f * s, x * s, 4 * s, x * s, 21 * s, 0.2f);
            }
        }
        else if (store.StartsWith("water", StringComparison.Ordinal))
        {
            pen.Stroke(line, 1.8f * s, [At(5, 10), At(7, 3), At(17, 3), At(19, 10)], 0.2f);
            pen.Fill(TimberLit, At(3, 9), At(21, 9), At(19, 21), At(5, 21));
            pen.Fill(UiKit.IndigoInk, At(3, 9), At(21, 9), At(20.5f, 12), At(3.5f, 12));
            pen.Line(UiKit.Night, 1.8f * s, 4 * s, 16 * s, 20 * s, 16 * s, 0.2f);
        }
        else
        {
            pen.Fill(line, At(2, 11), At(22, 11), At(18, 21), At(6, 21));
            pen.Stroke(TimberLit.Lightened(0.15f), 3.2f * s, [At(12, 12), At(18, 2)], 0.1f);
            pen.Stroke(PineLit.Lightened(0.15f), 3 * s, [At(8, 11), At(5, 3)], 0.4f, tapered: true);
        }
    }

    /// <summary>A line carried round its points without a corner, as a brush would carry it.</summary>
    public static List<Vector2> Smooth(IReadOnlyList<Vector2> through, int cuts = 10)
    {
        ArgumentNullException.ThrowIfNull(through);
        List<Vector2> path = [];
        for (int i = 0; i + 1 < through.Count; i++)
        {
            Vector2 before = through[Math.Max(0, i - 1)];
            Vector2 after = through[Math.Min(through.Count - 1, i + 2)];
            for (int c = 0; c < cuts; c++)
            {
                path.Add(through[i].CubicInterpolate(through[i + 1], before, after, c / (float)cuts));
            }
        }

        path.Add(through[^1]);
        return path;
    }

    /// <summary>Is there room for the drawing to be one? Smaller than this it is a smudge, and is left out.</summary>
    private static bool Room(Vector2 room, float least) => room.Y >= least && room.X >= least * 1.6f;
}
