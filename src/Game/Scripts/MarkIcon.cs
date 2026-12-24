using Godot;

namespace Domina.Game;

/// <summary>The emblems the screens are allowed to draw.</summary>
/// <remarks>
/// The list is deliberately short. An emblem is here to tell two chips apart at a glance in a row of
/// eight, not to illustrate anything: whenever a new one would only repeat what the caption beside it
/// already says, it is not added.
/// </remarks>
public enum Mark
{
    /// <summary>No emblem — the caption stands on its own.</summary>
    None,

    /// <summary>Gold: a coin.</summary>
    Coin,

    /// <summary>Food: an ear of rice.</summary>
    Grain,

    /// <summary>Water: a drop.</summary>
    Drop,

    /// <summary>Medicine: the physician's gourd.</summary>
    Cross,

    /// <summary>Sake: a cup.</summary>
    Cup,

    /// <summary>Spirits, and anything else about how the men feel: a flame.</summary>
    Flame,

    /// <summary>A warrior, and a count of them: a head and shoulders.</summary>
    Person,

    /// <summary>The dead: a stone.</summary>
    Grave,

    /// <summary>A weapon, a fight, a bounty: a blade.</summary>
    Blade,

    /// <summary>Armour, the quartermaster, anything defended: a cuirass.</summary>
    Shield,

    /// <summary>The school and what is learned there: a scroll.</summary>
    Scroll,

    /// <summary>The province, a posting, a patron's house: a pennant.</summary>
    Banner,

    /// <summary>The day and the season's clock: a sun.</summary>
    Sun,
}

/// <summary>
/// Draws one <see cref="Mark"/> inside its own box, in a single colour.
/// </summary>
/// <remarks>
/// <para>
/// Each mark is a seal: a solid shape with its lines cut out of it, so it has one ink and still has a drawing in
/// it. It is cut in a box of twelve, which is also the least size it is printed at; a groove is a pixel there.
/// </para>
/// <para>
/// The control never picks its own colour: the caller passes the ink it wants, because an emblem that argued with
/// the text beside it would be the exact noise these were added to remove.
/// </para>
/// </remarks>
public sealed partial class MarkIcon : Control
{
    private static readonly Dictionary<(Mark, int), ImageTexture> Printed = [];

    private ImageTexture? _print;

    /// <summary>Which emblem to draw.</summary>
    public Mark Mark { get; init; }

    /// <summary>The one colour it is drawn in.</summary>
    public Color Tint { get; init; } = Colors.White;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _EnterTree() => GetViewport().SizeChanged += QueueRedraw;

    public override void _ExitTree() => GetViewport().SizeChanged -= QueueRedraw;

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        if (s <= 0 || Mark == Mark.None)
        {
            return;
        }

        int pixels = ItemArtIcon.PixelsOf(this, new Vector2(s, s)).X;
        _print = Print(Mark, pixels);
        DrawTextureRect(_print, new Rect2((Size - new Vector2(s, s)) / 2f, new Vector2(s, s)), tile: false, Tint);
    }

    /// <summary>The seal in white, for the caller's colour to be laid over.</summary>
    public static ImageTexture Print(Mark mark, int pixels)
    {
        if (Printed.TryGetValue((mark, pixels), out ImageTexture? known))
        {
            return known;
        }

        ItemArtInk block = new(pixels, pixels, new Transform2D(0, Vector2.One * (pixels / 12f), 0, Vector2.Zero)) { LeastInk = 0.9f };
        Cut(block, mark);
        ImageTexture print = ImageTexture.CreateFromImage(block.Print());
        Printed[(mark, pixels)] = print;
        return print;
    }

    private static void Cut(ItemArtInk b, Mark mark)
    {
        Color ink = Colors.White;
        switch (mark)
        {
            case Mark.Coin:
                // The round coin with the square hole.
                b.Dot(6, 6, 5.7f, ink).Carve("4.2,4.2! 7.8,4.2! 7.8,7.8! 4.2,7.8!");
                break;

            case Mark.Grain:
                // An ear of rice, bent by its own weight.
                b.Line("3,11.8 4,7 6.6,3", ink, 1.1f)
                    .Fill("6.4,4.6! 6.6,1.6 9.4,0! 9.4,3", ink)
                    .Fill("5.6,7! 7,4.4 10.6,3.8! 9.4,6.8", ink)
                    .Fill("4.8,9.6! 6.4,7.2 10,7! 8.6,9.8", ink)
                    .Fill("4.6,6! 2,4.8 1.8,1.4! 4.8,2.8", ink)
                    .Fill("3.6,9.4! 1.2,8.2 0.6,5! 3.6,6.2", ink);
                break;

            case Mark.Drop:
                b.Fill("6,0! 9.2,4.8 10,8 8.4,11 6,11.9 3.6,11 2,8 2.8,4.8", ink).Groove("4.1,7.4 4.6,9.2 6.2,10", 1.1f);
                break;

            case Mark.Cross:
                // The physician's gourd. A cross says a hospital, and there is none for three hundred years.
                b.Dot(6, 8.2f, 3.8f, ink).Dot(6, 3.6f, 2.5f, ink).Fill("5.1,0! 7,0! 6.8,2! 5.2,2!", ink)
                    .Groove("3.6,5.7 6,6.3 8.4,5.7", 1f);
                break;

            case Mark.Cup:
                b.Fill("0.4,3.4! 11.6,3.4! 10.4,7.4 7.8,9.2! 8.4,11! 3.6,11! 4.2,9.2! 1.6,7.4", ink)
                    .Groove("1.6,5 10.4,5", 0.9f);
                break;

            case Mark.Flame:
                b.Fill("6.6,0! 9.8,4 9.4,5.6! 10.4,5! 11,8 9.2,11.2 6,12 2.8,11.2 1,8.2 2.2,5! 3.6,6! 3.8,3", ink)
                    .Carve("6.2,6! 7.8,8.4 7.4,10.4 6,10.9 4.6,10.4 4.4,8.8");
                break;

            case Mark.Person:
                // A head with a topknot over a crossed collar.
                b.Dot(6, 3.9f, 2.5f, ink).Fill("4.6,0! 7.6,0! 6.9,2! 5.1,2!", ink)
                    .Fill("0.6,12! 1.4,8.6 4.4,7! 7.6,7! 10.6,8.6 11.4,12!", ink)
                    .Groove("4.4,7 6.2,9.4 6.2,12", 0.9f).Groove("7.6,7 6.2,9.4", 0.9f);
                break;

            case Mark.Grave:
                // The stone on its step.
                b.Fill("3.4,9! 3.4,1.6! 6,0! 8.6,1.6! 8.6,9!", ink).Fill("1,9.8! 11,9.8! 11,12! 1,12!", ink)
                    .Groove("6,2.8 6,7.4", 1f);
                break;

            case Mark.Blade:
                b.Fill("11.8,0.2! 11.2,3 5.4,8.4! 3.9,6.9! 9,1.4", ink)
                    .Line("2.6,5.8 6.4,9.6", ink, 1.3f)
                    .Line("3.6,8.6 0.9,11.3", ink, 1.8f);
                break;

            case Mark.Shield:
                // A cuirass: there are no shields in this war.
                b.Fill("1.8,0.6! 4,0.6! 4.6,2.6 7.4,2.6 8,0.6! 10.2,0.6! 11.2,4 10.4,8.4! 11.4,11.8! 0.6,11.8! 1.6,8.4! 0.8,4", ink)
                    .Groove("1,5.6 11,5.6", 0.9f).Groove("1.4,8.6 10.6,8.6", 0.9f);
                break;

            case Mark.Scroll:
                b.Fill("2.4,1.6! 9.6,1.6! 9.6,10.4! 2.4,10.4!", ink)
                    .Fill("0.8,0! 11.2,0! 11.2,2.2! 0.8,2.2!", ink).Fill("0.8,9.8! 11.2,9.8! 11.2,12! 0.8,12!", ink)
                    .Groove("4.4,3.6 4.4,8.4", 0.9f).Groove("7.4,3.6 7.4,7", 0.9f);
                break;

            case Mark.Banner:
                // The tall field banner on its bent pole.
                b.Fill("1.4,0! 2.8,0! 2.8,12! 1.4,12!", ink).Fill("1.4,0! 10.4,0! 10.4,1.3! 1.4,1.3!", ink)
                    .Fill("4,1.9! 10.4,1.9! 10.4,10! 4,10!", ink).Carve("7.2,3.9 9,5.8 7.2,7.7 5.4,5.8");
                break;

            case Mark.Sun:
                b.Dot(6, 6, 3.2f, ink);
                foreach (string ray in (string[])["6,0 6,1.7", "6,10.3 6,12", "0,6 1.7,6", "10.3,6 12,6", "1.8,1.8 3,3", "9,9 10.2,10.2", "1.8,10.2 3,9", "9,3 10.2,1.8"])
                {
                    b.Line(ray, ink, 1.2f);
                }

                break;

            default:
                break;
        }
    }
}
