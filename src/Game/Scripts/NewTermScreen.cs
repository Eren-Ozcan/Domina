using Domina.Core.Campaign;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// Opening a school: the name, the instructor, the province and the seed.
/// </summary>
/// <remarks>
/// <para>
/// Every choice on this sheet has its consequence written beside it, and none of them is called easy or
/// hard: a province is quiet, as it is written, or a bad year, and the sheet says in the term's own
/// units what each one does (design canvas → 6b).
/// </para>
/// </remarks>
public sealed partial class NewTermScreen : CanvasLayer
{
    private ulong _seed = (ulong)Random.Shared.NextInt64((long)NewTermModel.Seeds);
    private DifficultyTier _tier = DifficultyTier.Master;
    private LineEdit _name = null!;
    private LineEdit _instructor = null!;
    private VBoxContainer _provinces = null!;
    private Label _seedLabel = null!;

    /// <summary>The term is opened: the two names the player wrote, the province and the seed.</summary>
    public Action<string, string, DifficultyTier, ulong>? Opened { get; set; }

    /// <summary>Back to the title, with nothing written.</summary>
    public Action? Closed { get; set; }

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);

        YardScreen.Set(NightStage.On(page));
        page.AddChild(UiKit.Dim(0.8f));

        // The hand starts on the act: every choice on this sheet is already made, and may be changed.
        Button open = new() { Text = NewTermText.Open.ToString() };
        SheetHold.On(page, cancel: Closed, first: () => open);

        Button back = new();

        if (Closed is Action closed)
        {
            back.Pressed += closed;
        }

        back.Text = TitleText.BackCorner.ToString();

        VBoxContainer sheet = UiKit.Sheet(
            page,
            NewTermText.Title.ToString(),
            back,
            NewTermText.Purpose.ToString());

        VBoxContainer left = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        left.AddThemeConstantOverride("separation", 14);
        sheet.AddChild(left);

        _provinces = UiKit.Section(left, NewTermText.HowHard.ToString(), fill: true);
        BuildProvinces();

        BuildNames(left);

        open.Pressed += () => Opened?.Invoke(DojoName, Instructor, _tier, _seed);
        sheet.AddChild(Foot(UiKit.Act(open), NewTermText.OneTerm.ToString()));
    }

    /// <summary>The three provinces as three cards; the one chosen is printed on ink.</summary>
    private void BuildProvinces()
    {
        foreach (Node child in _provinces.GetChildren())
        {
            if (child is not Control head || head.GetIndex() > 0)
            {
                _provinces.RemoveChild(child);
                child.QueueFree();
            }
        }

        HBoxContainer row = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 16);
        _provinces.AddChild(row);
        int trouble = 0;

        foreach (ProvinceChoice choice in NewTermModel.Provinces)
        {
            bool chosen = choice.Tier == _tier;

            Button button = new()
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                CustomMinimumSize = new Vector2(0, 190),
                SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            };

            DifficultyTier tier = choice.Tier;
            button.Pressed += () =>
            {
                _tier = tier;
                BuildProvinces();
            };

            // The card is a button with the card laid over it, so the card brings its own margin: a
            // control anchored to the button's full rect would otherwise print flush against its edge.
            MarginContainer pad = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
            pad.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            pad.AddThemeConstantOverride("margin_left", 12);
            pad.AddThemeConstantOverride("margin_right", 12);
            pad.AddThemeConstantOverride("margin_top", 12);
            pad.AddThemeConstantOverride("margin_bottom", 10);
            button.AddChild(pad);

            VBoxContainer inside = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
            inside.AddThemeConstantOverride("separation", 3);
            pad.AddChild(inside);

            // The province itself, by the weather over it; the words under it say what that costs.
            int weather = trouble++;
            Control seen = NightStage.Print(Vector2.Zero, SceneryProvince.Seen,
                (SceneryBlock.Once(("province", weather), () => SceneryProvince.Print(weather)), Vector2.Zero));
            Panel edge = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
            edge.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            edge.AddThemeStyleboxOverride("panel", new PaperBox { Paper = new Color(0, 0, 0, 0), Line = UiKit.Ink, Width = 5 });
            seen.AddChild(edge);
            inside.AddChild(seen);
            inside.AddChild(chosen
                ? UiKit.OnNight(choice.Name, UiKit.PaperInk, UiKit.HeadSize + 2, display: true)
                : UiKit.OnPaper(choice.Name, UiKit.Ink, UiKit.HeadSize + 2, display: true));
            inside.AddChild(UiKit.Body(choice.Cost, chosen ? UiKit.NightMuted : UiKit.Muted, UiKit.NoteSize));

            PaperBox chosenPaper = new()
            {
                Paper = UiKit.Ink, Line = UiKit.Ink, Width = 3, Inner = UiKit.OchreLit, Inset = 5, Fibre = 0.08f, Shadow = 7,
            };
            button.AddThemeStyleboxOverride("normal", chosen ? chosenPaper : UiKit.Leaf(UiKit.Fresh, line: UiKit.Muted, shadow: 4, width: 1.6f));
            button.AddThemeStyleboxOverride("hover", chosen ? chosenPaper : UiKit.Leaf(Colors.White.Lerp(UiKit.Fresh, 0.3f), line: UiKit.Ink, shadow: 7, width: 3));
            button.AddThemeStyleboxOverride("pressed", chosen ? chosenPaper : UiKit.Leaf(UiKit.Raised, line: UiKit.Ink, shadow: 0));

            row.AddChild(button);
        }
    }

    /// <summary>The names: what the school is called, and the seed it is drawn from.</summary>
    private void BuildNames(Control parent)
    {
        VBoxContainer section = UiKit.Section(parent, NewTermText.NamesLabel.ToString());

        _name = new LineEdit
        {
            Text = NewTermText.DojoName.ToString(),
            PlaceholderText = NewTermText.NamelessDojo.ToString(),
        };
        Written(_name);
        section.AddChild(Field(NewTermText.TheDojo.ToString(), _name, NewTermText.DojoNote.ToString()));

        _instructor = new LineEdit
        {
            Text = NewTermText.InstructorName.ToString(),
            PlaceholderText = NewTermText.NamelessInstructor.ToString(),
        };
        Written(_instructor);
        section.AddChild(Field(NewTermText.TheInstructor.ToString(), _instructor, NewTermText.InstructorNote.ToString()));

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);

        PanelContainer written = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        written.AddThemeStyleboxOverride("panel", UiKit.Well());
        _seedLabel = UiKit.OnPaper(NewTermModel.Spell(_seed), UiKit.Ink, UiKit.HeadSize, display: true);
        UiKit.Padded(written, 12, 6).AddChild(_seedLabel);
        row.AddChild(written);

        Button again = new() { Text = NewTermText.DrawAnother.ToString() };
        again.Pressed += () =>
        {
            _seed = (ulong)Random.Shared.NextInt64((long)NewTermModel.Seeds);
            _seedLabel.Text = NewTermModel.Spell(_seed);
        };
        row.AddChild(UiKit.WayOut(again));
        section.AddChild(Field(NewTermText.TheSeed.ToString(), row, NewTermText.SeedNote.ToString()));
    }

    /// <summary>A name is written large, in the face the province will print it in.</summary>
    private static void Written(LineEdit field)
    {
        field.AddThemeFontSizeOverride("font_size", UiKit.HeadSize);

        if (UiKit.Display is Font face)
        {
            field.AddThemeFontOverride("font", face);
        }
    }

    /// <summary>A field: what it is, the field itself, and what writing in it does, in three even columns.</summary>
    private static Control Field(string what, Control field, string does)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 18);

        Label label = UiKit.OnPaper(what, UiKit.Ink, UiKit.HeadSize - 2, display: true);
        label.CustomMinimumSize = new Vector2(150, 0);
        row.AddChild(label);

        field.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(field);

        Label note = UiKit.Note(does);
        note.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        note.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(note);
        return row;
    }

    /// <summary>The one act, along the foot, with what it costs under it.</summary>
    private static Control Foot(Button act, string clause)
    {
        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 12);
        act.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        column.AddChild(act);

        Label note = UiKit.Note(clause, wrap: false);
        note.HorizontalAlignment = HorizontalAlignment.Right;
        column.AddChild(note);
        return column;
    }

    /// <summary>The seed the sheet is holding, for the hub to write into the term.</summary>
    public ulong Seed => _seed;

    /// <summary>The seed as it is printed, so a player can write it down.</summary>
    public string SpelledSeed => NewTermModel.Spell(_seed);

    /// <summary>What the school will be called; never empty.</summary>
    public string DojoName =>
        string.IsNullOrWhiteSpace(_name.Text)
            ? _name.PlaceholderText
            : _name.Text.Trim();

    /// <summary>What the instructor will be called; never empty.</summary>
    public string Instructor =>
        string.IsNullOrWhiteSpace(_instructor.Text)
            ? _instructor.PlaceholderText
            : _instructor.Text.Trim();

    /// <summary>Which province was chosen.</summary>
    public DifficultyTier Province => _tier;
}
