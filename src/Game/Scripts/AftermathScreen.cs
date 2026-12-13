using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// They come back through the gate: what the work paid, what it cost, and who did not come back.
/// </summary>
/// <remarks>
/// <para>
/// The report used to be a paragraph printed at the top of the day's screen, where it sat behind
/// whatever the player did next and was gone by the following morning. It is a sheet now, opened over
/// the yard at the moment the party walks back into it, and it closes onto the ground like every other
/// sheet (design canvas → 5d).
/// </para>
/// <para>
/// It states rather than asks: the fight is over and nothing on this sheet can be decided. The one act
/// on it is the way back in.
/// </para>
/// </remarks>
public sealed partial class AftermathScreen : CanvasLayer
{
    /// <summary>The report: how it ended, the men, and what the day came to.</summary>
    public required Homecoming Told { get; init; }

    /// <summary>Was it a bout of the last night? No day closes on those and nobody walks home between them.</summary>
    public bool OfTheNight { get; init; }

    /// <summary>
    /// The men who walked out, as they stand now that the books are closed.
    /// </summary>
    /// <remarks>
    /// The report is written about the expedition; this is written about the <b>men</b>. A player who
    /// sent four out and lost one had to read that out of a paragraph, and the one thing he wanted to
    /// know — which of them it was — was a name in a sentence rather than a face with a body under it.
    /// Empty is allowed: a report the hub could not match to a party prints the lines alone.
    /// </remarks>
    public IReadOnlyList<RosterRow> Returned { get; init; } = [];

    /// <summary>What the crowd did to the books, a line each; empty when it did nothing.</summary>
    public IReadOnlyList<string> Crowd { get; init; } = [];

    /// <summary>Whose opinion <see cref="Crowd"/> is: the chat's or the onlookers'.</summary>
    public string CrowdHeading { get; init; } = string.Empty;

    /// <summary>Back into the yard.</summary>
    public Action? Closed { get; set; }

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        page.AddChild(UiKit.Dim(0.74f));
        SheetHold.On(page, cancel: Closed);

        Button back = new() { Text = OfTheNight ? "go on ×" : string.Empty };

        if (Closed is Action closed)
        {
            back.Pressed += closed;
        }

        VBoxContainer sheet = UiKit.Sheet(
            page,
            Told.Headline,
            back,
            OfTheNight
                ? "No day has closed on it. What the bout did to them is what they carry."
                : "They came through the gate at dusk. The books are already closed.",
            snug: true);

        if (Returned.Count > 0)
        {
            VBoxContainer men = UiKit.Section(sheet, "Who walked out, and what came back");
            HFlowContainer faces = new();
            faces.AddThemeConstantOverride("h_separation", 12);
            faces.AddThemeConstantOverride("v_separation", 10);
            men.AddChild(faces);

            // The dead stand first and the hurt after them: the sheet is read from the left, and those are
            // the names it was opened for.
            List<HomecomingMan> order = [.. Told.Men];
            foreach (RosterRow man in Returned.OrderBy(row => order.FindIndex(told => told.Id == row.Id)))
            {
                Control card = UiKit.UnitCard(
                    man.Name,
                    Trade(man),
                    MoraleScale.Clamp(man.Morale) / MoraleScale.Max,
                    order.Where(told => told.Id == man.Id).Select(told => told.Says).FirstOrDefault() ?? string.Empty,
                    bar: Tint(man),
                    ours: true,
                    nameColor: man.IsAlive ? null : Tint(man),
                    lost: man.Lost,
                    alive: man.IsAlive,
                    kit: man.Kit,
                    face: man.Face);

                card.CustomMinimumSize = new Vector2(300, 0);
                faces.AddChild(card);
            }
        }
        else
        {
            Tell(sheet, "Who walked out, and what came back", Told.MenLines);
        }

        Tell(sheet, OfTheNight ? "What the bout came to" : "What the day came to", Told.Day);
        Tell(sheet, CrowdHeading, Crowd);

        HBoxContainer foot = new() { Alignment = BoxContainer.AlignmentMode.End };
        sheet.AddChild(foot);

        Button into = new() { Text = OfTheNight ? "Go on" : "Into the yard" };

        if (Closed is Action away)
        {
            into.Pressed += away;
        }

        foot.AddChild(UiKit.Act(into));
    }

    /// <summary>A section of the report, as deep as its lines. With nothing to say there is no section.</summary>
    private static void Tell(Control sheet, string title, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return;
        }

        VBoxContainer told = UiKit.Section(sheet, title);

        foreach (string line in lines)
        {
            told.AddChild(UiKit.Body(line));
        }
    }

    /// <summary>The colour of his bar — the one thing on the card read from across the sheet.</summary>
    private static Color Tint(RosterRow man)
    {
        if (!man.IsAlive)
        {
            return UiKit.Vermilion;
        }

        return man.RecoveryDaysRemaining > 0 ? UiKit.Pending : UiKit.Good;
    }

    /// <summary>The word beside his name: his path, or what he is now instead.</summary>
    private static string Trade(RosterRow man) => man.IsAlive
        ? man.Path switch
        {
            WarriorPath.Blade => "blade",
            WarriorPath.Stone => "stone",
            WarriorPath.Shadow => "shadow",
            _ => string.Empty,
        }
        : "fallen";
}
