using Domina.Chat;
using Godot;

namespace Domina.Game;

/// <summary>
/// Says whether a viewer's name can be printed on this machine.
/// </summary>
/// <remarks>
/// The game's own fonts are cut down to the letters the screens use. A letter they lack is borrowed from the
/// system's fonts when one of those has it, and is an empty box when none does. A name may be in any alphabet
/// (<see cref="ViewerName.Fits"/>), so it is shaped the way a label would shape it and the boxes are counted.
/// </remarks>
public static class ChatLetters
{
    /// <summary>Does every letter of the name have a shape, in both of the faces a man's name is set in?</summary>
    public static bool Print(string name) =>
        name.All(char.IsAscii) || (Print(name, UiKit.Display) && Print(name, UiKit.BodyFace));

    private static bool Print(string name, Font? face)
    {
        Font font = face ?? ThemeDB.FallbackFont;
        TextServer shaper = TextServerManager.GetPrimaryInterface();
        Rid line = shaper.CreateShapedText();

        try
        {
            shaper.ShapedTextAddString(line, name, font.GetRids(), UiKit.BodySize);
            shaper.ShapedTextShape(line);
            return shaper.ShapedTextGetGlyphs(line).All(glyph => glyph["font_rid"].AsRid().IsValid);
        }
        finally
        {
            shaper.FreeRid(line);
        }
    }
}
