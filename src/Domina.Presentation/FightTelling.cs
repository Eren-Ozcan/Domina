namespace Domina.Presentation;

/// <summary>
/// The few lines standing on the screen while a fight runs: what is kept, what is folded, what goes first.
/// </summary>
/// <remarks>
/// Blows come several a second and each used to be a line of its own, so the four lines on screen were four
/// times the same sentence and a death was gone before it was read. A man's blows are counted in one line
/// now, and when the lines run out it is the blows that make room, not the dead.
/// </remarks>
/// <param name="room">How many lines there is room for.</param>
public sealed class FightTelling(int room)
{
    private readonly List<(FightLine Line, int Times)> _lines = [];

    /// <summary>The lines as they are printed, oldest first.</summary>
    public IReadOnlyList<FightLine> Lines =>
        [.. _lines.Select(one => one.Line.Fold is FightFold fold && one.Times > 1
            ? one.Line with { Text = $"{fold.Before}{one.Times}{fold.After}" }
            : one.Line)];

    /// <summary>Tells one more thing.</summary>
    public void Tell(FightLine line)
    {
        // Counted into the line already there, unless something that matters has been told since: a blow
        // struck after a death belongs under it.
        for (int i = _lines.Count - 1; line.Fold is FightFold fold && i >= 0; i--)
        {
            if (_lines[i].Line.Fold is not FightFold told)
            {
                break;
            }

            if (told == fold)
            {
                _lines[i] = (_lines[i].Line, _lines[i].Times + 1);
                return;
            }
        }

        _lines.Add((line, 1));

        if (_lines.Count > room)
        {
            int blow = _lines.FindIndex(one => one.Line.Fold is not null);
            _lines.RemoveAt(blow < 0 || blow == _lines.Count - 1 ? 0 : blow);
        }
    }
}
