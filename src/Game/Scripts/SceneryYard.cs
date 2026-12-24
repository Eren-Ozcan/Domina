using Domina.Presentation;
using Godot;
using static Domina.Game.Scenery;

namespace Domina.Game;

/// <summary>
/// The night the yard stands in: sky, hills, the town's roofs, the wall, the ground, and what is nearest the eye.
/// </summary>
/// <remarks>
/// One block, printed once, on the stage's own 1920. It runs on past both ends by more than any window shows, so a
/// wide window sees more of the same night and not the edge of a sheet.
/// </remarks>
public static class SceneryYard
{
    private const float Left = -1100f;
    private const float Right = NightStage.Width + 1100f;
    private const float Foot = 1560f;

    /// <summary>The night, down to the ground.</summary>
    /// <param name="wall">Where the top of the yard's wall is.</param>
    /// <param name="ground">Where the ground begins, at the foot of the wall.</param>
    /// <param name="moon">The middle of the moon.</param>
    /// <param name="lamps">Where the ground takes light, and how wide.</param>
    /// <param name="deep">How far the whole print is taken down toward ink: the title's night is later than the yard's.</param>
    public static SceneryBlock Night(
        float wall, float ground, Vector2 moon, IReadOnlyList<(float X, float Y, float Wide, float Share)> lamps, float deep = 0f)
    {
        ArgumentNullException.ThrowIfNull(lamps);
        SceneryBlock block = new();
        Color high = SceneryInk.SkyHigh.Lerp(SceneryInk.Sumi, deep);
        Color low = SceneryInk.SkyLow.Lerp(SceneryInk.SkyHigh, deep * 1.5f);
        Color haze = SceneryInk.Haze.Lerp(low, 0.35f + deep);
        float middle = wall - 150;

        Bokashi(block, Left, Right, 0, middle, high, low, 7, 11);
        Bokashi(block, Left, Right, middle, wall + 20, low, haze, 4, 29);
        Moon(block, moon, low);

        // Mist lies across the sky in flat bars, broken by the moon and by nothing else.
        (float X, float Y, float Wide, float Thick)[] bars =
        [
            (-1180, 206, 760, 20), (-420, 262, 540, 16), (250, 168, 470, 17), (330, 188, 700, 22), (1130, 268, 420, 15),
            (1420, 226, 520, 19), (1700, 208, 380, 14), (2180, 250, 720, 20), (2700, 180, 500, 16),
        ];
        foreach ((float x, float y, float wide, float thick) in bars)
        {
            MistBar(block, x, y, wide, thick, low.Lerp(haze, 0.35f), 0.34f);
        }

        Hills(block, Left, Right, wall + 18, 210, 560, 4, SceneryInk.HillFar.Lerp(high, deep), haze, 0.5f);
        MistBar(block, 90, wall - 84, 620, 18, haze, 0.42f);
        MistBar(block, 1190, wall - 98, 560, 16, haze, 0.42f);
        Hills(block, Left, Right, wall + 18, 128, 340, 15, SceneryInk.HillMid.Lerp(high, deep), haze, 0.9f);

        Town(block, wall, deep);
        Wall(block, wall, ground);
        Earth(block, ground, lamps, deep);
        return block;
    }

    /// <summary>A pool of ink laid over the night where words are to stand on it.</summary>
    public static SceneryBlock Shade(float x, float y, float wide, float high, float share)
    {
        SceneryBlock block = new();
        Light(block, x, y, wide, high, SceneryInk.Sumi, share, 9);
        return block;
    }

    /// <summary>The moon, with a ring of thinner sky round it and the marks on its face.</summary>
    public static void Moon(SceneryBlock block, Vector2 at, Color sky)
    {
        ArgumentNullException.ThrowIfNull(block);
        block.Fill(new Color(sky.Lightened(0.25f), 0.20f), Oval(at.X, at.Y, 118, 118, 0.01f, 1, 48));
        block.Fill(new Color(sky.Lightened(0.35f), 0.26f), Oval(at.X, at.Y, 88, 88, 0.01f, 2, 48));
        block.Fill(SceneryInk.Moon.Darkened(0.12f), Oval(at.X, at.Y, 61, 61, sides: 56));
        block.Fill(SceneryInk.Moon, Oval(at.X + 5, at.Y - 4, 53, 53, sides: 52));
        block.Fill(new Color(SceneryInk.Moon.Darkened(0.16f), 0.7f), Oval(at.X - 15, at.Y + 9, 19, 12, 0.14f, 5, 18));
        block.Fill(new Color(SceneryInk.Moon.Darkened(0.14f), 0.6f), Oval(at.X + 17, at.Y - 17, 12, 8, 0.16f, 8, 14));
        block.Ink(new Color(SceneryInk.Sumi, 0.5f), 1.8f, Oval(at.X, at.Y, 61, 61, sides: 56), closed: true);
    }

    /// <summary>The town behind the wall: dark roofs shouldering one another, a window lit here and there.</summary>
    private static void Town(SceneryBlock block, float wall, float deep)
    {
        const float Pace = 118f;
        int first = Mathf.FloorToInt(Left / Pace);
        int last = Mathf.CeilToInt(Right / Pace);

        for (int row = 0; row < 2; row++)
        {
            Color roof = (row == 0 ? SceneryInk.HillNear.Lerp(SceneryInk.HillMid, 0.45f) : SceneryInk.TileDark).Lerp(SceneryInk.Sumi, deep);
            Color side = roof.Darkened(0.35f);

            for (int i = first; i <= last; i++)
            {
                int mark = (i * 3) + (row * 5000);
                float x = (i * Pace) + (row * 61) + SceneryCarving.Between(41, mark, -22, 22);
                float wide = SceneryCarving.Between(42, mark, 78, 138);
                float high = SceneryCarving.Between(43, mark, 26, 58) - (row * 12);
                float top = wall - high - (row == 0 ? 16 : 2);

                // The hall and the gate stand clear of the town: it dips behind them.
                block.Box(side, x + 8, top + (high * 0.5f), wide - 16, high);
                Vector2[] slope = Points(
                    x - 9, top + (high * 0.62f), x + 6, top + (high * 0.44f), x + (wide * 0.26f), top, x + (wide * 0.74f), top,
                    x + wide - 6, top + (high * 0.44f), x + wide + 9, top + (high * 0.62f));
                block.Fill(roof, slope);

                for (int rib = 1; rib < 8; rib++)
                {
                    float share = rib / 8f;
                    block.Ink(new Color(side, 0.9f), 1.3f, [new(x + (wide * (0.26f + (0.48f * share))), top + 2), new(x - 4 + ((wide + 8) * share), top + (high * 0.6f))]);
                }

                block.Ink(SceneryInk.Sumi, row == 0 ? 1.7f : 2.2f, slope, closed: true);
                block.Ink(new Color(SceneryInk.TileLit, row == 0 ? 0.4f : 0.6f), 1.6f, [new(x + (wide * 0.28f), top - 1), new(x + (wide * 0.72f), top - 1)]);

                if (SceneryCarving.Roll(44, mark) < 0.3f)
                {
                    float at = x + (wide * SceneryCarving.Between(45, mark, 0.25f, 0.65f));
                    block.Box(SceneryInk.Lamp.Lerp(SceneryInk.Sumi, 0.25f + deep), at, top + (high * 0.72f), 9, 10);
                }
            }
        }
    }

    /// <summary>The yard's wall: tile coping, plaster stained from the top, a footing of fitted stone.</summary>
    private static void Wall(SceneryBlock block, float top, float foot)
    {
        float coping = 26;
        float stone = 27;
        Bokashi(block, Left, Right, top + coping, foot - stone, SceneryInk.PlasterDark.Darkened(0.2f), SceneryInk.Plaster.Lerp(SceneryInk.PlasterDark, 0.55f), 4, 53);

        // Damp has run down it, and here and there the plaster has let go of the laths.
        for (float x = Left; x < Right; x += 47)
        {
            int at = Mathf.RoundToInt(x / 47);
            float roll = SceneryCarving.Roll(55, at);
            if (roll < 0.55f)
            {
                block.Stroke(new Color(SceneryInk.Sumi, 0.3f), 3.4f, new(x + (roll * 40), top + coping), new(x + (roll * 40) + 2, top + coping + 12 + (roll * 70)));
            }
        }

        for (float x = Left + 20; x < Right; x += 214)
        {
            Timber(block, x, top + coping - 2, 11, foot - top - coping - stone + 4, 2.2f, deep: true);
        }

        Stones(block, Left, foot - stone, Right - Left, stone, 2, 47);

        // The coping: a row of ribs with round ends, and a cap along the top.
        block.Box(SceneryInk.TileDark, Left, top, Right - Left, coping);
        for (float x = Left; x < Right; x += 19)
        {
            float tone = SceneryCarving.Roll(57, Mathf.RoundToInt(x / 19));
            block.Box(tone < 0.3f ? SceneryInk.TileDark.Lerp(SceneryInk.Tile, 0.5f) : SceneryInk.Tile, x + 2, top + 8, 13, coping - 11);
            block.Box(SceneryInk.TileLit, x + 11, top + 9, 2.4f, coping - 13);
            block.Fill(SceneryInk.Sumi, Oval(x + 8, top + coping, 7, 6.4f, sides: 10));
            block.Fill(SceneryInk.Tile.Lerp(SceneryInk.TileLit, 0.3f), Oval(x + 8, top + coping, 4.8f, 4.3f, sides: 9));
        }

        block.Box(SceneryInk.Tile, Left, top - 2, Right - Left, 11);
        block.Box(SceneryInk.TileLit, Left, top - 1, Right - Left, 2.6f);
        block.Ink(SceneryInk.Sumi, 2.4f, [new(Left, top - 3), new(Right, top - 3)]);
        block.Ink(SceneryInk.Sumi, 1.9f, [new(Left, top + 9), new(Right, top + 9)]);
        block.Ink(SceneryInk.Sumi, 2.8f, [new(Left, foot), new(Right, foot)]);
    }

    /// <summary>The ground: dark under the wall and at the eye's own feet, worn pale where the lamps reach.</summary>
    private static void Earth(SceneryBlock block, float ground, IReadOnlyList<(float X, float Y, float Wide, float Share)> lamps, float deep)
    {
        Color dark = SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, deep);
        Color body = SceneryInk.Earth.Lerp(SceneryInk.EarthDark, 0.18f + (deep * 1.6f));
        float middle = ground + 190;
        Bokashi(block, Left, Right, ground, middle, dark.Lerp(body, 0.25f), body, 5, 61);
        block.Box(body, Left, middle - 2, Right - Left, 100);
        Bokashi(block, Left, Right, middle + 40, ground + 500, body, dark.Darkened(0.12f), 6, 67);
        block.Box(dark.Darkened(0.12f), Left, ground + 495, Right - Left, Foot - ground - 495);

        // The wall's own shadow, hard, along its foot.
        block.Box(new Color(SceneryInk.Sumi, 0.45f), Left, ground + 1, Right - Left, 13);

        foreach ((float x, float y, float wide, float share) in lamps)
        {
            Light(block, x, y, wide, wide * 0.24f, SceneryInk.Lamp, share, 5);
        }

        Raked(block, Left, Right, ground + 34, ground + 520, 17, new Color(SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, 0.3f), 0.5f), 71);
        Trodden(block, Left, Right, ground + 14, ground + 545, SceneryInk.EarthLit.Lerp(body, 0.25f + deep), SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, 0.35f), 1f, 73);

        for (float x = Left; x < Right; x += 63)
        {
            int at = Mathf.RoundToInt(x / 63);
            if (SceneryCarving.Roll(79, at) < 0.55f)
            {
                Tuft(block, x + (30 * SceneryCarving.Roll(80, at)), ground + 5, SceneryCarving.Between(81, at, 10, 22), SceneryInk.Pine.Lerp(SceneryInk.EarthDark, 0.35f));
            }
        }
    }

    /// <summary>The path from the hall's step to the eye: flat stones, each course wider and deeper than the last.</summary>
    /// <param name="from">The middle of the path at the step.</param>
    /// <param name="to">The middle of it at its near end.</param>
    public static SceneryBlock Path(Vector2 from, Vector2 to, float narrow, float wide)
    {
        SceneryBlock block = new();
        const int Courses = 15;
        Color lit = SceneryInk.Stone.Lerp(SceneryInk.Earth, 0.36f);

        for (int row = 0; row < Courses; row++)
        {
            float top = Mathf.Pow(row / (float)Courses, 1.5f);
            float low = Mathf.Pow((row + 1) / (float)Courses, 1.5f);
            int stones = 2 + (row % 2);
            float cut = 0;

            for (int i = 0; i < stones; i++)
            {
                int mark = (row * 11) + i;
                float next = i == stones - 1 ? 1 : (i + 1f) / stones + SceneryCarving.Between(97, mark, -0.09f, 0.09f);

                Vector2 On(float across, float down)
                {
                    float half = Mathf.Lerp(narrow, wide, down) / 2;
                    return new Vector2(Mathf.Lerp(from.X, to.X, down) + ((across - 0.5f) * 2 * half), Mathf.Lerp(from.Y, to.Y, down));
                }

                float gap = 0.022f;
                float rough = SceneryCarving.Between(98, mark, 0.02f, 0.09f);
                Vector2[] stone =
                [
                    On(cut + gap, Mathf.Lerp(top, low, 0.10f + rough)), On(cut + gap + 0.05f, Mathf.Lerp(top, low, 0.05f)),
                    On(next - gap - 0.04f, Mathf.Lerp(top, low, 0.05f + rough)), On(next - gap, Mathf.Lerp(top, low, 0.16f)),
                    On(next - gap - rough * 0.3f, Mathf.Lerp(top, low, 0.86f)), On(next - gap - 0.06f, Mathf.Lerp(top, low, 0.95f)),
                    On(cut + gap + 0.05f, Mathf.Lerp(top, low, 0.94f)), On(cut + gap, Mathf.Lerp(top, low, 0.82f)),
                ];
                float tone = SceneryCarving.Roll(99, mark);

                // The far end lies in the hall's light and the near end in the dark, where a name may be written over it.
                float sunk = Mathf.SmoothStep(0.1f, 0.62f, low);
                Color worn = lit.Lerp(SceneryInk.EarthDark, sunk * 0.96f);
                block.Fill(new Color(SceneryInk.Sumi, 0.4f * (1f - (0.6f * sunk))), [.. stone.Select(point => point + new Vector2(3, 3))]);
                block.Fill(tone < 0.35f ? worn.Darkened(0.12f) : tone > 0.75f ? worn.Lightened(0.08f) : worn, stone);
                block.Ink(new Color(SceneryInk.StoneLit, 0.55f * (1f - (0.85f * sunk))), 1.6f, [stone[0] + new Vector2(3, 2.5f), stone[1] + new Vector2(2, 2.5f), stone[2] + new Vector2(-2, 2.5f)], tapered: true);
                block.Ink(new Color(SceneryInk.Sumi, 0.85f * (1f - (0.5f * sunk))), 1.8f, stone, closed: true);
                cut = next;
            }
        }

        return block;
    }

    /// <summary>The pines that lean over the wall, and what stands past the ends of the stage in a wide window.</summary>
    public static SceneryBlock Trees(float foot)
    {
        SceneryBlock block = new();
        block.Place(new Vector2(40, foot));
        Pine(block, [new(-34, 0), new(-46, -70), new(-14, -140), new(-30, -206), new(8, -268)], 27,
            [(66, -152, 62), (-86, -176, 66), (52, -228, 56), (-62, -248, 58), (6, -292, 62)]);

        // Beyond the right end of the wall, past the gate.
        block.Place(new Vector2(1888, foot), mirrored: true);
        Pine(block, [new(-22, 0), new(-30, -84), new(6, -150), new(-6, -212), new(24, -262)], 25,
            [(-72, -150, 58), (74, -188, 50), (-56, -226, 52), (22, -284, 60)]);

        block.Place(new Vector2(-330, foot));
        Pine(block, [new(0, 0), new(14, -90), new(-18, -170), new(4, -250)], 30,
            [(-88, -142, 70), (78, -176, 64), (-70, -226, 60), (12, -276, 72)]);
        block.Place(new Vector2(2260, foot));
        Pine(block, [new(0, 0), new(-16, -80), new(16, -160), new(-2, -240)], 30,
            [(84, -132, 70), (-80, -168, 62), (62, -214, 58), (-8, -268, 70)]);
        return block.Reset();
    }

    /// <summary>What is nearest the eye at the foot of the window, at the left corner: grass, and stones set in the earth.</summary>
    public static SceneryBlock NearLeft()
    {
        SceneryBlock block = new();
        Color ground = SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, 0.62f);
        block.Fill(ground, Points(-20, 20, -20, -96, 40, -88, 96, -62, 168, -52, 250, -30, 372, -22, 520, 0, 540, 20));
        block.Ink(SceneryInk.Sumi, 3.4f, Points(-20, -96, 40, -88, 96, -62, 168, -52, 250, -30, 372, -22, 520, 0));

        for (int i = 0; i < 34; i++)
        {
            float x = -8 + (i * 15);
            float y = -88 + (i * 2.8f);
            Tuft(block, x, y + 8, SceneryCarving.Between(91, i, 24, 66) * (1f - (i * 0.017f)), i % 3 == 0 ? SceneryInk.Pine.Lerp(SceneryInk.Sumi, 0.3f) : SceneryInk.PineDark);
        }

        return block;
    }

    /// <summary>The same at the right corner: a stone lantern with a light in it, and the rock it stands by.</summary>
    public static SceneryBlock NearRight()
    {
        SceneryBlock block = new();
        Color ground = SceneryInk.EarthDark.Lerp(SceneryInk.Sumi, 0.62f);
        block.Fill(ground, Points(20, 20, 20, -84, -60, -74, -150, -46, -250, -34, -360, -8, -390, 20));
        block.Ink(SceneryInk.Sumi, 3.4f, Points(20, -84, -60, -74, -150, -46, -250, -34, -360, -8));
        block.Cut(SceneryInk.StoneDark.Darkened(0.2f), 3f, Points(-214, -24, -206, -58, -176, -76, -138, -72, -112, -46, -108, -20));
        block.Fill(SceneryInk.StoneDark.Lerp(SceneryInk.Stone, 0.4f), Points(-168, -70, -140, -68, -118, -46, -132, -44, -150, -58));

        for (int i = 0; i < 25; i++)
        {
            Tuft(block, 6 - (i * 15), -64 + (i * 2.5f), SceneryCarving.Between(93, i, 22, 58) * (1f - (i * 0.017f)), i % 3 == 0 ? SceneryInk.Pine.Lerp(SceneryInk.Sumi, 0.3f) : SceneryInk.PineDark);
        }

        return block;
    }
}
