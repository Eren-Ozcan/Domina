using Domina.Core.Campaign;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the day screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class DayLines
{
    /// <summary>How the yard stands, under the three parties.</summary>
    public static string Yard(RosterSummary men) => DayText.Yard.With(
        ("living", men.Living),
        ("beds", men.Beds),
        ("band", RosterLines.Band(RosterModel.Band(men.Morale))),
        ("sake", men.Sake));

    /// <summary>The threat as the board words it.</summary>
    /// <remarks>The terms sheet has another sentence for the worst of them (<see cref="SortieModel.ThreatName"/>).</remarks>
    public static string Threat(ThreatBand threat) => threat is ThreatBand.Faint or ThreatBand.Rising or ThreatBand.Heavy
        ? SortieModel.ThreatName(threat)
        : DayText.Deadly.ToString();

    /// <summary>What a job pays, and what it paid when it was posted if it has stood since.</summary>
    public static string Reward(OfferCard offer) => offer.IsStanding
        ? DayText.RewardFallen.With(("now", offer.PromisedReward), ("full", offer.FullReward))
        : OfferText.Gold.With(("n", offer.PromisedReward));

    /// <summary>How many men a job takes.</summary>
    public static string Party(OfferCard offer) => offer.RequiredPartySize is int size
        ? DayText.PartyExactly.With(("n", size))
        : DayText.PartyAtMost.With(("n", offer.MaxPartySize));

    /// <summary>Who the contract is on, and whose it is until the promise is given.</summary>
    public static string Contract(BountyCard bounty) => bounty.Accepted
        ? DayText.Promised.With(("name", Names.Enemy(bounty.TargetName)))
        : DayText.Wanted.With(
            ("name", Names.Enemy(bounty.TargetName)), ("patron", Names.Patron(bounty.Patron)));

    /// <summary>How long the contract can still be kept.</summary>
    public static string Time(BountyCard bounty) =>
        bounty.DaysLeft <= 1 ? OfferText.LastDay.ToString() : Words.Days(bounty.DaysLeft);

    /// <summary>What a broken promise costs the roster, or would once it is given.</summary>
    public static string Broken(BountyCard bounty) =>
        (bounty.Accepted ? DayText.RosterLoses : DayText.RosterWouldLose).With(("honour", bounty.BrokenHonorPenalty));

    /// <summary>What is said when the promise is given.</summary>
    /// <param name="target">The core's name of the wanted man.</param>
    /// <param name="lastDay">The last day the head can be brought in.</param>
    public static string Promised(string target, int lastDay) =>
        DayText.PromiseNoted.With(("name", Names.Enemy(target)), ("day", lastDay));

    /// <summary>How one of the three parties stands, and what that is worth.</summary>
    public static string Patron(PatronCard card) =>
        DayText.PatronStands.With(("tier", OfferModel.TierName(card.Tier)), ("effect", card.Effect));
}
