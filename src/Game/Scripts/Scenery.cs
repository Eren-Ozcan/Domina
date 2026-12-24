using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The knives of the woodblock: outlines, stepped gradation, and the carved pattern each material is told by.
/// </summary>
/// <remarks>
/// The yard and the field are cut with the same ones, so that a post in one is a post in the other. A pattern is
/// a handful of marks and not a texture: tile is ribs and courses, wood is seams and grain, straw is short cuts
/// tied with cord.
/// </remarks>
public static class Scenery
{
    // ── Outlines ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>A rectangle, as the polygon it is.</summary>
    public static Vector2[] Rect(float x, float y, float wide, float high) =>
        [new(x, y), new(x + wide, y), new(x + wide, y + high), new(x, y + high)];

    /// <summary>A polygon written out as x, y, x, y.</summary>
    public static Vector2[] Points(params float[] pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        Vector2[] points = new Vector2[pairs.Length / 2];

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(pairs[i * 2], pairs[(i * 2) + 1]);
        }

        return points;
    }

    /// <summary>An ellipse; with a rough edge it is a patch of light, a puddle or a stone.</summary>
    public static Vector2[] Oval(float x, float y, float wide, float high, float rough = 0f, int seed = 0, int sides = 30)
    {
        Vector2[] points = new Vector2[sides];

        for (int i = 0; i < sides; i++)
        {
            float angle = Mathf.Tau * i / sides;
            float far = 1f + (rough * (SceneryCarving.Roll(seed, i) - 0.5f) * 2f);
            points[i] = new Vector2(x + (Mathf.Cos(angle) * wide * far), y + (Mathf.Sin(angle) * high * far));
        }

        return points;
    }

    /// <summary>A bent line from one point to another, drawn towards a third.</summary>
    public static Vector2[] Curve(Vector2 from, Vector2 past, Vector2 to, int steps = 9)
    {
        Vector2[] line = new Vector2[steps + 1];

        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            line[i] = from.Lerp(past, t).Lerp(past.Lerp(to, t), t);
        }

        return line;
    }

    /// <summary>The outline of a line with a width to it.</summary>
    public static Vector2[] Band(Vector2[] line, float from, float to)
    {
        ArgumentNullException.ThrowIfNull(line);
        Vector2[] outline = new Vector2[line.Length * 2];

        for (int i = 0; i < line.Length; i++)
        {
            Vector2 way = (line[Math.Min(i + 1, line.Length - 1)] - line[Math.Max(i - 1, 0)]).Normalized();
            Vector2 side = way.Orthogonal() * (Mathf.Lerp(from, to, i / (float)(line.Length - 1)) / 2);
            outline[i] = line[i] + side;
            outline[^(i + 1)] = line[i] - side;
        }

        return outline;
    }

    /// <summary>A short flat mark: the cheapest cut there is, used by the hundred.</summary>
    public static void Sliver(SceneryBlock block, Color colour, float x, float y, float length, float thick) =>
        block.Fill(colour, [new(x, y), new(x + (length * 0.35f), y - thick), new(x + length, y), new(x + (length * 0.6f), y + thick)]);

    // ── Gradation and light ──────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Bokashi: one colour wiped into another in steps, each step's edge wandering and broken by slivers.
    /// </summary>
    public static void Bokashi(
        SceneryBlock block, float left, float right, float top, float bottom, Color from, Color to, int steps, int seed)
    {
        ArgumentNullException.ThrowIfNull(block);
        float deep = (bottom - top) / steps;
        float sway = Mathf.Min(deep * 0.35f, 9f);

        for (int step = 0; step < steps; step++)
        {
            Color colour = from.Lerp(to, SceneryCarving.Step(step, steps));
            float y = top + (step * deep);

            if (step == 0)
            {
                block.Box(colour, left, y, right - left, bottom - y);
                continue;
            }

            List<Vector2> edge = [];
            for (float x = left; x <= right + 90; x += 90)
            {
                edge.Add(new Vector2(x, y + ((SceneryCarving.Wander(seed + step, x / 330f) - 0.5f) * 2 * sway)));
            }

            edge.Add(new Vector2(edge[^1].X, bottom));
            edge.Add(new Vector2(left, bottom));
            block.Fill(colour, [.. edge]);

            // The wipe is broken where two steps meet: a few slivers of the lower colour lie in the upper.
            int marks = (int)((right - left) / 64f);
            for (int i = 0; i < marks; i++)
            {
                float x = left + ((right - left) * SceneryCarving.Roll(seed + step, i + 900));
                float up = SceneryCarving.Roll(seed + step, i + 5900) * Mathf.Min(deep * 0.7f, 26f);
                float length = SceneryCarving.Between(seed + step, i + 9900, 30, 120);
                Sliver(block, colour, x, y - up - (sway * 0.4f), length, 1.3f);
            }
        }
    }

    /// <summary>Light lying on the ground: a few flat ovals, one inside another, each a step brighter.</summary>
    public static void Light(
        SceneryBlock block, float x, float y, float wide, float high, Color colour, float strength, int steps = 4)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();

        for (int i = 0; i < steps; i++)
        {
            float share = 1f - (i / (float)steps * 0.82f);
            block.Fill(
                new Color(colour, strength / steps),
                Oval(x, y, wide * share, high * share, 0.045f, seed + i, 44));
        }
    }

    /// <summary>The hard shadow a thing throws on the ground, down and to the right.</summary>
    public static void Shadow(SceneryBlock block, float x, float y, float wide, float reach, float lean = 46f)
    {
        ArgumentNullException.ThrowIfNull(block);
        block.Fill(new Color(SceneryInk.Sumi, 0.42f), Points(
            x, y - 3, x + wide, y - 3, x + wide + lean, y + reach, x + lean + (wide * 0.12f), y + reach + 3));
    }

    // ── Wood ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A squared timber: body, the side in the light, the side away, a little grain, the contour.</summary>
    public static void Timber(SceneryBlock block, float x, float y, float wide, float high, float ink = 2.6f, bool deep = false)
    {
        ArgumentNullException.ThrowIfNull(block);
        Color body = deep ? SceneryInk.WoodDark : SceneryInk.Wood;
        Color lit = deep ? SceneryInk.Wood : SceneryInk.WoodLit;
        Color away = deep ? SceneryInk.WoodDeep : SceneryInk.WoodDark;
        int seed = block.NextSeed();
        block.Box(body, x, y, wide, high);

        if (high > wide)
        {
            block.Box(away, x, y, wide * 0.32f, high);
            block.Box(lit, x + (wide * 0.74f), y, wide * 0.26f, high);

            for (int i = 0; i < 3; i++)
            {
                float at = x + (wide * (0.3f + (0.17f * i)));
                float from = y + (high * SceneryCarving.Between(seed, i, 0.04f, 0.4f));
                float to = from + (high * SceneryCarving.Between(seed, i + 9, 0.25f, 0.5f));
                block.Bend(away, 1.3f, new(at, from), new(at + 2.5f, (from + to) / 2), new(at, Mathf.Min(to, y + high - 3)));
            }
        }
        else
        {
            block.Box(lit, x, y, wide, high * 0.28f);
            block.Box(away, x, y + (high * 0.72f), wide, high * 0.28f);

            for (int i = 0; i < 3; i++)
            {
                float at = y + (high * (0.36f + (0.14f * i)));
                float from = x + (wide * SceneryCarving.Between(seed, i, 0.03f, 0.5f));
                float to = from + (wide * SceneryCarving.Between(seed, i + 9, 0.2f, 0.45f));
                block.Bend(away, 1.3f, new(from, at), new((from + to) / 2, at + 1.6f), new(Mathf.Min(to, x + wide - 3), at));
            }
        }

        block.Ink(SceneryInk.Sumi, ink, Rect(x, y, wide, high), closed: true);
    }

    /// <summary>A wall of boards, each its own tone, with seams and grain.</summary>
    public static void Planks(
        SceneryBlock block, float x, float y, float wide, float high, int count, bool upright, Color lit, Color body, Color away)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();

        for (int i = 0; i < count; i++)
        {
            float tone = SceneryCarving.Roll(seed, i);
            Color colour = tone < 0.33f ? body.Lerp(away, 0.45f) : tone > 0.74f ? body.Lerp(lit, 0.4f) : body;
            float at = i / (float)count;
            float share = 1f / count;

            if (upright)
            {
                float left = x + (wide * at);
                float each = wide * share;
                block.Box(colour, left, y, each, high);

                for (int g = 0; g < 2; g++)
                {
                    float line = left + (each * SceneryCarving.Between(seed, (i * 7) + g + 50, 0.22f, 0.8f));
                    float from = y + (high * SceneryCarving.Between(seed, (i * 7) + g + 150, 0.03f, 0.5f));
                    float to = Mathf.Min(y + high - 4, from + (high * 0.42f));
                    block.Bend(away, 1.1f, new(line, from), new(line + 3, (from + to) / 2), new(line - 1, to));
                }

                if (i > 0)
                {
                    block.Ink(SceneryInk.Sumi, 1.7f, [new(left, y), new(left, y + high)]);
                }
            }
            else
            {
                float top = y + (high * at);
                float each = high * share;
                block.Box(colour, x, top, wide, each);
                block.Box(colour.Lerp(lit, 0.5f), x, top + 1, wide, Mathf.Max(1.4f, each * 0.12f));

                for (int g = 0; g < 2; g++)
                {
                    float line = top + (each * SceneryCarving.Between(seed, (i * 7) + g + 50, 0.3f, 0.82f));
                    float from = x + (wide * SceneryCarving.Between(seed, (i * 7) + g + 150, 0.03f, 0.55f));
                    float to = Mathf.Min(x + wide - 4, from + (wide * 0.38f));
                    block.Bend(away, 1.1f, new(from, line), new((from + to) / 2, line + 2), new(to, line));
                }

                if (i > 0)
                {
                    block.Ink(SceneryInk.Sumi, 1.7f, [new(x, top), new(x + wide, top)]);
                }
            }
        }

        block.Ink(SceneryInk.Sumi, 2.4f, Rect(x, y, wide, high), closed: true);
    }

    // ── Roofs ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One slope of a roof seen from the front, sagging to its eaves and turned up at the corners.</summary>
    /// <param name="Left">The left end of the eaves.</param>
    /// <param name="Right">The right end of the eaves.</param>
    /// <param name="RidgeLeft">The left end of the ridge.</param>
    /// <param name="RidgeRight">The right end of the ridge.</param>
    /// <param name="Turned">How far the corners are turned up.</param>
    public readonly record struct Slope(Vector2 Left, Vector2 Right, Vector2 RidgeLeft, Vector2 RidgeRight, float Turned)
    {
        /// <summary>A place on it: across from the left, and down from the ridge, both 0 to 1.</summary>
        public Vector2 At(float across, float down)
        {
            Vector2 ridge = RidgeLeft.Lerp(RidgeRight, across);
            Vector2 eave = Left.Lerp(Right, across);
            float corner = Mathf.Pow(Mathf.Abs((2 * across) - 1), 5f);
            return new Vector2(
                Mathf.Lerp(ridge.X, eave.X, Mathf.Pow(down, 1.45f)),
                Mathf.Lerp(ridge.Y, eave.Y, down) - (Turned * corner * down * down));
        }

        /// <summary>Its whole outline.</summary>
        public Vector2[] Outline()
        {
            List<Vector2> outline = [];

            for (int i = 0; i <= 8; i++)
            {
                outline.Add(At(0, 1 - (i / 8f)));
            }

            for (int i = 1; i <= 8; i++)
            {
                outline.Add(At(1, i / 8f));
            }

            for (int i = 15; i > 0; i--)
            {
                outline.Add(At(i / 16f, 1));
            }

            return [.. outline];
        }
    }

    /// <summary>A tiled roof: ribs running down it, courses across them, round ends along the eaves, a ridge.</summary>
    public static void TileRoof(SceneryBlock block, Slope slope, int ribs, int courses, float ridge, float ink = 3f)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();

        for (int rib = 0; rib < ribs; rib++)
        {
            float from = rib / (float)ribs;
            float to = (rib + 1) / (float)ribs;

            for (int row = 0; row < 3; row++)
            {
                float light = ((from * 0.7f) + (row * 0.22f)) + ((SceneryCarving.Roll(seed, (rib * 5) + row) - 0.5f) * 0.35f);
                Color tone = light < 0.36f ? SceneryInk.TileDark.Lerp(SceneryInk.Tile, 0.55f)
                    : light < 0.82f ? SceneryInk.Tile
                    : SceneryInk.Tile.Lerp(SceneryInk.TileLit, 0.42f);
                float top = row / 3f;
                float low = (row + 1) / 3f;
                float half = (top + low) / 2;
                block.Fill(tone, slope.At(from, top), slope.At(to, top), slope.At(to, half), slope.At(to, low), slope.At(from, low), slope.At(from, half));
            }

            for (int row = 1; row <= courses; row++)
            {
                float down = row / (float)(courses + 1);
                Vector2 a = slope.At(from, down);
                Vector2 b = slope.At(to, down);
                block.Ink(SceneryInk.TileDark, 1.2f, [a, ((a + b) / 2) + new Vector2(0, 2.4f), b]);
            }
        }

        for (int rib = 0; rib <= ribs; rib++)
        {
            Vector2[] line = [.. Enumerable.Range(0, 7).Select(i => slope.At(rib / (float)ribs, i / 6f))];
            block.Ink(SceneryInk.Sumi, 2.5f, line);
            block.Ink(new Color(SceneryInk.TileLit, 0.8f), 1.3f, [.. line.Select(point => point + new Vector2(2.1f, 0))]);
        }

        block.Ink(SceneryInk.Sumi, ink, slope.Outline(), closed: true);

        // The round ends of the ribs are what makes it tile and not planks, even from across the yard.
        float size = Mathf.Clamp((slope.Right.X - slope.Left.X) / ribs * 0.3f, 2.6f, 6.5f);
        for (int rib = 0; rib <= ribs; rib++)
        {
            Vector2 end = slope.At(rib / (float)ribs, 1) + new Vector2(0, size * 0.55f);
            block.Fill(SceneryInk.Sumi, Oval(end.X, end.Y, size + 1.5f, size + 1.5f, sides: 12));
            block.Fill(SceneryInk.Tile, Oval(end.X, end.Y, size, size, sides: 12));
            block.Fill(SceneryInk.TileLit, Oval(end.X + 0.6f, end.Y - 0.6f, size * 0.45f, size * 0.45f, sides: 8));
        }

        Ridge(block, slope.RidgeLeft, slope.RidgeRight, ridge);
    }

    /// <summary>The ridge laid along the top: two courses of flat tile, a cap in the light, and its end tiles.</summary>
    private static void Ridge(SceneryBlock block, Vector2 left, Vector2 right, float high)
    {
        float over = high * 0.55f;
        block.Cut(SceneryInk.TileDark, 2.4f, Rect(left.X - over, left.Y - (high * 0.55f), right.X - left.X + (2 * over), high * 0.8f));
        block.Cut(SceneryInk.Tile, 2.4f, Rect(left.X - over - 3, left.Y - high, right.X - left.X + (2 * over) + 6, high * 0.52f));
        block.Box(SceneryInk.TileLit, left.X - over, left.Y - high + 1.5f, right.X - left.X + (2 * over), high * 0.14f);

        foreach (float side in (float[])[-1, 1])
        {
            float x = side < 0 ? left.X - over : right.X + over;
            block.Cut(SceneryInk.TileDark, 2.4f, Points(
                x - (side * high * 0.35f), left.Y + (high * 0.35f), x + (side * high * 0.45f), left.Y + (high * 0.3f),
                x + (side * high * 0.5f), left.Y - (high * 0.7f), x + (side * high * 0.95f), left.Y - (high * 1.55f),
                x + (side * high * 0.1f), left.Y - (high * 1.2f), x - (side * high * 0.35f), left.Y - (high * 0.95f)));
        }
    }

    /// <summary>A roof of split boards: courses across it, seams staggered, a pole along the top.</summary>
    public static void ShingleRoof(SceneryBlock block, Slope slope, int courses, int boards, float ink = 3f)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();

        for (int row = 0; row < courses; row++)
        {
            float top = row / (float)courses;
            float low = (row + 1) / (float)courses;
            float shift = (row % 2) * 0.5f;

            for (int i = 0; i <= boards; i++)
            {
                float from = Mathf.Clamp((i - shift) / boards, 0, 1);
                float to = Mathf.Clamp((i + 1 - shift) / boards, 0, 1);

                if (to - from < 0.002f)
                {
                    continue;
                }

                float tone = SceneryCarving.Roll(seed, (row * 31) + i) + (from * 0.3f);
                Color colour = tone < 0.4f ? SceneryInk.WoodDark : tone < 0.95f ? SceneryInk.WoodDark.Lerp(SceneryInk.Wood, 0.6f) : SceneryInk.Wood;
                block.Fill(colour, slope.At(from, top), slope.At(to, top), slope.At(to, low), slope.At(from, low));
                block.Ink(SceneryInk.WoodDeep, 1.4f, [slope.At(from, top), slope.At(from, low)]);
            }

            Vector2[] line = [.. Enumerable.Range(0, 13).Select(i => slope.At(i / 12f, low))];
            block.Ink(SceneryInk.Sumi, 2f, line);
            block.Ink(new Color(SceneryInk.WoodLit, 0.55f), 1.2f, [.. line.Select(point => point - new Vector2(0, 2.4f))]);
        }

        block.Ink(SceneryInk.Sumi, ink, slope.Outline(), closed: true);
        float wide = slope.RidgeRight.X - slope.RidgeLeft.X;
        Timber(block, slope.RidgeLeft.X - 5, slope.RidgeLeft.Y - 6, wide + 10, 9, 2.4f);
    }

    /// <summary>A thatched roof: straw laid down the slope in coats, a cut edge, poles tied over the ridge.</summary>
    public static void ThatchRoof(SceneryBlock block, Slope slope, float thick)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();
        block.Fill(SceneryInk.Straw.Lerp(SceneryInk.StrawDark, 0.35f), slope.Outline());

        // Three coats, each ending in a ragged edge over the next.
        for (int coat = 0; coat < 3; coat++)
        {
            float low = 0.36f + (coat * 0.31f);
            const int Cuts = 58;

            for (int i = 0; i <= Cuts; i++)
            {
                float across = Mathf.Clamp((i + SceneryCarving.Between(seed + coat, i, -0.4f, 0.4f)) / Cuts, 0.004f, 0.996f);
                float end = low + (SceneryCarving.Between(seed + coat, i + 200, -0.05f, 0.05f));
                float start = end - SceneryCarving.Between(seed + coat, i + 400, 0.16f, 0.36f);
                float tone = SceneryCarving.Roll(seed + coat, i + 600) + (across * 0.35f);
                Color colour = tone < 0.42f ? SceneryInk.StrawDark : tone < 1.0f ? SceneryInk.Straw : SceneryInk.StrawLit.Lerp(SceneryInk.Straw, 0.35f);
                block.Stroke(colour, 3.4f, slope.At(across, Mathf.Max(0.01f, start)), slope.At(across, Mathf.Min(0.985f, end)));
            }

            if (coat < 2)
            {
                Vector2[] edge = [.. Enumerable.Range(0, 25).Select(i =>
                    slope.At(i / 24f, low + 0.03f + (SceneryCarving.Between(seed + coat, i + 800, -0.022f, 0.022f))))];
                block.Ink(new Color(SceneryInk.Sumi, 0.6f), 2f, edge);
            }
        }

        // The cut edge: the ends of the straw, thick enough to be the darkest line of the hut.
        List<Vector2> under = [];
        for (int i = 0; i <= 16; i++)
        {
            under.Add(slope.At(i / 16f, 1));
        }

        for (int i = 16; i >= 0; i--)
        {
            float inset = Mathf.Lerp(0.012f, 0.988f, i / 16f);
            under.Add(slope.At(inset, 1) + new Vector2(0, thick));
        }

        block.Fill(SceneryInk.StrawDark, [.. under]);
        for (int i = 0; i < 70; i++)
        {
            Vector2 at = slope.At((i + 0.5f) / 70f, 1);
            block.Stroke(
                i % 3 == 0 ? SceneryInk.Straw : SceneryInk.Sumi, 1.8f, at + new Vector2(0, 1),
                at + new Vector2(0, thick * SceneryCarving.Between(seed, i + 1200, 0.5f, 0.95f)));
        }

        block.Ink(SceneryInk.Sumi, 2.8f, [.. under], closed: true);
        block.Ink(SceneryInk.Sumi, 3.2f, slope.Outline(), closed: true);

        // Poles tied across the ridge.
        Vector2 left = slope.RidgeLeft;
        Vector2 right = slope.RidgeRight;
        block.Cut(SceneryInk.StrawDark, 2.6f, Points(
            left.X - 12, left.Y + 12, left.X - 6, left.Y - 9, right.X + 6, right.Y - 9, right.X + 12, right.Y + 12));
        const int Ties = 5;

        for (int i = 0; i < Ties; i++)
        {
            float x = Mathf.Lerp(left.X + 2, right.X - 2, i / (float)(Ties - 1));
            foreach (float side in (float[])[-1, 1])
            {
                Vector2[] pole = Band([new(x - (side * 9), left.Y - 22), new(x + (side * 12), left.Y + 19)], 5, 5);
                block.Cut(SceneryInk.Wood, 1.8f, pole);
            }
        }

        Timber(block, left.X - 16, left.Y - 9, right.X - left.X + 32, 8, 2.2f);
    }

    /// <summary>The ends of the rafters under an eave, and the dark they stand in.</summary>
    public static void Rafters(SceneryBlock block, float x, float y, float wide, float high, int count)
    {
        ArgumentNullException.ThrowIfNull(block);
        block.Box(SceneryInk.WoodDeep, x, y, wide, high);

        for (int i = 0; i < count; i++)
        {
            float at = x + (wide * (i + 0.25f) / count);
            block.Box(SceneryInk.Wood, at, y + (high * 0.2f), wide / count * 0.42f, high * 0.5f);
        }

        block.Ink(SceneryInk.Sumi, 2f, [new(x, y + high), new(x + wide, y + high)]);
    }

    // ── Paper and light ──────────────────────────────────────────────────────────────────────────

    /// <summary>A lit paper screen: the light strongest low in the middle, bars across it.</summary>
    public static void Shoji(SceneryBlock block, float x, float y, float wide, float high, int across, int down, float glow = 1f)
    {
        ArgumentNullException.ThrowIfNull(block);
        Color dim = SceneryInk.Ember.Lerp(SceneryInk.WoodDark, 1f - (glow * 0.75f));
        Color body = SceneryInk.Lamp.Lerp(SceneryInk.WoodDark, 1f - glow);
        Color heart = SceneryInk.Flame.Lerp(SceneryInk.WoodDark, 1f - glow);
        block.Box(dim, x, y, wide, high);
        block.Fill(body, Points(
            x, y + high, x, y + (high * 0.3f), x + (wide * 0.2f), y + (high * 0.16f), x + (wide * 0.8f), y + (high * 0.14f),
            x + wide, y + (high * 0.32f), x + wide, y + high));
        block.Fill(new Color(heart, 0.85f), Oval(x + (wide * 0.5f), y + (high * 0.66f), wide * 0.3f, high * 0.24f, 0.05f, 3, 20));

        for (int i = 1; i < across; i++)
        {
            float at = x + (wide * i / across);
            block.Ink(SceneryInk.WoodDeep, 1.9f, [new(at, y), new(at, y + high)]);
        }

        for (int i = 1; i < down; i++)
        {
            float at = y + (high * i / down);
            block.Ink(SceneryInk.WoodDeep, 1.6f, [new(x, at), new(x + wide, at)]);
        }

        block.Ink(SceneryInk.Sumi, 3f, Rect(x, y, wide, high), closed: true);
    }

    /// <summary>A round paper lantern on its cord.</summary>
    public static void Lantern(SceneryBlock block, float x, float top, float wide, float high)
    {
        ArgumentNullException.ThrowIfNull(block);
        float half = wide / 2;
        float mid = top + (high / 2);
        Vector2[] body = Oval(x, mid, half, high * 0.46f, sides: 22);
        block.Fill(SceneryInk.Ember.Lerp(SceneryInk.Lamp, 0.35f), body);
        block.Fill(SceneryInk.Lamp, Oval(x, mid + 1, half * 0.8f, high * 0.41f, sides: 20));
        block.Fill(SceneryInk.Flame, Oval(x, mid + (high * 0.05f), half * 0.46f, high * 0.28f, sides: 16));

        for (int i = 1; i < 6; i++)
        {
            float y = top + (high * (0.06f + (i * 0.147f)));
            float reach = half * Mathf.Sqrt(Mathf.Max(0, 1f - Mathf.Pow((y - mid) / (high * 0.46f), 2)));
            block.Bend(new Color(SceneryInk.Sumi, 0.5f), 1.1f, new(x - reach, y), new(x, y + 3), new(x + reach, y), tapered: false);
        }

        block.Ink(SceneryInk.Sumi, 2.2f, body, closed: true);
        block.Cut(SceneryInk.WoodDeep, 1.6f, Rect(x - (half * 0.5f), top - 2, half, high * 0.1f));
        block.Cut(SceneryInk.WoodDeep, 1.6f, Rect(x - (half * 0.5f), top + (high * 0.92f), half, high * 0.1f));
    }

    // ── Straw, rope, stone ───────────────────────────────────────────────────────────────────────

    /// <summary>Straw bound round something with cord.</summary>
    public static void StrawWrap(SceneryBlock block, float x, float y, float wide, float high, int cords)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();
        Vector2[] body = Points(
            x + 2, y, x + wide - 2, y, x + wide + 2, y + (high * 0.3f), x + wide, y + (high * 0.6f), x + wide + 3, y + high,
            x - 3, y + high, x, y + (high * 0.6f), x - 2, y + (high * 0.3f));
        block.Fill(SceneryInk.Straw, body);
        int cuts = (int)(wide * high / 42f);

        for (int i = 0; i < cuts; i++)
        {
            float across = SceneryCarving.Roll(seed, i);
            float from = y + (high * SceneryCarving.Between(seed, i + 300, 0f, 0.8f));
            float length = SceneryCarving.Between(seed, i + 600, 10, 24);
            float tone = across + SceneryCarving.Between(seed, i + 900, -0.35f, 0.35f);
            block.Stroke(
                tone < 0.35f ? SceneryInk.StrawDark : tone > 0.68f ? SceneryInk.StrawLit : SceneryInk.Straw.Lerp(SceneryInk.StrawDark, 0.4f),
                1.9f, new(x + 2 + ((wide - 4) * across), from), new(x + 2 + ((wide - 4) * across) + 1.5f, Mathf.Min(from + length, y + high)));
        }

        block.Ink(SceneryInk.Sumi, 2.5f, body, closed: true);

        for (int i = 0; i < cords; i++)
        {
            float at = y + (high * (i + 0.5f) / cords);
            block.Cut(SceneryInk.StrawLit, 1.7f, Rect(x - 3, at - 3.5f, wide + 6, 7));

            for (float mark = x; mark < x + wide; mark += 6)
            {
                block.Stroke(SceneryInk.StrawDark, 1.5f, new(mark, at + 3), new(mark + 4, at - 3));
            }
        }
    }

    /// <summary>A twisted rope hanging between two points.</summary>
    public static void Rope(SceneryBlock block, Vector2 from, Vector2 to, float sag, float thick, Color? lit = null, Color? body = null)
    {
        ArgumentNullException.ThrowIfNull(block);
        Vector2[] line = Curve(from, ((from + to) / 2) + new Vector2(0, sag * 2), to, 14);
        Vector2[] outline = Band(line, thick, thick);
        block.Fill(body ?? SceneryInk.Straw, outline);
        float length = 0;

        for (int i = 1; i < line.Length; i++)
        {
            length += line[i].DistanceTo(line[i - 1]);
        }

        int twists = Mathf.Max(3, (int)(length / (thick * 1.5f)));
        for (int i = 0; i < twists; i++)
        {
            float t = (i + 0.5f) / twists;
            Vector2 at = from.Lerp(((from + to) / 2) + new Vector2(0, sag * 2), t).Lerp((((from + to) / 2) + new Vector2(0, sag * 2)).Lerp(to, t), t);
            block.Stroke(i % 2 == 0 ? SceneryInk.StrawDark : lit ?? SceneryInk.StrawLit, thick * 0.24f,
                at + new Vector2(-thick * 0.45f, thick * 0.45f), at + new Vector2(thick * 0.45f, -thick * 0.45f));
        }

        block.Ink(SceneryInk.Sumi, Mathf.Clamp(thick * 0.24f, 1.4f, 2.2f), outline, closed: true);
    }

    /// <summary>Fitted stone: courses of blocks, no two of a width, the top edge of each in the light.</summary>
    public static void Stones(SceneryBlock block, float x, float y, float wide, float high, int courses, float pace, float ink = 1.7f)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();
        block.Box(SceneryInk.StoneDark, x, y, wide, high);
        float deep = high / courses;

        for (int row = 0; row < courses; row++)
        {
            float at = x - (row % 2 * pace * 0.4f);

            for (int i = 0; at < x + wide; i++)
            {
                int mark = (row * 997) + i;
                float length = pace * SceneryCarving.Between(seed, mark, 0.65f, 1.35f);
                float left = Mathf.Max(x, at);
                float right = Mathf.Min(x + wide, at + length);

                if (right - left > 5)
                {
                    float top = y + (row * deep);
                    float tone = SceneryCarving.Roll(seed, mark + 5000);
                    Color colour = tone < 0.35f ? SceneryInk.StoneDark.Lerp(SceneryInk.Stone, 0.5f) : tone < 0.8f ? SceneryInk.Stone : SceneryInk.Stone.Lerp(SceneryInk.StoneLit, 0.45f);
                    float a = SceneryCarving.Between(seed, mark + 9000, 0, deep * 0.16f);
                    float b = SceneryCarving.Between(seed, mark + 9500, 0, deep * 0.16f);
                    Vector2[] stone = Points(left + 2, top + a, right - 2, top + b, right - 1, top + deep - 1, left + 1, top + deep - 2);
                    block.Fill(colour, stone);
                    block.Stroke(SceneryInk.StoneLit, 1.5f, new(left + 5, top + a + 3), new(right - 6, top + b + 3));
                    block.Ink(SceneryInk.Sumi, ink, stone, closed: true);
                }

                at += length;
            }
        }
    }

    // ── Green ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A tuft of grass.</summary>
    public static void Tuft(SceneryBlock block, float x, float y, float high, Color colour)
    {
        ArgumentNullException.ThrowIfNull(block);
        int seed = block.NextSeed();

        for (int i = 0; i < 7; i++)
        {
            float lean = (i - 3) * high * 0.17f;
            float tall = high * SceneryCarving.Between(seed, i, 0.55f, 1f);
            block.Bend(colour, 2.4f, new(x + ((i - 3) * 1.8f), y), new(x + (lean * 0.4f), y - (tall * 0.7f)), new(x + lean, y - tall));
        }
    }

    /// <summary>A pine: a bent trunk with its bark cut in, and flat pads of needles in three tones.</summary>
    /// <param name="pads">Each pad's middle and half its width, in the tree's own coordinates over its root.</param>
    public static void Pine(SceneryBlock block, Vector2[] trunk, float girth, (float X, float Y, float Half)[] pads, bool dark = false)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(trunk);
        ArgumentNullException.ThrowIfNull(pads);

        Color wood = dark ? SceneryInk.WoodDeep : SceneryInk.WoodDark;
        List<Vector2> smooth = [];
        for (int i = 0; i < trunk.Length - 1; i++)
        {
            Vector2 before = trunk[Math.Max(0, i - 1)];
            Vector2 after = trunk[Math.Min(trunk.Length - 1, i + 2)];

            for (int step = 0; step < 6; step++)
            {
                smooth.Add(trunk[i].CubicInterpolate(trunk[i + 1], before, after, step / 6f));
            }
        }

        smooth.Add(trunk[^1]);
        Vector2[] spine = [.. smooth];

        foreach ((float x, float y, float half) in pads)
        {
            Vector2 near = spine.OrderBy(point => point.DistanceTo(new Vector2(x, y + 24))).First();
            Vector2[] branch = Curve(near, new Vector2((near.X + x) / 2, near.Y + 5), new Vector2(x, y + 5), 6);
            Vector2[] limb = Band(branch, girth * 0.34f, girth * 0.16f);
            block.Cut(wood, 2f, limb);
        }

        Vector2[] body = Band(spine, girth, girth * 0.34f);
        block.Fill(wood, body);
        block.Fill(dark ? SceneryInk.WoodDark : SceneryInk.Wood, Band([.. spine.Select((point, i) => point + new Vector2(girth * 0.2f * (1 - (i / (float)spine.Length * 0.6f)), 0))], girth * 0.34f, girth * 0.12f));

        for (int i = 1; i < spine.Length - 1; i++)
        {
            float wide = Mathf.Lerp(girth, girth * 0.34f, i / (float)spine.Length) * 0.3f;
            block.Bend(SceneryInk.Sumi, 1.8f, spine[i] + new Vector2(-wide, 3), spine[i] + new Vector2(0, -4), spine[i] + new Vector2(wide * (i % 2 == 0 ? 0.3f : 1f), 3));
        }

        block.Ink(SceneryInk.Sumi, 3f, body, closed: true);

        foreach ((float x, float y, float half) in pads.OrderBy(pad => pad.Y))
        {
            Pad(block, x, y, half, dark);
        }
    }

    private static void Pad(SceneryBlock block, float x, float y, float half, bool dark)
    {
        int seed = block.NextSeed();
        float high = half * 0.46f;
        const int Lobes = 7;
        List<Vector2> outline = [];

        for (int i = 0; i < Lobes; i++)
        {
            float from = Mathf.Lerp(-half, half, i / (float)Lobes);
            float to = Mathf.Lerp(-half, half, (i + 1) / (float)Lobes);

            for (int step = 0; step < 5; step++)
            {
                float t = step / 5f;
                float at = Mathf.Lerp(from, to, t);
                float dome = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(at / half, 2)));
                float lobe = Mathf.Sin(t * Mathf.Pi) * high * SceneryCarving.Between(seed, i, 0.2f, 0.36f);
                outline.Add(new Vector2(x + at, y - (dome * high * 0.8f) - lobe));
            }
        }

        outline.Add(new Vector2(x + half, y));
        for (int i = 1; i < 8; i++)
        {
            float at = Mathf.Lerp(half, -half, i / 8f);
            outline.Add(new Vector2(x + at, y + (i % 2 == 0 ? 3 : 9)));
        }

        outline.Add(new Vector2(x - half, y));
        Vector2[] whole = [.. outline];
        Color low = dark ? SceneryInk.PineDark.Darkened(0.25f) : SceneryInk.PineDark;
        Color mid = dark ? SceneryInk.PineDark : SceneryInk.Pine;
        Color lit = dark ? SceneryInk.Pine : SceneryInk.PineLit;
        block.Fill(low, whole);
        block.Fill(mid, [.. whole.Select(point => new Vector2(x + 2 + ((point.X - x) * 0.93f), Mathf.Min(point.Y, y - (high * 0.12f)) - 1))]);

        // Needles stand up out of the pad like the ribs of a fan.
        int needles = (int)(half * 0.62f);
        for (int i = 0; i < needles; i++)
        {
            float share = SceneryCarving.Between(seed, i + 40, -0.9f, 0.9f);
            float dome = Mathf.Sqrt(1 - (share * share));
            float foot = y - (high * SceneryCarving.Between(seed, i + 240, 0f, 0.65f) * dome);
            float tall = high * 0.34f;
            Color colour = share + SceneryCarving.Between(seed, i + 440, -0.6f, 0.6f) > 0.05f ? lit : low;
            block.Stroke(colour, 1.7f, new(x + (share * half), foot), new(x + (share * half * 1.03f) + (share * 7), Mathf.Max(foot - tall, y - (dome * high * 1.02f))));
        }

        block.Ink(SceneryInk.Sumi, 2.6f, whole, closed: true);
    }

    // ── Far things ───────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// A range of hills: one long uneven back, its foot lost in haze, and a few cuts down its slopes. The same
    /// hills whatever the width asked for.
    /// </summary>
    public static void Hills(
        SceneryBlock block, float left, float right, float foot, float reach, float pace, int seed, Color colour, Color haze, float cuts = 1f)
    {
        ArgumentNullException.ThrowIfNull(block);
        const float Pace = 24f;
        float first = Mathf.Floor(left / Pace) * Pace;

        float Height(float x) => reach * (0.24f
            + (0.55f * SceneryCarving.Wander(seed, x / pace))
            + (0.16f * SceneryCarving.Wander(seed + 1, x / (pace * 0.31f)))
            + (0.05f * SceneryCarving.Wander(seed + 2, x / (pace * 0.09f))));

        for (int layer = 0; layer < 4; layer++)
        {
            float share = 1f - (layer * 0.21f);
            List<Vector2> ridge = [];
            for (float x = first; x <= right + Pace; x += Pace)
            {
                ridge.Add(new Vector2(x, foot - (Height(x) * share * (layer == 0 ? 1f : 0.93f + (0.12f * SceneryCarving.Wander(seed + 5 + layer, x / 90f))))));
            }

            ridge.Add(new Vector2(ridge[^1].X, foot));
            ridge.Add(new Vector2(first, foot));
            block.Fill(colour.Lerp(haze, layer * 0.2f), [.. ridge]);

            if (layer == 0)
            {
                block.Ink(colour.Darkened(0.42f), 2f, [.. ridge.Take(ridge.Count - 2)]);
            }
        }

        for (float x = first; cuts > 0 && x < right; x += pace * 0.16f)
        {
            int at = Mathf.RoundToInt(x / (pace * 0.16f));
            if (SceneryCarving.Roll(seed + 9, at) > 0.62f * cuts)
            {
                continue;
            }

            float high = Height(x);
            float way = Height(x + 12) > high ? -1 : 1;
            float run = high * SceneryCarving.Between(seed + 9, at + 7000, 0.16f, 0.34f);
            block.Bend(colour.Darkened(0.3f), 1.8f,
                new(x, foot - high + 4), new(x + (way * run * 0.5f), foot - high + (run * 0.4f)), new(x + (way * run), foot - high + run));
        }
    }

    /// <summary>A line of cedars: tall narrow crowns, their near side a tone lighter, each cut with a few boughs.</summary>
    public static void Cedars(SceneryBlock block, float left, float right, float foot, float tall, float pace, int seed, Color body, Color lit)
    {
        ArgumentNullException.ThrowIfNull(block);
        int first = Mathf.FloorToInt(left / pace);
        int last = Mathf.CeilToInt(right / pace);

        for (int i = first; i <= last; i++)
        {
            float x = (i * pace) + (pace * SceneryCarving.Between(seed, i, -0.3f, 0.3f));
            float high = tall * SceneryCarving.Between(seed, i + 40000, 0.55f, 1f);
            float half = pace * SceneryCarving.Between(seed, i + 50000, 0.5f, 0.78f);
            const int Tiers = 5;
            float notch = Mathf.Min(3f, high / Tiers * 0.2f);
            List<Vector2> outline = [new(x, foot - high)];

            for (int tier = 1; tier <= Tiers; tier++)
            {
                float y = foot - high + (high * tier / Tiers);
                float wide = half * Mathf.Pow(tier / (float)Tiers, 0.75f);
                outline.Add(new Vector2(x + wide, y));
                outline.Add(new Vector2(x + (wide * 0.72f), y - notch));
            }

            outline.Add(new Vector2(x + (half * 0.7f), foot + 4));
            outline.Add(new Vector2(x - (half * 0.7f), foot + 4));

            for (int tier = Tiers; tier >= 1; tier--)
            {
                float y = foot - high + (high * tier / Tiers);
                float wide = half * Mathf.Pow(tier / (float)Tiers, 0.75f);
                outline.Add(new Vector2(x - (wide * 0.72f), y - notch));
                outline.Add(new Vector2(x - wide, y));
            }

            block.Fill(body, [.. outline]);

            for (int tier = 1; tier < Tiers; tier++)
            {
                float y = foot - high + (high * tier / Tiers);
                float wide = half * Mathf.Pow(tier / (float)Tiers, 0.75f);
                block.Bend(lit, 2.4f, new(x + 1, y - 6), new(x + (wide * 0.5f), y - 5), new(x + (wide * 0.86f), y + 1));
            }

            block.Ink(body.Darkened(0.45f), 1.6f, [.. outline], closed: true);
        }
    }

    /// <summary>A long flat bar of mist with round ends, the way a print lets the distance go.</summary>
    public static void MistBar(SceneryBlock block, float x, float y, float wide, float thick, Color colour, float share)
    {
        ArgumentNullException.ThrowIfNull(block);
        float r = thick / 2;
        List<Vector2> outline = [];

        for (int i = 0; i <= 8; i++)
        {
            float angle = (Mathf.Pi / 2) + (Mathf.Pi * i / 8);
            outline.Add(new Vector2(x + r + (Mathf.Cos(angle) * r), y + r - (Mathf.Sin(angle) * r)));
        }

        for (int i = 0; i <= 8; i++)
        {
            float angle = (-Mathf.Pi / 2) + (Mathf.Pi * i / 8);
            outline.Add(new Vector2(x + wide - r + (Mathf.Cos(angle) * r), y + r - (Mathf.Sin(angle) * r)));
        }

        Vector2[] whole = [.. outline];
        block.Fill(new Color(colour, share), whole);
        block.Fill(new Color(colour.Lightened(0.12f), share * 0.6f), [.. whole.Select(point => new Vector2(x + r + ((point.X - x) * (wide - thick) / wide), Mathf.Min(point.Y, y + (thick * 0.55f))))]);
    }

    // ── Ground and water ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Trodden earth: short flat scuffs, pebbles, and the odd heel mark, smaller and closer the farther off.
    /// </summary>
    public static void Trodden(
        SceneryBlock block, float left, float right, float far, float near, Color lit, Color dark, float thickness, int seed)
    {
        ArgumentNullException.ThrowIfNull(block);
        int count = (int)((right - left) * (near - far) / 5200f * thickness);

        for (int i = 0; i < count; i++)
        {
            float deep = Mathf.Pow(SceneryCarving.Roll(seed, i), 0.8f);
            float y = Mathf.Lerp(far + 5, near - 4, deep);
            float x = Mathf.Lerp(left, right, SceneryCarving.Roll(seed, i + 100000));
            float size = 0.45f + (deep * 0.75f);
            float kind = SceneryCarving.Roll(seed, i + 200000);

            if (kind < 0.55f)
            {
                Sliver(block, new Color(dark, 0.75f), x, y, 46 * size * (0.5f + kind), 1.9f * size);
            }
            else if (kind < 0.88f)
            {
                Sliver(block, new Color(lit, 0.8f), x, y, 74 * size * (kind - 0.25f), 1.8f * size);
            }
            else
            {
                float r = 5.5f * size * (0.6f + (kind - 0.85f) * 5f);
                block.Fill(new Color(SceneryInk.Sumi, 0.45f), Oval(x + (r * 0.7f), y + (r * 0.35f), r * 1.3f, r * 0.5f, sides: 9));
                block.Cut(SceneryInk.Stone.Lerp(lit, 0.4f), 1.3f, Oval(x, y, r, r * 0.6f, 0.14f, seed + i, 8));
            }
        }
    }

    /// <summary>The rake's teeth: long even lines that part round whatever stands in them.</summary>
    public static void Raked(SceneryBlock block, float left, float right, float far, float near, int lines, Color colour, int seed)
    {
        ArgumentNullException.ThrowIfNull(block);

        for (int i = 0; i < lines; i++)
        {
            float share = Mathf.Pow(i / (float)lines, 1.35f);
            float y = Mathf.Lerp(far, near, share);
            float x = left - (SceneryCarving.Roll(seed, i) * 200);

            for (int part = 0; x < right; part++)
            {
                float length = SceneryCarving.Between(seed + i, part, 170, 460);
                float bow = SceneryCarving.Between(seed + i, part + 50, -5, 5) * (0.5f + share);
                block.Bend(colour, 1.4f + (share * 1.2f), new(x, y), new(x + (length / 2), y + bow), new(Mathf.Min(x + length, right), y));
                x += length + SceneryCarving.Between(seed + i, part + 90, 14, 130);
            }
        }
    }

    /// <summary>Water: long ripples that open and close, wider apart toward the eye.</summary>
    public static void Ripples(SceneryBlock block, float left, float right, float far, float near, Color lit, Color dark, int lines, int seed)
    {
        ArgumentNullException.ThrowIfNull(block);

        for (int i = 0; i < lines; i++)
        {
            float share = Mathf.Pow(i / (float)lines, 1.5f);
            float y = Mathf.Lerp(far, near, share);
            float size = 0.45f + share;
            float x = left - (SceneryCarving.Roll(seed, i) * 260);

            for (int part = 0; x < right; part++)
            {
                float length = SceneryCarving.Between(seed + i, part, 70, 210) * size;
                Vector2 middle = new(x + (length / 2), y + (6 * size));
                Color colour = SceneryCarving.Roll(seed + i, part + 60) < 0.42f ? lit : dark;
                block.Bend(colour, 2.2f * size, new(x, y), middle, new(x + length, y));

                if (part % 3 == 0)
                {
                    block.Bend(colour, 1.5f * size, new(x + (length * 0.18f), y + (7 * size)), middle + new Vector2(0, 6 * size), new(x + (length * 0.8f), y + (7 * size)));
                }

                x += length + (SceneryCarving.Between(seed + i, part + 90, 20, 120) * size);
            }
        }
    }
}
