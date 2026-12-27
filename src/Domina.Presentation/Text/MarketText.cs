namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="MarketModel"/> and the market screen say; the sentences that follow a rule are put together by
/// <see cref="MarketLines"/>.
/// </summary>
internal static class MarketText
{
    public static readonly Phrase Health = Phrase.Todo("health");
    public static readonly Phrase Aggression = Phrase.Todo("aggression");
    public static readonly Phrase Defence = Phrase.Todo("defence");
    public static readonly Phrase Evasion = Phrase.Todo("evasion");
    public static readonly Phrase Strength = Phrase.Todo("strength");
    public static readonly Phrase Accuracy = Phrase.Todo("accuracy");
    public static readonly Phrase Stamina = Phrase.Todo("stamina");
    public static readonly Phrase Speed = Phrase.Todo("speed");

    public static readonly Phrase Dull = Phrase.Todo("dull");
    public static readonly Phrase Ordinary = Phrase.Todo("ordinary");
    public static readonly Phrase Promising = Phrase.Todo("promising");
    public static readonly Phrase Rare = Phrase.Todo("rare");

    // The head of the sheet.
    public static readonly Phrase Title = Phrase.Todo("the cart");
    public static readonly Phrase Purpose = Phrase.Todo(
        "Who the cart brought, what he is asking, and what he would be worth on a road. It is gone when the season moves on.");
    public static readonly Phrase Summary = Phrase.Todo(
        "{candidates:man|men} on the cart  ·  {affordable} you could buy today  ·  {roster} of {capacity} beds taken  ·  the cart changes in {days:day|days}");
    public static readonly Phrase SummaryWithBought = Phrase.Todo(
        "{candidates:man|men} on the cart  ·  {bought} bought today  ·  {affordable} you could buy today  ·  {roster} of {capacity} beds taken  ·  the cart changes in {days:day|days}");

    // The line on a candidate's card.
    public static readonly Phrase CardBought = Phrase.Todo("Bought — he is on the roster");
    public static readonly Phrase CardTooDear = Phrase.Todo("{n} gold  ·  more than the purse holds");

    // The man on the cart.
    public static readonly Phrase TheMan = Phrase.Todo("The man on the cart");
    public static readonly Phrase Talent = Phrase.Todo("{band} talent, which multiplies what training gains");
    public static readonly Phrase NobodyAtTheStall = Phrase.Todo("Nobody at the stall today.");
    public static readonly Phrase NobodyOnTheCart = Phrase.Todo("There is nobody on the cart.");
    public static readonly Phrase NobodyToCompare =
        Phrase.Todo("The roster is empty. There is nobody to hold him against.");
    public static readonly Phrase NobodyBetter =
        Phrase.Todo("Nobody on the roster is better. The best you have is {best}.");
    public static readonly Phrase SomeBetter =
        Phrase.Todo("{n?One man|# men} on the roster {n?is|are} better. The best you have is {best}.");
    public static readonly Phrase HeHas = Phrase.Todo("he has");
    public static readonly Phrase YourBestHas = Phrase.Todo("your best has");
    public static readonly Phrase Difference = Phrase.Todo("difference");

    // Buying: the button and the short purse are the school's as well.
    public static readonly Phrase Buy = Phrase.Todo("Buy");
    public static readonly Phrase BuyFor = Phrase.Todo("Buy ({price} gold)");
    public static readonly Phrase Bought = Phrase.Todo("Bought");
    public static readonly Phrase PurseShort = Phrase.Todo("The purse is short: {missing} gold missing.");
    public static readonly Phrase OnTheRoster = Phrase.Todo("He is already on the roster.");
    public static readonly Phrase QuartersFull = Phrase.Todo("The quarters are full: there is no mat for him.");
    public static readonly Phrase NotNow = Phrase.Todo("This candidate cannot be bought now.");

    // A man named after a viewer.
    public static readonly Phrase NamedByChat = Phrase.Todo(
        "He goes by {viewer} now, after a viewer in the chat. The roster can call him something else.");
    public static readonly Phrase GoesBy = Phrase.Todo("He goes by {name} now.");

    // Sake.
    public static readonly Phrase Sake = Phrase.Todo("Sake");
    public static readonly Phrase SakeTerms =
        Phrase.Todo("{sake} in the store. {price} gold a measure. It is drunk at a feast.");
    public static readonly Phrase BuySake = Phrase.Todo("Buy {n}");
    public static readonly Phrase NoSakeForThePurse = Phrase.Todo("The purse does not cover a single measure.");
}
