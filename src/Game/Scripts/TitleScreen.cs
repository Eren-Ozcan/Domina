using System.Globalization;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Godot;

namespace Domina.Game;

/// <summary>The yard at night, before anyone is in it: the game's first screen.</summary>
/// <remarks>
/// <para>
/// The screen <b>takes no dojo</b>: where the dojo comes from is decided here, which is why it does not
/// share the same skeleton as the other screens.
/// </para>
/// <para>
/// It is the only screen in the set that is not a place in the world, and it is drawn as the yard all
/// the same — the same wall, the same board, the same brazier, with nobody standing in it. The term the
/// player left is named on the one indigo act, because "continue" without saying what is being
/// continued is the thing that makes a player open a save to find out (design canvas → 6a).
/// </para>
/// <para>
/// There is one slot. A new term therefore <b>writes over</b> the one that is kept, and that act is cut
/// rather than indigo: what it costs is a term, and a term cannot be got back.
/// </para>
/// </remarks>
public sealed partial class TitleScreen : CanvasLayer
{
    /// <summary>Load the save.</summary>
    public Action? Continued { get; set; }

    /// <summary>Open the new term's sheet, where the name, the province and the seed are chosen.</summary>
    public Action? Opening { get; set; }

    /// <summary>Open the settings sheet over the title.</summary>
    public Action? Settings { get; set; }

    /// <summary>Open the sheet of kept terms.</summary>
    public Action? Keeping { get; set; }

    /// <summary>The warning shown under the acts; written if the load was incomplete.</summary>
    public string? Warning { get; set; }

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        SheetHold.On(page);

        Control stage = BuildYardAtNight(page);

        MarginContainer margin = new() { AnchorRight = 1, AnchorBottom = 1 };
        margin.AddThemeConstantOverride("margin_left", 150);
        margin.AddThemeConstantOverride("margin_right", 150);
        margin.AddThemeConstantOverride("margin_bottom", 150);
        stage.AddChild(margin);

        // A lower page starts higher, or its last line lies on the foot's.
        void Hang() => margin.AddThemeConstantOverride("margin_top", (int)(250 - (Mathf.Max(0, 1080 - page.Size.Y) * 0.55f)));
        page.Resized += Hang;
        Hang();

        VBoxContainer column = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
            CustomMinimumSize = new Vector2(560, 0),
        };
        column.AddThemeConstantOverride("separation", 40);
        margin.AddChild(column);

        column.AddChild(BuildName());
        column.AddChild(BuildActs());
        BuildFooter(stage);
        Inked(stage);
    }

    /// <summary>The small lines here stand on a drawn yard and not on a flat dark: they take a lighter chalk.</summary>
    private static readonly Color Small = UiKit.NightMuted.Lerp(UiKit.PaperInk, 0.85f);

    /// <summary>Rubs ink round every word that stands on the night itself, so no roof runs through it.</summary>
    private static void Inked(Node under)
    {
        foreach (Node child in under.GetChildren())
        {
            if (child is Label line)
            {
                line.AddThemeColorOverride("font_outline_color", new Color(SceneryInk.Sumi, 0.85f));
                line.AddThemeConstantOverride("outline_size", 8);
            }

            Inked(child);
        }
    }

    /// <summary>The yard with nobody in it: the same bands and the same things, unlit and unnamed.</summary>
    /// <returns>The stage the set stands on, for what is written over it.</returns>
    private static Control BuildYardAtNight(Control page)
    {
        Control stage = NightStage.On(page);

        // Both lamps stand to the right of everything that is written: a light behind a line of small
        // letters is a line nobody reads.
        NightStage.Stand(stage, SceneryBlock.Once("title night", () => SceneryYard.Night(
            wall: 456,
            ground: 582,
            moon: new Vector2(1500, 190),
            lamps: [(1240, 700, 520, 0.22f), (1060, 905, 400, 0.24f), (1540, 760, 380, 0.22f)],
            deep: 0.28f)));
        NightStage.Stand(stage, SceneryBlock.Once("title path", () => SceneryYard.Path(new Vector2(1160, 589), new Vector2(1168, 1130), 62, 150)));
        NightStage.Stand(stage, SceneryBlock.Once("title trees", () => SceneryYard.Trees(462)));
        NightStage.Stand(stage, SceneryBlock.Once("title shade", () => SceneryYard.Shade(400, 560, 780, 500, 1.15f)));
        NightStage.Stand(stage, SceneryBlock.Once("title foot", () => SceneryYard.Shade(380, 1010, 620, 150, 0.8f)));
        NightStage.Stand(stage, SceneryBlock.Once("Hall", YardArt.Hall), new Vector2(1010, 340));
        NightStage.Stand(stage, SceneryBlock.Once("Lamp", YardArt.Lamp), new Vector2(936, 432));
        NightStage.Stand(stage, SceneryBlock.Once("Lamp", YardArt.Lamp), new Vector2(1470, 432));
        NightStage.Stand(stage, SceneryBlock.Once("Rack", YardArt.Rack), new Vector2(1240, 580));
        NightStage.Stand(stage, SceneryBlock.Once("Board", YardArt.Board), new Vector2(880, 636));
        NightStage.Stand(stage, SceneryBlock.Once("Gate", YardArt.Gate), new Vector2(1612, 472));
        NightStage.Corner(page, SceneryBlock.Once("NearLeft", SceneryYard.NearLeft), right: false);
        NightStage.Corner(page, SceneryBlock.Once("NearRight", SceneryYard.NearRight), right: true);
        NightStage.Corner(page, SceneryBlock.Once("title lantern", () => YardArt.StoneLantern(1.15f, lit: true)), right: true, new Vector2(-90, -48));
        return NightStage.On(page);
    }

    /// <summary>The game's own name, with the crest beside it and the term under it.</summary>
    private static Control BuildName()
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 26);
        row.Alignment = BoxContainer.AlignmentMode.Begin;

        // The crest is a character in a box rather than a drawing: it is the one place in the game where
        // a Japanese glyph is the picture, and the bundled face carries it.
        PanelContainer crest = new() { CustomMinimumSize = new Vector2(116, 116) };
        crest.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(UiKit.Ink, UiKit.Heading, 2));
        CenterContainer middle = new();
        crest.AddChild(middle);
        middle.AddChild(UiKit.OnNight("侍", UiKit.PaperInk, 62, display: true));
        row.AddChild(crest);

        VBoxContainer named = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        named.AddThemeConstantOverride("separation", 6);
        named.AddChild(UiKit.OnNight("Domina", UiKit.PaperInk, 96, display: true));
        Control term = UiKit.SectionLabel("One term of a fighting school", onNight: true);
        term.AddThemeColorOverride("font_color", UiKit.OchreLit.Lerp(UiKit.PaperInk, 0.25f));
        named.AddChild(term);
        row.AddChild(named);

        return row;
    }

    /// <summary>The four ways on, with what each of them means written beside it.</summary>
    private Control BuildActs()
    {
        VBoxContainer column = new() { CustomMinimumSize = new Vector2(470, 0) };
        column.AddThemeConstantOverride("separation", 3);

        // One act is indigo. With a term to go back to that is the term; a new one is then the other way on.
        bool goesOn = false;

        // The one that is continued is the term last written to, which is the one the player was in.
        if (SaveSlot.LastWritten() is int kept && SaveSlot.Peek(kept).State is DojoState dojo)
        {
            SaveSlot.Current = kept;
            goesOn = true;

            Button resume = new() { Text = "Continue" };
            resume.Pressed += () => Continued?.Invoke();
            column.AddChild(Stacked(UiKit.Act(resume), Describe(dojo), UiKit.IndigoInk));
        }

        // The kept terms stay reachable even when the newest one cannot be read: the others may be fine.
        if (SaveSlot.LastWritten() is not null)
        {
            Button terms = new() { Text = "Terms kept" };
            terms.Pressed += () => Keeping?.Invoke();
            column.AddChild(Stacked(UiKit.WayOut(terms), Kept(), Small));
        }

        Button fresh = new() { Text = "A new term" };
        fresh.Pressed += () => Opening?.Invoke();
        column.AddChild(Stacked(
            goesOn ? UiKit.WayOut(fresh) : UiKit.Act(fresh),
            SaveSlot.FirstEmpty() is int free
                ? $"a dojo, a name, a seed — it writes itself into slot {free}"
                : "every slot is kept; one of them has to be written over",
            goesOn ? Small : UiKit.IndigoInk));

        Button settings = new() { Text = "Settings" };
        settings.Pressed += () => Settings?.Invoke();
        column.AddChild(Stacked(UiKit.WayOut(settings), "the picture, the hands, and reading it", Small));

        Button leave = new() { Text = "Leave" };
        leave.Pressed += () => GetTree().Quit();
        column.AddChild(Stacked(UiKit.WayOut(leave), "the term is saved at each dawn", Small));

        if (Warning is string warning && warning.Length > 0)
        {
            column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });
            column.AddChild(UiKit.Body(warning, UiKit.BrickLit, UiKit.NoteSize));
        }

        return column;
    }

    /// <summary>How many terms are kept, for the line under the sheet of them.</summary>
    private static string Kept()
    {
        int many = 0;

        for (int slot = 1; slot <= SaveSlot.Slots; slot++)
        {
            many += SaveSlot.Exists(slot) ? 1 : 0;
        }

        return many == 1
            ? "one kept · three slots"
            : $"{many.ToString(CultureInfo.InvariantCulture)} kept · {SaveSlot.Slots.ToString(CultureInfo.InvariantCulture)} slots";
    }

    /// <summary>The term in the slot, in one line: where it stands and what it is holding.</summary>
    private static string Describe(DojoState dojo)
    {
        int living = dojo.Roster.Living.Count();

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0} · day {1} of {2} · {3} on the roster · {4} gold",
            dojo.Name,
            dojo.Day,
            dojo.Season.Tuning.Days,
            living,
            dojo.Resources.Gold);
    }

    /// <summary>An act with its consequence set under it rather than inside it.</summary>
    private static Control Stacked(Button act, string clause, Color colour)
    {
        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 8);
        act.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        act.Alignment = HorizontalAlignment.Left;
        column.AddChild(act);
        column.AddChild(UiKit.Body(clause, colour, UiKit.NoteSize, wrap: false));
        return column;
    }

    /// <summary>The build and the seed, small, at the foot of the night.</summary>
    private void BuildFooter(Control page)
    {
        HBoxContainer row = new()
        {
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 150,
            OffsetTop = -90,
            OffsetBottom = -63,
        };
        row.AddThemeConstantOverride("separation", 30);
        row.AddChild(UiKit.Body("a sample build", Small, UiKit.NoteSize, wrap: false));
        row.AddChild(UiKit.Body(
            $"{SaveSlot.Slots.ToString(CultureInfo.InvariantCulture)} slots, each written at its own dawn",
            Small,
            UiKit.NoteSize,
            wrap: false));
        page.AddChild(row);
    }
}
