using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The things on the sheets: every weapon, piece of armour, charm and store, cut with the ink contour and the two
/// or three flat tones the warriors are drawn in.
/// </summary>
/// <remarks>
/// <para>
/// A weapon is drawn lying along a line two hundred units long, the hand at the left end. On a square plate it is
/// laid corner to corner and on a wide one flat, so a rack of wide plates shows how long each one is. The rest is
/// drawn in a box of a hundred by a hundred.
/// </para>
/// <para>What separates two of them is always the silhouette, never the colour: the colour is lost first.</para>
/// </remarks>
public static class ItemArt
{
    private static readonly Color Ink = new(0.106f, 0.090f, 0.071f);
    private static readonly Color Steel = new(0.745f, 0.745f, 0.722f);
    private static readonly Color SteelLit = new(0.922f, 0.914f, 0.875f);
    private static readonly Color SteelTurned = new(0.494f, 0.498f, 0.498f);
    private static readonly Color Iron = new(0.353f, 0.337f, 0.329f);
    private static readonly Color IronLit = new(0.522f, 0.502f, 0.478f);
    private static readonly Color IronTurned = new(0.239f, 0.227f, 0.247f);
    private static readonly Color Wood = new(0.557f, 0.431f, 0.333f);
    private static readonly Color WoodLit = new(0.690f, 0.553f, 0.424f);
    private static readonly Color WoodTurned = new(0.369f, 0.278f, 0.220f);
    private static readonly Color Lacquer = new(0.192f, 0.157f, 0.141f);
    private static readonly Color LacquerLit = new(0.333f, 0.275f, 0.243f);
    private static readonly Color Indigo = new(0.184f, 0.255f, 0.408f);
    private static readonly Color IndigoTurned = new(0.122f, 0.165f, 0.290f);
    private static readonly Color IndigoLit = new(0.431f, 0.522f, 0.718f);
    private static readonly Color Paper = new(0.949f, 0.914f, 0.835f);
    private static readonly Color PaperTurned = new(0.792f, 0.725f, 0.608f);
    private static readonly Color Gilt = new(0.827f, 0.655f, 0.290f);
    private static readonly Color GiltLit = new(0.941f, 0.820f, 0.514f);
    private static readonly Color GiltTurned = new(0.604f, 0.443f, 0.176f);
    private static readonly Color Straw = new(0.812f, 0.690f, 0.443f);
    private static readonly Color StrawTurned = new(0.604f, 0.478f, 0.282f);

    /// <summary>Verdigris: what is on a poisoned edge. Nothing else is this green.</summary>
    private static readonly Color Verdigris = new(0.361f, 0.506f, 0.318f);

    private static readonly Color Skin = new(0.824f, 0.627f, 0.467f);
    private static readonly Color SkinTurned = new(0.639f, 0.439f, 0.310f);

    private static readonly Dictionary<(ItemArtKind, int, int, bool, bool), ImageTexture> Printed = [];

    /// <summary>The drawing of a thing, at the size it is shown at.</summary>
    /// <param name="kind">The thing.</param>
    /// <param name="width">The plate's width, in the screen's pixels.</param>
    /// <param name="height">Its height, in the screen's pixels.</param>
    /// <param name="grey">Printed in ash: it cannot be had today.</param>
    /// <param name="mipmaps">Whether it is to be turned and shrunk by the scene, as a thing in a man's hand is.</param>
    public static ImageTexture Print(ItemArtKind kind, int width, int height, bool grey = false, bool mipmaps = false)
    {
        (ItemArtKind, int, int, bool, bool) key = (kind, width, height, grey, mipmaps);
        return Printed.TryGetValue(key, out ImageTexture? known) ? known : Keep(key, Block(kind, width, height, grey, mipmaps));
    }

    /// <summary>The same print, for making off the main thread; <c>null</c> when it is made already.</summary>
    internal static ItemArtJob? Ahead(ItemArtKind kind, int width, int height, bool grey = false, bool mipmaps = false)
    {
        (ItemArtKind, int, int, bool, bool) key = (kind, width, height, grey, mipmaps);
        return Printed.ContainsKey(key) ? null : new ItemArtJob(key, () => Block(kind, width, height, grey, mipmaps), image => Keep(key, image));
    }

    private static ImageTexture Keep((ItemArtKind, int, int, bool, bool) key, Image image)
    {
        if (Printed.Count > 400)
        {
            Printed.Clear();
        }

        return Printed[key] = ImageTexture.CreateFromImage(image);
    }

    private static Image Block(ItemArtKind kind, int width, int height, bool grey, bool mipmaps)
    {
        ItemArtInk block = new(width, height, Place(kind, width, height)) { LeastInk = 1f };
        Cut(block, kind);
        return block.Print(grey ? Faded : null, mipmaps);
    }

    /// <summary>Where a point along a weapon falls on a print of it, in the print's pixels.</summary>
    public static Vector2 Along(ItemArtKind kind, int width, int height, float at) => Place(kind, width, height) * new Vector2(at, 0);

    /// <summary>How many of a print's pixels one unit of the drawing takes.</summary>
    public static float UnitOf(ItemArtKind kind, int width, int height) => Place(kind, width, height).X.Length();

    /// <summary>A refused thing keeps its drawing and loses its colour.</summary>
    private static Color Faded(Color colour)
    {
        Color flat = new(colour.Luminance, colour.Luminance * 0.97f, colour.Luminance * 0.9f, colour.A);
        return colour.Lerp(flat, 0.75f).Lerp(new Color(0.78f, 0.72f, 0.62f, colour.A), 0.28f);
    }

    private static Transform2D Place(ItemArtKind kind, int width, int height)
    {
        Vector2 middle = new(width / 2f, height / 2f);
        if (!ItemArtKinds.IsLong(kind))
        {
            float fit = MathF.Min(width, height) / 104f;
            return new Transform2D(0, Vector2.One * fit, 0, middle - (new Vector2(50, 50) * fit));
        }

        if (width > height * 1.8f)
        {
            // A long one fills the plate and a short one does not: the length is what the row is read for.
            float along = MathF.Min(width / 210f, height / (kind == ItemArtKind.Tetsubo ? 50f : 62f));
            Vector2 heart = kind switch
            {
                ItemArtKind.Katana => new Vector2(100, 1),
                ItemArtKind.Nodachi => new Vector2(100, -5),
                _ => new Vector2(100, 0),
            };
            return new Transform2D(0, Vector2.One * along, 0, middle - (heart * along));
        }

        // Corner to corner. A short weapon is brought closer, or it is a splinter on its plate.
        float across = MathF.Min(width, height) / (Short(kind) ? 102f : kind == ItemArtKind.Nodachi ? 170f : 164f);
        Transform2D turned = new(-Mathf.Pi / 4, Vector2.One * across, 0, Vector2.Zero);
        turned.Origin = middle - (turned.BasisXform(new Vector2(kind == ItemArtKind.Jitte ? 101 : 100, kind == ItemArtKind.Nodachi ? -6 : 0)));
        return turned;
    }

    private static bool Short(ItemArtKind kind) =>
        kind is ItemArtKind.Jitte or ItemArtKind.Sai or ItemArtKind.Tanto or ItemArtKind.PoisonedTanto;

    private static void Cut(ItemArtInk b, ItemArtKind kind)
    {
        switch (kind)
        {
            case ItemArtKind.Katana: Katana(b); break;
            case ItemArtKind.Nodachi: Nodachi(b); break;
            case ItemArtKind.Yari: Yari(b); break;
            case ItemArtKind.Tetsubo: Tetsubo(b); break;
            case ItemArtKind.Jitte: Jitte(b); break;
            case ItemArtKind.Sai: Sai(b); break;
            case ItemArtKind.Tanto: Tanto(b, poisoned: false); break;
            case ItemArtKind.PoisonedTanto: Tanto(b, poisoned: true); break;
            case ItemArtKind.Fists: Fist(b); break;
            case ItemArtKind.Shuriken: Shuriken(b, poisoned: false); break;
            case ItemArtKind.PoisonedShuriken: Shuriken(b, poisoned: true); break;
            case ItemArtKind.ThrowingSpear: ThrowingSpear(b); break;
            case ItemArtKind.Yumi: Yumi(b); break;
            case ItemArtKind.Keikogi: Keikogi(b); break;
            case ItemArtKind.DoMaru: DoMaru(b); break;
            case ItemArtKind.OYoroi: OYoroi(b); break;
            case ItemArtKind.Kote: Kote(b, heavy: false); break;
            case ItemArtKind.HeavyKote: Kote(b, heavy: true); break;
            case ItemArtKind.Suneate: Suneate(b, heavy: false); break;
            case ItemArtKind.HeavySuneate: Suneate(b, heavy: true); break;
            case ItemArtKind.Kabuto: Kabuto(b); break;
            case ItemArtKind.SteadyHand:
            case ItemArtKind.IronGate:
            case ItemArtKind.LongBreath:
            case ItemArtKind.QuietMind:
            case ItemArtKind.SwiftFoot: Charm(b, kind); break;
            case ItemArtKind.Rice: Rice(b); break;
            case ItemArtKind.Water: Water(b); break;
            case ItemArtKind.Medicine: Medicine(b); break;
            case ItemArtKind.Sake: Sake(b); break;
            case ItemArtKind.Gold: Gold(b); break;
            default: break;
        }
    }

    // ------------------------------------------------------------- what is held in the hand

    private static void Katana(ItemArtInk b)
    {
        // The scabbard lies under it: that, and the round guard, is what says katana and not a longer sword.
        b.Shape("58,14! 120,19 176,13! 180,18! 176,23! 120,30 58,25!", Lacquer, Ink, 3)
            .Stroke("66,18 120,22 170,17", LacquerLit, 3)
            .Shape("74,14! 82,15! 82,27! 74,26!", Indigo, Ink, 2);
        Hilt(b, 14, 58, -4, Lacquer);
        const string blade = "60,-10! 120,-13 170,-22 186,-27! 180,-14 122,-2 60,1!";
        b.Shape(blade, Steel, Ink, 3);
        b.Within(blade).Fill("60,-4! 122,-7 182,-19! 186,2! 60,4!", SteelLit).Free();
        b.Shape("56,-16! 63,-16! 63,8! 56,8!", GiltTurned, Ink, 2.5f);
    }

    private static void Nodachi(ItemArtInk b)
    {
        Hilt(b, 0, 58, 5, IndigoTurned);
        const string blade = "62,-3! 120,-7 178,-20 200,-31! 194,-12 130,8 62,12!";
        b.Shape(blade, Steel, Ink, 3);
        b.Within(blade).Fill("62,5! 128,0 196,-20! 200,14! 62,16!", SteelLit).Free();

        // The bound length above the guard, where the second hand goes: only the field sword has it.
        b.Shape("62,-3! 92,-5! 92,12! 62,12!", Lacquer, Ink, 2.5f)
            .Line("70,-3 70,12", LacquerLit, 2).Line("77,-4 77,12", LacquerLit, 2).Line("84,-4 84,12", LacquerLit, 2);
        b.Shape("55,-11! 63,-11! 63,20! 55,20!", GiltTurned, Ink, 2.5f);
    }

    /// <summary>The bound grip: the wrap crosses over pale skin, and the crossings are what is seen.</summary>
    private static void Hilt(ItemArtInk b, int from, int to, int middle, Color wrap)
    {
        string grip = $"{from},{middle - 6}! {to},{middle - 7}! {to},{middle + 7}! {from},{middle + 6}!";
        b.Shape(grip, wrap, Ink, 3);
        b.Within(grip);
        for (int x = from + 8; x < to - 3; x += 10)
        {
            b.Fill($"{x - 4},{middle}! {x},{middle - 5}! {x + 4},{middle}! {x},{middle + 5}!", PaperTurned);
        }

        b.Free();
        b.Shape($"{from - 1},{middle - 7}! {from + 4},{middle - 7}! {from + 4},{middle + 7}! {from - 1},{middle + 7}!", GiltTurned, Ink, 2);
    }

    private static void Yari(ItemArtInk b)
    {
        b.Shape("0,-4! 150,-4! 150,4! 0,4!", Wood, Ink, 2.5f)
            .Line("6,-1.5 146,-1.5", WoodLit, 2)
            .Shape("-1,-5! 10,-5! 10,5! -1,5!", IronTurned, Ink, 2)
            .Shape("120,-6! 150,-6! 150,6! 120,6!", Lacquer, Ink, 2.5f)
            .Line("127,-6 127,6", Gilt, 2.5f).Line("134,-6 134,6", Gilt, 2.5f)
            .Shape("148,-7! 156,-7! 156,7! 148,7!", GiltTurned, Ink, 2);
        const string head = "155,-4! 168,-12 200,0! 168,12 155,4!";
        b.Shape(head, Steel, Ink, 3);
        b.Within(head).Fill("150,0! 200,0! 200,16! 150,16!", SteelTurned).Line("158,0 196,0", SteelLit, 2).Free();

        // The tassel stops what runs down the haft.
        b.Shape("142,5! 154,5! 157,18 153,25! 149,20 144,26! 140,16", new Color(0.545f, 0.227f, 0.180f), Ink, 2);
    }

    private static void Tetsubo(ItemArtInk b)
    {
        const string club = "2,-6! 62,-7 100,-12 190,-17! 198,-10 198,10 190,17! 100,12 62,7 2,6!";
        b.Shape(club, Wood, Ink, 3.5f);
        b.Within(club)
            .Fill("0,2! 62,3 100,4 200,5! 200,20! 0,20!", WoodTurned)
            .Fill("4,-8! 58,-9! 58,9! 4,9!", Lacquer)
            .Line("14,-8 20,8", LacquerLit, 2.5f).Line("26,-8 32,8", LacquerLit, 2.5f)
            .Line("38,-8 44,8", LacquerLit, 2.5f).Line("50,-8 56,8", LacquerLit, 2.5f)
            .Free();
        b.Shape("184,-18! 194,-17! 194,17! 184,18!", Iron, Ink, 2.5f).Shape("88,-12! 96,-13! 96,13! 88,12!", Iron, Ink, 2.5f);
        b.Shape("-2,-8! 5,-8! 5,8! -2,8!", Iron, Ink, 2);

        // The studs stand out past the edge, so it is a studded club in black as well.
        foreach ((float x, float y) in ((float, float)[])[(110, -13), (128, -15), (146, -16), (164, -17), (110, 13), (128, 15), (146, 16), (164, 17), (119, 0), (137, 0), (155, 0), (173, 0)])
        {
            b.Dot(x, y, 6, Ink).Dot(x, y, 3.8f, Iron).Dot(x - 1, y - 1.2f, 1.8f, SteelLit);
        }
    }

    private static void Jitte(ItemArtInk b)
    {
        const string bar = "88,-4! 152,-3! 156,0 152,3! 88,4!";
        b.Shape(bar, Iron, Ink, 3).Line("90,-1.4 150,-1", IronLit, 1.8f);

        // One hook, square, off one side.
        b.Shape("90,-3! 90,-17! 116,-17! 118,-14 116,-11! 97,-11! 97,-3!", Iron, Ink, 2.6f);
        b.Shape("48,-5! 90,-5! 90,5! 48,5!", IndigoTurned, Ink, 3)
            .Line("56,-5 60,5", IndigoLit, 2).Line("65,-5 69,5", IndigoLit, 2).Line("74,-5 78,5", IndigoLit, 2).Line("83,-5 87,5", IndigoLit, 2);
        b.Line("46,0 44,8 52,10", Ink, 3.4f).Shape("50,7! 57,9! 66,19! 60,22 53,19!", new Color(0.545f, 0.227f, 0.180f), Ink, 2);
        b.Dot(46, 0, 5, Ink).Dot(46, 0, 2.6f, PaperTurned);
    }

    private static void Sai(ItemArtInk b)
    {
        // Two prongs, curved, one to each side: the fork is the whole of the silhouette.
        const string fork =
            "86,-4! 88,-19 100,-25 118,-23! 119,-19! 104,-18 97,-13 97,-4! 97,4! 97,13 104,18 119,19! 118,23! 100,25 88,19 86,4!";
        b.Shape(fork, IronLit, Ink, 2.8f);
        b.Shape("92,-4! 150,-2.4 160,0! 150,2.4 92,4!", Steel, Ink, 2.8f).Line("96,-1 150,-0.6", SteelLit, 1.6f);
        b.Shape("48,-4.5! 88,-5! 88,5! 48,4.5!", Lacquer, Ink, 3)
            .Line("56,-5 56,5", GiltTurned, 2).Line("66,-5 66,5", GiltTurned, 2).Line("76,-5 76,5", GiltTurned, 2);
        b.Dot(46, 0, 6, Ink).Dot(46, 0, 4, IronLit);
    }

    private static void Tanto(ItemArtInk b, bool poisoned)
    {
        const string blade = "90,-7! 134,-8 158,-1! 140,7 90,7!";
        b.Shape(blade, Steel, Ink, 3);
        b.Within(blade).Fill("90,1! 136,1 160,-1! 150,12! 90,12!", poisoned ? Verdigris : SteelLit).Free();

        // Plain wood and no guard: it is worn inside a sleeve.
        b.Shape("46,-7 50,-8! 90,-8! 90,8! 50,8! 46,7", WoodLit, Ink, 3)
            .Fill("50,2! 89,2! 89,7! 50,7!", Wood)
            .Shape("84,-9! 92,-9! 92,9! 84,9!", Lacquer, Ink, 2)
            .Dot(66, 0, 2.6f, Ink);
        if (!poisoned)
        {
            return;
        }

        foreach ((int x, int y, int r) in ((int, int, int)[])[(112, 17, 5), (130, 20, 6), (146, 14, 4)])
        {
            b.Shape($"{x},{y - r - 6}! {x + r},{y} {x},{y + r} {x - r},{y}", Verdigris, Ink, 2);
        }
    }

    private static void Fist(ItemArtInk b)
    {
        const string hand = "20,40 34,26 56,22 78,28 84,44 80,64 64,74 40,74 22,62";
        b.Shape("30,64! 70,68! 74,98! 30,98!", Indigo, Ink, 4);
        b.Shape(hand, Skin, Ink, 4.5f);
        b.Within(hand).Fill("20,58 46,62 84,52! 84,80! 20,80!", SkinTurned).Free();
        b.Stroke("38,26 36,38 38,48", Ink, 4, 0.6f, 0.4f).Stroke("53,23 52,36 54,48", Ink, 4, 0.6f, 0.4f).Stroke("68,26 67,38 68,48", Ink, 4, 0.6f, 0.4f);
        b.Shape("30,52 52,48 66,52 64,60 44,62 32,64", Skin, Ink, 3.5f);
    }

    private static void Shuriken(ItemArtInk b, bool poisoned)
    {
        const string star = "50,3! 60,35 65,40 97,50! 65,60 60,65 50,97! 40,65 35,60 3,50! 35,40 40,35";
        b.Shape(star, Iron, Ink, 4);
        b.Within(star)
            .Fill("50,4! 50,50! 4,50! 38,40!", IronLit)
            .Fill("50,96! 50,50! 96,50! 62,60!", IronTurned);
        if (poisoned)
        {
            b.Fill("50,0! 60,24! 40,24!", Verdigris).Fill("100,50! 76,40! 76,60!", Verdigris)
                .Fill("50,100! 40,76! 60,76!", Verdigris).Fill("0,50! 24,40! 24,60!", Verdigris);
        }

        b.Free().Contour(star, Ink, 4).Dot(50, 50, 10, Ink).Dot(50, 50, 6, PaperTurned);
        if (poisoned)
        {
            b.Shape("80,70! 88,82 80,90 72,82", Verdigris, Ink, 3);
        }
    }

    private static void ThrowingSpear(ItemArtInk b)
    {
        b.Shape("20,-3.5! 142,-3.5! 142,3.5! 20,3.5!", WoodLit, Ink, 2.5f).Line("24,1.4 138,1.4", Wood, 2);

        // Fletched like an arrow and as thick as a thumb: it leaves the hand.
        b.Shape("20,-3! 30,-15! 62,-15! 54,-3!", Paper, Ink, 2.5f).Shape("20,3! 30,15! 62,15! 54,3!", PaperTurned, Ink, 2.5f);
        b.Line("34,-14 28,-4", Ink, 1.6f).Line("46,-14 40,-4", Ink, 1.6f).Line("34,14 28,4", Ink, 1.6f).Line("46,14 40,4", Ink, 1.6f);
        const string head = "140,-5! 152,-13 184,0! 152,13 140,5!";
        b.Shape(head, Steel, Ink, 3);
        b.Within(head).Fill("140,0! 184,0! 184,16! 140,16!", SteelTurned).Free();
        b.Shape("128,-5! 142,-5! 142,5! 128,5!", Lacquer, Ink, 2);
    }

    private static void Yumi(ItemArtInk b)
    {
        // The long bow is held below its middle, which is the whole of its shape.
        const string bow = "34,3! 52,8 68,28 70,48 62,66 58,80 44,97! 40,95! 50,80 54,64 61,48 59,30 47,14 32,7!";
        b.Line("35,6 42,95", Ink, 1.8f);
        b.Shape(bow, Lacquer, Ink, 3);
        b.Within(bow).Stroke("40,8 60,28 66,46 58,70 48,90", LacquerLit, 3).Free();
        b.Shape("58,56! 70,59! 65,71! 54,67!", Indigo, Ink, 2.4f);
        b.Line("51,20 60,14", Gilt, 3).Line("62,36 71,34", Gilt, 3).Line("50,82 58,86", Gilt, 3);
        b.Line("12,64 84,62", Ink, 5).Line("14,64 82,62", WoodLit, 2.6f);
        b.Shape("80,56! 97,61! 80,68!", Steel, Ink, 2.6f);
        b.Shape("8,56! 26,57! 30,63! 26,70! 8,71! 13,64!", Paper, Ink, 2.6f);
    }

    // ------------------------------------------------------------- what is worn

    private static void Keikogi(ItemArtInk b)
    {
        b.Shape("30,14! 6,30 2,58! 22,64! 28,44!", IndigoTurned, Ink, 4).Shape("70,14! 94,30 98,58! 78,64! 72,44!", IndigoTurned, Ink, 4);
        const string robe = "32,12! 50,18 68,12! 78,30 76,60 82,94! 50,98 18,94! 24,60 22,30";
        b.Shape(robe, Indigo, Ink, 4);
        b.Within(robe).Fill("22,70 40,72 44,98! 12,98!", IndigoTurned).Fill("60,68 80,62 86,98! 62,98!", IndigoTurned).Free();
        b.Shape("66,12! 72,14! 46,54! 40,48!", Paper, Ink, 2.6f).Shape("34,12! 28,14! 54,56! 60,50!", Paper, Ink, 2.6f);
        b.Shape("22,56! 78,56! 78,68! 22,68!", Lacquer, Ink, 3).Shape("44,66! 54,66! 50,86! 42,84!", Lacquer, Ink, 2.6f);
    }

    private static void DoMaru(ItemArtInk b)
    {
        // Boards on cord, narrow at the shoulder, and a skirt cut in tassets.
        b.Line("34,8 30,28", Ink, 9).Line("66,8 70,28", Ink, 9).Line("34,8 30,28", Indigo, 5).Line("66,8 70,28", Indigo, 5);
        const string breast = "28,22! 40,28 60,28 72,22! 80,40 78,64! 22,64! 20,40";
        b.Shape(breast, Wood, Ink, 4);
        b.Within(breast).Fill("18,20! 34,20! 32,66! 18,66!", WoodTurned).Fill("56,30! 66,28! 64,62! 56,62!", WoodLit)
            .Line("18,40 82,40", Ink, 3).Line("18,52 82,52", Ink, 3).Free();
        Lacing(b, IndigoLit, 34, 46, 58);
        foreach ((string plate, bool lit) in ((string, bool)[])[("20,68! 38,68! 34,94! 12,92!", false), ("41,68! 59,68! 60,96! 40,96!", true), ("62,68! 80,68! 88,92! 66,94!", true)])
        {
            b.Shape(plate, lit ? Wood : WoodTurned, Ink, 3.4f);
        }

        b.Line("16,80 36,81", Ink, 2.6f).Line("41,82 59,82", Ink, 2.6f).Line("64,81 84,80", Ink, 2.6f);
        b.Shape("20,62! 80,62! 80,69! 20,69!", Indigo, Ink, 2.6f);
    }

    private static void OYoroi(ItemArtInk b)
    {
        // The two boards off the shoulders are most of the great armour, and no other piece has them.
        const string breast = "30,16! 50,24 70,16! 76,40 74,62! 26,62! 24,40";
        b.Shape("26,64! 74,64! 86,96! 14,96!", IronTurned, Ink, 4)
            .Line("20,80 80,80", Ink, 3).Line("40,64 36,96", Ink, 3).Line("60,64 64,96", Ink, 3);
        b.Shape(breast, Iron, Ink, 4);
        b.Within(breast).Fill("20,14! 36,14! 36,64! 20,64!", IronTurned).Fill("54,26! 64,22! 62,60! 54,60!", IronLit)
            .Line("22,42 78,42", Ink, 3).Line("22,52 78,52", Ink, 3).Free();
        Lacing(b, GiltLit, 36, 47, 57);
        Sode(b, "4,16! 28,10! 30,54! 2,58!", 4, 30);
        Sode(b, "96,16! 72,10! 70,54! 98,58!", 70, 96);
        b.Shape("24,60! 76,60! 76,67! 24,67!", Gilt, Ink, 2.8f);
        b.Shape("44,12! 50,20 56,12! 60,18 50,30 40,18", Gilt, Ink, 2.6f);
    }

    private static void Sode(ItemArtInk b, string board, int from, int to)
    {
        b.Shape(board, Iron, Ink, 4);
        b.Within(board);
        for (int y = 24; y < 58; y += 11)
        {
            b.Line($"{from - 3},{y} {to + 3},{y}", Ink, 3).Line($"{from - 3},{y + 4} {to + 3},{y + 4}", Gilt, 2.4f);
        }

        b.Free();
    }

    private static void Lacing(ItemArtInk b, Color cord, params int[] rows)
    {
        foreach (int y in rows)
        {
            for (int x = 32; x <= 68; x += 9)
            {
                b.Line($"{x},{y - 3} {x},{y + 2}", cord, 2.6f);
            }
        }
    }

    private static void Kote(ItemArtInk b, bool heavy)
    {
        Color plate = heavy ? Iron : Wood;
        Color lit = heavy ? IronLit : WoodLit;
        Color turned = heavy ? IronTurned : WoodTurned;
        const string sleeve = "30,4! 66,2! 70,30 66,58 62,74! 34,76! 28,56 26,28";
        b.Shape(sleeve, Indigo, Ink, 4);
        b.Within(sleeve).Fill("24,2! 38,2! 36,78! 24,78!", IndigoTurned).Free();
        if (heavy)
        {
            // Closed round the arm, with an elbow cop and a plate over the fist.
            const string shell = "28,6! 68,4! 72,34 64,74! 32,76! 24,34";
            b.Shape(shell, plate, Ink, 4);
            b.Within(shell).Fill("22,4! 38,4! 38,78! 22,78!", turned).Fill("54,6! 62,6! 58,74! 52,74!", lit).Free();
            b.Shape("22,30 48,22 74,30 70,42 48,46 26,42", lit, Ink, 3.4f).Dot(48, 34, 4, Ink).Dot(48, 34, 2.2f, Gilt);
            b.Line("30,56 66,55", Ink, 3).Line("31,65 64,64", Gilt, 3);
        }
        else
        {
            b.Shape("34,32! 41,32! 43,70! 37,70!", turned, Ink, 3).Shape("45,31! 53,31! 52,70! 46,70!", plate, Ink, 3).Shape("57,31! 64,30! 60,69! 55,70!", lit, Ink, 3);
            b.Shape("38,10! 58,9! 58,22! 38,23!", plate, Ink, 3);
            b.Line("28,28 68,26", IndigoLit, 3).Line("32,52 64,51", IndigoLit, 3);
        }

        b.Shape("34,74! 62,73! 68,86 60,98! 40,98! 30,88", heavy ? turned : plate, Ink, 3.6f);
        b.Stroke("44,80 43,88 45,96", Ink, 2.6f, 1, 0.6f).Stroke("53,80 53,88 53,96", Ink, 2.6f, 1, 0.6f);
    }

    private static void Suneate(ItemArtInk b, bool heavy)
    {
        if (heavy)
        {
            const string greave = "26,28! 74,28! 72,60 66,94! 34,94! 28,60";
            b.Shape(greave, Iron, Ink, 4);
            b.Within(greave).Fill("24,26! 38,26! 42,96! 24,96!", IronTurned).Fill("52,28! 60,28! 57,94! 52,94!", IronLit).Free();
            b.Shape("20,8 50,2 80,8 78,30! 50,38 22,30!", Iron, Ink, 4).Fill("50,6 74,11 73,27 50,34", IronLit.Lerp(Iron, 0.4f));
            b.Line("50,4 50,36", Ink, 3).Line("29,58 71,58", Gilt, 3.4f).Line("33,78 67,78", Gilt, 3.4f);
            return;
        }

        // Splints tied over cloth, open between them, and no cop at the knee.
        const string cloth = "28,14! 72,14! 70,54 64,90! 36,90! 30,54";
        b.Shape(cloth, Indigo, Ink, 4);
        b.Shape("31,6! 41,6! 43,88! 37,88!", WoodTurned, Ink, 3.2f).Shape("45,4! 55,4! 54,90! 46,90!", Wood, Ink, 3.2f).Shape("59,6! 69,6! 63,88! 57,88!", WoodLit, Ink, 3.2f);
        b.Line("27,28 73,28", Ink, 6).Line("28,28 72,28", IndigoLit, 3).Line("32,68 68,68", Ink, 6).Line("33,68 67,68", IndigoLit, 3);
    }

    private static void Kabuto(ItemArtInk b)
    {
        // Seen from the front: the horns, the bowl, the peak, and the guard flaring at the cheeks.
        b.Shape("22,50! 6,66 2,88! 26,92! 32,66!", IronTurned, Ink, 4).Shape("78,50! 94,66 98,88! 74,92! 68,66!", IronTurned, Ink, 4);
        b.Line("12,70 28,74", Gilt, 3).Line("7,80 27,84", Gilt, 3).Line("88,70 72,74", Gilt, 3).Line("93,80 73,84", Gilt, 3);
        const string bowl = "20,58! 20,38 34,22 50,18 66,22 80,38 80,58!";
        b.Shape(bowl, Iron, Ink, 4);
        b.Within(bowl).Fill("18,60! 18,30! 32,18! 36,60!", IronTurned).Fill("56,18! 66,22! 72,58! 62,58!", IronLit)
            .Line("50,16 50,60", Ink, 3).Line("48,18 34,60", Ink, 3).Line("52,18 66,60", Ink, 3).Free();
        b.Shape("16,54! 50,46 84,54! 82,66! 50,58 18,66!", IronTurned, Ink, 3.6f);
        b.Shape("46,46! 28,34 18,4! 32,20 50,36!", Gilt, Ink, 3.2f).Shape("54,46! 72,34 82,4! 68,20 50,36!", GiltLit, Ink, 3.2f);
        b.Dot(50, 43, 8.5f, Ink).Dot(50, 43, 5.5f, GiltLit);
    }

    // ------------------------------------------------------------- the temple's stall

    private static void Charm(ItemArtInk b, ItemArtKind kind)
    {
        (Color cloth, Color turned) = kind switch
        {
            ItemArtKind.SteadyHand => (new Color(0.545f, 0.227f, 0.180f), new Color(0.400f, 0.153f, 0.122f)),
            ItemArtKind.IronGate => (Iron, IronTurned),
            ItemArtKind.LongBreath => (new Color(0.290f, 0.420f, 0.529f), new Color(0.200f, 0.298f, 0.396f)),
            ItemArtKind.QuietMind => (new Color(0.365f, 0.267f, 0.400f), new Color(0.259f, 0.184f, 0.294f)),
            _ => (new Color(0.392f, 0.443f, 0.263f), new Color(0.278f, 0.322f, 0.180f)),
        };

        // The cord and its knot, then the bag they close.
        b.Line("50,26 38,12 44,2 56,2 62,12 50,26", Ink, 6).Line("50,26 38,12 44,2 56,2 62,12 50,26", Paper, 3);
        const string bag = "34,26! 66,26! 80,40! 80,97! 20,97! 20,40!";
        b.Shape(bag, cloth, Ink, 4.4f);
        b.Within(bag).Fill("18,38! 30,28! 32,100! 18,100!", turned).Fill("18,90! 82,90! 82,100! 18,100!", turned).Line("20,41 80,41", Gilt, 3).Free();
        b.Dot(50, 28, 6.5f, Ink).Dot(50, 28, 4, Paper);
        b.Shape("30,48! 70,48! 70,86! 30,86!", Paper, Ink, 3);

        switch (kind)
        {
            case ItemArtKind.SteadyHand:
                // An arrow in the middle of its target.
                b.Dot(50, 67, 15, Ink).Dot(50, 67, 11, Paper).Dot(50, 67, 6.5f, Ink);
                break;
            case ItemArtKind.IronGate:
                b.Shape("33,53! 50,56 67,53! 66,60! 34,60!", Ink, Ink, 1).Line("40,58 38,83", Ink, 5).Line("60,58 62,83", Ink, 5).Line("37,68 63,68", Ink, 4);
                break;
            case ItemArtKind.LongBreath:
                b.Stroke("33,60 42,54 52,60 60,56 67,58", Ink, 5, 0.4f, 0.4f).Stroke("33,70 42,64 52,70 60,66 67,68", Ink, 5, 0.4f, 0.4f).Stroke("33,80 42,74 52,80 60,76 67,78", Ink, 5, 0.4f, 0.4f);
                break;
            case ItemArtKind.QuietMind:
                b.Stroke("56,54 42,55 36,68 44,80 58,79 64,66 58,57", Ink, 7, 0.9f, 0.2f);
                break;
            default:
                b.Shape("36,80! 42,62 64,52! 62,66 48,78 40,84!", Ink, Ink, 1).Line("40,81 60,57", Paper, 2.4f);
                break;
        }
    }

    // ------------------------------------------------------------- the stores

    private static void Rice(ItemArtInk b)
    {
        const string bale = "20,34 50,26 80,34 90,56 80,80 50,88 20,80 10,56";
        b.Shape(bale, Straw, Ink, 4.4f);
        b.Within(bale).Fill("8,64 50,72 92,64! 92,92! 8,92!", StrawTurned);
        for (int x = 18; x < 90; x += 9)
        {
            b.Stroke($"{x},34 {x - 1},56 {x},82", StrawTurned.Darkened(0.2f), 2);
        }

        b.Free();
        b.Line("32,28 28,57 32,85", Ink, 8).Line("32,28 28,57 32,85", GiltLit, 4).Line("68,28 72,57 68,85", Ink, 8).Line("68,28 72,57 68,85", GiltLit, 4);

        // The straw lid's tuft at each end, and a spill of grain in front.
        b.Shape("10,46! 2,42! 5,54! 1,60! 11,66!", Straw, Ink, 3).Shape("90,46! 98,42! 95,54! 99,60! 89,66!", Straw, Ink, 3);
        b.Shape("36,96! 44,82 54,78 64,84 72,96!", Paper, Ink, 3.6f).Dot(50, 89, 1.8f, PaperTurned).Dot(58, 91, 1.8f, PaperTurned);
    }

    private static void Water(ItemArtInk b)
    {
        b.Line("22,40 26,8 74,8 78,40", Ink, 9).Line("22,40 26,8 74,8 78,40", Wood, 5);
        const string pail = "16,36! 84,36! 76,96! 24,96!";
        b.Shape(pail, WoodLit, Ink, 4.4f);
        b.Within(pail).Fill("14,34! 34,34! 38,98! 20,98!", WoodTurned).Fill("34,34! 48,34! 48,98! 38,98!", Wood)
            .Line("48,34 48,98", Ink, 2.4f).Line("34,34 38,98", Ink, 2.4f).Line("64,34 60,98", Ink, 2.4f)
            .Line("16,56 84,56", Ink, 7).Line("16,56 84,56", GiltTurned, 3.6f).Line("20,84 80,84", Ink, 7).Line("20,84 80,84", GiltTurned, 3.6f).Free();
        const string top = "14,36 32,28 50,26 68,28 86,36 68,44 50,46 32,44";
        b.Shape(top, new Color(0.353f, 0.490f, 0.620f), Ink, 4);
        b.Stroke("28,36 42,33 56,36", Paper, 3, 0.4f, 0.4f).Stroke("52,40 62,38 72,39", Paper, 2.6f, 0.4f, 0.4f);
    }

    private static void Medicine(ItemArtInk b)
    {
        // A squat jar with a cloth tied over it, and the leaf that went in.
        const string jar = "28,40! 72,40! 86,58 82,88 66,96 34,96 18,88 14,58";
        b.Shape(jar, new Color(0.478f, 0.557f, 0.514f), Ink, 4.4f);
        b.Within(jar).Fill("12,38! 32,40! 28,70 38,98! 12,98!", new Color(0.333f, 0.408f, 0.380f)).Fill("66,46 76,58 74,74 68,62", new Color(0.659f, 0.718f, 0.659f)).Free();
        b.Shape("34,58! 66,58! 66,84! 34,84!", Paper, Ink, 3);
        b.Shape("50,60 60,70 50,82 40,70", new Color(0.278f, 0.361f, 0.204f), Ink, 2.6f).Line("50,63 50,82", Paper, 1.8f);
        b.Shape("30,18 50,10 70,18 76,42! 64,38 50,43 36,38 24,42!", Paper, Ink, 4);
        b.Fill("30,20 38,16 38,36 28,38", PaperTurned);
        b.Line("28,32 50,36 72,32", Ink, 6).Line("28,32 50,36 72,32", new Color(0.545f, 0.227f, 0.180f), 3);
    }

    private static void Sake(ItemArtInk b)
    {
        const string flask = "32,6! 50,6! 50,16 47,28 60,44 64,72 58,95! 22,95! 16,72 20,44 34,28 32,16";
        b.Shape(flask, Paper, Ink, 4.4f);
        b.Within(flask).Fill("14,40 28,38 30,70 34,98! 10,98!", PaperTurned).Fill("10,56! 70,56! 70,74! 10,74!", Indigo)
            .Fill("10,56! 27,56! 29,74! 10,74!", IndigoTurned).Line("10,51 70,51", Indigo, 2.6f).Line("10,79 70,79", Indigo, 2.6f).Free();
        b.Line("30,9 52,9", Ink, 4);
        const string cup = "56,70! 96,70! 90,88 82,95! 70,95! 62,88";
        b.Shape(cup, Paper, Ink, 4);
        b.Within(cup).Fill("54,68! 68,68! 74,98! 54,98!", PaperTurned).Free();
        b.Shape("56,70 76,65 96,70 76,76", new Color(0.890f, 0.835f, 0.690f), Ink, 3);
    }

    private static void Gold(ItemArtInk b)
    {
        // Two long hammered coins, one laid half over the other.
        const string under = "36,4 50,8 58,24 60,46 56,68 46,82 32,84 18,78 9,62 8,40 13,20 23,8";
        const string over = "66,14 81,20 91,36 93,58 88,80 76,94 60,96 46,90 38,74 37,52 41,31 52,18";
        Koban(b, under, Gilt);
        b.Within(under).Fill("4,50! 20,66 40,74! 40,90! 4,90!", GiltTurned)
            .Line("10,24 60,20", GiltTurned, 2.4f).Line("8,34 60,30", GiltTurned, 2.4f).Line("8,44 60,40", GiltTurned, 2.4f).Free();
        Koban(b, over, GiltLit);
        b.Within(over).Fill("82,10! 100,10! 100,100! 70,100! 84,72 84,40", Gilt);
        for (int y = 32; y < 84; y += 8)
        {
            b.Line($"34,{y + 2} 96,{y - 2}", GiltTurned, 2.2f);
        }

        b.Free();
        b.Shape("58,20! 72,20! 72,33! 58,33!", Gilt, Ink, 2.6f).Shape("58,75! 72,75! 72,88! 58,88!", Gilt, Ink, 2.6f);
    }

    private static void Koban(ItemArtInk b, string outline, Color tone) => b.Shape(outline, tone, Ink, 4);
}
