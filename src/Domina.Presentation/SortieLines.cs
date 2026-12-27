using Domina.Core.Campaign;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the terms sheet that follow a rule: which one is said, and what fills it.
/// </summary>
public static class SortieLines
{
    /// <summary>What a man of the list would bring; empty for one who cannot go.</summary>
    public static string Power(PartyCandidate man) =>
        man.Fit ? SortieText.Power.With(("power", man.Score)) : string.Empty;

    /// <summary>How a man of the list stands.</summary>
    /// <param name="man">The man.</param>
    /// <param name="ticked">Is he going?</param>
    /// <param name="full">Is there no seat left for him?</param>
    public static string Stands(PartyCandidate man, bool ticked, bool full) =>
        !man.Fit ? SortieText.InInfirmary.With(("n", man.RecoveryDaysRemaining))
        : (ticked ? SortieText.IsGoing : full ? SortieText.SeatsAreFull : SortieText.FitForTheRoad).ToString();

    /// <summary>Why a man of the list cannot be ticked; empty when he can.</summary>
    /// <param name="man">The man.</param>
    /// <param name="full">Is there no seat left for him?</param>
    /// <param name="seats">The places on this road.</param>
    public static string Shut(PartyCandidate man, bool full, Seats seats) =>
        !man.Fit ? SortieText.HurtStaysHome.ToString()
        : full ? (seats.Exact ? SortieText.FullExactly : SortieText.FullAtMost).With(("n", seats.Most))
        : string.Empty;

    /// <summary>Why the ticked party cannot go.</summary>
    public static string Refusal(ExpeditionRefusal refusal, Seats seats) => refusal switch
    {
        ExpeditionRefusal.EmptyParty => SortieText.NobodyTicked.ToString(),
        ExpeditionRefusal.StaleOffer => SortieText.GoneFromBoard.ToString(),
        ExpeditionRefusal.WrongPartySize => seats.Rule,
        ExpeditionRefusal.Unfit => SortieText.OneUnfit.ToString(),
        _ => SortieText.OneUnknown.ToString(),
    };
}
