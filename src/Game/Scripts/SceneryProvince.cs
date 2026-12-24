using Domina.Presentation;
using Godot;

using static Domina.Game.Scenery;

namespace Domina.Game;

/// <summary>
/// The province a school is opened in, seen from the road: hills, two farms and the paddies under them, in one of
/// three weathers.
/// </summary>
/// <remarks>
/// One drawing in three printings, the way a block is printed again with other colours: what is chosen is how hard the
/// same place will be, and not another place.
/// </remarks>
public static class SceneryProvince
{
    /// <summary>The part of the drawing a window has to show; it runs on past it on every side.</summary>
    public static Rect2 Seen => new(0, 0, 560, 290);

    private const float Left = -260;
    private const float Right = 820;
    private const float Line = 176;

    private sealed record Printing(Color High, Color Low, Color Far, Color Near, Color Crop, Color Turned, Color Water, Color Over);

    private static Printing Of(int trouble) => trouble switch
    {
        0 => new(Hex(0x7F989E), Hex(0xE8D2A2), Hex(0x8FA19C), Hex(0x62796C), Hex(0x8B9556), Hex(0xA39A60), Hex(0xC9CDB6), new Color(1.0f, 0.90f, 0.66f, 0.13f)),
        1 => new(Hex(0x2C3854), Hex(0xC48C56), Hex(0x58617A), Hex(0x394257), Hex(0x5C5F3E), Hex(0x6E6242), Hex(0xB08658), new Color(0.55f, 0.32f, 0.16f, 0.10f)),
        _ => new(Hex(0x14161C), Hex(0x4C5058), Hex(0x3A404B), Hex(0x272C35), Hex(0x3A3C2C), Hex(0x3E362B), Hex(0x4B5864), new Color(0.05f, 0.07f, 0.11f, 0.30f)),
    };

    /// <summary>Cuts the drawing.</summary>
    /// <param name="trouble">0 is a quiet province, 1 the one that is written, 2 a bad year.</param>
    public static SceneryBlock Print(int trouble)
    {
        Printing ink = Of(trouble);
        SceneryBlock block = new();
        Bokashi(block, Left, Right, -160, Line + 10, ink.High, ink.Low, 9, 11);

        if (trouble == 2)
        {
            foreach ((float x, float y, float wide, float thick) in ((float, float, float, float)[])
                [(-200, 14, 420, 34), (40, 44, 360, 26), (300, 22, 460, 38), (420, 66, 300, 20), (-120, 78, 260, 18)])
            {
                MistBar(block, x, y, wide, thick, ink.High, 0.85f);
            }
        }
        else
        {
            Vector2 sun = trouble == 0 ? new Vector2(428, 96) : new Vector2(404, 122);
            Color disc = trouble == 0 ? Hex(0xF4E9CC) : Hex(0xE9B260);
            block.Fill(new Color(disc, 0.22f), Oval(sun.X, sun.Y, 44, 44, 0.01f, 1, 40));
            block.Fill(disc, Oval(sun.X, sun.Y, 28, 28, sides: 40));
            block.Ink(new Color(SceneryInk.Sumi, 0.45f), 1.4f, Oval(sun.X, sun.Y, 28, 28, sides: 40), closed: true);
            MistBar(block, 300, sun.Y + 12, 230, 11, ink.Low, 0.6f);
            MistBar(block, 30, 62, 200, 10, ink.Low, 0.4f);
        }

        Hills(block, Left, Right, Line + 6, 128, 300, 4, ink.Far, ink.Low, 0.8f);
        MistBar(block, 60, Line - 40, 330, 13, ink.Low, 0.45f);
        Hills(block, Left, Right, Line + 6, 66, 190, 15, ink.Near, ink.Low, 0.9f);
        Cedars(block, 60, 300, Line + 5, 26, 15, 8, ink.Near.Darkened(0.45f), ink.Near.Darkened(0.2f));
        Paddies(block, ink, trouble);

        Farm(block, new Vector2(300, 150), 0.62f, trouble);
        Farm(block, new Vector2(404, 160), 0.86f, trouble);

        Pine(
            block,
            Points(66, 268, 74, 226, 60, 184, 78, 140, 70, 104),
            17,
            [(30, 168, 44), (108, 150, 40), (38, 126, 38), (84, 100, 42)],
            dark: trouble == 2);
        Tuft(block, 52, 271, 18, trouble == 2 ? SceneryInk.PineDark : SceneryInk.Pine);
        Tuft(block, 90, 273, 14, trouble == 2 ? SceneryInk.PineDark : SceneryInk.Pine);

        // The last block printed is the hour's own colour, over everything.
        block.Fill(ink.Over, Rect(Left, -160, Right - Left, 700));

        if (trouble == 2)
        {
            Color rain = new(0.80f, 0.82f, 0.84f, 0.34f);
            for (int i = 0; i < 96; i++)
            {
                float x = Mathf.Lerp(Left, Right, SceneryCarving.Roll(61, i));
                float y = Mathf.Lerp(-120, 280, SceneryCarving.Roll(62, i));
                float reach = SceneryCarving.Between(63, i, 34, 78);
                block.Stroke(rain, 1.3f, new Vector2(x, y), new Vector2(x - (reach * 0.26f), y + reach));
            }
        }

        return block;
    }

    /// <summary>The paddies, going away from the road: some under water, some planted, some turned over.</summary>
    private static void Paddies(SceneryBlock block, Printing ink, int trouble)
    {
        block.Box(ink.Crop, Left, Line, Right - Left, 460);
        float[] rows = [Line, Line + 14, Line + 35, Line + 66, Line + 112, Line + 190, Line + 330];
        Vector2 away = new(330, Line - 74);
        float Across(int bund, float y) => away.X + ((bund - 5.5f) * 54 * (y - away.Y) / (Line - away.Y));

        for (int row = 0; row < rows.Length - 1; row++)
        {
            (float top, float low) = (rows[row], rows[row + 1]);
            for (int i = -6; i < 17; i++)
            {
                Vector2[] field = Points(Across(i, top), top, Across(i + 1, top), top, Across(i + 1, low), low, Across(i, low), low);
                float cast = SceneryCarving.Roll(71, (row * 40) + i + 6);
                bool flooded = cast < (trouble == 0 ? 0.42f : 0.26f);
                block.Fill(flooded ? ink.Water : cast < 0.72f ? ink.Crop : ink.Turned, field);

                // Rows of rice, or a line of light on the water.
                int marks = row < 2 ? 0 : 3;
                for (int at = 1; at <= marks; at++)
                {
                    float y = Mathf.Lerp(top, low, at / (marks + 1f));
                    float from = Mathf.Lerp(Across(i, y), Across(i + 1, y), 0.14f + (0.1f * SceneryCarving.Roll(72, (row * 90) + (i * 4) + at)));
                    float to = Mathf.Lerp(Across(i, y), Across(i + 1, y), 0.62f + (0.24f * SceneryCarving.Roll(73, (row * 90) + (i * 4) + at)));
                    Sliver(block, flooded ? ink.Water.Lightened(0.22f) : ink.Crop.Darkened(0.28f), from, y, to - from, 0.8f + (row * 0.25f));
                }
            }
        }

        Color bank = new(SceneryInk.Sumi, trouble == 2 ? 0.55f : 0.72f);
        for (int row = 0; row < rows.Length - 1; row++)
        {
            float y = rows[row];
            block.Bend(bank, 1.3f + (row * 0.45f), new Vector2(Left, y + 1), new Vector2(280, y - 1.5f), new Vector2(Right, y + 1), tapered: false);
        }

        for (int i = -6; i < 18; i++)
        {
            block.Stroke(bank, 1.5f, new Vector2(Across(i, Line), Line), new Vector2(Across(i, rows[^1]), rows[^1]));
        }
    }

    /// <summary>A farmhouse under thatch, a hundred and twenty across before it is placed.</summary>
    private static void Farm(SceneryBlock block, Vector2 at, float scale, int trouble)
    {
        block.Place(at, scale);
        Shadow(block, 6, 78, 116, 12, 22);
        Planks(block, 4, 34, 112, 44, 9, upright: true, SceneryInk.WoodLit, SceneryInk.Wood, SceneryInk.WoodDark);
        block.Box(SceneryInk.WoodDeep, 78, 42, 22, 36);
        Shoji(block, 18, 44, 42, 22, 5, 3, trouble == 1 ? 1f : 0.25f);
        Timber(block, 13, 40, 52, 5, 1.8f);
        foreach (float x in (float[])[2, 68, 110])
        {
            Timber(block, x, 32, 8, 47, 2f);
        }

        ThatchRoof(block, new Slope(new(-14, 36), new(134, 36), new(28, -18), new(92, -18), 4), 11);
        block.Reset();
    }

    private static Color Hex(uint rgb) => SceneryInk.Hex(rgb);
}
