namespace Domina.Presentation;

/// <summary>One piece of a man as he is posed now: a limb, his trunk, the weapon in his hand.</summary>
/// <param name="From">The middle of its one end, on the field.</param>
/// <param name="To">The middle of its other end.</param>
/// <param name="Thick">How broad it is across that line.</param>
public readonly record struct BodyPiece(ScenePoint From, ScenePoint To, float Thick);

/// <summary>Which ground of the picture the men's bodies are drawn on, and whose.</summary>
/// <remarks>
/// <para>
/// The pieces of a man lie over each other: a sleeve on an arm, an arm before a chest. Added up one by one they
/// would count the same ground three times, so they are laid on a sheet of squares first and the squares are counted.
/// </para>
/// <para>
/// The sheet is kept from frame to frame and one man at a time is laid on it anew. Many places are asked about for one
/// man, one beside the other, so the squares round him are added up once (<see cref="Sum"/>) and each place is then
/// four looks.
/// </para>
/// </remarks>
public sealed class BodyCover
{
    /// <summary>The side of a square. A blade is about as broad.</summary>
    private const float Cell = 6f;

    private const int Across = 340;

    private const int Down = 200;

    /// <summary>Every square has one bit for each man.</summary>
    private readonly uint[] _men = new uint[Across * Down];

    /// <summary>The squares each man has his bit in, so that he can be taken off without going over the whole sheet.</summary>
    private readonly List<int>?[] _his = new List<int>?[32];

    /// <summary>The squares above and to the left of each corner: once for the other men, once for the man who asks.</summary>
    private readonly int[] _others = new int[(Across + 1) * (Down + 1)];

    private readonly int[] _own = new int[(Across + 1) * (Down + 1)];

    private int _left;
    private int _top;
    private int _right;
    private int _bottom;

    /// <summary>Lays one man's pieces on the sheet, in place of those he had there.</summary>
    /// <param name="man">His number on the sheet, 0 to 31.</param>
    /// <param name="body">His pieces; none to take him off.</param>
    public void Lay(int man, IReadOnlyList<BodyPiece> body)
    {
        ArgumentNullException.ThrowIfNull(body);

        uint bit = 1u << (man & 31);
        List<int> his = _his[man & 31] ??= new List<int>(1024);
        foreach (int square in his)
        {
            _men[square] &= ~bit;
        }

        his.Clear();
        for (int i = 0; i < body.Count; i++)
        {
            Lay(bit, body[i], his);
        }
    }

    /// <summary>Adds up the squares of a stretch of the field, for the places one man asks about.</summary>
    public void Sum(int man, float left, float top, float wide, float high)
    {
        uint own = 1u << (man & 31);
        (_left, _right) = (At(left, Across), At(left + wide, Across) + 1);
        (_top, _bottom) = (At(top, Down), At(top + high, Down) + 1);
        uint[] men = _men;
        int[] others = _others;
        int[] his = _own;
        const int Row = Across + 1;

        Array.Clear(others, (_top * Row) + _left, _right - _left + 1);
        Array.Clear(his, (_top * Row) + _left, _right - _left + 1);

        for (int y = _top; y < _bottom; y++)
        {
            int othersHere = 0;
            int ownHere = 0;
            int from = y * Across;
            int above = y * Row;
            int under = above + Row;
            others[under + _left] = 0;
            his[under + _left] = 0;

            for (int x = _left; x < _right; x++)
            {
                uint here = men[from + x];
                if (here != 0)
                {
                    ownHere += (here & own) != 0 ? 1 : 0;
                    othersHere += (here & ~own) != 0 ? 1 : 0;
                }

                others[under + x + 1] = others[above + x + 1] + othersHere;
                his[under + x + 1] = his[above + x + 1] + ownHere;
            }
        }
    }

    /// <summary>How much of a box lies over the others, and how much over the man himself.</summary>
    /// <remarks>Read off the last <see cref="Sum"/>: what is outside its stretch is not seen.</remarks>
    public (float Others, float Own) Under(float left, float top, float wide, float high)
    {
        int west = Math.Clamp(At(left, Across), _left, _right);
        int east = Math.Clamp(At(left + wide, Across) + 1, _left, _right);
        int north = Math.Clamp(At(top, Down), _top, _bottom) * (Across + 1);
        int south = Math.Clamp(At(top + high, Down) + 1, _top, _bottom) * (Across + 1);

        return (
            (_others[south + east] - _others[south + west] - _others[north + east] + _others[north + west]) * Cell * Cell,
            (_own[south + east] - _own[south + west] - _own[north + east] + _own[north + west]) * Cell * Cell);
    }

    private static int At(float along, int count) => Math.Clamp((int)MathF.Floor(along / Cell), 0, count - 1);

    private void Lay(uint man, in BodyPiece piece, List<int> his)
    {
        // Never thinner than a square, or a blade would fall between two rows of them.
        float half = MathF.Max(piece.Thick, Cell) / 2;
        float alongX = piece.To.X - piece.From.X;
        float alongY = piece.To.Y - piece.From.Y;
        float length = MathF.Max(MathF.Sqrt((alongX * alongX) + (alongY * alongY)), 0.01f);
        (alongX, alongY) = (alongX / length, alongY / length);

        // The corners of a piece that lies aslant stand out past the ends of its middle line by this much.
        float asideX = MathF.Abs(alongY) * half;
        float asideY = MathF.Abs(alongX) * half;
        int left = At(MathF.Min(piece.From.X, piece.To.X) - asideX, Across);
        int right = At(MathF.Max(piece.From.X, piece.To.X) + asideX, Across);
        int bottom = At(MathF.Max(piece.From.Y, piece.To.Y) + asideY, Down);

        for (int y = At(MathF.Min(piece.From.Y, piece.To.Y) - asideY, Down); y <= bottom; y++)
        {
            float fromX = ((left + 0.5f) * Cell) - piece.From.X;
            float fromY = ((y + 0.5f) * Cell) - piece.From.Y;
            float along = (fromX * alongX) + (fromY * alongY);
            float aside = (fromX * alongY) - (fromY * alongX);
            int square = (y * Across) + left;

            for (int x = left; x <= right; x++)
            {
                if (along >= 0 && along <= length && aside <= half && aside >= -half && (_men[square] & man) == 0)
                {
                    _men[square] |= man;
                    his.Add(square);
                }

                along += alongX * Cell;
                aside += alongY * Cell;
                square++;
            }
        }
    }
}
