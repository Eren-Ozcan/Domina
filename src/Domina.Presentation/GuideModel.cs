using Domina.Core.Campaign;
using Domina.Core.Dojo;

namespace Domina.Presentation;

/// <summary>The things a new player is told, one at a time, each when it first matters to him.</summary>
/// <remarks>Their names are what is written in the settings file, so a name is not changed once it has gone out.</remarks>
public enum GuideMoment
{
    /// <summary>The first morning: what the term asks for.</summary>
    Term,

    /// <summary>The first morning: the board.</summary>
    Board,

    /// <summary>The first morning: the rack.</summary>
    Rack,

    /// <summary>The first morning: the post.</summary>
    Post,

    /// <summary>When the opening has spoken: the hour, which stands still until he lets it run.</summary>
    Hour,

    /// <summary>The first time he reads the board: what the threat measures and what going costs.</summary>
    Job,

    /// <summary>His first fight: the one order, its key and its price.</summary>
    Fight,

    /// <summary>The first men home: the hut, and what everybody eats.</summary>
    Return,

    /// <summary>The first week that is about to close with no fight in it.</summary>
    Week,

    /// <summary>The morning after Kurogane's first move.</summary>
    Rival,
}

/// <summary>What the guide has to know of a term to say something, and to say it with the term's own figures.</summary>
/// <param name="Day">Today.</param>
/// <param name="Battles">The fights fought so far.</param>
/// <param name="WorkIsPosted">Is there a job on the board?</param>
/// <param name="AnyoneLives">Is a man left?</param>
/// <param name="WeekPresses">
/// Does the week close within <see cref="Near"/> days with no fight in it and somebody fit to send?
/// </param>
/// <param name="RivalHasMoved">Has Kurogane made his first move?</param>
/// <param name="Season">The figures the term runs on.</param>
/// <param name="Province">The figures he moves by.</param>
public readonly record struct GuideDay(
    int Day,
    int Battles,
    bool WorkIsPosted,
    bool AnyoneLives,
    bool WeekPresses,
    bool RivalHasMoved,
    SeasonTuning Season,
    ProvinceTuning Province)
{
    /// <summary>
    /// Kurogane's first move falls inside these days. Later than that the guide does not bring him up: the term
    /// was under way before it could.
    /// </summary>
    public const int FirstDays = 14;

    /// <summary>How near the close of a week has to be before it is spoken of.</summary>
    private const int Near = 3;

    /// <summary>Reads it off the dojo.</summary>
    public static GuideDay Of(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        SeasonBanner season = SeasonModel.Describe(dojo);
        ProvinceTuning province = dojo.Province.Tuning;

        return new GuideDay(
            dojo.Day,
            dojo.Season.Battles,
            WorkIsPosted: dojo.Board.Count > 0,
            AnyoneLives: dojo.Roster.Living.Any(),
            WeekPresses: season.AtRisk && season.DaysToTick <= Near,

            // His first move is due on the day the term opens with, or later by one push. Every move after it
            // is set a whole round on, which is past both.
            RivalHasMoved: dojo.Province.NextMoveDay > province.MoveEveryDays + province.PushBackDays,
            dojo.Season.Tuning,
            province);
    }
}

/// <summary>What the guide says, in one or two short sentences a moment.</summary>
/// <remarks>
/// The figures come from the term's own tuning and the keys from the player's own hands, so neither can be
/// left behind by a change.
/// </remarks>
public static class GuideWords
{
    /// <summary>What stands at the corner of a slip of the guide, where a notice has its hour.</summary>
    public const string Mark = "the guide";

    /// <summary>The head of the slip.</summary>
    public static string Title(GuideMoment moment) => moment switch
    {
        GuideMoment.Term => "the term",
        GuideMoment.Board => "the board",
        GuideMoment.Rack => "the rack",
        GuideMoment.Post => "the post",
        GuideMoment.Hour => "The hour",
        GuideMoment.Job => "The first job",
        GuideMoment.Fight => "The only order",
        GuideMoment.Return => "After a fight",
        GuideMoment.Week => "The week",
        _ => "Kurogane",
    };

    /// <summary>What it says.</summary>
    /// <param name="today">The term it is said in.</param>
    /// <param name="key">
    /// The key or button that does what is spoken of, as it is named now: the one that stops the world for
    /// <see cref="GuideMoment.Hour"/>, the one that takes what the hand is on for <see cref="GuideMoment.Fight"/>.
    /// </param>
    public static string Line(GuideMoment moment, GuideDay today, string key = "") => moment switch
    {
        GuideMoment.Term =>
            $"You have {Words.Days(today.Season.Days)}. Bring in {Words.Count(today.Season.BountyGate, "head")} from the "
            + $"contracts on the board, and the term ends in one night of {Words.Count(today.Season.FinalRounds, "bout")}, "
            + "each to be won. With fewer heads, the term is lost.",
        GuideMoment.Board => "Work is posted here each morning. Nothing else in this yard earns you anything.",
        GuideMoment.Rack => "What a man carries is most of what he is worth on a road.",
        GuideMoment.Post => "A day given to the post is a day not earning. It is also how a man stops dying.",
        GuideMoment.Hour =>
            $"{key}, or the strip above, lets the hour run and holds it. A day that runs out is spent, work or no work.",
        GuideMoment.Job =>
            "The threat says how strong the enemy is. Weigh your own men against it before you send them. Going spends the "
            + "day, won or lost.",
        GuideMoment.Fight =>
            $"They fight by themselves. You may pull them out with {key}: no pay, less honour, and blows at their backs.",
        GuideMoment.Return =>
            "A hurt man lies in the hut and takes no work until his days are up. Every man eats each day, hurt or not, "
            + "and what the store lacks is bought with your gold.",
        GuideMoment.Week =>
            $"A week closes every {Words.Days(today.Season.CompulsoryFightDays)} and asks for one fight, won or lost. Let two "
            + "in a row go by with men fit to send, and every man loses honour.",
        _ =>
            $"His school moves every {Words.Days(today.Province.MoveEveryDays)}, and a settlement he goes on pressing becomes "
            + $"his. Win a fight before his next move, and it comes {Words.Days(today.Province.PushBackDays)} later.",
    };
}
