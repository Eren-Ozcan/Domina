using Godot;

namespace Domina.Game;

/// <summary>
/// The carver's hand: flat shapes and ink lines of uneven width, gathered and printed in one pull.
/// </summary>
/// <remarks>
/// <para>
/// A drawing made of a thousand separate lines is a thousand draw calls on every frame it stands still. The
/// pen gathers everything into one list of triangles, and <see cref="Print"/> hands that to the renderer
/// once, so a whole map costs what one rectangle costs.
/// </para>
/// <para>
/// Nothing here is random. The wobble of a line is read off a fixed table by where the line is, so the same
/// thing is drawn the same way on every machine and in every term.
/// </para>
/// </remarks>
public sealed class PaperPen
{
    /// <summary>How far an edge fades over, so that a slanted line does not come out as steps.</summary>
    private const float Feather = 0.9f;

    private static readonly float[] Wobble = BuildWobble();

    private readonly List<Vector2> _points = [];
    private readonly List<Color> _colours = [];
    private readonly List<int> _order = [];

    /// <summary>A value between -1 and 1 that changes slowly along <paramref name="at"/>.</summary>
    public static float Drift(float at)
    {
        float floor = MathF.Floor(at);
        int from = (int)floor & 255;
        return Mathf.Lerp(Wobble[from], Wobble[(from + 1) & 255], at - floor);
    }

    /// <summary>A flat shape of any outline.</summary>
    public PaperPen Fill(Color colour, params Vector2[] outline)
    {
        ArgumentNullException.ThrowIfNull(outline);

        int[] order = Geometry2D.TriangulatePolygon(outline);
        int first = _points.Count;

        foreach (Vector2 point in outline)
        {
            Add(point, colour);
        }

        foreach (int index in order)
        {
            _order.Add(first + index);
        }

        return this;
    }

    /// <summary>A flat shape every part of whose outline can be seen from its middle: a sheet, a disc.</summary>
    public PaperPen FillRound(Color colour, IReadOnlyList<Vector2> outline)
    {
        ArgumentNullException.ThrowIfNull(outline);

        Vector2 middle = Vector2.Zero;
        foreach (Vector2 point in outline)
        {
            middle += point;
        }

        int first = _points.Count;
        Add(middle / outline.Count, colour);

        foreach (Vector2 point in outline)
        {
            Add(point, colour);
        }

        for (int i = 0; i < outline.Count; i++)
        {
            _order.Add(first);
            _order.Add(first + 1 + i);
            _order.Add(first + 1 + ((i + 1) % outline.Count));
        }

        return this;
    }

    /// <summary>A flat rectangle.</summary>
    public PaperPen Box(Color colour, float x, float y, float width, float height) =>
        Quad(new Vector2(x, y), new Vector2(x + width, y), new Vector2(x + width, y + height), new Vector2(x, y + height), colour, colour, colour, colour);

    /// <summary>A rectangle that goes from one colour at its top to another at its foot.</summary>
    public PaperPen Fade(Color top, Color foot, float x, float y, float width, float height) =>
        Quad(new Vector2(x, y), new Vector2(x + width, y), new Vector2(x + width, y + height), new Vector2(x, y + height), top, top, foot, foot);

    /// <summary>
    /// The printer's gradation: the colour goes in steps, each one a flat block, the way a wiped board prints it.
    /// </summary>
    public PaperPen Bokashi(Color top, Color foot, float x, float y, float width, float height, int steps = 6)
    {
        float deep = height / steps;
        Color at = top;
        for (int i = 0; i < steps; i++)
        {
            // A flat run and then a wiped one: the tones stay countable and none of them ends in a hard line.
            Color next = top.Lerp(foot, Math.Min(1, (i + 1) / (float)steps));
            Box(at, x, y + (i * deep), width, (deep * 0.35f) + 0.5f);
            Fade(at, next, x, y + ((i + 0.35f) * deep), width, (deep * 0.65f) + 0.5f);
            at = next;
        }

        return this;
    }

    /// <summary>Four corners, each in its own colour.</summary>
    public PaperPen Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int first = _points.Count;
        Add(a, ca);
        Add(b, cb);
        Add(c, cc);
        Add(d, cd);
        _order.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        return this;
    }

    /// <summary>A disc.</summary>
    public PaperPen Disc(Color colour, Vector2 middle, float radius, float squash = 1f)
    {
        List<Vector2> round = [];
        for (int i = 0; i < 28; i++)
        {
            float turn = i * MathF.Tau / 28;
            round.Add(middle + new Vector2(MathF.Cos(turn) * radius, MathF.Sin(turn) * radius * squash));
        }

        return FillRound(colour, round);
    }

    /// <summary>A ring of ink.</summary>
    public PaperPen Ring(Color colour, Vector2 middle, float radius, float width, float squash = 1f)
    {
        List<Vector2> round = [];
        for (int i = 0; i <= 32; i++)
        {
            float turn = i * MathF.Tau / 32;
            round.Add(middle + new Vector2(MathF.Cos(turn) * radius, MathF.Sin(turn) * radius * squash));
        }

        return Stroke(colour, width, round, uneven: 0.15f);
    }

    /// <summary>One line between two places.</summary>
    public PaperPen Line(Color colour, float width, float x1, float y1, float x2, float y2, float uneven = 0.35f) =>
        Stroke(colour, width, [new Vector2(x1, y1), new Vector2(x2, y2)], uneven);

    /// <summary>A line through several places, as wide as it is told and never quite evenly so.</summary>
    /// <param name="uneven">How much of the width the hand gives and takes along the way.</param>
    /// <param name="closed">Does it come back to where it began?</param>
    /// <param name="tapered">Does it run out to nothing at its far end, as a brush does?</param>
    public PaperPen Stroke(
        Color colour,
        float width,
        IReadOnlyList<Vector2> path,
        float uneven = 0.35f,
        bool closed = false,
        bool tapered = false)
    {
        ArgumentNullException.ThrowIfNull(path);

        List<Vector2> along = Walk(path, closed);
        if (along.Count < 2)
        {
            return this;
        }

        Color none = new(colour, 0);
        int first = _points.Count;
        float gone = 0;

        for (int i = 0; i < along.Count; i++)
        {
            Vector2 before = along[i > 0 ? i - 1 : closed ? along.Count - 2 : 0];
            Vector2 after = along[i < along.Count - 1 ? i + 1 : closed ? 1 : i];
            Vector2 way = after - before;
            Vector2 side = way.LengthSquared() < 0.0001f ? Vector2.Up : way.Normalized().Orthogonal();

            if (i > 0)
            {
                gone += along[i].DistanceTo(along[i - 1]);
            }

            Vector2 at = along[i];
            float half = width / 2 * (1 + (uneven * Drift((gone * 0.045f) + (at.X * 0.013f) + (at.Y * 0.017f))));
            if (tapered)
            {
                half *= 1 - (0.85f * MathF.Pow(i / (float)(along.Count - 1), 2.2f));
            }

            Add(at + (side * (half + Feather)), none);
            Add(at + (side * half), colour);
            Add(at - (side * half), colour);
            Add(at - (side * (half + Feather)), none);
        }

        for (int i = 0; i < along.Count - 1; i++)
        {
            int here = first + (i * 4);
            for (int strip = 0; strip < 3; strip++)
            {
                _order.AddRange([here + strip, here + strip + 1, here + strip + 5, here + strip, here + strip + 5, here + strip + 4]);
            }
        }

        return this;
    }

    /// <summary>A shape and the contour round it: how every solid thing in a woodblock is made.</summary>
    public PaperPen Block(Color colour, Color ink, float width, params Vector2[] outline) =>
        Fill(colour, outline).Stroke(ink, width, outline, closed: true);

    /// <summary>Slanted carving over a rectangle: the shade of a thing that has no light on it.</summary>
    public PaperPen Hatch(Color colour, Rect2 over, float every, float width = 1f)
    {
        for (float x = over.Position.X - over.Size.Y; x < over.End.X; x += every)
        {
            float left = Math.Max(x, over.Position.X);
            float right = Math.Min(x + over.Size.Y, over.End.X);
            if (right - left > 2)
            {
                Stroke(
                    colour,
                    width,
                    [new Vector2(left, over.End.Y - (left - x)), new Vector2(right, over.End.Y - (right - x))],
                    0.2f);
            }
        }

        return this;
    }

    /// <summary>Lays what was drawn onto a canvas item, and forgets it.</summary>
    public void Print(Rid onto)
    {
        if (_order.Count > 0)
        {
            RenderingServer.CanvasItemAddTriangleArray(onto, [.. _order], [.. _points], [.. _colours]);
        }

        _points.Clear();
        _colours.Clear();
        _order.Clear();
    }

    /// <summary>The outline of a rectangle whose edges were torn rather than cut. The corners stay square.</summary>
    public static List<Vector2> Deckled(Rect2 box, float depth, float salt = 0)
    {
        List<Vector2> edge = [];
        const float Step = 12f;
        Vector2[] corners = [box.Position, new(box.End.X, box.Position.Y), box.End, new(box.Position.X, box.End.Y)];

        for (int side = 0; side < 4; side++)
        {
            Vector2 from = corners[side];
            Vector2 to = corners[(side + 1) % 4];
            float length = from.DistanceTo(to);
            Vector2 way = (to - from) / Math.Max(1f, length);
            Vector2 inward = new(-way.Y, way.X);
            edge.Add(from);

            if (depth <= 0)
            {
                continue;
            }

            for (float gone = Step; gone < length - (Step / 2); gone += Step)
            {
                float bite = 0.5f + (0.38f * Drift((gone * 0.031f) + (side * 61) + salt))
                    + (0.12f * Drift((gone * 0.19f) + (side * 17) + salt));
                edge.Add(from + (way * gone) + (inward * (depth * Math.Max(0, bite))));
            }
        }

        return edge;
    }

    /// <summary>The same path in short steps, so that the width can change along a straight run.</summary>
    private static List<Vector2> Walk(IReadOnlyList<Vector2> path, bool closed)
    {
        List<Vector2> along = [];
        int runs = closed ? path.Count : path.Count - 1;

        for (int i = 0; i < runs; i++)
        {
            Vector2 from = path[i];
            Vector2 to = path[(i + 1) % path.Count];
            int steps = Math.Clamp((int)(from.DistanceTo(to) / 22f), 1, 90);
            for (int step = 0; step < steps; step++)
            {
                along.Add(from.Lerp(to, step / (float)steps));
            }
        }

        if (runs > 0)
        {
            along.Add(closed ? path[0] : path[^1]);
        }

        return along;
    }

    private void Add(Vector2 point, Color colour)
    {
        _points.Add(point);
        _colours.Add(colour);
    }

    private static float[] BuildWobble()
    {
        float[] table = new float[256];
        uint state = 0x9E3779B9;
        for (int i = 0; i < table.Length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            table[i] = ((state & 0xFFFF) / 32767.5f) - 1f;
        }

        return table;
    }
}
