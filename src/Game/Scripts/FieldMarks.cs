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

    private IReadOnlyDictionary<WarriorId, ScenePoint> _places = new Dictionary<WarriorId, ScenePoint>();

    /// <summary>This frame's marks.</summary>
    public IReadOnlyList<FieldMark> Marks { get; set; } = [];

    /// <summary>Finds every plate its place. Called once a frame, after the marks are set.</summary>
    public void Lay(double delta) => _places = _spread.Place(
        [.. Marks.Where(one => one.Alive).Select(one => new PlateAsk(one.Id, one.Spot.Drawn, one.Head, WideOf(one.Name), one.Face))],
        Top,
        delta);

    private static float WideOf(string name) => Mathf.Max(
        (UiKit.Display ?? ThemeDB.FallbackFont).GetStringSize(name, HorizontalAlignment.Left, -1, NameSize).X + 20, 58);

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

        foreach (FieldMark mark in Marks.Where(one => one.Alive).OrderBy(one => one.Spot.Drawn.Y))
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

    private void Plate(in FieldMark mark)
    {
        Font face = UiKit.Display ?? ThemeDB.FallbackFont;
        float wide = WideOf(mark.Name);
        ScenePoint at = _places.GetValueOrDefault(mark.Id, PlateSpread.OverHead(mark.Spot.Drawn, mark.Head));
        Rect2 plate = new(at.X - (wide / 2), at.Y, wide, PlateSpread.High);

        bool spent = mark.Health <= 0.25f;
        Color ground = mark.Ours ? UiKit.PaperInk : UiKit.Night;
        Color ink = mark.Ours ? UiKit.Ink : UiKit.OchreLit;

        // A plate that had to give way is tied to its man, the way a ring is tied to its ground.
        Vector2 crown = new(mark.Spot.Drawn.X, mark.Spot.Drawn.Y - mark.Head - 4);
        Vector2 hangs = new(Mathf.Clamp(crown.X, plate.Position.X + 6, plate.End.X - 6), plate.End.Y);
        if (hangs.DistanceTo(crown) > 22)
        {
            DrawLine(hangs, crown, new Color(SceneryInk.Sumi, 0.7f), 5f, antialiased: true);
            DrawLine(hangs, crown, mark.Ours ? UiKit.PaperInk : UiKit.OchreLit, 2f, antialiased: true);
        }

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
