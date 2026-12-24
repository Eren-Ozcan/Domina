using Godot;

namespace Domina.Game;

/// <summary>
/// A piece of paper as a panel wears it: fibre, a torn edge, a hard shadow, and an ink line where it has one.
/// </summary>
/// <remarks>
/// It is a style and not a node, so a panel or a button is given it like any other and lays out exactly as
/// it did. It is drawn when the control is, which is when something about it changes, and never per frame.
/// </remarks>
public sealed partial class PaperBox : StyleBox
{
    /// <summary>The shadow every sheet casts, down and to the right, with no blur to it.</summary>
    private static readonly Color Cast = new(0.035f, 0.026f, 0.018f, 0.50f);

    /// <summary>The paper's own colour; clear for a box that is only a line.</summary>
    public Color Paper { get; init; } = Colors.Transparent;

    /// <summary>The line round it.</summary>
    public Color? Line { get; init; }

    /// <summary>How wide that line is.</summary>
    public float Width { get; init; } = 2;

    /// <summary>A second, thinner line inside the first.</summary>
    public Color? Inner { get; init; }

    /// <summary>How far in the second line stands.</summary>
    public float Inset { get; init; } = 5;

    /// <summary>How far the shadow falls.</summary>
    public float Shadow { get; init; }

    /// <summary>How deep the edge is torn.</summary>
    public float Torn { get; init; }

    /// <summary>How strongly the fibres show.</summary>
    public float Fibre { get; init; }

    /// <summary>How dark the paper has gone along its edges.</summary>
    public float Aged { get; init; }

    /// <summary>How much of each corner is cut away.</summary>
    public float Cut { get; init; }

    /// <summary>How much of the upper right corner is turned down.</summary>
    public float Folded { get; init; }

    /// <summary>Carved lines over the paper: an act that is refused.</summary>
    public Color? Carved { get; init; }

    /// <summary>A strip down the left side: the row that is chosen, or whose man it is.</summary>
    public Color? Strip { get; init; }

    /// <summary>How wide the strip is.</summary>
    public float StripWidth { get; init; } = 6;

    /// <summary>Where the paper has gone from its place: up under the hand, down when it is pressed.</summary>
    public Vector2 Moved { get; init; }

    /// <summary>How far past its own box it is drawn.</summary>
    public float Grown { get; init; }

    /// <summary>Is it held to a board by a nail through its head?</summary>
    public bool Nailed { get; init; }

    /// <summary>How far out of true it hangs. The words on it stay level.</summary>
    public float Askew { get; init; }

    /// <summary>Gives it the room round its contents.</summary>
    public PaperBox Room(float sides, float ends)
    {
        ContentMarginLeft = ContentMarginRight = sides;
        ContentMarginTop = ContentMarginBottom = ends;
        return this;
    }

    /// <summary>The same room, with the words moved along with the paper.</summary>
    public PaperBox RoomMoved(float sides, float ends)
    {
        ContentMarginLeft = sides + Moved.X;
        ContentMarginRight = sides - Moved.X;
        ContentMarginTop = ends + Moved.Y;
        ContentMarginBottom = ends - Moved.Y;
        return this;
    }

    /// <inheritdoc/>
    public override Rect2 _GetDrawRect(Rect2 rect) => rect.Grow(Math.Max(Shadow + 6, Grown + 6));

    /// <inheritdoc/>
    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        Rect2 box = new Rect2(rect.Position + Moved, rect.Size).Grow(Grown);
        if (box.Size.X < 2 || box.Size.Y < 2)
        {
            return;
        }

        float salt = (box.Size.X * 0.37f) + (box.Size.Y * 0.11f);
        List<Vector2> edge = Outline(box, salt);
        PaperPen pen = new();

        if (Shadow > 0 && Paper.A > 0)
        {
            // The shadow is of the sheet and not of its fibres: a torn edge on a shape that lets light through lies
            // over itself at the notches and comes out as a row of dark ticks.
            Vector2 fall = new(Shadow, Shadow);
            pen.FillRound(Cast, [.. Outline(box, salt, torn: false).Select(point => point + fall)]);
        }

        if (Paper.A > 0)
        {
            pen.FillRound(Paper, edge);
        }

        if (Aged > 0)
        {
            Age(pen, box);
        }

        if (Carved is Color carved)
        {
            pen.Hatch(carved, box.Grow(-2), 9, 1.2f);
        }

        pen.Print(toCanvasItem);

        if (Fibre > 0 && box.Size.X > 10 && box.Size.Y > 10)
        {
            Rect2 inside = box.Grow(-Math.Max(Torn, 0.5f) - Askew - (Cut * 0.3f));

            // Which piece of the stock it was cut from goes by the size of the sheet, so that three slips side
            // by side are not three copies of the same corner.
            int cut = ((int)box.Size.X / 7) + ((int)box.Size.Y / 5);
            RenderingServer.CanvasItemAddTextureRect(
                toCanvasItem, inside, PaperStock.Piece(cut).GetRid(), tile: true, new Color(1, 1, 1, Fibre));
        }

        if (Strip is Color strip)
        {
            pen.Box(strip, box.Position.X, box.Position.Y, StripWidth, box.Size.Y);
        }

        float fold = Fold(box);
        if (fold > 0)
        {
            Vector2 corner = new(box.End.X, box.Position.Y);
            pen.Fill(
                Paper.Darkened(0.20f),
                corner + new Vector2(-fold, 0),
                corner + new Vector2(0, fold),
                corner + new Vector2(-fold, fold));
            pen.Line(Line ?? UiKit.Edge, 1.2f, corner.X - fold, corner.Y, corner.X - fold, corner.Y + fold, 0.2f);
            pen.Line(Line ?? UiKit.Edge, 1.2f, corner.X - fold, corner.Y + fold, corner.X, corner.Y + fold, 0.2f);
        }

        if (Line is Color line && Width > 0)
        {
            pen.Stroke(line, Width, edge, uneven: 0.38f, closed: true);
        }
        else if (Paper.A > 0.9f && Torn > 0)
        {
            // The thickness of the sheet itself: without it a pale paper on a pale one has no edge at all.
            pen.Stroke(new Color(UiKit.Ink, 0.22f), 1.1f, edge, closed: true);
        }

        if (Inner is Color inner)
        {
            pen.Stroke(inner, 1.2f, Outline(box.Grow(-Inset), salt, torn: false), uneven: 0.3f, closed: true);
        }

        if (Nailed)
        {
            Nail(pen, new Vector2(box.GetCenter().X, box.Position.Y + 13));
        }

        pen.Print(toCanvasItem);
    }

    /// <summary>The turned corner is never more than a fifth of a small slip.</summary>
    private float Fold(Rect2 box) => Math.Min(Folded, box.Size.Y * 0.2f);

    private List<Vector2> Outline(Rect2 box, float salt, bool torn = true)
    {
        if (Cut > 0)
        {
            Vector2 a = box.Position;
            Vector2 b = box.End;
            return
            [
                new(a.X + Cut, a.Y), new(b.X - Cut, a.Y), new(b.X, a.Y + Cut), new(b.X, b.Y - Cut),
                new(b.X - Cut, b.Y), new(a.X + Cut, b.Y), new(a.X, b.Y - Cut), new(a.X, a.Y + Cut),
            ];
        }

        if (Fold(box) is > 0 and float fold)
        {
            return
            [
                box.Position, new(box.End.X - fold, box.Position.Y), new(box.End.X, box.Position.Y + fold),
                box.End, new(box.Position.X, box.End.Y),
            ];
        }

        List<Vector2> edge = PaperPen.Deckled(box, torn ? Torn : 0, salt);

        if (Askew != 0)
        {
            Vector2 middle = box.GetCenter();
            float turn = Askew / Math.Max(1, box.Size.X) * 2;
            for (int i = 0; i < edge.Count; i++)
            {
                edge[i] = middle + (edge[i] - middle).Rotated(turn);
            }
        }

        return edge;
    }

    /// <summary>The paper has gone brown from its edges inward, further in some places than in others.</summary>
    private void Age(PaperPen pen, Rect2 box)
    {
        Color brown = new(0.36f, 0.24f, 0.11f, Aged);
        Color none = new(brown, 0);
        const float Step = 46f;

        void Side(Vector2 from, Vector2 to, Vector2 inward, float salt)
        {
            float length = from.DistanceTo(to);
            Vector2 way = (to - from) / Math.Max(1, length);
            float Deep(float at) => 30 + (18 * PaperPen.Drift((at * 0.012f) + salt));

            for (float at = 0; at < length; at += Step)
            {
                float next = Math.Min(length, at + Step);
                Vector2 a = from + (way * at);
                Vector2 b = from + (way * next);
                pen.Quad(a, b, b + (inward * Deep(next)), a + (inward * Deep(at)), brown, brown, none, none);
            }
        }

        Rect2 inside = box.Grow(-Torn);
        Vector2 topRight = new(inside.End.X, inside.Position.Y);
        Vector2 footLeft = new(inside.Position.X, inside.End.Y);
        Side(inside.Position, topRight, Vector2.Down, 3);
        Side(footLeft, inside.End, Vector2.Up, 47);
        Side(inside.Position, footLeft, Vector2.Right, 91);
        Side(topRight, inside.End, Vector2.Left, 133);
    }

    private static void Nail(PaperPen pen, Vector2 at)
    {
        pen.Disc(new Color(UiKit.Ink, 0.35f), at + new Vector2(3, 4), 6);
        pen.Disc(UiKit.Ink, at, 6);
        pen.Disc(UiKit.Muted, at + new Vector2(-1, -1), 4.2f);
        pen.Disc(UiKit.NightMuted, at + new Vector2(-2, -2), 1.6f);
    }
}
