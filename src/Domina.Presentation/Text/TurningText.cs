namespace Domina.Presentation.Text;

/// <summary>What <see cref="TurningPoints"/> says.</summary>
/// <remarks>A <c>{village}</c> and a <c>{name}</c> are proper names.</remarks>
internal static class TurningText
{
    public static readonly Phrase Day = Phrase.Todo("day {n}");

    public static readonly Phrase MissedWeek = Phrase.Todo(
        "A week closed with nothing filed at the clerk's office. Standing is spent by sitting still, and nothing "
        + "else has to go wrong for it to fall.");
    public static readonly Phrase WentHungry = Phrase.Todo(
        "The store could not feed {n?one man|# men}. A hungry man neither heals nor trains, so the day is spent "
        + "twice.");
    public static readonly Phrase StaffWalked = Phrase.Todo(
        "The payroll could not be met and {n?one of the staff|# of the staff} walked out. The buildings stay; the "
        + "people who make them worth anything do not.");
    public static readonly Phrase Sacked = Phrase.Todo(
        "The rival stood in the yard and nobody answered him. He took what he came for and the province watched "
        + "it happen.");
    public static readonly Phrase BountyBroken = Phrase.Todo(
        "A bounty was accepted and not brought in. The office files a broken promise under the school's own name.");
    public static readonly Phrase VillageLost =
        Phrase.Todo("{village} went over to him. A village is not a fight you can ask for back.");
    public static readonly Phrase Condemned = Phrase.Todo("{name} was granted the blade, with the yard watching.");
    public static readonly Phrase Pardoned =
        Phrase.Todo("{name} was called to stand and the crowd called him bushi.");
}
