namespace Domina.Presentation;

/// <summary>
/// Which sheet is on top: the one the keys walk, and the only one Esc and the pad's back button close.
/// </summary>
/// <remarks>
/// <para>
/// Sheets open over sheets (settings over the pause stack, the terms over the board, a confirm over either),
/// and each question about the hand has the same answer: the last one laid down that is still there. Asking
/// every screen in turn is how a sheet gets forgotten, so they all sign in here instead.
/// </para>
/// <para>
/// The <b>ground</b> is what is left when every sheet is gone: the yard, the title, the field. It goes under
/// whatever is already open, because the yard is sometimes rebuilt behind an open sheet.
/// </para>
/// </remarks>
/// <typeparam name="T">What stands for a sheet; compared by reference.</typeparam>
public sealed class SheetPile<T>
    where T : class
{
    private readonly List<T> _sheets = [];

    /// <summary>The sheet the hand is on, or <c>null</c> when nothing is open at all.</summary>
    public T? Top => _sheets.Count == 0 ? null : _sheets[^1];

    /// <summary>Everything open, the ground first and the top last.</summary>
    public IReadOnlyList<T> All => _sheets;

    /// <summary>Lays a sheet on top, or slides the ground in under everything.</summary>
    public void Lay(T sheet, bool ground = false)
    {
        ArgumentNullException.ThrowIfNull(sheet);

        Lift(sheet);
        _sheets.Insert(ground ? 0 : _sheets.Count, sheet);
    }

    /// <summary>Takes a sheet away, from wherever in the pile it lies.</summary>
    public bool Lift(T sheet) => _sheets.Remove(sheet);
}
