namespace Domina.Presentation.Text;

/// <summary>What <see cref="TribunalModel"/> and the hut screen say.</summary>
internal static class TribunalText
{
    public static readonly Phrase Abed = Phrase.Todo("up in {n:day|days}");
    public static readonly Phrase AbedMaimed = Phrase.Todo("up in {n:day|days} · he will not come back whole");

    public static readonly Phrase RecordTonight =
        Phrase.Todo("honour {honour:0} of 100 · will {will:0} · called at dusk tonight");
    public static readonly Phrase RecordSince =
        Phrase.Todo("honour {honour:0} of 100 · will {will:0} · standing since day {day}");

    public static readonly Phrase VotingSilent =
        Phrase.Todo("The chat has been voting for {ran}. Nobody has spoken yet, and one voice decides it.");
    public static readonly Phrase AskedSilent =
        Phrase.Todo("The chat was asked and nobody spoke. The yard decides when the day closes.");
    public static readonly Phrase NotAsked = Phrase.Todo(
        "No chat is being read about him, so nobody outside speaks for him. The yard decides when the day closes.");

    public static readonly Phrase CallingBushi =
        Phrase.Todo("The chat is calling him bushi — {bushi} to {ronin}, after {ran}.");
    public static readonly Phrase CallingRonin =
        Phrase.Todo("The chat is calling him ronin — {ronin} to {bushi}, after {ran}.");
    public static readonly Phrase CalledBushi =
        Phrase.Todo("The chat has called him bushi — {bushi} to {ronin}. The verdict falls when the day closes.");
    public static readonly Phrase CalledRonin =
        Phrase.Todo("The chat has called him ronin — {ronin} to {bushi}. The verdict falls when the day closes.");

    public static readonly Phrase Count = Phrase.Todo("{bushi} bushi, {ronin} ronin · open for {ran}");
    public static readonly Phrase Strip = Phrase.Todo("vote {ran} · {bushi} bushi, {ronin} ronin");
    public static readonly Phrase StripShort = Phrase.Todo("vote {bushi}–{ronin}");

    public static readonly Phrase EndVote = Phrase.Todo("End the vote");
    public static readonly Phrase EndingStands =
        Phrase.Todo("What the chat has said stands, and the verdict falls when the day closes.");
    public static readonly Phrase EndingSilent =
        Phrase.Todo("Nobody has spoken. Ended now, the yard decides it when the day closes.");
    public static readonly Phrase Waits = Phrase.Todo(
        "The day waits for the chat's vote on {name}. It has no time limit: it closes when you end it.");
    public static readonly Phrase WhoDecides = Phrase.Todo(
        "The verdict is not yours to give. A live chat votes until you end it, and gives it if one viewer speaks. With no chat, "
        + "or a silent one, the game draws it for the yard: the lower his honour, the likelier the blade, and a "
        + "strong will helps him.");

    public static readonly Phrase Bushi = Phrase.Todo("He is called bushi");
    public static readonly Phrase BushiWhat =
        Phrase.Todo("He keeps his name and stays in the yard. The store feeds him tomorrow as it did today.");
    public static readonly Phrase BushiCost = Phrase.Todo(
        "His honour is set back to {honour:0}, and he cannot be called again for {n:day|days}.");
    public static readonly Phrase Blade = Phrase.Todo("He is granted the blade");
    public static readonly Phrase BladeWhat =
        Phrase.Todo("He dies on the mat tonight, with the yard watching and his name intact.");
    public static readonly Phrase BladeCost =
        Phrase.Todo("There is no undoing it and no second asking. It is the only vermilion the game shows.");

    // The hut.
    public static readonly Phrase Title = Phrase.Todo("the hut");
    public static readonly Phrase Purpose =
        Phrase.Todo("The lit window and the man on the mat. Nothing is named out here — the hut is what it is.");
    public static readonly Phrase NobodyCalled = Phrase.Todo("Nobody is called tonight");
    public static readonly Phrase WhenOneIsCalled = Phrase.Todo(
        "A man stands here when his honour has fallen far enough that the yard will not let it pass. Until then the hut is the infirmary and nothing else.");
    public static readonly Phrase CalledAtDusk = Phrase.Todo("Called at dusk, in front of everyone");
    public static readonly Phrase HowToSpeak = Phrase.Todo(
        "Viewers say it with !bushi or !ronin, once each. There is no time limit: the day waits until you end the vote.");
    public static readonly Phrase OnTheMats = Phrase.Todo("On the mats inside");
    public static readonly Phrase NobodyAbed = Phrase.Todo("Nobody. Every man in the yard is on his feet.");
}
