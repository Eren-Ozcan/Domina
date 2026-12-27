using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>The readable band of talent.</summary>
/// <remarks>
/// Talent is not shown <b>as a number</b> on screen. A stat is what you have and is written with its
/// exact figure; talent is a <b>promise</b> — writing "1.23" makes it look like a measured stat and
/// turns the market into a spreadsheet. A band gives just enough information to decide.
/// </remarks>
public enum TalentBand
{
    /// <summary>Clearly below average.</summary>
    Dull,

    /// <summary>Around average.</summary>
    Fair,

    /// <summary>Above average.</summary>
    Promising,

    /// <summary>The market's top end.</summary>
    Rare,
}

/// <summary>A single row in the market — one candidate and today's verdict on him.</summary>
/// <param name="Index">
/// The candidate's place within <see cref="DojoState.Recruits"/>; the screen returns it when buying.
/// The name is not unique (the same name can appear on two candidates), so the identity is the index.
/// </param>
/// <param name="Name">The candidate's name.</param>
/// <param name="Stats">The visible stats — nothing is hidden in the bargaining.</param>
/// <param name="Band">The talent band.</param>
/// <param name="Price">The gold asked.</param>
/// <param name="Affordable">Is there enough gold in the treasury?</param>
/// <param name="Bought">Was he bought today? A bought candidate stays at the stall but is not sold.</param>
/// <param name="Score">The total stat score — the single number the rows are compared by.</param>
/// <param name="BetterInRoster">
/// <b>How many living</b> warriors on the roster are better than this candidate. If zero, he is
/// better than everyone you have today.
/// </param>
public readonly record struct MarketRow(
    int Index,
    string Name,
    WarriorStats Stats,
    TalentBand Band,
    int Price,
    bool Affordable,
    bool Bought,
    double Score,
    int BetterInRoster);

/// <summary>The numbers standing at the top of the market.</summary>
/// <param name="Gold">The gold in the treasury.</param>
/// <param name="Candidates">The number of candidates standing in the market today.</param>
/// <param name="Affordable">
/// How many men can be bought today with this purse and these beds, the cheapest first; those already bought do
/// not count.
/// </param>
/// <param name="Bought">The number of candidates bought today.</param>
/// <param name="DaysToRefresh">
/// In how many days the market refreshes; a full period if it refreshed today.
/// </param>
/// <param name="BestLivingScore">The score of the best living warrior on the roster; 0 if the roster is empty.</param>
/// <param name="Roster">The living warriors the dojo already houses.</param>
/// <param name="Capacity">
/// The beds it has. A stall full of candidates and a dojo with nowhere to put them is the commonest
/// reason a purchase is refused, so the screen has to be able to say so instead of dimming a button.
/// </param>
public readonly record struct MarketSummary(
    int Gold,
    int Candidates,
    int Affordable,
    int Bought,
    int DaysToRefresh,
    double BestLivingScore,
    int Roster = 0,
    int Capacity = 0)
{
    /// <summary>Is there a bed free?</summary>
    public bool HasRoom => Roster < Capacity;
}

/// <summary>
/// The model the market screen reads. It computes the comparison and the verdict; it does not draw.
/// </summary>
/// <remarks>
/// If the screen read <see cref="DojoState.Recruits"/> directly, two jobs would leak: where the
/// candidate stands <b>relative to the roster</b>, and how talent should be read. The first is the
/// market's real question ("is this man better than what I have"), the second is deliberately kept
/// vague.
/// </remarks>
public static class MarketModel
{
    /// <summary>Today's market, from cheapest to most expensive.</summary>
    /// <remarks>
    /// The order is by <b>price</b>, not by the treasury: affordability changes as gold is spent, and the
    /// order would shift with every purchase. The market stall must not be rearranged to fit the player's
    /// pocket — which candidate stands where should stay fixed all day.
    /// </remarks>
    public static IReadOnlyList<MarketRow> Describe(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        IReadOnlyList<RecruitOffer> stock = dojo.Recruits;
        List<double> living = [.. dojo.Roster.Living.Select(e => Score(e.Warrior.BaseStats))];

        return stock
            .Select((offer, index) => Describe(
                offer,
                index,
                dojo.Resources.Gold,
                living,
                dojo.HiredToday.Contains(index),
                dojo.HasRoomForAnother))
            .OrderBy(row => row.Price)
            .ThenBy(row => row.Index)
            .ToList();
    }

    /// <summary>A single candidate's row.</summary>
    /// <param name="offer">Pazardaki aday.</param>
    /// <param name="index">The candidate's place in the stock.</param>
    /// <param name="gold">The gold in the treasury.</param>
    /// <param name="livingScores">The scores of the living warriors on the roster.</param>
    /// <param name="bought">Was the candidate bought today?</param>
    /// <param name="room">Is there a bed free for him?</param>
    public static MarketRow Describe(
        RecruitOffer offer,
        int index,
        int gold,
        IReadOnlyCollection<double> livingScores,
        bool bought = false,
        bool room = true)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(livingScores);

        double score = Score(offer.Stats);

        return new MarketRow(
            Index: index,
            Name: offer.Name,
            Stats: offer.Stats,
            Band: BandOf(offer.Talent),
            Price: offer.Price,
            Affordable: offer.Price <= gold && room,
            Bought: bought,
            Score: score,
            BetterInRoster: livingScores.Count(s => s > score));
    }

    /// <summary>The numbers at the top of the market.</summary>
    public static MarketSummary Summarize(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        IReadOnlyList<RecruitOffer> stock = dojo.Recruits;
        List<double> living = [.. dojo.Roster.Living.Select(e => Score(e.Warrior.BaseStats))];

        return new MarketSummary(
            Gold: dojo.Resources.Gold,
            Candidates: stock.Count,
            Affordable: Buyable(
                stock.Where((_, i) => !dojo.HiredToday.Contains(i)).Select(offer => offer.Price),
                dojo.Resources.Gold,
                dojo.Capacity - living.Count),
            Bought: dojo.HiredToday.Count,
            DaysToRefresh: DaysToRefresh(dojo),
            BestLivingScore: living.Count == 0 ? 0 : living.Max(),
            Roster: living.Count,
            Capacity: dojo.Capacity);
    }

    /// <summary>The purse is spent from one man to the next: gold for any one of ten is not gold for ten.</summary>
    private static int Buyable(IEnumerable<int> prices, int gold, int beds)
    {
        int men = 0;
        foreach (int price in prices.Order())
        {
            if (men >= beds || price > gold)
            {
                break;
            }

            gold -= price;
            men++;
        }

        return men;
    }

    /// <summary>The days left until the market refreshes — today not included.</summary>
    /// <remarks>
    /// With the default setting the stall refreshes every day, so this number is 1; in a measurement
    /// setting (<see cref="MarketTuning.RefreshDays"/>) it can grow. It has to be written on screen: a
    /// player who does not know how many days the stall will stand passes over a list he does not like
    /// thinking "it changes tomorrow" and postpones the decision for nothing at a stall that is not moving.
    /// </remarks>
    public static int DaysToRefresh(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        int period = Math.Max(1, dojo.Market.Tuning.RefreshDays);
        return period - ((dojo.Day - 1) % period);
    }

    /// <summary>The total stat score the candidates are compared by.</summary>
    /// <remarks>
    /// The formula must be <b>the same</b> as <see cref="RecruitMarket"/>'s ceiling calculation: if the
    /// market is clipping a candidate because he hit the ceiling, why he cannot pass the roster's best
    /// should be readable on screen from the same number. Stamina is left out — the ceiling does not
    /// count it either.
    /// </remarks>
    public static double Score(WarriorStats stats) =>
        stats.MaxHealth
        + stats.Strength
        + stats.Accuracy
        + stats.Defense
        + stats.Evasion
        + stats.Speed
        + stats.Aggression;

    /// <summary>A candidate's stats against the best living man's, one line a stat.</summary>
    public static IReadOnlyList<StatAgainst> Against(WarriorStats his, WarriorStats? best)
    {
        return
        [
            Line(MarketStat.Health, MarketText.Health.ToString(), stats => stats.MaxHealth),
            Line(MarketStat.Aggression, MarketText.Aggression.ToString(), stats => stats.Aggression),
            Line(MarketStat.Defence, MarketText.Defence.ToString(), stats => stats.Defense),
            Line(MarketStat.Evasion, MarketText.Evasion.ToString(), stats => stats.Evasion),
            Line(MarketStat.Strength, MarketText.Strength.ToString(), stats => stats.Strength),
            Line(MarketStat.Accuracy, MarketText.Accuracy.ToString(), stats => stats.Accuracy),
            Line(MarketStat.Stamina, MarketText.Stamina.ToString(), stats => stats.MaxStamina),
            Line(MarketStat.Speed, MarketText.Speed.ToString(), stats => stats.Speed),
        ];

        StatAgainst Line(MarketStat stat, string name, Func<WarriorStats, double> read) =>
            new(stat, name, Whole(read(his)), best is WarriorStats other ? Whole(read(other)) : null);

        static int Whole(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }

    /// <summary>The living man the candidates are held against; <c>null</c> on an empty roster.</summary>
    public static RosterEntry? BestLiving(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        return dojo.Roster.Living.OrderByDescending(e => Score(e.Warrior.BaseStats)).FirstOrDefault();
    }

    /// <summary>A band's word on the sheets.</summary>
    public static string NameOf(TalentBand band) => (band switch
    {
        TalentBand.Dull => MarketText.Dull,
        TalentBand.Fair => MarketText.Ordinary,
        TalentBand.Promising => MarketText.Promising,
        _ => MarketText.Rare,
    }).ToString();

    /// <summary>The band a talent falls in.</summary>
    public static TalentBand BandOf(double talent) => talent switch
    {
        < 0.85 => TalentBand.Dull,
        < 1.05 => TalentBand.Fair,
        < 1.25 => TalentBand.Promising,
        _ => TalentBand.Rare,
    };
}

/// <summary>Which stat a line of the comparison is.</summary>
public enum MarketStat
{
    Health,
    Aggression,
    Defence,
    Evasion,
    Strength,
    Accuracy,
    Stamina,
    Speed,
}

/// <summary>One stat of the man on the cart, held against the same stat of the dojo's best man.</summary>
/// <param name="Stat">The stat.</param>
/// <param name="Name">Its word on the sheet.</param>
/// <param name="His">What the candidate has.</param>
/// <param name="Best">What the best man has; <c>null</c> when there is nobody to hold him against.</param>
/// <remarks>
/// The figures are the ones that are printed, already whole, and the difference is taken between those: a
/// table whose third column is not the first less the second is a table nobody trusts.
/// </remarks>
public readonly record struct StatAgainst(MarketStat Stat, string Name, int His, int? Best)
{
    /// <summary>How much better he is; below zero is worse.</summary>
    public int? Difference => His - Best;

    /// <summary>The difference as it is printed: "+4", "-12", "0".</summary>
    public string Told => Difference is not int by
        ? string.Empty
        : by.ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture);
}
