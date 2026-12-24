using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation;

/// <summary>A fight a party has left for: set up, and either not fought yet or not yet written into the books.</summary>
/// <remarks>
/// The pieces have to travel together: the fight's inputs, its seed and the call that <b>closes the books</b>.
/// Given separately, the arena could write a finished fight to the wrong expedition. A fight that was cut off by
/// the game closing is built here from the save, by the same lines as one the player has just sent men to, so
/// the two cannot come out of different inputs.
/// </remarks>
public sealed class RoadFight
{
    private readonly DojoState _dojo;
    private readonly EncounterOffer? _offer;
    private readonly BountyContract? _contract;
    private readonly List<RosterEntry> _party;

    private RoadFight(
        DojoState dojo,
        Departure departure,
        List<RosterEntry> party,
        EncounterOffer? offer,
        BountyContract? contract,
        BattleSetup setup)
    {
        _dojo = dojo;
        _party = party;
        _offer = offer;
        _contract = contract;
        Departure = departure;
        Setup = setup;
    }

    /// <summary>What goes into the save while the party is out.</summary>
    public Departure Departure { get; }

    /// <summary>The fight's inputs. The presses the save holds are in them.</summary>
    public BattleSetup Setup { get; }

    /// <summary>The fight's seed; the same day gives the same fight.</summary>
    public ulong Seed => Departure.Seed;

    /// <summary>
    /// The men who walked out of the gate, in the order they were ticked. Read against the roster after the books
    /// are closed, they make a man's line say what the fight did to him.
    /// </summary>
    public IReadOnlyList<WarriorId> Party => Departure.Party;

    /// <summary>
    /// Does the fee follow the crowd? Only the board's own work does: a bounty pays the sum it promised, and a bout
    /// of the last night pays nothing.
    /// </summary>
    public bool CrowdMovesFee => Departure.Kind == DepartureKind.Board;

    /// <summary>Is it a bout of the last night?</summary>
    public bool OfTheNight => Departure.Kind == DepartureKind.FinalRound;

    /// <summary>Sets the fight up. It runs nothing and changes nothing.</summary>
    /// <returns>
    /// <c>null</c> if this dojo has no such fight: the work is gone, or a man of the party is missing or cannot go.
    /// </returns>
    public static RoadFight? Of(DojoState dojo, Departure departure)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(departure);

        List<RosterEntry> party = [.. departure.Party.Select(dojo.Roster.Find).OfType<RosterEntry>()];
        if (party.Count == 0 || party.Distinct().Count() != departure.Party.Count)
        {
            return null;
        }

        ScriptedRetreat? pressed = departure.Presses.Count == 0 ? null : new ScriptedRetreat(departure.Presses);
        EncounterOffer? offer = null;
        BountyContract? contract = null;
        BattleSetup setup;

        try
        {
            switch (departure.Kind)
            {
                case DepartureKind.Board when dojo.Board.FirstOrDefault(o => o.Day == departure.Posted) is EncounterOffer posted:
                    offer = posted;
                    setup = Expedition.Prepare(dojo, posted, party, retreat: pressed, collectEvents: true);
                    break;

                case DepartureKind.Bounty when dojo.Bounty is BountyContract open && open.PostedDay == departure.Posted:
                    contract = open;
                    setup = Expedition.PrepareBounty(dojo, open, party, retreat: pressed, collectEvents: true);
                    break;

                case DepartureKind.FinalRound when dojo.Season.FinalRound == departure.Posted:
                    setup = FinalNight.Prepare(dojo, party, retreat: pressed, collectEvents: true);
                    break;

                default:
                    return null;
            }
        }
        catch (InvalidOperationException)
        {
            // The layer that sends men out refuses these ones: one of them is not fit to go.
            return null;
        }

        return new RoadFight(dojo, departure, party, offer, contract, setup);
    }

    /// <summary>Fights it to its end with nobody watching.</summary>
    public BattleResult Resolve(IFightRunner fighter)
    {
        ArgumentNullException.ThrowIfNull(fighter);
        return fighter.Fight(Setup, new SeededRandom(Seed));
    }

    /// <summary>Closes the books of the finished fight and returns the report of it.</summary>
    /// <param name="result">How the fight ended.</param>
    /// <param name="fighter">The resolver it was fought on, for the re-run of a fight that stalled.</param>
    public Homecoming Settle(BattleResult result, IFightRunner fighter)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(fighter);

        Homecoming told = Departure.Kind switch
        {
            DepartureKind.Bounty => Homecoming.Of(
                _dojo, new Expedition(fighter: fighter).SettleBounty(_dojo, _contract!, _party, Setup, result, Seed)),
            DepartureKind.FinalRound => Homecoming.Of(
                _dojo, new FinalNight(fighter: fighter).Settle(_dojo, Setup, result, Seed)),
            _ => Homecoming.Of(
                _dojo, new Expedition(fighter: fighter).Settle(_dojo, Setup, result, _offer, Seed)),
        };

        _dojo.ComeHome();
        return told;
    }
}
