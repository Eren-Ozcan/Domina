namespace Domina.Presentation.Text;

/// <summary>What <see cref="GuideWords"/> says.</summary>
internal static class GuideText
{
    public static readonly Phrase Mark = Phrase.Todo("the guide");

    public static readonly Phrase TermTitle = Phrase.Todo("the term");
    public static readonly Phrase BoardTitle = Phrase.Todo("the board");
    public static readonly Phrase RackTitle = Phrase.Todo("the rack");
    public static readonly Phrase PostTitle = Phrase.Todo("the post");
    public static readonly Phrase HourTitle = Phrase.Todo("The hour");
    public static readonly Phrase JobTitle = Phrase.Todo("The first job");
    public static readonly Phrase FightTitle = Phrase.Todo("The only order");
    public static readonly Phrase ReturnTitle = Phrase.Todo("After a fight");
    public static readonly Phrase WeekTitle = Phrase.Todo("The week");
    public static readonly Phrase ProvinceTitle = Phrase.Todo("Kurogane");

    public static readonly Phrase Term = Phrase.Todo(
        "You have {days:day|days}. Bring in {heads:head|heads} from the contracts on the board, and the term ends in one night of {bouts:bout|bouts}, each to be won. With fewer heads, the term is lost.");
    public static readonly Phrase Board =
        Phrase.Todo("Work is posted here each morning. Nothing else in this yard earns you anything.");
    public static readonly Phrase Rack = Phrase.Todo("What a man carries is most of what he is worth on a road.");
    public static readonly Phrase Post =
        Phrase.Todo("A day given to the post is a day not earning. It is also how a man stops dying.");
    public static readonly Phrase Hour = Phrase.Todo(
        "{key}, or the strip above, lets the hour run and holds it. A day that runs out is spent, work or no work.");
    public static readonly Phrase Job = Phrase.Todo(
        "The threat says how strong the enemy is. Weigh your own men against it before you send them. Going spends the day, won or lost.");
    public static readonly Phrase Fight = Phrase.Todo(
        "They fight by themselves. You may pull them out with {key}: no pay, less honour, and blows at their backs.");
    public static readonly Phrase Return = Phrase.Todo(
        "A hurt man lies in the hut and takes no work until his days are up. Every man eats each day, hurt or not, and what the store lacks is bought with your gold.");
    public static readonly Phrase Week = Phrase.Todo(
        "A week closes every {n:day|days} and asks for one fight, won or lost. Let two in a row go by with men fit to send, and every man loses honour.");
    public static readonly Phrase Province = Phrase.Todo(
        "His school moves every {days:day|days}, and a settlement he goes on pressing becomes his. Win a fight before his next move, and it comes {later:day|days} later.");
}
