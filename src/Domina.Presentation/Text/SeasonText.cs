namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="SeasonModel"/>, the last night and the closing screen say; the sentences that follow a rule are
/// chosen by <see cref="LastNightLines"/> and <see cref="SeasonEndLines"/>.
/// </summary>
/// <remarks>
/// A <c>{village}</c> is a proper name. A <c>{school}</c> and an <c>{instructor}</c> are whatever the player wrote.
/// </remarks>
internal static class SeasonText
{
    public static readonly Phrase Date = Phrase.Todo("Day {day} of {days}");
    public static readonly Phrase WeekClosesToday = Phrase.Todo("Week closes today");
    public static readonly Phrase WeekCloses = Phrase.Todo("Week closes in {n:day|days}");

    public static readonly Phrase Filed = Phrase.Todo("this week's fight is filed");
    public static readonly Phrase UnfiledToday = Phrase.Todo("no fight filed — today is the last day");
    public static readonly Phrase Unfiled = Phrase.Todo("no fight filed — {n:day|days}");
    public static readonly Phrase NobodyFitToday = Phrase.Todo("nobody fit to send — today is the last day");
    public static readonly Phrase NobodyFit = Phrase.Todo("nobody fit to send — {n:day|days}");

    public static readonly Phrase AtTheGate = Phrase.Todo("Kurogane is at the gate");
    public static readonly Phrase MovesOnToday =
        Phrase.Todo("Province {yours}/{all} · he moves on {village} today");
    public static readonly Phrase MovesOn =
        Phrase.Todo("Province {yours}/{all} · he moves on {village} in {n:day|days}");
    public static readonly Phrase MovesToday = Phrase.Todo("Province {yours}/{all} · he moves today");
    public static readonly Phrase Moves = Phrase.Todo("Province {yours}/{all} · he moves in {n:day|days}");

    public static readonly Phrase NightOpen = Phrase.Todo("The last night is open — day {day}, {n:day|days} off");
    public static readonly Phrase Heads = Phrase.Todo("Heads {heads}/{gate} — {gate} open the last night");

    public static readonly Phrase Triumph =
        Phrase.Todo("Five bouts, one night, and the licensing of the province is yours.");
    public static readonly Phrase Fallen =
        Phrase.Todo("The night ended before the fifth bout. The post goes to Kurogane.");
    public static readonly Phrase NightWaiting = Phrase.Todo("The season is over and the last night is waiting.");
    public static readonly Phrase NobodyLeft =
        Phrase.Todo("There is nobody left to open the gate. The school closes.");
    public static readonly Phrase Stranded = Phrase.Todo(
        "Nobody can take the road, the store is empty and there is nothing left to sell. The school closes.");
    public static readonly Phrase RanOut = Phrase.Todo(
        "The season ran out with {taken} of {gate:head|heads}. The contest is held without you.");
    public static readonly Phrase Over = Phrase.Todo("The season is over.");

    // The last night: the sheet.
    public static readonly Phrase NightTitle = Phrase.Todo("the last night");
    public static readonly Phrase NightPurpose = Phrase.Todo(
        "Bouts one after another, and the only decision left is who goes out for each. Nothing heals in between and there is no way back to the dojo.");
    public static readonly Phrase NightSeat = Phrase.Todo("The final night · the last seat");
    public static readonly Phrase NightBout = Phrase.Todo("The bout in front of you");
    public static readonly Phrase NightWho = Phrase.Todo("Who answers the bell");
    public static readonly Phrase NightOrders = Phrase.Todo("Orders");
    public static readonly Phrase NightSend = Phrase.Todo("Let them walk out");
    public static readonly Phrase NightNobody = Phrase.Todo("There is nobody left to send.");

    // The bout. "{sighting}" is who stands on the other side, named already.
    public static readonly Phrase Bout = Phrase.Todo(
        "Bout {round} of {rounds}  ·  {sighting}\nNothing heals between the bouts. A party of at most {most}; withdrawing loses the night.");
    public static readonly Phrase LastBout = Phrase.Todo(
        "Bout {round} of {rounds}  ·  {sighting}\nThe man himself. Nothing is healed, nothing is held back.");
    public static readonly Phrase Against = Phrase.Todo("{school} against {sighting}");
    public static readonly Phrase AgainstHim = Phrase.Todo("{school} against the man himself");
    public static readonly Phrase Stake =
        Phrase.Todo("The winner's school keeps the province's first seat for the next term.");
    public static readonly Phrase LastStake = Phrase.Todo(
        "The winner's school keeps the province's first seat for the next term. Nothing comes after this fight.");

    // A man's card. "{stands}" is one of Going, NoSeat and CanStand.
    public static readonly Phrase NightPower = Phrase.Todo("power {score:0}");
    public static readonly Phrase CannotBeCarried = Phrase.Todo("cannot be carried to the field");
    public static readonly Phrase Going = Phrase.Todo("going");
    public static readonly Phrase NoSeat = Phrase.Todo("the seats are full");
    public static readonly Phrase CanStand = Phrase.Todo("can stand");
    public static readonly Phrase ManWhole = Phrase.Todo("{stands}  ·  whole");
    public static readonly Phrase ManHurt = Phrase.Todo("{stands}  ·  hurt, {share:0}% of him left");

    // Beside the button.
    public static readonly Phrase TakeTheField = Phrase.Todo("{n?One man takes|# men take} the field.");
    public static readonly Phrase NobodySelected = Phrase.Todo("Nobody selected.");
    public static readonly Phrase TooMany = Phrase.Todo("Too many for one bout.");
    public static readonly Phrase OneUnfit = Phrase.Todo("One of those selected cannot answer the bell.");
    public static readonly Phrase NightNotOpen = Phrase.Todo("The night is not open.");
    public static readonly Phrase OneNotOnRoster = Phrase.Todo("One of those selected is not on the roster.");

    // The closing screen: the head of it, and what the term is judged by.
    public static readonly Phrase EndTitle = Phrase.Todo("the term, counted");
    public static readonly Phrase EndPurpose =
        Phrase.Todo("How the term ended, what it cost, and the names on both sides of that.");
    public static readonly Phrase CloseTheBook = Phrase.Todo("Close the book here");
    public static readonly Phrase EndedOnTheLastDay =
        Phrase.Todo("the last day of the term, and the book is closed on it");
    public static readonly Phrase EndedEarly = Phrase.Todo("the book closed early");
    public static readonly Phrase ProvinceCallsYou = Phrase.Todo("THE PROVINCE CALLS YOU");
    public static readonly Phrase Hatamoto = Phrase.Todo("Hatamoto");
    public static readonly Phrase Bushi = Phrase.Todo("Bushi");
    public static readonly Phrase SchoolOfTheProvince = Phrase.Todo("A school of the province");
    public static readonly Phrase BarelyASchool = Phrase.Todo("Barely a school");
    public static readonly Phrase Ronin = Phrase.Todo("Ronin");

    // The clerk's letter, by how he thinks of the school.
    public static readonly Phrase LetterFrom = Phrase.Todo("THE CLERK'S OFFICE, BY LETTER, ON THE LAST DAY");
    public static readonly Phrase LetterFromEarly = Phrase.Todo("THE CLERK'S OFFICE, BY LETTER");
    public static readonly Phrase LetterTo = Phrase.Todo("To {instructor}, who keeps {school}");
    public static readonly Phrase LetterLoyal =
        Phrase.Todo("“The province asked and you answered, and it will say so where it matters. Keep the dojo.”");
    public static readonly Phrase LetterPleased =
        Phrase.Todo("“The work was done and the files are in order. The office will remember the school kindly.”");
    public static readonly Phrase LetterNeutral = Phrase.Todo(
        "“The term is closed. Nothing is owed either way, which is not the same as being thought well of.”");
    public static readonly Phrase LetterCold = Phrase.Todo(
        "“Too much was left unanswered. The office has written it down, and it will be read at the next appointment.”");
    public static readonly Phrase LetterHostile = Phrase.Todo(
        "“The province has no further use for the school, and the appointment will not be renewed.”");

    // Where it turned. "{dates}" is a list of figures with commas between them.
    public static readonly Phrase WhereItTurned = Phrase.Todo("Where it turned");
    public static readonly Phrase OnDays = Phrase.Todo("days {dates}");
    public static readonly Phrase NothingTurned = Phrase.Todo(
        "Nothing was left unfiled, nobody went hungry and the rival never stood in the yard unanswered. The term was decided in the fights.");
    public static readonly Phrase DaysCompounded =
        Phrase.Todo("No single day loses a term. These are the ones that compounded.");

    // The figures, each after its caption.
    public static readonly Phrase Counted = Phrase.Todo("The term, counted");
    public static readonly Phrase DaysPlayed = Phrase.Todo("Days played");
    public static readonly Phrase Fights = Phrase.Todo("Fights");
    public static readonly Phrase FightsWon = Phrase.Todo("{won} won of {fought}");
    public static readonly Phrase HeadsTaken = Phrase.Todo("Heads");
    public static readonly Phrase HeadsToTheGate = Phrase.Todo("{heads} of {gate} to the gate");
    public static readonly Phrase WeeksUnfiled = Phrase.Todo("Weeks with nothing filed");
    public static readonly Phrase Villages = Phrase.Todo("Villages");
    public static readonly Phrase VillagesHeld = Phrase.Todo("{yours} yours · {his} his");
    public static readonly Phrase TimesUnanswered = Phrase.Todo("Times he stood unanswered");

    // The stone.
    public static readonly Phrase WhoIsNotHere = Phrase.Todo("Who is not here");
    public static readonly Phrase NobodyDied = Phrase.Todo("Nobody. No man was buried this term.");
    public static readonly Phrase InTheGround = Phrase.Todo("in the ground");
    public static readonly Phrase CutIntoTheStone = Phrase.Todo("Their names are cut into the stone at the shrine.");

    // What is left.
    public static readonly Phrase EndsHolding = Phrase.Todo("What the school ends holding");
    public static readonly Phrase MenStanding = Phrase.Todo("Men who came out of it alive");
    public static readonly Phrase TheChest = Phrase.Todo("The chest");
    public static readonly Phrase RackAndBuildings = Phrase.Todo("The rack and the buildings");
    public static readonly Phrase KeptUntilClosed = Phrase.Todo("kept until the book is closed");
    public static readonly Phrase NoTermAfter =
        Phrase.Todo("There is no term after this one. Closing the book frees the slot for a new school.");
}
