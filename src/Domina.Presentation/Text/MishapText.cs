using Domina.Core.Dojo;

namespace Domina.Presentation.Text;

/// <summary>What befell the dojo that day, told from its kind and its figures.</summary>
/// <remarks>
/// The core writes a sentence of its own, which the journal keeps in English. It is printed only where the event
/// does not carry enough to be told from.
/// </remarks>
internal static class MishapText
{
    private static readonly Phrase _stolen = Phrase.Todo("{gold} gold was stolen from the treasury.");
    private static readonly Phrase _nothingToSteal = Phrase.Todo("A thief got in but the treasury was empty.");
    private static readonly Phrase _spoiled = Phrase.Todo("Part of the provisions in the store spoiled.");
    private static readonly Phrase _foulWell = Phrase.Todo("The well went muddy, water had to be carried from afar.");
    private static readonly Phrase _ill = Phrase.Todo("{name} fell ill; {n:day|days} in the infirmary.");
    private static readonly Phrase _nobodyIll = Phrase.Todo("Illness went round the dojo but put nobody in bed.");

    private static readonly Phrase _mouldyMedicine =
        Phrase.Todo("The medicine went mouldy; the infirmary worked empty-handed today.");

    public static string Of(DayEvent mishap) => mishap switch
    {
        { Kind: DayEventKind.Theft, Gold: > 0 } => _stolen.With(("gold", mishap.Gold)),
        { Kind: DayEventKind.Theft } => _nothingToSteal.ToString(),
        { Kind: DayEventKind.Spoilage } => _spoiled.ToString(),
        { Kind: DayEventKind.FoulWell } => _foulWell.ToString(),
        { Kind: DayEventKind.SpoiledMedicine } => _mouldyMedicine.ToString(),
        { Kind: DayEventKind.Illness, Target: null } => _nobodyIll.ToString(),
        { Kind: DayEventKind.Illness, TargetName: string name } => _ill.With(("name", name), ("n", mishap.RecoveryDays)),
        _ => mishap.Description,
    };
}
