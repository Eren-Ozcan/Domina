namespace Domina.Presentation.Text;

/// <summary>What <see cref="CrowdModel"/> says.</summary>
internal static class CrowdText
{
    // Over the field.
    public static readonly Phrase Bushi = Phrase.Todo("{n} bushi");
    public static readonly Phrase Ronin = Phrase.Todo("{n} ronin");
    public static readonly Phrase HowToSpeak = Phrase.Todo("type !bushi or !ronin");
    public static readonly Phrase Stalled = Phrase.Todo("the fight stalled, it counts for nothing");
    public static readonly Phrase HonourAndFee = Phrase.Todo("{honour}  ·  fee ×{times:0.00}");
    public static readonly Phrase HonourAndHow = Phrase.Todo("{honour}  ·  type !bushi or !ronin");
    public static readonly Phrase MoodAndFee = Phrase.Todo("{mood} ×{times:0.00}");

    // "{mood}" is one of the six moods below, or MoodAndFee.
    public static readonly Phrase TheOnlookers = Phrase.Todo("The onlookers: {mood}");

    public static readonly Phrase Watching = Phrase.Todo("watching");
    public static readonly Phrase Scornful = Phrase.Todo("scornful");
    public static readonly Phrase Displeased = Phrase.Todo("displeased");
    public static readonly Phrase Pleased = Phrase.Todo("pleased");
    public static readonly Phrase Delighted = Phrase.Todo("delighted");
    public static readonly Phrase Unmoved = Phrase.Todo("unmoved");

    public static readonly Phrase Honour = Phrase.Todo("honour {change}");
    public static readonly Phrase HonourUnchanged = Phrase.Todo("honour unchanged");

    // The same at the head of a sentence.
    public static readonly Phrase HonourFirst = Phrase.Todo("Honour {change}");
    public static readonly Phrase HonourUnchangedFirst = Phrase.Todo("Honour unchanged");

    // After the fight.
    public static readonly Phrase ChatSplit =
        Phrase.Todo("The chat was split, {bushi} to {ronin}. It changed nothing.");

    public static readonly Phrase CalledBushi = Phrase.Todo("The chat called them bushi, {bushi} to {ronin}.");
    public static readonly Phrase CalledRonin = Phrase.Todo("The chat called them ronin, {ronin} to {bushi}.");

    // "{mood}" is one of the six moods above.
    public static readonly Phrase WentHome = Phrase.Todo("The onlookers went home {mood}.");
    public static readonly Phrase WentHomeUnmoved = Phrase.Todo("The onlookers went home {mood}. It changed nothing.");
    public static readonly Phrase SilentChat =
        Phrase.Todo("Nobody in the chat spoke, so the game's own onlookers judged. They went home {mood}.");
    public static readonly Phrase SilentChatUnmoved = Phrase.Todo(
        "Nobody in the chat spoke, so the game's own onlookers judged. They went home {mood}. It changed nothing.");

    public static readonly Phrase HeadingOnlookers = Phrase.Todo("What the onlookers made of it");
    public static readonly Phrase HeadingChat = Phrase.Todo("What the chat made of it");

    // "{honour}" is HonourFirst or HonourUnchangedFirst.
    public static readonly Phrase NobodyToCarry = Phrase.Todo("Nobody walked back to carry the honour of it.");
    public static readonly Phrase ForEach = Phrase.Todo("{honour} for each man who walked back.");
    public static readonly Phrase ForEachUpTo = Phrase.Todo("{honour} for each man who walked back, up to 100.");
    public static readonly Phrase ForEachDownTo = Phrase.Todo("{honour} for each man who walked back, down to 0.");
    public static readonly Phrase Fee = Phrase.Todo("The fee was counted ×{times:0.00}, and came to {gold} gold.");
}
