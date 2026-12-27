namespace Domina.Presentation.Text;

/// <summary>What <see cref="ProvinceModel"/> says.</summary>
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
}
