namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="SortieModel"/> and the terms sheet say; the sheet's sentences that follow a rule are put together
/// by <see cref="SortieLines"/>.
/// </summary>
internal static class SortieText
{
    public static readonly Phrase Gold = Phrase.Todo("gold");
    public static readonly Phrase Honour = Phrase.Todo("honour");
    public static readonly Phrase Party = Phrase.Todo("the party");
    public static readonly Phrase StandingJob = Phrase.Todo("standing job");
    public static readonly Phrase ItWas = Phrase.Todo("it was {gold}");
    public static readonly Phrase Ground = Phrase.Todo("the ground");
    public static readonly Phrase GroundDoes = Phrase.Todo("{ground}: {does}");
    public static readonly Phrase ComingToTheGate = Phrase.Todo("They are coming to the gate");
    public static readonly Phrase RoadOut = Phrase.Todo("The road out");

    public static readonly Phrase HonourToParty = Phrase.Todo("+{honour:0.0} to each man who comes home with the head");
    public static readonly Phrase PatronWatches = Phrase.Todo("{patron} is watching this one");
    public static readonly Phrase Promise = Phrase.Todo("the promise");
    public static readonly Phrase Broken = Phrase.Todo("broken, the roster loses {honour:0.0} honour");
    public static readonly Phrase HeadOf = Phrase.Todo("The head of {name}");

    // A road and how hard it is: the threat is one of the four below.
    public static readonly Phrase Road = Phrase.Todo("{sighting} — {threat}.");
    public static readonly Phrase RoadToHead = Phrase.Todo("{name}, and whatever stands with him — {threat}.");
    public static readonly Phrase Faint = Phrase.Todo("patrol work");
    public static readonly Phrase Rising = Phrase.Todo("an ordinary day");
    public static readonly Phrase Heavy = Phrase.Todo("the roster should prepare");
    public static readonly Phrase Deadly = Phrase.Todo("men do not always come back from this one");

    public static readonly Phrase Day = Phrase.Todo("the day");
    public static readonly Phrase OneDay = Phrase.Todo("one day · {draw}");
    public static readonly Phrase DrawGold = Phrase.Todo("{n} gold");
    public static readonly Phrase DrawFood = Phrase.Todo("{n} food");
    public static readonly Phrase DrawWater = Phrase.Todo("{n} water");
    public static readonly Phrase DrawNext = Phrase.Todo("{first}, {next}");
    public static readonly Phrase NoDraw = Phrase.Todo("the store is not drawn");
    public static readonly Phrase GoingExactly = Phrase.Todo("{going} going — exactly {size?# is|# are} asked for");
    public static readonly Phrase GoingAtMost = Phrase.Todo("{going} going, of at most {most}");
    public static readonly Phrase WayBack = Phrase.Todo("the way back");
    public static readonly Phrase AfterFirstBlood =
        Phrase.Todo("after first blood you may pull the party; a man mid-strike finishes it first");
    public static readonly Phrase Offer = Phrase.Todo("the offer");
    public static readonly Phrase LastDay = Phrase.Todo("the last day it can be taken");
    public static readonly Phrase StillThere = Phrase.Todo("it will still be there tomorrow");

    // The sheet and its two answers.
    public static readonly Phrase BackToTheBoard = Phrase.Todo("back to the board ×");
    public static readonly Phrase NotToday = Phrase.Todo("Not today");
    public static readonly Phrase OpenTheGate = Phrase.Todo("Open the gate");
    public static readonly Phrase WhatItPays = Phrase.Todo("What it pays");
    public static readonly Phrase WhatItCosts = Phrase.Todo("What it costs");

    // The two sides.
    public static readonly Phrase MenGoing = Phrase.Todo("The men going");
    public static readonly Phrase NobodyTickedYet = Phrase.Todo("Nobody is ticked yet.");
    public static readonly Phrase Against = Phrase.Todo("against");
    public static readonly Phrase OnTheRoad = Phrase.Todo("What is on the road");
    public static readonly Phrase Unread = Phrase.Todo("unread");
    public static readonly Phrase RoadUnread = Phrase.Todo(
        "The hut has not read this road. The band above is all that can be known before the gate opens.");
    public static readonly Phrase HeadUnread = Phrase.Todo(
        "The hut does not read the road to a head. The band above is all that can be known before the gate opens.");

    // The men to pick from. OfChosen follows the count of them, which is set larger: "2 of 4 chosen".
    public static readonly Phrase WhoWalksOut = Phrase.Todo("Who walks out");
    public static readonly Phrase OfChosen = Phrase.Todo("of {limit} chosen");
    public static readonly Phrase NobodyLeft = Phrase.Todo("Nobody left on the roster.");
    public static readonly Phrase Power = Phrase.Todo("power {power:0}");
    public static readonly Phrase InInfirmary = Phrase.Todo("infirmary, {n:day|days}");
    public static readonly Phrase IsGoing = Phrase.Todo("going");
    public static readonly Phrase SeatsAreFull = Phrase.Todo("the seats are full");
    public static readonly Phrase FitForTheRoad = Phrase.Todo("fit for the road");
    public static readonly Phrase HurtStaysHome = Phrase.Todo("A man in the infirmary is not sent out.");
    public static readonly Phrase FullExactly =
        Phrase.Todo("This job takes exactly {n}. Untick a man to make room for him.");
    public static readonly Phrase FullAtMost =
        Phrase.Todo("At most {n} may walk this road. Untick a man to make room for him.");

    // Why the party cannot go.
    public static readonly Phrase NobodyTicked = Phrase.Todo("Nobody is ticked.");
    public static readonly Phrase GoneFromBoard = Phrase.Todo("This job is no longer on the board.");
    public static readonly Phrase OneUnfit = Phrase.Todo("One of those ticked is not fit for an expedition.");
    public static readonly Phrase OneUnknown = Phrase.Todo("One of those ticked is not on the roster.");
}
