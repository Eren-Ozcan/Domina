namespace Domina.Presentation.Text;

/// <summary>
/// What <see cref="ProvinceModel"/> and the province screen say; the screen's sentences that follow a rule are put
/// together by <see cref="ProvinceLines"/>.
/// </summary>
internal static class ProvinceText
{
    public static readonly Phrase Yours = Phrase.Todo("{name} — yours");
    public static readonly Phrase YoursPressed = Phrase.Todo("{name} — yours, pressed {warning}/{levels}");
    public static readonly Phrase HisHeld = Phrase.Todo("{name} — Kurogane's, his grip holds ({warning})");
    public static readonly Phrase His = Phrase.Todo("{name} — Kurogane's, {done}/{needed} contracts");
    public static readonly Phrase NobodysPressed = Phrase.Todo("{name} — pays nobody, pressed {warning}/{levels}");
    public static readonly Phrase Nobodys = Phrase.Todo("{name} — pays nobody, {done}/{needed} contracts");

    public static readonly Phrase SpeaksForYou = Phrase.Todo("speaks for you");
    public static readonly Phrase PaysHimHeld = Phrase.Todo("pays him · his grip holds");
    public static readonly Phrase PaysHim = Phrase.Todo("pays him · {done} of {n:contract|contracts}");
    public static readonly Phrase PaysNobody = Phrase.Todo("pays nobody · {done} of {n:contract|contracts}");

    public static readonly Phrase TakesIt = Phrase.Todo("his next move takes it");
    public static readonly Phrase MovesNext = Phrase.Todo("this is the one he moves on next");
    public static readonly Phrase Pressed = Phrase.Todo("he has pressed it, {warning} of {levels}");

    // The head of the map.
    public static readonly Phrase Title = Phrase.Todo("the province");
    public static readonly Phrase Purpose = Phrase.Todo(
        "Pale villages speak for you, black ones pay him, the rest pay nobody; a filled mark is one push of his. Nothing here is pressed: the board's work moves them.");
    public static readonly Phrase TheDojo = Phrase.Todo("{dojo} · yours");

    // The three parties, each where its business is.
    public static readonly Phrase Clerk = Phrase.Todo("Clerk");
    public static readonly Phrase Guild = Phrase.Todo("Guild");
    public static readonly Phrase Temple = Phrase.Todo("Temple");
    public static readonly Phrase PartyStands = Phrase.Todo("{party} · {tier}");
    public static readonly Phrase ClerkHolds = Phrase.Todo("what the work pays");
    public static readonly Phrase GuildHolds = Phrase.Todo("what the market asks");
    public static readonly Phrase TempleHolds = Phrase.Todo("what its charms cost");
    public static readonly Phrase Standing = Phrase.Todo("standing {worth:0} of 100");

    // The bounty gate.
    public static readonly Phrase Gate = Phrase.Todo("The bounty gate");
    public static readonly Phrase HeadsTaken = Phrase.Todo("{taken} of {wanted} heads taken");
    public static readonly Phrase GateOpen =
        Phrase.Todo("The gate is open; the last night will be called when the term runs out.");
    public static readonly Phrase GateShut =
        Phrase.Todo("The term closes without a last night unless the rest are brought in.");

    // What a day on the road costs.
    public static readonly Phrase Distance = Phrase.Todo("What distance costs");
    public static readonly Phrase DayAway = Phrase.Todo(
        "A day away is {rice} rice and {water} water whether anything happens on it or not, and the wages are owed either way.");
    public static readonly Phrase RiceLasts = Phrase.Todo("Rice at the present drain");
    public static readonly Phrase WaterLasts = Phrase.Todo("Water");
    public static readonly Phrase NothingDrawn = Phrase.Todo("nothing drawn");
    public static readonly Phrase RivalMoves = Phrase.Todo("The rival moves again");
    public static readonly Phrase RivalAtTheGate = Phrase.Todo("he is at the gate");
}
