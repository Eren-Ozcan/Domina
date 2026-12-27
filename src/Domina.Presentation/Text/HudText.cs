namespace Domina.Presentation.Text;

/// <summary>What <see cref="HudModel"/> says over a fight.</summary>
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
}
