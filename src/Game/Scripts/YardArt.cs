using Domina.Presentation;
using Godot;
using static Domina.Game.Scenery;

namespace Domina.Game;

/// <summary>
/// The things that stand in the yard, cut as woodblocks.
/// </summary>
/// <remarks>
/// <para>
/// Each is drawn in its own coordinates, inside the box the yard stands it in, so that what stands where and how
/// much of the screen it takes from the cursor stay what the design canvas set (8a, 8b). Eaves, spear tips and
/// shadows may reach a little past the box; they are not pressed.
/// </para>
/// <para>
/// Everything is told apart by its outline first — a thatched back, a paper, a fan of points, a wrapped post, two
/// wheels, a hole in the wall — and by its material second.
/// </para>
/// </remarks>
public static class YardArt
{
    /// <summary>The hall at the back of the yard, in a box 300 by 242: tiled, raised on a step, its doors half lit.</summary>
    public static SceneryBlock Hall()
    {
        SceneryBlock block = new();

        // The body, the step it stands on, and the veranda along it.
        Stones(block, -46, 226, 392, 20, 1, 44);
        block.Box(SceneryInk.WoodDeep, -24, 72, 348, 142);
        Planks(block, -24, 74, 78, 132, 5, upright: true, SceneryInk.WoodLit, SceneryInk.WoodDark, SceneryInk.WoodDeep);
        Planks(block, 246, 74, 78, 132, 5, upright: true, SceneryInk.WoodLit, SceneryInk.WoodDark, SceneryInk.WoodDeep);

        // The doors: the middle pair stands open on the dark, and the screens beside it have a lamp behind them.
        Shoji(block, 58, 92, 44, 112, 3, 6, 0.62f);
        Shoji(block, 198, 92, 44, 112, 3, 6, 0.62f);
        block.Box(new Color(0.045f, 0.035f, 0.028f), 106, 92, 88, 114);
        block.Fill(new Color(SceneryInk.Ember, 0.24f), Points(112, 206, 128, 128, 172, 128, 188, 206));
        block.Fill(new Color(SceneryInk.Lamp, 0.20f), Points(126, 206, 137, 152, 163, 152, 174, 206));

        foreach (float x in (float[])[-24, 50, 100, 190, 240, 314])
        {
            Timber(block, x, 72, 11, 136, 2.2f);
        }

        Timber(block, -28, 74, 356, 13, 2.2f);
        Timber(block, -44, 206, 388, 20, 2.6f);
        Timber(block, 104, 226, 92, 11, 2.2f);
        Stones(block, 96, 236, 108, 13, 1, 38);

        Rafters(block, -58, 60, 416, 14, 34);

        // Two roofs, one on the other: the skirt over the veranda, then the gable's own slope.
        TileRoof(block, new Slope(new(-86, 62), new(386, 62), new(-22, 10), new(322, 10), 13), 34, 3, 9, 3.2f);
        block.Box(SceneryInk.TileDark, -4, -10, 308, 16);
        TileRoof(block, new Slope(new(-40, 6), new(340, 6), new(34, -58), new(266, -58), 10), 26, 4, 15, 3.2f);
        return block;
    }

    /// <summary>The hut, in a box 300 by 300: thatch down to a man's height, and one lit window.</summary>
    /// <param name="abed">How many men's shadows lie against the paper of the window.</param>
    public static SceneryBlock Hut(int abed)
    {
        SceneryBlock block = new();
        Shadow(block, 22, 284, 268, 26, 40);
        Stones(block, 10, 272, 280, 16, 1, 34);
        Planks(block, 18, 128, 264, 146, 13, upright: true, SceneryInk.WoodLit, SceneryInk.WoodDark, SceneryInk.WoodDeep);

        // The door, with its curtain; the window is the only light on this side of the yard.
        block.Box(SceneryInk.WoodDeep, 196, 160, 58, 114);
        Color cloth = UiKit.Indigo.Lerp(SceneryInk.Sumi, 0.25f);
        for (int i = 0; i < 3; i++)
        {
            float x = 197 + (i * 19);
            block.Cut(i == 2 ? cloth.Lightened(0.1f) : cloth, 1.8f, Points(x, 164, x + 18, 164, x + 17 + (i % 2), 218, x + 9, 215 + (i * 2), x + 1, 219));
        }

        Shoji(block, 66, 160, 84, 72, 6, 4);
        Color shadow = new(SceneryInk.WoodDeep, 0.72f);
        for (int i = 0; i < Math.Min(abed, 2); i++)
        {
            // A head on its rest and the cover over the rest of him, the second man behind the first.
            float foot = 231 - (i * 23);
            float x = 72 + (i * 9);
            block.Fill(shadow, Oval(x + 7, foot - 10, 6.5f, 6.5f, sides: 12));
            block.Fill(shadow, Points(x + 1, foot - 4, x + 14, foot - 4, x + 14, foot, x + 1, foot));
            block.Fill(shadow, Points(x + 15, foot, x + 18, foot - 13, x + 30, foot - 16, x + 46, foot - 12, x + 58, foot - 14, x + 66, foot - 3, x + 66, foot));
        }

        Timber(block, 58, 152, 100, 9, 2.2f);
        Timber(block, 58, 232, 100, 10, 2.2f);

        foreach (float x in (float[])[14, 166, 258, 276])
        {
            Timber(block, x, 124, 12, 150, 2.4f);
        }

        // Split wood stacked against the wall.
        for (int row = 0; row < 3; row++)
        {
            for (int i = 0; i < 6 - row; i++)
            {
                float x = 34 + (i * 19) + (row * 9.5f);
                float y = 266 - (row * 13);
                block.Cut(SceneryInk.Wood, 1.7f, Oval(x, y, 9, 7.5f, sides: 10));
                block.Ink(SceneryInk.WoodLit, 1.2f, Oval(x, y, 4.5f, 3.6f, sides: 8), closed: true);
            }
        }

        block.Box(new Color(SceneryInk.Sumi, 0.5f), 20, 128, 260, 16);
        ThatchRoof(block, new Slope(new(-14, 126), new(314, 126), new(84, 24), new(216, 24), 4), 17);
        return block;
    }

    /// <summary>
    /// The board, in a box 216 by 268: two posts under a small roof, and the day's paper nailed to dark planks.
    /// </summary>
    /// <remarks>
    /// The paper is the brightest thing in the yard at night, which is the whole of the board's claim
    /// on the player's attention — no dot, no count, no badge (design canvas → 7b, "something new").
    /// </remarks>
    public static SceneryBlock Board()
    {
        SceneryBlock block = new();
        Shadow(block, 28, 262, 160, 20, 34);
        Planks(block, 46, 98, 124, 146, 6, upright: false, SceneryInk.Wood, SceneryInk.WoodDark.Lerp(SceneryInk.WoodDeep, 0.5f), SceneryInk.WoodDeep);

        // The paper casts its own hard shadow on the boards, and its foot has begun to lift.
        block.Box(new Color(0, 0, 0, 0.5f), 67, 114, 92, 124);
        Vector2[] paper = Points(62, 108, 154, 108, 155, 226, 147, 232, 62, 232);
        block.Fill(UiKit.PaperInk, paper);
        block.Fill(UiKit.Edge, Points(155, 226, 147, 232, 146, 224));
        block.Ink(new Color(SceneryInk.Sumi, 0.8f), 1.7f, paper, closed: true);

        // Writing seen from too far off to read: a head, columns of short marks, and the seal at the foot.
        for (int column = 0; column < 4; column++)
        {
            float x = 141 - (column * 19f);
            float foot = column == 3 ? 180 : 214 - (column * 7 % 16);
            float pace = column == 0 ? 17 : 12;
            float size = column == 0 ? 6.4f : 4.4f;
            int seed = block.NextSeed();

            for (int mark = 0; 122 + (mark * pace) < foot; mark++)
            {
                float y = 122 + (mark * pace);
                int cuts = 3 + (int)(SceneryCarving.Roll(seed, mark) * 2);

                for (int cut = 0; cut < cuts; cut++)
                {
                    float roll = SceneryCarving.Roll(seed + cut, mark + 40);
                    float across = SceneryCarving.Between(seed + cut, mark + 80, -0.55f, 0.55f) * size;
                    float down = SceneryCarving.Between(seed + cut, mark + 120, -0.8f, 0.8f) * size;
                    Vector2 half = cut % 2 == 0
                        ? new Vector2(size * (0.5f + (roll * 0.5f)), size * (roll - 0.6f) * 0.5f)
                        : new Vector2(size * (roll - 0.5f) * 0.9f, size * 0.75f);
                    Vector2 at = new(x + (cut % 2 == 0 ? 0 : across), y + (cut % 2 == 0 ? down : 0));
                    block.Stroke(UiKit.Ink, column == 0 ? 2.6f : 1.9f, at - half, at + half);
                }
            }
        }

        block.Ink(UiKit.Brick, 1.8f, Rect(76, 203, 15, 15), closed: true);
        block.Stroke(UiKit.Brick, 2.2f, new(79, 210), new(88, 211));

        foreach (Vector2 nail in Points(69, 113, 147, 113))
        {
            block.Cut(SceneryInk.Steel, 1.4f, Oval(nail.X, nail.Y, 2.6f, 2.6f, sides: 8));
        }

        Timber(block, 32, 92, 17, 174, 2.8f);
        Timber(block, 167, 92, 17, 174, 2.8f);
        Timber(block, 24, 240, 168, 11, 2.2f);
        Stones(block, 24, 258, 34, 11, 1, 18);
        Stones(block, 158, 258, 34, 11, 1, 18);
        Timber(block, 14, 88, 188, 10, 2.4f, deep: true);
        ShingleRoof(block, new Slope(new(-8, 92), new(224, 92), new(24, 62), new(192, 62), 5), 3, 13);
        Tuft(block, 196, 270, 17, SceneryInk.Pine);
        Tuft(block, 18, 270, 13, SceneryInk.Pine);
        return block;
    }

    /// <summary>
    /// The rack, in a box 258 by 290: under one roof, the pole arms standing in their notches and the swords lying
    /// on their pegs, each with its own outline.
    /// </summary>
    public static SceneryBlock Rack()
    {
        SceneryBlock block = new();
        Shadow(block, 8, 282, 240, 20, 36);
        block.Box(new Color(SceneryInk.WoodDeep, 0.88f), 16, 96, 228, 178);
        Planks(block, 16, 96, 228, 178, 9, upright: false, SceneryInk.Wood, SceneryInk.WoodDeep.Lerp(SceneryInk.WoodDark, 0.45f), SceneryInk.WoodDeep);

        Timber(block, 14, 146, 230, 11, 2.2f);
        Timber(block, 14, 256, 230, 13, 2.2f);

        // Yari: a straight leaf on a long haft, a tassel under it.
        Haft(block, 44, 124, 276);
        block.Cut(SceneryInk.Steel, 1.9f, Points(44, 66, 50, 88, 48.5f, 112, 39.5f, 112, 38, 88));
        block.Fill(SceneryInk.SteelDark, Points(44, 70, 44, 111, 40, 111, 39, 88));
        Tassel(block, 44, 116);

        // Naginata: the same haft under a long curved blade.
        Haft(block, 76, 132, 276);
        block.Cut(SceneryInk.Steel, 1.9f, Points(71, 124, 70, 100, 73, 80, 81, 62, 92, 50, 90, 72, 84, 96, 81, 124));
        block.Fill(SceneryInk.SteelDark, Points(71.5f, 122, 71, 100, 74, 81, 82, 63, 78, 92, 76, 122));
        Tassel(block, 76, 128);

        // Tetsubo: eight-sided iron, thick at the far end and studded.
        Vector2[] club = Points(101, 82, 107, 77, 114, 77, 120, 82, 118, 172, 114, 236, 107, 236, 103, 172);
        block.Cut(SceneryInk.SteelDark.Darkened(0.28f), 2.2f, club);
        block.Fill(SceneryInk.SteelDark, Points(112, 79, 117, 83, 115, 172, 112, 234));

        for (int row = 0; row < 7; row++)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = 106.5f + (i * 8) + (row % 2 * 1.5f);
                float y = 90 + (row * 12);
                block.Cut(SceneryInk.Steel, 1.3f, Oval(x, y, 2.5f, 2.5f, sides: 8));
            }
        }

        StrawWrap(block, 105, 236, 11, 32, 2);

        // Three swords on their pegs, long to short: curved, guard and wrapped hilt to the left.
        Sword(block, 134, 122, 102, 5.4f, SceneryInk.Sumi.Lerp(UiKit.Brick, 0.55f));
        Sword(block, 136, 184, 94, 4.8f, SceneryInk.Sumi.Lerp(UiKit.Indigo, 0.75f));
        Sword(block, 142, 222, 62, 4.2f, SceneryInk.Sumi.Lerp(SceneryInk.Wood, 0.4f));

        // One bare blade in the light, so the rack says steel before it says anything else.
        block.Cut(SceneryInk.Steel, 1.8f, Points(152, 167, 190, 163, 226, 165, 236, 170, 224, 170.5f, 190, 169, 152, 172));
        block.Fill(SceneryInk.SteelDark, Points(154, 170.5f, 190, 167, 228, 169, 190, 169));
        Hilt(block, 152, 169.5f, 22, 6);

        foreach (float x in (float[])[158, 214])
        {
            foreach (float y in (float[])[132, 178, 194, 232])
            {
                block.Cut(SceneryInk.WoodLit, 1.4f, Rect(x, y, 6, 7));
            }
        }

        Timber(block, 4, 92, 17, 188, 2.8f);
        Timber(block, 238, 92, 17, 188, 2.8f);
        Stones(block, -2, 274, 30, 11, 1, 16);
        Stones(block, 231, 274, 30, 11, 1, 16);

        // The roof is set back behind the points: it covers the pegs and lets the pole arms stand clear.
        ShingleRoof(block, new Slope(new(118, 100), new(276, 100), new(136, 62), new(258, 62), 6), 3, 9);
        Timber(block, -6, 90, 128, 9, 2.4f);
        return block;
    }

    /// <summary>
    /// The post, in a box 176 by 300: a shelter, and under it the wrapped post a man strikes, with its arms out.
    /// </summary>
    public static SceneryBlock Post()
    {
        SceneryBlock block = new();
        Shadow(block, 10, 244, 24, 12, 22);
        Shadow(block, 148, 244, 24, 12, 22);
        Shadow(block, 108, 296, 34, 16, 34);
        Timber(block, 12, 92, 14, 152, 2.6f);
        Timber(block, 150, 92, 14, 152, 2.6f);
        Timber(block, 6, 96, 164, 10, 2.2f, deep: true);
        block.Ink(SceneryInk.Sumi, 6f, [new(26, 124), new(46, 106)]);
        block.Ink(SceneryInk.Wood, 3f, [new(26, 124), new(46, 106)]);
        block.Ink(SceneryInk.Sumi, 6f, [new(150, 124), new(130, 106)]);
        block.Ink(SceneryInk.Wood, 3f, [new(150, 124), new(130, 106)]);
        ShingleRoof(block, new Slope(new(-10, 98), new(186, 98), new(30, 52), new(146, 52), 7), 4, 12);

        // The man of straw: a pole, a bar through it, a bound trunk and a bound head.
        Timber(block, 114, 120, 18, 178, 2.6f);
        Timber(block, 84, 154, 78, 13, 2.4f);
        StrawWrap(block, 86, 151, 15, 19, 1);
        StrawWrap(block, 146, 151, 15, 19, 1);
        StrawWrap(block, 105, 144, 36, 84, 4);
        StrawWrap(block, 111, 116, 24, 25, 1);

        // Where the wood has been struck.
        for (int i = 0; i < 5; i++)
        {
            block.Stroke(SceneryInk.Sumi, 2.6f, new(108 + (i * 2), 172 + (i * 11)), new(133 - i, 164 + (i * 12)));
        }

        for (int i = 0; i < 9; i++)
        {
            float x = 92 + (i * 7);
            block.Stroke(SceneryInk.StrawLit, 2f, new(x, 297 + (i * 3 % 7)), new(x + 11, 294 + (i * 5 % 8)));
        }

        return block;
    }

    /// <summary>
    /// The cart, in a box 320 by 246: a dealer's covered cart on two spoked wheels, loaded, its lantern lit.
    /// </summary>
    public static SceneryBlock Cart()
    {
        SceneryBlock block = new();
        Shadow(block, 28, 238, 250, 14, 48);

        // The shafts lie on the ground in front of it.
        block.Cut(SceneryInk.WoodDark, 2.2f, Points(-26, 226, 30, 184, 34, 192, -20, 234));

        // What it carries, seen between the posts: a barrel, bales, a chest.
        block.Box(SceneryInk.WoodDeep, 30, 112, 260, 48);
        StrawWrap(block, 122, 116, 54, 44, 2);
        StrawWrap(block, 178, 124, 50, 36, 2);
        block.Cut(SceneryInk.Wood, 2.4f, Points(52, 116, 104, 116, 110, 138, 104, 162, 52, 162, 46, 138));
        for (int i = 1; i < 5; i++)
        {
            block.Ink(SceneryInk.WoodDeep, 1.5f, [new(50 + (i * 11), 117), new(49 + (i * 11.5f), 161)]);
        }

        block.Fill(SceneryInk.WoodLit, Points(92, 118, 101, 118, 106, 138, 101, 160, 93, 160, 97, 138));
        block.Ink(SceneryInk.StrawLit, 3f, [new(49, 126), new(107, 126)]);
        block.Ink(SceneryInk.StrawLit, 3f, [new(49, 152), new(107, 152)]);
        block.Cut(SceneryInk.WoodDark, 2.4f, Rect(234, 122, 46, 38));
        block.Ink(SceneryInk.Lamp, 2f, [new(234, 136), new(280, 136)]);

        // The bed and its boards.
        Planks(block, 20, 158, 280, 38, 3, upright: false, SceneryInk.WoodLit, SceneryInk.Wood, SceneryInk.WoodDark);
        foreach (float x in (float[])[20, 108, 200, 289])
        {
            Timber(block, x, 154, 11, 46, 2f);
        }

        foreach (float x in (float[])[26, 284])
        {
            Timber(block, x, 74, 10, 84, 2.4f);
        }

        // The hood: cloth over hoops, striped, with its edge hanging.
        Slope hood = new(new(-8, 104), new(328, 104), new(32, 48), new(288, 48), -5);
        Color dark = SceneryInk.WoodDark.Lerp(UiKit.Brick, 0.18f);
        Color pale = SceneryInk.Straw.Lerp(SceneryInk.Plaster, 0.45f);
        const int Stripes = 11;

        for (int i = 0; i < Stripes; i++)
        {
            float from = i / (float)Stripes;
            float to = (i + 1) / (float)Stripes;
            Color colour = i % 2 == 0 ? dark : pale;
            block.Fill(colour, hood.At(from, 0), hood.At(to, 0), hood.At(to, 0.5f), hood.At(to, 1), hood.At(from, 1), hood.At(from, 0.5f));
            block.Fill(new Color(SceneryInk.Sumi, 0.24f), hood.At(from, 0.62f), hood.At(to, 0.62f), hood.At(to, 1), hood.At(from, 1));
            Vector2 left = hood.At(from, 1);
            Vector2 right = hood.At(to, 1);
            block.Cut(colour.Darkened(0.15f), 1.8f, left, right, right + new Vector2(-1, 13), ((left + right) / 2) + new Vector2(0, 18), left + new Vector2(1, 13));

            if (i > 0)
            {
                block.Ink(SceneryInk.Sumi, 1.6f, [hood.At(from, 0), hood.At(from, 0.5f), hood.At(from, 1)]);
            }
        }

        block.Ink(SceneryInk.Sumi, 3f, hood.Outline(), closed: true);
        Timber(block, 24, 42, 272, 9, 2.4f);

        Wheel(block, 76, 206, 38);
        Wheel(block, 246, 206, 38);
        Lantern(block, 306, 118, 27, 38);
        return block;
    }

    /// <summary>The bare ground a yard wears into itself, in a box 516 by 184: what the men stand on.</summary>
    /// <remarks>
    /// The men are the real figures (<see cref="YardMen"/>), so what is left for the destination to be is the
    /// ground <b>under</b> them: it takes the cursor and lifts a step when the cursor is on it.
    /// </remarks>
    public static SceneryBlock Ground()
    {
        SceneryBlock block = new();
        const float X = 252;
        const float Y = 118;
        block.Fill(SceneryInk.Earth.Lerp(SceneryInk.EarthLit, 0.45f), Oval(X, Y, 266, 64, 0.012f, 3, 40));
        block.Fill(SceneryInk.EarthLit, Oval(X, Y, 246, 55, 0.014f, 5, 40));
        block.Fill(SceneryInk.EarthLit.Lightened(0.07f), Oval(X, Y + 2, 188, 37, 0.05f, 9, 44));

        // Swept in rings by a hundred mornings of the same steps.
        foreach (float share in (float[])[0.97f, 0.8f, 0.62f, 0.44f])
        {
            Vector2[] ring = Oval(X, Y + 1, 246 * share, 55 * share, 0.012f, (int)(share * 90), 60);
            for (int from = 0; from < 60; from += 12)
            {
                block.Ink(new Color(SceneryInk.Earth.Darkened(0.12f), 0.9f), 1.7f, ring[from..Math.Min(60, from + 7 + (from / 12 * 2 % 4))], tapered: true);
            }
        }

        for (int i = 0; i < 26; i++)
        {
            float angle = SceneryCarving.Roll(71, i) * Mathf.Tau;
            float far = Mathf.Sqrt(SceneryCarving.Roll(72, i)) * 0.84f;
            float x = X + (Mathf.Cos(angle) * 240 * far);
            float y = Y + (Mathf.Sin(angle) * 54 * far);
            block.Fill(new Color(SceneryInk.EarthDark, 0.55f), Oval(x, y, 8, 2.6f, 0.1f, i, 9));
            block.Fill(new Color(SceneryInk.EarthDark, 0.4f), Oval(x + 10, y + 1, 3.4f, 1.8f, sides: 7));
        }

        block.Ink(new Color(SceneryInk.Sumi, 0.55f), 2.2f, Oval(X, Y, 266, 64, 0.012f, 3, 40), closed: true);
        return block;
    }

    /// <summary>
    /// The gate, in a box 200 by 260: the way out of the yard, standing open on a road under the moon.
    /// </summary>
    /// <remarks>
    /// It is drawn as a hole in the wall rather than as a door, because a closed door is the one thing
    /// in the set that means <i>barred</i> (design canvas → 7b, the fifth state).
    /// </remarks>
    public static SceneryBlock Gate()
    {
        SceneryBlock block = new();
        Shadow(block, 12, 258, 26, 14, 30);
        Shadow(block, 164, 258, 26, 14, 30);

        // Through it: night, a hill, and the road going pale into it.
        block.Box(SceneryInk.SkyHigh.Darkened(0.35f), 32, 96, 136, 164);
        block.Fill(SceneryInk.HillNear.Darkened(0.2f), Points(32, 176, 58, 158, 92, 166, 122, 150, 168, 170, 168, 260, 32, 260));
        block.Fill(SceneryInk.EarthDark, Points(32, 208, 100, 190, 168, 208, 168, 260, 32, 260));
        block.Fill(SceneryInk.Earth, Points(54, 260, 78, 224, 94, 206, 98, 192, 103, 192, 106, 206, 118, 226, 146, 260));
        block.Fill(SceneryInk.EarthLit, Points(82, 260, 92, 226, 98, 206, 102, 206, 108, 226, 120, 260));
        Cedars(block, 40, 74, 196, 62, 15, 21, SceneryInk.HillNear.Darkened(0.55f), SceneryInk.HillNear);
        Cedars(block, 128, 164, 196, 54, 15, 24, SceneryInk.HillNear.Darkened(0.55f), SceneryInk.HillNear);

        // The two leaves, folded back against the posts.
        Planks(block, 32, 112, 20, 148, 2, upright: true, SceneryInk.WoodLit, SceneryInk.WoodDark, SceneryInk.WoodDeep);
        Planks(block, 148, 112, 20, 148, 2, upright: true, SceneryInk.WoodLit, SceneryInk.WoodDark, SceneryInk.WoodDeep);

        Timber(block, 8, 82, 25, 178, 3f);
        Timber(block, 167, 82, 25, 178, 3f);
        foreach (float x in (float[])[8, 167])
        {
            block.Cut(SceneryInk.SteelDark.Darkened(0.35f), 1.8f, Rect(x - 1, 244, 27, 15));
            block.Cut(SceneryInk.SteelDark.Darkened(0.35f), 1.8f, Rect(x - 1, 122, 27, 9));
        }

        Timber(block, -10, 96, 220, 17, 3f);
        Timber(block, 2, 74, 196, 13, 2.6f, deep: true);
        Rafters(block, -14, 66, 228, 11, 19);
        TileRoof(block, new Slope(new(-36, 68), new(236, 68), new(6, 22), new(194, 22), 11), 20, 3, 13, 3.2f);
        Lantern(block, 100, 114, 25, 36);
        return block;
    }

    /// <summary>The lamp by the hut: a paper box on a post, 26 by 40 at the top, its foot on the ground.</summary>
    public static SceneryBlock Lamp()
    {
        SceneryBlock block = new();
        Timber(block, 8, 46, 10, 128, 2.2f);
        Stones(block, -4, 168, 34, 11, 1, 17);
        Shoji(block, 0, 2, 26, 38, 2, 3);
        block.Cut(SceneryInk.WoodDark, 2.2f, Points(-8, 3, 34, 3, 25, -9, 1, -9));
        Timber(block, -4, 40, 34, 7, 2f);
        return block;
    }

    /// <summary>A stone lantern close to the eye, its foot at the origin.</summary>
    public static SceneryBlock StoneLantern(float scale, bool lit)
    {
        SceneryBlock block = new();
        block.Place(Vector2.Zero, scale);
        Color dark = SceneryInk.StoneDark.Darkened(0.35f);
        Color body = SceneryInk.StoneDark;
        Color edge = SceneryInk.Stone;

        void Piece(float[] outline, float[] light)
        {
            block.Fill(body, Points(outline));
            block.Fill(edge, Points(light));
            block.Ink(SceneryInk.Sumi, 3f, Points(outline), closed: true);
        }

        Piece([-52, 0, -48, -20, 48, -20, 52, 0], [10, -2, 14, -18, 45, -18, 48, -2]);
        Piece([-20, -20, -16, -108, 16, -108, 20, -20], [6, -22, 6, -106, 14, -106, 17, -22]);
        Piece([-42, -108, -34, -126, 34, -126, 42, -108], [8, -110, 10, -124, 32, -124, 38, -110]);
        block.Fill(body, Rect(-27, -168, 54, 42));
        block.Fill(lit ? SceneryInk.Lamp : dark, Rect(-15, -161, 30, 28));

        if (lit)
        {
            block.Fill(SceneryInk.Flame, Oval(0, -144, 8, 9, sides: 12));
        }

        block.Ink(SceneryInk.Sumi, 2.4f, Rect(-15, -161, 30, 28), closed: true);
        block.Ink(SceneryInk.Sumi, 3f, Rect(-27, -168, 54, 42), closed: true);
        Piece(
            [-60, -164, -52, -176, -22, -194, -10, -204, 10, -204, 22, -194, 52, -176, 60, -164, 40, -168, -40, -168],
            [6, -170, 8, -202, 20, -192, 50, -175, 54, -168, 40, -170]);
        Piece([-9, -204, -12, -216, 0, -232, 12, -216, 9, -204], [2, -206, 2, -226, 9, -215, 6, -206]);

        for (int i = 0; i < 26; i++)
        {
            float x = SceneryCarving.Between(31, i, -44, 44);
            float y = SceneryCarving.Between(32, i, -160, -4);
            if (Mathf.Abs(x) < 15 || y > -20)
            {
                Sliver(block, i % 2 == 0 ? dark : edge, x, y, 7, 1.2f);
            }
        }

        return block.Reset();
    }

    private static void Haft(SceneryBlock block, float x, float from, float to)
    {
        block.Cut(SceneryInk.WoodDark.Lerp(UiKit.Brick, 0.35f), 1.9f, Rect(x - 3.5f, from - 14, 7, to - from + 6));
        block.Box(SceneryInk.WoodLit, x + 0.8f, from - 12, 1.8f, to - from + 2);
        block.Cut(SceneryInk.SteelDark, 1.5f, Rect(x - 4, to - 12, 8, 8));
    }

    private static void Tassel(SceneryBlock block, float x, float y)
    {
        block.Cut(SceneryInk.Lamp, 1.5f, Points(x - 6, y, x + 6, y, x + 9, y + 15, x + 3, y + 12, x, y + 17, x - 4, y + 12, x - 9, y + 14));
    }

    /// <summary>A sheathed sword lying on its pegs, hilt to the left.</summary>
    private static void Sword(SceneryBlock block, float x, float y, float length, float thick, Color sheath)
    {
        Vector2[] line = Curve(new(x + (length * 0.27f), y + 9), new(x + (length * 0.68f), y + 5), new(x + length, y + 13), 8);
        Vector2[] body = Band(line, thick * 1.6f, thick * 1.35f);
        block.Cut(sheath, 1.8f, body);
        block.Ink(sheath.Lightened(0.42f), 1.3f, [.. line.Select(point => point - new Vector2(0, thick * 0.35f))], tapered: true);
        Hilt(block, x + (length * 0.27f), y + 9, length * 0.25f, thick * 1.5f);
        block.Cut(SceneryInk.Lamp, 1.3f, Rect(x + (length * 0.42f), y + 3.5f, 5, thick * 1.7f));
    }

    private static void Hilt(SceneryBlock block, float x, float y, float length, float thick)
    {
        block.Cut(SceneryInk.Plaster, 1.6f, Rect(x - length, y - (thick / 2), length, thick));

        for (float at = x - length + 2; at < x - 4; at += 5)
        {
            block.Stroke(SceneryInk.Sumi, 1.8f, new(at, y + (thick / 2)), new(at + 4, y - (thick / 2)));
        }

        block.Cut(SceneryInk.Lamp, 1.5f, Rect(x - 2, y - thick, 4, thick * 2));
    }

    private static void Wheel(SceneryBlock block, float x, float y, float r)
    {
        block.Fill(SceneryInk.WoodDeep, Oval(x, y, r, r, sides: 32));

        for (int i = 0; i < 8; i++)
        {
            float angle = (Mathf.Tau * i / 8) + 0.2f;
            Vector2 way = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2[] spoke = Band([new Vector2(x, y) + (way * 6), new Vector2(x, y) + (way * (r - 5))], 5.5f, 4.5f);
            block.Cut(way.X > 0 ? SceneryInk.WoodLit : SceneryInk.Wood, 1.5f, spoke);
        }

        // The rim, in felloes, the upper right of it in the light.
        const int Parts = 8;
        for (int i = 0; i < Parts; i++)
        {
            Vector2[] arc = [.. Enumerable.Range(0, 6).Select(step =>
            {
                float angle = Mathf.Tau * (i + (step / 5f)) / Parts;
                return new Vector2(x + (Mathf.Cos(angle) * (r - 3.5f)), y + (Mathf.Sin(angle) * (r - 3.5f)));
            })];
            block.Fill(i is 6 or 7 or 0 ? SceneryInk.WoodLit : i is 5 or 1 ? SceneryInk.Wood : SceneryInk.WoodDark, Band(arc, 8, 8));
            Vector2 seam = (arc[0] - new Vector2(x, y)).Normalized();
            block.Ink(SceneryInk.Sumi, 1.6f, [new Vector2(x, y) + (seam * (r - 8)), new Vector2(x, y) + (seam * r)]);
        }

        block.Ink(SceneryInk.Sumi, 2.6f, Oval(x, y, r + 0.6f, r + 0.6f, sides: 36), closed: true);
        block.Ink(SceneryInk.Sumi, 1.7f, Oval(x, y, r - 8, r - 8, sides: 30), closed: true);
        block.Cut(SceneryInk.Wood, 2.2f, Oval(x, y, 8, 8, sides: 14));
        block.Cut(SceneryInk.SteelDark, 1.4f, Oval(x, y, 3, 3, sides: 9));
    }
}
