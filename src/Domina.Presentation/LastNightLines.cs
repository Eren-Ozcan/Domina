using Domina.Core.Campaign;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the last night's screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class LastNightLines
{
    /// <summary>The bout that is next, and under it what the night asks for it.</summary>
    public static string Bout(FinalNightCard card)
    {
        (string, object?) round = ("round", card.Round);
        (string, object?) rounds = ("rounds", card.Rounds);
        (string, object?) sighting = ("sighting", card.Sighting);

        return card.Last
            ? SeasonText.LastBout.With(round, rounds, sighting)
            : SeasonText.Bout.With(round, rounds, sighting, ("most", card.MaxPartySize));
    }

    /// <summary>The headline: the school, and who stands against it.</summary>
    public static string Against(string school, FinalNightCard card) => card.Last
        ? SeasonText.AgainstHim.With(("school", school))
        : SeasonText.Against.With(("school", school), ("sighting", card.Sighting));

    /// <summary>What the night is fought for.</summary>
    /// <param name="last">Is this the last bout of it?</param>
    public static string Stake(bool last) => (last ? SeasonText.LastStake : SeasonText.Stake).ToString();

    /// <summary>The line on a man's card: whether he goes, and what is left of him.</summary>
    /// <param name="man">The man.</param>
    /// <param name="going">Is he picked for this bout?</param>
    /// <param name="full">Are the seats taken by others?</param>
    public static string Man(NightCandidate man, bool going, bool full)
    {
        if (!man.CanStand)
        {
            return SeasonText.CannotBeCarried.ToString();
        }

        (string, object?) stands = ("stands", going ? SeasonText.Going : full ? SeasonText.NoSeat : SeasonText.CanStand);
        return man.WoundDays > 0
            ? SeasonText.ManHurt.With(stands, ("share", man.HealthShare * 100))
            : SeasonText.ManWhole.With(stands);
    }

    /// <summary>What stands beside the button: how many go, or why they cannot.</summary>
    public static string Verdict(NightVerdict verdict) => verdict.Refusal is FinalRefusal refusal
        ? (refusal switch
        {
            FinalRefusal.EmptyParty => SeasonText.NobodySelected,
            FinalRefusal.WrongPartySize => SeasonText.TooMany,
            FinalRefusal.Unfit => SeasonText.OneUnfit,
            FinalRefusal.NightNotOpen => SeasonText.NightNotOpen,
            _ => SeasonText.OneNotOnRoster,
        }).ToString()
        : SeasonText.TakeTheField.With(("n", verdict.Size));
}
