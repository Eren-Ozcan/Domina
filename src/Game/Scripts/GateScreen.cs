using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// Someone is standing in the gateway, asking to be let in.
/// </summary>
/// <remarks>
/// <para>
/// A viewer is given a man rather than a badge: the game draws a warrior off the term's seed
/// and the viewer's own name, and stands him in the gate. The sheet leads with the store, because a
/// fourth body is a fourth mouth and that is the part of the decision the player will regret first
/// (design canvas → 9b).
/// </para>
/// <para>
/// He is taken in for nothing — he is not a purchase and there is no haggling. What he costs is the
/// rice, and what he buys is a body that can hold a flank.
/// </para>
/// </remarks>
public sealed partial class GateScreen : CanvasLayer
{
    /// <summary>The arrival being decided.</summary>
    public required GateArrival Arrival { get; init; }

    /// <summary>The dojo he would be joining.</summary>
    public required DojoState Dojo { get; init; }

    /// <summary>He was let in.</summary>
    public Action? LetIn { get; set; }

    /// <summary>The viewer's name was struck off him; he goes on standing under another.</summary>
    public Action? Struck { get; set; }

    /// <summary>He was sent away.</summary>
    public Action? SentAway { get; set; }

    /// <summary>Neither yet: the sheet is put down and he stands where he stands.</summary>
    public Action? LeftWaiting { get; set; }

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        page.AddChild(UiKit.Dim(0.72f));
        Button take = new() { Text = "Let him in" };

        // The hand starts on the answer. The strike stands higher on the sheet and asks nothing back, so a press
        // meant for the man would otherwise take a viewer's name off him.
        SheetHold.On(page, cancel: () => LeftWaiting?.Invoke(), first: () => take);

        GateSheet sheet = GateModel.Describe(Dojo, Arrival.Man);

        Button away = new();
        away.Pressed += () => CutConfirm.Ask(
            page,
            $"Sending {sheet.Name} away",
            Arrival.OfTheGoal
                ? "He walks back down the road, and what the chat gave for him is spent."
                : "He walks back down the road, and he does not ask again.",
            "Send him away",
            "Let him stand",
            () => SentAway?.Invoke());
        away.Text = "send him away ×";

        VBoxContainer paper = UiKit.Sheet(
            page,
            "Someone at the gate",
            away,
            "He asks for nothing but the food. What taking him in costs, and what it buys.");

        HBoxContainer columns = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 14);
        paper.AddChild(columns);

        Standing(columns, sheet);
        Costs(columns, sheet);

        HBoxContainer foot = new() { Alignment = BoxContainer.AlignmentMode.End };
        foot.AddThemeConstantOverride("separation", 18);
        paper.AddChild(foot);
        Label chalk = UiKit.ChalkLine(paper);

        take.Pressed += () => LetIn?.Invoke();

        if (sheet.Refusal is string because)
        {
            // Written out and not only left to the chalk line: the sheet exists for this one act.
            Label why = UiKit.Body(because, UiKit.Brick, UiKit.BodySize, wrap: false);
            why.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            foot.AddChild(why);
            foot.AddChild(UiKit.Refused(take, chalk, "He can be left standing until there is room, or sent away."));
        }
        else
        {
            foot.AddChild(UiKit.Act(take));
        }
    }

    /// <summary>The man himself, on ink: he is standing in the dark of the gateway.</summary>
    private void Standing(Control parent, GateSheet sheet)
    {
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(452, 0) };
        panel.AddThemeStyleboxOverride("panel", UiKit.NightSlip(solid: 1, shadow: 5));
        parent.AddChild(panel);

        VBoxContainer said = UiKit.Padded(panel, 26, 24);
        said.AddThemeConstantOverride("separation", 14);

        said.AddChild(UiKit.Body("standing in the gateway, asking", UiKit.NightMuted, UiKit.NoteSize));
        said.AddChild(UiKit.OnNight(sheet.Name, UiKit.PaperInk, UiKit.DisplaySize - 6, display: true));
        said.AddChild(UiKit.Body(sheet.Line, UiKit.NightMuted, UiKit.NoteSize + 1));

        // The figure in the gateway is this man and not a silhouette: the same rig the arena will fight
        // him with, drawn from his name, so the face the player decides on is the face that comes back
        // through the gate. The yard's cut-out said "a man"; it could not say "this man".
        WarriorPortrait man = new(
            PortraitCrop.Full,
            new Vector2(196, 190),
            framed: false,
            ink: new Color(0.74f, 0.70f, 0.62f));
        man.Print(default, sheet.Name);

        // He takes whatever height the words round him leave, and gives it up first when the letters are large.
        man.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        HBoxContainer shown = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        shown.AddThemeConstantOverride("separation", 18);
        shown.AddChild(man);
        said.AddChild(shown);

        // Beside the man and under his name; under the words from the chat it pushed the sheet off the page.
        if (Arrival.Viewer is not null)
        {
            VBoxContainer strike = new()
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                Alignment = BoxContainer.AlignmentMode.End,
            };
            strike.AddThemeConstantOverride("separation", 12);
            strike.AddChild(UiKit.Strike(() => Struck?.Invoke()));
            strike.AddChild(UiKit.Body(UiKit.StrikeClause, UiKit.NightMuted, UiKit.NoteSize));
            shown.AddChild(strike);
        }

        PanelContainer from = new();
        from.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(new Color(0.169f, 0.141f, 0.110f)));
        said.AddChild(from);

        VBoxContainer told = UiKit.Padded(from, 15, 13);
        told.AddThemeConstantOverride("separation", 4);
        told.AddChild(UiKit.Body("FROM THE CHAT", UiKit.NightMuted, UiKit.NoteSize));
        told.AddChild(UiKit.Body(GateModel.FromTheChat(Arrival), UiKit.PaperInk, UiKit.NoteSize + 1));
    }

    /// <summary>The four things taking him in decides.</summary>
    private static void Costs(Control parent, GateSheet sheet)
    {
        VBoxContainer column = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 12);
        parent.AddChild(column);

        column.AddChild(UiKit.SectionLabel("What taking him in costs, and buys"));

        // The model's four, in its order: the store, his worth, the weeks, the stone.
        Mark[] marks = [Mark.Grain, Mark.Blade, Mark.Sun, Mark.Grave];
        int at = 0;
        foreach (GateCard card in sheet.Cards)
        {
            PanelContainer panel = new();
            panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: new Color(UiKit.Ink, 0.28f), shadow: 4, width: 1.2f));
            column.AddChild(panel);

            HBoxContainer line = new();
            line.AddThemeConstantOverride("separation", 18);
            UiKit.Padded(panel, 15, 13).AddChild(line);
            line.AddChild(UiKit.Emblem(marks[at++ % marks.Length], card.Grave ? UiKit.Brick : UiKit.Muted, 44));

            VBoxContainer said = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            said.AddThemeConstantOverride("separation", 4);
            line.AddChild(said);
            said.AddChild(UiKit.Body(
                string.Join(" ", card.Label.ToUpperInvariant().ToCharArray()),
                UiKit.Muted,
                UiKit.NoteSize));
            said.AddChild(UiKit.OnPaper(card.Figure, UiKit.Ink, UiKit.HeadSize + 4, display: true));
            said.AddChild(UiKit.Body(card.Line, card.Grave ? UiKit.Brick : UiKit.Muted, UiKit.NoteSize));
        }
    }
}
