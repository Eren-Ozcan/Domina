using Godot;

namespace Domina.Game;

/// <summary>
/// The pigments the world is printed in. Paper and interface colours stay in <see cref="UiKit"/>.
/// </summary>
/// <remarks>
/// Each material has three or four flat tones and no more: the side turned to the lantern, the body, the side
/// turned away. Nothing here is as light as the board's paper (<see cref="UiKit.Surface"/>).
/// </remarks>
public static class SceneryInk
{
    /// <summary>The key block: the dark warm ink every contour is cut in.</summary>
    public static readonly Color Sumi = Hex(0x140F0B);

    // ── The night ────────────────────────────────────────────────────────────────────────────────

    /// <summary>The top of the sky: the deepest Prussian blue.</summary>
    public static readonly Color SkyHigh = Hex(0x141A2B);

    /// <summary>The sky at the ridge, where the day has not quite left it.</summary>
    public static readonly Color SkyLow = Hex(0x59647A);

    /// <summary>The thin warm band that lies on the hills.</summary>
    public static readonly Color Haze = Hex(0x85807A);

    /// <summary>The moon's face, a step under the board's paper.</summary>
    public static readonly Color Moon = Hex(0xD3C9AF);

    /// <summary>Hills, from the farthest to the nearest.</summary>
    public static readonly Color HillFar = Hex(0x5A6478);

    /// <summary>The middle hills.</summary>
    public static readonly Color HillMid = Hex(0x424B5E);

    /// <summary>The near hills.</summary>
    public static readonly Color HillNear = Hex(0x2D3444);

    // ── Wood ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Weathered wood turned to the light.</summary>
    public static readonly Color WoodLit = Hex(0x8C7150);

    /// <summary>Weathered wood.</summary>
    public static readonly Color Wood = Hex(0x674F37);

    /// <summary>Boards walked grey by feet and weather: pale enough that a man on them is read by his outline.</summary>
    public static readonly Color WoodWorn = Hex(0x968A76);

    /// <summary>Wood turned away.</summary>
    public static readonly Color WoodDark = Hex(0x443324);

    /// <summary>Wood under a roof.</summary>
    public static readonly Color WoodDeep = Hex(0x2A1F17);

    // ── Tile, plaster, stone ─────────────────────────────────────────────────────────────────────

    /// <summary>Roof tile with the moon on it.</summary>
    public static readonly Color TileLit = Hex(0x66707E);

    /// <summary>Roof tile.</summary>
    public static readonly Color Tile = Hex(0x444C59);

    /// <summary>Roof tile in its own shadow.</summary>
    public static readonly Color TileDark = Hex(0x2B313B);

    /// <summary>Plaster wall at night.</summary>
    public static readonly Color Plaster = Hex(0x6E675B);

    /// <summary>Plaster under the coping.</summary>
    public static readonly Color PlasterDark = Hex(0x4B453D);

    /// <summary>Stone turned to the light.</summary>
    public static readonly Color StoneLit = Hex(0x7F7A70);

    /// <summary>Stone.</summary>
    public static readonly Color Stone = Hex(0x5C574F);

    /// <summary>Stone turned away.</summary>
    public static readonly Color StoneDark = Hex(0x3C3833);

    // ── Straw ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Straw turned to the light.</summary>
    public static readonly Color StrawLit = Hex(0xB09155);

    /// <summary>Straw.</summary>
    public static readonly Color Straw = Hex(0x866B3D);

    /// <summary>Straw turned away.</summary>
    public static readonly Color StrawDark = Hex(0x574526);

    // ── Ground, green and water ──────────────────────────────────────────────────────────────────

    /// <summary>The yard's earth where the lanterns reach.</summary>
    public static readonly Color EarthLit = Hex(0x7A6850);

    /// <summary>The yard's earth.</summary>
    public static readonly Color Earth = Hex(0x5A4C3A);

    /// <summary>The yard's earth toward the edges of the night.</summary>
    public static readonly Color EarthDark = Hex(0x352C23);

    /// <summary>The field's dirt: pale enough for an ink contour to be read against it, and cool, so that ochre cloth stands off it.</summary>
    public static readonly Color Sand = Hex(0x7D7B77);

    /// <summary>
    /// The same dirt with water in it: brown and darker than the dry, as wet ground is, yet lighter than indigo
    /// cloth. The sky's grey lies in its puddles and along its ruts and not in the earth.
    /// </summary>
    public static readonly Color WetEarth = Hex(0x7A7064);

    /// <summary>The same dirt under the moon alone.</summary>
    public static readonly Color MoonEarth = Hex(0x747670);

    /// <summary>Fog over ground.</summary>
    public static readonly Color Fog = Hex(0xA6A8A6);

    /// <summary>Pine turned to the moon.</summary>
    public static readonly Color PineLit = Hex(0x51624C);

    /// <summary>Pine.</summary>
    public static readonly Color Pine = Hex(0x334436);

    /// <summary>Pine in its own shadow.</summary>
    public static readonly Color PineDark = Hex(0x1C2822);

    /// <summary>Still water with the sky in it.</summary>
    public static readonly Color WaterLit = Hex(0x6D8496);

    /// <summary>Water.</summary>
    public static readonly Color Water = Hex(0x33495C);

    /// <summary>Deep water.</summary>
    public static readonly Color WaterDark = Hex(0x1B2937);

    // ── Light ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A lit paper window or lantern: warm, and darker than the board's paper.</summary>
    public static readonly Color Lamp = Hex(0xD9A650);

    /// <summary>The heart of a flame.</summary>
    public static readonly Color Flame = Hex(0xF0CE84);

    /// <summary>The outside of a flame. Ochre and not red: the only red out here is blood.</summary>
    public static readonly Color Ember = Hex(0xB4692C);

    /// <summary>Steel with the light on it.</summary>
    public static readonly Color Steel = Hex(0xBDBBB4);

    /// <summary>The dark flat of a blade.</summary>
    public static readonly Color SteelDark = Hex(0x74767A);

    /// <summary>A pigment written the way the design canvas writes one.</summary>
    public static Color Hex(uint rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
}
