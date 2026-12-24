using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// One printed block of scenery: flat colour, carved lines and a contour, kept as a single run of triangles.
/// </summary>
/// <remarks>
/// <para>
/// A roof with every tile cut into it is a few thousand triangles, and as separate polygons it would be a few
/// hundred commands. It is built once and handed to the engine as one, so a finished yard costs the picture
/// about what the flat boxes did.
/// </para>
/// <para>
/// Lines are feathered by a pixel on each side. The game runs without multisampling, and a hard polygon edge
/// next to the drawn warriors reads as a stairway.
/// </para>
/// </remarks>
public sealed class SceneryBlock
{
    private const float Feather = 0.9f;

    private static readonly Dictionary<object, SceneryBlock> Kept = [];

    private readonly List<Vector2> _points = [];
    private readonly List<Color> _colours = [];
    private readonly List<int> _order = [];
    private Transform2D _place = Transform2D.Identity;
    private int _seed = 1;

    private (int[] Order, Vector2[] Points, Color[] Colours)? _cut;
    private Color[]? _lit;
    private Rect2? _drawn;

    /// <summary>
    /// A block that is carved the first time it is asked for and printed from again after that: the yard is walked
    /// back into many times a term, and carving it takes longer than a frame.
    /// </summary>
    /// <param name="name">What it is kept under: a name, or the values it was carved from.</param>
    public static SceneryBlock Once(object name, Func<SceneryBlock> carve)
    {
        ArgumentNullException.ThrowIfNull(carve);

        ArgumentNullException.ThrowIfNull(name);

        if (!Kept.TryGetValue(name, out SceneryBlock? block))
        {
            Kept[name] = block = carve();
        }

        return block;
    }

    /// <summary>How much room the solid part of it takes. What is thinner than that is shadow and air.</summary>
    public Rect2 Drawn
    {
        get
        {
            if (_drawn is not Rect2 drawn)
            {
                (_, Vector2[] points, Color[] colours) = Finished();
                Vector2[] solid = [.. points.Where((_, i) => colours[i].A > 0.9f)];
                drawn = solid.Length == 0 ? default : new Rect2(solid[0], Vector2.Zero);
                foreach (Vector2 point in solid)
                {
                    drawn = drawn.Expand(point);
                }

                _drawn = drawn;
            }

            return drawn;
        }
    }

    /// <summary>The next number of the block's own sequence, so that no two lines on it are the same line.</summary>
    public int NextSeed() => _seed++;

    /// <summary>Everything carved from here on is moved and sized; <see cref="Reset"/> puts it back.</summary>
    public SceneryBlock Place(Vector2 at, float scale = 1f, bool mirrored = false)
    {
        _place = new Transform2D(new Vector2(mirrored ? -scale : scale, 0), new Vector2(0, scale), at);
        return this;
    }

    /// <summary>Carving goes on in the block's own coordinates.</summary>
    public SceneryBlock Reset()
    {
        _place = Transform2D.Identity;
        return this;
    }

    /// <summary>Lays a finished block over what has been carved so far.</summary>
    public SceneryBlock Lay(SceneryBlock over)
    {
        ArgumentNullException.ThrowIfNull(over);
        (int[] order, Vector2[] points, Color[] colours) = over.Finished();
        int first = _points.Count;
        _points.AddRange(points);
        _colours.AddRange(colours);
        _order.EnsureCapacity(_order.Count + order.Length);

        foreach (int index in order)
        {
            _order.Add(first + index);
        }

        return this;
    }

    /// <summary>
    /// Lays only what of a finished block falls inside a frame, cut at the frame's edge.
    /// </summary>
    /// <param name="over">The block.</param>
    /// <param name="at">Where its own origin is, in the frame's points.</param>
    /// <param name="frame">What is kept.</param>
    public SceneryBlock LayInside(SceneryBlock over, Vector2 at, Rect2 frame)
    {
        ArgumentNullException.ThrowIfNull(over);
        (int[] order, Vector2[] points, Color[] colours) = over.Finished();
        List<(Vector2 At, Color Of)> shape = [];
        List<(Vector2 At, Color Of)> cut = [];

        for (int i = 0; i + 2 < order.Length; i += 3)
        {
            shape.Clear();
            for (int k = 0; k < 3; k++)
            {
                shape.Add((points[order[i + k]] + at, colours[order[i + k]]));
            }

            for (int side = 0; side < 4 && shape.Count > 0; side++)
            {
                cut.Clear();
                for (int k = 0; k < shape.Count; k++)
                {
                    (Vector2 At, Color Of) here = shape[k];
                    (Vector2 At, Color Of) next = shape[(k + 1) % shape.Count];
                    float a = Within(here.At, side, frame);
                    float b = Within(next.At, side, frame);
                    if (a >= 0)
                    {
                        cut.Add(here);
                    }

                    if ((a >= 0) != (b >= 0))
                    {
                        float along = a / (a - b);
                        cut.Add((here.At.Lerp(next.At, along), here.Of.Lerp(next.Of, along)));
                    }
                }

                (shape, cut) = (cut, shape);
            }

            int first = _points.Count;
            foreach ((Vector2 point, Color colour) in shape)
            {
                _points.Add(point);
                _colours.Add(colour);
            }

            for (int k = 2; k < shape.Count; k++)
            {
                _order.AddRange([first, first + k - 1, first + k]);
            }
        }

        return this;
    }

    /// <summary>How far inside one side of the frame a point is; less than nothing is outside.</summary>
    private static float Within(Vector2 point, int side, Rect2 frame) => side switch
    {
        0 => point.X - frame.Position.X,
        1 => frame.End.X - point.X,
        2 => point.Y - frame.Position.Y,
        _ => frame.End.Y - point.Y,
    };

    // ── Flat colour ──────────────────────────────────────────────────────────────────────────────

    /// <summary>A flat colour area of any outline.</summary>
    public SceneryBlock Fill(Color colour, params Vector2[] outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        int first = _points.Count;

        // A point given twice is a polygon the engine cannot cut, and it would leave a hole and say nothing.
        Vector2[] corners = [.. outline.Where((point, i) => !point.IsEqualApprox(outline[i == 0 ? ^1 : i - 1]))];
        if (Fanned(corners, colour))
        {
            return this;
        }

        int[] triangles = corners.Length < 3 ? [] : Geometry2D.TriangulatePolygon(corners);

        if (triangles.Length == 0)
        {
            GD.PushError($"A scenery outline of {outline.Length} points could not be filled; it begins at {outline.FirstOrDefault()}.");
        }

        foreach (Vector2 point in corners)
        {
            Point(point, colour);
        }

        foreach (int index in triangles)
        {
            _order.Add(first + index);
        }

        return this;
    }

    /// <summary>
    /// Fills an outline whose every corner can be seen from its middle, which is nearly all of them: boxes, ovals,
    /// slivers. The engine's own cutter takes any outline, and calling it ten thousand times is most of a build.
    /// </summary>
    /// <returns><c>false</c> when the outline turns away from its middle somewhere, and nothing was filled.</returns>
    private bool Fanned(Vector2[] corners, Color colour)
    {
        if (corners.Length < 3)
        {
            return false;
        }

        Vector2 middle = Vector2.Zero;

        foreach (Vector2 corner in corners)
        {
            middle += corner;
        }

        middle /= corners.Length;
        float turned = 0;
        float round = 0;

        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 a = corners[i] - middle;
            Vector2 b = corners[(i + 1) % corners.Length] - middle;
            float side = a.Cross(b);

            if (side * turned < 0 || Mathf.Abs(side) < 0.0001f)
            {
                return false;
            }

            turned = side;
            round += Mathf.Abs(a.AngleTo(b));
        }

        // Once round and no more: an outline that crosses itself also turns one way only.
        if (round > Mathf.Tau * 1.01f)
        {
            return false;
        }

        int first = _points.Count;

        foreach (Vector2 corner in corners)
        {
            Point(corner, colour);
        }

        // Four corners seen from the middle may still be a dart, so only a triangle goes without one.
        if (corners.Length == 3)
        {
            _order.AddRange([first, first + 1, first + 2]);
            return true;
        }

        Point(middle, colour);

        for (int i = 0; i < corners.Length; i++)
        {
            _order.AddRange([first + corners.Length, first + i, first + ((i + 1) % corners.Length)]);
        }

        return true;
    }

    /// <summary>A flat rectangle.</summary>
    public SceneryBlock Box(Color colour, float x, float y, float wide, float high) =>
        Fill(colour, Scenery.Rect(x, y, wide, high));

    /// <summary>A flat colour area with its contour cut round it.</summary>
    public SceneryBlock Cut(Color colour, float ink, params Vector2[] outline)
    {
        Fill(colour, outline);
        return Ink(SceneryInk.Sumi, ink, outline, closed: true);
    }

    // ── Lines ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A carved line, as wide as the knife happened to press.</summary>
    /// <param name="closed">Whether the line comes back to where it began.</param>
    /// <param name="tapered">Whether an open line runs out to nothing at both ends, as a cut does.</param>
    public SceneryBlock Ink(Color colour, float width, Vector2[] line, bool closed = false, bool tapered = false)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (line.Length < 2)
        {
            return this;
        }

        int seed = NextSeed();
        List<Vector2> run = Resampled(line, closed, tapered ? 4 : 1);
        int count = run.Count;
        float along = 0;
        int first = _points.Count;
        Color none = new(colour, 0);

        for (int i = 0; i < count; i++)
        {
            Vector2 before = run[i == 0 ? (closed ? count - 2 : 0) : i - 1];
            Vector2 after = run[i == count - 1 ? (closed ? 1 : count - 1) : i + 1];
            Vector2 here = run[i];

            Vector2 came = (here - before).Normalized();
            Vector2 goes = (after - here).Normalized();
            came = came == Vector2.Zero ? goes : came;
            goes = goes == Vector2.Zero ? came : goes;
            Vector2 across = (came + goes).Orthogonal().Normalized();
            across = across == Vector2.Zero ? came.Orthogonal() : across;
            float mitre = Mathf.Min(1f / Mathf.Max(0.3f, Mathf.Abs(across.Dot(came.Orthogonal()))), 2.2f);

            if (i > 0)
            {
                along += here.DistanceTo(before);
            }

            float half = width * 0.5f * SceneryCarving.Width(seed, closed && i == count - 1 ? 0 : along);

            if (tapered)
            {
                float share = i / (float)(count - 1);
                half *= Mathf.Min(1f, 4.5f * Mathf.Min(share, 1f - share) + 0.08f);
            }

            half *= mitre;
            Point(here - (across * (half + Feather)), none);
            Point(here - (across * half * 0.8f), colour);
            Point(here + (across * half * 0.8f), colour);
            Point(here + (across * (half + Feather)), none);
        }

        for (int i = 0; i < count - 1; i++)
        {
            for (int lane = 0; lane < 3; lane++)
            {
                int a = first + (i * 4) + lane;
                _order.AddRange([a, a + 1, a + 5, a, a + 5, a + 4]);
            }
        }

        return this;
    }

    /// <summary>A single straight cut that runs out at both ends.</summary>
    public SceneryBlock Stroke(Color colour, float width, Vector2 from, Vector2 to) =>
        Ink(colour, width, [from, to], tapered: true);

    /// <summary>A bent cut: from one point to another past a third.</summary>
    public SceneryBlock Bend(Color colour, float width, Vector2 from, Vector2 past, Vector2 to, bool tapered = true) =>
        Ink(colour, width, Scenery.Curve(from, past, to, Mathf.Clamp((int)(from.DistanceTo(to) / 20f), 4, 9)), tapered: tapered);

    // ── Showing it ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Prints the block on a canvas item. Call it from that item's own drawing.</summary>
    /// <param name="lit">The same block one step brighter: the hand is on it.</param>
    public void Print(CanvasItem on, bool lit = false)
    {
        ArgumentNullException.ThrowIfNull(on);

        (int[] order, Vector2[] points, Color[] colours) = Finished();

        if (order.Length == 0)
        {
            return;
        }

        // Only what can be pressed is ever lit.
        RenderingServer.CanvasItemAddTriangleArray(
            on.GetCanvasItem(), order, points, lit ? _lit ??= Array.ConvertAll(colours, Raised) : colours);
    }

    /// <summary>The block as the engine takes it. Nothing is carved into it after it has been shown.</summary>
    private (int[] Order, Vector2[] Points, Color[] Colours) Finished()
    {
        if (_cut is null)
        {
            _cut = ([.. _order], [.. _points], [.. _colours]);

            // It is kept for as long as the game runs, so the bench is cleared.
            _order.Clear();
            _order.TrimExcess();
            _points.Clear();
            _points.TrimExcess();
            _colours.Clear();
            _colours.TrimExcess();
        }

        return _cut.Value;
    }

    /// <summary>A colour a step nearer the lantern. The ink stays ink, or the drawing would wash out.</summary>
    private static Color Raised(Color colour) =>
        colour.Luminance < 0.09f
            ? new Color(colour.Lightened(0.05f), colour.A)
            : new Color(
                Mathf.Min(1f, (colour.R * 1.24f) + 0.05f),
                Mathf.Min(1f, (colour.G * 1.22f) + 0.045f),
                Mathf.Min(1f, (colour.B * 1.16f) + 0.03f),
                colour.A);

    private void Point(Vector2 at, Color colour)
    {
        _points.Add(_place * at);
        _colours.Add(colour);
    }

    /// <summary>The line in steps short enough for its width to change along it, with its corners kept.</summary>
    private static List<Vector2> Resampled(Vector2[] line, bool closed, int fewest)
    {
        const float Pace = 25f;
        List<Vector2> run = [line[0]];
        int legs = closed ? line.Length : line.Length - 1;
        int least = Mathf.CeilToInt(fewest / (float)legs);

        for (int i = 0; i < legs; i++)
        {
            Vector2 from = line[i];
            Vector2 to = line[(i + 1) % line.Length];
            int steps = Mathf.Clamp((int)(from.DistanceTo(to) / Pace), least, 160);

            for (int step = 1; step <= steps; step++)
            {
                run.Add(from.Lerp(to, step / (float)steps));
            }
        }

        return run;
    }
}

/// <summary>A block standing in the yard or on the title: drawn once, never pressed.</summary>
public sealed partial class SceneryPiece : Control
{
    /// <summary>What is printed here.</summary>
    public required SceneryBlock Block { get; init; }

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw() => Block.Print(this);
}

/// <summary>The same, standing on the field among the men.</summary>
public sealed partial class SceneryStand : Node2D
{
    /// <summary>What is printed here.</summary>
    public required SceneryBlock Block { get; init; }

    public override void _Draw() => Block.Print(this);
}

/// <summary>A flame of a few blocks that takes turns, or one that stands still when motion is reduced.</summary>
public sealed partial class SceneryFlame : Node2D
{
    private const double Turn = 0.16;

    private static readonly int[] Turns = [0, 1, 2, 1, 0, 2];

    private readonly SceneryBlock[] _shapes = [Tongue(0), Tongue(1), Tongue(2)];
    private double _clock;
    private int _at;

    public override void _Process(double delta)
    {
        if (GameSettings.ReducedMotion)
        {
            return;
        }

        _clock += delta;
        int now = (int)(_clock / Turn) % Turns.Length;

        if (now != _at)
        {
            _at = now;
            QueueRedraw();
        }
    }

    public override void _Draw() => _shapes[Turns[_at]].Print(this);

    /// <summary>One shape of the flame, standing on its own origin.</summary>
    private static SceneryBlock Tongue(int shape)
    {
        float lean = shape switch { 0 => 0f, 1 => 5f, _ => -4f };
        float tall = shape switch { 0 => 62f, 1 => 55f, _ => 68f };
        SceneryBlock block = new();
        Vector2[] outside = Scenery.Points(
            -13, 0, -19, -14, -15, -28, -10 + (lean * 0.4f), -tall * 0.62f, -8 + lean, -tall * 0.78f,
            lean, -tall, 5 + (lean * 0.7f), -tall * 0.68f, 11, -tall * 0.55f, 18, -20, 14, -4, 8, 1);
        block.Fill(SceneryInk.Ember, outside);
        block.Ink(new Color(SceneryInk.Sumi, 0.75f), 1.6f, outside, closed: true);
        block.Fill(SceneryInk.Lamp, Scenery.Points(
            -9, -1, -12, -15, -5, -29, -2 + (lean * 0.7f), -tall * 0.72f, 5, -31, 11, -16, 7, -1));
        block.Fill(SceneryInk.Flame, Scenery.Points(-5, -2, -7, -12, 0, -tall * 0.45f, 6, -13, 4, -2));
        return block;
    }
}
