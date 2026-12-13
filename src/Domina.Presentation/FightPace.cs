namespace Domina.Presentation;

/// <summary>
/// What makes the watched fight move, and what makes it stand still.
/// </summary>
/// <remarks>
/// <para>
/// Real time is turned into the resolver's fixed steps here, so the same seed gives the same fight whatever
/// the frame rate is. <b>Standing still is only that no step is taken</b>: the resolver is not told, nothing
/// is written down about it, and the fraction of a step already gathered is kept, so the fight goes on from
/// the moment it stopped at. There is no way to make it run faster.
/// </para>
/// <para>
/// Two things stop it and they are not the same thing. The player's own pause is his, and only he ends it.
/// The question about the pull-out holds the fight while it stands and lets it go when it is answered; a
/// player who had paused before he asked is still paused when he lets it stand.
/// </para>
/// </remarks>
public sealed class FightPace
{
    /// <summary>
    /// The most steps one frame may take. After a long stall the rest is dropped, rather than the men being
    /// thrown across the field.
    /// </summary>
    private const int MostSteps = 20;

    private double _gathered;

    /// <summary>Has the player stopped the fight himself?</summary>
    public bool Paused { get; private set; }

    /// <summary>Is the question about the pull-out open?</summary>
    public bool Asking { get; private set; }

    /// <summary>Has the fight ended? Nothing stops it after that, because nothing is running.</summary>
    public bool Over { get; private set; }

    /// <summary>Is no step being taken?</summary>
    public bool StandsStill => !Over && (Paused || Asking);

    /// <summary>The player's key: stopped goes on, running stops. While the question is open it does nothing.</summary>
    public void Toggle()
    {
        if (!Asking && !Over)
        {
            Paused = !Paused;
        }
    }

    /// <summary>The question about the pull-out has been put.</summary>
    public void Ask() => Asking = !Over;

    /// <summary>The question was put down again: the fight is as it was before it was asked.</summary>
    public void LetItStand() => Asking = false;

    /// <summary>
    /// The order was given. A pause ends with it, because an order that is not seen carried out reads as one
    /// that was not heard.
    /// </summary>
    public void Ordered()
    {
        Asking = false;
        Paused = false;
    }

    /// <summary>Gives the fight the steps a frame is worth.</summary>
    /// <param name="seconds">The frame's own length.</param>
    /// <param name="tick">The length of one step.</param>
    /// <param name="step">Takes one step; <c>false</c> when the fight ended with it.</param>
    public void Advance(double seconds, double tick, Func<bool> step)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tick);

        if (Over || StandsStill)
        {
            return;
        }

        _gathered += seconds;

        for (int left = MostSteps; _gathered >= tick && left > 0; left--)
        {
            _gathered -= tick;

            if (!step())
            {
                Over = true;
                Paused = false;
                Asking = false;
                return;
            }
        }

        if (_gathered > tick * 4)
        {
            _gathered = 0;
        }
    }
}
