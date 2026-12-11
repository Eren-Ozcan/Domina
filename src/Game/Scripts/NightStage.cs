using Godot;

namespace Domina.Game;

/// <summary>
/// The night both the yard and the title are drawn on, for a window of any shape.
/// </summary>
/// <remarks>
/// <para>
/// The set was drawn on a sheet 1920 wide and 1080 deep. A wider window showed the end of that sheet as a
/// hard black edge down the right, and a taller one showed a band of nothing along the foot. The things
/// standing on the set keep the places they were drawn at, on a <b>stage</b> that stays in the middle of the
/// window; only what has no end of its own — the sky, the wall, the ground, the town's roofs — goes on
/// past it.
/// </para>
/// </remarks>
public static class NightStage
{
    /// <summary>How wide the set was drawn.</summary>
    public const float Width = 1920f;

    /// <summary>The part of the page the set stands on: its own width, or the window's when that is less.</summary>
    public static Control On(Control page)
    {
        ArgumentNullException.ThrowIfNull(page);

        Control stage = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        page.AddChild(stage);

        void Fit()
        {
            stage.Position = new Vector2(Margin(page), 0);
            stage.Size = new Vector2(Mathf.Min(page.Size.X, Width), page.Size.Y);
        }

        page.Resized += Fit;
        Fit();
        return stage;
    }

    /// <summary>How much window there is on each side of the stage.</summary>
    public static float Margin(Control page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return Mathf.Max(0, Mathf.Floor((page.Size.X - Width) / 2));
    }

    /// <summary>A flat band across the whole window.</summary>
    /// <param name="height">How deep it is; <c>null</c> runs it to the foot of the window.</param>
    public static void Band(Control page, float top, float? height, Color colour)
    {
        ArgumentNullException.ThrowIfNull(page);

        page.AddChild(new ColorRect
        {
            Color = colour,
            AnchorRight = 1,
            AnchorBottom = height is null ? 1 : 0,
            OffsetTop = top,
            OffsetBottom = height is float deep ? top + deep : 0,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
    }

    /// <summary>The roofs of the town, one broken line that goes on for as long as the window does.</summary>
    /// <remarks>Past each end of the stage the same line is turned over, so it meets itself without a step.</remarks>
    public static void Roofs(Control stage, float top)
    {
        ArgumentNullException.ThrowIfNull(stage);

        Control piece = new() { Position = new Vector2(0, top), MouseFilter = Control.MouseFilterEnum.Ignore };
        piece.Draw += () =>
        {
            foreach ((Color fill, Vector2[] points) in YardArt.Roofs())
            {
                piece.DrawColoredPolygon(points, fill);
                piece.DrawColoredPolygon([.. points.Select(point => new Vector2(-point.X, point.Y))], fill);
                piece.DrawColoredPolygon([.. points.Select(point => new Vector2((2 * Width) - point.X, point.Y))], fill);
            }
        };

        stage.AddChild(piece);
    }
}
