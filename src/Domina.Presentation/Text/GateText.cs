namespace Domina.Presentation.Text;

/// <summary>What <see cref="GateModel"/> and the gate screen say.</summary>
internal static class GateText
{
    public static readonly Phrase EatsTonight = Phrase.Todo("he eats from tonight");
    public static readonly Phrase RiceRunway = Phrase.Todo("rice {now} → {n:day|days}");
    public static readonly Phrase Draws =
        Phrase.Todo("He draws about {rice} rice and {water} water a day, and the water then holds {n:day|days}.");
    public static readonly Phrase DrawsAndShort = Phrase.Todo(
        "He draws about {rice} rice and {water} water a day, and the water then holds {n:day|days}. Today the store is {short} rice short, and the purse buys it.");

    public static readonly Phrase WorthToday = Phrase.Todo("he is worth, today");
    public static readonly Phrase Counted =
        Phrase.Todo("Counted the way the cart counts a man: what he can do now, not what he might become.");
    public static readonly Phrase OnlyMan = Phrase.Todo("the only man you would have");
    public static readonly Phrase AsGoodAsBest = Phrase.Todo("as good as your best");
    public static readonly Phrase LessThanAny = Phrase.Todo("less than any man you have");
    public static readonly Phrase Better = Phrase.Todo("{better} of your {all} are better");

    public static readonly Phrase SixWeeks = Phrase.Todo("in six weeks, if he lives");
    public static readonly Phrase FullStep = Phrase.Todo("a full step or two");
    public static readonly Phrase HalfStep = Phrase.Todo("half a step, or one");
    public static readonly Phrase WithDrillMaster =
        Phrase.Todo("The drill master is on the post, so what he learns at it counts for more.");
    public static readonly Phrase NoDrillMaster =
        Phrase.Todo("There is no drill master on the post, so the yard trains at the bare rate.");

    public static readonly Phrase IfHeDies = Phrase.Todo("and if he dies");
    public static readonly Phrase OnTheStone = Phrase.Todo("his name goes on the stone");
    public static readonly Phrase LikeAnyone =
        Phrase.Todo("He dies like anyone else in the yard, and the name he was given dies with him.");

    // "{band}" is MarketModel's word for his talent.
    public static readonly Phrase NoTrade = Phrase.Todo("{band} talent · a robe and nothing else");
    public static readonly Phrase Torite = Phrase.Todo("{band} talent · trained as a torite");
    public static readonly Phrase Dokushi = Phrase.Todo("{band} talent · trained as a dokushi");
    public static readonly Phrase Kyudo = Phrase.Todo("{band} talent · trained as a kyudo");

    public static readonly Phrase QuartersFull = Phrase.Todo("The quarters are full: there is no mat for him.");
    public static readonly Phrase BuyNone = Phrase.Todo(
        "With him the yard eats {needed} rice today. The store holds {store} and the purse can buy none.");
    public static readonly Phrase BuyOnly = Phrase.Todo(
        "With him the yard eats {needed} rice today. The store holds {store} and the purse can buy only {more} more.");

    public static readonly Phrase GoalGiver = Phrase.Todo(
        "The chat filled its goal, and the goal sends an ordinary recruit. He goes by {name}, who gave towards it.");
    public static readonly Phrase GoalOwnName =
        Phrase.Todo("The chat filled its goal, and the goal sends an ordinary recruit. He goes by his own name.");
    public static readonly Phrase Watching = Phrase.Todo(
        "{name} is watching. The game gave the name to a man and put him in the gateway; it did not put a badge on him.");
    public static readonly Phrase NameTakenOff =
        Phrase.Todo("A viewer's name was on him and was taken off. The man is the same man.");

    // The sheet and its answers.
    public static readonly Phrase Title = Phrase.Todo("Someone at the gate");
    public static readonly Phrase Purpose =
        Phrase.Todo("He asks for nothing but the food. What taking him in costs, and what it buys.");
    public static readonly Phrase LetHimIn = Phrase.Todo("Let him in");
    public static readonly Phrase HeCanWait =
        Phrase.Todo("He can be left standing until there is room, or sent away.");
    public static readonly Phrase InTheGateway = Phrase.Todo("standing in the gateway, asking");
    public static readonly Phrase FromTheChat = Phrase.Todo("FROM THE CHAT");
    public static readonly Phrase CostsAndBuys = Phrase.Todo("What taking him in costs, and buys");

    // Sending him away, asked once more.
    public static readonly Phrase SendAwayCorner = Phrase.Todo("send him away ×");
    public static readonly Phrase SendingAway = Phrase.Todo("Sending {name} away");
    public static readonly Phrase SendAway = Phrase.Todo("Send him away");
    public static readonly Phrase LetHimStand = Phrase.Todo("Let him stand");
    public static readonly Phrase AwayForGood =
        Phrase.Todo("He walks back down the road, and he does not ask again.");
    public static readonly Phrase AwayWithTheGoal =
        Phrase.Todo("He walks back down the road, and what the chat gave for him is spent.");

    // The four cards' labels as they are headed. A language has capitals of its own, so they are written out.
    public static readonly Phrase EatsTonightHead = Phrase.Todo("HE EATS FROM TONIGHT");
    public static readonly Phrase WorthTodayHead = Phrase.Todo("HE IS WORTH, TODAY");
    public static readonly Phrase SixWeeksHead = Phrase.Todo("IN SIX WEEKS, IF HE LIVES");
    public static readonly Phrase IfHeDiesHead = Phrase.Todo("AND IF HE DIES");
}
