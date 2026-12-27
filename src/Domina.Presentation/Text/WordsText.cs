namespace Domina.Presentation.Text;

/// <summary>What <see cref="Words"/> says.</summary>
internal static class WordsText
{
    public static readonly Phrase Days = Phrase.Todo("{n:day|days}");
    public static readonly Phrase MoreDays = Phrase.Todo("{n:more day|more days}");
    public static readonly Phrase Men = Phrase.Todo("{n:man|men}");
    public static readonly Phrase MoreMen = Phrase.Todo("{n:more man|more men}");
    public static readonly Phrase Heads = Phrase.Todo("{n:head|heads}");
    public static readonly Phrase Bouts = Phrase.Todo("{n:bout|bouts}");
    public static readonly Phrase Contracts = Phrase.Todo("{n:contract|contracts}");
    public static readonly Phrase Gifts = Phrase.Todo("{n:gift|gifts}");
    public static readonly Phrase Voices = Phrase.Todo("{n:voice|voices}");
    public static readonly Phrase Others = Phrase.Todo("{n:other|others}");

    public static readonly Phrase Today = Phrase.Todo("today");
    public static readonly Phrase InDays = Phrase.Todo("in {n:day|days}");

    public static readonly Phrase First = Phrase.Todo("{n}st");
    public static readonly Phrase Second = Phrase.Todo("{n}nd");
    public static readonly Phrase Third = Phrase.Todo("{n}rd");
    public static readonly Phrase Nth = Phrase.Todo("{n}th");

    public static readonly Phrase And = Phrase.Todo("{first} and {last}");
    public static readonly Phrase Duel = Phrase.Todo("{man} calls you to a duel");
    public static readonly Phrase Raid = Phrase.Todo("{n} of Kurogane's men are at the gate");

    public static readonly Phrase InFog = Phrase.Todo("in fog");
    public static readonly Phrase InMud = Phrase.Todo("in mud");
    public static readonly Phrase OnABridge = Phrase.Todo("on a narrow bridge");
    public static readonly Phrase AtNight = Phrase.Todo("at night");
    public static readonly Phrase RoundAShield = Phrase.Todo("round a planted shield");

    public static readonly Phrase FogDoes = Phrase.Todo("throws carry half as far, a hurt man is only seen close by");
    public static readonly Phrase MudDoes = Phrase.Todo("all walk slower and charge less, heavy armour most");
    public static readonly Phrase BridgeDoes = Phrase.Todo("nobody gets past another man, so nobody is surrounded");
    public static readonly Phrase NightDoes = Phrase.Todo("all aim worse, and the first blow on a man is heavier");
    public static readonly Phrase ShieldDoes = Phrase.Todo("a man just behind it is safe from throws");
}
