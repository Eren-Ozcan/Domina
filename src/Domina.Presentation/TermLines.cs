using Domina.Core.Dojo;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// What is said of a kept term on the title, on the sheet of kept terms and beside the stopped yard: which sentence it
/// is, and what fills it.
/// </summary>
public static class TermLines
{
    /// <summary>The term in one line: where it stands and what it is holding.</summary>
    public static string Standing(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        return TitleText.Standing.With(
            ("school", dojo.Name),
            ("day", dojo.Day),
            ("days", dojo.Season.Tuning.Days),
            ("living", dojo.Roster.Living.Count()),
            ("gold", dojo.Resources.Gold));
    }

    /// <summary>How many terms are kept, and in how many slots.</summary>
    public static string Kept(int kept, int slots) => kept == 1
        ? TitleText.OneKept.With(("slots", slots))
        : TitleText.ManyKept.With(("kept", kept), ("slots", slots));

    /// <summary>Where a new term goes.</summary>
    /// <param name="free">The first empty slot; <c>null</c> when every one is kept.</param>
    public static string Opens(int? free) => free is int slot
        ? TitleText.OpensInSlot.With(("slot", slot))
        : TitleText.EverySlotKept.ToString();

    /// <summary>What is lost when a new term is written over this one.</summary>
    public static string WrittenOver(DojoState dojo) => Lost(SavesText.OverCost, dojo);

    /// <summary>What is lost when this term is given up.</summary>
    public static string GivenUp(DojoState dojo) => Lost(PauseText.AbandonCost, dojo);

    private static string Lost(Phrase said, DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        return said.With(("days", dojo.Day), ("men", dojo.Roster.Living.Count()));
    }
}
