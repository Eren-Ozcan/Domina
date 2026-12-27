using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the market screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class MarketLines
{
    /// <summary>The line at the head of the page.</summary>
    public static string Summary(MarketSummary summary)
    {
        List<(string, object?)> holes =
        [
            ("candidates", summary.Candidates),
            ("affordable", summary.Affordable),
            ("roster", summary.Roster),
            ("capacity", summary.Capacity),
            ("days", summary.DaysToRefresh),
        ];
        if (summary.Bought <= 0)
        {
            return MarketText.Summary.With([.. holes]);
        }

        holes.Add(("bought", summary.Bought));
        return MarketText.SummaryWithBought.With([.. holes]);
    }

    /// <summary>The line under a candidate's bar. His name is the card's heading, so it is not repeated.</summary>
    /// <param name="row">The candidate.</param>
    /// <param name="purse">The gold in the treasury.</param>
    public static string Card(MarketRow row, int purse) =>
        row.Bought ? MarketText.CardBought.ToString()
        : (row.Price > purse ? MarketText.CardTooDear : OfferText.Gold).With(("n", row.Price));

    /// <summary>Where he would stand among the living.</summary>
    /// <param name="better">How many on the roster are better than him.</param>
    /// <param name="best">The best of them; <c>null</c> on an empty roster.</param>
    public static string Standing(int better, string? best) =>
        best is null ? MarketText.NobodyToCompare.ToString()
        : better == 0 ? MarketText.NobodyBetter.With(("best", best))
        : MarketText.SomeBetter.With(("n", better), ("best", best));

    /// <summary>Why a man cannot be bought; <c>null</c> when he can.</summary>
    /// <remarks>
    /// Two things keep a man on the cart and the row knows only that one of them does, so each is asked for by name:
    /// a purse that covers him said "-1132 gold missing" when the beds were full.
    /// </remarks>
    /// <param name="row">The candidate.</param>
    /// <param name="room">Is there a bed free for him?</param>
    /// <param name="purse">The gold in the treasury.</param>
    public static string? Refusal(MarketRow row, bool room, int purse) =>
        row.Bought ? MarketText.OnTheRoster.ToString()
        : !room ? MarketText.QuartersFull.ToString()
        : row.Price > purse ? MarketText.PurseShort.With(("missing", row.Price - purse))
        : null;

    /// <summary>The button that buys, a man or a building.</summary>
    public static string Buy(bool bought, int price) =>
        bought ? MarketText.Bought.ToString() : MarketText.BuyFor.With(("price", price));
}
