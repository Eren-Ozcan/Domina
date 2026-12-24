namespace Domina.Presentation;

/// <summary>What tells one drawn face from the next, over and above hair, beard, band and scar.</summary>
/// <remarks>
/// It is read off <see cref="WarriorLook"/> and nothing else, so the face keeps every promise the look makes: the
/// same name gives the same face in every run, and a man given another name keeps the one he came with. The
/// look's finer dials (a hundredth of stature, a shade of the tint) cannot be seen on a face, so each is turned
/// into a feature that can.
/// </remarks>
/// <param name="Skin">The skin's tone, from the palest.</param>
/// <param name="Nose">The nose's shape: straight, hooked, snub or long.</param>
/// <param name="Brow">The brow: level, drawn down, arched or heavy.</param>
/// <param name="Eye">The eye: narrow, open or hooded.</param>
/// <param name="Jaw">The jaw: lean, square or heavy. It goes with his build.</param>
/// <param name="Hair">The colour of his hair: black, brown, or grey with the years.</param>
/// <param name="Lined">Has his face been out in the weather for a long time?</param>
public readonly record struct FaceArtTraits(int Skin, int Nose, int Brow, int Eye, int Jaw, int Hair, bool Lined)
{
    /// <summary>How many skin tones the drawing side must provide.</summary>
    public const int Skins = 4;

    /// <summary>How many hair colours the drawing side must provide.</summary>
    public const int Hairs = 3;

    /// <summary>The features of a man with this look.</summary>
    public static FaceArtTraits Of(WarriorLook look)
    {
        // The dials are steps of a hundredth, or two, from their least value (WarriorLook.Of).
        int height = Step(look.Height, 0.94f, 0.01f);
        int girth = Step(look.Girth, 0.86f, 0.02f);
        int head = Step(look.HeadSize, 0.92f, 0.02f);
        int shade = Step(look.Shade, -0.12f, 0.02f);

        return new FaceArtTraits(
            Skin: shade % Skins,
            Nose: height % 4,
            Brow: girth % 4,
            Eye: head % 3,
            Jaw: Math.Clamp(girth / 6, 0, 2),
            Hair: head == 8 ? 2 : head is 5 or 6 ? 1 : 0,
            Lined: head == 8 || height is >= 4 and < 8);
    }

    private static int Step(float value, float least, float step) =>
        Math.Max(0, (int)MathF.Round((value - least) / step));
}
