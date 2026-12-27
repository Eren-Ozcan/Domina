using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// A closed day as the player reads it.
/// </summary>
/// <remarks>
/// <para>
/// It became a model of its own with build step 8. While the day was a button, the day screen could
/// print the two or three lines it cared about and the player had pressed for the rest; with the clock
/// running, the log is the <b>only</b> place a rival's move, a verdict or a payroll that emptied is
/// ever seen. So every field of <see cref="DayReport"/> that carries news is written here, in one
/// place, and both the day screen and the hub's own ticking read the same text.
/// </para>
/// <para>
/// Silence is the rule: a day that did nothing produces its one line about supplies and stops. A log
/// that reports every drill would bury the line that matters on the day it matters.
/// </para>
/// </remarks>
public static class DayLog
{
    /// <summary>The day as one block of text, one item a line.</summary>
    public static string Line(DayReport report) => string.Join('\n', Lines(report));

    /// <summary>The day's news, one item at a time.</summary>
    public static IReadOnlyList<string> Lines(DayReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        List<string> lines =
        [
            report.Upkeep.Wages > 0
                ? DayText.ClosedWithWages.With(
                    ("day", report.Day), ("gold", report.Upkeep.GoldSpent), ("wages", report.Upkeep.Wages))
                : DayText.Closed.With(("day", report.Day), ("gold", report.Upkeep.GoldSpent)),
        ];

        if (report.Event is DayEvent happening)
        {
            lines.Add(DayText.Setback.With(("what", MishapText.Of(happening))));
        }

        if (report.Upkeep.Hungry.Count > 0)
        {
            lines.Add(DayText.WentHungry.With(("n", report.Upkeep.Hungry.Count)));
        }

        if (report.Upkeep.Walked is { Count: > 0 } walked)
        {
            lines.Add(DayText.WalkedOut.With(("staff", string.Join(", ", walked.Select(SchoolModel.RoleName)))));
        }

        if (report.Recovered.Count > 0)
        {
            lines.Add(DayText.LeftInfirmary.With(("n", report.Recovered.Count)));
        }

        if (report.Opened is { Count: > 0 } opened)
        {
            lines.Add(DayText.WorkFinished.With(
                ("buildings", string.Join(", ", opened.Select(id => Names.Building(SchoolTree.Find(id).Name))))));
        }

        if (report.MissedWeek)
        {
            lines.Add(DayText.MissedWeek.With(("honor", report.HonorLost)));
        }

        if (report.BountyBroken)
        {
            lines.Add(DayText.PromiseBroken.ToString());
        }

        if (report.RivalMove is ProvinceMove move)
        {
            lines.Add(MoveText(move));
        }

        if (report.Sacked is SackReport sack)
        {
            lines.Add(DayText.Sacked.With(("gold", sack.Gold), ("food", sack.Food)));
        }

        if (report.Tribunal is TribunalVerdict verdict)
        {
            lines.Add((verdict.Outcome == SeppukuOutcome.Seppuku ? DayText.Condemned : DayText.Pardoned)
                .With(("name", verdict.Name)));
        }

        return lines;
    }

    private static string MoveText(ProvinceMove move) => move.Kind switch
    {
        ProvinceMoveKind.Taken => DayText.SettlementTaken.ToString(),
        ProvinceMoveKind.Raid => DayText.Raid.ToString(),
        _ => DayText.Pressed.With(("warning", move.Warning)),
    };
}
