using Domina.Core.Dojo;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The world stopped: the yard holds its breath, and four things may be done about it.
/// </summary>
/// <remarks>
/// <para>
/// There is no word for it anywhere on the screen — no "paused", no "menu". The yard stays where it
/// was, the colour is drawn out of it and the clock's mark stands still; the only new thing is a small
/// stack of acts at the right (design canvas → 6e).
/// </para>
/// <para>
/// Abandoning the term is the one cut act on it, and it says what it costs in the term's own units:
/// the days that were played, the men in the yard and the seed they were drawn from.
/// </para>
/// </remarks>
public sealed partial class PauseScreen : CanvasLayer
{
    /// <summary>The dojo the stack is describing.</summary>
    public required DojoState Dojo { get; init; }

    /// <summary>Let the day run on.</summary>
    public Action? Resumed { get; set; }

    /// <summary>Write the term down where it stands.</summary>
    public Action? Wrote { get; set; }

    /// <summary>Open the settings sheet over this one.</summary>
    public Action? Settings { get; set; }

    /// <summary>Write the term down and go back to the title, where another slot can be opened.</summary>
    public Action? Left { get; set; }

    /// <summary>Give the term up. It cannot be got back.</summary>
    public Action? Abandoned { get; set; }

    private Control _page = null!;
    private VBoxContainer _stack = null!;
    private Label _runOn = null!;

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        _page = page;
        SheetHold.On(page, cancel: () => Resumed?.Invoke());

        // The yard is not covered, only drained: what is behind this is a place, and the player is
        // still standing in it.
        ColorRect drawn = new() { Color = new Color(UiKit.Ground, 0.45f), AnchorRight = 1, AnchorBottom = 1 };
        page.AddChild(drawn);

        // Anywhere in the yard lets the day run on again — the same thing the space bar does. It is for
        // the cursor only: the hand has the first button of the stack for it.
        Button ground = new() { AnchorRight = 1, AnchorBottom = 1, Flat = true, FocusMode = Control.FocusModeEnum.None };
        ground.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
        ground.AddThemeStyleboxOverride("hover", new StyleBoxEmpty());
        ground.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
        ground.Pressed += () => Resumed?.Invoke();
        page.AddChild(ground);

        // The clauses are read against the night and not against whatever stands in this corner of the yard.
        // It hangs from the right edge of the yard's own stage, so the large letters, which make the canvas
        // narrower, do not push it off and a wide window does not carry it away from the yard.
        PanelContainer backing = new()
        {
            AnchorLeft = 1,
            AnchorRight = 1,
            OffsetLeft = -136,
            OffsetRight = -136,
            OffsetTop = 250,
            GrowHorizontal = Control.GrowDirection.Begin,
            MouseFilter = Control.MouseFilterEnum.Pass,
        };
        backing.AddThemeStyleboxOverride("panel", new PaperScroll());
        NightStage.On(page).AddChild(backing);

        _stack = UiKit.Padded(backing, 32, 30);
        _stack.CustomMinimumSize = new Vector2(440, 0);
        _stack.AddThemeConstantOverride("separation", 10);
        Write();
    }

    /// <summary>Writes the acts over again, in the language spoken now.</summary>
    public void Rewrite()
    {
        foreach (Node old in _stack.GetChildren())
        {
            _stack.RemoveChild(old);
            old.QueueFree();
        }

        Write();
    }

    private void Write()
    {
        Button on = new() { Text = PauseText.RunOn.ToString() };
        on.Pressed += () => Resumed?.Invoke();
        Control resume = Stacked(UiKit.Act(on), RunOn(), UiKit.IndigoInk);
        _runOn = resume.GetChild<Label>(1);
        _stack.AddChild(resume);

        Button write = new() { Text = PauseText.WriteDown.ToString() };
        write.Pressed += () => Wrote?.Invoke();
        _stack.AddChild(Stacked(
            UiKit.WayOut(write),
            PauseText.WrittenInSlot.With(("slot", SaveSlot.Current)),
            UiKit.NightMuted));

        Button leave = new() { Text = PauseText.Leave.ToString() };
        leave.Pressed += () => Left?.Invoke();
        _stack.AddChild(Stacked(UiKit.WayOut(leave), PauseText.WrittenFirst.ToString(), UiKit.NightMuted));

        Button settings = new() { Text = TitleText.Settings.ToString() };
        settings.Pressed += () => Settings?.Invoke();
        _stack.AddChild(Stacked(UiKit.WayOut(settings), PauseText.SettingsHold.ToString(), UiKit.NightMuted));

        // The one act here that cannot be taken back is asked about on a sheet of its own.
        Button give = new() { Text = PauseText.Abandon.ToString() };
        give.Pressed += () => CutConfirm.Ask(
            _page,
            PauseText.Abandoning.With(("school", Dojo.Name)),
            TermLines.GivenUp(Dojo),
            PauseText.AbandonIt.ToString(),
            PauseText.KeepTheTerm.ToString(),
            () => Abandoned?.Invoke());
        _stack.AddChild(Stacked(UiKit.Cut(give), TermLines.GivenUp(Dojo), UiKit.NightMuted));
    }

    /// <summary>Prints the keys again; the settings sheet opens over this one and can change them.</summary>
    public void Reword() => _runOn.Text = RunOn();

    /// <summary>The ways to let the day run on, with the keys as they are set now.</summary>
    private static string RunOn() => PauseText.RunOnWith.With(
        ("key", Hands.KeyName(HandAct.StopTheWorld)), ("button", Hands.ButtonName(HandAct.StopTheWorld)));

    /// <summary>An act with its consequence set under it rather than inside it.</summary>
    private static Control Stacked(Button act, string clause, Color colour)
    {
        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 2);
        act.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        act.Alignment = HorizontalAlignment.Left;
        column.AddChild(act);
        column.AddChild(UiKit.Body(clause, colour, UiKit.NoteSize, wrap: false));
        return column;
    }
}
