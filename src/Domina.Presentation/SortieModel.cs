using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>One line of the terms: a label, what it says, and whether it is a cost.</summary>
/// <param name="Label">The term's own name — "gold", "the day", "the way back".</param>
/// <param name="Value">What it says today.</param>
/// <param name="Grave">A cost or a risk rather than a gain; the sheet prints it in the darker ink.</param>
public readonly record struct SortieTerm(string Label, string Value, bool Grave = false);

/// <summary>
/// The terms of going out, read once before the gate opens.
/// </summary>
/// <param name="Heading">What the job is.</param>
/// <param name="Line">The road, in a sentence.</param>
/// <param name="Pays">What winning it is worth.</param>
/// <param name="Costs">What taking it costs, and what it risks.</param>
/// <param name="Party">The men chosen, in the order they were picked off the roster.</param>
/// <param name="Enemies">
/// What the hut read off the road. Empty when the dojo has no diviner — which is not the same as an
/// empty road, and the sheet has to say so.
/// </param>
/// <param name="Read">Was the road read at all?</param>
/// <param name="Threat">The readable threat band, for the colour the sheet prints the road in.</param>
/// <param name="Unread">What stands in the enemies' place when the road was not read.</param>
public readonly record struct SortieSheet(
    string Heading,
    string Line,
    IReadOnlyList<SortieTerm> Pays,
    IReadOnlyList<SortieTerm> Costs,
    IReadOnlyList<RosterRow> Party,
    IReadOnlyList<EnemyLine> Enemies,
    bool Read,
    ThreatBand Threat,
    string Unread);

/// <summary>
/// The sheet the player reads before sending men out.
/// </summary>
/// <remarks>
/// <para>
/// The day's board already prints the offer's terms, but they are read there in the middle of every
/// other decision the morning carries, and the party is chosen in a list of names. The moment of
/// sending is the one place the whole bargain has to be in front of the player at once: what it pays,
/// what it costs, who is going and what is on the road — with the men and the road standing facing
/// each other rather than written in two paragraphs.
/// </para>
/// <para>
/// The reference game puts the same thing on one page and calls it the terms of the bout
/// (docs/REFERENCE-DOMINA-UI.md). What is taken from it is the <b>layout</b> — the bargain above, the
/// two sides facing below, the two answers at the foot — and not its widgets.
/// </para>
/// <para>
/// It decides nothing. Whether the party may go is
/// <see cref="OfferModel.Judge(DojoState, EncounterOffer, IReadOnlyList{WarriorId})"/>'s to say, and it has already
/// said so by the time this sheet opens; nothing here may refuse a party the expedition layer accepts.
/// </para>
/// </remarks>
public static class SortieModel
{
    /// <summary>The terms of one posting on the board, with these men going.</summary>
    public static SortieSheet Describe(DojoState dojo, EncounterOffer posting, IReadOnlyList<WarriorId> party)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(party);

        OfferCard offer = OfferModel.Describe(dojo, posting);
        IReadOnlyList<EnemyLine> read = OfferModel.ReadOffer(dojo, posting);

        List<SortieTerm> pays = [new SortieTerm(SortieText.Gold.ToString(), $"{offer.PromisedReward}")];

        // Short, because this column stands beside the longest line on the sheet: a sentence here pushed the
        // paper off the edge of the window when the letters are large.
        if (offer.IsStanding)
        {
            pays.Add(new SortieTerm(
                SortieText.StandingJob.ToString(),
                SortieText.ItWas.With(("gold", offer.FullReward)),
                Grave: true));
        }

        List<SortieTerm> costs =
            Costs(dojo, party.Count, offer.RequiredPartySize, offer.MaxPartySize, offer.LastDay);

        // The ground is part of what is agreed to, so it is said before the men are sent (docs/GDD.md §4).
        if (Words.Ground(offer.Field) is string ground)
        {
            costs.Insert(1, new SortieTerm(
                SortieText.Ground.ToString(),
                SortieText.GroundDoes.With(("ground", ground), ("does", Words.GroundClause(offer.Field)))));
        }

        return new SortieSheet(
            Heading: (offer.IsRaid ? SortieText.ComingToTheGate : SortieText.RoadOut).ToString(),
            Line: SortieText.Road.With(("sighting", offer.Sighting), ("threat", Threat(offer.Threat))),
            Pays: pays,
            Costs: costs,
            Party: Men(dojo, party),
            Enemies: read,
            Read: read.Count > 0,
            Threat: offer.Threat,
            Unread: SortieText.RoadUnread.ToString());
    }

    /// <summary>The terms of a promise already given — the head the dojo is bound to bring in.</summary>
    public static SortieSheet Describe(DojoState dojo, BountyCard bounty, IReadOnlyList<WarriorId> party)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(party);

        List<SortieTerm> pays =
        [
            new SortieTerm(SortieText.Gold.ToString(), $"{bounty.Reward}"),
            new SortieTerm(
                SortieText.Honour.ToString(), SortieText.HonourToParty.With(("honour", bounty.HonorReward))),
            new SortieTerm(
                SortieText.Party.ToString(),
                SortieText.PatronWatches.With(("patron", Names.Patron(bounty.Patron)))),
        ];

        List<SortieTerm> costs =
        [
            .. Costs(dojo, party.Count, null, EncounterOffer.MaxPartySize, bounty.DaysLeft <= 1),
            new SortieTerm(
                SortieText.Promise.ToString(),
                SortieText.Broken.With(("honour", bounty.BrokenHonorPenalty)),
                Grave: true),
        ];

        return new SortieSheet(
            Heading: SortieText.HeadOf.With(("name", Names.Enemy(bounty.TargetName))),
            Line: SortieText.RoadToHead.With(
                ("name", Names.Enemy(bounty.TargetName)), ("threat", Threat(bounty.Threat))),
            Pays: pays,
            Costs: costs,
            Party: Men(dojo, party),
            Enemies: [],
            Read: false,
            Threat: bounty.Threat,
            Unread: SortieText.HeadUnread.ToString());
    }

    /// <summary>The words a threat band is read in. The band is never printed as a number.</summary>
    public static string ThreatName(ThreatBand threat) => Threat(threat).ToString();

    private static Phrase Threat(ThreatBand threat) => threat switch
    {
        ThreatBand.Faint => SortieText.Faint,
        ThreatBand.Rising => SortieText.Rising,
        ThreatBand.Heavy => SortieText.Heavy,
        _ => SortieText.Deadly,
    };

    /// <summary>
    /// What going out takes, whatever the job is.
    /// </summary>
    /// <remarks>
    /// The day's draw is read off <see cref="DojoState.DailyDraw"/>, the same arithmetic the morning
    /// charges, so the sheet cannot promise a cheaper day than the one the books will take.
    /// </remarks>
    private static List<SortieTerm> Costs(
        DojoState dojo,
        int going,
        int? required,
        int most,
        bool lastDay)
    {
        Resources draw = dojo.DailyDraw();

        return
        [
            new SortieTerm(SortieText.Day.ToString(), OneDay(draw), Grave: true),
            new SortieTerm(
                SortieText.Party.ToString(),
                required is int size
                    ? SortieText.GoingExactly.With(("going", going), ("size", size))
                    : SortieText.GoingAtMost.With(("going", going), ("most", most))),
            new SortieTerm(SortieText.WayBack.ToString(), SortieText.AfterFirstBlood.ToString()),
            new SortieTerm(
                SortieText.Offer.ToString(),
                (lastDay ? SortieText.LastDay : SortieText.StillThere).ToString(),
                Grave: lastDay),
        ];
    }

    /// <summary>The chosen men as the roster describes them, so the sheet prints one man one way.</summary>
    private static List<RosterRow> Men(DojoState dojo, IReadOnlyList<WarriorId> party)
    {
        Dictionary<WarriorId, RosterRow> rows = RosterModel.Describe(dojo).ToDictionary(row => row.Id);

        return [.. party.Where(rows.ContainsKey).Select(id => rows[id])];
    }

    /// <summary>What a day out takes: the day itself, and what it draws off the store.</summary>
    public static string OneDay(Resources draw) => SortieText.OneDay.With(("draw", DrawText(draw)));

    private static string DrawText(Resources draw)
    {
        List<string> parts = [];

        if (draw.Gold > 0)
        {
            parts.Add(SortieText.DrawGold.With(("n", draw.Gold)));
        }

        if (draw.Food > 0)
        {
            parts.Add(SortieText.DrawFood.With(("n", draw.Food)));
        }

        if (draw.Water > 0)
        {
            parts.Add(SortieText.DrawWater.With(("n", draw.Water)));
        }

        return parts.Count == 0
            ? SortieText.NoDraw.ToString()
            : parts.Aggregate((first, next) => SortieText.DrawNext.With(("first", first), ("next", next)));
    }
}
