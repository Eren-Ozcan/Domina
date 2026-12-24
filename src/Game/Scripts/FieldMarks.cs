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
    float Head);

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

    /// <summary>This frame's marks.</summary>
    public IReadOnlyList<FieldMark> Marks { get; set; } = [];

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

        List<Rect2> taken = [];

        foreach (FieldMark mark in Marks.Where(one => one.Alive).OrderBy(one => one.Spot.Drawn.Y))
        {
            Plate(mark, taken);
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

    private void Plate(in FieldMark mark, List<Rect2> taken)
    {
        Font face = UiKit.Display ?? ThemeDB.FallbackFont;
        float wide = Mathf.Max(face.GetStringSize(mark.Name, HorizontalAlignment.Left, -1, NameSize).X + 20, 58);
        Rect2 plate = new(
            mark.Spot.Drawn.X - (wide / 2),
            mark.Spot.Drawn.Y - mark.Head - 52,
            wide,
            40);

        for (int tries = 0; tries < 6 && taken.Any(one => one.Grow(3).Intersects(plate)); tries++)
        {
            plate.Position += new Vector2(0, -46);
        }

        taken.Add(plate);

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
