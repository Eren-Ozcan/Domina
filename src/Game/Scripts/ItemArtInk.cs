using System.Collections.Concurrent;
using System.Globalization;
using Godot;

namespace Domina.Game;

/// <summary>
/// The printing block: flat colour, an ink contour of uneven width and tapered brush strokes, printed into a
/// texture at exactly the size it is shown at.
/// </summary>
/// <remarks>
/// <para>
/// The engine's own polygons have no smooth edge without a multisampled viewport, and a face at thirty pixels
/// drawn with hard steps is a smudge. The block is therefore printed once in plain C#, with every edge
/// measured, and what the screen draws each frame is one textured rectangle.
/// </para>
/// <para>
/// A shape is written as its points: <c>"10,20 30,40 50,20!"</c>. The outline runs smoothly through them, and
/// a point with a <c>!</c> is a corner the knife stopped at.
/// </para>
/// </remarks>
public sealed class ItemArtInk
{
    /// <summary>How many lines each row of pixels is measured on.</summary>
    private const int Lines = 5;

    /// <summary>The cast shadow falls down and to the right, so the ink is heavy on that side.</summary>
    private static readonly Vector2 Lee = new(0.6f, 0.8f);

    private static readonly ConcurrentDictionary<string, Vector2[]> Cut = [];

    private readonly int _width;
    private readonly int _height;
    private readonly Transform2D _place;
    private readonly float[] _ink;
    private readonly float[] _cover;
    private readonly float[] _mask;
    private bool _masked;
    private bool _carving;

    /// <summary>Lays a clean block.</summary>
    /// <param name="width">Its width in pixels.</param>
    /// <param name="height">Its height in pixels.</param>
    /// <param name="place">Where the drawing's own coordinates fall on it.</param>
    public ItemArtInk(int width, int height, Transform2D place)
    {
        _width = Math.Max(1, width);
        _height = Math.Max(1, height);
        _place = place;
        _ink = new float[_width * _height * 4];
        _cover = new float[_width * _height];
        _mask = new float[_width * _height];
        Scale = MathF.Sqrt(MathF.Abs(place.Determinant()));
    }

    /// <summary>How many pixels one unit of the drawing takes.</summary>
    public float Scale { get; }

    /// <summary>The least a contour may be, in pixels: under it the ink greys out and the shape is lost.</summary>
    public float LeastInk { get; init; } = 1f;

    /// <summary>
    /// The contour's width on the lit side, as a part of the whole. A face is cut finer than a thing, and its line
    /// swells and thins as the brush turns.
    /// </summary>
    public float LitInk { get; init; } = 0.36f;

    /// <summary>A flat colour inside an outline.</summary>
    public ItemArtInk Fill(string outline, Color colour)
    {
        Stamp([Pixels(Points(outline, closed: true))], colour);
        return this;
    }

    /// <summary>A flat colour with the ink contour round it.</summary>
    public ItemArtInk Shape(string outline, Color colour, Color ink, float width)
    {
        Fill(outline, colour);
        return Contour(outline, ink, width);
    }

    /// <summary>The ink round an outline: thin on the lit side, heavy on the side away from the light.</summary>
    public ItemArtInk Contour(string outline, Color ink, float width)
    {
        Vector2[] points = Pixels(Points(outline, closed: true));
        if (Area(points) < 0)
        {
            Array.Reverse(points);
        }

        float full = MathF.Max(width * Scale, LeastInk);
        List<Vector2[]> pieces = [];
        for (int i = 0; i < points.Length; i++)
        {
            Vector2 from = points[i];
            Vector2 to = points[(i + 1) % points.Length];
            Vector2 along = (to - from).Normalized();
            float half = full * (LitInk + ((0.68f - LitInk) * MathF.Max(0, new Vector2(along.Y, -along.X).Dot(Lee))));
            Piece(pieces, from, to, half, half);
        }

        Stamp(pieces, ink);
        return this;
    }

    /// <summary>A brush stroke along a line: from one width to another, swelling to a third in the middle.</summary>
    public ItemArtInk Stroke(string line, Color ink, float width, float start = 0.25f, float end = 0.1f)
    {
        Vector2[] points = Pixels(Points(line, closed: false));
        float full = MathF.Max(width * Scale, LeastInk * 0.8f);
        List<Vector2[]> pieces = [];
        for (int i = 0; i + 1 < points.Length; i++)
        {
            Piece(
                pieces,
                points[i],
                points[i + 1],
                full * 0.5f * Swell((float)i / (points.Length - 1), start, end),
                full * 0.5f * Swell((float)(i + 1) / (points.Length - 1), start, end));
        }

        Stamp(pieces, ink);
        return this;
    }

    /// <summary>A line of one width from end to end: a cord, a haft, a seam.</summary>
    public ItemArtInk Line(string line, Color ink, float width) => Stroke(line, ink, width, 1f, 1f);

    /// <summary>A round spot.</summary>
    public ItemArtInk Dot(float x, float y, float radius, Color colour)
    {
        Vector2 middle = _place * new Vector2(x, y);
        Stamp([Round(middle, MathF.Max(radius * Scale, 0.4f), 36)], colour);
        return this;
    }

    /// <summary>Cuts an outline out of what is printed: the paper shows through.</summary>
    public ItemArtInk Carve(string outline)
    {
        _carving = true;
        Fill(outline, Colors.White);
        _carving = false;
        return this;
    }

    /// <summary>Cuts a line out of what is printed.</summary>
    public ItemArtInk Groove(string line, float width)
    {
        _carving = true;
        Line(line, Colors.White, width);
        _carving = false;
        return this;
    }

    /// <summary>Everything printed until <see cref="Free"/> stays inside this outline.</summary>
    public ItemArtInk Within(string outline)
    {
        _masked = false;
        Array.Clear(_mask);
        Measure([Pixels(Points(outline, closed: true))], _mask);
        _masked = true;
        return this;
    }

    /// <summary>Takes the mask off.</summary>
    public ItemArtInk Free()
    {
        _masked = false;
        return this;
    }

    /// <summary>The finished print.</summary>
    /// <param name="wash">What is done to every colour on the way out: the dead are printed grey.</param>
    public Image Print(Func<Color, Color>? wash = null, bool mipmaps = false)
    {
        byte[] bytes = new byte[_ink.Length];
        for (int i = 0; i < _ink.Length; i += 4)
        {
            float alpha = _ink[i + 3];
            Color colour = alpha <= 0.001f
                ? new Color(0.10f, 0.08f, 0.07f, 0)
                : new Color(_ink[i] / alpha, _ink[i + 1] / alpha, _ink[i + 2] / alpha, alpha);
            if (wash is not null)
            {
                colour = wash(colour);
            }

            bytes[i] = Byte(colour.R);
            bytes[i + 1] = Byte(colour.G);
            bytes[i + 2] = Byte(colour.B);
            bytes[i + 3] = Byte(colour.A);
        }

        Image image = Image.CreateFromData(_width, _height, false, Image.Format.Rgba8, bytes);
        if (mipmaps)
        {
            image.GenerateMipmaps();
        }

        return image;
    }

    private static byte Byte(float value) => (byte)Math.Clamp((value * 255f) + 0.5f, 0f, 255f);

    private static float Swell(float at, float start, float end) => at < 0.5f
        ? Mathf.Lerp(start, 1f, MathF.Sin(at * MathF.PI))
        : Mathf.Lerp(end, 1f, MathF.Sin(at * MathF.PI));

    // ------------------------------------------------------------- cutting the outline

    private Vector2[] Pixels(Vector2[] points) => Array.ConvertAll(points, point => _place * point);

    /// <summary>The outline's own points, smoothed between the corners.</summary>
    private static Vector2[] Points(string outline, bool closed)
    {
        string key = closed ? outline : "~" + outline;
        if (Cut.TryGetValue(key, out Vector2[]? known))
        {
            return known;
        }

        string[] words = outline.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Vector2[] at = new Vector2[words.Length];
        bool[] corner = new bool[words.Length];
        for (int i = 0; i < words.Length; i++)
        {
            corner[i] = words[i].EndsWith('!');
            string[] pair = words[i].TrimEnd('!').Split(',');
            at[i] = new Vector2(
                float.Parse(pair[0], CultureInfo.InvariantCulture),
                float.Parse(pair[1], CultureInfo.InvariantCulture));
        }

        List<Vector2> run = [];
        int count = at.Length;
        int spans = closed ? count : count - 1;
        for (int i = 0; i < spans; i++)
        {
            int next = (i + 1) % count;
            Vector2 from = at[i];
            Vector2 to = at[next];
            run.Add(from);
            if (corner[i] && corner[next])
            {
                continue;
            }

            // At a corner, and at the ends of an open line, the curve starts from itself.
            Vector2 before = corner[i] || (!closed && i == 0) ? from : at[(i + count - 1) % count];
            Vector2 after = corner[next] || (!closed && next == count - 1) ? to : at[(next + 1) % count];
            for (int step = 1; step < 6; step++)
            {
                run.Add(from.CubicInterpolate(to, before, after, step / 6f));
            }
        }

        if (!closed)
        {
            run.Add(at[^1]);
        }

        Vector2[] points = [.. run];
        Cut[key] = points;
        return points;
    }

    private static float Area(Vector2[] points)
    {
        float area = 0;
        for (int i = 0; i < points.Length; i++)
        {
            area += points[i].Cross(points[(i + 1) % points.Length]);
        }

        return area;
    }

    /// <summary>One length of a stroke, and the round joint that closes the bend after it.</summary>
    private static void Piece(List<Vector2[]> pieces, Vector2 from, Vector2 to, float start, float end)
    {
        Vector2 along = to - from;
        if (along.LengthSquared() < 0.0001f)
        {
            return;
        }

        Vector2 side = along.Normalized().Orthogonal();
        pieces.Add([from + (side * start), to + (side * end), to - (side * end), from - (side * start)]);
        if (end > 0.6f)
        {
            pieces.Add(Round(to, end, 8));
        }

        if (start > 0.6f)
        {
            pieces.Add(Round(from, start, 8));
        }
    }

    private static Vector2[] Round(Vector2 middle, float radius, int sides)
    {
        Vector2[] points = new Vector2[sides];
        for (int i = 0; i < sides; i++)
        {
            points[i] = middle + (Vector2.Right.Rotated(Mathf.Tau * i / sides) * radius);
        }

        return points;
    }

    // ------------------------------------------------------------- printing it

    private void Stamp(IReadOnlyList<Vector2[]> pieces, Color colour)
    {
        (int top, int bottom, int left, int right) = Measure(pieces, _cover);
        for (int row = top; row < bottom; row++)
        {
            Lay((row * _width) + left, (row * _width) + right, colour);
        }

        // Only what was measured is wiped: most of the strokes touch a small corner of the block.
        for (int row = top; row < bottom; row++)
        {
            Array.Clear(_cover, (row * _width) + left, right - left);
        }
    }

    private void Lay(int first, int end, Color colour)
    {
        for (int i = first; i < end; i++)
        {
            float cover = MathF.Min(1f, _cover[i]) * colour.A;
            if (_masked)
            {
                cover *= MathF.Min(1f, _mask[i]);
            }

            if (cover <= 0.002f)
            {
                continue;
            }

            int at = i * 4;
            float under = 1f - cover;
            if (_carving)
            {
                _ink[at] *= under;
                _ink[at + 1] *= under;
                _ink[at + 2] *= under;
                _ink[at + 3] *= under;
                continue;
            }

            _ink[at] = (colour.R * cover) + (_ink[at] * under);
            _ink[at + 1] = (colour.G * cover) + (_ink[at + 1] * under);
            _ink[at + 2] = (colour.B * cover) + (_ink[at + 2] * under);
            _ink[at + 3] = cover + (_ink[at + 3] * under);
        }
    }

    /// <summary>How much of each pixel the pieces cover together. A pixel under two of them is covered once.</summary>
    private (int Top, int Bottom, int Left, int Right) Measure(IReadOnlyList<Vector2[]> pieces, float[] into)
    {
        float low = float.MaxValue;
        float high = float.MinValue;
        float near = float.MaxValue;
        float far = float.MinValue;
        List<(Vector2 From, Vector2 To, int Way)> edges = [];
        foreach (Vector2[] piece in pieces)
        {
            // Every piece is turned the same way, so where two lie over each other they add and never cancel.
            int turn = Area(piece) < 0 ? -1 : 1;
            for (int i = 0; i < piece.Length; i++)
            {
                Vector2 from = piece[i];
                Vector2 to = piece[(i + 1) % piece.Length];
                low = MathF.Min(low, from.Y);
                high = MathF.Max(high, from.Y);
                near = MathF.Min(near, from.X);
                far = MathF.Max(far, from.X);
                if (from.Y != to.Y)
                {
                    edges.Add(from.Y < to.Y ? (from, to, turn) : (to, from, -turn));
                }
            }
        }

        int top = Math.Clamp((int)MathF.Floor(low), 0, _height);
        int bottom = Math.Clamp((int)MathF.Ceiling(high), top, _height);
        List<(float X, int Way)>[] hits = new List<(float, int)>[(bottom - top) * Lines];
        foreach ((Vector2 from, Vector2 to, int way) in edges)
        {
            int first = Math.Max(0, (int)MathF.Ceiling(((from.Y - top) * Lines) - 0.5f));
            int last = Math.Min(hits.Length - 1, (int)MathF.Ceiling(((to.Y - top) * Lines) - 0.5f) - 1);
            for (int line = first; line <= last; line++)
            {
                float y = top + ((line + 0.5f) / Lines);
                (hits[line] ??= []).Add((from.X + ((to.X - from.X) * (y - from.Y) / (to.Y - from.Y)), way));
            }
        }

        for (int line = 0; line < hits.Length; line++)
        {
            if (hits[line] is not { } crossed)
            {
                continue;
            }

            crossed.Sort(static (one, other) => one.X.CompareTo(other.X));
            int row = (top + (line / Lines)) * _width;
            int wound = 0;
            for (int i = 0; i + 1 < crossed.Count; i++)
            {
                wound += crossed[i].Way;
                if (wound != 0)
                {
                    Run(into, row, crossed[i].X, crossed[i + 1].X);
                }
            }
        }

        int left = Math.Clamp((int)MathF.Floor(near), 0, _width);
        return (top, bottom, left, Math.Clamp((int)MathF.Ceiling(far) + 1, left, _width));
    }

    private void Run(float[] into, int row, float from, float to)
    {
        from = MathF.Max(from, 0);
        to = MathF.Min(to, _width);
        if (to <= from)
        {
            return;
        }

        const float share = 1f / Lines;
        int first = (int)from;
        int last = Math.Min((int)to, _width - 1);
        if (first == last)
        {
            into[row + first] += (to - from) * share;
            return;
        }

        into[row + first] += (first + 1 - from) * share;
        for (int x = first + 1; x < last; x++)
        {
            into[row + x] += share;
        }

        into[row + last] += (to - last) * share;
    }
}
