namespace Domina.Presentation;

/// <summary>
/// The guide: what a new player is told and when, and the names that stay up over every place in the yard.
/// </summary>
/// <remarks>
/// <para>
/// It belongs to the player and not to a term, so it is kept with the settings. It is on for his first term and
/// goes off by itself when that term ends, won or lost. He can skip it before then, and turn it back on in the
/// settings whenever he likes.
/// </para>
/// <para>
/// Each <see cref="GuideMoment"/> is told once, on the day it first matters, and what has been told is written
/// down with the rest. A term given up halfway does not have it told again in the next one.
/// </para>
/// <para>
/// Off, nothing introduces itself and a place says its name only under the cursor, or when the keys or the pad
/// are on it.
/// </para>
/// </remarks>
public sealed class YardGuide
{
    /// <summary>The slips over the yard on the first morning, in the order they speak.</summary>
    private static readonly GuideMoment[] AllOpening =
        [GuideMoment.Term, GuideMoment.Board, GuideMoment.Rack, GuideMoment.Post];

    /// <summary>What is laid at the edge of the yard; when two are due the first here goes first.</summary>
    private static readonly GuideMoment[] AtTheYardsEdge =
        [GuideMoment.Hour, GuideMoment.Rival, GuideMoment.Week];

    private readonly HashSet<GuideMoment> _told = [];

    /// <summary>Is the guide on: do the names stay up, and is a new player told things?</summary>
    public bool On { get; private set; } = true;

    /// <summary>Has the player seen a term to its end?</summary>
    public bool FirstTermOver { get; private set; }

    /// <summary>
    /// Is the way out of the guide shown in the yard itself? Not to a player who turned the guide back on after
    /// his first term: he asked for the names, and nothing takes them away from him again.
    /// </summary>
    public bool OffersToSkip => On && !FirstTermOver;

    /// <summary>What has been told, in the order the moments are listed in.</summary>
    public IReadOnlyList<GuideMoment> Told => [.. _told.Order()];

    /// <summary>
    /// The term as it stands; <c>null</c> while none is open, and then nothing is told. A scene that shows a
    /// fight or a sheet on its own never sets it.
    /// </summary>
    public GuideDay? Today { get; set; }

    /// <summary>
    /// The slips that open a term, in order, and none when it is not its first morning.
    /// </summary>
    /// <remarks>
    /// A player whose first term is over and who turned the guide back on has asked for the yard to be introduced:
    /// he gets the three places of it, at every term, and nothing else.
    /// </remarks>
    public IReadOnlyList<GuideMoment> Opening => !On || Today is not { Day: 1 }
        ? []
        : FirstTermOver
            ? [.. AllOpening.Where(moment => moment != GuideMoment.Term)]
            : [.. AllOpening.Where(moment => !_told.Contains(moment))];

    /// <summary>
    /// What is due at the edge of the yard; <c>null</c> for nothing. Nothing is while the opening still speaks.
    /// </summary>
    public GuideMoment? Due => Opening.Count > 0
        ? null
        : AtTheYardsEdge.Where(IsDue).Select(moment => (GuideMoment?)moment).FirstOrDefault();

    /// <summary>Is this the time to tell it, and has it not been told?</summary>
    public bool IsDue(GuideMoment moment) =>
        On && !FirstTermOver && !_told.Contains(moment) && Today is GuideDay today && moment switch
        {
            GuideMoment.Term or GuideMoment.Board or GuideMoment.Rack or GuideMoment.Post or GuideMoment.Hour =>
                today.Day == 1,
            GuideMoment.Job => today.Battles == 0 && today.WorkIsPosted,
            GuideMoment.Fight => today.Battles == 0,
            GuideMoment.Return => today.Battles == 1 && today.AnyoneLives,
            GuideMoment.Week => today.WeekPresses,
            _ => today.RivalHasMoved && today.Day <= GuideDay.FirstDays,
        };

    /// <summary>It has been said.</summary>
    /// <returns><c>true</c> if it had not been, and there is something to write down.</returns>
    public bool Tell(GuideMoment moment) => _told.Add(moment);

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
    /// <param name="told">The moments by name; a name that is not one is passed over.</param>
    public void Restore(bool on, bool firstTermOver, IEnumerable<string>? told = null)
    {
        On = on;
        FirstTermOver = firstTermOver;
        _told.Clear();

        foreach (string name in told ?? [])
        {
            if (Array.Find(Enum.GetNames<GuideMoment>(), one => one == name) is string known)
            {
                _told.Add(Enum.Parse<GuideMoment>(known));
            }
        }
    }
}
