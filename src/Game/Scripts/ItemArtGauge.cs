using Godot;

namespace Domina.Game;

/// <summary>
/// A measured run cut in ten: what a man has now, what a wound has taken off it, and the mark he is held against.
/// </summary>
public sealed partial class ItemArtGauge : Control
{
    /// <summary>How much of the run is full, 0 to 1.</summary>
    public float Share { get; init; }

    /// <summary>How much of it he was built to; the part between is what he has lost for now.</summary>
    public float Built { get; init; }

    /// <summary>Where somebody else stands on the same run; below zero for nobody.</summary>
    public float Mark { get; init; } = -1;

    /// <summary>What the full part is printed in.</summary>
    public Color Ink { get; init; } = UiKit.Ink;

    /// <summary>A run of this height, as wide as its column.</summary>
    public static ItemArtGauge Of(double share, Color? ink = null, double? built = null, double mark = -1, float height = 10, float least = 60) => new()
    {
        Share = (float)Math.Clamp(share, 0, 1),
        Built = (float)Math.Clamp(built ?? share, 0, 1),
        Mark = (float)mark,
        Ink = ink ?? UiKit.Ink,
        CustomMinimumSize = new Vector2(least, height),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <inheritdoc/>
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), UiKit.Edge);
        if (Built > Share)
        {
            DrawRect(new Rect2(Size.X * Share, 0, Size.X * (Built - Share), Size.Y), new Color(UiKit.Brick, 0.55f));
        }

        DrawRect(new Rect2(0, 0, Size.X * Share, Size.Y), Ink);
        for (int i = 1; i < 10; i++)
        {
            DrawRect(new Rect2(MathF.Round(Size.X * i / 10f), 0, 1.5f, Size.Y), new Color(UiKit.Raised, 0.8f));
        }

        if (Mark >= 0)
        {
            float x = MathF.Round(Size.X * Math.Clamp(Mark, 0, 1));
            DrawRect(new Rect2(x - 2.5f, -4, 5, Size.Y + 8), UiKit.Raised);
            DrawRect(new Rect2(x - 1.5f, -4, 3, Size.Y + 8), UiKit.Brick);
        }
    }
}
