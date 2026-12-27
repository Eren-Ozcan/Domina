namespace Domina.Presentation.Text;

/// <summary>What <see cref="SortieModel"/> says.</summary>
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

    public static readonly Phrase HonourToTaker = Phrase.Todo("+{honour:0.0} to the man who takes the head");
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
}
