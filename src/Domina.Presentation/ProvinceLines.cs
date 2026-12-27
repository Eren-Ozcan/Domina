using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the province screen that follow a rule: which one is said, and what fills it.
/// </summary>
public static class ProvinceLines
{
    /// <summary>One of the three parties and how it stands towards the dojo.</summary>
    public static string Party(Patron who, StandingTier tier)
    {
        Phrase party = who switch
        {
            Patron.Clerk => ProvinceText.Clerk,
            Patron.Guild => ProvinceText.Guild,
            _ => ProvinceText.Temple,
        };

        return ProvinceText.PartyStands.With(("party", party), ("tier", OfferModel.TierName(tier)));
    }

    /// <summary>What a party has the say over.</summary>
    public static string Holds(Patron who) => (who switch
    {
        Patron.Clerk => ProvinceText.ClerkHolds,
        Patron.Guild => ProvinceText.GuildHolds,
        _ => ProvinceText.TempleHolds,
    }).ToString();

    /// <summary>What the heads taken so far open.</summary>
    public static string Gate(int taken, int wanted) =>
        (taken >= wanted ? ProvinceText.GateOpen : ProvinceText.GateShut).ToString();

    /// <summary>How long a store lasts at what a day takes off it.</summary>
    public static string Lasts(int stock, int draw) =>
        draw <= 0 ? ProvinceText.NothingDrawn.ToString() : Words.Days(stock / draw);

    /// <summary>When the rival moves next, or that he has come.</summary>
    public static string Rival(ProvinceBoard board) =>
        board.UnderRaid ? ProvinceText.RivalAtTheGate.ToString() : Words.When(board.DaysToMove);
}
