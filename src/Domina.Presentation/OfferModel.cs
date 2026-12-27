using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>The day's offer — as the screen reads it.</summary>
/// <remarks>
/// The enemy roster is <b>not</b> here. The offer object carries it (so the fight is built with the
/// same roster) but the screen must not see it: per GDD §10 only the band and a rough description are
/// readable before going in. The model never carrying the roster also makes it impossible for the
/// screen to print it by accident.
/// </remarks>
/// <param name="Day">The day the offer is valid for.</param>
/// <param name="Threat">The readable threat band.</param>
/// <param name="Sighting">The rough description ("three kappa", say).</param>
/// <param name="RequiredPartySize">The party size imposed; <c>null</c> if there is none.</param>
/// <param name="MaxPartySize">The maximum warriors who can go on the expedition.</param>
/// <param name="PromisedReward">
/// The gold paid if it is won — readable before going in, the standing job's lost fee already taken off.
/// </param>
/// <param name="AgeDays">Days since it was posted; 0 for a fresh posting.</param>
/// <param name="FullReward">
/// What the same job paid on the day it was posted — so the screen can show what the waiting cost.
/// </param>
/// <param name="Field">The ground it is fought on (docs/GDD.md §4: the contract says it before the men go).</param>
public readonly record struct OfferCard(
    int Day,
    ThreatBand Threat,
    string Sighting,
    int? RequiredPartySize,
    int MaxPartySize,
    int PromisedReward,
    int DaysLeft = 1,
    bool IsRaid = false,
    int AgeDays = 0,
    int FullReward = 0,
    FieldFeature Field = FieldFeature.Open)
{
    /// <summary>Is this the last day it can be taken?</summary>
    public bool LastDay => DaysLeft <= 1;

    /// <summary>Has this job been standing since an earlier day?</summary>
    /// <remarks>
    /// A standing job pays a reduced fee (docs/GDD.md §10), and the screen has to say so — otherwise
    /// the player reads a smaller number with no reason attached to it.
    /// </remarks>
    public bool IsStanding => AgeDays > 0;

    /// <summary>How long the job stands and, when it has stood since an earlier day, that its fee has fallen.</summary>
    public string Stands => IsStanding
        ? $"{StandingWords} · {(LastDay ? OfferText.LastDay.ToString() : Days)}"
        : LastDay ? OfferText.LastDayToTake.ToString() : Days;

    /// <summary>The days it can still be taken; today is one of them.</summary>
    private string Days => DaysLeft == 2
        ? OfferText.TodayAndTomorrow.ToString()
        : OfferText.DaysCountingToday.With(("n", DaysLeft));

    /// <summary>The rule in the board's own words (docs/GDD.md §10).</summary>
    private string StandingWords =>
        (PromisedReward < FullReward ? OfferText.StandingForLess : OfferText.Standing).ToString();

    /// <summary>What it pays and how it stands, in the one line a row on the board has for it.</summary>
    public string Row => $"{OfferText.Gold.With(("n", PromisedReward))} · "
        + (IsStanding || IsRaid ? Stands : OfferText.PostedToday.ToString())
        + (Words.Ground(Field) is string ground ? $" · {ground}" : string.Empty);

    /// <summary>The clause about its fee, for the sheet's chalk line.</summary>
    public string Clause => IsRaid
        ? string.Empty
        : IsStanding
            ? OfferText.OldFee.With(("day", Day), ("gold", FullReward))
            : OfferText.FullFee.ToString();
}

/// <summary>One posting the player can pick on the board.</summary>
/// <param name="Card">The posting as the screen reads it; its <see cref="OfferCard.Day"/> is what picking it returns.</param>
/// <param name="Chosen">Is it the one the terms below are printed for?</param>
public readonly record struct PostingRow(OfferCard Card, bool Chosen);

/// <summary>
/// Which of the standing postings the player is looking at.
/// </summary>
/// <remarks>
/// <para>
/// Everything the board says and does about a job goes through the posting this gives back: the terms, the
/// hut's reading, the verdict, the men, the fight and its books. A screen that asked the dojo for "the offer"
/// in one of those places would print one job and send the party on another.
/// </para>
/// <para>
/// A choice lasts for the day it was made on. Each morning leads with its own fresh posting, because a job is
/// at its best price on the day it is posted (docs/GDD.md §10).
/// </para>
/// </remarks>
public sealed class BoardChoice
{
    private int _posted;
    private int _madeOn;

    /// <summary>Picks the job posted on this day.</summary>
    public void Pick(DojoState dojo, int posted)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        _posted = posted;
        _madeOn = dojo.Day;
    }

    /// <summary>The posting picked, or the newest; <c>null</c> when nothing stands on the board.</summary>
    public EncounterOffer? Of(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        EncounterOffer? picked = _madeOn == dojo.Day
            ? dojo.Board.FirstOrDefault(offer => offer.Day == _posted)
            : null;

        return picked ?? (dojo.Board.Count > 0 ? dojo.Board[0] : null);
    }
}

/// <summary>One line of the diviner's reading of the day's offer.</summary>
/// <param name="Name">The enemy's name, as the core has it: his face is drawn from it.</param>
/// <param name="Weapon">The weapon in his hand, as the core has it: its drawing is found by it.</param>
/// <param name="Stats">
/// The numbers behind him — <c>null</c> when the hut stands empty. It is the one place the screen is
/// allowed to see the enemy roster, and only because the dojo paid for the right to see it.
/// </param>
public readonly record struct EnemyLine(string Name, string Weapon, string? Stats);

/// <summary>How one of the three parties reads on the screen.</summary>
/// <param name="Patron">The party itself; the screen's command returns it.</param>
/// <param name="Name">Display name.</param>
/// <param name="Tier">The tier it stands at.</param>
/// <param name="Effect">One line saying what that tier is worth today.</param>
/// <param name="GiftPrice">What a gift would cost.</param>
/// <param name="CanGift">Is there gold enough for one?</param>
public readonly record struct PatronCard(
    Patron Patron,
    string Name,
    StandingTier Tier,
    string Effect,
    int GiftPrice,
    bool CanGift);

/// <summary>The contract on the board — as the screen reads it.</summary>
/// <param name="TargetName">
/// The target's name as the core has it; a contract is written against a single named creature. A screen prints it
/// through <see cref="Names.Enemy"/>.
/// </param>
/// <param name="Patron">
/// The party that issued the contract, as the core has it. A screen prints it through <see cref="Names.Patron"/>.
/// </param>
/// <param name="Threat">The readable threat band.</param>
/// <param name="Reward">The gold promised.</param>
/// <param name="DaysLeft">The days left, the last day included.</param>
/// <param name="HonorReward">The honour the party earns if the head is brought in.</param>
/// <param name="BrokenHonorPenalty">The honour <b>the roster</b> loses if the promise is not kept.</param>
/// <param name="Accepted">Has the promise been given?</param>
public readonly record struct BountyCard(
    string TargetName,
    string Patron,
    ThreatBand Threat,
    int Reward,
    int DaysLeft,
    double HonorReward,
    double BrokenHonorPenalty,
    bool Accepted);

/// <summary>The row of a candidate who can be sent on the expedition.</summary>
/// <param name="Id">The warrior's identity; the screen's command returns it.</param>
/// <param name="Name">Display name.</param>
/// <param name="Fit">Can he be sent today?</param>
/// <param name="RecoveryDaysRemaining">The days left in the infirmary.</param>
/// <param name="Score">The total stat score — from the <b>effective</b> stats, disabilities included.</param>
/// <param name="Face">The name his face is drawn from (<see cref="WarriorLook.FaceOf"/>).</param>
public readonly record struct PartyCandidate(
    WarriorId Id,
    string Name,
    bool Fit,
    int RecoveryDaysRemaining,
    double Score,
    string? Face = null);

/// <summary>The verdict on going on an expedition with the selected party.</summary>
/// <param name="Refusal">The reason for the refusal; <c>null</c> if it can be sent.</param>
/// <param name="Size">The number of warriors selected.</param>
public readonly record struct PartyVerdict(ExpeditionRefusal? Refusal, int Size)
{
    /// <summary>Can the party be sent today?</summary>
    public bool CanSend => Refusal is null;
}

/// <summary>The places on a road.</summary>
/// <param name="Most">The most men it takes.</param>
/// <param name="Exact">Does it take that many and no fewer?</param>
public readonly record struct Seats(int Most, bool Exact)
{
    /// <summary>Is there a place left for one more?</summary>
    public bool Full(int taken) => taken >= Most;

    /// <summary>The rule in words, for the line that refuses a party of the wrong size.</summary>
    public string Rule => (Exact ? OfferText.TakesExactly : OfferText.TakesAtMost).With(("n", Most));

    /// <summary>How the seats stand, for the line beside the act.</summary>
    public string Taken(int taken) => Full(taken)
        ? OfferText.SeatsFull.ToString()
        : OfferText.SeatsTaken.With(("taken", taken), ("most", Most));
}

/// <summary>
/// The model the day's offer screen reads. It decides what is shown and <b>knowing in advance that the
/// expedition will be refused</b>; it does not draw.
/// </summary>
/// <remarks>
/// <see cref="Expedition.Send"/> throws on an unfit party; the player should learn this from a dimmed
/// button, not from an exception. The verdict is read from <see cref="Expedition.Refuse"/> itself — if
/// the screen wrote a second set of rules the two sides would drift apart and the button would start
/// blocking an expedition that could be sent.
/// </remarks>
public static class OfferModel
{
    /// <summary>
    /// The whole board, newest first.
    /// </summary>
    /// <remarks>
    /// The timed queue of docs/GDD.md §10. A job stands for a few days and then goes, so the card
    /// carries the days it has left; the screen dims the last day rather than letting a posting vanish
    /// without warning. Under a raid the board is the raid alone — he is at the gate, and there is
    /// nothing else to read.
    /// </remarks>
    public static IReadOnlyList<OfferCard> DescribeBoard(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        return [.. dojo.Board.Select(offer => Describe(dojo, offer))];
    }

    /// <summary>
    /// The rows the player picks a job from — none when there is nothing to pick between.
    /// </summary>
    /// <remarks>
    /// A single posting is the board: a list of one above its own terms would say the same thing twice, and
    /// under a raid it would look like a choice.
    /// </remarks>
    public static IReadOnlyList<PostingRow> Rows(DojoState dojo, EncounterOffer? chosen)
    {
        IReadOnlyList<OfferCard> board = DescribeBoard(dojo);

        return board.Count < 2 ? [] : [.. board.Select(card => new PostingRow(card, card.Day == chosen?.Day))];
    }

    /// <summary>One posting as the screen reads it.</summary>
    public static OfferCard Describe(DojoState dojo, EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(offer);

        return new OfferCard(
            Day: offer.Day,
            Threat: offer.Threat,
            Sighting: Words.Sighting(offer),
            RequiredPartySize: offer.RequiredPartySize,
            MaxPartySize: EncounterOffer.MaxPartySize,
            PromisedReward: dojo.PromisedRewardFor(offer),
            DaysLeft: Math.Max(0, dojo.ExpiryOf(offer) - dojo.Day + 1),
            IsRaid: dojo.UnderRaid,
            AgeDays: Math.Max(0, dojo.Day - offer.Day),
            FullReward: dojo.Quartermaster.PromisedReward(new BattleSetup([], offer.Enemies)),
            Field: offer.Field);
    }

    /// <summary>
    /// What the hut read, as one sentence for the board: "The hut reads the road: 2 Kabukimono (Tetsubo) and
    /// Duelist (Katana)."
    /// </summary>
    /// <remarks>
    /// A line and a half for every man pushed the postings off the top of the board. Men alike are counted
    /// together, and the numbers wait on the sheet the men are chosen on.
    /// </remarks>
    public static string Road(IReadOnlyList<EnemyLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        List<string> men =
        [
            .. lines.GroupBy(line => (line.Name, line.Weapon)).Select(alike =>
                Armed(Names.Enemy(alike.Key.Name), Names.Weapon(alike.Key.Weapon), alike.Count())),
        ];

        if (men.Count == 0)
        {
            return string.Empty;
        }

        string told = men[0];
        for (int at = 1; at < men.Count; at++)
        {
            told = at < men.Count - 1
                ? OfferText.Next.With(("first", told), ("next", men[at]))
                : OfferText.Last.With(("first", told), ("last", men[at]));
        }

        return OfferText.HutReads.With(("men", told));
    }

    private static string Armed(string man, string weapon, int many) => many > 1
        ? OfferText.ArmedAlike.With(("n", many), ("man", man), ("weapon", weapon))
        : OfferText.Armed.With(("man", man), ("weapon", weapon));

    /// <summary>
    /// What the diviner's hut says about one posting on the board — empty when there is no hut.
    /// </summary>
    /// <remarks>
    /// This is the one exception to the rule in <see cref="OfferCard"/>'s remarks, and it is the whole
    /// of the diviner's post: the screen sees the roster only as far as the dojo has bought the right
    /// to see it (docs/GDD.md §10). The board prints who they are (<see cref="Road"/>) and the terms sheet each
    /// man's numbers beside his figure. The stats are rendered here rather than on the screen so that what
    /// each depth reveals is decided in one tested place.
    /// </remarks>
    public static IReadOnlyList<EnemyLine> ReadOffer(DojoState dojo, EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(offer);

        OfferReading reading = dojo.ReadingOf(offer);
        if (!reading.Any)
        {
            return [];
        }

        List<EnemyLine> lines = [];
        foreach (EnemyReading line in reading.Enemies)
        {
            lines.Add(new EnemyLine(
                line.Name,
                line.Weapon,
                line.Stats is WarriorStats stats
                    ? OfferText.Stats.With(
                        ("health", stats.MaxHealth),
                        ("strength", stats.Strength),
                        ("accuracy", stats.Accuracy),
                        ("defence", stats.Defense),
                        ("evasion", stats.Evasion))
                    : null));
        }

        return lines;
    }

    /// <summary>
    /// The three parties as the day screen reads them.
    /// </summary>
    /// <remarks>
    /// The <b>effect</b> is rendered here rather than on the screen, so that what a tier buys is said
    /// in one tested place: the three axes are deliberately different, and a screen that printed the
    /// same sentence for all three would hide the only thing that makes them a choice.
    /// </remarks>
    public static IReadOnlyList<PatronCard> Patrons(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        Standing standing = dojo.Standing;
        int price = standing.Tuning.GiftPrice;
        bool afford = dojo.Resources.Gold >= price;

        return
        [
            new(
                Patron.Clerk,
                OfferText.Clerk.ToString(),
                standing.TierOf(Patron.Clerk),
                OfferText.ClerkPays.With(("by", standing.ClerkReward)),
                price,
                afford),
            new(
                Patron.Guild,
                OfferText.Guild.ToString(),
                standing.TierOf(Patron.Guild),
                OfferText.GuildAsks.With(("by", standing.GuildPrice)),
                price,
                afford),
            new(
                Patron.Temple,
                OfferText.Temple.ToString(),
                standing.TierOf(Patron.Temple),
                OfferText.TempleAsks.With(("by", standing.TempleCharmPrice)),
                price,
                afford),
        ];
    }

    /// <summary>The tier's name on screen.</summary>
    public static string TierName(StandingTier tier) => (tier switch
    {
        StandingTier.Hostile => OfferText.Hostile,
        StandingTier.Cold => OfferText.Cold,
        StandingTier.Pleased => OfferText.Pleased,
        StandingTier.Loyal => OfferText.Loyal,
        _ => OfferText.Neutral,
    }).ToString();

    /// <summary>The card if there is a contract on the board today, otherwise <c>null</c>.</summary>
    public static BountyCard? DescribeBounty(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        if (dojo.Bounty is not BountyContract contract)
        {
            return null;
        }

        return new BountyCard(
            TargetName: contract.Target.Name,
            Patron: contract.Patron,
            Threat: contract.Threat,
            Reward: contract.Reward,
            DaysLeft: contract.DaysLeft(dojo.Day),
            HonorReward: contract.HonorReward,
            BrokenHonorPenalty: contract.BrokenHonorPenalty,
            Accepted: dojo.AcceptedBountyDay == contract.PostedDay);
    }

    /// <summary>Those who can be sent on the expedition first, then those in the infirmary.</summary>
    /// <remarks>
    /// The dead are never listed: they stay as records on the roster screen, they are not options here.
    /// Those in the infirmary are <b>visible but not selectable</b> — "there is nobody" and "everyone is
    /// in bed" must not be the same screen.
    /// </remarks>
    public static IReadOnlyList<PartyCandidate> Candidates(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        return dojo.Roster.Living
            .Select(entry => new PartyCandidate(
                entry.Id,
                entry.Name,
                entry.IsFitForCampaign,
                entry.RecoveryDaysRemaining,
                MarketModel.Score(entry.Warrior.EffectiveStats),
                WarriorLook.FaceOf(entry.Warrior)))
            .OrderByDescending(c => c.Fit)
            .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>How many this road takes.</summary>
    /// <remarks>
    /// Each road is asked for its own number, a contract's included (<see cref="BountyContract.AsOffer"/>).
    /// Read off the wrong posting, the sheet would shut men out of a road that has room for them.
    /// </remarks>
    public static Seats SeatsFor(EncounterOffer road)
    {
        ArgumentNullException.ThrowIfNull(road);

        return new Seats(road.RequiredPartySize ?? EncounterOffer.MaxPartySize, road.RequiredPartySize is not null);
    }

    /// <summary>
    /// The men of a remembered choice who can still be sent, and no more of them than there are seats.
    /// </summary>
    /// <remarks>The choice is remembered between two roads, and the second one may take fewer.</remarks>
    public static IReadOnlyList<WarriorId> Seated(DojoState dojo, IReadOnlyList<WarriorId> chosen, Seats seats)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(chosen);

        HashSet<WarriorId> fit = [.. Candidates(dojo).Where(man => man.Fit).Select(man => man.Id)];
        return [.. chosen.Where(fit.Contains).Take(seats.Most)];
    }

    /// <summary>Can the selected party be sent against the contract?</summary>
    /// <remarks>
    /// A contract can be entered <b>without accepting it</b> (see
    /// <see cref="Expedition.SendToBounty"/>), so the verdict looks at the day rather than the promise:
    /// an expired contract cannot be sent against.
    /// </remarks>
    public static PartyVerdict JudgeBounty(
        DojoState dojo,
        BountyContract contract,
        IReadOnlyList<WarriorId> party)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(party);

        return contract.IsOpenOn(dojo.Day)
            ? Judge(dojo, contract.AsOffer(dojo.Day), party)
            : new PartyVerdict(ExpeditionRefusal.StaleOffer, party.Count);
    }

    /// <summary>Turns the selected ids into roster entries — the form the expedition layer wants.</summary>
    /// <remarks>An id not on the roster is not silently dropped, the verdict refuses it.</remarks>
    public static IReadOnlyList<RosterEntry> Party(DojoState dojo, IReadOnlyList<WarriorId> party)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(party);

        return [.. party.Select(dojo.Roster.Find).OfType<RosterEntry>()];
    }

    /// <summary>Can the selected party be sent against this posting?</summary>
    public static PartyVerdict Judge(
        DojoState dojo,
        EncounterOffer offer,
        IReadOnlyList<WarriorId> party)
    {
        ArgumentNullException.ThrowIfNull(party);

        // If a missing id dropped off the list the party would look smaller and the verdict would write
        // the wrong reason; the count is read from the selection, and the roster entry as far as it can be found.
        List<RosterEntry> entries = [.. Party(dojo, party)];
        if (entries.Count != party.Count)
        {
            return new PartyVerdict(ExpeditionRefusal.NotInRoster, party.Count);
        }

        return new PartyVerdict(Expedition.Refuse(dojo, offer, entries), party.Count);
    }
}
