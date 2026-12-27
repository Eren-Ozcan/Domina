using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>What one man's mark says this frame.</summary>
/// <param name="Name">His own name for ours, his number on the board for theirs.</param>
/// <param name="Ours">Whose he is: said by a light plate or a dark one, not only by hue.</param>
/// <param name="Alive">A man who is down has no plate; his card says it.</param>
/// <param name="Health">What is left of him, 0 to 1.</param>
/// <param name="Spot">Where he stands and where he is drawn.</param>
/// <param name="Head">How high over his feet the plate sits.</param>
public readonly record struct FieldMark(
    string Name,
    bool Ours,
    bool Alive,
    float Health,
    FieldSpot Spot,
    float Head)
{
    /// <summary>Whose mark it is, so that his plate stays where it was put from one frame to the next.</summary>
    public WarriorId Id { get; init; }

    /// <summary>The middle of his face as he is bent now.</summary>
    public ScenePoint Face { get; init; }

    /// <summary>Reads what his figure covers as he is posed now, his weapon with it.</summary>
    public Func<IReadOnlyList<BodyPiece>>? Body { get; init; }
}

/// <summary>
/// The rings under the men's feet, or the plates over their heads — one node draws one of the two.
/// </summary>
/// <remarks>
/// The rings go under every figure and the plates over every figure, so they are two nodes at the two
/// ends of the draw order rather than one in the middle of it.
/// </remarks>
public sealed partial class FieldMarks : Node2D
{
    private const int NameSize = 20;

    /// <summary>Rings on the ground, or plates over the heads.</summary>
    public bool Underfoot { get; init; }

    /// <summary>The line no plate is moved above: the cards end there.</summary>
    public float Top { get; init; }

    private readonly PlateSpread _spread = new();

    private readonly List<PlateAsk> _asks = [];

    private readonly Dictionary<string, float> _wide = [];

    private IReadOnlyDictionary<WarriorId, ScenePoint> _places = new Dictionary<WarriorId, ScenePoint>();

    /// <summary>This frame's marks.</summary>
    public IReadOnlyList<FieldMark> Marks { get; set; } = [];

    /// <summary>Finds every plate its place. Called once a frame, after the marks are set.</summary>
    public void Lay(double delta)
    {
        _asks.Clear();
        foreach (FieldMark one in Marks)
        {
            if (one.Alive)
            {
                _asks.Add(new PlateAsk(one.Id, one.Spot.Drawn, one.Head, WideOf(one.Name), one.Face, one.Body));
            }
        }

        _places = _spread.Place(_asks, Top, delta);
    }

    /// <summary>How wide a man's plate is. A name is measured once: the font does not change while they fight.</summary>
    private float WideOf(string name)
    {
        if (!_wide.TryGetValue(name, out float wide))
        {
            Font face = UiKit.Display ?? ThemeDB.FallbackFont;
            _wide[name] = wide = Mathf.Max(face.GetStringSize(name, HorizontalAlignment.Left, -1, NameSize).X + 20, 58);
        }

        return wide;
    }

    public override void _Draw()
    {
        if (Underfoot)
        {
            foreach (FieldMark mark in Marks)
            {
                if (mark.Alive)
                {
                    Ring(mark);
                }
            }

            return;
        }

        // Every tie before any plate: one that has to pass a neighbour goes under his name and not across it.
        FieldMark[] standing = [.. Marks.Where(one => one.Alive).OrderBy(one => one.Spot.Drawn.Y)];
        foreach (FieldMark mark in standing)
        {
            Tie(mark);
        }

        foreach (FieldMark mark in standing)
        {
            Plate(mark);
        }
    }

    /// <summary>
    /// The ground he holds, and the ground he is drawn on, tied together when they are not the same.
    /// </summary>
    private void Ring(in FieldMark mark)
    {
        Vector2 stands = new(mark.Spot.True.X, mark.Spot.True.Y);
        Vector2 drawn = new(mark.Spot.Drawn.X, mark.Spot.Drawn.Y);
        Color ink = mark.Ours ? UiKit.IndigoInk : UiKit.OchreLit;

        if (stands.DistanceTo(drawn) > 26)
        {
            DrawLine(stands, drawn, new Color(SceneryInk.Sumi, 0.55f), 4.5f, antialiased: true);
            DrawLine(stands, drawn, new Color(ink, 0.7f), 2f, antialiased: true);
            DrawCircle(stands, 7f, new Color(SceneryInk.Sumi, 0.7f), antialiased: true);
            DrawCircle(stands, 5f, new Color(ink, 0.9f), antialiased: true);
        }

        Vector2[] ring = new Vector2[25];

        for (int i = 0; i < ring.Length; i++)
        {
            float turn = i * Mathf.Tau / (ring.Length - 1);
            ring[i] = drawn + new Vector2(Mathf.Cos(turn) * 62f, Mathf.Sin(turn) * 17f);
        }

        // Ours stand on a filled disc and theirs inside an empty ring: the two sides differ in shape
        // and in value, so a player who does not see indigo against ochre still counts them.
        // Both rings are laid on a wider one of ink, because the ground under them may be pale.
        DrawColoredPolygon(ring[..^1], mark.Ours ? new Color(UiKit.IndigoInk, 0.42f) : new Color(SceneryInk.Sumi, 0.46f));
        DrawPolyline(ring, new Color(SceneryInk.Sumi, 0.85f), mark.Ours ? 6f : 7f, antialiased: true);
        DrawPolyline(ring, ink, mark.Ours ? 2.5f : 3f, antialiased: true);
    }

    private Rect2 PlateOf(in FieldMark mark)
    {
        float wide = WideOf(mark.Name);
        ScenePoint at = _places.GetValueOrDefault(mark.Id, PlateSpread.OverHead(mark.Spot.Drawn, mark.Head));
        return new Rect2(at.X - (wide / 2), at.Y, wide, PlateSpread.High);
    }

    /// <summary>Ties a plate that had to give way to its man, the way a ring is tied to its ground.</summary>
    /// <remarks>
    /// The tie ends at the edge of his head as he is bent now: where his head would be if he stood straight, another
    /// man may stand. It comes up as the gap opens, or it would blink with every blow he leans into.
    /// </remarks>
    private void Tie(in FieldMark mark)
    {
        Rect2 plate = PlateOf(mark);
        Vector2 middle = new(mark.Face.X, mark.Face.Y);
        Vector2 hangs = new(
            Mathf.Clamp(middle.X, plate.Position.X + 6, plate.End.X - 6), Mathf.Clamp(middle.Y, plate.Position.Y + 6, plate.End.Y));
        Vector2 head = middle.MoveToward(hangs, mark.Head * 0.1f);
        float seen = Mathf.Clamp((hangs.DistanceTo(head) - 22) / 20, 0, 1);
        if (seen > 0)
        {
            Color thread = new(mark.Ours ? UiKit.PaperInk : UiKit.OchreLit, seen);
            DrawLine(hangs, head, new Color(SceneryInk.Sumi, 0.8f * seen), 6f, antialiased: true);
            DrawCircle(head, 6f, new Color(SceneryInk.Sumi, 0.8f * seen), antialiased: true);
            DrawLine(hangs, head, thread, 2.5f, antialiased: true);
            DrawCircle(head, 4f, thread, antialiased: true);
        }
    }

    private void Plate(in FieldMark mark)
    {
        Font face = UiKit.Display ?? ThemeDB.FallbackFont;
        Rect2 plate = PlateOf(mark);
        float wide = plate.Size.X;

        bool spent = mark.Health <= 0.25f;
        Color ground = mark.Ours ? UiKit.PaperInk : UiKit.Night;
        Color ink = mark.Ours ? UiKit.Ink : UiKit.OchreLit;

        DrawRect(plate, ground);
        DrawRect(plate, spent ? UiKit.BrickLit : mark.Ours ? UiKit.Indigo : UiKit.OchreLit, filled: false, width: spent ? 4 : 2);
        DrawString(
            face,
            plate.Position + new Vector2(0, 24),
            mark.Name,
            HorizontalAlignment.Center,
            wide,
            NameSize,
            ink);

        Rect2 trough = new(plate.Position + new Vector2(7, 30), new Vector2(wide - 14, 5));
        DrawRect(trough, mark.Ours ? UiKit.Edge : UiKit.NightEdge);
        DrawRect(
            new Rect2(trough.Position, new Vector2(trough.Size.X * Mathf.Clamp(mark.Health, 0, 1), 5)),
            spent ? UiKit.Vermilion : mark.Ours ? UiKit.Indigo : UiKit.OchreLit);
    }
}
