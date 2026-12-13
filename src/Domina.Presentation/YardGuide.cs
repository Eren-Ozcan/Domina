namespace Domina.Presentation;

/// <summary>
/// The guide to the yard: the three slips that open a term, and the names that stay up over every place in it.
/// </summary>
/// <remarks>
/// <para>
/// It belongs to the player and not to a term, so it is kept with the settings. It is on for his first term and
/// goes off by itself when that term ends, won or lost. He can skip it before then, and turn it back on in the
/// settings whenever he likes.
/// </para>
/// <para>
/// Off, nothing introduces itself and a place says its name only under the cursor, or when the keys or the pad
/// are on it.
/// </para>
/// </remarks>
public sealed class YardGuide
{
    /// <summary>Is the guide on: do the names stay up, and does a new term open with the three slips?</summary>
    public bool On { get; private set; } = true;

    /// <summary>Has the player seen a term to its end?</summary>
    public bool FirstTermOver { get; private set; }

    /// <summary>
    /// Is the way out of the guide shown in the yard itself? Not to a player who turned the guide back on after
    /// his first term: he asked for the names, and nothing takes them away from him again.
    /// </summary>
    public bool OffersToSkip => On && !FirstTermOver;

    /// <summary>The player does not want it.</summary>
    public void Skip() => On = false;

    /// <summary>The switch in the settings.</summary>
    public void Toggle() => On = !On;

    /// <summary>
    /// A term has come to its end. The first one takes the guide with it; a term given up is not an end.
    /// </summary>
    /// <returns><c>true</c> if this was the first and there is something to write down.</returns>
    public bool TermEnded()
    {
        if (FirstTermOver)
        {
            return false;
        }

        FirstTermOver = true;
        On = false;
        return true;
    }

    /// <summary>Puts back what was written down.</summary>
    public void Restore(bool on, bool firstTermOver)
    {
        On = on;
        FirstTermOver = firstTermOver;
    }
}
