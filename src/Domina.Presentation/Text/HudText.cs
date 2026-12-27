namespace Domina.Presentation.Text;

/// <summary>What <see cref="HudModel"/> and the fight's own screen say over a fight.</summary>
internal static class HudText
{
    public static readonly Phrase NotStarted = Phrase.Todo("FIGHT NOT STARTED");
    public static readonly Phrase PullingOut = Phrase.Todo("PARTY PULLING OUT");
    public static readonly Phrase Pull = Phrase.Todo("PULL THE PARTY ({standing})");
    public static readonly Phrase PullLocked = Phrase.Todo("PULL THE PARTY ({standing}) · {locked} locked");

    public static readonly Phrase WhoGetsOut = Phrase.Todo("WHO GETS OUT");
    public static readonly Phrase NotEveryMan = Phrase.Todo("not every man may");
    public static readonly Phrase FreeBlow =
        Phrase.Todo("Every enemy in reach gets a free blow at a man who turns away. It can kill him.");
    public static readonly Phrase TheNight = Phrase.Todo("THE NIGHT");
    public static readonly Phrase NightLost = Phrase.Todo("is over, and lost");
    public static readonly Phrase NoBoutAfter = Phrase.Todo("No bout is fought after this one.");
    public static readonly Phrase TheWork = Phrase.Todo("THE WORK");
    public static readonly Phrase WorkGivenUp = Phrase.Todo("is given up, unpaid");
    public static readonly Phrase DaySpent = Phrase.Todo("The day is spent and the reward is not taken.");
    public static readonly Phrase Honour = Phrase.Todo("HONOUR");
    public static readonly Phrase HonourLess = Phrase.Todo("less for all who leave");
    public static readonly Phrase MayStillDie =
        Phrase.Todo("If most of the crowd is against them, a man who got away may still have to die.");
    public static readonly Phrase SeeItFinished = Phrase.Todo("The crowd came to see it finished.");

    public static readonly Phrase CanLeaveNow = Phrase.Todo("{ready} can leave now");
    public static readonly Phrase CanLeaveAfter =
        Phrase.Todo("{held} can leave, {held?after his strike|after their strike}");
    public static readonly Phrase SomeNowSomeAfter =
        Phrase.Todo("{ready} can leave now, {held} {held?after his strike|after their strike}");

    public static readonly Phrase Standing = Phrase.Todo("{standing} of {all} standing");
    public static readonly Phrase StandingAndOut = Phrase.Todo("{standing} of {all} standing, {away} got out");

    // What is added to a man's state while he is still in the fight.
    public static readonly Phrase Poisoned = Phrase.Todo("{state} · poisoned");
    public static readonly Phrase Unarmed = Phrase.Todo("{state} · unarmed");
    public static readonly Phrase PoisonedUnarmed = Phrase.Todo("{state} · poisoned · unarmed");

    public static readonly Phrase PullingWhenStruck = Phrase.Todo("pulling out · when the strike ends");
    public static readonly Phrase Waiting = Phrase.Todo("waiting");
    public static readonly Phrase Attacking = Phrase.Todo("attacking");
    public static readonly Phrase Recovering = Phrase.Todo("recovering");
    public static readonly Phrase Gathering = Phrase.Todo("gathering");
    public static readonly Phrase Charging = Phrase.Todo("charging");
    public static readonly Phrase Stunned = Phrase.Todo("stunned");
    public static readonly Phrase WeaponCaught = Phrase.Todo("weapon caught");
    public static readonly Phrase Pulling = Phrase.Todo("pulling out");
    public static readonly Phrase Escaped = Phrase.Todo("escaped");
    public static readonly Phrase Yielded = Phrase.Todo("yielded");
    public static readonly Phrase Dead = Phrase.Todo("dead");

    public static readonly Phrase Seed = Phrase.Todo("seed {seed}");
    public static readonly Phrase Seconds = Phrase.Todo("{seconds:F1} s");

    public static readonly Phrase EndYielded = Phrase.Todo("YIELDED");
    public static readonly Phrase EndVictory = Phrase.Todo("VICTORY");
    public static readonly Phrase EndWithdrew = Phrase.Todo("WITHDREW");
    public static readonly Phrase EndRout = Phrase.Todo("ROUT");
    public static readonly Phrase EndStalled = Phrase.Todo("STALLED");

    public static readonly Phrase Teaching =
        Phrase.Todo("There is no pulling out before the fight starts. The key opens when first blood is drawn.");
    public static readonly Phrase Taunt = Phrase.Todo("Nobody has touched you yet. Do not be such a coward.");

    // The strip along the top.
    public static readonly Phrase TheField = Phrase.Todo("The field");
    public static readonly Phrase NoWayBackYet = Phrase.Todo("back to the yard — not until the field is clear");
    public static readonly Phrase FieldClear =
        Phrase.Todo("the field is clear — the way back is at the foot of the screen");

    // Stopping the fight. A "{key}", a "{button}" and a "{close}" are what is printed on them.
    public static readonly Phrase StandStill = Phrase.Todo("Stand still");
    public static readonly Phrase GoOn = Phrase.Todo("Go on");
    public static readonly Phrase KeyOrButton = Phrase.Todo("{key} or {button}");
    public static readonly Phrase StandsStill = Phrase.Todo("The fight stands still");
    public static readonly Phrase UntilAnswered = Phrase.Todo("until you answer below");

    // "{key}" is KeyOrButton.
    public static readonly Phrase LetsItGoOn = Phrase.Todo("{key} lets it go on, and so does {close}");

    // Over the two sides' cards, in capitals because the letters are set apart.
    public static readonly Phrase Ours = Phrase.Todo("YOURS");
    public static readonly Phrase Theirs = Phrase.Todo("THEIRS");

    // On a man's card when the fight is over and he is on his feet.
    public static readonly Phrase StillStanding = Phrase.Todo("standing");

    // The foot of the screen.
    public static readonly Phrase Happening = Phrase.Todo("What is happening");
    public static readonly Phrase OrderRule =
        Phrase.Todo("They fight it themselves. You can pull the whole party off the field, and nothing else.");
    public static readonly Phrase MidStrike =
        Phrase.Todo("some of them are mid-strike; they leave when it finishes");
    public static readonly Phrase NotMet = Phrase.Todo("nothing to pull out of yet — the sides have not met");

    // The question before the order is given.
    public static readonly Phrase PullTheParty = Phrase.Todo("Pull the party?");
    public static readonly Phrase NoTakingBack = Phrase.Todo("It cannot be taken back.");
    public static readonly Phrase PullThemOut = Phrase.Todo("Pull them out");
    public static readonly Phrase LetItStand = Phrase.Todo("Let it stand");
}
