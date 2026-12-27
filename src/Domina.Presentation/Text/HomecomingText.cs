namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="Homecoming"/> and the sheet it is read on say; what follows a rule on the sheet is chosen by
/// <see cref="HomecomingLines"/>.
/// </summary>
internal static class HomecomingText
{
    // His card.
    public static readonly Phrase DiedCondemned = Phrase.Todo("Got away. The crowd had him die for it.");
    public static readonly Phrase DidNotComeBack = Phrase.Todo("Did not come back.");
    public static readonly Phrase Kept = Phrase.Todo("The crowd wanted him dead; the physician kept him.");
    public static readonly Phrase KeptInHut =
        Phrase.Todo("The crowd wanted him dead; the physician kept him. {n:day|days} in the hut.");
    public static readonly Phrase InHut = Phrase.Todo("{n:day|days} in the hut");
    public static readonly Phrase LostHurt = Phrase.Todo("{lost} — hurt");
    public static readonly Phrase LostInHut = Phrase.Todo("{lost} — {n:day|days} in the hut");
    public static readonly Phrase LostOnHisFeet = Phrase.Todo("{lost} — on his feet");
    public static readonly Phrase StaysHurt = Phrase.Todo("Hurt, and stays hurt.");
    public static readonly Phrase PatchedUp = Phrase.Todo("Patched up, and on his feet.");
    public static readonly Phrase Unhurt = Phrase.Todo("Walked back on his feet.");

    // What he lost. "{what}" is one of the six limbs below, or several of them joined.
    public static readonly Phrase Lost = Phrase.Todo("Lost {what}");
    public static readonly Phrase AnArm = Phrase.Todo("an arm");
    public static readonly Phrase BothArms = Phrase.Todo("both arms");
    public static readonly Phrase ALeg = Phrase.Todo("a leg");
    public static readonly Phrase BothLegs = Phrase.Todo("both legs");
    public static readonly Phrase AnEye = Phrase.Todo("an eye");
    public static readonly Phrase BothEyes = Phrase.Todo("both eyes");
    public static readonly Phrase And = Phrase.Todo("{first} and {last}");

    // The line that names him.
    public static readonly Phrase NameDiedCondemned =
        Phrase.Todo("{name} got off the field, but the crowd was against the party and would not let him live.");
    public static readonly Phrase NameDied = Phrase.Todo("{name} died.");
    public static readonly Phrase NameKept =
        Phrase.Todo("{name} got off the field, and the crowd would not let him live. The physician kept him alive.");
    public static readonly Phrase NameLost = Phrase.Todo("{name} lost {what}.");
    public static readonly Phrase NameLostInHut =
        Phrase.Todo("{name} lost {what} and will spend {n:day|days} in the hut.");

    // Only for words the report did not write, on a man made by hand.
    public static readonly Phrase NameAndLost = Phrase.Todo("{name} — {lost}.");
    public static readonly Phrase NameHurt = Phrase.Todo("{name} is hurt.");
    public static readonly Phrase NameInHut = Phrase.Todo("{name} will spend {n:day|days} in the hut.");

    // The report.
    public static readonly Phrase NoName = Phrase.Todo("Warrior");
    public static readonly Phrase AllOnFeet = Phrase.Todo("The party came back on its feet.");
    public static readonly Phrase HeadTaken = Phrase.Todo("The head was taken: {target}.");
    public static readonly Phrase HeadNotTaken = Phrase.Todo("The head was not taken.");
    public static readonly Phrase Triumph =
        Phrase.Todo("Five bouts, one night. The licensing of the province is yours.");
    public static readonly Phrase NothingHeals =
        Phrase.Todo("Nothing heals before the next bout. Whoever is hurt goes into it hurt.");
    public static readonly Phrase BoutWon = Phrase.Todo("Bout {round} is won");
    public static readonly Phrase BoutYielded = Phrase.Todo("Bout {round} is yielded, and the night is over");
    public static readonly Phrase BoutLost = Phrase.Todo("Bout {round} is lost, and the night is over");
    public static readonly Phrase Unwatched =
        Phrase.Todo("The game was closed while they were out. They fought it to its end without you.");
    public static readonly Phrase Paid = Phrase.Todo("{gold} gold went into the purse.");
    public static readonly Phrase Spoils = Phrase.Todo("{food} rice and {water} water came home from the field.");
    public static readonly Phrase NotPaid = Phrase.Todo("Nothing went into the purse.");
    public static readonly Phrase Victory = Phrase.Todo("Victory");
    public static readonly Phrase Withdrawal = Phrase.Todo("The party left the field");
    public static readonly Phrase Wipe = Phrase.Todo("The party was wiped out");
    public static readonly Phrase Stalled = Phrase.Todo("The fight stalled and was broken off");

    // The sheet.
    public static readonly Phrase Purpose =
        Phrase.Todo("They came through the gate at dusk. The books are already closed.");
    public static readonly Phrase PurposeOfTheNight =
        Phrase.Todo("No day has closed on it. What the bout did to them is what they carry.");
    public static readonly Phrase TheMen = Phrase.Todo("Who walked out, and what came back");
    public static readonly Phrase TheDay = Phrase.Todo("What the day came to");
    public static readonly Phrase TheBout = Phrase.Todo("What the bout came to");
    public static readonly Phrase GoOnCorner = Phrase.Todo("go on ×");
    public static readonly Phrase GoOn = Phrase.Todo("Go on");
    public static readonly Phrase IntoTheYard = Phrase.Todo("Into the yard");
    public static readonly Phrase Spirits = Phrase.Todo("spirits");

    // The path a man walks, beside his name.
    public static readonly Phrase Blade = Phrase.Todo("blade");
    public static readonly Phrase Stone = Phrase.Todo("stone");
    public static readonly Phrase Shadow = Phrase.Todo("shadow");
}
