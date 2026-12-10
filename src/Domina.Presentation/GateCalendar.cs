namespace Domina.Presentation;

/// <summary>
/// Says on which day a viewer may come to the gate.
/// </summary>
/// <remarks>
/// It is not in the save, so the count starts on the day the term is opened: loading a term again can put a
/// viewer off and can never bring one early.
/// </remarks>
public sealed class GateCalendar
{
    /// <summary>
    /// The least days between two viewers at the gate. The design does not set it; once a week is a first answer.
    /// </summary>
    public const int DaysBetween = 7;

    private int _since;
    private int _asked;

    /// <summary>A term is open, on this day.</summary>
    public void Open(int day)
    {
        _since = day;
        _asked = day;
    }

    /// <summary>
    /// May the chat be asked for somebody? A day on which nobody was there to come is asked once and not again.
    /// </summary>
    /// <param name="day">Today.</param>
    /// <param name="freeBed">Is there a bed for him?</param>
    /// <param name="standing">Is somebody standing in the gateway already?</param>
    public bool Asks(int day, bool freeBed, bool standing)
    {
        if (standing || !freeBed || day == _asked || day - _since < DaysBetween)
        {
            return false;
        }

        _asked = day;
        return true;
    }

    /// <summary>Somebody came.</summary>
    public void Came(int day) => _since = day;
}
