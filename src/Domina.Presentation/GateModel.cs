using System.Globalization;
using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>One of the four things taking a man in decides.</summary>
/// <param name="Label">The card's own small label — "he eats from tonight".</param>
/// <param name="Figure">The figure it turns on, read at a glance.</param>
/// <param name="Line">What that figure means for the term.</param>
/// <param name="Grave">Whether it is a cost rather than a gain.</param>
public readonly record struct GateCard(string Label, string Figure, string Line, bool Grave);

/// <summary>The man in the gateway, as the sheet reads him.</summary>
/// <param name="Name">What he is called — the viewer's own name, put on a man.</param>
/// <param name="Line">His talent and what he brings with him.</param>
/// <param name="Cards">What taking him in costs, and buys.</param>
/// <param name="Refusal">Why he cannot be let in today; <c>null</c> when he can.</param>
public readonly record struct GateSheet(string Name, string Line, IReadOnlyList<GateCard> Cards, string? Refusal);

/// <summary>
/// A man standing in the gateway: what taking him in costs, and what it buys.
/// </summary>
/// <remarks>
/// <para>
/// The decision is a store decision before it is a fighting one — a fourth body is a fourth mouth, and
/// the design's sheet leads with the days the rice loses rather than with his worth (design canvas →
/// 9b). So the first card is the store, counted before and after him.
/// </para>
/// <para>
/// The four cards do not know the man came from the chat: they would be the same if he had walked up the road.
/// Whose name he carries is said apart (<see cref="FromTheChat"/>).
/// </para>
/// </remarks>
public static class GateModel
{
    /// <summary>Reads the gateway against the dojo as it stands today.</summary>
    /// <param name="dojo">The dojo he would be joining.</param>
    /// <param name="man">The man, as the market drew him.</param>
    public static GateSheet Describe(DojoState dojo, RecruitOffer man)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(man);

        Resources purse = dojo.Resources;
        Resources draw = dojo.DailyDraw();
        OneMoreMouth meal = dojo.FoodForOneMore();

        int mouths = Math.Max(1, dojo.Roster.Living.Count());
        int ricePer = Math.Max(1, draw.Food / mouths);
        int waterPer = Math.Max(1, draw.Water / mouths);

        int riceNow = draw.Food <= 0 ? 0 : purse.Food / draw.Food;
        int riceThen = purse.Food / Math.Max(1, draw.Food + ricePer);
        int waterThen = purse.Water / Math.Max(1, draw.Water + waterPer);

        List<GateCard> cards =
        [
            new GateCard(
                "he eats from tonight",
                $"rice {Figure(riceNow)} → {Words.Days(riceThen)}",
                $"He draws about {Figure(ricePer)} rice and {Figure(waterPer)} water a day, and the "
                + $"water then holds {Words.Days(waterThen)}."
                + (meal.Fed && meal.Buys > 0 ? $" Today the store is {Figure(meal.Buys)} rice short, and the purse buys it." : string.Empty),
                Grave: riceThen <= StripModel.Pressing),

            new GateCard(
                "he is worth, today",
                Worth(dojo, man),
                "Counted the way the cart counts a man: what he can do now, not what he might become.",
                Grave: false),

            new GateCard(
                "in six weeks, if he lives",
                dojo.Staff.Has(StaffRole.DrillMaster) ? "a full step or two" : "half a step, or one",
                dojo.Staff.Has(StaffRole.DrillMaster)
                    ? "The drill master is on the post, so what he learns at it counts for more."
                    : "There is no drill master on the post, so the yard trains at the bare rate.",
                Grave: !dojo.Staff.Has(StaffRole.DrillMaster)),

            new GateCard(
                "and if he dies",
                "his name goes on the stone",
                "He dies like anyone else in the yard, and the name he was given dies with him.",
                Grave: true),
        ];

        return new GateSheet(
            man.Name,
            $"{MarketModel.NameOf(MarketModel.BandOf(man.Talent))} talent · {Brings(man)}",
            cards,
            !dojo.HasRoomForAnother
                ? "The quarters are full: there is no mat for him."
                : meal.Fed
                    ? null
                    : NotFed(meal));
    }

    /// <summary>Whose name is on the man, and why he stands here.</summary>
    public static string FromTheChat(GateArrival arrival) => arrival switch
    {
        { OfTheGoal: true, Viewer: string giver } =>
            $"The chat filled its goal, and the goal sends an ordinary recruit. He goes by {giver}, who gave towards it.",
        { OfTheGoal: true } =>
            "The chat filled its goal, and the goal sends an ordinary recruit. He goes by his own name.",
        { Viewer: string viewer } =>
            $"{viewer} is watching. The game gave the name to a man and put him in the gateway; it did not put a badge on him.",
        _ => "A viewer's name was on him and was taken off. The man is the same man.",
    };

    /// <summary>Why he cannot be fed: what it takes, what is there, and what the gold would still buy.</summary>
    private static string NotFed(OneMoreMouth meal) =>
        $"With him the yard eats {Figure(meal.Needed)} rice today. The store holds {Figure(meal.Store)} and the purse can "
        + (meal.Affords == 0 ? "buy none." : $"buy only {Figure(meal.Affords)} more.");

    /// <summary>
    /// Where he would stand among the men the dojo has, by the score the cart ranks its candidates with.
    /// </summary>
    /// <remarks>Not his talent: that is what training makes of him later, and a dull man can be the best today.</remarks>
    private static string Worth(DojoState dojo, RecruitOffer man)
    {
        double his = MarketModel.Score(man.Stats);
        List<double> living = [.. dojo.Roster.Living.Select(e => MarketModel.Score(e.Warrior.BaseStats))];
        int better = living.Count(score => score > his);

        return living.Count == 0 ? "the only man you would have"
            : better == 0 ? "as good as your best"
            : better == living.Count ? "less than any man you have"
            : $"{Figure(better)} of your {Figure(living.Count)} are better";
    }

    /// <summary>What he walks in with: a trade he has learned, or nothing.</summary>
    private static string Brings(RecruitOffer man) => man.Class == WarriorClass.None
        ? "a robe and nothing else"
        : $"trained as a {man.Class.ToString().ToLowerInvariant()}";

    private static string Figure(int value) => value.ToString(CultureInfo.InvariantCulture);
}
