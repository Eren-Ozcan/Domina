namespace Domina.Presentation.Text;

/// <summary>What <see cref="QuartermasterModel"/> says.</summary>
internal static class QuartermasterText
{
    public static readonly Phrase ForgeLosesMastery = Phrase.Todo(
        "{name} loses his mastery of the {weapon}: he is {share}% of the way to knowing it, and he starts the new blade at nothing. It takes {price} gold, and a blade goes through the fire only once.");
    public static readonly Phrase ForgeNoMastery = Phrase.Todo(
        "{name} has no mastery of the {weapon} to lose yet. It takes {price} gold, and a blade goes through the fire only once.");
}
