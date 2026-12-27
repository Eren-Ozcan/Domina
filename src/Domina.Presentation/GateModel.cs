using System.Globalization;
using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>One of the four things taking a man in decides.</summary>
/// <param name="Label">The card's own small label — "he eats from tonight".</param>
/// <param name="Heading">The same label in capitals, as the card is headed.</param>
/// <param name="Figure">The figure it turns on, read at a glance.</param>
/// <param name="Line">What that figure means for the term.</param>
/// <param name="Grave">Whether it is a cost rather than a gain.</param>
public readonly record struct GateCard(string Label, string Heading, string Figure, string Line, bool Grave);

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
                GateText.EatsTonight.ToString(),
                GateText.EatsTonightHead.ToString(),
                GateText.RiceRunway.With(("now", Figure(riceNow)), ("n", riceThen)),
                meal.Fed && meal.Buys > 0
                    ? GateText.DrawsAndShort.With(
                        ("rice", Figure(ricePer)), ("water", Figure(waterPer)), ("n", waterThen), ("short", meal.Buys))
                    : GateText.Draws.With(("rice", Figure(ricePer)), ("water", Figure(waterPer)), ("n", waterThen)),
                Grave: riceThen <= StripModel.Pressing),

            new GateCard(
                GateText.WorthToday.ToString(),
                GateText.WorthTodayHead.ToString(),
                Worth(dojo, man),
                GateText.Counted.ToString(),
                Grave: false),

            new GateCard(
                GateText.SixWeeks.ToString(),
                GateText.SixWeeksHead.ToString(),
                (dojo.Staff.Has(StaffRole.DrillMaster) ? GateText.FullStep : GateText.HalfStep).ToString(),
                (dojo.Staff.Has(StaffRole.DrillMaster) ? GateText.WithDrillMaster : GateText.NoDrillMaster).ToString(),
                Grave: !dojo.Staff.Has(StaffRole.DrillMaster)),

            new GateCard(
                GateText.IfHeDies.ToString(),
                GateText.IfHeDiesHead.ToString(),
                GateText.OnTheStone.ToString(),
                GateText.LikeAnyone.ToString(),
                Grave: true),
        ];

        return new GateSheet(
            man.Name,
            Brings(man).With(("band", MarketModel.NameOf(MarketModel.BandOf(man.Talent)))),
            cards,
            !dojo.HasRoomForAnother
                ? GateText.QuartersFull.ToString()
                : meal.Fed
                    ? null
                    : NotFed(meal));
    }

    /// <summary>Whose name is on the man, and why he stands here.</summary>
    public static string FromTheChat(GateArrival arrival) => arrival switch
    {
        { OfTheGoal: true, Viewer: string giver } => GateText.GoalGiver.With(("name", giver)),
        { OfTheGoal: true } => GateText.GoalOwnName.ToString(),
        { Viewer: string viewer } => GateText.Watching.With(("name", viewer)),
        _ => GateText.NameTakenOff.ToString(),
    };

    /// <summary>Why he cannot be fed: what it takes, what is there, and what the gold would still buy.</summary>
    private static string NotFed(OneMoreMouth meal) => meal.Affords == 0
        ? GateText.BuyNone.With(("needed", meal.Needed), ("store", meal.Store))
        : GateText.BuyOnly.With(("needed", meal.Needed), ("store", meal.Store), ("more", meal.Affords));

    /// <summary>
    /// Where he would stand among the men the dojo has, by the score the cart ranks its candidates with.
    /// </summary>
    /// <remarks>Not his talent: that is what training makes of him later, and a dull man can be the best today.</remarks>
    private static string Worth(DojoState dojo, RecruitOffer man)
    {
        double his = MarketModel.Score(man.Stats);
        List<double> living = [.. dojo.Roster.Living.Select(e => MarketModel.Score(e.Warrior.BaseStats))];
        int better = living.Count(score => score > his);

        return living.Count == 0 ? GateText.OnlyMan.ToString()
            : better == 0 ? GateText.AsGoodAsBest.ToString()
            : better == living.Count ? GateText.LessThanAny.ToString()
            : GateText.Better.With(("better", better), ("all", living.Count));
    }

    /// <summary>His talent beside what he walks in with: a trade he has learned, or nothing.</summary>
    private static Phrase Brings(RecruitOffer man) => man.Class switch
    {
        WarriorClass.Torite => GateText.Torite,
        WarriorClass.Dokushi => GateText.Dokushi,
        WarriorClass.Kyudo => GateText.Kyudo,
        _ => GateText.NoTrade,
    };

    private static string Figure(int value) => value.ToString(CultureInfo.InvariantCulture);
}
