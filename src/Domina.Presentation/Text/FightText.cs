namespace Domina.Presentation.Text;

/// <summary>What <see cref="FightLog"/> says.</summary>
/// <remarks>A <c>{weapon}</c> or <c>{piece}</c> is a common noun: an ending on it is written <c>~acc.noun</c>.</remarks>
internal static class FightText
{
    public static readonly Phrase SomeMan = Phrase.Todo("a man");

    public static readonly Phrase CutDown = Phrase.Todo("{name} is cut down where he stands.");
    public static readonly Phrase Killed = Phrase.Todo("{name} is killed.");

    public static readonly Phrase LosesSwordArm = Phrase.Todo("{name} loses his sword arm.");
    public static readonly Phrase LosesOffArm = Phrase.Todo("{name} loses his off arm.");
    public static readonly Phrase LosesRightLeg = Phrase.Todo("{name} loses his right leg.");
    public static readonly Phrase LosesLeftLeg = Phrase.Todo("{name} loses his left leg.");
    public static readonly Phrase LosesEye = Phrase.Todo("{name} loses an eye.");
    public static readonly Phrase LosesLimb = Phrase.Todo("{name} loses a limb.");

    public static readonly Phrase Yields = Phrase.Todo("{name} throws his weapon down and yields.");
    public static readonly Phrase NerveBreaks = Phrase.Todo("{name}'s nerve breaks.");
    public static readonly Phrase ComingOff = Phrase.Todo("{name} is coming off the field.");
    public static readonly Phrase MidStrike = Phrase.Todo("{name} is mid-strike; he leaves when it finishes.");
    public static readonly Phrase Stuns = Phrase.Todo("{attacker} stuns {name}.");

    public static readonly Phrase StruckFromHands = Phrase.Todo("{taker} strikes the {weapon} out of {name}'s hands.");
    public static readonly Phrase LosesWeapon = Phrase.Todo("{name} loses his {weapon}.");
    public static readonly Phrase TakesUp = Phrase.Todo("{name} takes up a {weapon} from the ground.");
    public static readonly Phrase GivesWay = Phrase.Todo("{name}'s {piece} gives way.");

    public static readonly Phrase TakesBlow = Phrase.Todo("{name} takes a blow and does not step back.");

    // The count is filled in by the report as the blows add up; it may stand anywhere, but takes no ending.
    public static readonly Phrase TakesBlows = Phrase.Todo("{name} takes {count} blows and does not step back.");

    // A blow met on the guard still lands and can still kill: neither sentence may say it did nothing.
    public static readonly Phrase BlocksBlow = Phrase.Todo("{name} takes a blow on his guard.");
    public static readonly Phrase BlocksBlows = Phrase.Todo("{name} takes {count} blows on his guard.");

    public static readonly Phrase HitAtDistance = Phrase.Todo("{name} is hit at distance.");
    public static readonly Phrase HitAtDistanceTimes = Phrase.Todo("{name} is hit at distance, {count} times.");

    public static readonly Phrase WeYielded = Phrase.Todo("Your side has yielded. The bout is theirs.");
    public static readonly Phrase FieldIsYours = Phrase.Todo("The field is clear. It is yours.");
    public static readonly Phrase NobodyStanding = Phrase.Todo("Nobody of yours is left standing.");
    public static readonly Phrase MenOffField = Phrase.Todo("Your men are off the field.");
    public static readonly Phrase Unresolved = Phrase.Todo("The fight could not resolve itself; it is in the journal.");
    public static readonly Phrase Over = Phrase.Todo("It is over.");
}
