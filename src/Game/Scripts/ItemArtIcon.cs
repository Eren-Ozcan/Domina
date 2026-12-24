using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>One drawn thing on a sheet, printed at the size the window shows it at.</summary>
public sealed partial class ItemArtIcon : Control
{
    // The sizes the sheets lay things out at. They are here so that ItemArtWarm prints the same ones.
    /// <summary>A weapon on the roster's rack.</summary>
    public static readonly Vector2 RackPlate = new(132, 48);

    /// <summary>The weapon a man at the counter carries.</summary>
    public static readonly Vector2 HeldPlate = new(200, 62);

    /// <summary>The weapon a man on the roster carries.</summary>
    public static readonly Vector2 CarriedPlate = new(136, 72);

    /// <summary>The armour a man on the roster wears.</summary>
    public static readonly Vector2 CoatPlate = new(72, 72);

    /// <summary>A charm.</summary>
    public static readonly Vector2 CharmPlate = new(48, 48);

    /// <summary>A piece of armour that is worn.</summary>
    public static readonly Vector2 WornPlate = new(64, 64);

    /// <summary>A piece of armour beside the button that buys it.</summary>
    public static readonly Vector2 OfferSize = new(46, 46);

    /// <summary>A thing for the throwing slot.</summary>
    public static readonly Vector2 ThrownPlate = new(58, 58);

    /// <summary>The flask on the cart.</summary>
    public static readonly Vector2 FlaskPlate = new(132, 132);

    /// <summary>The coins beside a sum.</summary>
    public static readonly Vector2 PurseSize = new(36, 36);

    private ImageTexture? _print;

    /// <summary>What is drawn.</summary>
    public ItemArtKind Kind { get; init; }

    /// <summary>Whether it stands on a pressed plate of its own.</summary>
    public bool Plate { get; init; }

    /// <summary>Printed in ash: it cannot be had today.</summary>
    public bool Grey { get; init; }

    /// <summary>A thing at the size asked for.</summary>
    public static ItemArtIcon Of(ItemArtKind kind, float width, float height, bool plate = true, bool grey = false) => new()
    {
        Kind = kind,
        Plate = plate,
        Grey = grey,
        CustomMinimumSize = new Vector2(width, height),
        MouseFilter = MouseFilterEnum.Ignore,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
    };

    /// <summary>A thing at one of the sizes above.</summary>
    public static ItemArtIcon Of(ItemArtKind kind, Vector2 size, bool plate = true, bool grey = false) =>
        Of(kind, size.X, size.Y, plate, grey);

    /// <summary>How many of the window's pixels a rectangle of this control takes.</summary>
    /// <remarks>
    /// The page is laid out at one size and shown at the window's, so a print made at the page's size is stretched
    /// or squeezed on nearly every screen.
    /// </remarks>
    public static Vector2I PixelsOf(Control on, Vector2 size)
    {
        ArgumentNullException.ThrowIfNull(on);
        Vector2 scale = on.IsInsideTree() ? (on.GetViewport().GetScreenTransform() * on.GetGlobalTransformWithCanvas()).Scale : Vector2.One;
        return PixelsOf(scale, size);
    }

    /// <summary>The same, for a page known only by its scale.</summary>
    public static Vector2I PixelsOf(Vector2 scale, Vector2 size)
    {
        return new Vector2I(
            Math.Clamp((int)MathF.Round(size.X * scale.X), 1, 1024),
            Math.Clamp((int)MathF.Round(size.Y * scale.Y), 1, 1024));
    }

    /// <inheritdoc/>
    public override void _EnterTree() => GetViewport().SizeChanged += QueueRedraw;

    /// <inheritdoc/>
    public override void _ExitTree() => GetViewport().SizeChanged -= QueueRedraw;

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (Size.X < 1 || Size.Y < 1)
        {
            return;
        }

        if (Plate)
        {
            DrawRect(new Rect2(Vector2.Zero, Size), UiKit.Pressed);
            DrawRect(new Rect2(Vector2.Zero, Size), UiKit.Edge, filled: false, width: 1);
        }

        if (Kind == ItemArtKind.None)
        {
            return;
        }

        // Kept here as well as in the store of prints: the canvas holds only a number for it.
        float edge = Plate ? 3 : 0;
        Rect2 room = new Rect2(Vector2.Zero, Size).Grow(-edge);
        Vector2I pixels = PixelsOf(this, room.Size);
        _print = ItemArt.Print(Kind, pixels.X, pixels.Y, Grey);
        DrawTextureRect(_print, room, tile: false);
    }
}
