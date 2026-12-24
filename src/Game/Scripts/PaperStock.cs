using Godot;

namespace Domina.Game;

/// <summary>
/// What the paper is made of: long mulberry fibres in an uneven sheet, laid over any colour of paper.
/// </summary>
/// <remarks>
/// The tile is made once, in code, when the first sheet is drawn. It carries no colour of its own: dark
/// strands and pale ones, each only as strong as its alpha, so one tile serves the ground sheet, the slips
/// on it, the indigo of an act and the ink of the night.
/// </remarks>
public static class PaperStock
{
    private const int Side = 512;

    /// <summary>How many places the one sheet is cut at.</summary>
    private const int Pieces = 5;

    private static readonly ImageTexture?[] Cuts = new ImageTexture?[Pieces];

    private static byte[]? _pulp;

    /// <summary>The fibres, tiled, begun at one of a few places in the sheet.</summary>
    public static Texture2D Piece(int which)
    {
        int cut = Math.Abs(which) % Pieces;
        return Cuts[cut] ??= From(_pulp ??= Make(), cut * 211, cut * 97);
    }

    private static ImageTexture From(byte[] pulp, int across, int down)
    {
        byte[] moved = new byte[pulp.Length];
        for (int y = 0; y < Side; y++)
        {
            for (int x = 0; x < Side; x++)
            {
                Array.Copy(pulp, Index(x + across, y + down) * 4, moved, Index(x, y) * 4, 4);
            }
        }

        return ImageTexture.CreateFromImage(Image.CreateFromData(Side, Side, false, Image.Format.Rgba8, moved));
    }

    private static byte[] Make()
    {
        float[] sheet = new float[Side * Side];
        uint state = 0x2F6E2B1;

        float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) / 16777216f;
        }

        // The pulp never lies evenly: two sizes of cloud, joined at the tile's edges.
        Cloud(sheet, 8, 0.18f, Next);
        Cloud(sheet, 32, 0.13f, Next);
        Cloud(sheet, 128, 0.12f, Next);

        for (int strand = 0; strand < 620; strand++)
        {
            float x = Next() * Side;
            float y = Next() * Side;
            float turn = Next() * MathF.Tau;
            float bend = (Next() - 0.5f) * 0.10f;
            float weight = Next() < 0.62f ? -(0.18f + (Next() * 0.55f)) : 0.30f + (Next() * 0.55f);
            int length = 14 + (int)(Next() * Next() * 110);

            for (int step = 0; step < length; step++)
            {
                turn += bend;
                x += MathF.Cos(turn);
                y += MathF.Sin(turn);
                float thin = MathF.Sin(MathF.PI * (step + 1) / (length + 1));
                Splat(sheet, x, y, weight * thin);
            }
        }

        byte[] pixels = new byte[Side * Side * 4];
        for (int i = 0; i < sheet.Length; i++)
        {
            float value = Math.Clamp(sheet[i], -1, 1);
            bool dark = value < 0;
            pixels[i * 4] = dark ? (byte)62 : (byte)255;
            pixels[(i * 4) + 1] = dark ? (byte)43 : (byte)248;
            pixels[(i * 4) + 2] = dark ? (byte)24 : (byte)230;
            pixels[(i * 4) + 3] = (byte)(Math.Abs(value) * 255);
        }

        return pixels;
    }

    private static void Splat(float[] sheet, float x, float y, float weight)
    {
        int left = (int)MathF.Floor(x);
        int top = (int)MathF.Floor(y);
        float across = x - left;
        float down = y - top;
        sheet[Index(left, top)] += weight * (1 - across) * (1 - down);
        sheet[Index(left + 1, top)] += weight * across * (1 - down);
        sheet[Index(left, top + 1)] += weight * (1 - across) * down;
        sheet[Index(left + 1, top + 1)] += weight * across * down;
    }

    private static int Index(int x, int y) => ((y & (Side - 1)) * Side) + (x & (Side - 1));

    private static void Cloud(float[] sheet, int cells, float weight, Func<float> next)
    {
        float[] field = new float[cells * cells];
        for (int i = 0; i < field.Length; i++)
        {
            field[i] = (next() * 2) - 1;
        }

        float scale = cells / (float)Side;
        for (int y = 0; y < Side; y++)
        {
            float down = y * scale;
            int top = (int)down;
            float v = down - top;
            v = v * v * (3 - (2 * v));
            int below = (top + 1) % cells;

            for (int x = 0; x < Side; x++)
            {
                float across = x * scale;
                int left = (int)across;
                float u = across - left;
                u = u * u * (3 - (2 * u));
                int right = (left + 1) % cells;
                float upper = Mathf.Lerp(field[(top * cells) + left], field[(top * cells) + right], u);
                float lower = Mathf.Lerp(field[(below * cells) + left], field[(below * cells) + right], u);
                sheet[(y * Side) + x] += Mathf.Lerp(upper, lower, v) * weight;
            }
        }
    }
}
