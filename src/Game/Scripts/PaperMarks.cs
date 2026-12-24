using Godot;

namespace Domina.Game;

/// <summary>
/// Where the hand is, in ochre with an ink edge under it: on a sheet one line drawn round the thing, in the yard four
/// corners struck with a loaded brush.
/// </summary>
/// <remarks>
/// The ink edge is what carries it over paper, where ochre alone is under two to one; over the night the ochre
/// carries itself.
/// </remarks>
public sealed partial class PaperBand : StyleBox
{
    private const float Off = 5;

    /// <summary>
    /// Leaves the line out. A thing in the yard has a shape of its own, and a box drawn round it is not that shape;
    /// on a sheet among twenty other rectangles the line is what says which one is meant.
    /// </summary>
    public bool Open { get; init; }

    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(Off + 10);

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        Rect2 band = rect.Grow(Off);
        PaperPen pen = new();
        if (!Open)
        {
            Vector2[] round = [band.Position, new(band.End.X, band.Position.Y), band.End, new(band.Position.X, band.End.Y)];
            pen.Stroke(new Color(UiKit.Night, 0.94f), 9, round, 0.10f, closed: true);
            pen.Stroke(UiKit.Focus, 5, round, 0.22f, closed: true);
            pen.Print(toCanvasItem);
            return;
        }

        float arm = Math.Min(58, Math.Min(band.Size.X, band.Size.Y) * 0.30f);
        const float Wide = 8;
        foreach ((Color colour, float width, float longer) in new[] { (new Color(UiKit.Night, 0.94f), Wide + 6, 3f), (UiKit.Focus, Wide, 0f) })
        {
            foreach ((Vector2 at, float x, float y) in new (Vector2, float, float)[]
            {
                (band.Position, 1, 1),
                (new Vector2(band.End.X, band.Position.Y), -1, 1),
                (band.End, -1, -1),
                (new Vector2(band.Position.X, band.End.Y), 1, -1),
            })
            {
                // Two strokes out of one corner, each run out dry at its end.
                float past = width / 2;
                pen.Stroke(colour, width, [at - new Vector2(x * past, 0), at + new Vector2(x * (arm + longer), 0)], 0.3f, tapered: true);
                pen.Stroke(colour, width, [at - new Vector2(0, y * past), at + new Vector2(0, y * (arm + longer))], 0.3f, tapered: true);
            }
        }

        pen.Print(toCanvasItem);
    }
}

/// <summary>
/// The school's seal, struck in brick at the head of a sheet: a ring with four knots in it.
/// </summary>
public sealed partial class PaperSeal : Control
{
    private readonly Color _struck;
    private readonly Color _bare;

    /// <summary>Strikes a seal.</summary>
    /// <param name="side">How large it is.</param>
    /// <param name="struck">The pigment; brick when it is not said, and never vermilion.</param>
    /// <param name="bare">The paper showing through it.</param>
    public PaperSeal(float side = 58, Color? struck = null, Color? bare = null)
    {
        CustomMinimumSize = new Vector2(side, side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
        _struck = struck ?? UiKit.Brick;
        _bare = bare ?? UiKit.Fresh;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        PaperPen pen = new();
        Strike(pen, Size / 2, Math.Min(Size.X, Size.Y), _struck, _bare);
        pen.Print(GetCanvasItem());
    }

    /// <summary>The same seal inside another drawing.</summary>
    public static void Strike(PaperPen pen, Vector2 middle, float side, Color struck, Color bare)
    {
        ArgumentNullException.ThrowIfNull(pen);

        float half = side / 2;
        pen.FillRound(struck, PaperPen.Deckled(new Rect2(middle - new Vector2(half, half), new Vector2(side, side)), side * 0.05f, 12));
        pen.Ring(bare, middle, side * 0.36f, side * 0.055f);

        float knot = side * 0.105f;
        foreach (Vector2 at in new[] { Vector2.Up, Vector2.Right, Vector2.Down, Vector2.Left })
        {
            Vector2 where = middle + (at * side * 0.165f);
            Diamond(pen, bare, where, knot);
            Diamond(pen, struck, where, knot * 0.36f);
        }

        // Where the pad was dry.
        for (int i = 0; i < 9; i++)
        {
            pen.Disc(
                new Color(bare, 0.45f),
                middle + new Vector2(PaperPen.Drift(i * 7.3f) * half * 0.9f, PaperPen.Drift((i * 5.1f) + 40) * half * 0.9f),
                side * 0.012f);
        }
    }

    private static void Diamond(PaperPen pen, Color colour, Vector2 at, float reach) => pen.FillRound(
        colour,
        [at + new Vector2(0, -reach), at + new Vector2(reach, 0), at + new Vector2(0, reach), at + new Vector2(-reach, 0)]);
}

/// <summary>A line ruled with a brush: heavy where it is set down, thin where it leaves.</summary>
public sealed partial class PaperRule : Control
{
    private readonly bool _thin;
    private readonly bool _onNight;

    /// <summary>Rules a line across whatever width it is given.</summary>
    /// <param name="thin">A hairline between two blocks, rather than the line under a sheet's head.</param>
    /// <param name="onNight">Pale, for the night.</param>
    public PaperRule(bool thin = false, bool onNight = false)
    {
        _thin = thin;
        _onNight = onNight;
        CustomMinimumSize = new Vector2(0, thin ? 3 : 7);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (Size.X < 8)
        {
            return;
        }

        PaperPen pen = new();
        float middle = Size.Y / 2;

        if (_thin)
        {
            pen.Line(_onNight ? new Color(UiKit.NightMuted, 0.5f) : new Color(UiKit.Ink, 0.42f), 1.3f, 0, middle, Size.X, middle, 0.5f);
        }
        else
        {
            Color ink = _onNight ? UiKit.Heading : UiKit.Ink;
            pen.Stroke(ink, 5.5f, [new Vector2(0, middle), new Vector2(Size.X * 0.3f, middle + 0.6f), new Vector2(Size.X, middle)], 0.5f, tapered: true);
        }

        pen.Print(GetCanvasItem());
    }
}

/// <summary>A drawing on a sheet: it is drawn when its size changes and otherwise left alone.</summary>
public sealed partial class PaperPicture : Control
{
    private readonly Action<PaperPen, Vector2> _drawn;

    /// <summary>Makes room for a drawing.</summary>
    /// <param name="size">The least room it needs.</param>
    /// <param name="drawn">What draws it, told the room there is.</param>
    public PaperPicture(Vector2 size, Action<PaperPen, Vector2> drawn)
    {
        _drawn = drawn;
        CustomMinimumSize = size;
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        Resized += QueueRedraw;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        PaperPen pen = new();
        _drawn(pen, Size);
        pen.Print(GetCanvasItem());
    }
}

/// <summary>A wooden board with a frame round it, for papers to be nailed to.</summary>
public sealed partial class PaperPlanks : StyleBox
{
    private const float Frame = 12;

    /// <summary>Leaves the room for the frame and a hand's breadth of bare board.</summary>
    public PaperPlanks()
    {
        ContentMarginLeft = ContentMarginRight = Frame + 14;
        ContentMarginTop = Frame + 8;
        ContentMarginBottom = Frame + 14;
    }

    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(14);

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        PaperPen pen = new();
        Vector2 at = rect.Position;
        Vector2 end = rect.End;
        pen.Box(new Color(UiKit.Ink, 0.5f), at.X + 8, at.Y + 8, rect.Size.X, rect.Size.Y);
        PaperPictures.Planks(pen, rect.Grow(-Frame));

        // The frame's own shadow on the boards: the light is up and to the left.
        pen.Box(new Color(UiKit.Night, 0.55f), at.X + Frame, at.Y + Frame, rect.Size.X - (Frame * 2), 7);
        pen.Box(new Color(UiKit.Night, 0.45f), at.X + Frame, at.Y + Frame, 6, rect.Size.Y - (Frame * 2));

        Beam(pen, new Rect2(at.X, at.Y, Frame, rect.Size.Y), standing: true);
        Beam(pen, new Rect2(end.X - Frame, at.Y, Frame, rect.Size.Y), standing: true);
        Beam(pen, new Rect2(at.X - 6, at.Y, rect.Size.X + 12, Frame), standing: false);
        Beam(pen, new Rect2(at.X - 6, end.Y - Frame, rect.Size.X + 12, Frame), standing: false);
        pen.Print(toCanvasItem);
    }

    private static void Beam(PaperPen pen, Rect2 at, bool standing)
    {
        pen.Box(PaperPictures.Timber.Darkened(0.15f), at.Position.X, at.Position.Y, at.Size.X, at.Size.Y);
        if (standing)
        {
            pen.Box(PaperPictures.TimberLit, at.Position.X + 2, at.Position.Y, 3, at.Size.Y);
        }
        else
        {
            pen.Box(PaperPictures.TimberLit, at.Position.X, at.Position.Y + 2, at.Size.X, 3);
        }

        pen.Stroke(
            UiKit.Ink,
            2,
            [at.Position, new Vector2(at.End.X, at.Position.Y), at.End, new Vector2(at.Position.X, at.End.Y)],
            0.3f,
            closed: true);
    }
}

/// <summary>The night's own band along the top of the screen, with a printed line under it.</summary>
public sealed partial class PaperEave : StyleBox
{
    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(12);

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        PaperPen pen = new();
        float x = rect.Position.X;
        float foot = rect.End.Y;
        float wide = rect.Size.X;
        pen.Box(new Color(UiKit.Night, 0.42f), x, foot, wide, 9);
        pen.Bokashi(new Color(UiKit.Night, 0.97f), new Color(UiKit.NightPaper, 0.97f), x, rect.Position.Y, wide, rect.Size.Y, 3);
        pen.Print(toCanvasItem);
        RenderingServer.CanvasItemAddTextureRect(
            toCanvasItem, rect, PaperStock.Piece(2).GetRid(), tile: true, new Color(1, 1, 1, 0.10f));

        pen.Box(UiKit.Night, x, foot - 9, wide, 9);
        pen.Box(UiKit.Heading, x, foot - 6, wide, 2);

        // Rafter ends under the eave: the one pattern a roof line is always read by.
        for (float at = x + 10; at < rect.End.X; at += 34)
        {
            pen.Box(UiKit.Heading.Darkened(0.35f), at, foot - 4, 12, 4);
        }

        pen.Print(toCanvasItem);
    }
}

/// <summary>A scroll let down against the night: dark paper between two rods.</summary>
public sealed partial class PaperScroll : StyleBox
{
    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(30);

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        PaperPen pen = new();
        pen.Box(new Color(UiKit.Night, 0.5f), rect.Position.X + 10, rect.Position.Y + 10, rect.Size.X, rect.Size.Y);
        pen.Box(UiKit.NightPaper, rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y);
        pen.Print(toCanvasItem);
        RenderingServer.CanvasItemAddTextureRect(
            toCanvasItem, rect, PaperStock.Piece(1).GetRid(), tile: true, new Color(1, 1, 1, 0.14f));

        // The mount's border, and the cloth it hangs from.
        foreach (float x in new[] { rect.Position.X + 8, rect.End.X - 8 })
        {
            pen.Line(UiKit.Heading, 1.6f, x, rect.Position.Y, x, rect.End.Y, 0.3f);
        }

        Vector2 nail = new(rect.GetCenter().X, rect.Position.Y - 26);
        pen.Stroke(PaperPictures.StrawDark, 2.4f, [new(rect.Position.X + 60, rect.Position.Y - 6), nail, new(rect.End.X - 60, rect.Position.Y - 6)], 0.3f);
        pen.Disc(UiKit.Heading, nail, 4);
        PaperPictures.Rod(pen, new Vector2(rect.Position.X - 14, rect.Position.Y - 12), rect.Size.X + 28);
        PaperPictures.Rod(pen, new Vector2(rect.Position.X - 14, rect.End.Y - 8), rect.Size.X + 28);
        pen.Print(toCanvasItem);
    }
}

/// <summary>What is left of a man, in stamped bars: a filled one is there, an outlined one is gone.</summary>
public sealed partial class PaperPips : Control
{
    private readonly int _count;
    private int _left = -1;
    private Color _colour;

    /// <summary>Lays out a row of bars.</summary>
    public PaperPips(int count, float deep)
    {
        _count = count;
        CustomMinimumSize = new Vector2(0, deep);
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    /// <summary>Prints how many are left. It is asked every frame and redraws only when the answer is another one.</summary>
    public void Left(int count, Color colour)
    {
        if (count == _left && colour == _colour)
        {
            return;
        }

        _left = count;
        _colour = colour;
        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        PaperPen pen = new();
        float step = Size.X / _count;
        float h = Size.Y;
        for (int i = 0; i < _count; i++)
        {
            float x = (i * step) + 1;
            float end = ((i + 1) * step) - 4;
            Vector2[] bar = [new(x + 3, 0), new(end + 3, 0), new(end, h), new(x, h)];
            if (i < _left)
            {
                pen.Fill(_colour, bar);
                pen.Box(_colour.Lightened(0.28f), x + 3, 1, end - x, 2);
            }
            else
            {
                pen.Fill(UiKit.Night, bar);
                pen.Stroke(new Color(UiKit.NightMuted, 0.45f), 1.1f, bar, 0.2f, closed: true);
            }
        }

        pen.Print(GetCanvasItem());
    }
}

/// <summary>A letter opened out: it keeps the creases it came folded in.</summary>
public sealed partial class PaperLetter : StyleBox
{
    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(14);

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        PaperBox sheet = new() { Paper = UiKit.Fresh, Torn = 2, Fibre = 0.2f, Shadow = 6 };
        sheet._Draw(toCanvasItem, rect);

        PaperPen pen = new();
        const float Fold = 190;
        for (float x = rect.Position.X + Fold; x < rect.End.X - 40; x += Fold)
        {
            pen.Quad(
                new(x, rect.Position.Y + 2), new(x + 26, rect.Position.Y + 2), new(x + 26, rect.End.Y - 2), new(x, rect.End.Y - 2),
                new Color(UiKit.Ink, 0.06f), new Color(UiKit.Ink, 0), new Color(UiKit.Ink, 0), new Color(UiKit.Ink, 0.06f));
            pen.Line(new Color(UiKit.Ink, 0.13f), 1, x, rect.Position.Y + 2, x, rect.End.Y - 2, 0.4f);
        }

        pen.Print(toCanvasItem);
    }
}
